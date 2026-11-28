using System.Collections;
using UnityEngine;

namespace HouseCreators
{
    // Автомат с жвачкой в шкафу спальни. Держишь монетку — E: бросить. Ручка проворачивается,
    // в лоток выкатывается следующий приз по порядку: три жвачки, последней — батарейка.
    // С каждой выдачей в стеклянном шаре становится на один шарик меньше.
    public class GumballMachine : Interactable
    {
        public string coinId = "coin";
        public Pickup[] prizes;            // по порядку выдачи; спрятаны, пока не выпадут
        public GameObject[] globeBalls;    // шарики в стеклянном шаре — гасим по одному за выдачу
        public Transform knob;             // ручка-барашек
        public Transform chute;            // откуда выкатывается приз
        public Transform tray;             // где он остаётся лежать
        public AudioClip coinClip, crankClip;
        public float pushSpeed = 2.5f;     // с какой скоростью приз вылетает из заслонки

        int given;
        bool busy;
        AudioSource source;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.6f;
            foreach (var p in prizes) p.gameObject.SetActive(false);
        }

        int Left => prizes.Length - given;
        public int Given => given;                 // сколько монеток уже брошено (журнал задач)
        public Pickup LastPrize => prizes[prizes.Length - 1];   // батарейка — последний приз

        // Загрузка сохранения: сколько призов уже выдано — столько шариков в шаре гасим
        // (где лежат сами призы, восстанавливает сохранение предметов)
        public void RestoreGiven(int count)
        {
            given = Mathf.Clamp(count, 0, prizes.Length);
            for (int i = 0; i < given && i < globeBalls.Length; i++)
                if (globeBalls[i] != null) globeBalls[i].SetActive(false);
        }

        public override string GetAction(PlayerInteractor player)
        {
            if (busy || Left == 0 || player.Inventory == null) return "";
            return player.Inventory.HeldId == coinId ? "Бросить монетку" : "";
        }

        public override string GetStatus(PlayerInteractor player) => Left == 0
            ? "Пусто"
            : $"Нужна монетка. Внутри ещё {Left} шт. — среди жвачек видна батарейка";

        public override void Interact(PlayerInteractor player)
        {
            var coin = player.Inventory.TakeHeld();
            PlayStats.Log($"Бросил монетку в автомат ({given + 1}/{prizes.Length})");
            if (coin != null) Destroy(coin.gameObject);
            StartCoroutine(Dispense());
        }

        IEnumerator Dispense()
        {
            busy = true;
            if (coinClip != null) source.PlayOneShot(coinClip, GameAudio.Sfx);
            yield return new WaitForSeconds(0.25f);
            if (crankClip != null) source.PlayOneShot(crankClip, GameAudio.Sfx);

            Quaternion start = knob.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                knob.localRotation = start * Quaternion.Euler(0f, 0f, 360f * Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            knob.localRotation = start;

            if (given < globeBalls.Length && globeBalls[given] != null) globeBalls[given].SetActive(false);
            Release(prizes[given++]);
            PlayStats.Log($"Из автомата выкатился приз «{prizes[given - 1].displayName}»");
            if (Left == 0) GameEvents.Raise("gumball_empty");
            yield return new WaitForSeconds(0.3f);
            busy = false;
        }

        // Приз появляется у заслонки и выкатывается наружу сам, по физике: следующие призы
        // упираются в лежащие и расталкивают их. Rigidbody снимается, когда приз поднимут (PlayerInventory.Add).
        void Release(Pickup prize)
        {
            Vector3 dir = tray.position - chute.position;
            dir.y = 0f;
            dir.Normalize();
            prize.transform.position = chute.position + dir * 0.6f + Vector3.up * 0.2f;
            prize.gameObject.SetActive(true);
            prize.SetCollidersEnabled(true);

            var body = prize.GetComponent<Rigidbody>();
            if (body == null) body = prize.gameObject.AddComponent<Rigidbody>();
            body.mass = 0.05f;
            body.linearDamping = 0.3f;
            body.angularDamping = 1.5f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = dir * pushSpeed;
        }
    }
}
