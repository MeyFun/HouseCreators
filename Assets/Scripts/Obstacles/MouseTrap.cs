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

        void Start()
        {
            body = GetComponent<Collider>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;   // после отката игрок далеко, хлопок не должен затихать
            if (battery != null && !disarmed) battery.SetCollidersEnabled(false);
        }

        // Касание: капсула игрока заходит в объём чуть больше мышеловки.
        // Игрок на слое Ignore Raycast, поэтому маска — все слои.
        void Update()
        {
            if (disarmed || snapping || GamePause.IsPaused) return;
            var b = body.bounds;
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
            ? "Мышеловка обезврежена"
            : "Мышеловка взведена: не трогай! Нужна распорка, чтобы заклинить боёк";

        public override void Interact(PlayerInteractor player)
        {
            var spacer = player.Inventory.TakeHeld();
            spacer.transform.SetParent(spacerSpot, false);
            spacer.transform.localPosition = Vector3.zero;
            spacer.transform.localRotation = Quaternion.identity;
            spacer.transform.localScale = Vector3.one;
            spacer.gameObject.SetActive(true);
            spacer.SetCollidersEnabled(false);
            Destroy(spacer);   // убираем только Pickup: распорка остаётся в мышеловке
            disarmed = true;
            battery.SetCollidersEnabled(true);
            player.ShowMessage("Боёк заклинен — батарейку можно взять", 2.5f);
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
            player.Respawn();
            player.movementLocked = false;

            // Взводим обратно, уже без игрока рядом
            yield return Turn(shut, armed, barUp, barArmed, 0.5f);
            snapping = false;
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
