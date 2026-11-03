using UnityEngine;

namespace HouseCreators
{
    // Прогресс трёх достижений из ЛР2. Хранится в PlayerPrefs (лучший результат за все запуски).
    //  «Собрать все предметы» — сколько предметов подобрано из всех на уровне;
    //  «Подняться на 2 метра» — максимальная высота в реальных метрах (мир ×25: 2 м = 50 единиц);
    //  «Пройти всю игру»      — общий прогресс 0..1 (батарейки, питание, рост).
    public static class Achievements
    {
        public const float WorldScale = 25f;
        public const float HeightGoal = 2f;

        public static int Items => PlayerPrefs.GetInt("ach_items", 0);
        public static int ItemsTotal => PlayerPrefs.GetInt("ach_items_total", 5);
        public static float HeightMeters => PlayerPrefs.GetFloat("ach_height", 0f);
        public static float GameProgress => PlayerPrefs.GetFloat("ach_progress", 0f);

        public static bool ItemsDone => Items >= ItemsTotal;
        public static bool HeightDone => HeightMeters >= HeightGoal;
        public static bool GameDone => GameProgress >= 1f;

        public static void ReportItems(int collected, int total)
        {
            if (total > 0) PlayerPrefs.SetInt("ach_items_total", total);
            if (collected > Items) Save("ach_items", collected);
        }

        public static void ReportHeight(float worldY)
        {
            float meters = Mathf.Min(worldY / WorldScale, HeightGoal);
            if (meters > HeightMeters + 0.01f) Save("ach_height", meters);
        }

        public static void ReportProgress(float progress)
        {
            if (progress > GameProgress + 0.001f) Save("ach_progress", Mathf.Clamp01(progress));
        }

        static void Save(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }

        static void Save(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }
    }
}
