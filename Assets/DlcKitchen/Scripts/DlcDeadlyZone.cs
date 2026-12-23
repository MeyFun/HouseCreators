using UnityEngine;

namespace HouseCreators.Dlc
{
    // Смертельная зона (вытяжка на кухне): попал — сообщение и возврат на старт.
    public class DlcDeadlyZone : MonoBehaviour
    {
        public string reason = "hood";
        public string message = "Вытяжка! Возврат на старт";
        public DlcHeat heat;

        float readyAt;

        void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<TinyPlayerController>();
            if (player == null || Time.time < readyAt) return;
            readyAt = Time.time + 1.0f;
            if (heat != null) heat.ResetHeat();
            var interactor = player.GetComponent<PlayerInteractor>();
            if (interactor != null) interactor.ShowMessage(message, 3f);
            player.Respawn(reason);
        }
    }
}
