using UnityEngine;

namespace HouseCreators
{
    // Объект, с которым игрок взаимодействует клавишей E.
    // Плашка показывает две строки: «Название.» и «Действие? [E]».
    // Если действие сейчас недоступно (ActionText пустой), во второй строке выводится StatusText — почему нельзя.
    public abstract class Interactable : MonoBehaviour
    {
        public string displayName = "Объект";

        public abstract string ActionText { get; }
        public virtual string StatusText => "";

        public abstract void Interact(PlayerInteractor player);
    }
}
