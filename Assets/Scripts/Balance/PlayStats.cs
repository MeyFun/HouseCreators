using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HouseCreators
{
    // Статистика прохождения (для плейтестов): всё, что делает игрок, построчно пишется в текстовый файл
    // в папке «Статистика» рядом с exe (в редакторе — в корне проекта). Новый файл на каждый запуск игры.
    // Каждая строка сразу дописывается в файл — если игру закроют или она вылетит, записанное останется.
    // Время: в меню — от запуска игры, на уровне — от запуска уровня.
    public static class PlayStats
    {
        public const string GameScene = "Workshop_Room";

        static string path;
        static float gameStart, levelStart = -1f;
        static bool finished;
        static int lines;
        static readonly HashSet<string> once = new HashSet<string>();

        public static string FilePath => path;
        public static bool InLevel => levelStart >= 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            gameStart = Time.realtimeSinceStartup;
            levelStart = -1f;
            finished = false;
            lines = 0;
            lastText = null;
            once.Clear();

            // Рядом с exe: Application.dataPath — это папка <Игра>_Data (в редакторе — Assets), берём её родителя
            string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Статистика");
            try
            {
                Directory.CreateDirectory(dir);
                path = Path.Combine(dir, $"Статистика_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt");
                File.WriteAllText(path, "Статистика прохождения игрока:" + Environment.NewLine, new UTF8Encoding(true));
            }
            catch (Exception e)
            {
                // Папка рядом с exe может быть только для чтения — тогда пишем в папку данных игры
                path = Path.Combine(Application.persistentDataPath, $"Статистика_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt");
                File.WriteAllText(path, "Статистика прохождения игрока:" + Environment.NewLine, new UTF8Encoding(true));
                Debug.LogWarning("[Stats] Рядом с exe писать нельзя (" + e.Message + "), файл: " + path);
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            GameEvents.Happened += OnEvent;
            Achievements.Unlocked += d => Log($"Получил достижение «{TitleCase(d.title)}»");
            Application.quitting += () => Log("Закрыл игру");

            Log("Запустил игру");
        }

        // Записать строку: «Текст (ЧЧ:ММ) - N часов N минут N секунд»
        public static void Log(string text)
        {
            if (path == null || finished) return;
            // Одно и то же действие дважды за полсекунды — дубль от двух вызовов (например, «Взял в руки»)
            float now = Time.realtimeSinceStartup;
            if (text == lastText && now - lastTime < 0.5f) return;
            lastText = text;
            lastTime = now;
            FlushSettings();
            Append(Line(text));
        }

        static string lastText;
        static float lastTime;

        static string Line(string text)
        {
            float now = Time.realtimeSinceStartup;
            float since = InLevel ? now - levelStart : now - gameStart;
            return $"{text} ({DateTime.Now:HH:mm}) - {Duration(since)}{(InLevel ? "" : " с момента запуска")}";
        }

        // Ползунки настроек меняются плавно: запоминаем последнее значение и пишем одну строку
        // при следующем действии игрока (или при выходе из игры)
        static readonly Dictionary<string, string> pendingSettings = new Dictionary<string, string>();

        public static void Setting(string name, string value)
        {
            if (path == null || finished) return;
            // Взялся за другой ползунок — предыдущий уже отпустили, его строку пишем сразу (порядок по времени)
            if (pendingSettings.Count > 0 && !pendingSettings.ContainsKey(name)) FlushSettings();
            pendingSettings[name] = Line($"Изменил настройку «{name}»: {value}");
        }

        static void FlushSettings()
        {
            if (pendingSettings.Count == 0) return;
            foreach (var line in pendingSettings.Values) Append(line);
            pendingSettings.Clear();
        }

        // То же, но только при первом случае за запуск уровня (например, «впервые увидел мышеловку»)
        public static void LogOnce(string key, string text)
        {
            if (once.Add(key)) Log(text);
        }

        static void Append(string line)
        {
            try
            {
                File.AppendAllText(path, line + Environment.NewLine, Encoding.UTF8);
                lines++;
            }
            catch (Exception e) { Debug.LogWarning("[Stats] " + e.Message); }
        }

        // Последняя строка: игрок вошёл в увеличитель и вырос. Итог и финальное сохранение файла
        public static void Finish(string text, string summary)
        {
            Log(text);
            Append("");
            Append(summary);
            finished = true;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == GameScene)
            {
                levelStart = Time.realtimeSinceStartup;
                once.Clear();
                Log(SaveSystem.LoadOnStart ? "Запустил уровень (продолжение сохранения)" : "Запустил уровень (новая игра)");
            }
            else levelStart = -1f;   // экраны меню записывает MenuController
        }

        static void OnSceneUnloaded(Scene scene)
        {
            if (scene.name == GameScene && !finished) Log("Вышел с уровня");
        }

        // Игровые события, которые уже сообщают скрипты (GameEvents)
        static void OnEvent(string id)
        {
            if (id.StartsWith("see_"))
            {
                string what = id.Substring(4) switch
                {
                    "MouseTrap" => "мышеловку",
                    "MagnetGap" => "батарейку в щели батареи отопления",
                    "GumballMachine" => "автомат с жвачкой",
                    "BatteryBay" => "отсек батареек на пульте",
                    "GearMechanism" => "отсек механизма",
                    "Workbench" => "верстак",
                    "DarkPassage" => "тёмный шкаф",
                    "SuctionGun" => "пистолет с присоской",
                    "PaperStack" => "стопку бумаги",
                    "TaskNote" => "листок с задачами",
                    _ => null,
                };
                if (what != null) LogOnce(id, $"Впервые увидел {what}");
                return;
            }
            switch (id)
            {
                case "respawn_fall": Log("Упал с уровня — возврат на старт"); break;
                case "respawn_mousetrap": Log("Попал в мышеловку — возврат на старт"); break;
                case "respawn_rat": Log("Крыса поймала игрока — возврат на старт"); break;
                case "respawn_shredder": Log("Затянуло в шредер — возврат на старт"); break;
                case "respawn_dark": Log("Споткнулся в тёмном шкафу — возврат на старт"); break;
                case "dark_blocked": LogOnce(id, "Упёрся в темноту шкафа без фонарика"); break;
                case "plane_ride": Log("Сел на бумажный самолётик"); break;
                case "gum_eaten": Log("Съел жвачку"); break;
                case "gumball_empty": Log("Получил последний приз из автомата"); break;
                case "craft_all": Log("Собрал все рецепты на верстаке"); break;
                case "mechanism_fixed": Log("Механизм пульта собран"); break;
                case "rathole": Log("Пролез в крысиную дыру"); break;
                case "rat_trapped": Log("Заманил крысу в мышеловку"); break;
            }
        }

        static string Duration(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int h = s / 3600, m = s / 60 % 60;
            s %= 60;
            return $"{h} {Plural(h, "час", "часа", "часов")} {m} {Plural(m, "минута", "минуты", "минут")} {s} {Plural(s, "секунда", "секунды", "секунд")}";
        }

        static string Plural(int n, string one, string few, string many)
        {
            int n10 = n % 10, n100 = n % 100;
            if (n10 == 1 && n100 != 11) return one;
            if (n10 >= 2 && n10 <= 4 && (n100 < 12 || n100 > 14)) return few;
            return many;
        }

        // «КРЫСИНЫЙ ОБЕД» → «Крысиный обед»
        static string TitleCase(string upper) =>
            upper.Length == 0 ? upper : upper.Substring(0, 1) + upper.Substring(1).ToLowerInvariant();

        // Верёвки в сцене названы транслитом (WorkshopNaming) — для статистики по-русски.
        // onTop: «долез до верха по шарфу» (дательный), иначе «схватился за шарф» (винительный)
        public static string RopeName(string objectName, bool onTop = false)
        {
            if (objectName.StartsWith("Sharf")) return onTop ? "шарфу" : "шарф";
            if (objectName.StartsWith("Girlyanda")) return onTop ? "гирлянде" : "гирлянду";
            if (objectName.StartsWith("Shnurok")) return onTop ? "шнурку в тумбочке" : "шнурок в тумбочке";
            if (objectName.StartsWith("Remen")) return onTop ? "ремешку сумки" : "ремешок сумки";
            if (objectName.StartsWith("Odeyalo")) return onTop ? "пледу на кровати" : "плед на кровати";
            if (objectName.StartsWith("Cable")) return onTop ? "проводу зарядки" : "провод зарядки";
            if (objectName.StartsWith("Veryovka")) return onTop ? "верёвке вешалки" : "верёвку вешалки";
            if (objectName.StartsWith("PultRope")) return onTop ? "верёвке у пульта" : "верёвку у пульта";
            return onTop ? "верёвке" : "верёвку";
        }

        public static string ClockFromLevelStart() => InLevel ? Duration(Time.realtimeSinceStartup - levelStart) : "";
    }
}
