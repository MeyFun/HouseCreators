using UnityEngine;

namespace HouseCreators
{
    // Объект, с которым игрок взаимодействует клавишей E.
    // Плашка показывает две строки: «Название.» и «Действие? [E]».
    // Если действие сейчас недоступно (GetAction вернул пустую строку), во второй строке выводится GetStatus — почему нельзя.
    // Оба метода получают игрока: ответ может зависеть от того, что у него в руках.
    public abstract class Interactable : MonoBehaviour
    {
        public string displayName = "Объект";

        public abstract string GetAction(PlayerInteractor player);
        public virtual string GetStatus(PlayerInteractor player) => "";

        public abstract void Interact(PlayerInteractor player);
    }
}
