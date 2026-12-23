using UnityEngine;

namespace HouseCreators
{
    // Связка базовой сцены с DLC (объект DLC_Connector в Workshop_Room).
    //  Не куплено / нет папки DLC_Kitchen: детские ворота на лестнице на месте, нижняя дверь закрыта, комната пуста.
    //  Куплено и папка на месте: ворота исчезают, дверь открывается, в якоре DLC_Anchor появляется префаб из AssetBundle.
    public class DlcConnector : MonoBehaviour
    {
        public GameObject gate;             // вся группа детских ворот наверху лестницы
        public DlcDoor door;                // дверь внизу лестницы
        public LockedPassage doorSign;      // плашка на двери лестницы (Interactable)
        public LockedPassage gateSign;      // плашка на воротах
        public Transform anchor;            // куда ставится DLC-локация

        public string lockedGateText = "Лестница вниз закрыта. Гостиная и кухня — в DLC «Кухня»";
        public string lockedDoorText = "Доступно в DLC «Кухня» — купите в магазине";

        GameObject spawned;

        void Start() => ApplyState();

        public void ApplyState()
        {
            bool owned = DlcManager.IsOwned;
            bool content = DlcManager.HasContent;
            bool unlocked = owned && content;

            if (gate != null) gate.SetActive(!unlocked);

            string missingFiles = "DLC «Кухня» куплен, но папка DLC_Kitchen не найдена рядом с игрой";
            if (gateSign != null)
            {
                gateSign.status = owned && !content
                    ? "Лестница вниз закрыта. " + missingFiles
                    : lockedGateText;
                gateSign.enabled = !unlocked;
            }
            if (doorSign != null)
            {
                doorSign.status = owned && !content ? missingFiles : lockedDoorText;
                doorSign.enabled = !unlocked;
            }

            if (door != null)
            {
                if (unlocked) door.Open();
                else door.Close();
            }

            if (unlocked)
            {
                if (spawned == null) spawned = DlcManager.Spawn(anchor);
            }
            else if (spawned != null)
            {
                Destroy(spawned);
                spawned = null;
            }
        }

        // Вызывать из магазина при покупке/сбросе, если сцена мастерской уже загружена
        public static void RefreshAll()
        {
            DlcManager.Invalidate();
            foreach (var c in FindObjectsByType<DlcConnector>(FindObjectsSortMode.None))
                c.ApplyState();
        }
    }
}
