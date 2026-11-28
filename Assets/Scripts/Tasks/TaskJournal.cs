using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Меню задач (ЛР2): листок в клетку «ЦЕЛИ», выполненные пункты зачёркнуты. Доступно после того, как подобран
    // листок у капсулы. Клавиша задач (по умолчанию Tab): открыть → перевернуть на обратную сторону (если на
    // лицевой всё не поместилось) → закрыть. Игра при этом не останавливается.
    // Сначала на листке три пункта; остальные появляются по ходу игры, когда игрок что-то обнаружил
    // (события GameEvents): дошёл до пульта — «Собрать батарейки», увидел мышеловку — как достать батарейку, и т. д.
    // Подпункты ветки (найти детали, собрать инструмент) сворачиваются, когда батарейка из неё добыта.
    public class TaskJournal : MonoBehaviour
    {
        public Sprite paper;

        bool blueprint;
        Color Ink => blueprint ? new Color(0.97f, 0.98f, 1f) : new Color(0.12f, 0.12f, 0.16f);
        Color InkDone => blueprint ? new Color(0.68f, 0.78f, 0.95f) : new Color(0.45f, 0.45f, 0.48f);
        public float slideSpeed = 6f;

        public bool Unlocked { get; private set; }
        bool open;
        float shown;          // 0 — спрятан внизу, 1 — на месте
        int page;             // 0 — лицевая сторона, 1 — обратная
        float flip = 1f;      // < 1 — лист переворачивается
        int pageCount = 1;

        class Goal
        {
            public Func<string> text;
            public Func<bool> visible = () => true;
            public Func<bool> done;
            public bool sub;   // подпункт — с отступом и мельче
        }

        const int MaxLines = 18;
        // Шаг строк подобран так, чтобы все пункты (6 основных + 9 подпунктов) помещались на лицевой стороне;
        // оборот — запас на случай, если пунктов станет больше
        const float SheetHeight = 760f, LinesTop = 104f, LinesBottom = 70f, TopStep = 40f, SubStep = 33f;
        const int TopFont = 24, SubFont = 20;

        readonly List<Goal> goals = new List<Goal>();
        PlayerInventory inventory;
        RectTransform sheet;
        Text title, footer;
        readonly List<Text> lines = new List<Text>();
        readonly List<Image> strikes = new List<Image>();
        Font font;

        void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            BuildUI();
        }

        void Start() => BuildGoals();

        // Статистика: когда в листке появился новый пункт и когда пункт выполнен (проверка дважды в секунду)
        readonly List<(bool visible, bool done)> statsState = new List<(bool, bool)>();
        float nextStatsCheck;

        void TrackGoalsForStats()
        {
            if (Time.unscaledTime < nextStatsCheck || goals.Count == 0) return;
            nextStatsCheck = Time.unscaledTime + 0.5f;
            for (int i = 0; i < goals.Count; i++)
            {
                bool visible = goals[i].visible();
                bool done = visible && goals[i].done();
                if (i >= statsState.Count) { statsState.Add((false, false)); }
                var (wasVisible, wasDone) = statsState[i];
                if (Unlocked && !statsSilent)
                {
                    bool appeared = visible && !wasVisible, completed = done && !wasDone;
                    if (appeared && completed) PlayStats.Log($"В листке задач появился уже выполненный пункт «{goals[i].text()}»");
                    else if (appeared) PlayStats.Log($"В листке задач появился пункт «{goals[i].text()}»");
                    else if (completed) PlayStats.Log($"Выполнен пункт листка задач «{goals[i].text()}»");
                }
                statsState[i] = (visible || wasVisible, done || wasDone);
            }
            statsSilent = false;
        }

        // silent — листок вернули из сохранения: уже открытые пункты не пишем в статистику как новые
        public void Unlock(bool silent = false)
        {
            Unlocked = true;
            if (silent) { statsSilent = true; nextStatsCheck = 0f; }
        }

        bool statsSilent;

        void Update()
        {
            if (Unlocked && !GamePause.IsPaused && GameInput.Pressed(GameAction.Tasks)) OnTasksKey();
            TrackGoalsForStats();

            float target = open && !GamePause.IsPaused ? 1f : 0f;
            shown = Mathf.MoveTowards(shown, target, slideSpeed * Time.unscaledDeltaTime);
            sheet.gameObject.SetActive(shown > 0f);
            // Лист выезжает снизу, с лёгким наклоном, как блокнот в руке
            float eased = 1f - (1f - shown) * (1f - shown);
            sheet.anchoredPosition = new Vector2(380f, Mathf.Lerp(-900f, 0f, eased));

            // Переворот: лист сжимается по ширине, на середине меняется сторона, потом раскрывается
            if (flip < 1f) flip = Mathf.Min(1f, flip + Time.unscaledDeltaTime / 0.3f);
            sheet.localScale = new Vector3(Mathf.Abs(flip * 2f - 1f), 1f, 1f);
            if (shown > 0f) Refresh();
        }

        void OnTasksKey()
        {
            if (!open) { open = true; page = 0; PlayStats.Log("Открыл листок задач"); return; }
            if (page == 0 && pageCount > 1) { page = 1; flip = 0f; PlayStats.Log("Перевернул листок задач"); return; }
            open = false;
            PlayStats.Log("Закрыл листок задач");
        }

        // ---------- Пункты задач ----------

        void BuildGoals()
        {
            var machine = FindFirstObjectByType<CapsuleMachine>();
            var mechanism = FindFirstObjectByType<GearMechanism>();
            var trap = FindFirstObjectByType<MouseTrap>();
            var gap = FindFirstObjectByType<MagnetGap>();
            var gumball = FindFirstObjectByType<GumballMachine>();

            Func<bool> atConsole = () => GameEvents.Has("see_BatteryBay") || GameEvents.Has("see_ConsoleButton")
                || GameEvents.Has("see_ConsoleLever") || GameEvents.Has("see_GearMechanism");
            Func<bool> trapSeen = () => trap != null && GameEvents.Has("see_MouseTrap");
            Func<bool> gapSeen = () => gap != null && GameEvents.Has("see_MagnetGap");
            Func<bool> gumSeen = () => gumball != null && GameEvents.Has("see_GumballMachine");
            Func<bool> darkSeen = () => GameEvents.Has("dark_blocked") || GameEvents.Has("see_DarkPassage") || gumSeen();
            // «Батарейку достал»: в отсеке пульта у батарейки удаляется компонент Pickup, и Unity-проверка «!= null»
            // начинает считать его пустым. Флаг Collected при этом остаётся в самом C#-объекте, поэтому сравниваем
            // ссылку напрямую (ReferenceEquals), а результат ещё и запоминаем
            var trapBattery = trap != null ? trap.battery : null;
            var gapBattery = gap != null ? gap.battery : null;
            var gumBattery = gumball != null ? gumball.LastPrize : null;
            Func<bool> trapDone = Latch(() => !ReferenceEquals(trapBattery, null) && trapBattery.Collected);
            Func<bool> gapDone = Latch(() => !ReferenceEquals(gapBattery, null) && gapBattery.Collected);
            Func<bool> gumDone = Latch(() => !ReferenceEquals(gumBattery, null) && gumBattery.Collected);
            Func<bool> powered = () => machine != null && (machine.IsPowered || machine.IsBusy);

            // Счётчики растут при подборе (в инвентаре + уже вставленные), зачёркивается пункт, когда всё вставлено
            Func<int> inBay = () => machine != null && machine.bay != null ? machine.bay.Filled : 0;
            Func<int> bayTotal = () => machine != null && machine.bay != null ? machine.bay.slots.Length : 5;
            Func<int> batteries = () => Mathf.Min(inBay() + Count("battery"), bayTotal());

            Add("Добраться до пульта", atConsole);

            // Батарейки: пункт появляется, когда игрок у пульта видит, что их нет (или раньше — нашёл, где они спрятаны)
            Add(() => $"Собрать батарейки ({batteries()}/{bayTotal()})", () => inBay() >= bayTotal(),
                () => atConsole() || trapSeen() || gapSeen() || darkSeen());

            Sub("Найти обломок карандаша и ластик",
                () => Had("pencil") && Had("eraser") || Had("spacer"), () => trapSeen() && !trapDone());
            Sub("Собрать распорку на верстаке", () => Had("spacer"), () => trapSeen() && !trapDone());
            Sub("Достать батарейку из мышеловки", trapDone, trapSeen);

            Sub("Найти магнитик и катушку ниток",
                () => Had("magnet") && Had("thread") || Had("magnet_thread"), () => gapSeen() && !gapDone());
            Sub("Сделать магнит на нитке", () => Had("magnet_thread"), () => gapSeen() && !gapDone());
            Sub("Достать батарейку из батареи", gapDone, gapSeen);

            Sub("Найти фонарик для тёмного шкафа", () => Had("flashlight"), () => darkSeen() && !gumDone());
            Func<int> coins = () => gumball != null ? Mathf.Min(gumball.Given + Count("coin"), 4) : 0;
            Sub(() => $"Найти монетки ({coins()}/4)", () => gumball.Given >= 4, () => gumSeen() && !gumDone());
            Sub("Достать батарейку из автомата", gumDone, gumSeen);

            Add("Переключить режим", () => machine != null && (machine.IsGrowMode || machine.IsBusy));

            // Шестерёнки: пункт появляется, когда рычаг заклинило и крышку механизма отбросило
            Add(() =>
            {
                int need = mechanism.emptyAxles.Length;
                int found = Mathf.Min(need - mechanism.Missing + Count("gear"), need);
                return $"Починить механизм: шестерёнки ({found}/{need})";
            }, () => mechanism.Complete, () => mechanism != null && mechanism.Opened);

            Add("Запустить машину", powered);
            Add("Вернуться в капсулу и вырасти", () => machine != null && machine.State == CapsuleState.Finished, powered);
        }

        bool Had(string id) => inventory != null && inventory.EverHad(id);
        int Count(string id) => inventory != null ? inventory.Count(id) : 0;

        // Условие, которое, став истинным, остаётся истинным навсегда
        static Func<bool> Latch(Func<bool> condition)
        {
            bool done = false;
            return () => done || (done = condition());
        }

        void Add(string text, Func<bool> done, Func<bool> visible = null) => Add(() => text, done, visible);
        void Add(Func<string> text, Func<bool> done, Func<bool> visible = null) =>
            goals.Add(new Goal { text = text, done = done, visible = visible ?? (() => true) });
        void Sub(string text, Func<bool> done, Func<bool> visible) => Sub(() => text, done, visible);
        void Sub(Func<string> text, Func<bool> done, Func<bool> visible) =>
            goals.Add(new Goal { text = text, done = done, visible = visible, sub = true });

        // ---------- Вывод на лист: раскладка по страницам ----------

        void Refresh()
        {
            // Видимые пункты, номера только у основных
            var shownGoals = new List<(string text, bool done, bool sub)>();
            int number = 0;
            foreach (var g in goals)
            {
                if (!g.visible()) continue;
                string text = g.text();
                shownGoals.Add((g.sub ? "– " + text : $"{++number}. {text}", g.done(), g.sub));
            }

            // Раскладка по высоте: что не влезло на лицевую сторону — на обратную
            float capacity = SheetHeight - LinesTop - LinesBottom, used = 0f;
            int firstOnBack = shownGoals.Count;
            for (int i = 0; i < shownGoals.Count; i++)
            {
                used += shownGoals[i].sub ? SubStep : TopStep;
                if (used > capacity) { firstOnBack = i; break; }
            }
            pageCount = firstOnBack < shownGoals.Count ? 2 : 1;
            int side = flip < 0.5f ? 1 - page : page;   // первая половина переворота — ещё старая сторона
            if (pageCount == 1) side = 0;

            int from = side == 0 ? 0 : firstOnBack, to = side == 0 ? firstOnBack : shownGoals.Count;
            title.text = side == 0 ? "ЦЕЛИ" : "ЦЕЛИ (оборот)";
            footer.text = pageCount > 1
                ? $"стр. {side + 1}/2 · [{GameInput.KeyName(GameAction.Tasks)}] — {(side == 0 ? "перевернуть" : "закрыть")}"
                : "";

            float y = -LinesTop;
            for (int i = 0; i < lines.Count; i++)
            {
                int index = from + i;
                bool has = index < to;
                lines[i].gameObject.SetActive(has);
                if (!has) continue;
                var (text, done, sub) = shownGoals[index];
                var line = lines[i];
                line.text = text;
                line.fontSize = sub ? SubFont : TopFont;
                line.resizeTextMaxSize = line.fontSize;
                line.rectTransform.anchoredPosition = new Vector2(sub ? 84 : 50, y);
                line.rectTransform.sizeDelta = new Vector2(sub ? 416 : 434, sub ? SubStep : TopStep);
                line.color = done ? InkDone : Ink;
                // Зачёркивание по длине текста
                strikes[i].gameObject.SetActive(done);
                strikes[i].rectTransform.anchoredPosition = new Vector2(0, -(sub ? SubStep : TopStep) * 0.5f + 1f);   // по середине строки
                strikes[i].rectTransform.sizeDelta = new Vector2(Mathf.Min(line.preferredWidth, line.rectTransform.sizeDelta.x), 3f);
                y -= sub ? SubStep : TopStep;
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
            sheet.sizeDelta = new Vector2(540, SheetHeight);
            sheet.localRotation = Quaternion.Euler(0, 0, -2f);
            var image = sheetGo.GetComponent<Image>();
            image.sprite = paper;
            // Косметика из магазина: листок «Чертёж» — синяя чертёжная бумага с белыми надписями.
            // Покупка проверяется при загрузке уровня, сброс покупок в меню возвращает белый листок
            blueprint = ShopMenu.Owned("blueprint");
            if (blueprint) image.color = new Color(0.22f, 0.42f, 0.85f);
            image.raycastTarget = false;
            var shadow = sheetGo.GetComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.45f);
            shadow.effectDistance = new Vector2(8, -8);

            title = NewText(sheet, "ЦЕЛИ", 50, TextAnchor.UpperCenter, new Vector2(0, -32), new Vector2(480, 70));
            title.fontStyle = FontStyle.Bold;
            title.color = Ink;

            footer = NewText(sheet, "", 20, TextAnchor.LowerCenter, new Vector2(0, -(SheetHeight - 58)), new Vector2(480, 36));
            footer.color = blueprint ? new Color(0.8f, 0.88f, 1f) : new Color(0.3f, 0.3f, 0.36f);

            for (int i = 0; i < MaxLines; i++)
            {
                var line = NewText(sheet, "", 27, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(434, TopStep));
                line.rectTransform.anchorMin = line.rectTransform.anchorMax = line.rectTransform.pivot = new Vector2(0f, 1f);
                line.horizontalOverflow = HorizontalWrapMode.Wrap;
                line.resizeTextForBestFit = true;   // длинный пункт уменьшает шрифт, а не вылезает за строку
                line.resizeTextMinSize = 15;
                lines.Add(line);

                var strike = new GameObject("Strike", typeof(RectTransform), typeof(Image));
                strike.transform.SetParent(line.transform, false);
                var rt = strike.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                var img = strike.GetComponent<Image>();
                img.color = blueprint ? new Color(1f, 1f, 1f, 0.85f) : new Color(0.15f, 0.2f, 0.55f, 0.85f);   // «чернилами» / мелом по чертежу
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
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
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
