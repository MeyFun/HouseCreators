using UnityEngine;

namespace HouseCreators
{
    // Предмет, который можно поднять (E) в инвентарь. Сам объект не удаляется: в инвентаре он спрятан,
    // в руках — висит перед камерой, в отсеке — лежит в гнезде.
    public class Pickup : Interactable
    {
        public string itemId = "item";
        public Sprite icon;   // картинка для инвентаря и верстака — запекается сборщиком из модели предмета
        public bool Collected { get; set; }   // уже подобран (журнал задач: «достать батарейку из мышеловки»)
        public int saveId;                    // номер для сохранения — раздаёт генератор сцены (Build Room)

        [Header("Вид в руках")]
        public Vector3 handEuler = new Vector3(10f, -25f, -60f);
        public float handScale = 0.35f;

        public override string GetAction(PlayerInteractor player) => player.Inventory != null ? "Поднять" : "";

        public override void Interact(PlayerInteractor player)
        {
            if (!player.Inventory.Add(this)) player.ShowMessage("Инвентарь полон", 2f);
        }

        // Пока предмет в руках или в отсеке, луч взаимодействия и игрок не должны в него упираться
        public void SetCollidersEnabled(bool on)
        {
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = on;
        }
    }
}
