using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HouseCreators
{
    // Висит на игроке. Пару раз в секунду отправляет прогресс в Achievements (предметы, высота, этап прохождения,
    // метры по верёвкам), а игровые события (GameEvents) переводит в достижения. Открылось новое — всплывашка сверху.
    public class AchievementTracker : MonoBehaviour
    {
        public float interval = 0.5f;
        public float speedrunSeconds = 20f * 60f;

        PlayerInventory inventory;
        CapsuleMachine machine;
        TinyPlayerController controller;
        int totalItems;
        float nextReport;
        float climbReported;

        CanvasGroup toast;
        Text toastText;
        float toastUntil;

        void Awake()
        {
            BuildToast();
        }

        void OnEnable()
        {
            GameEvents.Happened += OnEvent;
            Achievements.Unlocked += ShowToast;
        }

        void OnDisable()
        {
            GameEvents.Happened -= OnEvent;
            Achievements.Unlocked -= ShowToast;
        }

        void Start()
        {
            inventory = GetComponent<PlayerInventory>();
            controller = GetComponent<TinyPlayerController>();
            machine = FindFirstObjectByType<CapsuleMachine>();
            totalItems = FindableItems();
        }

        // Сколько предметов можно найти на уровне: и спрятанные (шестерёнки, призы автомата), но без
        // результатов крафта — их не находят, а собирают на верстаке
        public static int FindableItems()
        {
            var crafted = new HashSet<Pickup>();
            foreach (var bench in FindObjectsByType<Workbench>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var r in bench.recipes) if (r.result != null) crafted.Add(r.result);
            int n = 0;
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!crafted.Contains(p)) n++;
            return n;
        }

        void Update()
        {
            UpdateToast();
            if (Time.unscaledTime < nextReport) return;
            nextReport = Time.unscaledTime + interval;

            Achievements.ReportItems(inventory.CollectedTotal, totalItems);
            Achievements.ReportHeight(transform.position.y);
            if (machine != null) Achievements.ReportProgress(Progress(machine));

            // Метры по верёвкам — в реальных метрах, как высота
            if (controller != null && controller.ClimbedTotal - climbReported > 0.01f)
            {
                Achievements.Add("ach_climb", (controller.ClimbedTotal - climbReported) / Achievements.WorldScale);
                climbReported = controller.ClimbedTotal;
            }
        }

        void OnEvent(string id)
        {
            switch (id)
            {
                case "respawn": Achievements.Add("ach_respawns", 1); break;
                case "respawn_shredder": Achievements.Complete("ach_shredder"); break;
                case "respawn_mousetrap": Achievements.Complete("ach_mousetrap"); break;
                case "respawn_dark": Achievements.Complete("ach_dark"); break;
                case "respawn_rat": Achievements.Complete("ach_rat"); break;
                case "rat_trapped": Achievements.Complete("ach_ratcatcher"); break;
                case "plane_ride": Achievements.Add("ach_flights", 1); break;
                case "gum_eaten": Achievements.Add("ach_gum", 1); break;
                case "gumball_empty": Achievements.Complete("ach_gumball"); break;
                case "craft_all": Achievements.Complete("ach_craft"); break;
                case "mechanism_fixed": Achievements.Complete("ach_mechanism"); break;
                case "rathole": Achievements.Complete("ach_rathole"); break;
                case "game_finished":
                    if (machine != null) Achievements.ReportProgress(1f);
                    if (GameEvents.Count("respawn") == 0) Achievements.Complete("ach_flawless");
                    // Время всего прохождения: до загрузки сохранения + с загрузки
                    if (SaveSystem.LoadedRunTime + Time.timeSinceLevelLoad <= speedrunSeconds) Achievements.Complete("ach_speed");
                    break;
            }
        }

        // 80% — батарейки в отсеке, 90% — машина включена, 100% — игрок вырос
        static float Progress(CapsuleMachine m)
        {
            if (m.State == CapsuleState.Finished) return 1f;
            float batteries = m.bay != null && m.bay.slots.Length > 0 ? (float)m.bay.Filled / m.bay.slots.Length : 0f;
            return batteries * 0.8f + (m.IsPowered || m.State == CapsuleState.Running ? 0.1f : 0f);
        }

        // ---------- Всплывашка «Достижение открыто» ----------

        void ShowToast(Achievements.Def def)
        {
            toastText.text = $"Достижение открыто!\n<b>{def.title}</b>";
            toastUntil = Time.unscaledTime + 4f;
        }

        void UpdateToast()
        {
            float target = Time.unscaledTime < toastUntil && !GamePause.IsPaused ? 1f : 0f;
            toast.alpha = Mathf.MoveTowards(toast.alpha, target, Time.unscaledDeltaTime * 4f);
        }

        void BuildToast()
        {
            var canvasGo = new GameObject("AchievementToast", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            toast = canvasGo.GetComponent<CanvasGroup>();
            toast.alpha = 0f;
            toast.blocksRaycasts = false;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image), typeof(Outline));
            panel.transform.SetParent(canvasGo.transform, false);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0, -40);
            rt.sizeDelta = new Vector2(560, 110);
            var image = panel.GetComponent<Image>();
            image.color = new Color(0.08f, 0.1f, 0.14f, 0.88f);
            image.raycastTarget = false;
            panel.GetComponent<Outline>().effectColor = new Color(1f, 0.8f, 0.3f, 0.9f);

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(panel.transform, false);
            var trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            toastText = textGo.GetComponent<Text>();
            toastText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            toastText.fontSize = 30;
            toastText.alignment = TextAnchor.MiddleCenter;
            toastText.color = new Color(1f, 0.88f, 0.55f);
            toastText.supportRichText = true;
            toastText.raycastTarget = false;
        }
    }
}
