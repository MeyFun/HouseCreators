using UnityEngine;

namespace HouseCreators
{
    // Отсек питания на пульте: 5 гнёзд под батарейки. Батарейку нужно держать в руках (выбрать через Q) и нажать E.
    // Пока отсек не заполнен, рычаг питания не включает машину.
    public class BatteryBay : Interactable
    {
        public string itemId = "battery";
        public Transform[] slots;

        public int Filled { get; private set; }
        public bool IsFull => Filled >= slots.Length;

        public override string GetAction(PlayerInteractor player) =>
            !IsFull && player.Inventory != null && player.Inventory.HeldId == itemId ? "Поместить батарейку в отсек" : "";

        public override string GetStatus(PlayerInteractor player)
        {
            string count = $"Батареек: {Filled}/{slots.Length}";
            if (IsFull) return count + ". Энергии достаточно";
            bool hasBattery = player.Inventory != null && player.Inventory.Count(itemId) > 0;
            return count + (hasBattery
                ? $". Возьмите батарейку в руки (зажмите {GameInput.KeyName(GameAction.Inventory)})"
                : ". Найдите батарейки");
        }

        // Вставленные батарейки (номера для сохранения)
        readonly System.Collections.Generic.List<int> installed = new System.Collections.Generic.List<int>();
        public int[] InstalledIds => installed.ToArray();

        public override void Interact(PlayerInteractor player)
        {
            Install(player.Inventory.TakeHeld());
            PlayStats.Log($"Вставил батарейку в пульт ({Filled}/{slots.Length})");
            if (IsFull) player.ShowMessage("Отсек заполнен.\nВ машине есть энергия", 2.5f);
        }

        // Батарейка встаёт в следующее гнездо (из рук игрока или при загрузке сохранения)
        public void Install(Pickup battery)
        {
            if (IsFull) return;
            installed.Add(battery.saveId);
            var slot = slots[Filled++];
            battery.transform.SetParent(slot, false);
            battery.transform.localPosition = Vector3.zero;
            battery.transform.localRotation = Quaternion.identity;
            battery.transform.localScale = Vector3.one;
            battery.gameObject.SetActive(true);
            battery.SetCollidersEnabled(false);
            Destroy(battery);   // убираем только компонент Pickup: батарейка в отсеке больше не поднимается
        }
    }
}
