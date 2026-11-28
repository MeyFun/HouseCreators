using UnityEngine;

namespace HouseCreators
{
    // Шнурок или ремешок, по которому можно лезть. Триггер-объём вокруг него ловит игрока в прыжке
    // (это делает TinyPlayerController). Игрок висит перед шнурком (со стороны, противоположной полке),
    // W/S — вверх/вниз, пробел — спрыгнуть. Долез до topY — шагает на полку в сторону exitDirection.
    // Сполз ниже конца шнурка (BottomY) — отпускает его и падает.
    [RequireComponent(typeof(BoxCollider))]
    public class ClimbRope : MonoBehaviour
    {
        public float topY;                          // высота полки наверху (куда встают ноги)
        public Vector3 exitDirection = Vector3.forward;
        public float exitDistance = 2f;             // насколько шагнуть от оси на полку
        public float staminaFactor = 1f;            // 0 — верёвка с узлами: висеть и лезть можно без устали

        BoxCollider box;

        // Нижний конец шнурка — низ триггер-объёма
        public float BottomY
        {
            get
            {
                if (box == null) box = GetComponent<BoxCollider>();
                return transform.TransformPoint(box.center - Vector3.up * box.size.y * 0.5f).y;
            }
        }

        void Reset() => GetComponent<BoxCollider>().isTrigger = true;
    }
}
