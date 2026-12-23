using UnityEngine;
using UnityEngine.InputSystem;

namespace HouseCreators
{
    // Состояния из машины состояний (ЛР1). Interaction / UseItem добавятся вместе с системой взаимодействия.
    public enum PlayerState { Stand, Walk, Running, Jumping, Crouch, Climbing }

    // Простой контроллер от первого лица для уменьшенного учёного.
    // Клавиши берутся из GameInput (по умолчанию WASD, Ctrl — бег, Space — прыжок, Shift — присед).
    // Esc открывает меню паузы (MenuController); пока пауза, контроллер ничего не делает.
    [RequireComponent(typeof(CharacterController))]
    public class TinyPlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 6f;
        public float runSpeed = 10f;
        public float crouchSpeed = 3f;
        public float jumpHeight = 2.2f;
        public float gravity = -25f;
        public float airAcceleration = 20f;

        [Header("Body")]
        public float standHeight = 1.8f;
        public float crouchHeight = 1.0f;
        public float crouchLerpSpeed = 10f;

        [Header("Camera")]
        public Transform cameraPivot;
        public float mouseSensitivity = 0.1f;
        public float standEyeHeight = 1.6f;
        public float crouchEyeHeight = 0.85f;

        [Header("Respawn")]
        public float killY = -130f;   // нижний этаж DLC на -71, поэтому порог падения много ниже

        // Включается капсулой на время увеличения: ходить нельзя, осматриваться мышью можно
        [HideInInspector] public bool movementLocked;
        // Включается радиальным инвентарём: мышь выбирает сектор, камера не вращается
        [HideInInspector] public bool lookLocked;

        [Header("Лазание по шнуркам (ClimbRope)")]
        public float climbSpeed = 2.5f;
        public float climbDrain = 0.8f;      // выносливость в секунду подъёма
        public float hangDrain = 0.3f;       // выносливость в секунду, пока висим или спускаемся
        public float slideSpeed = 3f;        // без сил игрок съезжает вниз
        public float hangOffset = 0.6f;      // висим перед шнурком, а не на его оси — иначе камера внутри модели и шнурка не видно
        public float handReach = 1.5f;       // руки выше ног: сползли так, что руки ниже конца шнурка, — отпускаем
        public bool IsClimbing => rope != null;
        public float ClimbedTotal { get; private set; }   // сколько пролез по шнуркам вверх и вниз (для достижения)
        // Последнее место, где игрок твёрдо стоял (не в прыжке, не на шнурке, не на самолётике) — его пишет сохранение
        public Vector3 SafePosition { get; private set; }
        public float Pitch => pitch;
        // Едет на бумажном самолётике (PaperPlane): управления и коллайдера нет, позицию задаёт самолётик
        public bool IsRiding { get; private set; }

        [Header("Полёт (админ, F3)")]
        public float flySpeed = 15f;
        public float flyFastSpeed = 45f;
        public bool Flying { get; private set; }

        public PlayerState State { get; private set; }
        public bool IsMoving { get; private set; }

        // События для звуков: прыжок и приземление (параметр — скорость падения, м/с)
        public event System.Action Jumped;
        public event System.Action<float> Landed;

        CharacterController controller;
        float airTime;
        PlayerStamina stamina;
        Vector3 velocity;
        Vector3 spawnPosition;
        Quaternion spawnRotation;
        float pitch;
        ClimbRope rope;
        ClimbRope toppedRope;                // последний шнурок, по которому долезли до верха,
        float toppedUntil;                   // и до какого времени за него не цепляемся
        float regrabAt;                      // после прыжка со шнурка не цепляемся за него снова сразу же

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            stamina = GetComponent<PlayerStamina>();
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            SafePosition = spawnPosition;
            LockCursor(true);
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (GamePause.IsPaused) return;

