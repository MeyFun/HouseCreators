using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Экран «Достижения»: прокручиваемый список, строка i — достижение Achievements.All[i] (строки строит MenuBuilder).
    // При открытии обновляет галочку, полосу прогресса, подпись с заданием и статус «ОТКРЫТО / ЗАБЛОКИРОВАНО».
    public class AchievementsMenu : MonoBehaviour
    {
        [System.Serializable]
        public class Row
        {
            public Image check;
            public Image icon;
            public RectTransform fill;
            public Text progress;
            public Text status;
        }

        public Row[] rows;
        public Sprite checkOn;
        public Sprite checkOff;
        public ScrollRect scroll;

        void OnEnable()
        {
            var all = Achievements.All;
            for (int i = 0; i < rows.Length && i < all.Length; i++)
            {
                var def = all[i];
                bool done = def.Done;
                rows[i].fill.anchorMax = new Vector2(def.Ratio, 1f);
                rows[i].progress.text = def.Progress;
                rows[i].status.text = done ? "ОТКРЫТО" : "ЗАБЛОКИРОВАНО";
                rows[i].check.sprite = done ? checkOn : checkOff;
                // Закрытое достижение — значок приглушён
                if (rows[i].icon != null) rows[i].icon.color = done ? Color.white : new Color(0.68f, 0.74f, 0.8f, 0.8f);
            }
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;   // список — с начала
        }
    }
}
