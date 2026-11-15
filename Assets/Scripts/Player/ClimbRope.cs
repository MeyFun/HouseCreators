using UnityEngine;

namespace HouseCreators
{
    // Шнурок или ремешок, по которому можно лезть. Триггер-объём вокруг него ловит игрока в прыжке
    // (это делает TinyPlayerController). Игрок висит на оси шнурка (позиция объекта по X/Z),
    // W/S — вверх/вниз, пробел — спрыгнуть. Долез до topY — шагает на полку в сторону exitDirection.
    [RequireComponent(typeof(BoxCollider))]
    public class ClimbRope : MonoBehaviour
    {
        public float topY;                          // высота полки наверху (куда встают ноги)
        public Vector3 exitDirection = Vector3.forward;
        public float exitDistance = 2f;             // насколько шагнуть от оси на полку

        void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    }
}
