using System.Collections;
using UnityEngine;

namespace HouseCreators
{
    // Взведённая мышеловка на чердаке: батарейка лежит прямо на педали, взять её нельзя.
    // Задел мышеловку — хлопок, боёк захлопывается, игрока откатывает на старт (к капсуле), мышеловка снова взводится.
    // С распоркой в руках — E: распорка встаёт под боёк, мышеловка обезврежена, батарейку можно поднять.
    public class MouseTrap : Interactable
    {
        public string toolId = "spacer";
        public Pickup battery;
        public Transform spacerSpot;   // куда встаёт распорка (поперёк дощечки под бойком)

        [Header("Срабатывание")]
        public Transform hammer;       // опора бойка на оси пружин
        public Transform holdBar;      // фиксатор: откидывается, когда боёк срывается
        public AudioClip snapClip;
        public float snapAngle = -176f;     // поворот бойка вокруг оси (Z) до педали
        public float holdBarAngle = 20f;
        public float snapTime = 0.06f;
        public float respawnDelay = 0.45f;  // пауза, чтобы игрок успел увидеть, что мышеловка захлопнулась

        bool disarmed, snapping;
        Collider body;
        AudioSource source;
        Rat rat;

        // Поймала крысу: боёк захлопнут навсегда, батарейка отброшена на пол (для сохранения)
        public bool CaughtRat { get; private set; }

        void Start()
        {
            body = GetComponent<Collider>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // после отката игрок далеко, хлопок не должен затихать
            if (battery != null && !disarmed) battery.SetCollidersEnabled(false);
            rat = FindFirstObjectByType<Rat>();
        }

        // Касание: капсула игрока заходит в объём чуть больше мышеловки.
        // Игрок на слое Ignore Raycast, поэтому маска — все слои.
        // Крыса без коллайдеров — её ловим по положению: середина туловища или нос над дощечкой.
        void Update()
        {
            if (disarmed || snapping || GamePause.IsPaused) return;
            var b = body.bounds;
            if (rat != null && rat.Alive && (OverBoard(b, rat.transform.position) || OverBoard(b, rat.Nose)))
            {
                StartCoroutine(Catch(rat));
                return;
            }
            var hits = Physics.OverlapBox(b.center + Vector3.up * 0.4f, b.extents + new Vector3(0.15f, 0.5f, 0.15f),
                Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                var player = h.GetComponent<TinyPlayerController>();
                if (player != null) { StartCoroutine(Snap(player)); return; }
            }
        }

        public override string GetAction(PlayerInteractor player)
        {
            if (disarmed || snapping || player.Inventory == null) return "";
            return player.Inventory.HeldId == toolId ? "Вставить распорку" : "";
        }

        public override string GetStatus(PlayerInteractor player) => disarmed
            ? (CaughtRat ? "В мышеловку попалась крыса" : "Мышеловка обезврежена")
            : "Мышеловка взведена: не трогай! Нужна распорка, чтобы заклинить боёк";

        public override void Interact(PlayerInteractor player)
        {
            Disarm(player.Inventory.TakeHeld());
            PlayStats.Log("Вставил распорку в мышеловку — боёк заклинен");
            player.ShowMessage("Боёк заклинен — батарейку можно взять", 2.5f);
        }

        // Номер распорки в мышеловке для сохранения (-1 — мышеловка ещё взведена)
        public int SpacerId { get; private set; } = -1;

        // Распорка встаёт под боёк (из рук игрока или при загрузке сохранения)
        public void Disarm(Pickup spacer)
        {
            SpacerId = spacer.saveId;
            spacer.transform.SetParent(spacerSpot, false);
            spacer.transform.localPosition = Vector3.zero;
            spacer.transform.localRotation = Quaternion.identity;
            spacer.transform.localScale = Vector3.one;
            spacer.gameObject.SetActive(true);
            spacer.SetCollidersEnabled(false);
            Destroy(spacer);   // убираем только Pickup: распорка остаётся в мышеловке
            disarmed = true;
            if (battery != null) battery.SetCollidersEnabled(true);
        }

