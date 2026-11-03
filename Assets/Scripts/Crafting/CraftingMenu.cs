using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Окно крафта у верстака (ЛР2): сетка 2×2 для деталей, стрелка и ячейка результата, ниже — инвентарь.
    // Клик по предмету в инвентаре — кладёт один в сетку; клик по ячейке сетки — возвращает в инвентарь;
    // если две детали в сетке подходят под рецепт — в ячейке результата появляется предмет, клик — скрафтить.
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

        GameObject root;
        Text[] inventoryLabels;
        Text[] gridLabels;
        Text resultLabel;
        Text hint;
        Text recipeList;
        int openedFrame = -1;
        Font font;

        static readonly Color Panel = new Color(0.58f, 0.6f, 0.62f, 0.97f);
        static readonly Color SlotLight = new Color(0.93f, 0.94f, 0.95f);
        static readonly Color SlotDark = new Color(0.22f, 0.24f, 0.27f);
        static readonly Color Ink = new Color(0.12f, 0.13f, 0.15f);

        void Awake()
        {
            controller = GetComponent<TinyPlayerController>();
            interactor = GetComponent<PlayerInteractor>();
            inventory = GetComponent<PlayerInventory>();
            BuildUI();
            root.SetActive(false);
        }

        void OnDestroy() => IsOpen = false;

        public void Open(Workbench workbench)
        {
            if (IsOpen) return;
            IsOpen = true;
            bench = workbench;
            openedFrame = Time.frameCount;
            inventory.Hold(-1);   // предмет из рук убираем — он может понадобиться в сетке
            controller.movementLocked = controller.lookLocked = true;
            interactor.canInteract = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            recipeList.text = "Рецепты:\n" + string.Join("\n", bench.recipes.Select(r =>
                $"{NameOf(r.first)} + {NameOf(r.second)} = {r.result.displayName}"));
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
            Refresh();
        }

        void FromGrid(int slot)
        {
            if (slot >= grid.Count) return;
            inventory.Add(grid[slot], false);
            grid.RemoveAt(slot);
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
            Refresh();
        }

        // Рецепт подходит, когда в сетке ровно две его детали
        Recipe CurrentRecipe()
        {
            if (bench == null || grid.Count != 2) return null;
            return bench.recipes.FirstOrDefault(r => r.result != null && !r.crafted && r.Matches(grid[0].itemId, grid[1].itemId));
        }

        void Refresh()
        {
            var stacks = inventory.Stacks;
            for (int i = 0; i < inventoryLabels.Length; i++)
                inventoryLabels[i].text = i < stacks.Count ? $"{stacks[i].displayName}\n×{stacks[i].items.Count}" : "";
            for (int i = 0; i < gridLabels.Length; i++)
                gridLabels[i].text = i < grid.Count ? grid[i].displayName : "";

            var recipe = CurrentRecipe();
            resultLabel.text = recipe != null ? recipe.result.displayName : "";
            if (recipe != null) hint.text = "Нажмите на результат, чтобы собрать";
            else if (grid.Count > 0 && !hint.text.StartsWith("Готово")) hint.text = "Такого рецепта нет";
            else if (grid.Count == 0 && !hint.text.StartsWith("Готово")) hint.text = "Нажмите на деталь в инвентаре";
        }

        // Название детали по её id: из инвентаря или с любого такого предмета в сцене (в том числе спрятанного)
        string NameOf(string id)
        {
            var stack = inventory.Stacks.FirstOrDefault(s => s.id == id);
            if (stack != null) return stack.displayName;
            var item = FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(p => p.itemId == id);
            return item != null ? item.displayName : id;
        }

        // ---------- Интерфейс: серая панель как в макете ЛР2 ----------

        void BuildUI()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root = new GameObject("CraftingUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var dim = Box(root.transform, "Dim", new Color(0, 0, 0, 0.45f), Vector2.zero, Vector2.zero);
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;

            var panel = Box(root.transform, "Panel", Panel, Vector2.zero, new Vector2(900, 640));
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.2f, 0.21f, 0.23f);
            outline.effectDistance = new Vector2(4, -4);

            Label(panel.transform, "ВЕРСТАК", 40, new Vector2(0, 275), new Vector2(700, 60), FontStyle.Bold);

            // Сетка 2×2
            gridLabels = new Text[GridSize];
            for (int i = 0; i < GridSize; i++)
            {
                int slot = i;
                var cell = Slot(panel.transform, new Vector2(-330 + (i % 2) * 112, 145 - (i / 2) * 112), 100, SlotLight, () => FromGrid(slot));
                gridLabels[i] = Label(cell.transform, "", 17, Vector2.zero, new Vector2(96, 96), FontStyle.Normal);
            }
            Label(panel.transform, "→", 70, new Vector2(-90, 89), new Vector2(120, 100), FontStyle.Bold);
            var result = Slot(panel.transform, new Vector2(40, 89), 130, SlotLight, Craft);
            resultLabel = Label(result.transform, "", 19, Vector2.zero, new Vector2(126, 126), FontStyle.Bold);
            hint = Label(panel.transform, "", 22, new Vector2(-150, -10), new Vector2(520, 36), FontStyle.Italic);

            recipeList = Label(panel.transform, "", 20, new Vector2(275, 105), new Vector2(300, 200), FontStyle.Normal);
            recipeList.alignment = TextAnchor.UpperLeft;

            // Инвентарь: 8 тёмных ячеек
            Label(panel.transform, "Инвентарь", 26, new Vector2(-330, -95), new Vector2(200, 36), FontStyle.Normal);
            inventoryLabels = new Text[PlayerInventory.SlotCount];
            for (int i = 0; i < inventoryLabels.Length; i++)
            {
                int stack = i;
                var slot = Slot(panel.transform, new Vector2(-385 + i * 110, -180), 100, SlotDark, () => ToGrid(stack));
                inventoryLabels[i] = Label(slot.transform, "", 16, Vector2.zero, new Vector2(96, 96), FontStyle.Normal);
                inventoryLabels[i].color = Color.white;
            }
            Label(panel.transform, $"[{GameInput.KeyName(GameAction.Interact)}] или [Esc] — закрыть", 24, new Vector2(0, -280),
                new Vector2(600, 40), FontStyle.Normal);
        }

        Image Slot(Transform parent, Vector2 pos, float size, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var slot = Box(parent, "Slot", color, pos, new Vector2(size, size));
            var outline = slot.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.15f, 0.15f, 0.17f);
            outline.effectDistance = new Vector2(2, -2);
            var button = slot.gameObject.AddComponent<Button>();
            button.targetGraphic = slot;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.85f, 0.92f, 1f);
            colors.pressedColor = new Color(0.7f, 0.75f, 0.8f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            return slot;
        }

        static Image Box(Transform parent, string name, Color color, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return go.GetComponent<Image>();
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
            t.color = Ink;
            t.raycastTarget = false;
            return t;
        }
    }
}
