using UnityEngine;

namespace HouseCreators
{
    // Место на полу шкафа, куда можно положить фонарик: он светит на весь шкаф, и руки свободны (для монеток).
    // Держишь фонарик — E: положить. Забрать — обычным E по самому фонарику; тогда здесь снова темно.
    public class FlashlightSpot : Interactable
    {
        public string toolId = "flashlight";
        public Transform anchor;     // где и как лежит фонарик
        public Light lamp;           // свет на весь шкаф, горит, пока фонарик лежит здесь

        Pickup placed;

        // Фонарик лежит здесь, пока его не подобрали (подобранный уходит в инвентарь игрока)
        public bool Lit => placed != null && placed.transform.parent == anchor;

        void Update()
        {
            if (placed != null && !Lit) placed = null;
            if (lamp != null) lamp.enabled = Lit;
        }

        public override string GetAction(PlayerInteractor player)
        {
            if (Lit || player.Inventory == null) return "";
            return player.Inventory.HeldId == toolId ? "Положить фонарик" : "";
        }

        public override string GetStatus(PlayerInteractor player) => Lit ? "Фонарик светит на весь шкаф" : "Сюда можно положить фонарик";

        public override void Interact(PlayerInteractor player)
        {
            var item = player.Inventory.TakeHeld();
            if (item == null) return;
            item.transform.SetParent(anchor, false);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
            item.transform.localScale = Vector3.one;
            item.gameObject.SetActive(true);
            item.SetCollidersEnabled(true);
            placed = item;
            player.ShowMessage("Фонарик светит на весь шкаф — руки свободны", 2.5f);
        }
    }
}
