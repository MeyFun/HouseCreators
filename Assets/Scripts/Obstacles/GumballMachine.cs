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
            var prize = prizes[given++];
            prize.gameObject.SetActive(true);
            prize.SetCollidersEnabled(false);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                prize.transform.position = Vector3.Lerp(chute.position, tray.position, t);
                yield return null;
            }
            prize.transform.position = tray.position;
            prize.SetCollidersEnabled(true);
            busy = false;
        }
    }
}
