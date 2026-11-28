using System.Collections;
using UnityEngine;

namespace HouseCreators
{
    // Отсек с механизмом на пульте капсулы. Пока крышка прикручена, о нём не знают: все батарейки вставлены,
    // рычаг включают — его заклинивает, крышку отбрасывает, внутри видно механизм без нескольких шестерёнок.
    // Держишь шестерёнку — E: вставить на пустую ось. Все на месте — механизм крутится, рычаг работает.
    public class GearMechanism : Interactable
    {
        public string gearId = "gear";
        public Transform lid;              // крышка отсека
        public Transform[] emptyAxles;     // оси без шестерёнок
        public Transform[] spinning;       // все шестерёнки механизма (вставленные добавляются сюда же по осям)
        public AudioClip popClip;

        public bool Opened { get; private set; }
        public bool Complete => filled >= emptyAxles.Length;
        public int Missing => emptyAxles.Length - filled;

        int filled;
        AudioSource source;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.5f;
        }

        public override string GetAction(PlayerInteractor player)
        {
            if (!Opened || Complete || player.Inventory == null) return "";
            return player.Inventory.HeldId == gearId ? "Вставить шестерёнку" : "";
        }

        public override string GetStatus(PlayerInteractor player)
        {
            if (!Opened) return "Крышка прикручена винтами";
            if (Complete) return "Механизм собран";
            return $"Не хватает шестерёнок: {emptyAxles.Length - filled}";
        }

        // Вставленные шестерёнки (номера для сохранения)
        readonly System.Collections.Generic.List<int> installed = new System.Collections.Generic.List<int>();
        public int[] InstalledIds => installed.ToArray();

        public override void Interact(PlayerInteractor player)
        {
            Install(player.Inventory.TakeHeld());
            PlayStats.Log($"Вставил шестерёнку в механизм ({filled}/{emptyAxles.Length})");
            if (Complete) GameEvents.Raise("mechanism_fixed");
            player.ShowMessage(Complete ? "Механизм собран — рычаг можно включать" : $"Осталось шестерёнок: {emptyAxles.Length - filled}", 2.5f);
        }

        // Шестерёнка встаёт на следующую пустую ось (из рук игрока или при загрузке сохранения)
        public void Install(Pickup gear)
        {
            if (Complete) return;
            installed.Add(gear.saveId);
            var axle = emptyAxles[filled++];
            gear.transform.SetParent(axle, false);
            gear.transform.localPosition = Vector3.zero;
            gear.transform.localRotation = Quaternion.identity;
            gear.transform.localScale = Vector3.one;
            gear.gameObject.SetActive(true);
            gear.SetCollidersEnabled(false);
            Destroy(gear);   // убираем только Pickup: шестерёнка остаётся в механизме
        }

        // Загрузка сохранения: крышка уже отброшена и лежит на полу
        public void RestoreOpened()
        {
            if (Opened) return;
            Opened = true;
            foreach (var c in lid.GetComponentsInChildren<Collider>()) c.enabled = false;
            lid.SetPositionAndRotation(lid.position + LidThrow, Quaternion.Euler(0f, 30f, 0f));
        }

        static readonly Vector3 LidThrow = new Vector3(-6f, -34f, -8f);   // куда отлетает крышка: с уступа на пол

        // Рычаг пытаются включить, а механизм неполный: при первой попытке крышку отбрасывает
        public void Jam(PlayerInteractor player)
        {
            if (!Opened)
            {
                Opened = true;
                PlayStats.Log($"Рычаг заклинило — крышку механизма отбросило, не хватает шестерёнок: {Missing}");
                if (popClip != null) source.PlayOneShot(popClip, GameAudio.Sfx);
                StartCoroutine(ThrowLid());
                player.ShowMessage($"Рычаг заклинило — крышку отбросило!\nВ механизме не хватает {emptyAxles.Length - filled} шестерёнок", 4f);
            }
            else
            {
                PlayStats.Log($"Попробовал рычаг — не идёт, не хватает шестерёнок: {Missing}");
                player.ShowMessage($"Рычаг не идёт: не хватает шестерёнок ({emptyAxles.Length - filled})", 2.5f);
            }
        }

        IEnumerator ThrowLid()
        {
            Vector3 start = lid.position;
            Vector3 end = start + LidThrow;
            Quaternion r0 = lid.rotation, r1 = r0 * Quaternion.Euler(170f, 40f, 60f);
            foreach (var c in lid.GetComponentsInChildren<Collider>()) c.enabled = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
            {
                Vector3 p = Vector3.Lerp(start, end, t);
                p.y = Mathf.Lerp(start.y, end.y, t * t) + Mathf.Sin(t * Mathf.PI) * 6f;
                lid.SetPositionAndRotation(p, Quaternion.Slerp(r0, r1, t));
                yield return null;
            }
            lid.SetPositionAndRotation(end, Quaternion.Euler(0f, 30f, 0f));
        }

        // Собранный механизм крутится: соседние шестерёнки — в разные стороны
        void Update()
        {
            if (!Complete) return;
            for (int i = 0; i < spinning.Length; i++)
                spinning[i].Rotate(0f, (i % 2 == 0 ? 90f : -90f) * Time.deltaTime, 0f, Space.Self);
            foreach (var axle in emptyAxles) axle.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
        }
    }
}
