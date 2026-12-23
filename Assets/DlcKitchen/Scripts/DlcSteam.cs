using System.Reflection;
using UnityEngine;

namespace HouseCreators.Dlc
{
    // Струя пара над кастрюлей: подбрасывает игрока вверх и нагревает его.
    // Работает по проверке границ триггера после обычного Update игрока, чтобы не зависеть от OnTriggerStay.
    [DefaultExecutionOrder(200)]
    public class DlcSteam : MonoBehaviour
    {
        public DlcHeat heat;
        public float liftSpeed = 7f;
        public float heatPerSecond = 32f;

        BoxCollider zone;
        static readonly FieldInfo VelocityField =
            typeof(TinyPlayerController).GetField("velocity", BindingFlags.Instance | BindingFlags.NonPublic);
        TinyPlayerController cachedPlayer;

        void Awake()
        {
            zone = GetComponent<BoxCollider>();
        }

        void Update()
        {
            if (zone == null) return;
            if (cachedPlayer == null) cachedPlayer = FindFirstObjectByType<TinyPlayerController>();
            var player = cachedPlayer;
            if (player == null || player.movementLocked || player.IsRiding) return;

            Vector3 center = player.transform.position + Vector3.up * 0.9f;
            if (!zone.bounds.Contains(center)) return;

            if (heat != null) heat.Add(heatPerSecond * Time.deltaTime);
            Lift(player);
        }

        void Lift(TinyPlayerController player)
        {
            if (VelocityField != null)
            {
                var v = (Vector3)VelocityField.GetValue(player);
                v.y = Mathf.Max(v.y, liftSpeed);
                VelocityField.SetValue(player, v);
            }
            // если игрок ещё стоит на опоре, чуть приподнимаем, чтобы контроллер перешёл в воздух
            var cc = player.GetComponent<CharacterController>();
            if (cc != null && cc.enabled && cc.isGrounded)
                cc.Move(Vector3.up * 0.12f);
        }
    }
}
