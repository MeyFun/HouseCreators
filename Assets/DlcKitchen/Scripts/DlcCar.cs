using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseCreators.Dlc
{
    // Игрушечная машинка в гостиной: кресло, ключ, управление (W/S — газ, A/D — руль),
    // подъём по лестничной деке, подсказка внизу и выход по Пробелу.
    public class DlcCar : MonoBehaviour
    {
        public Transform seatPoint;
        public Transform exitPoint;
        public Transform steeringWheel;
        public GameObject keyVisual;
        public string keyItemId = "dlc_key";
        public string exitHint = "Чтобы вылезти, нажмите на Пробел";
        public string driveHint = "W/S — газ, A/D — руль • Чтобы вылезти, нажмите на Пробел";

        [Header("Езда")]
        public float maxSpeed = 16f;
        public float reverseSpeed = 7f;
        public float acceleration = 14f;
        public float brakeDeceleration = 18f;
        public float turnRate = 110f;
        public float rideHeight = 0.08f;

        public bool HasKey { get; private set; }
        public bool PlayerSeated => seatedPlayer != null;

        TinyPlayerController seatedPlayer;
        CharacterController seatedController;
        GameObject hintRoot;
        Text hintLabel;
        Collider[] ownColliders;
        float savedStandEye, savedCrouchEye;
        float speed;
        float yaw;
        float currentPitch;
        float wheelAngle;

        // Машина собрана вдоль локальной оси +X, поэтому её «нос» — это yaw + 90 градусов
        public float CarYaw => yaw + 90f;

        public bool IsSeated(TinyPlayerController player) => seatedPlayer != null && seatedPlayer == player;

        public bool InsertKey(Pickup held)
        {
            if (HasKey) return false;
            if (held == null || held.itemId != keyItemId) return false;
            HasKey = true;
            if (keyVisual != null) keyVisual.SetActive(true);
            Destroy(held.gameObject);
            return true;
        }

        public void ToggleSeat(TinyPlayerController player)
        {
            if (player == null) return;
            if (seatedPlayer == player) Exit();
            else Sit(player);
        }

        public void Sit(TinyPlayerController player)
        {
            if (player == null || seatedPlayer != null || seatPoint == null) return;
            seatedPlayer = player;
            seatedController = player.GetComponent<CharacterController>();
            if (seatedController != null) seatedController.enabled = false;
            savedStandEye = player.standEyeHeight;
            savedCrouchEye = player.crouchEyeHeight;
            player.standEyeHeight = 1.0f;      // сидя в машинке, камера ниже — видно руль
            player.crouchEyeHeight = 0.85f;
            player.movementLocked = true;
            yaw = transform.eulerAngles.y;
            speed = 0f;
            // на время езды коллайдеры машины выключаем, чтобы не мешали её же лучам
            ownColliders = GetComponentsInChildren<Collider>(true);
            foreach (var c in ownColliders) c.enabled = false;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            player.transform.SetPositionAndRotation(seatPoint.position, Quaternion.Euler(0f, yaw + 90f, 0f));
            ShowHint(true);
        }

        public void Exit()
        {
            if (seatedPlayer == null) return;
            var p = seatedPlayer;
            seatedPlayer = null;
            speed = 0f;
            wheelAngle = 0f;
            if (steeringWheel != null) steeringWheel.localRotation = Quaternion.identity;
            if (ownColliders != null)
                foreach (var c in ownColliders) if (c != null) c.enabled = true;
            Vector3 pos = exitPoint != null ? exitPoint.position : transform.position + transform.forward * -5f;
            if (seatedController != null) seatedController.enabled = true;
            if (savedStandEye > 0f) p.standEyeHeight = savedStandEye;
            if (savedCrouchEye > 0f) p.crouchEyeHeight = savedCrouchEye;
            p.movementLocked = false;
            p.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw + 90f, 0f));
            seatedController = null;
            ShowHint(false);
        }

        void Update()
        {
            if (seatedPlayer == null) return;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame
                && !GamePause.IsPaused && !CraftingMenu.IsOpen)
            {
                Exit();
                return;
            }
            if (HasKey && !GamePause.IsPaused && !CraftingMenu.IsOpen) Drive(Time.deltaTime);
            if (seatedPlayer != null)
            {
                seatedPlayer.transform.position = seatPoint.position;
                seatedPlayer.transform.rotation = Quaternion.Euler(0f, yaw + 90f, 0f);
            }
        }

        void Drive(float dt)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            float throttle = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                           - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            float steer = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                        - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);

            float target = throttle > 0f ? maxSpeed : throttle < 0f ? -reverseSpeed : 0f;
            float rate = Mathf.Abs(target) > 0.01f ? acceleration : brakeDeceleration;
            speed = Mathf.MoveTowards(speed, target, rate * dt);
            if (Mathf.Abs(speed) > 0.05f && Mathf.Abs(steer) > 0.01f)
                yaw += steer * turnRate * dt * Mathf.Sign(speed) * Mathf.Clamp01(Mathf.Abs(speed) / 3f);

            // Анимация руля: при повороте крутится вокруг своей оси и возвращается обратно
            wheelAngle = Mathf.MoveTowards(wheelAngle, steer * 150f, 600f * dt);
            if (steeringWheel != null)
                steeringWheel.localRotation = Quaternion.Euler(wheelAngle, 0f, 0f);

            Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
            Vector3 forward = flat * Vector3.right;   // локальный +X — нос машинки
            float moveDist = Mathf.Abs(speed) * dt;
            if (moveDist > 0.0001f)
            {
                Vector3 dir = forward * Mathf.Sign(speed);
                if (Blocked(dir, moveDist)) speed = 0f;
                else transform.position += dir * moveDist;
            }

            // Едем по полу/деке: высоту и наклон берём по лучам вниз
            Vector3 pos = transform.position;
            float centerY;
            if (GroundY(pos, out centerY))
            {
                float fy, by;
                if (!GroundY(pos + forward * 1.8f, out fy)) fy = centerY;
                if (!GroundY(pos - forward * 1.8f, out by)) by = centerY;
                pos.y = Mathf.MoveTowards(pos.y, centerY + rideHeight, 14f * dt);
                float targetPitch = Mathf.Atan2(fy - by, 3.6f) * Mathf.Rad2Deg;
                currentPitch = Mathf.MoveTowards(currentPitch, targetPitch, 110f * dt);
            }
            else
            {
                currentPitch = Mathf.MoveTowards(currentPitch, 0f, 60f * dt);
                pos.y -= 9f * dt;
            }
            transform.position = pos;
            transform.rotation = flat * Quaternion.Euler(0f, 0f, currentPitch);
        }

        static bool GroundY(Vector3 near, out float groundY)
        {
            Vector3 origin = new Vector3(near.x, near.y + 1.6f, near.z);
            if (Physics.Raycast(origin, Vector3.down, out var hit, 6f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            {
                groundY = hit.point.y;
                return true;
            }
            groundY = near.y;
            return false;
        }

        // Препятствия впереди: три луча на разной высоте, пол и наклонную деку игнорируем
        bool Blocked(Vector3 dir, float moveDist)
        {
            float dist = moveDist + 2.25f;
            float[] heights = { 0.45f, 1.0f, 1.55f };
            foreach (float h in heights)
            {
                Vector3 origin = transform.position + Vector3.up * h;
                var hits = Physics.RaycastAll(origin, dir, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                foreach (var hit in hits)
                {
                    if (hit.collider == null) continue;
                    if (hit.collider.transform.IsChildOf(transform)) continue;
                    if (hit.normal.y > 0.5f) continue;   // пол, пандус, ступени
                    return true;
                }
            }
            return false;
        }

        void OnDestroy()
        {
            if (seatedPlayer != null) Exit();
            if (hintRoot != null) Destroy(hintRoot);
        }

        void ShowHint(bool visible)
        {
            if (visible)
            {
                if (hintRoot == null) BuildHint();
                if (hintLabel != null) hintLabel.text = HasKey ? driveHint : exitHint;
                hintRoot.SetActive(true);
            }
            else if (hintRoot != null)
            {
                hintRoot.SetActive(false);
            }
        }

        // Подсказка внизу экрана, пока игрок сидит в машинке
        void BuildHint()
        {
            var canvasGo = new GameObject("DlcCarHintUI", typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(canvasGo.transform, false);
            var img = panelGo.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.55f);
            img.raycastTarget = false;
            var rt = panelGo.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.045f);
            var layout = panelGo.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(26, 26, 10, 10);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            var fitter = panelGo.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(panelGo.transform, false);
            hintLabel = textGo.GetComponent<Text>();
            hintLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hintLabel.fontSize = 26;
            hintLabel.alignment = TextAnchor.MiddleCenter;
            hintLabel.color = new Color(1f, 0.95f, 0.75f);
            hintLabel.text = HasKey ? driveHint : exitHint;

            hintRoot = canvasGo;
        }
    }
}
