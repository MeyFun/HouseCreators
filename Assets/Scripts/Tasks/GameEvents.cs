using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HouseCreators
{
    // Игровые события текущего прохождения: «увидел мышеловку», «попал в шредер», «вернулся на старт»…
    // Скрипты сообщают их через Raise, журнал задач проверяет Has (что уже случалось), достижения считают через Happened.
    // При загрузке сцены список очищается — новое прохождение.
    public static class GameEvents
    {
        public static event Action<string> Happened;

        static readonly HashSet<string> seen = new HashSet<string>();
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        public static bool Has(string id) => seen.Contains(id);
        public static int Count(string id) => counts.TryGetValue(id, out int n) ? n : 0;

        public static void Raise(string id)
        {
            seen.Add(id);
            counts[id] = Count(id) + 1;
            Happened?.Invoke(id);
        }

        // Для сохранения: какие события были и сколько раз
        public static (string[] ids, int[] counts) Snapshot()
        {
            var ids = new List<string>(seen);
            return (ids.ToArray(), ids.ConvertAll(Count).ToArray());
        }

        // Загрузка сохранения: события возвращаются тихо, без Happened (достижения не засчитываются второй раз)
        public static void Restore(string[] ids, int[] eventCounts)
        {
            Clear();
            if (ids == null) return;
            for (int i = 0; i < ids.Length; i++)
            {
                seen.Add(ids[i]);
                counts[ids[i]] = eventCounts != null && i < eventCounts.Length ? eventCounts[i] : 1;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Clear();
        }

        static void Clear()
        {
            seen.Clear();
            counts.Clear();
        }
    }
}
