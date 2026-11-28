using UnityEngine;

namespace HouseCreators
{
    // Стопка листов бумаги на полочке над дверью. E — сложить самолётик (копия спрятанного шаблона).
    // Одновременно лежит только один самолётик; когда он улетел в шредер, можно сложить новый — листов сколько угодно.
    public class PaperStack : Interactable
    {
        public PaperPlane template;     // выключенный самолётик с готовой траекторией
        public Transform spawnPoint;    // где появляется сложенный самолётик

        PaperPlane current;

        public override string GetAction(PlayerInteractor player) => current == null ? "Сложить самолётик" : "";

        public override string GetStatus(PlayerInteractor player) => "Самолётик уже сложен — садись на него";

        public override void Interact(PlayerInteractor player)
        {
            if (current != null) return;
            current = Instantiate(template, spawnPoint.position, spawnPoint.rotation, template.transform.parent);
            current.name = "PaperPlane";
            current.stack = this;
            current.gameObject.SetActive(true);
            player.ShowMessage("Самолётик готов", 1.5f);
            PlayStats.Log("Сложил бумажный самолётик");
        }

        public void PlaneGone(PaperPlane plane)
        {
            if (current == plane) current = null;
        }
    }
}
