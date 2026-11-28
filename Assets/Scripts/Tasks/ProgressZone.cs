using UnityEngine;

namespace HouseCreators
{
    // Невидимая зона уровня: игрок в неё зашёл — событие eventId (один раз за прохождение).
    // Проверка по положению игрока, а не по триггерам: так же устроены мышеловка и тёмный шкаф.
    public class ProgressZone : MonoBehaviour
    {
        public string eventId;
        public Bounds area;

        Transform player;
        bool fired;

        void Start()
        {
            var p = FindFirstObjectByType<TinyPlayerController>();
            if (p != null) player = p.transform;
        }

        void Update()
        {
            if (fired || player == null) return;
            if (!area.Contains(player.position + Vector3.up * 0.9f)) return;
            fired = true;
            GameEvents.Raise(eventId);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.4f);
            Gizmos.DrawCube(area.center, area.size);
        }
    }
}
