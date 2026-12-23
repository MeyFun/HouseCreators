using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Выносливость (ЛР2, ЛР4): бег тратит запас, без нагрузки он восстанавливается.
    // Запас кончился — бежать нельзя, пока не восстановится доля recoverShare. Значения — из таблицы баланса ЛР4
    // (запас 8 ед., расход 1 ед./с). Полоса внизу экрана появляется при нагрузке и гаснет, когда запас полон.
    public class PlayerStamina : MonoBehaviour
    {
        public float max = 8f;
        public float runDrain = 1f;          // ед. в секунду бега
        public float regen = 2f;             // ед. в секунду отдыха
        public float regenDelay = 0.8f;      // пауза после нагрузки, прежде чем силы начнут возвращаться
        [Range(0f, 1f)] public float recoverShare = 0.3f;

        public float Current { get; private set; }
        public float Ratio => Current / max;
        public bool Exhausted { get; private set; }
        public bool CanRun => !Exhausted && Current > 0f;
        // Жвачка: несколько секунд выносливость не тратится
        public bool Boosted => Time.time < boostUntil;

        float lastDrain = -10f;
        float boostUntil = -1f;
        CanvasGroup group;
        Image fill;
        Image frame;
        Sprite normalFill, goldFill;
        float visibleUntil;

        void Awake()
        {
            Current = max;
            BuildUI();
        }

        // Баланс из таблицы (BalanceLoader): новый запас, полный с начала уровня
        public void SetMax(float value)
        {
            max = Mathf.Max(0.1f, value);
            Current = max;
        }

        // Вызывает контроллер каждый кадр бега
        public void Drain(float amount)
        {
            if (Boosted) return;
            Current = Mathf.Max(0f, Current - amount);
            lastDrain = Time.time;
            if (Current <= 0f) Exhausted = true;
        }

        // Бесконечная выносливость на seconds секунд: запас сразу полный, бег и лазание его не тратят
        public void Boost(float seconds)
        {
            boostUntil = Time.time + seconds;
            Current = max;
            Exhausted = false;
            visibleUntil = boostUntil;
        }

        void Update()
        {
            if (Boosted) Current = max;
            if (Time.time - lastDrain > regenDelay)
                Current = Mathf.Min(max, Current + regen * Time.deltaTime);
            if (Exhausted && Ratio >= recoverShare) Exhausted = false;
            UpdateUI();
        }

        // ---------- Полоса: тёмная подложка, градиент красный → жёлтый → зелёный, заполнение = запас ----------

        void UpdateUI()
        {
            bool busy = Current < max - 0.01f;
            if (busy) visibleUntil = Time.time + 1f;
            float target = GamePause.IsPaused || Time.time > visibleUntil ? 0f : 1f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 3f);

            fill.fillAmount = Ratio;
            // Под жвачкой полоса целиком золотая (свой золотой градиент) и слегка мерцает;
            // без сил обычная полоса пульсирует — бег недоступен
            if (Boosted)
            {
                fill.sprite = goldFill;
                fill.color = Color.Lerp(Color.white, new Color(1f, 0.95f, 0.75f), 0.5f + 0.5f * Mathf.Sin(Time.time * 6f));
                frame.color = new Color(1f, 0.86f, 0.38f, 0.95f);
                visibleUntil = Mathf.Max(visibleUntil, Time.time + 0.5f);
            }
            else
            {
                fill.sprite = normalFill;
                fill.color = Exhausted ? new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Sin(Time.time * 10f)) : Color.white;
                frame.color = new Color(1f, 1f, 1f, 0.85f);
            }
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("StaminaUI", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = canvasGo.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            frame = NewImage(canvasGo.transform, "Frame", null, new Color(1f, 1f, 1f, 0.85f));
            var rt = frame.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.1f);
            rt.sizeDelta = new Vector2(424, 22);

            var back = NewImage(frame.transform, "Back", null, new Color(0.05f, 0.07f, 0.09f, 0.85f));
            Inset(back.rectTransform, 2f);

            normalFill = GradientSprite();
            goldFill = GoldGradientSprite();
            fill = NewImage(frame.transform, "Fill", normalFill, Color.white);
            Inset(fill.rectTransform, 3f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
        }

        static Image NewImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static void Inset(RectTransform rt, float pixels)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pixels, pixels);
            rt.offsetMax = new Vector2(-pixels, -pixels);
        }

        static Sprite GradientSprite()
        {
            const int width = 256;
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var red = new Color(0.9f, 0.2f, 0.15f);
            var yellow = new Color(0.95f, 0.8f, 0.2f);
            var green = new Color(0.3f, 0.85f, 0.35f);
            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f);
                tex.SetPixel(x, 0, t < 0.5f ? Color.Lerp(red, yellow, t * 2f) : Color.Lerp(yellow, green, (t - 0.5f) * 2f));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, 1), new Vector2(0.5f, 0.5f));
        }

        // Золотая полоса на время жвачки: от тёплого оранжево-золотого к светлому золоту
        static Sprite GoldGradientSprite()
        {
            const int width = 256;
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var deep = new Color(0.95f, 0.65f, 0.1f);
            var light = new Color(1f, 0.95f, 0.5f);
            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f);
                tex.SetPixel(x, 0, Color.Lerp(deep, light, t));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, 1), new Vector2(0.5f, 0.5f));
        }
    }
}
