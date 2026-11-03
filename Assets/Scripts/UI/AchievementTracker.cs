using UnityEngine;

namespace HouseCreators
{
    // Висит на игроке и пару раз в секунду отправляет прогресс в Achievements:
    // подобранные предметы, высоту и этап прохождения (батарейки в отсеке → питание → рост).
    public class AchievementTracker : MonoBehaviour
    {
        public float interval = 0.5f;

        PlayerInventory inventory;
        CapsuleMachine machine;
        int totalItems;
        float nextReport;

        void Start()
        {
            inventory = GetComponent<PlayerInventory>();
            machine = FindFirstObjectByType<CapsuleMachine>();
            totalItems = FindObjectsByType<Pickup>(FindObjectsSortMode.None).Length;
        }

        void Update()
        {
            if (Time.unscaledTime < nextReport) return;
            nextReport = Time.unscaledTime + interval;

            Achievements.ReportItems(inventory.CollectedTotal, totalItems);
            Achievements.ReportHeight(transform.position.y);
            if (machine != null) Achievements.ReportProgress(Progress(machine));
        }

        // 80% — батарейки в отсеке, 90% — машина включена, 100% — игрок вырос
        static float Progress(CapsuleMachine m)
        {
            if (m.State == CapsuleState.Finished) return 1f;
            float batteries = m.bay != null && m.bay.slots.Length > 0 ? (float)m.bay.Filled / m.bay.slots.Length : 0f;
            return batteries * 0.8f + (m.IsPowered || m.State == CapsuleState.Running ? 0.1f : 0f);
        }
    }
}