        IEnumerator Snap(TinyPlayerController player)
        {
            snapping = true;
            if (snapClip != null) source.PlayOneShot(snapClip, GameAudio.Sfx);
            player.movementLocked = true;
            var interactor = player.GetComponent<PlayerInteractor>();
            if (interactor != null) interactor.ShowMessage("Мышеловка захлопнулась!", 2f);

            Quaternion armed = hammer.localRotation, barArmed = holdBar.localRotation;
            Quaternion shut = armed * Quaternion.Euler(0, 0, snapAngle), barUp = barArmed * Quaternion.Euler(0, 0, holdBarAngle);
            yield return Turn(armed, shut, barArmed, barUp, snapTime);

            yield return new WaitForSeconds(respawnDelay);
            player.Respawn("mousetrap");
            player.movementLocked = false;

            // Взводим обратно, уже без игрока рядом
            yield return Turn(shut, armed, barUp, barArmed, 0.5f);
            snapping = false;
        }

        static bool OverBoard(Bounds b, Vector3 p) =>
            p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y < b.max.y + 1f && p.y > b.min.y - 1f;

        // Заманили крысу: хлопок, боёк захлопывается на ней, батарейку с педали отбрасывает на пол — бери без распорки.
        // Мышеловка больше не взводится.
        IEnumerator Catch(Rat victim)
        {
            snapping = true;
            disarmed = true;
            CaughtRat = true;
            if (snapClip != null) source.PlayOneShot(snapClip, GameAudio.Sfx);
            victim.Die();

            Quaternion armed = hammer.localRotation, barArmed = holdBar.localRotation;
            yield return Turn(armed, armed * Quaternion.Euler(0, 0, snapAngle), barArmed, barArmed * Quaternion.Euler(0, 0, holdBarAngle), snapTime);
            yield return ThrowBattery(0.35f);

            var player = FindFirstObjectByType<PlayerInteractor>();
            if (player != null && Vector3.Distance(player.transform.position, transform.position) < 40f)
                player.ShowMessage("Крыса попалась в мышеловку!\nБатарейку отбросило в сторону", 3f);
            GameEvents.Raise("rat_trapped");
            snapping = false;
        }

        // Батарейка слетает с педали и ложится на пол рядом с мышеловкой
        IEnumerator ThrowBattery(float time)
        {
            if (battery == null) yield break;
            Vector3 from = battery.transform.position;
            Vector3 to = BatteryLandingPoint(from);
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                Vector3 p = Vector3.Lerp(from, to, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 1.2f;
                battery.transform.position = p;
                yield return null;
            }
            battery.transform.position = to;
            battery.SetCollidersEnabled(true);
        }

        // Куда падает батарейка: за край мышеловки со стороны педали, на пол (высота над опорой — как была)
        Vector3 BatteryLandingPoint(Vector3 from)
        {
            var b = body.bounds;
            float lift = Physics.Raycast(from + Vector3.up * 0.05f, Vector3.down, out var under, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? from.y - under.point.y : 0.2f;
            Vector3 to = new Vector3(b.max.x + 1.5f, from.y, from.z);
            if (Physics.Raycast(to + Vector3.up * 2f, Vector3.down, out var floor, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                to.y = floor.point.y + lift;
            return to;
        }

        // Загрузка сохранения: крыса уже поймана — боёк захлопнут, батарейка на полу (где именно — сохранение предметов)
        public void RestoreCaught()
        {
            disarmed = true;
            CaughtRat = true;
            hammer.localRotation *= Quaternion.Euler(0, 0, snapAngle);
            holdBar.localRotation *= Quaternion.Euler(0, 0, holdBarAngle);
            if (battery != null)
            {
                battery.transform.position = BatteryLandingPoint(battery.transform.position);
                battery.SetCollidersEnabled(true);
            }
        }

        IEnumerator Turn(Quaternion from, Quaternion to, Quaternion barFrom, Quaternion barTo, float time)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                hammer.localRotation = Quaternion.Slerp(from, to, t);
                holdBar.localRotation = Quaternion.Slerp(barFrom, barTo, t);
                yield return null;
            }
            hammer.localRotation = to;
            holdBar.localRotation = barTo;
        }
    }
}
