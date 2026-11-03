using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseCreators
{
    // Читы для разработчика: работают только в редакторе и в Development-сборке (в обычной сборке выключены).
    //  F3 — полёт сквозь стены: летим куда смотрим, Space/Shift — вверх/вниз, Ctrl — быстрее; повторное F3 — выключить.
    // Новые читы добавлять сюда же, на свободные F-клавиши.
    public class AdminCheats : MonoBehaviour
    {
        TinyPlayerController controller;
        GameObject flyLabel;

        void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            controller = GetComponent<TinyPlayerController>();
            BuildUI();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || GamePause.IsPaused || CraftingMenu.IsOpen) return;

            if (keyboard.f3Key.wasPressedThisFrame) controller.SetFlying(!controller.Flying);
            flyLabel.SetActive(controller.Flying);
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("AdminUI", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            flyLabel = new GameObject("FlyLabel", typeof(RectTransform), typeof(Text), typeof(Shadow));
            flyLabel.transform.SetParent(canvasGo.transform, false);
            var rt = flyLabel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24, -20);
            rt.sizeDelta = new Vector2(900, 40);
            var text = flyLabel.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 26;
            text.color = new Color(1f, 0.85f, 0.3f);
            text.text = $"ПОЛЁТ (F3 — выкл.)   {GameInput.KeyName(GameAction.Jump)} / {GameInput.KeyName(GameAction.Crouch)} — вверх / вниз, " +
                        $"{GameInput.KeyName(GameAction.Run)} — быстрее";
            text.raycastTarget = false;
            flyLabel.SetActive(false);
        }
    }
}
