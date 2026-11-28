using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace HouseCreators
{
    // Зоны уровня с листа «Уровень» таблицы ЛР4. У каждой зоны — точки маршрута (их ставит генератор по веткам бота).
    // Игрок в зоне, к точке которой он ближе всего. Считает время в каждой зоне, заходы и смерти (возвраты на старт),
    // а при выходе в меню или из игры дописывает журнал плейтеста в playtest_log.csv (папка данных игры).
    public class LevelZones : MonoBehaviour
    {
        public string[] zoneNames;
        public Vector3[] points;
        public int[] pointZone;
        public float maxDistance = 25f;   // дальше от всех точек — зона не меняется

        public static LevelZones Instance { get; private set; }
        public static string LogPath => Path.Combine(Application.persistentDataPath, "playtest_log.csv");

        public int Current { get; private set; } = -1;
        public string CurrentName => Current >= 0 ? zoneNames[Current] : "—";
        public float CurrentTime { get; private set; }   // сколько игрок в текущей зоне с последнего захода
        public int Deaths { get; private set; }
        public string LastDeath { get; private set; } = "—";

        float[] totals;
        int[] visits, deaths;
        Transform player;
        float nextCheck, sessionStart;
        readonly List<string> timeline = new List<string>();
        bool written;

        void Awake()
        {
            Instance = this;
            totals = new float[zoneNames.Length];
            visits = new int[zoneNames.Length];
            deaths = new int[zoneNames.Length];
        }

        void OnEnable() => GameEvents.Happened += OnEvent;
        void OnDisable() => GameEvents.Happened -= OnEvent;

        void Start()
        {
            var p = FindFirstObjectByType<TinyPlayerController>();
            if (p != null) player = p.transform;
            sessionStart = Time.time;
        }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            if (Current >= 0) { totals[Current] += dt; CurrentTime += dt; }
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;

            int zone = Nearest(player.position);
            if (zone < 0 || zone == Current) { candidate = -1; return; }
            // На границе двух зон ближайшая точка маршрута скачет туда-сюда: зону меняем,
            // только если игрок пробыл в новой хотя бы секунду (первую зону — сразу)
            if (Current >= 0)
            {
                if (zone != candidate) { candidate = zone; candidateSince = Time.time; return; }
                if (Time.time - candidateSince < 1f) return;
            }
            candidate = -1;
            Current = zone;
            CurrentTime = 0f;
            visits[zone]++;
            timeline.Add($"{Clock()};{zoneNames[zone]};вход");
            PlayStats.Log($"Перешёл в зону «{zoneNames[zone]}»");
        }

        int candidate = -1;
        float candidateSince;

        int Nearest(Vector3 at)
        {
            int best = -1;
            float bestDist = maxDistance * maxDistance;
            for (int i = 0; i < points.Length; i++)
            {
                float d = (points[i] - at).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = pointZone[i]; }
            }
            return best;
        }

        void OnEvent(string id)
        {
            if (!id.StartsWith("respawn_")) return;
            string reason = Reason(id.Substring(8));
            Deaths++;
            LastDeath = $"{reason} ({CurrentName})";
            if (Current >= 0) deaths[Current]++;
            timeline.Add($"{Clock()};{CurrentName};возврат на старт: {reason}");
        }

        static string Reason(string id) => id switch
        {
            "mousetrap" => "мышеловка",
            "rat" => "крыса",
            "shredder" => "шредер",
            "dark" => "темнота",
            "fall" => "падение",
            _ => id,
        };

        string Clock()
        {
            float t = Time.time - sessionStart;
            return $"{(int)(t / 60):00}:{(int)(t % 60):00}";
        }

        // Журнал плейтеста: ход игры по зонам и итог по каждой зоне (время, заходы, смерти)
        public void WriteLog()
        {
            if (written || totals == null) return;
            written = true;
            var sb = new StringBuilder();
            sb.AppendLine($"Сессия;{System.DateTime.Now:yyyy-MM-dd HH:mm};длительность {Clock()};смертей {Deaths}");
            sb.AppendLine("время;зона;событие");
            foreach (var line in timeline) sb.AppendLine(line);
            sb.AppendLine("зона;минут;заходов;смертей");
            for (int i = 0; i < zoneNames.Length; i++)
                if (visits[i] > 0)
                    sb.AppendLine($"{zoneNames[i]};{totals[i] / 60f:0.0};{visits[i]};{deaths[i]}");
            sb.AppendLine();
            File.AppendAllText(LogPath, sb.ToString(), new UTF8Encoding(true));
            Debug.Log("[Playtest] журнал дописан: " + LogPath);
        }

        void OnDestroy() => WriteLog();          // выход в меню (смена сцены)
        void OnApplicationQuit() => WriteLog();  // закрытие игры
    }
}
