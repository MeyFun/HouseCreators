using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseCreators
{
    // Луч из центра камеры ищет Interactable. Нашёл — показывает плашку «Название. Действие? [E]», по E вызывает Interact().
    // Плашка и прицел создаются кодом при старте, чтобы не собирать Canvas вручную в каждой сцене.
    public class PlayerInteractor : MonoBehaviour
    {
        public Camera viewCamera;
        public float reach = 3f;
        public bool canInteract = true;

        GameObject panel;
        Text label;
        GameObject crosshair;
        string message;
        float messageUntil;

        void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            BuildUI();
        }

        void Update()
        {
            Interactable target = canInteract ? FindTarget() : null;

            var keyboard = Keyboard.current;
            if (target != null && target.ActionText.Length > 0 && keyboard != null && keyboard.eKey.wasPressedThisFrame)
                target.Interact(this);

            crosshair.SetActive(canInteract);
            if (Time.time < messageUntil) Show(message);
            else if (target != null) Show(PromptFor(target));
            else panel.SetActive(false);
        }

        // Сообщение поверх подсказок (например, «Сначала нажмите кнопку»). seconds = Infinity — до конца игры.
        public void ShowMessage(string text, float seconds)
        {
            message = text;
            messageUntil = Time.time + seconds;
        }

        Interactable FindTarget()
        {
            var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            if (!Physics.Raycast(ray, out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return null;
            return hit.collider.GetComponentInParent<Interactable>();
        }

        static string PromptFor(Interactable target)
        {
            string second = target.ActionText.Length > 0 ? target.ActionText + "? [E]" : target.StatusText;
            return second.Length > 0 ? target.displayName + ".\n" + second : target.displayName;
        }

        void Show(string text)
        {
            label.text = text;
            panel.SetActive(true);
        }

        // ---------- Интерфейс: прицел-точка и тёмная полупрозрачная плашка чуть ниже центра экрана ----------

        void BuildUI()
        {
            var canvasGo = new GameObject("InteractionUI", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            crosshair = NewImage(canvasGo.transform, "Crosshair", new Color(1f, 1f, 1f, 0.8f));
            var dot = crosshair.GetComponent<RectTransform>();
            dot.anchorMin = dot.anchorMax = new Vector2(0.5f, 0.5f);
            dot.sizeDelta = new Vector2(6, 6);

            panel = NewImage(canvasGo.transform, "Prompt", new Color(0f, 0f, 0f, 0.6f));
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.3f);
            var layout = panel.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 14, 14);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            var fitter = panel.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(panel.transform, false);
            label = textGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 30;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            panel.SetActive(false);
        }

        static GameObject NewImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return go;
        }
    }
}
