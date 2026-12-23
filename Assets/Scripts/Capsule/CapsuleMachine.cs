using System.Collections;
using UnityEngine;

namespace HouseCreators
{
    public enum CapsuleState { Shrink, GrowSelected, Powered, Running, Finished }

    // Капсула уменьшения/увеличения. Висит на зоне-триггере внутри колбы.
    // Порядок: кнопка на пульте — режим увеличения (платформа красная) → 5 батареек в отсеке → рычаг — питание
    // (горит излучатель сверху) → игрок заходит в капсулу → вырастает до нормального роста.
    // Конец игры, для новой попытки — перезапуск.
    public class CapsuleMachine : MonoBehaviour
    {
        public BatteryBay bay;
        public Renderer platformGlow;
        public Renderer emitterGlow;
        public Color shrinkColor = new Color(0.2f, 0.8f, 1f);
        public Color growColor = new Color(1f, 0.15f, 0.08f);
        public float glowIntensity = 3f;

        [Header("Увеличение")]
        public Vector3 standPoint;          // центр платформы, куда встаёт игрок
        public float targetScale = 25f;     // мир ×25: игрок 1.8 м → 45 м, колба 52 м
        public float centerDuration = 1f;
        public float growDuration = 3f;

        public CapsuleState State { get; private set; } = CapsuleState.Shrink;
        public bool IsGrowMode => State == CapsuleState.GrowSelected || State == CapsuleState.Powered;
        public bool IsPowered => State == CapsuleState.Powered;
        public bool IsBusy => State == CapsuleState.Running || State == CapsuleState.Finished;
        public bool HasEnergy => bay == null || bay.IsFull;

        MaterialPropertyBlock block;
        const string RespawnEvent = "respawn";   // событие возврата на старт (GameEvents) — для итога статистики

        void Start()
        {
            // Косметика из магазина: подсветка «Неон» — фиолетово-розовые цвета платформы вместо голубого и красного
            if (ShopMenu.Owned("neon"))
            {
                shrinkColor = new Color(0.65f, 0.25f, 1f);
                growColor = new Color(1f, 0.2f, 0.75f);
            }
            ApplyLights();
        }

        // Кнопка: переключает режим. Возврат в «уменьшение» заодно выключает питание.
        public void ToggleGrowMode()
        {
            if (IsBusy) return;
            State = IsGrowMode ? CapsuleState.Shrink : CapsuleState.GrowSelected;
            ApplyLights();
        }

        // Рычаг: питание включается только в режиме увеличения и с полным отсеком батареек
        public void SetPower(bool on)
        {
            if (on && State == CapsuleState.GrowSelected && HasEnergy) State = CapsuleState.Powered;
            else if (!on && State == CapsuleState.Powered) State = CapsuleState.GrowSelected;
            ApplyLights();
        }

        // Загрузка сохранения: режим и питание (запущенная капсула не сохраняется — это конец игры)
        public void RestoreState(CapsuleState state)
        {
            if (state == CapsuleState.Running || state == CapsuleState.Finished) return;
            State = state;
            ApplyLights();
        }

        void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponent<TinyPlayerController>();
            if (player == null) return;
            var interactor = player.GetComponent<PlayerInteractor>();

            if (State == CapsuleState.Powered) StartCoroutine(Grow(player, interactor));
            else if (State == CapsuleState.GrowSelected && interactor != null)
                interactor.ShowMessage("Капсула без питания.\nВключите её рычагом на пульте", 3f);
        }

        IEnumerator Grow(TinyPlayerController player, PlayerInteractor interactor)
        {
            State = CapsuleState.Running;
            PlayStats.Log("Вошёл в увеличитель — началось увеличение");
            player.movementLocked = true;
            player.GetComponent<CharacterController>().enabled = false;
            if (interactor != null) interactor.canInteract = false;

            // Плавно ставим игрока в центр платформы
            Vector3 from = player.transform.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / centerDuration)
            {
                player.transform.position = Vector3.Lerp(from, standPoint, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            player.transform.position = standPoint;

            void Finish()
            {
                State = CapsuleState.Finished;
                ApplyLights();
                GameEvents.Raise("game_finished");
                PlayStats.Finish("Вырос до нормального роста — игра пройдена",
                    $"Итог: время на уровне {PlayStats.ClockFromLevelStart()}, возвратов на старт {GameEvents.Count(RespawnEvent)}, " +
                    $"предметов подобрано {(interactor != null && interactor.Inventory != null ? interactor.Inventory.CollectedTotal : 0)}");
            }

            // Финальная сцена: камера отлетает, учёный вырастает в капсуле, затем главное меню
            var director = FindFirstObjectByType<CinematicDirector>();
            if (director != null)
            {
                yield return director.GrowSequence(player, interactor, Finish);
                yield break;
            }

            // Запасной вариант без режиссёра (например, в тестовой сцене): рост от первого лица с мерцанием излучателя
            Vector3 startScale = player.transform.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / growDuration)
            {
                player.transform.localScale = startScale * Mathf.Lerp(1f, targetScale, Mathf.SmoothStep(0f, 1f, t));
                SetGlow(emitterGlow, growColor, glowIntensity * (1.5f + Mathf.Sin(t * 40f)));
                yield return null;
            }
            player.transform.localScale = startScale * targetScale;

            Finish();
            if (interactor != null)
                interactor.ShowMessage("Вы снова нормального роста!\nЧтобы начать заново, нажмите Esc и выйдите в меню", float.PositiveInfinity);
        }

        // Вспышка излучателя во вступлении: учёный у пульта «запускает» уменьшение
        public void PlayShrinkPulse()
        {
            if (IsBusy) return;
            State = CapsuleState.Shrink;
            ApplyLights();
            StartCoroutine(ShrinkPulse());
        }

        IEnumerator ShrinkPulse()
        {
            const float duration = 1.4f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
                SetGlow(emitterGlow, shrinkColor, glowIntensity * (1f + 2.5f * k));
                SetGlow(platformGlow, shrinkColor, glowIntensity * (1f + 1.5f * k));
                yield return null;
            }
            ApplyLights();
        }

        // Платформа: голубая в режиме уменьшения, красная в режиме увеличения. Излучатель ярко горит при питании.
        void ApplyLights()
        {
            Color color = State == CapsuleState.Shrink ? shrinkColor : growColor;
            SetGlow(platformGlow, color, glowIntensity);
            SetGlow(emitterGlow, color, State == CapsuleState.Powered || IsBusy ? glowIntensity : 0.15f);
        }

        void SetGlow(Renderer target, Color color, float intensity)
        {
            if (target == null) return;
            block ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * intensity);
            target.SetPropertyBlock(block);
        }
    }
}
