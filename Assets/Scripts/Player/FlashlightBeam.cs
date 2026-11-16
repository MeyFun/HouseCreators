using UnityEngine;

namespace HouseCreators
{
    // Луч мини-фонарика: прожектор на камере, горит, пока фонарик в руке.
    // Освещает и тёмные места на своём слое освещения (внутри шкафа), куда свет комнаты не попадает.
    [RequireComponent(typeof(Light))]
    public class FlashlightBeam : MonoBehaviour
    {
        public string itemId = "flashlight";
        public PlayerInventory inventory;

        Light beam;

        void Awake() => beam = GetComponent<Light>();

        void Update() => beam.enabled = inventory != null && inventory.HeldId == itemId;
    }
}
