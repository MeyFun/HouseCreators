using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Окно крафта у верстака (ЛР2): сетка 2×2 для деталей, стрелка и ячейка результата, справа — рецепты,
    // ниже — инвентарь. Клик по предмету в инвентаре — кладёт один в сетку; клик по ячейке сетки — возвращает
    // в инвентарь; если две детали в сетке подходят под рецепт — ячейка результата загорается, клик — собрать.
    // Пока окно открыто, игрок стоит, курсор свободен; закрыть — клавишей взаимодействия (E) или паузы (Esc).
    public class CraftingMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        const int GridSize = 4;

        TinyPlayerController controller;
        PlayerInteractor interactor;
        PlayerInventory inventory;
        Workbench bench;
        readonly List<Pickup> grid = new List<Pickup>();

        // Ячейка интерфейса: рамка, иконка, подпись и счётчик в углу
        class SlotView
        {
            public Image frame, icon;
            public Text name, count, plus;
        }

        GameObject root;
        SlotView[] inventorySlots;
        SlotView[] gridSlots;
        SlotView resultSlot;
        Text resultCaption;
        Text hint;
        RectTransform recipeArea;
        readonly List<(Recipe recipe, Image row)> recipeRows = new List<(Recipe, Image)>();
        int openedFrame = -1;
        Font font;

        static readonly Color Panel = new Color(0.15f, 0.16f, 0.19f, 0.97f);
        static readonly Color PanelEdge = new Color(0.42f, 0.45f, 0.5f);
        static readonly Color GridSlot = new Color(0.26f, 0.28f, 0.32f);
        static readonly Color InvSlot = new Color(0.21f, 0.23f, 0.26f);
        static readonly Color Ready = new Color(0.32f, 0.62f, 0.38f);
        static readonly Color Muted = new Color(0.62f, 0.65f, 0.7f);
        static readonly Color Accent = new Color(1f, 0.78f, 0.35f);

        void Awake()
        {
            controller = GetComponent<TinyPlayerController>();
            interactor = GetComponent<PlayerInteractor>();
            inventory = GetComponent<PlayerInventory>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
            root.SetActive(false);
        }

        void OnDestroy() => IsOpen = false;

        public void Open(Workbench workbench)
        {
            if (IsOpen) return;
            IsOpen = true;
            PlayStats.Log("Открыл верстак");
            bench = workbench;
            openedFrame = Time.frameCount;
            inventory.Hold(-1);   // предмет из рук убираем — он может понадобиться в сетке
            controller.movementLocked = controller.lookLocked = true;
            interactor.canInteract = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            BuildRecipes();
            hint.text = "";
            Refresh();
            root.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            // Детали из сетки возвращаются в инвентарь
            foreach (var item in grid) inventory.Add(item, false);
            grid.Clear();
            IsOpen = false;
            PlayStats.Log("Закрыл верстак");
            controller.movementLocked = controller.lookLocked = false;
            interactor.canInteract = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            root.SetActive(false);
        }

        void Update()
        {
            // В кадре открытия та же E уже нажата — не закрываем сразу
            if (IsOpen && Time.frameCount != openedFrame && GameInput.Pressed(GameAction.Interact)) Close();
        }

        // ---------- Действия по кликам ----------

        void ToGrid(int stackIndex)
        {
            if (grid.Count >= GridSize) return;
            var item = inventory.TakeOne(stackIndex);
            if (item == null) return;
            grid.Add(item);
            hint.text = "";
            Refresh();
        }

        void FromGrid(int slot)
        {
            if (slot >= grid.Count) return;
            inventory.Add(grid[slot], false);
            grid.RemoveAt(slot);
            hint.text = "";
            Refresh();
        }

        void Craft()
        {
            var recipe = CurrentRecipe();
            if (recipe == null) return;
            foreach (var item in grid) Destroy(item.gameObject);
            grid.Clear();
            recipe.crafted = true;
            recipe.result.gameObject.SetActive(true);
            inventory.Add(recipe.result, false);
            hint.text = $"Готово: {recipe.result.displayName}";
            PlayStats.Log($"Собрал на верстаке «{recipe.result.displayName}»");
            GameEvents.Raise("craft");
            if (bench.recipes.All(r => r.crafted)) GameEvents.Raise("craft_all");
            Refresh();
        }

        // Рецепт подходит, когда в сетке ровно две его детали
        Recipe CurrentRecipe()
        {
            if (bench == null || grid.Count != 2) return null;
            return bench.recipes.FirstOrDefault(r => r.result != null && !r.crafted && r.Matches(grid[0].itemId, grid[1].itemId));
        }

        bool Has(string id) => inventory.Count(id) > 0 || grid.Any(g => g.itemId == id);

        void Refresh()
        {
            var stacks = inventory.Stacks;
            for (int i = 0; i < inventorySlots.Length; i++)
            {
                var s = i < stacks.Count ? stacks[i] : null;
                Fill(inventorySlots[i], s?.icon, s?.displayName, s != null && s.items.Count > 1 ? "×" + s.items.Count : "");
            }
            for (int i = 0; i < gridSlots.Length; i++)
            {
                var item = i < grid.Count ? grid[i] : null;
                Fill(gridSlots[i], item?.icon, item?.displayName, "");
                gridSlots[i].plus.enabled = item == null;
            }

            var recipe = CurrentRecipe();
            Fill(resultSlot, recipe?.result.icon ?? IconOf(recipe?.result.itemId), recipe?.result.displayName, "");
            resultSlot.frame.color = recipe != null ? Ready : GridSlot;
            resultCaption.text = recipe != null ? "Нажмите, чтобы собрать" : "Результат";
            resultCaption.color = recipe != null ? Accent : Muted;

            if (hint.text.StartsWith("Готово")) { }
            else if (recipe != null) hint.text = "";
            else if (grid.Count >= 2) hint.text = "Такого рецепта нет — верните детали кликом";
            else hint.text = "Кликните по детали внизу, чтобы положить её на верстак";

            // Рецепт подсвечивается, если обе его детали у вас есть; собранный — приглушён
            foreach (var (r, row) in recipeRows)
                row.color = r.crafted ? new Color(0.2f, 0.21f, 0.24f) : Has(r.first) && Has(r.second) ? new Color(0.24f, 0.36f, 0.27f) : new Color(0.21f, 0.23f, 0.26f);
        }

        static void Fill(SlotView v, Sprite icon, string name, string count)
        {
            v.icon.sprite = icon;
            v.icon.enabled = icon != null;
            v.name.text = name ?? "";
            v.count.text = count;
        }

        // Иконка и название детали по её id: из инвентаря или с любого такого предмета в сцене (в том числе спрятанного)
        Pickup Find(string id)
        {
            if (id == null) return null;
            var stack = inventory.Stacks.FirstOrDefault(s => s.id == id);
            if (stack != null && stack.items.Count > 0) return stack.items[0];
            return FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(p => p.itemId == id);
        }

        Sprite IconOf(string id) => Find(id)?.icon;
        string NameOf(string id) => Find(id)?.displayName ?? id;

        // ---------- Интерфейс ----------

        void BuildUI()
        {
            root = new GameObject("CraftingUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var dim = Box(root.transform, "Dim", new Color(0, 0, 0, 0.55f), Vector2.zero, Vector2.zero);
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;

            var panel = Box(root.transform, "Panel", Panel, Vector2.zero, new Vector2(1040, 700));
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = PanelEdge;
            outline.effectDistance = new Vector2(3, -3);

            var title = Label(panel.transform, "ВЕРСТАК", 40, new Vector2(0, 305), new Vector2(700, 56), FontStyle.Bold);
            title.color = Accent;
            Box(panel.transform, "TitleLine", PanelEdge, new Vector2(0, 272), new Vector2(960, 2));

            // Сетка 2×2
            Label(panel.transform, "Детали", 22, new Vector2(-370, 238), new Vector2(240, 30), FontStyle.Normal).color = Muted;
            gridSlots = new SlotView[GridSize];
            for (int i = 0; i < GridSize; i++)
            {
                int slot = i;
                gridSlots[i] = MakeSlot(panel.transform, new Vector2(-430 + (i % 2) * 124, 160 - (i / 2) * 124), 112, GridSlot, () => FromGrid(slot), true);
            }
            Label(panel.transform, "→", 70, new Vector2(-180, 98), new Vector2(110, 100), FontStyle.Bold).color = Muted;
            resultSlot = MakeSlot(panel.transform, new Vector2(-50, 98), 150, GridSlot, Craft, false);
            resultCaption = Label(panel.transform, "Результат", 20, new Vector2(-50, -2), new Vector2(240, 30), FontStyle.Normal);
            hint = Label(panel.transform, "", 21, new Vector2(-170, -58), new Vector2(680, 32), FontStyle.Italic);
            hint.color = Accent;

            // Рецепты — справа, строки строятся при открытии (у разных верстаков свои рецепты)
            Label(panel.transform, "Рецепты", 22, new Vector2(300, 238), new Vector2(360, 30), FontStyle.Normal).color = Muted;
            recipeArea = new GameObject("Recipes", typeof(RectTransform)).GetComponent<RectTransform>();
            recipeArea.SetParent(panel.transform, false);
            recipeArea.anchoredPosition = new Vector2(300, 120);

            // Инвентарь: 8 ячеек
            Box(panel.transform, "InvLine", PanelEdge, new Vector2(0, -92), new Vector2(960, 2));
            Label(panel.transform, "Инвентарь — кликните, чтобы положить на верстак", 22, new Vector2(-170, -118), new Vector2(620, 30), FontStyle.Normal).color = Muted;
            inventorySlots = new SlotView[PlayerInventory.SlotCount];
            for (int i = 0; i < inventorySlots.Length; i++)
            {
                int stack = i;
                inventorySlots[i] = MakeSlot(panel.transform, new Vector2(-434 + i * 124, -212), 112, InvSlot, () => ToGrid(stack), false);
            }
            Label(panel.transform, $"[{GameInput.KeyName(GameAction.Interact)}] или [Esc] — закрыть", 21, new Vector2(0, -318),
                new Vector2(600, 32), FontStyle.Normal).color = Muted;
        }

        // Строки рецептов: [иконка] + [иконка] = [иконка] и название результата
        void BuildRecipes()
        {
            foreach (Transform c in recipeArea) Destroy(c.gameObject);
            recipeRows.Clear();
            for (int i = 0; i < bench.recipes.Length; i++)
            {
                var r = bench.recipes[i];
                var row = Box(recipeArea, "Recipe", InvSlot, new Vector2(0, -i * 92), new Vector2(380, 82));
                RecipeIcon(row.transform, IconOf(r.first), NameOf(r.first), new Vector2(-150, 6));
                Label(row.transform, "+", 30, new Vector2(-104, 6), new Vector2(30, 40), FontStyle.Bold).color = Muted;
                RecipeIcon(row.transform, IconOf(r.second), NameOf(r.second), new Vector2(-58, 6));
                Label(row.transform, "=", 30, new Vector2(-12, 6), new Vector2(30, 40), FontStyle.Bold).color = Muted;
                RecipeIcon(row.transform, r.result != null ? r.result.icon : null, "", new Vector2(34, 6));
                var name = Label(row.transform, r.result != null ? r.result.displayName : "?", 18, new Vector2(124, 6), new Vector2(150, 60), FontStyle.Bold);
                name.alignment = TextAnchor.MiddleLeft;
                recipeRows.Add((r, row));
            }
        }

        void RecipeIcon(Transform parent, Sprite icon, string tooltip, Vector2 pos)
        {
            var frame = Box(parent, "Icon", GridSlot, pos, new Vector2(52, 52));
            var img = Box(frame.transform, "Img", Color.white, Vector2.zero, new Vector2(48, 48));
            img.sprite = icon;
            img.preserveAspect = true;
            img.enabled = icon != null;
            if (icon == null) Label(frame.transform, tooltip, 11, Vector2.zero, new Vector2(52, 52), FontStyle.Normal);
        }

        SlotView MakeSlot(Transform parent, Vector2 pos, float size, Color color, UnityEngine.Events.UnityAction onClick, bool withPlus)
        {
            var v = new SlotView { frame = Box(parent, "Slot", color, pos, new Vector2(size, size)) };
            var outline = v.frame.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.08f, 0.08f, 0.1f);
            outline.effectDistance = new Vector2(2, -2);
            var button = v.frame.gameObject.AddComponent<Button>();
            button.targetGraphic = v.frame;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.3f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.85f);
            colors.colorMultiplier = 1.4f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            v.icon = Box(v.frame.transform, "Icon", Color.white, new Vector2(0, size * 0.1f), new Vector2(size * 0.66f, size * 0.66f));
            v.icon.preserveAspect = true;
            v.icon.enabled = false;
            v.name = Label(v.frame.transform, "", Mathf.RoundToInt(size * 0.13f), new Vector2(0, -size * 0.36f), new Vector2(size - 6, size * 0.26f), FontStyle.Normal);
            v.name.resizeTextForBestFit = true;
            v.name.resizeTextMinSize = 9;
            v.name.resizeTextMaxSize = Mathf.RoundToInt(size * 0.13f);
            v.count = Label(v.frame.transform, "", Mathf.RoundToInt(size * 0.17f), new Vector2(size * 0.3f, size * 0.36f), new Vector2(size * 0.4f, size * 0.24f), FontStyle.Bold);
            v.count.color = Accent;
            v.plus = Label(v.frame.transform, withPlus ? "+" : "", Mathf.RoundToInt(size * 0.4f), Vector2.zero, new Vector2(size, size), FontStyle.Normal);
            v.plus.color = new Color(1f, 1f, 1f, 0.18f);
            return v;
        }

        static Image Box(Transform parent, string name, Color color, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        Text Label(Transform parent, string text, int size, Vector2 pos, Vector2 boxSize, FontStyle style)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = boxSize;
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.raycastTarget = false;
            return t;
        }
    }
}
