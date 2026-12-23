using UnityEngine;

namespace HouseCreators
{
    // Дверь внизу лестницы в DLC-комнату. Полотно висит на pivot (шарнир у петли);
    // открывается поворотом pivot вокруг вертикали на openAngle градусов.
    public class DlcDoor : MonoBehaviour
    {
        public Transform pivot;
        public float openAngle = 95f;
        public float speed = 120f;

        bool open;
        float current;

        public bool IsOpen => open;

        public void Open() { open = true; }

        public void Close()
        {
            open = false;
            current = 0f;
            if (pivot != null) pivot.localRotation = Quaternion.identity;
        }

        void Update()
        {
            if (pivot == null) return;
            float target = open ? openAngle : 0f;
            if (Mathf.Approximately(current, target)) return;
            current = Mathf.MoveTowards(current, target, speed * Time.deltaTime);
            pivot.localRotation = Quaternion.Euler(0f, current, 0f);
        }
    }
}
