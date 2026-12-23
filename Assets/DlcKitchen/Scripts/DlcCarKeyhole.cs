using UnityEngine;

namespace HouseCreators.Dlc
{
    // Замочная скважина машинки: E с ключом в руке — завести машинку.
    public class DlcCarKeyhole : Interactable
    {
        public DlcCar car;

        public override string GetAction(PlayerInteractor player)
        {
            if (car == null || car.HasKey) return "";
            if (player != null && player.Inventory != null && player.Inventory.HeldId == car.keyItemId)
                return "Вставить ключ";
            return "";
        }

        public override string GetStatus(PlayerInteractor player)
        {
            if (car != null && car.HasKey) return "Ключ уже в замке";
            return "Заперто — нужен ключ";
        }

        public override void Interact(PlayerInteractor player)
        {
            if (car == null || player == null || player.Inventory == null) return;
            var held = player.Inventory.TakeHeld();
            if (car.InsertKey(held))
                player.ShowMessage("Ключ в замке — машинка заведена", 2.5f);
        }
    }
}
