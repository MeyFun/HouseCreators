using UnityEngine;
using UnityEngine.InputSystem;

namespace HouseCreators
{
    // Отладочная панель для плейтеста (ЛР4, этап 4*), F1 — показать/скрыть.
    // Аналоги показателей из задания: «золото» — предметы, «золото в минуту» — предметов в минуту,
    // «опыт до уровня» — что осталось до следующей ключевой точки, таймер текущей зоны, число смертей.
    public class DebugOverlay : MonoBehaviour
    {
        public bool visible;

        PlayerInventory inventory;
        PlayerStamina stamina;
        CapsuleMachine machine;
        GearMechanism mechanism;
        GumballMachine gumball;
        int totalItems;
        GUIStyle box, text;

        void Start()
        {
            inventory = GetComponent<PlayerInventory>();
            stamina = GetComponent<PlayerStamina>();
            machine = FindFirstObjectByType<CapsuleMachine>();
            mechanism = FindFirstObjectByType<GearMechanism>();
            gumball = FindFirstObjectByType<GumballMachine>();
            totalItems = FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
            {
                visible = !visible;
                PlayStats.Log(visible ? "Открыл отладочную панель (F1)" : "Закрыл отладочную панель (F1)");
            }
        }

        void OnGUI()
        {
            if (!visible || inventory == null) return;
            if (box == null)
            {
                box = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft };
                text = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
                text.normal.textColor = Color.white;
            }

            float play = SaveSystem.LoadedRunTime + Time.timeSinceLevelLoad;
            var zones = LevelZones.Instance;
            int inBay = machine != null && machine.bay != null ? machine.bay.Filled : 0;
            int gearsIn = mechanism != null ? mechanism.emptyAxles.Length - mechanism.Missing : 0;
            int coinsGiven = gumball != null ? gumball.Given : 0;
            float perMinute = inventory.CollectedTotal / Mathf.Max(1f / 60f, play / 60f);

            string s =
                "<b>ОТЛАДКА (F1)</b>\n" +
                $"Время игры: {Clock(play)}\n" +
                $"Зона: {(zones != null ? zones.CurrentName : "—")}  <b>{(zones != null ? Clock(zones.CurrentTime) : "")}</b>\n" +
                $"Смертей (возвратов на старт): {(zones != null ? zones.Deaths : 0)}\n" +
                $"   последняя: {(zones != null ? zones.LastDeath : "—")}\n" +
                $"Предметов: {inventory.CollectedTotal}/{totalItems}  ({perMinute:0.0} в минуту)\n" +
                $"Батарейки: в пульте {inBay} + в кармане {inventory.Count("battery")} / 5\n" +
                $"Шестерёнки: в механизме {gearsIn} + в кармане {inventory.Count("gear")} / 3\n" +
                $"Монетки: брошено {coinsGiven} + в кармане {inventory.Count("coin")} / 4\n" +
                $"До ключевой точки: {NextKeyPoint(inBay)}\n" +
                $"Выносливость: {(stamina != null ? stamina.Current : 0):0.0}/{(stamina != null ? stamina.max : 0):0}\n" +
                $"balance.csv: {BalanceConfig.Count} параметров\n" +
                $"<size=11>Журнал: {LevelZones.LogPath}</size>";

            var area = new Rect(12, 12, 470, 290);
            GUI.Box(area, GUIContent.none, box);
            GUI.Box(area, GUIContent.none, box);   // второй слой — фон темнее
            GUI.Label(new Rect(22, 18, 455, 285), s, text);
        }

        // Аналог «опыта до следующего уровня»: что осталось до ближайшей из трёх ключевых точек (лист «Игроки»)
        string NextKeyPoint(int inBay)
        {
            bool tool = inventory.EverHad("magnet_thread") || inventory.EverHad("spacer");
            if (!tool) return "первый инструмент — собрать на верстаке магнит на нитке или распорку";
            int batteries = inBay + inventory.Count("battery");
            if (inBay < 5) return $"все 5 батареек — найти {5 - batteries}, вставить {5 - inBay}";
            if (mechanism != null && !mechanism.Complete) return $"финал — шестерёнок не хватает: {mechanism.Missing}";
            return machine != null && machine.IsBusy ? "игра пройдена" : "финал — включить рычаг и войти в капсулу";
        }

        static string Clock(float seconds) => $"{(int)(seconds / 60):00}:{(int)(seconds % 60):00}";
    }
}
