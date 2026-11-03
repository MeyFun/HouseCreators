using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Окно крафта у верстака (ЛР2): сетка 2×2 для деталей, стрелка и ячейка результата, ниже — инвентарь.
    // Рецептов пока нет — окно только показывает, что есть в инвентаре. Пока окно открыто, игрок стоит,
    // курсор свободен; закрыть — клавишей взаимодействия (E) или паузы (Esc).
    public class CraftingMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        TinyPlayerController controller;
        PlayerInteractor interactor;
        PlayerInventory inventory;
        GameObject root;
        Text[] inventoryLabels;
        int openedFrame = -1;
        Font font;

        static readonly Color Panel = new Color(0.58f, 0.6f, 0.62f, 0.97f);
        static readonly Color SlotLight = new Color(0.93f, 0.94f, 0.95f);
        static readonly Color SlotDark = new Color(0.22f, 0.24f, 0.27f);

        void Awake()
        {
            controller = GetComponent<TinyPlayerController>();
            interactor = GetComponent<PlayerInteractor>();
            inventory = GetComponent<PlayerInventory>();
            BuildUI();
            root.SetActive(false);
        }

        void OnDestroy() => IsOpen = false;

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            openedFrame = Time.frameCount;
            controller.movementLocked = controller.lookLocked = true;
            interactor.canInteract = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Refresh();
            root.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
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

        // Нижний ряд — инвентарь: название и количество
        void Refresh()
        {
            var stacks = inventory != null ? inventory.Stacks : null;
            for (int i = 0; i < inventoryLabels.Length; i++)
                inventoryLabels[i].text = stacks != null && i < stacks.Count ? $"{stacks[i].displayName}\n×{stacks[i].items.Count}" : "";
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
            var dimRt = dim.rectTransform;
            dimRt.anchorMin = Vector2.zero;
            dimRt.anchorMax = Vector2.one;

            var panel = Box(root.transform, "Panel", Panel, Vector2.zero, new Vector2(760, 620));
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.2f, 0.21f, 0.23f);
            outline.effectDistance = new Vector2(4, -4);

            Label(panel.transform, "ВЕРСТАК", 40, new Vector2(0, 265), new Vector2(700, 60), FontStyle.Bold);

            // Сетка 2×2 для деталей
            for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++)
                Slot(panel.transform, new Vector2(-230 + x * 112, 130 - y * 112), 100, SlotLight);
            Label(panel.transform, "→", 70, new Vector2(10, 74), new Vector2(120, 100), FontStyle.Bold);
            Slot(panel.transform, new Vector2(150, 74), 120, SlotLight);
            Label(panel.transform, "Рецептов пока нет", 26, new Vector2(150, -20), new Vector2(320, 40), FontStyle.Italic);

            // Инвентарь: 8 тёмных ячеек
            Label(panel.transform, "Инвентарь", 26, new Vector2(-280, -105), new Vector2(200, 36), FontStyle.Normal);
            inventoryLabels = new Text[PlayerInventory.SlotCount];
            for (int i = 0; i < inventoryLabels.Length; i++)
            {
                var slot = Slot(panel.transform, new Vector2(-315 + i * 90, -185), 80, SlotDark);
                inventoryLabels[i] = Label(slot.transform, "", 15, Vector2.zero, new Vector2(78, 78), FontStyle.Normal);
                inventoryLabels[i].color = Color.white;
                inventoryLabels[i].horizontalOverflow = HorizontalWrapMode.Overflow;   // «Батарейка» не рвётся по буквам
            }
            Label(panel.transform, $"[{GameInput.KeyName(GameAction.Interact)}] или [Esc] — закрыть", 24, new Vector2(0, -270),
                new Vector2(600, 40), FontStyle.Normal);
        }

        Image Slot(Transform parent, Vector2 pos, float size, Color color)
        {
            var slot = Box(parent, "Slot", color, pos, new Vector2(size, size));
            var outline = slot.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.15f, 0.15f, 0.17f);
            outline.effectDistance = new Vector2(2, -2);
            return slot;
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
            t.color = new Color(0.12f, 0.13f, 0.15f);
            t.raycastTarget = false;
            return t;
        }
    }
}
