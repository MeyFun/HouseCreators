using UnityEngine;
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

        public PlayerInventory Inventory { get; private set; }

        TinyPlayerController controller;
        GameObject panel;
        Text label;
        GameObject crosshair;
        string message;
        float messageUntil;

        void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            Inventory = GetComponent<PlayerInventory>();
            controller = GetComponent<TinyPlayerController>();
            BuildUI();
        }

        void Update()
        {
            // На паузе меню рисуется через камеру, а эта плашка — поверх всего: прячем её, чтобы не закрывала меню
            if (GamePause.IsPaused)
            {
                panel.SetActive(false);
                crosshair.SetActive(false);
                return;
            }

            // Пока открыт радиальный инвентарь (камера заблокирована), прицел и подсказки не нужны
            bool menuOpen = controller != null && controller.lookLocked || GamePause.IsPaused;
            Interactable target = canInteract && !menuOpen ? FindTarget() : null;
            string action = target != null ? target.GetAction(this) : "";
            // Навёл прицел на новую вещь — событие «see_<тип>» (журнал задач: «дошёл до мышеловки» и т. п.)
            if (target != lastSeen)
            {
                lastSeen = target;
                if (target != null) GameEvents.Raise("see_" + target.GetType().Name);
            }

            // Съедобное в руке (жвачка): если прицел ни на что не наведён, E — съесть
            var edible = action.Length == 0 && canInteract && !menuOpen && Inventory != null && Inventory.Held != null
                ? Inventory.Held.GetComponent<Edible>() : null;

            if (action.Length > 0 && GameInput.Pressed(GameAction.Interact))
                target.Interact(this);
            else if (edible != null && target == null && GameInput.Pressed(GameAction.Interact))
            {
                edible.Eat(this);
                edible = null;
            }

            crosshair.SetActive(canInteract && !menuOpen);
            if (Time.time < messageUntil) Show(message);
            else if (target != null) Show(PromptFor(target));
            else if (edible != null) Show($"{edible.verb} {Inventory.Held.displayName.ToLower()}? [{GameInput.KeyName(GameAction.Interact)}]");
            else panel.SetActive(false);
        }

        // Сообщение поверх подсказок (например, «Сначала нажмите кнопку»). seconds = Infinity — до конца игры.
        public void ShowMessage(string text, float seconds)
        {
            message = text;
            messageUntil = Time.time + seconds;
        }

        // Убрать сообщение и плашку (например, перед началом кинематографической вставки)
        public void ClearMessage()
        {
            messageUntil = 0f;
            if (panel != null) panel.SetActive(false);
        }

        Interactable lastSeen;

        Interactable FindTarget()
        {
            var ray = new Ray(viewCamera.transform.position, viewCamera.transform.forward);
            if (!Physics.Raycast(ray, out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return null;
            return hit.collider.GetComponentInParent<Interactable>();
        }

        string PromptFor(Interactable target)
        {
            string action = target.GetAction(this);
            string second = action.Length > 0 ? $"{action}? [{GameInput.KeyName(GameAction.Interact)}]" : target.GetStatus(this);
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
