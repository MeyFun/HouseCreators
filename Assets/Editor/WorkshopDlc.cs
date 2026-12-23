using UnityEngine;
using UnityEditor;

namespace HouseCreators.EditorTools
{
    // Вход в DLC «Кухня» внизу лестницы (часть генератора Workshop_Room).
    // Базовая сцена содержит:
    //  - нижнюю площадку и пустую комнату за дверью (пол/стены/потолок) — до покупки DLC там пусто;
    //  - дверь в западной стене комнаты с плашкой LockedPassage «доступно в DLC»;
    //  - якорь DLC_Anchor в центре комнаты — в него DlcConnector ставит префаб из папки DLC_Kitchen;
    //  - DLC_Connector, который убирает детские ворота наверху лестницы и открывает дверь, когда DLC куплено.
    public static partial class WorkshopRoomBuilder
    {
        static GameObject dlcBabyGate;      // заполняется в BabyGate()
        static LockedPassage dlcGateSign;

        static void DlcEntrance(Transform p)
        {
            const float floorY = -StairDrop;            // -71
            const float wallX = 224f;                   // = StairX1, восточная стена лестничного пролёта
            const float wallX1 = wallX + T;             // 225.5
            const float wallCenterX = wallX + T * 0.5f; // 224.75
            // Гостиная: длина 150 (как у основной комнаты), глубина 250, высота 60 — чуть выше дверного проёма (50.6)
            const float roomW = W, roomD = D * 2f, roomH = 60f;
            const float roomX1 = wallX1 + roomW;        // 375.5 — стена между гостиной и кухней
            const float doorZ = 175f;
            const float roomZ0 = doorZ - roomD * 0.5f;  // 50
            const float roomZ1 = doorZ + roomD * 0.5f;  // 300
            // Кухня — обычная комната 150×125 (как основная), высота та же 60
            const float kitchenW = 150f, kitchenD = 125f;
            const float kitchenX1 = roomX1 + T + kitchenW; // 527
            const float kitchenZ0 = doorZ - kitchenD * 0.5f; // 112.5
            const float kitchenZ1 = doorZ + kitchenD * 0.5f; // 237.5
            const float doorHalf = 16f;                 // ширина полотна 32
            const float holeHalf = 13.75f;              // проём 27.5, как у двери спальни
            const float holeTop = floorY + 50.6f;       // -20.4
            const float wallBottom = -StairDrop - 5f;   // -76
            const float ceilY = floorY + roomH;         // -11
            const float wallTop = ceilY + 1f;           // -10
            const float stairWallTop = H + 1f;          // 71 — западная стена закрывает лестничный пролёт на всю высоту

            var shell = Group(p, "DLC_Room");
            // Западная стена гостиной одновременно закрывает лестничный пролёт с востока; в ней дверной проём
            Box(shell, "Wall_W_South", V(wallX, wallBottom, roomZ0 - T), V(wallX1, stairWallTop, doorZ - holeHalf), "Wall");
            Box(shell, "Wall_W_North", V(wallX, wallBottom, doorZ + holeHalf), V(wallX1, stairWallTop, roomZ1 + T), "Wall");
            Box(shell, "Wall_W_Top", V(wallX, holeTop, doorZ - holeHalf), V(wallX1, stairWallTop, doorZ + holeHalf), "Wall");

            Box(shell, "Floor", V(wallX, floorY - 1f, roomZ0 - T), V(kitchenX1 + T, floorY, roomZ1 + T), "FloorWood");
            Box(shell, "Ceiling_Living", V(wallX1, ceilY, roomZ0 - T), V(roomX1 + T, ceilY + 1f, roomZ1 + T), "Ceiling");
            Box(shell, "Ceiling_Kitchen", V(roomX1 + T, ceilY, kitchenZ0 - T), V(kitchenX1 + T, ceilY + 1f, kitchenZ1 + T), "Ceiling");
            Box(shell, "Wall_N", V(wallX1, floorY - 1f, roomZ1), V(roomX1 + T, ceilY + 1f, roomZ1 + T), "Wall");
            Box(shell, "Wall_S", V(wallX1, floorY - 1f, roomZ0 - T), V(roomX1 + T, ceilY + 1f, roomZ0), "Wall");
            // Стена между гостиной и кухней с проёмом под дверь (z 175±13.75, до высоты 50.6)
            Box(shell, "Wall_Mid_South", V(roomX1, floorY - 1f, roomZ0), V(roomX1 + T, ceilY + 1f, doorZ - holeHalf), "Wall");
            Box(shell, "Wall_Mid_North", V(roomX1, floorY - 1f, doorZ + holeHalf), V(roomX1 + T, ceilY + 1f, roomZ1), "Wall");
            Box(shell, "Wall_Mid_Top", V(roomX1, holeTop, doorZ - holeHalf), V(roomX1 + T, ceilY + 1f, doorZ + holeHalf), "Wall");
            // Кухня: обычная комната 150×125×60, стены снаружи от общей стены
            Box(shell, "Kitchen_Wall_N", V(roomX1 + T, floorY - 1f, kitchenZ1), V(kitchenX1 + T, ceilY + 1f, kitchenZ1 + T), "Wall");
            Box(shell, "Kitchen_Wall_S", V(roomX1 + T, floorY - 1f, kitchenZ0 - T), V(kitchenX1 + T, ceilY + 1f, kitchenZ0), "Wall");
            Box(shell, "Kitchen_Wall_E", V(kitchenX1, floorY - 1f, kitchenZ0 - T), V(kitchenX1 + T, ceilY + 1f, kitchenZ1 + T), "Wall");

            // Дверь в проёме. Модель пака при yaw 0 шириной по Z; отражаем по Z, чтобы петли были на южной стойке
            var door = PrefabFit(p, Nappin + "(Prb)Door.prefab", 0f,
                V(wallCenterX - 2.5f, floorY - DoorSink, doorZ - doorHalf),
                V(wallCenterX + 2.5f, floorY + DoorTop, doorZ + doorHalf), "Door_DLC");
            var frameRenderer = FindDeep(door.transform, "door_frame").GetComponent<Renderer>();
            ScaleAlongWorld(door.transform, Vector3.forward, -1f);
            ScaleAlongWorld(door.transform, Vector3.right, (T + 2f * DoorCasing) / frameRenderer.bounds.size.x);
            door.transform.position += Vector3.right * (wallCenterX - frameRenderer.bounds.center.x);
            UseMeshColliders(door);

            // Полотно выносим из модели и вешаем на шарнир (pivot), чтобы DlcDoor открывал его в рантайме
            var leaf = door.transform.Find("door/door_body") ?? FindDeep(door.transform, "door_body");
            if (PrefabUtility.IsPartOfPrefabInstance(door))
                PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(door),
                    PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            leaf.SetParent(p, true);
            var leafBounds = leaf.GetComponentInChildren<Renderer>().bounds;
            var pivotGo = new GameObject("DoorPivot");
            pivotGo.transform.SetParent(p, false);
            pivotGo.transform.position = new Vector3(wallCenterX, floorY, leafBounds.min.z);
            pivotGo.transform.rotation = Quaternion.identity;
            leaf.SetParent(pivotGo.transform, true);
            // Префаб двери помечен Static Batching: статичное полотно не двигалось бы при открытии в рантайме
            foreach (var t in leaf.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.isStatic = false;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            }
            var dlcDoor = pivotGo.AddComponent<DlcDoor>();
            dlcDoor.pivot = pivotGo.transform;
            dlcDoor.openAngle = 95f;

            // Плашка на двери: до покупки DLC при наведении объясняет, где взять гостиную и кухню
            var doorSign = leaf.gameObject.AddComponent<LockedPassage>();
            doorSign.displayName = "Дверь в гостиную";
            doorSign.status = "Доступно в DLC «Кухня» — купите в магазине";

            // Якорь DLC: центр гостиной, пол на -71, +X — вглубь комнаты (кухня за стеной roomX1)
            var anchor = new GameObject("DLC_Anchor");
            anchor.transform.SetParent(p, false);
            anchor.transform.position = new Vector3((wallX1 + roomX1) * 0.5f, floorY, doorZ);
            anchor.transform.rotation = Quaternion.identity;

            // Связка: ворота наверху лестницы, дверь внизу, плашки и якорь
            var connGo = new GameObject("DLC_Connector");
            connGo.transform.SetParent(p, false);
            var conn = connGo.AddComponent<DlcConnector>();
            conn.gate = dlcBabyGate;
            conn.gateSign = dlcGateSign;
            conn.door = dlcDoor;
            conn.doorSign = doorSign;
            conn.anchor = anchor.transform;

            // Свет в гостиной, чтобы открытая дверь не вела в темноту
            PointLight(p, "DLC_Room_Lamp", V((wallX1 + roomX1) * 0.5f, ceilY - 8f, doorZ), new Color(1f, 0.92f, 0.8f), 300f, 2200f);
        }
    }
}
