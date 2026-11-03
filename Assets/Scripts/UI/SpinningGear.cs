using UnityEngine;

namespace HouseCreators
{
    // Медленно вращает шестерёнку на фоне меню. Скорость в градусах в секунду, знак — направление
    // (сцепленные шестерёнки крутятся в разные стороны). Время без учёта паузы: меню паузы тоже «живое».
    public class SpinningGear : MonoBehaviour
    {
        public float speed = 10f;

        void Update() => transform.Rotate(0f, 0f, speed * Time.unscaledDeltaTime);
    }
}
