using UnityEngine;

namespace HouseCreators
{
    // Взведённая мышеловка на чердаке: батарейка лежит прямо на приманке, взять её нельзя — защёлкнет.
    // С распоркой в руках — E: распорка встаёт в пружину, мышеловка обезврежена, батарейку можно поднять.
    public class MouseTrap : Interactable
    {
        public string toolId = "spacer";
        public Pickup battery;
        public Transform spacerSpot;   // куда встаёт распорка (между скобой и основанием)

        bool disarmed;

        void Start()
        {
            if (battery != null && !disarmed) battery.SetCollidersEnabled(false);
        }

        public override string GetAction(PlayerInteractor player)
        {
            if (disarmed || player.Inventory == null) return "";
            return player.Inventory.HeldId == toolId ? "Вставить распорку" : "";
        }

        public override string GetStatus(PlayerInteractor player) => disarmed
            ? "Мышеловка обезврежена"
            : "Мышеловка взведена: батарейку не взять. Нужна распорка, чтобы заклинить пружину";

        public override void Interact(PlayerInteractor player)
        {
            var spacer = player.Inventory.TakeHeld();
            spacer.transform.SetParent(spacerSpot, false);
            spacer.transform.localPosition = Vector3.zero;
            spacer.transform.localRotation = Quaternion.identity;
            spacer.transform.localScale = Vector3.one;
            spacer.gameObject.SetActive(true);
            spacer.SetCollidersEnabled(false);
            Destroy(spacer);   // убираем только Pickup: распорка остаётся в мышеловке
            disarmed = true;
            battery.SetCollidersEnabled(true);
            player.ShowMessage("Пружина заклинена — батарейку можно взять", 2.5f);
        }
    }
}
