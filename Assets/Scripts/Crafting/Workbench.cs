using UnityEngine;

namespace HouseCreators
{
    // Верстак на столе: по E открывает окно крафта (CraftingMenu на игроке) со своими рецептами.
    public class Workbench : Interactable
    {
        public Recipe[] recipes;

        public override string GetAction(PlayerInteractor player) =>
            player.GetComponent<CraftingMenu>() != null ? "Открыть" : "";

        public override void Interact(PlayerInteractor player) => player.GetComponent<CraftingMenu>().Open(this);
    }
}
