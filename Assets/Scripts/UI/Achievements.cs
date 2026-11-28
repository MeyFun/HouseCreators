using System;
using UnityEngine;

namespace HouseCreators
{
    // Достижения. Прогресс хранится в PlayerPrefs (лучший результат за все запуски), у каждого — свой ключ.
    // Первые три — из ЛР2: «Собрать все предметы», «Подняться на 2 метра» (мир ×25: 2 м = 50 единиц),
    // «Пройти всю игру» (0..1). Остальные считает AchievementTracker по игровым событиям (GameEvents).
    public static class Achievements
    {
        public const float WorldScale = 25f;
        public const float HeightGoal = 2f;

        public enum Kind { Count, Meters, Percent, Once }

        public class Def
        {
            public string key, title, task, icon;   // icon — имя спрайта: ach_icon_N (Assets/UI/Sprites) или id предмета (Assets/UI/Icons)
            public Kind kind;
            public float goal = 1f;
            public bool isInt;                       // старый ключ ach_items хранится как int

            public float Goal => key == "ach_items" ? ItemsTotal : goal;
            public float Value => Get(this);
            public bool Done => Value >= Goal - 0.0001f;
            public float Ratio => Mathf.Clamp01(Value / Mathf.Max(0.0001f, Goal));

            public string Progress
            {
                get
                {
                    float v = Mathf.Min(Value, Goal);
                    switch (kind)
                    {
                        case Kind.Count: return $"{task}: {v:0}/{Goal:0}";
                        case Kind.Meters: return $"{task}: {v:0.0} м / {Goal:0.0} м";
                        case Kind.Percent: return $"{task}: {v * 100f:0}%";
                        default: return task;
                    }
                }
            }
        }

        public static readonly Def[] All =
        {
            new Def { key = "ach_items", title = "СОБРАТЬ ВСЕ ПРЕДМЕТЫ", task = "Предметы", icon = "ach_icon_0", kind = Kind.Count, isInt = true },
            new Def { key = "ach_height", title = "ПОДНЯТЬСЯ НА 2 МЕТРА", task = "Высота", icon = "ach_icon_1", kind = Kind.Meters, goal = HeightGoal },
            new Def { key = "ach_progress", title = "ПРОЙТИ ВСЮ ИГРУ", task = "Прогресс", icon = "ach_icon_2", kind = Kind.Percent },
            new Def { key = "ach_shredder", title = "БУМАЖНАЯ ЛАПША", task = "Попасть в шредер", icon = "pencil", kind = Kind.Once },
            new Def { key = "ach_mousetrap", title = "МЫШЬ ГОДА", task = "Попасться в мышеловку", icon = "spacer", kind = Kind.Once },
            new Def { key = "ach_dark", title = "КТО ВЫКЛЮЧИЛ СВЕТ?", task = "Споткнуться в тёмном шкафу", icon = "flashlight", kind = Kind.Once },
            new Def { key = "ach_rat", title = "КРЫСИНЫЙ ОБЕД", task = "Попасться крысе на чердаке", icon = "rat", kind = Kind.Once },
            new Def { key = "ach_ratcatcher", title = "КРЫСОЛОВ", task = "Заманить крысу в мышеловку", icon = "spacer", kind = Kind.Once },
            new Def { key = "ach_respawns", title = "НЕВЕЗУЧИЙ ИЗОБРЕТАТЕЛЬ", task = "Вернуться на старт", icon = "eraser", kind = Kind.Count, goal = 10 },
            new Def { key = "ach_flights", title = "ПИЛОТ-ЛЮБИТЕЛЬ", task = "Полёты на самолётике", icon = "thread", kind = Kind.Count, goal = 10 },
            new Def { key = "ach_climb", title = "СКАЛОЛАЗ", task = "Пролезть по верёвкам", icon = "magnet_thread", kind = Kind.Meters, goal = 10 },
            new Def { key = "ach_gum", title = "СЛАДКОЕЖКА", task = "Съесть жвачки", icon = "gum", kind = Kind.Count, goal = 3 },
            new Def { key = "ach_gumball", title = "ОПУСТОШИТЬ АВТОМАТ", task = "Получить все призы из автомата", icon = "coin", kind = Kind.Once },
            new Def { key = "ach_craft", title = "МАСТЕР НА ВСЕ РУКИ", task = "Собрать все рецепты на верстаке", icon = "magnet", kind = Kind.Once },
            new Def { key = "ach_mechanism", title = "ЧАСОВЩИК", task = "Починить механизм пульта", icon = "gear", kind = Kind.Once },
            new Def { key = "ach_rathole", title = "КРЫСИНАЯ ТРОПА", task = "Пролезть в крысиную дыру", icon = "eraser", kind = Kind.Once },
            new Def { key = "ach_flawless", title = "БЕЗ ЕДИНОЙ ЦАРАПИНЫ", task = "Пройти игру, ни разу не вернувшись на старт", icon = "battery", kind = Kind.Once },
            new Def { key = "ach_speed", title = "СПРИНТЕР", task = "Пройти игру быстрее 20 минут", icon = "flashlight", kind = Kind.Once },
        };

        // Открыто новое достижение (всплывашка в игре)
        public static event Action<Def> Unlocked;

        public static Def Find(string key) => Array.Find(All, d => d.key == key);

        // ---------- Старый интерфейс трёх достижений ЛР2 ----------

        public static int Items => PlayerPrefs.GetInt("ach_items", 0);
        public static int ItemsTotal => PlayerPrefs.GetInt("ach_items_total", 5);
        public static float HeightMeters => PlayerPrefs.GetFloat("ach_height", 0f);
        public static float GameProgress => PlayerPrefs.GetFloat("ach_progress", 0f);

        public static void ReportItems(int collected, int total)
        {
            if (total > 0) PlayerPrefs.SetInt("ach_items_total", total);
            if (collected > Items) Change("ach_items", collected);
        }

        public static void ReportHeight(float worldY)
        {
            float meters = Mathf.Min(worldY / WorldScale, HeightGoal);
            if (meters > HeightMeters + 0.01f) Change("ach_height", meters);
        }

        public static void ReportProgress(float progress)
        {
            if (progress > GameProgress + 0.001f) Change("ach_progress", Mathf.Clamp01(progress));
        }

        // ---------- Новые достижения ----------

        public static void Add(string key, float amount) => Change(key, Get(Find(key)) + amount);
        public static void Complete(string key) { if (!Find(key).Done) Change(key, 1f); }

        static float Get(Def d) => d.isInt ? PlayerPrefs.GetInt(d.key, 0) : PlayerPrefs.GetFloat(d.key, 0f);

        static void Change(string key, float value)
        {
            var def = Find(key);
            bool wasDone = def.Done;
            if (def.isInt) PlayerPrefs.SetInt(key, Mathf.RoundToInt(value));
            else PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            if (!wasDone && def.Done) Unlocked?.Invoke(def);
        }
    }
}
