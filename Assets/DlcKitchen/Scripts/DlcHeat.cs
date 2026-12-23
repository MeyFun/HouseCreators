using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators.Dlc
{
    // Шкала нагрева (DLC «Кухня»): в пару она растёт, без пара — остывает.
    // Дошла до максимума — перегрев и возврат на старт.
    public class DlcHeat : MonoBehaviour
    {
        public float max = 100f;
        public float coolPerSecond = 26f;
        public float level;
        public float lastSteamTime = -10f;

        CanvasGroup group;
        Image fill;
        float overheatAt;
        PlayerInteractor interactor;
        TinyPlayerController player;

        public float Ratio => Mathf.Clamp01(level / max);

        void Awake()
        {
            BuildUI();
        }

        public void Add(float amount)
        {
            if (Time.time < overheatAt) return;
            level = Mathf.Clamp(level + amount, 0f, max);
            lastSteamTime = Time.time;
            UpdateUI();
            if (level >= max - 0.01f) Overheat();
        }

        public void ResetHeat()
        {
            level = 0f;
            lastSteamTime = -10f;
            UpdateUI();
        }

        void Update()
        {
            if (Time.time < overheatAt)
            {
                UpdateUI();   // даже во время паузы перегрева плавно скрываем шкалу
                return;
            }
            if (Time.time - lastSteamTime > 0.25f && level > 0f)
                level = Mathf.Max(0f, level - coolPerSecond * Time.deltaTime);
            UpdateUI();
        }

        void Overheat()
        {
            if (interactor == null) interactor = FindFirstObjectByType<PlayerInteractor>();
            if (player == null) player = FindFirstObjectByType<TinyPlayerController>();
            overheatAt = Time.time + 1.5f;
            if (interactor != null) interactor.ShowMessage("Перегрев! Нельзя долго стоять в пару", 3f);
            if (player != null) player.Respawn("heat");
            level = 0f;
            lastSteamTime = -10f;
            UpdateUI();
        }

        void UpdateUI()
        {
            if (group == null) return;
            group.alpha = Mathf.MoveTowards(group.alpha, level > 0.5f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (fill != null) fill.fillAmount = Ratio;
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("DlcHeatUI", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.GetComponent<Canvas>().sortingOrder = 5;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = canvasGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(canvasGo.transform, false);
            var label = labelGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 28;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = new Color(1f, 0.92f, 0.78f);
            label.text = "Нагрев";
            var lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.215f);
            lrt.sizeDelta = new Vector2(260, 36);

            var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(canvasGo.transform, false);
            var fi = frame.GetComponent<Image>();
            fi.color = new Color(1f, 1f, 1f, 0.85f);
            fi.raycastTarget = false;
            var rt = frame.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.17f);
            rt.sizeDelta = new Vector2(424, 22);

            var back = NewImage(frame.transform, "Back", new Color(0.05f, 0.07f, 0.09f, 0.85f));
            Inset(back.rectTransform, 2f);

            fill = NewImage(frame.transform, "Fill", Color.white);
            fill.sprite = GradientSprite();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            Inset(fill.rectTransform, 3f);
        }

        static Image NewImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static void Inset(RectTransform rt, float pixels)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pixels, pixels);
            rt.offsetMax = new Vector2(-pixels, -pixels);
        }

        // Градиент жёлтый → оранжевый → красный
        static Sprite GradientSprite()
        {
            const int width = 256;
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var yellow = new Color(0.98f, 0.86f, 0.25f);
            var orange = new Color(1f, 0.55f, 0.12f);
            var red = new Color(0.9f, 0.12f, 0.1f);
            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f);
                tex.SetPixel(x, 0, t < 0.5f ? Color.Lerp(yellow, orange, t * 2f) : Color.Lerp(orange, red, (t - 0.5f) * 2f));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, 1), new Vector2(0.5f, 0.5f));
        }
    }
}
