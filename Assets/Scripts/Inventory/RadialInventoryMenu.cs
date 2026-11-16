using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseCreators
{
    // Радиальный инвентарь (ЛР2): зажать клавишу инвентаря (по умолчанию Q) — открыть кольцо из 8 секторов,
    // движением мыши выбрать сектор, отпустить — предмет из сектора оказывается в руках. Пустой сектор — убрать предмет из рук, центр — ничего не менять.
    // Пока меню открыто, камера не вращается: мышь двигает указатель выбора.
    public class RadialInventoryMenu : MonoBehaviour
    {
        public float radius = 240f;    // внешний радиус кольца, пиксели при 1080p
        public float deadZone = 45f;    // указатель ближе к центру — ничего не выбрано

        const int Sectors = PlayerInventory.SlotCount;
        const float SectorAngle = 360f / Sectors;

        PlayerInventory inventory;
        TinyPlayerController controller;
        GameObject root;
        RectTransform highlight;
        Text[] slotLabels;
        Text[] slotCounts;
        Image[] slotIcons;
        Text centerLabel;
        Vector2 pointer;
        int selected = -1;
        bool open;

        void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            controller = GetComponent<TinyPlayerController>();
            BuildUI();
            root.SetActive(false);
        }

        void Update()
        {
            if (controller.movementLocked || GamePause.IsPaused)
            {
                Close(false);
                return;
            }

            if (GameInput.Pressed(GameAction.Inventory)) Open();
            if (!open) return;

            var mouse = Mouse.current;
            if (mouse != null) pointer = Vector2.ClampMagnitude(pointer + mouse.delta.ReadValue(), radius);
            selected = pointer.magnitude < deadZone ? -1 : SectorOf(pointer);
            Refresh();

            if (GameInput.Released(GameAction.Inventory)) Close(true);
        }

        void Open()
        {
            open = true;
            pointer = Vector2.zero;
            selected = -1;
            controller.lookLocked = true;
            root.SetActive(true);
            Refresh();
        }

        void Close(bool apply)
        {
            if (!open) return;
            open = false;
            controller.lookLocked = false;
            root.SetActive(false);
            if (apply && selected >= 0) inventory.Hold(selected);
        }

        // Сектор 0 — сверху, дальше по часовой стрелке
        static int SectorOf(Vector2 p)
        {
            float angle = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
            return Mathf.FloorToInt(Mathf.Repeat(angle + SectorAngle * 0.5f, 360f) / SectorAngle);
        }

        void Refresh()
        {
            var stacks = inventory.Stacks;
            for (int i = 0; i < Sectors; i++)
            {
                bool has = i < stacks.Count;
                slotLabels[i].text = has ? stacks[i].displayName : "";
                slotCounts[i].text = has ? "×" + stacks[i].items.Count : "";
                slotIcons[i].sprite = has ? stacks[i].icon : null;
                slotIcons[i].enabled = has && stacks[i].icon != null;
            }

            highlight.gameObject.SetActive(selected >= 0);
            if (selected >= 0) highlight.localRotation = Quaternion.Euler(0f, 0f, SectorAngle * 0.5f - selected * SectorAngle);

            if (selected < 0) centerLabel.text = "Наведите на предмет\nи отпустите " + GameInput.KeyName(GameAction.Inventory);
            else if (selected < stacks.Count) centerLabel.text = "Взять:\n" + stacks[selected].displayName;
            else centerLabel.text = "Пустые руки";
        }

        // ---------- Интерфейс: тёмное кольцо с белыми краями, разделители, подсветка выбранного сектора ----------

        void BuildUI()
        {
            root = new GameObject("InventoryUI", typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            const float inner = 0.5f;
            var size = Vector2.one * radius * 2f;
            NewImage(root.transform, "Ring", RingSprite(512, inner, true), new Color(1f, 1f, 1f, 1f), size);

            var hl = NewImage(root.transform, "Highlight", RingSprite(512, inner, false), new Color(1f, 0.78f, 0.3f, 0.45f), size);
            hl.type = Image.Type.Filled;
            hl.fillMethod = Image.FillMethod.Radial360;
            hl.fillOrigin = (int)Image.Origin360.Top;
            hl.fillClockwise = true;
            hl.fillAmount = 1f / Sectors;
            highlight = hl.rectTransform;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            slotLabels = new Text[Sectors];
            slotCounts = new Text[Sectors];
            slotIcons = new Image[Sectors];
            float labelRadius = radius * (1f + inner) * 0.5f;
            for (int i = 0; i < Sectors; i++)
            {
                // Разделитель на границе секторов
                var line = NewImage(root.transform, "Divider_" + i, null, new Color(1f, 1f, 1f, 0.7f), new Vector2(2f, radius * (1f - inner)));
                float edge = (i + 0.5f) * SectorAngle;
                line.rectTransform.anchoredPosition = Polar(edge, labelRadius);
                line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -edge);

                // Иконка предмета, количество в её углу, под ней название
                var at = Polar(i * SectorAngle, labelRadius);
                slotIcons[i] = NewImage(root.transform, "Icon_" + i, null, Color.white, new Vector2(64, 64));
                slotIcons[i].rectTransform.anchoredPosition = at + new Vector2(0, 20);
                slotIcons[i].preserveAspect = true;

                slotCounts[i] = NewText(root.transform, "Count_" + i, font, 18, new Vector2(50, 24));
                slotCounts[i].rectTransform.anchoredPosition = at + new Vector2(32, -4);
                slotCounts[i].alignment = TextAnchor.MiddleLeft;
                slotCounts[i].fontStyle = FontStyle.Bold;
                slotCounts[i].gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

                // Сектор узкий (~135 px): длинное название переносится на 2 строки и при нужде уменьшается
                slotLabels[i] = NewText(root.transform, "Slot_" + i, font, 18, new Vector2(124, 40));
                slotLabels[i].rectTransform.anchoredPosition = at + new Vector2(0, -34);
                slotLabels[i].lineSpacing = 0.9f;
                slotLabels[i].resizeTextForBestFit = true;
                slotLabels[i].resizeTextMinSize = 12;
                slotLabels[i].resizeTextMaxSize = 18;
            }
            centerLabel = NewText(root.transform, "Center", font, 24, new Vector2(radius * inner * 1.9f, 90));
        }

        static Vector2 Polar(float degFromTop, float r) =>
            new Vector2(Mathf.Sin(degFromTop * Mathf.Deg2Rad), Mathf.Cos(degFromTop * Mathf.Deg2Rad)) * r;

        // Кольцо от inner до 1 (доли радиуса). outline — тёмная заливка с белыми краями, иначе сплошное белое.
        static Sprite RingSprite(int size, float inner, bool outline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f, px = 1f / c, edge = 3f * px;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x - c, y - c).magnitude / c;
                // Плавные края кольца шириной в один пиксель
                float inside = Mathf.Clamp01((r - inner) / px + 0.5f) * Mathf.Clamp01((1f - r) / px + 0.5f);
                Color col = Color.white;
                if (outline)
                {
                    bool nearEdge = r - inner < edge || 1f - r < edge;
                    col = nearEdge ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.05f, 0.05f, 0.06f, 0.6f);
                }
                col.a *= inside;
                pixels[y * size + x] = col;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Image NewImage(Transform parent, string name, Sprite sprite, Color color, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            image.rectTransform.sizeDelta = size;
            return image;
        }

        static Text NewText(Transform parent, string name, Font font, int fontSize, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.rectTransform.sizeDelta = size;
            return text;
        }
    }
}
