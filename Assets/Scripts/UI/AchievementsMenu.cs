using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Экран «Достижения»: при открытии берёт прогресс из Achievements и обновляет три строки —
    // галочку, полосу прогресса, подпись «Прогресс: …» и статус «ОТКРЫТО / ЗАБЛОКИРОВАНО».
    public class AchievementsMenu : MonoBehaviour
    {
        [System.Serializable]
        public class Row
        {
            public Image check;
            public RectTransform fill;
            public Text progress;
            public Text status;
        }

        public Row[] rows = new Row[3];
        public Sprite checkOn;
        public Sprite checkOff;

        void OnEnable()
        {
            int items = Mathf.Min(Achievements.Items, Achievements.ItemsTotal);
            float itemsPart = (float)items / Mathf.Max(1, Achievements.ItemsTotal);
            float heightPart = Achievements.HeightMeters / Achievements.HeightGoal;
            float gamePart = Achievements.GameProgress;

            Set(rows[0], itemsPart, $"Прогресс: {items}/{Achievements.ItemsTotal} ({Percent(itemsPart)})", Achievements.ItemsDone);
            Set(rows[1], heightPart,
                $"Прогресс: {Achievements.HeightMeters:0.0}м/{Achievements.HeightGoal:0.0}м ({Percent(heightPart)})", Achievements.HeightDone);
            Set(rows[2], gamePart, $"Прогресс: {Percent(gamePart)}", Achievements.GameDone);
        }

        static string Percent(float value) => $"{Mathf.Clamp01(value) * 100f:0}%";

        void Set(Row row, float value, string text, bool done)
        {
            row.fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
            row.progress.text = text;
            row.status.text = done ? "ОТКРЫТО" : "ЗАБЛОКИРОВАНО";
            row.check.sprite = done ? checkOn : checkOff;
        }
    }
}
