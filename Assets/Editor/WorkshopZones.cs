using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HouseCreators.EditorTools
{
    // Зоны уровня для отладочной панели и журнала плейтеста (ЛР4). Названия — как на листе «Уровень»
    // таблицы ЛР4_Баланс.xlsx. Точки — с маршрутов бота: основной маршрут делится на 7 зон по названиям
    // участков, побочные ветки (батарея, коридор, тумбочка, стена, спальня, крысиная дыра, комод) — по одной зоне.
    // Зоны «15. Обратно к пульту» и «18. Финал» — повтор маршрута: на панели это снова зоны 1–7.
    public static partial class WorkshopRoomBuilder
    {
        // Первые участки зон 1–7 основного маршрута
        static readonly (string node, string zone)[] RouteZoneStarts =
        {
            ("Старт в капсуле", "1. Пол мастерской"),
            ("Ящик 16.5", "2. Комод и рабочий стол"),
            ("Книги 26.5", "3. Настенные полки"),
            ("Книжный шкаф 49", "4. Книжный шкаф"),
            ("Наличник двери 54.5", "5. Дверь и платяной шкаф"),
            ("Чердак 71", "6. Чердак"),
            ("Внутри светильника", "7. Светильник и пульт"),
        };

        static void LevelZonesObject(Transform root)
        {
            var names = new List<string>();
            var points = new List<Vector3>();
            var zoneOf = new List<int>();

            void Add(string zone, IEnumerable<Vector3> at)
            {
                int z = names.IndexOf(zone);
                if (z < 0) { names.Add(zone); z = names.Count - 1; }
                foreach (var p in at) { points.Add(p); zoneOf.Add(z); }
            }

            string current = RouteZoneStarts[0].zone;
            foreach (var n in Route)
            {
                foreach (var s in RouteZoneStarts) if (s.node == n.name) current = s.zone;
                Add(current, new[] { n.pos });
            }

            Add("8. Батарея отопления + верстак", RadiatorBranch().Select(n => n.pos));
            foreach (var (branch, nodes) in CorridorBranches())
            {
                string zone = branch.StartsWith("Коридор") ? "9. Коридор"
                    : branch.StartsWith("Тумбочка") ? "10. Тумбочка для обуви"
                    : branch.StartsWith("Стена") || branch.StartsWith("Полочка") ? "11. Стена над дверью"
                    : branch.StartsWith("Чердак") ? "16. Чердак → крысиная дыра"
                    : branch.Contains("комода") ? "17. Вешалка и комод спальни"
                    : "13. Спальня: кровать и стол";
                Add(zone, nodes.Select(n => n.pos));
            }
            Add("12. Самолётик и шредер", PlanePath.Concat(new[] { V(TableX0 + 10, TableTop, (TableZ0 + TableZ1) * 0.5f), V(TableX1 - 6, TableTop, TableZ0 + 6) }));

            // Шкаф спальни: автомат с жвачкой и пол внутри; вешалка — к зоне 17
            var gumball = Object.FindFirstObjectByType<GumballMachine>();
            if (gumball != null)
                Add("14. Шкаф спальни", new[] { gumball.transform.position + V(-4, 0, 0), gumball.transform.position + V(-4, 0, -8), gumball.transform.position + V(-4, 0, 8) });
            var hanger = Object.FindObjectsByType<ClimbRope>(FindObjectsSortMode.None).FirstOrDefault(r => r.name.StartsWith("HangerRope"));
            if (hanger != null)
                Add("17. Вешалка и комод спальни", new[] { hanger.transform.position, V(hanger.transform.position.x, hanger.BottomY, hanger.transform.position.z) });

            var go = new GameObject("LevelZones");
            go.transform.SetParent(root, false);
            var zones = go.AddComponent<LevelZones>();
            zones.zoneNames = names.ToArray();
            zones.points = points.ToArray();
            zones.pointZone = zoneOf.ToArray();
            Debug.Log($"[Workshop] Зоны для плейтеста: {names.Count} зон, {points.Count} точек");
        }
    }
}
