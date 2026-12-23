using UnityEngine;

namespace HouseCreators.Dlc
{
    // Кресло водителя: E — сесть в машинку / встать.
    public class DlcCarSeat : Interactable
    {
        public DlcCar car;

        TinyPlayerController Player(PlayerInteractor p) => p != null ? p.GetComponent<TinyPlayerController>() : null;

        public override string GetAction(PlayerInteractor player)
        {
            if (car == null) return "";
            if (car.PlayerSeated) return car.IsSeated(Player(player)) ? "Встать" : "";
            return "Сесть в машинку";
        }

        public override string GetStatus(PlayerInteractor player) => "Кресло водителя";

        public override void Interact(PlayerInteractor player)
        {
            if (car != null) car.ToggleSeat(Player(player));
        }
    }
}
