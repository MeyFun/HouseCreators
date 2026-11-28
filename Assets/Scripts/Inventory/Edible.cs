using UnityEngine;

namespace HouseCreators
{
    // Съедобный предмет (жвачка). Держишь в руке, прицел ни на что не наведён — E: съесть.
    // Жвачка даёт boostSeconds секунд бесконечной выносливости.
    [RequireComponent(typeof(Pickup))]
    public class Edible : MonoBehaviour
    {
        public float boostSeconds = 10f;
        public string verb = "Съесть";

        public void Eat(PlayerInteractor player)
        {
            var stamina = player.GetComponent<PlayerStamina>();
            if (stamina != null) stamina.Boost(boostSeconds);
            var item = player.Inventory.TakeHeld();
            if (item != null) Destroy(item.gameObject);
            player.ShowMessage($"Мятная свежесть! {boostSeconds:0} секунд без усталости", 2.5f);
            GameEvents.Raise("gum_eaten");
        }
    }
}
