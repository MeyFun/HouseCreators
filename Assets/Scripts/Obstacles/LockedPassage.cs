using UnityEngine;

namespace HouseCreators
{
    // Закрытый проход в часть дома, которой пока нет (DLC): при наведении только объясняет, почему не пройти.
    public class LockedPassage : Interactable
    {
        [TextArea] public string status = "Сюда пока не попасть";

        public override string GetAction(PlayerInteractor player) => "";
        public override string GetStatus(PlayerInteractor player) => status;
        public override void Interact(PlayerInteractor player) { }
    }
}