            // Клик возвращает курсор в игру, но не в окне крафта — там мышь нужна для интерфейса
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !CraftingMenu.IsOpen) LockCursor(true);

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked && !lookLocked)
            {
                Vector2 look = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            }

            if (movementLocked || IsRiding)
            {
                if (IsRiding) { IsMoving = false; State = PlayerState.Jumping; }
                UpdateCamera();
                return;
            }

            Vector2 input = new Vector2(
                (GameInput.Held(GameAction.Right) ? 1f : 0f) - (GameInput.Held(GameAction.Left) ? 1f : 0f),
                (GameInput.Held(GameAction.Forward) ? 1f : 0f) - (GameInput.Held(GameAction.Back) ? 1f : 0f));

            if (Flying)
            {
                Fly(input);
                return;
            }

            if (rope != null)
            {
                Climb(input);
                return;
            }

            bool wantsCrouch = GameInput.Held(GameAction.Crouch);
            bool crouching = UpdateCrouch(wantsCrouch);
            // Бег тратит выносливость; без сил — только шаг, пока запас не восстановится
            bool running = GameInput.Held(GameAction.Run) && !crouching && (stamina == null || stamina.CanRun);
            if (running && input.sqrMagnitude > 0.01f && stamina != null) stamina.Drain(stamina.runDrain * Time.deltaTime);
            bool grounded = controller.isGrounded;

            float speed = crouching ? crouchSpeed : running ? runSpeed : walkSpeed;
            Vector3 wish = transform.right * input.x + transform.forward * input.y;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            wish *= speed;

            if (grounded)
            {
                // Короткие отрывы на ступеньках не считаем падением
                if (airTime > 0.15f) Landed?.Invoke(-velocity.y);
                airTime = 0f;
                velocity.x = wish.x;
                velocity.z = wish.z;
                if (velocity.y < 0f) velocity.y = -2f;
                if (GameInput.Pressed(GameAction.Jump) && !crouching)
                {
                    velocity.y = Mathf.Sqrt(2f * jumpHeight * -gravity);
                    Jumped?.Invoke();
                }
            }
            else
            {
                Vector3 horizontal = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), wish, airAcceleration * Time.deltaTime);
                velocity.x = horizontal.x;
                velocity.z = horizontal.z;
            }

            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
            if (!controller.isGrounded) airTime += Time.deltaTime;
            IsMoving = input.sqrMagnitude > 0.01f;

            if (!controller.isGrounded) State = PlayerState.Jumping;
            else if (crouching) State = PlayerState.Crouch;
            else if (input.sqrMagnitude < 0.01f) State = PlayerState.Stand;
            else State = running ? PlayerState.Running : PlayerState.Walk;

            if (controller.isGrounded) SafePosition = transform.position;
            if (!controller.isGrounded && Time.time >= regrabAt) TryGrabRope();
            UpdateCamera();
            if (transform.position.y < killY) Respawn();
        }

        // В прыжке задели триггер шнурка — повисли на нём
        void TryGrabRope()
        {
            float r = controller.radius;
            Vector3 feet = transform.position;
            var hits = Physics.OverlapCapsule(feet + Vector3.up * r, feet + Vector3.up * (controller.height - r), r,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            foreach (var hit in hits)
            {
                var found = hit.GetComponent<ClimbRope>();
                if (found == null || feet.y + handReach < found.BottomY) continue;   // руками не достать до конца шнурка
                // Только что вылезли по этому шнурку и сходим с полки (W зажата) — не цепляемся, иначе
                // зажатая W снова поднимет наверх и игрок застрянет в петле «схватился — долез»
                if (found == toppedRope && Time.time < toppedUntil) continue;
                rope = found;
                PlayStats.Log($"Схватился за {PlayStats.RopeName(found.name)}");
                velocity = Vector3.zero;
                return;
            }
        }

        // Висим на шнурке: тянемся к его оси, W/S — вверх/вниз. Подъём тратит выносливость быстро,
        // просто вис и спуск — медленно. Без сил — съезжаем до низа. Пока на шнурке, силы не восстанавливаются.
        // Наверху шагаем на полку, внизу (коснулись опоры) — отпускаем.
        void Climb(Vector2 input)
        {
            bool tired = stamina != null && stamina.Exhausted;
            float v = tired ? -slideSpeed : input.y * climbSpeed;
            // Drain(0) при сползании не тратит запас, но отмечает нагрузку — регенерация не начинается
            if (stamina != null) stamina.Drain(tired ? 0f : (v > 0f ? climbDrain : hangDrain) * rope.staminaFactor * Time.deltaTime);

            // Точка виса — перед шнурком, с противоположной от полки стороны
            Vector3 exit = rope.exitDirection;
            exit.y = 0f;
            exit.Normalize();
            Vector3 toAnchor = rope.transform.position - exit * hangOffset - transform.position;
            toAnchor.y = 0f;
            float yBefore = transform.position.y;
            var flags = controller.Move(Vector3.ClampMagnitude(toAnchor, 6f * Time.deltaTime) + Vector3.up * v * Time.deltaTime);
            ClimbedTotal += Mathf.Abs(transform.position.y - yBefore);
            IsMoving = false;
            State = PlayerState.Climbing;

            if (GameInput.Pressed(GameAction.Jump))
            {
                // Отталкиваемся от шнурка назад, от полки
                velocity = -rope.exitDirection.normalized * 3f + Vector3.up * Mathf.Sqrt(2f * jumpHeight * -gravity) * 0.6f;
                ReleaseRope();
                Jumped?.Invoke();
            }
            else if (transform.position.y >= rope.topY + 0.05f)
            {
                PlayStats.Log($"Долез до верха по {PlayStats.RopeName(rope.name, true)}");
                toppedRope = rope;
                toppedUntil = Time.time + 1.5f;
                controller.Move(exit * (rope.exitDistance + hangOffset));
                ReleaseRope();
            }
            else if (v < 0f && (flags & CollisionFlags.Below) != 0)
                ReleaseRope();
            else if (transform.position.y + handReach < rope.BottomY)
            {
                // Шнурок кончился, а под ногами пусто — падаем с той скоростью, с какой сползали
                velocity = Vector3.up * Mathf.Min(v, 0f);
                ReleaseRope();
            }

            UpdateCamera();
        }

        public void StartRide()
        {
            rope = null;
            IsRiding = true;
            controller.enabled = false;
            velocity = Vector3.zero;
        }

        // Слез с самолётика: дальше падает сам, с переданной скоростью (в прыжке — по инерции полёта)
        public void EndRide(Vector3 carry)
        {
            IsRiding = false;
            controller.enabled = true;
            velocity = carry;
            airTime = 0f;
        }

        void ReleaseRope()
        {
            rope = null;
            airTime = 0f;
            regrabAt = Time.time + 0.5f;
        }

        // Полёт сквозь стены для проверки уровня: летим туда, куда смотрит камера; прыжок — вверх, присед — вниз,
        // бег — быстрее. Коллайдер игрока выключен, гравитации нет. Выключили — игрок просто падает с этого места.
        public void SetFlying(bool on)
        {
            if (Flying == on || movementLocked || IsRiding) return;
            Flying = on;
            PlayStats.Log(on ? "Включил полёт сквозь стены (чит F3)" : "Выключил полёт (чит F3)");
            rope = null;
            controller.enabled = !on;
            velocity = Vector3.zero;
            airTime = 0f;
        }

        void Fly(Vector2 input)
        {
            var look = cameraPivot != null ? cameraPivot : transform;
            float vertical = (GameInput.Held(GameAction.Jump) ? 1f : 0f) - (GameInput.Held(GameAction.Crouch) ? 1f : 0f);
            Vector3 dir = look.forward * input.y + look.right * input.x + Vector3.up * vertical;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            float speed = GameInput.Held(GameAction.Run) ? flyFastSpeed : flySpeed;
            transform.position += dir * speed * Time.deltaTime;
            IsMoving = false;               // в полёте шаги не звучат
            State = PlayerState.Jumping;
            UpdateCamera();
        }

        void UpdateCamera()
        {
            if (cameraPivot == null) return;
            float eye = Mathf.Lerp(crouchEyeHeight, standEyeHeight, Mathf.InverseLerp(crouchHeight, standHeight, controller.height));
            cameraPivot.localPosition = new Vector3(0f, eye, 0f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        // Возвращает true, пока персонаж присевший (в том числе если встать мешает потолок).
        bool UpdateCrouch(bool wantsCrouch)
        {
            float target = wantsCrouch ? crouchHeight : standHeight;
            if (!wantsCrouch && controller.height < standHeight - 0.01f)
            {
                float radius = controller.radius * 0.9f;
                Vector3 bottom = transform.position + Vector3.up * (radius + 0.05f);
                Vector3 top = transform.position + Vector3.up * (standHeight - radius);
                int mask = ~(1 << gameObject.layer);
                if (Physics.CheckCapsule(bottom, top, radius, mask, QueryTriggerInteraction.Ignore))
                    target = controller.height;
            }

            controller.height = Mathf.MoveTowards(controller.height, target, crouchLerpSpeed * Time.deltaTime);
            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
            return controller.height < standHeight - 0.05f;
        }

        // Загрузка сохранения: ставим игрока на сохранённое место и направление взгляда
        public void RestorePose(Vector3 position, float yaw, float lookPitch)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            pitch = lookPitch;
            velocity = Vector3.zero;
            rope = null;
            SafePosition = position;
            controller.enabled = true;
            UpdateCamera();
        }

        // reason — почему вернулся на старт: fall, mousetrap, shredder, dark (события для достижений)
        public void Respawn(string reason = "fall")
        {
            GameEvents.Raise("respawn");
            GameEvents.Raise("respawn_" + reason);
            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            velocity = Vector3.zero;
            rope = null;
            controller.enabled = true;
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
