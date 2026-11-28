using UnityEngine;

namespace HouseCreators
{
    // Моток верёвки на панели пульта. Первый раз игрок поднимается к пульту долгим путём через комнату,
    // а наверху может сбросить верёвку до пола — потом от капсулы к пульту быстро, по верёвке.
    // Верёвка с узлами: выносливость на ней не тратится (staminaFactor = 0), иначе 34 единицы не пролезть.
    public class RopeDrop : Interactable
    {
        public GameObject coil;       // свёрнутый моток на панели
        public GameObject rope;       // свисающая верёвка с триггером ClimbRope (до сброса выключена)

        public bool Dropped { get; private set; }

        public override string GetAction(PlayerInteractor player) => Dropped ? "" : "Спустить верёвку вниз";
        public override string GetStatus(PlayerInteractor player) => "Верёвка спущена до пола";

        public override void Interact(PlayerInteractor player)
        {
            if (Dropped) return;
            Drop();
            PlayStats.Log("Спустил верёвку от пульта до пола");
            player.ShowMessage("Верёвка спущена — теперь от капсулы к пульту можно подняться по ней", 3.5f);
        }

        // Из сохранения — без сообщений
        public void Drop()
        {
            Dropped = true;
            if (coil != null) coil.SetActive(false);
            rope.SetActive(true);
        }
    }
}
