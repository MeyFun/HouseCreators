using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HouseCreators
{
    // Кинематографические вставки:
    //  Вступление (новая игра): учёный у пульта запускает капсулу, идёт в неё, уменьшается,
    //  камера влетает в него — и управление переходит игроку.
    //  Финал: при увеличении камера отлетает, показывает выросшего учёного в капсуле и уходит в главное меню.
    // Всё строится генератором Workshop_Room (WorkshopCinematic.cs); вступление можно пропустить по Space.
    public class CinematicDirector : MonoBehaviour
    {
        [Header("Ссылки (заполняет генератор)")]
        public TinyPlayerController player;
        public PlayerInteractor interactor;
        public CapsuleMachine machine;
        public ConsoleButton consoleButton;
        public ScientistActor scientist;
        public Camera cinematicCamera;
        public GameObject cinematicCameraObject;
        public Camera playerCamera;

        [Header("Точки сцены")]
        public Vector3 consoleStand = new Vector3(70f, 0f, 15f);
        public float consoleYaw = 0f;
        public Vector3 capsuleDoor = new Vector3(43.5f, 0f, 28.5f);
        public Vector3 capsuleStand = new Vector3(32f, 1.55f, 40f);
        public float capsuleYaw = 135f;
        public float scientistScale = 25f;
        public float modelHeight = 1.88f;

        [Header("Сцена")]
        // Группы объектов, которые прячем на время вступления (коробки маршрута у пульта), а потом показываем
        public GameObject[] hideDuringIntro;

        [Header("Меню")]
        public string menuScene = "MainMenu";

        // Ставит MenuController.NewGame; читается один раз при старте сцены
        public static bool PlayIntroOnStart;
        // Идёт вступление или финал: пауза, сохранение и подсказки в это время выключены
        public static bool Playing { get; private set; }

        float fadeAlpha;
        Color fadeColor = Color.black;
        UnityEngine.UI.Image fadeImage;

        void Awake()
        {
            BuildFade();
            SetFade(0f, Color.black);
        }

        void Start()
        {
            if (PlayIntroOnStart)
            {
                PlayIntroOnStart = false;
                if (player != null && scientist != null && cinematicCamera != null)
                {
                    StartCoroutine(IntroRoutine());
                    return;
                }
            }
            if (scientist != null) scientist.gameObject.SetActive(false);
            if (cinematicCameraObject != null) cinematicCameraObject.SetActive(false);
        }

        // ---------- Вступление ----------

        IEnumerator IntroRoutine()
        {
            BeginCinematic();
            SetIntroObjects(false);   // убираем коробки маршрута у пульта: учёный стоит на чистом полу

            Vector3 playerEyePos = playerCamera != null ? playerCamera.transform.position : capsuleStand + Vector3.up * 1.6f;
            Quaternion playerEyeRot = playerCamera != null ? playerCamera.transform.rotation : Quaternion.Euler(0f, capsuleYaw, 0f);

            // Учёный стоит у пульта лицом к консоли
            scientist.gameObject.SetActive(true);
            scientist.ResetPose();
            scientist.SetIdle();
            PlaceScientist(consoleStand, consoleYaw, scientistScale);

            Vector3 lookConsole = new Vector3(68f, 24f, 15f);
            Vector3 camAStart = new Vector3(22f, 30f, 2f);
            Vector3 camAEnd = new Vector3(28f, 30f, 6f);
            SetCameraPose(camAStart, lookConsole);
            SetFade(1f, Color.black);
            yield return FadeTo(0f, Color.black, 0.5f);

            // Кадр 1: учёный тянется к кнопке и нажимает её
            float shotA = 2.4f;
            bool pressed = false;
            for (float t = 0f; t < shotA; t += Time.deltaTime)
            {
                if (SkipPressed) { yield return FinishIntroImmediate(playerEyePos, playerEyeRot); yield break; }
                float k = Mathf.Clamp01(t / shotA);
                SetCameraPose(Vector3.Lerp(camAStart, camAEnd, Mathf.SmoothStep(0f, 1f, k)), lookConsole);
                float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1.5f, t));
                if (t > 1.9f) reach = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.9f, 2.4f, t));
                scientist.SetReach(reach);
                if (!pressed && t >= 1.5f)
                {
                    pressed = true;
                    if (consoleButton != null) consoleButton.PressVisual();
                    if (machine != null) machine.PlayShrinkPulse();
                }
                yield return null;
            }
            scientist.SetReach(0f);

            // Кадр 2: идёт от пульта к двери капсулы
            Vector3 dir1 = capsuleDoor - consoleStand;
            dir1.y = 0f;
            if (dir1.sqrMagnitude < 0.001f) dir1 = Vector3.forward;
            float yaw1 = Mathf.Atan2(dir1.x, dir1.z) * Mathf.Rad2Deg;
            Vector3 camBStart = new Vector3(108f, 28f, 12f);
            Vector3 camBEnd = new Vector3(70f, 20f, 10f);
            float walk1 = 2.3f;
            scientist.SetWalk(1f);
            for (float t = 0f; t < walk1; t += Time.deltaTime)
            {
                if (SkipPressed) { yield return FinishIntroImmediate(playerEyePos, playerEyeRot); yield break; }
                float k = Mathf.SmoothStep(0f, 1f, t / walk1);
                Vector3 pos = Vector3.Lerp(consoleStand, capsuleDoor, k);
                PlaceScientist(pos, yaw1, scientistScale);
                SetCameraPose(Vector3.Lerp(camBStart, camBEnd, k), Chest(pos, scientistScale));
                yield return null;
            }

            // Кадр 3: входит в капсулу
            Vector3 dir2 = capsuleStand - capsuleDoor;
            dir2.y = 0f;
            if (dir2.sqrMagnitude < 0.001f) dir2 = Vector3.forward;
            float yaw2 = Mathf.Atan2(dir2.x, dir2.z) * Mathf.Rad2Deg;
            Vector3 camCStart = camBEnd;
            Vector3 camCEnd = new Vector3(60f, 16f, 16f);
            float walk2 = 1.1f;
            for (float t = 0f; t < walk2; t += Time.deltaTime)
            {
                if (SkipPressed) { yield return FinishIntroImmediate(playerEyePos, playerEyeRot); yield break; }
                float k = Mathf.SmoothStep(0f, 1f, t / walk2);
                Vector3 pos = Vector3.Lerp(capsuleDoor, capsuleStand, k);
                PlaceScientist(pos, yaw2, scientistScale);
                SetCameraPose(Vector3.Lerp(camCStart, camCEnd, k), Chest(pos, scientistScale));
                yield return null;
            }
            scientist.SetWalk(0f);

            // Разворачивается лицом к двери (туда же смотрит игрок после старта)
            float turn = 0.35f;
            Quaternion r0 = Quaternion.Euler(0f, yaw2, 0f);
            Quaternion r1 = Quaternion.Euler(0f, capsuleYaw, 0f);
            for (float t = 0f; t < turn; t += Time.deltaTime)
            {
                if (SkipPressed) { yield return FinishIntroImmediate(playerEyePos, playerEyeRot); yield break; }
                PlaceScientist(capsuleStand, Quaternion.Slerp(r0, r1, Mathf.SmoothStep(0f, 1f, t / turn)), scientistScale);
                yield return null;
            }
            PlaceScientist(capsuleStand, capsuleYaw, scientistScale);

            // Приближение камеры к колбе
            float settle = 0.45f;
            Vector3 camSettle = new Vector3(52f, 13f, 22f);
            for (float t = 0f; t < settle; t += Time.deltaTime)
            {
                if (SkipPressed) { yield return FinishIntroImmediate(playerEyePos, playerEyeRot); yield break; }
                float k = Mathf.SmoothStep(0f, 1f, t / settle);
                SetCameraPose(Vector3.Lerp(camCEnd, camSettle, k), Chest(capsuleStand, scientistScale));
                yield return null;
            }

            // Уменьшение: учёный сжимается, камера влетает в него и встаёт на место глаз игрока
            float shrink = 1.8f;
            Vector3 camShrinkStart = camSettle;
            Quaternion rotShrinkStart = cinematicCamera.transform.rotation;
            for (float t = 0f; t < shrink; t += Time.deltaTime)
            {
                if (SkipPressed) { yield return FinishIntroImmediate(playerEyePos, playerEyeRot); yield break; }
                float k = Mathf.Clamp01(t / shrink);
                float ks = Mathf.SmoothStep(0f, 1f, k);
                float sc = Mathf.Lerp(scientistScale, 1f, ks);
                PlaceScientist(capsuleStand, capsuleYaw, sc);

                float ck = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1f, k));
                cinematicCamera.transform.position = Vector3.Lerp(camShrinkStart, playerEyePos, ck);
                cinematicCamera.transform.rotation = Quaternion.Slerp(rotShrinkStart, playerEyeRot, ck);

                float flash = Mathf.InverseLerp(0.55f, 0.82f, k);
                if (flash > 0f) SetFade(flash, Color.white);
                if (k > 0.84f && scientist.gameObject.activeSelf) scientist.gameObject.SetActive(false);
                yield return null;
            }

            SetFade(1f, Color.white);
            scientist.gameObject.SetActive(false);
            scientist.ResetPose();
            PlaceScientist(capsuleStand, capsuleYaw, scientistScale);   // вернуть модель в исходный масштаб для финала
            SetIntroObjects(true);
            EndCinematic();
            yield return FadeTo(0f, Color.white, 0.55f);
        }

        IEnumerator FinishIntroImmediate(Vector3 eyePos, Quaternion eyeRot)
        {
            scientist.gameObject.SetActive(false);
            scientist.ResetPose();
            PlaceScientist(capsuleStand, capsuleYaw, scientistScale);
            SetIntroObjects(true);
            if (cinematicCamera != null)
            {
                cinematicCamera.transform.position = eyePos;
                cinematicCamera.transform.rotation = eyeRot;
            }
            SetFade(0f, Color.white);
            EndCinematic();
            yield break;
        }

        void SetIntroObjects(bool visible)
        {
            if (hideDuringIntro == null) return;
            foreach (var go in hideDuringIntro)
                if (go != null) go.SetActive(visible);
        }

        // ---------- Финал: рост в капсуле ----------

        // Вызывается из CapsuleMachine.Grow после того, как игрок встал в центр капсулы.
        // onGrown — «рост завершён»: там капсула ставит Finished, шлёт game_finished и итог статистики.
        public IEnumerator GrowSequence(TinyPlayerController p, PlayerInteractor it, System.Action onGrown)
        {
            BeginCinematic();

            scientist.gameObject.SetActive(true);
            scientist.ResetPose();
            scientist.SetIdle();
            PlaceScientist(capsuleStand, capsuleYaw, 1f);

            Vector3 faceDir = Quaternion.Euler(0f, capsuleYaw, 0f) * Vector3.forward;
            Vector3 closePos = capsuleStand + Vector3.up * 4.2f + faceDir * 5.5f;
            Vector3 closeLook = capsuleStand + Vector3.up * (modelHeight * 0.55f);
            SetCameraPose(closePos, closeLook);
            SetFade(1f, Color.white);
            yield return FadeTo(0f, Color.white, 0.55f);

            float growTime = 4.2f;
            Vector3 widePos = new Vector3(52f, 38f, 10f);
            Quaternion rotStart = cinematicCamera.transform.rotation;
            for (float t = 0f; t < growTime; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / growTime);
                float ks = Mathf.SmoothStep(0f, 1f, k);
                float sc = Mathf.Lerp(1f, scientistScale, ks);
                PlaceScientist(capsuleStand, capsuleYaw, sc);

                Vector3 cp = Vector3.Lerp(closePos, widePos, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 1f, k)));
                cinematicCamera.transform.position = cp;
                Vector3 chest = Chest(capsuleStand, sc);
                Quaternion lookRot = Quaternion.LookRotation((chest - cp).normalized, Vector3.up);
                cinematicCamera.transform.rotation = Quaternion.Slerp(rotStart, lookRot, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.3f, k)));
                yield return null;
            }
            PlaceScientist(capsuleStand, capsuleYaw, scientistScale);
            if (p != null) p.transform.localScale = Vector3.one * scientistScale;

            onGrown?.Invoke();   // State = Finished, game_finished (сохранение удаляется), итог статистики

            yield return new WaitForSeconds(0.7f);
            yield return FadeTo(1f, Color.black, 0.8f);
            Playing = false;
            GamePause.Reset();
            SceneManager.LoadScene(menuScene);
        }

        // ---------- Общие помощники ----------

        void BeginCinematic()
        {
            Playing = true;
            if (player != null)
            {
                player.movementLocked = true;
                player.lookLocked = true;
            }
            if (interactor != null)
            {
                interactor.canInteract = false;
                interactor.ClearMessage();
            }
            if (playerCamera != null) playerCamera.gameObject.SetActive(false);
            if (cinematicCameraObject != null) cinematicCameraObject.SetActive(true);
        }

        void EndCinematic()
        {
            if (cinematicCameraObject != null) cinematicCameraObject.SetActive(false);
            if (playerCamera != null) playerCamera.gameObject.SetActive(true);
            if (player != null)
            {
                player.movementLocked = false;
                player.lookLocked = false;
            }
            if (interactor != null) interactor.canInteract = true;
            Playing = false;
        }

        void PlaceScientist(Vector3 pos, float yaw, float scale) => PlaceScientist(pos, Quaternion.Euler(0f, yaw, 0f), scale);

        void PlaceScientist(Vector3 pos, Quaternion rot, float scale)
        {
            if (scientist == null) return;
            scientist.transform.position = pos;
            scientist.transform.rotation = rot;
            scientist.transform.localScale = Vector3.one * scale;
        }

        Vector3 Chest(Vector3 rootPos, float scale) => rootPos + Vector3.up * (modelHeight * scale * 0.52f);

        void SetCameraPose(Vector3 pos, Vector3 lookTarget)
        {
            if (cinematicCamera == null) return;
            cinematicCamera.transform.position = pos;
            Vector3 dir = lookTarget - pos;
            if (dir.sqrMagnitude > 0.0001f)
                cinematicCamera.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        static bool SkipPressed =>
            Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame);

        void BuildFade()
        {
            var go = new GameObject("CinematicFade", typeof(Canvas), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            fadeImage = img;
            img.color = new Color(0f, 0f, 0f, 0f);
            img.enabled = false;
        }

        void SetFade(float alpha, Color color)
        {
            fadeAlpha = Mathf.Clamp01(alpha);
            fadeColor = color;
            if (fadeImage == null) return;
            fadeImage.color = new Color(color.r, color.g, color.b, fadeAlpha);
            fadeImage.enabled = fadeAlpha > 0.001f;
        }

        IEnumerator FadeTo(float target, Color color, float duration)
        {
            float from = fadeAlpha;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                SetFade(Mathf.Lerp(from, target, t / duration), color);
                yield return null;
            }
            SetFade(target, color);
        }
    }
}
