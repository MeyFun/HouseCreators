using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Меню задач (ЛР2): лист в клетку с заголовком «ЦЕЛИ» и пунктами; выполненные зачёркнуты.
    // Доступно после того, как подобран листок у капсулы. Открывается/закрывается клавишей задач (по умолчанию Tab),
    // игра при этом не останавливается. Пункты считаются по состоянию капсулы и инвентаря.
    public class TaskJournal : MonoBehaviour
    {
        public Sprite paper;
        public float slideSpeed = 6f;

        public bool Unlocked { get; private set; }
        bool open;
        float shown;   // 0 — спрятан внизу, 1 — на месте

        PlayerInventory inventory;
        CapsuleMachine machine;
        RectTransform sheet;
        readonly List<Text> lines = new List<Text>();
        readonly List<Image> strikes = new List<Image>();
        Font font;

        void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            BuildUI();
        }

        GearMechanism mechanism;

        void Start()
        {
            machine = FindFirstObjectByType<CapsuleMachine>();
            mechanism = FindFirstObjectByType<GearMechanism>();
        }

        public void Unlock() => Unlocked = true;

        void Update()
        {
            if (Unlocked && !GamePause.IsPaused && GameInput.Pressed(GameAction.Tasks)) open = !open;

            float target = open && !GamePause.IsPaused ? 1f : 0f;
            shown = Mathf.MoveTowards(shown, target, slideSpeed * Time.unscaledDeltaTime);
            sheet.gameObject.SetActive(shown > 0f);
            // Лист выезжает снизу, с лёгким наклоном, как блокнот в руке
            float eased = 1f - (1f - shown) * (1f - shown);
            sheet.anchoredPosition = new Vector2(380f, Mathf.Lerp(-900f, 0f, eased));
            if (shown > 0f) Refresh();
        }

        // Пункты задач: (текст, выполнено)
        List<(string, bool)> Goals()
        {
            var goals = new List<(string, bool)>();
            int inBay = machine != null && machine.bay != null ? machine.bay.Filled : 0;
            int total = machine != null && machine.bay != null ? machine.bay.slots.Length : 5;
            int collected = inBay + (inventory != null ? inventory.Count("battery") : 0);
            bool grow = machine != null && (machine.IsGrowMode || machine.IsBusy);
            bool powered = machine != null && (machine.IsPowered || machine.IsBusy);
            bool finished = machine != null && machine.State == CapsuleState.Finished;

            goals.Add(($"Найти {total} батареек ({Mathf.Min(collected, total)}/{total})", collected >= total));
            goals.Add(($"Вставить их в пульт ({inBay}/{total})", inBay >= total));
            goals.Add(("Включить режим увеличения", grow));
            // Пункт появляется, когда рычаг заклинило и крышку механизма отбросило
            if (mechanism != null && mechanism.Opened)
            {
                int need = mechanism.emptyAxles.Length, have = need - mechanism.Missing;
                goals.Add(($"Найти шестерёнки и починить механизм ({have}/{need})", mechanism.Complete));
            }
            goals.Add(("Включить питание рычагом", powered));
            goals.Add(("Вернуться в капсулу и вырасти", finished));
            return goals;
        }

        void Refresh()
        {
            var goals = Goals();
            for (int i = 0; i < lines.Count; i++)
            {
                bool has = i < goals.Count;
                lines[i].gameObject.SetActive(has);
                if (!has) continue;
                var (text, done) = goals[i];
                lines[i].text = $"{i + 1}. {text}";
                lines[i].color = done ? new Color(0.45f, 0.45f, 0.48f) : new Color(0.12f, 0.12f, 0.16f);
                // Зачёркивание по длине текста
                strikes[i].gameObject.SetActive(done);
                strikes[i].rectTransform.sizeDelta = new Vector2(Mathf.Min(lines[i].preferredWidth, 420f), 3f);
            }
        }

        // ---------- Интерфейс: лист бумаги в клетку справа от центра ----------

        void BuildUI()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("TasksUI", typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var sheetGo = new GameObject("Sheet", typeof(RectTransform), typeof(Image), typeof(Shadow));
            sheetGo.transform.SetParent(canvasGo.transform, false);
            sheet = sheetGo.GetComponent<RectTransform>();
            sheet.anchorMin = sheet.anchorMax = new Vector2(0.5f, 0.5f);
            sheet.sizeDelta = new Vector2(500, 600);
            sheet.localRotation = Quaternion.Euler(0, 0, -2f);
            var image = sheetGo.GetComponent<Image>();
            image.sprite = paper;
            image.raycastTarget = false;
            var shadow = sheetGo.GetComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.45f);
            shadow.effectDistance = new Vector2(8, -8);

            var title = NewText(sheet, "ЦЕЛИ", 50, TextAnchor.UpperCenter, new Vector2(0, -36), new Vector2(440, 70));
            title.fontStyle = FontStyle.Bold;
            title.color = new Color(0.12f, 0.12f, 0.16f);

            for (int i = 0; i < 6; i++)
            {
                var line = NewText(sheet, "", 28, TextAnchor.UpperLeft, new Vector2(18, -130 - i * 72), new Vector2(430, 66));
                line.horizontalOverflow = HorizontalWrapMode.Wrap;
                lines.Add(line);

                var strike = new GameObject("Strike", typeof(RectTransform), typeof(Image));
                strike.transform.SetParent(line.transform, false);
                var rt = strike.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(0, -18);
                var img = strike.GetComponent<Image>();
                img.color = new Color(0.15f, 0.2f, 0.55f, 0.85f);   // «чернилами»
                img.raycastTarget = false;
                strikes.Add(img);
            }
            sheet.gameObject.SetActive(false);
        }

        Text NewText(Transform parent, string text, int size, TextAnchor align, Vector2 pos, Vector2 boxSize)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(align == TextAnchor.UpperCenter ? 0.5f : 0f, 1f);
            rt.pivot = new Vector2(align == TextAnchor.UpperCenter ? 0.5f : 0f, 1f);
            rt.anchoredPosition = align == TextAnchor.UpperCenter ? pos : pos + new Vector2(50, 0);
            rt.sizeDelta = boxSize;
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }
    }
}
