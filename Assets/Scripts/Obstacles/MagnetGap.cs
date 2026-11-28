using System.Collections;
using UnityEngine;

namespace HouseCreators
{
    // Щель между рёбрами батареи отопления: внутри застряла батарейка, рукой не достать.
    // С магнитом на нитке в руках — E: магнит опускается, батарейка поднимается из щели и попадает в инвентарь.
    // Магнит остаётся у игрока.
    public class MagnetGap : Interactable
    {
        public string toolId = "magnet_thread";
        public Pickup battery;
        public float liftHeight = 1.6f;
        public float liftTime = 0.8f;

        bool busy, done;

        // Пока батарейка в щели, луч попадает в саму щель, а не в батарейку
        void Start()
        {
            if (battery != null) battery.SetCollidersEnabled(false);
        }

        public override string GetAction(PlayerInteractor player)
        {
            if (done || busy || player.Inventory == null) return "";
            return player.Inventory.HeldId == toolId ? "Опустить магнит" : "";
        }

        public override string GetStatus(PlayerInteractor player)
        {
            if (done) return "Пусто";
            if (busy) return "Тянем...";
            return "В щели застряла батарейка. Рукой не достать — нужен магнит на нитке";
        }

        public override void Interact(PlayerInteractor player) => StartCoroutine(Lift(player));

        public bool Done => done;
        public void RestoreDone() => done = true;   // загрузка сохранения: батарейку уже вытащили

        IEnumerator Lift(PlayerInteractor player)
        {
            busy = true;
            Vector3 from = battery.transform.position;
            Vector3 to = from + Vector3.up * liftHeight;
            for (float t = 0f; t < 1f; t += Time.deltaTime / liftTime)
            {
                battery.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            PlayStats.Log("Вытащил батарейку из щели батареи магнитом на нитке");
            player.Inventory.Add(battery);
            player.ShowMessage("Батарейка вытащена магнитом", 2f);
            busy = false;
            done = true;
        }
    }
}
