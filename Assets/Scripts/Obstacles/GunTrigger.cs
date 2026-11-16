using UnityEngine;

namespace HouseCreators
{
    // Курок пистолета с присоской: E — выстрел (сам пистолет решает, попадёт ли в шкаф)
    public class GunTrigger : Interactable
    {
        public SuctionGun gun;

        public override string GetAction(PlayerInteractor player) => gun != null && gun.GetAction(player) == "Повернуть" ? "Нажать на курок" : "";
        public override string GetStatus(PlayerInteractor player) => "Уже выстрелил";
        public override void Interact(PlayerInteractor player) => gun.Pull(player);
    }
}
