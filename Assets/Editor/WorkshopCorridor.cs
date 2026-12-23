using System.Collections.Generic;
using UnityEngine;

namespace HouseCreators.EditorTools
{
    // Второй этаж за дверью мастерской — буква «Т» (вид сверху):
    //  перекладина — коридор от нашей двери на север до открытой двери во вторую комнату;
    //  ножка — из середины коридора на восток: площадка и лестница вниз (закрыта детскими воротами, низ — DLC:
    //  гостиная с гонкой и кухня).
    // У западной стены коридора — тумбочка для обуви: паркур по 1-му ярусу → шнурок → 2-й ярус → ремешок сумки →
    // верх, где лежит батарейка. С верха тумбочки — паркур по стене к полочке над дверью мастерской; там листы бумаги:
    // сложенный самолётик сам летит вдоль коридора в спальню на стол со шредером (стол — только так).
    public static partial class WorkshopRoomBuilder
    {
        // Дверной проём мастерской (северная стена) — в нём стоит модель двери
        const float DoorX0 = 56f, DoorX1 = 88f, DoorTop = 52.5f;
        // У рамки модели высокий порог (2.4 — выше прыжка): утапливаем модель в пол, порог выступает на 0.07
        const float DoorSink = 2.45f;
        // Проём в стене — по внутреннему краю рамки (стойки x 56.5–58 и 86–88, перекладина с 50.5): рамка стоит
        // перед стеной с зазором, и проём по её внешнему краю светился щелью сбоку от стоек
        const float DoorHoleX0 = 58.3f, DoorHoleX1 = 85.8f, DoorHoleTop = 50.6f;

        // Коридор: x 52–92 (1.6 м), z 125–225 (4 м)
        const float CorX0 = 52f, CorX1 = 92f, CorZ1 = 225f;
        // Ножка «Т»: z 155–195, площадка до x 112, дальше лестница вниз на целый этаж
        const float StemZ0 = 155f, StemZ1 = 195f, LandingX1 = 112f;
        const int StairSteps = 16;
        const float StairRun = 7f, StairDrop = 71f;   // этаж + перекрытие
        const float StairX1 = LandingX1 + StairSteps * StairRun;
        // Вторая комната за открытой дверью в северном конце коридора (пока пустая)
        const float Room2Z0 = CorZ1 + T, Room2Z1 = Room2Z0 + 100f;

        // Тумбочка для обуви у западной стены: 25 × 7.5, высота 12 + сиденье 1
        const float BenchX0 = CorX0, BenchX1 = CorX0 + 7.5f, BenchZ0 = 160f, BenchZ1 = 185f;
        const float Tier1Y = 1.1f, Tier2Y = 4.9f, Tier3Y = 8.7f, BenchTopY = 13f;
        const float BoardThick = 0.5f, Panel = 0.5f, BackPanel = 0.3f;
        // Дыра в полке между 1-м и 2-м ярусом (сзади слева, если смотреть на тумбочку) — сквозь неё висит шнурок
        static readonly Rect LaceHole = new Rect(BenchX0 + BackPanel, BenchZ0 + Panel, 3f, 3f);

        static void Corridor(Transform p)
        {
            CorridorShell(Group(p, "Corridor_Shell"));
            var bedroom = Group(p, "Bedroom");
            Room2(bedroom);
            Bedroom(bedroom);
            Stairs(Group(p, "Stairwell"));
            CorridorDecor(Group(p, "Corridor_Decor"));
            ShoeBench(Group(p, "ShoeBench"));
            WallParkour(Group(p, "WallParkour"));
            PaperShelf(Group(p, "PaperShelf"));
        }

        // ================= Паркур по западной стене: тумбочка → полочка над дверью мастерской =================
        // Ключница 15 → верхняя планка рамки зеркала 17 → шарф (лазание) → планка с крючками 34 (шапка — прыжок)
        // → гирлянда (лазание) → полочка 54 над дверью. Всё крепится к стене x 52 и выступает в коридор.
        const float RailTop = 34f, PaperShelfTop = 54f, PaperShelfZ1 = D + 6f;

        static void WallParkour(Transform p)
        {
            float w = CorX0;
            Box(p, "KeyBox", V(w, 12.5f, 154f), V(w + 2.5f, 15f, 158f), "WoodDark");
            Box(p, "KeyBox_Hook", V(w + 2.5f, 13f, 155f), V(w + 2.9f, 13.4f, 155.4f), "Brass");

            Box(p, "Mirror_Glass", V(w, 6f, 144.4f), V(w + 0.3f, 16.4f, 151.6f), "Glass");
            Box(p, "Mirror_Frame_Top", V(w, 16.4f, 144f), V(w + 2f, 17f, 152f), "WoodDark");
            Box(p, "Mirror_Frame_Bottom", V(w, 5.6f, 144f), V(w + 0.6f, 6f, 152f), "WoodDark");

            // Планка с крючками вдоль стены до самой полочки; на крючке у середины — шапка (через неё прыжок)
            Box(p, "HookRail", V(w, RailTop - 0.6f, PaperShelfZ1 - 2f), V(w + 2.5f, RailTop, 152f), "Wood");
            for (float z = 133f; z < 152f; z += 4.5f)
                Box(p, "HookRail_Hook", V(w + 2.5f, RailTop - 1.6f, z), V(w + 3.1f, RailTop - 0.6f, z + 0.4f), "Brass");
            Box(p, "Hat", V(w + 0.2f, RailTop, 135.5f), V(w + 2.4f, RailTop + 1.2f, 138f), "Wool");

            // Шарф свисает с конца планки до рамки зеркала — висит перед планкой, чтобы не биться о неё головой
            Rope(p, "Scarf", V(w + 3.3f, 17.4f, 141f), V(w + 3.3f, RailTop - 0.2f, 141f), "Curtain",
                RailTop, Vector3.left, 2.2f, V(1.8f, 0f, 2f));

            // Гирлянда с полочки до планки — висит перед краем полочки
            Rope(p, "Garland", V(w + 1.6f, RailTop + 0.6f, PaperShelfZ1 + 0.6f), V(w + 1.6f, PaperShelfTop + 0.2f, PaperShelfZ1 + 0.6f), "Cable",
                PaperShelfTop, Vector3.back, 2.6f, V(2f, 0f, 1.6f));
            for (float y = RailTop + 2f; y < PaperShelfTop; y += 3f)
            {
                var bulb = Sphere(p, "Garland_Bulb", V(w + 1.6f, y, PaperShelfZ1 + 0.85f), 0.25f, "LampGlow");
                Object.DestroyImmediate(bulb.GetComponent<Collider>());
            }
        }

        // Полочка над дверью мастерской (со стороны коридора) со стопкой листов; из листа складывается самолётик,
        // который по траектории PlanePath летит вдоль коридора в спальню и в шредер на столе
        static void PaperShelf(Transform p)
        {
            float w = CorX0;
            Box(p, "Shelf", V(w, PaperShelfTop - 0.6f, D), V(w + 30f, PaperShelfTop, PaperShelfZ1), "WoodLight");
            foreach (float x in new[] { w + 3f, w + 27f })
                Box(p, "Shelf_Bracket", V(x - 0.3f, PaperShelfTop - 3f, D), V(x + 0.3f, PaperShelfTop - 0.6f, D + 3f), "MetalDark");

            // Стопка листов A5 (3.7 × 5.25)
            // в дальнем конце полочки: по пути от гирлянды к самолётику не мешает
            var stackGo = Box(p, "PaperStack", V(w + 21f, PaperShelfTop, D + 1f), V(w + 26.25f, PaperShelfTop + 0.6f, D + 4.7f), "Paper");
            var stack = stackGo.AddComponent<PaperStack>();
            stack.displayName = "Листы бумаги";

            var spawn = Group(p, "PlaneSpawn");
            spawn.SetPositionAndRotation(PlanePath[0], Quaternion.LookRotation(PlanePath[1] - PlanePath[0]));

            // Шаблон самолётика: спрятан, PaperStack делает из него копии
            var plane = new GameObject("PaperPlane_Template");
            plane.transform.SetParent(p, false);
            plane.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            var mesh = SaveMesh(PaperPlaneMesh(4.5f, 3.2f, 0.7f), "PaperPlane");
            plane.AddComponent<MeshFilter>().sharedMesh = mesh;
            plane.AddComponent<MeshRenderer>().sharedMaterial = mats["PaperTwoSided"];
            var box = plane.AddComponent<BoxCollider>();
            box.center = V(0, -0.2f, 0);
            box.size = V(3.2f, 0.6f, 4.5f);
            var planeControl = plane.AddComponent<PaperPlane>();
            planeControl.displayName = "Бумажный самолётик";
            planeControl.path = PlanePath;
            planeControl.shredder = shredder;
            plane.SetActive(false);

            stack.template = planeControl;
            stack.spawnPoint = spawn;
        }

        // Самолётик: два крыла от носа к хвосту и киль снизу (двусторонний материал). Нос — к +Z.
        static Mesh PaperPlaneMesh(float length, float span, float keel)
        {
            float z0 = -length * 0.5f, z1 = length * 0.5f;
            var verts = new[]
            {
                V(0, 0, z1), V(-span * 0.5f, 0.15f, z0), V(0, 0, z0),     // левое крыло
                V(0, 0, z1), V(0, 0, z0), V(span * 0.5f, 0.15f, z0),      // правое крыло
                V(0, 0, z1 - 0.3f), V(0, 0, z0), V(0, -keel, z0 + 0.3f),  // киль
            };
            var mesh = new Mesh { name = "PaperPlane", vertices = verts, triangles = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 } };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Открывает полотно двери (часть модели door_body) вокруг петель на западном краю.
        // Положительный угол — внутрь помещения перед дверью (к −Z), отрицательный — за неё (к +Z).
        // Коллайдер-коробка рамки закрывает весь проём — меняем коллайдеры модели на сетку, чтобы в проём можно было пройти.
        // Рамка у модели (4.3) толще нашей стены (1.5): сжимаем модель по глубине до толщины стены плюс наличник
        // с каждой стороны и ставим по центру стены (wallCenterZ) — рамка сидит в стене, а не торчит из неё.
        const float DoorCasing = 0.3f;

        static void OpenDoorLeaf(GameObject doorModel, float angle, float wallCenterZ)
        {
            MirrorX(doorModel.transform);
            var frameRenderer = FindDeep(doorModel.transform, "door_frame").GetComponent<Renderer>();
            ScaleAlongWorld(doorModel.transform, Vector3.forward, (T + 2f * DoorCasing) / frameRenderer.bounds.size.z);
            doorModel.transform.position += Vector3.forward * (wallCenterZ - frameRenderer.bounds.center.z);
            UseMeshColliders(doorModel);
            var leaf = doorModel.transform.Find("door/door_body") ?? FindDeep(doorModel.transform, "door_body");
            var b = leaf.GetComponentInChildren<Renderer>().bounds;
            // Модель сжата по глубине: поворот полотна внутри неё перекосил бы его. Выносим полотно рядом с моделью
            // (вид не меняется), и уже тогда открываем. Части экземпляра префаба переставлять нельзя — распаковываем его
            if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(doorModel))
                UnityEditor.PrefabUtility.UnpackPrefabInstance(UnityEditor.PrefabUtility.GetOutermostPrefabInstanceRoot(doorModel),
                    UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
            leaf.SetParent(doorModel.transform.parent, true);
            leaf.RotateAround(new Vector3(b.min.x, 0f, b.center.z), Vector3.up, angle);
        }

        // У модели двери петли на восточной стойке, ручка — у западного края полотна. Открываем мы на западных
        // петлях (с востока у спальни стол со шредером и путь самолётика), поэтому отражаем модель по мировой X:
        // петли уходят на запад, ручка — на свободный край. Положение модели (центр) сохраняется.
        static void MirrorX(Transform t) => ScaleAlongWorld(t, Vector3.right, -1f);

        // Масштаб модели вдоль мировой оси (модель повёрнута на 90°, поэтому ищем её локальную ось,
        // совпадающую с мировой). Центр модели остаётся на месте.
        static void ScaleAlongWorld(Transform t, Vector3 worldAxis, float factor)
        {
            Bounds before = RenderBounds(t);
            Vector3 axis = Quaternion.Inverse(t.rotation) * worldAxis;
            Vector3 a = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
            int i = a.x >= a.y && a.x >= a.z ? 0 : a.y >= a.z ? 1 : 2;
            var s = t.localScale;
            s[i] *= factor;
            t.localScale = s;
            t.position += before.center - RenderBounds(t).center;
        }

        static Bounds RenderBounds(Transform t)
        {
            var renderers = t.GetComponentsInChildren<Renderer>();
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static Transform FindDeep(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true))
                if (c.name == name) return c;
            return null;
        }

        static void CorridorShell(Transform p)
        {
            float top = H + 1;
            Box(p, "Floor", V(CorX0 - T, -1, D), V(CorX1 + T, 0, Room2Z0), "FloorWood");   // с полом под проёмом второй двери
            Box(p, "Floor_Landing", V(CorX1 + T, -1, StemZ0), V(LandingX1, 0, StemZ1), "FloorWood");
            Box(p, "Ceiling", V(CorX0 - T, H, D), V(CorX1 + T, top, CorZ1), "Ceiling");

            Box(p, "Wall_W", V(CorX0 - T, 0, D), V(CorX0, top, CorZ1), "Wall");
            Box(p, "Wall_E_S", V(CorX1, 0, D), V(CorX1 + T, top, StemZ0), "Wall");
            Box(p, "Wall_E_N", V(CorX1, 0, StemZ1), V(CorX1 + T, top, CorZ1), "Wall");
            Box(p, "Baseboard_W", V(CorX0, 0, D), V(CorX0 + 0.5f, 3, CorZ1), "Trim");
            Box(p, "Baseboard_E_S", V(CorX1 - 0.5f, 0, D), V(CorX1, 3, StemZ0), "Trim");
            Box(p, "Baseboard_E_N", V(CorX1 - 0.5f, 0, StemZ1), V(CorX1, 3, CorZ1), "Trim");
            Box(p, "Cornice_W", V(CorX0, H - 2, D), V(CorX0 + 1, H, CorZ1), "Trim");

            // Северная стена коридора = южная стена второй комнаты, с проёмом напротив нашей двери
            Box(p, "Wall_N_W", V(0, 0, CorZ1), V(DoorHoleX0, top, Room2Z0), "Wall");
            Box(p, "Wall_N_E", V(DoorHoleX1, 0, CorZ1), V(W, top, Room2Z0), "Wall");
            Box(p, "Wall_N_Top", V(DoorHoleX0, DoorHoleTop, CorZ1), V(DoorHoleX1, top, Room2Z0), "Wall");

            // Дверь во вторую комнату: та же модель, что у мастерской, распахнута внутрь комнаты
            var door = PrefabFit(p, Nappin + "(Prb)Door.prefab", 90f, V(DoorX0, -DoorSink, CorZ1 - 5), V(DoorX1, DoorTop, CorZ1), "Door_Room2");
            OpenDoorLeaf(door, -70f, CorZ1 + T * 0.5f);
        }

        // Коробка второй комнаты (спальни); мебель — Bedroom() в WorkshopBedroom.cs
        static void Room2(Transform p)
        {
            float top = H + 1;
            Box(p, "Floor", V(0, -1, Room2Z0), V(W, 0, Room2Z1), "FloorWood");
            Box(p, "Ceiling", V(0, H, Room2Z0), V(W, top, Room2Z1), "Ceiling");
            Box(p, "Wall_W", V(0, 0, Room2Z0), V(T, top, Room2Z1), "Wall");
            Box(p, "Wall_E", V(W - T, 0, Room2Z0), V(W, top, Room2Z1), "Wall");
            Box(p, "Wall_N", V(0, 0, Room2Z1), V(W, top, Room2Z1 + T), "Wall");
            Box(p, "Baseboard_S_W", V(T, 0, Room2Z0), V(DoorX0, 3, Room2Z0 + 0.5f), "Trim");
            Box(p, "Baseboard_S_E", V(DoorX1, 0, Room2Z0), V(W - T, 3, Room2Z0 + 0.5f), "Trim");
            Box(p, "Baseboard_N", V(T, 0, Room2Z1 - 0.5f), V(W - T, 3, Room2Z1), "Trim");
            Box(p, "Baseboard_W", V(T, 0, Room2Z0), V(T + 0.5f, 3, Room2Z1), "Trim");
            Box(p, "Baseboard_E", V(W - T - 0.5f, 0, Room2Z0), V(W - T, 3, Room2Z1), "Trim");
        }

        // Площадка и лестница вниз. Стены ножки «Т» идут от низа лестничного пролёта до потолка.
        static void Stairs(Transform p)
        {
            float top = H + 1, bottom = -StairDrop - 5;
            Box(p, "Wall_S", V(CorX1 + T, bottom, StemZ0 - T), V(StairX1 + T, top, StemZ0), "Wall");
            Box(p, "Wall_N", V(CorX1 + T, bottom, StemZ1), V(StairX1 + T, top, StemZ1 + T), "Wall");
            // Восточная стена пролёта с дверным проёмом в DLC-комнату строится в DlcEntrance() (WorkshopDlc.cs)
            Box(p, "Ceiling", V(CorX1 + T, H, StemZ0), V(StairX1, top, StemZ1), "Ceiling");
            Box(p, "Baseboard_S", V(CorX1 + T, 0, StemZ0), V(LandingX1, 3, StemZ0 + 0.5f), "Trim");
            Box(p, "Baseboard_N", V(CorX1 + T, 0, StemZ1 - 0.5f), V(LandingX1, 3, StemZ1), "Trim");

            // Ступени: каждая — сплошной брус от низа пролёта до своей высоты
            float rise = StairDrop / StairSteps;
            for (int i = 0; i < StairSteps; i++)
            {
                float x = LandingX1 + i * StairRun, y = -rise * (i + 1);
                Box(p, $"Step_{i + 1}", V(x, -StairDrop - 1, StemZ0), V(x + StairRun, y, StemZ1), "WoodLight");
                Box(p, $"Step_{i + 1}_Nosing", V(x, y, StemZ0), V(x + 0.6f, y + 0.25f, StemZ1), "WoodDark");
            }

            BabyGate(Group(p, "BabyGate"));
        }

        // Детские ворота наверху лестницы: рамка с прутьями и прозрачная панель на всю высоту —
        // лестницу видно, а пройти и перепрыгнуть нельзя (высота 19, прыжок 2.2)
        static void BabyGate(Transform p)
        {
            const float h = 19f, x0 = LandingX1 - 0.4f, x1 = LandingX1 + 0.4f;
            var panel = Box(p, "Panel", V(x0, 0, StemZ0), V(x1, h, StemZ1), "GatePanel");
            var lockInfo = panel.AddComponent<LockedPassage>();
            lockInfo.displayName = "Детские ворота";
            lockInfo.status = "Лестница вниз закрыта. Гостиная и кухня — в DLC";
            dlcBabyGate = p.gameObject;
            dlcGateSign = lockInfo;

            var frame = Group(p, "Frame");
            Box(frame, "Post_S", V(x0 - 0.3f, 0, StemZ0), V(x1 + 0.3f, h + 1, StemZ0 + 1.2f), "GateWhite");
            Box(frame, "Post_N", V(x0 - 0.3f, 0, StemZ1 - 1.2f), V(x1 + 0.3f, h + 1, StemZ1), "GateWhite");
            Box(frame, "Rail_Top", V(x0 - 0.2f, h - 1, StemZ0), V(x1 + 0.2f, h, StemZ1), "GateWhite");
            Box(frame, "Rail_Bottom", V(x0 - 0.2f, 0, StemZ0), V(x1 + 0.2f, 1, StemZ1), "GateWhite");
            for (float z = StemZ0 + 2.7f; z < StemZ1 - 1.5f; z += 1.6f)
                Box(frame, "Bar", V(x0 + 0.15f, 1, z), V(x1 - 0.15f, h - 1, z + 0.35f), "GateWhite");
            foreach (var c in frame.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }

        static void CorridorDecor(Transform p)
        {
            var runner = Box(p, "Rug_Runner", V(63, 0, D + 4), V(81, 0.15f, CorZ1 - 8), "RugRunner");
            Object.DestroyImmediate(runner.GetComponent<Collider>());
            // Настенная вешалка (планка с крючками, ~80 см) на восточной стене у двери во вторую комнату
            var hanger = PrefabAt(p, Nappin + "(Prb)CoatHanger.prefab", 10.6f, 180f, CorX1 - 1.3f, CorZ1 - 18, 40f, "CoatHanger");
            HangerGear(p, hanger);
        }

        // ================= Тумбочка для обуви =================
        // Смотрим на неё из коридора (на запад): справа — север, слева — юг.
        //  1 ярус: вход справа спереди → кроссовок поперёк (прыжок) → тапок → клубок носков → дыра сзади слева;
        //  шнурок от кеда на 2-м ярусе свисает сквозь дыру — по нему наверх;
        //  2 ярус: щётка, банка крема, ботинок поперёк (прыжок) → правый передний край;
        //  ремешок сумки с сиденья свисает до 2-го яруса — по нему на верх тумбочки, там батарейка.
        static void ShoeBench(Transform p)
        {
            float x0 = BenchX0, x1 = BenchX1, z0 = BenchZ0, z1 = BenchZ1;
            float ix0 = x0 + BackPanel, iz0 = z0 + Panel, iz1 = z1 - Panel;   // внутренний объём
            float shelfTop = BenchTopY - 1f;

            var body = Group(p, "Body");
            Box(body, "Side_S", V(x0, 0, z0), V(x1, shelfTop, iz0), "BenchWood");
            Box(body, "Side_N", V(x0, 0, iz1), V(x1, shelfTop, z1), "BenchWood");
            Box(body, "Back", V(x0, Tier1Y, iz0), V(ix0, shelfTop, iz1), "BenchWood");
            Box(body, "Plinth", V(ix0, 0, iz0), V(x1 - 0.4f, Tier1Y - BoardThick, iz1), "BenchWoodDark");
            Box(body, "Shelf_1", V(ix0, Tier1Y - BoardThick, iz0), V(x1, Tier1Y, iz1), "BenchWood");
            // Полка над 1-м ярусом — из двух досок вокруг дыры под шнурок
            Box(body, "Shelf_2_Front", V(LaceHole.xMax, Tier2Y - BoardThick, iz0), V(x1, Tier2Y, iz1), "BenchWood");
            Box(body, "Shelf_2_Back", V(ix0, Tier2Y - BoardThick, LaceHole.yMax), V(LaceHole.xMax, Tier2Y, iz1), "BenchWood");
            Box(body, "Shelf_3", V(ix0, Tier3Y - BoardThick, iz0), V(x1, Tier3Y, iz1), "BenchWood");
            Box(body, "Top", V(x0, shelfTop - BoardThick, z0), V(x1, shelfTop, z1), "BenchWood");
            Box(body, "Cushion", V(x0 + 0.1f, shelfTop, z0 + 0.1f), V(x1 - 0.1f, BenchTopY, z1 - 0.1f), "Cushion");

            // 1 ярус
            var t1 = Group(p, "Tier_1");
            Shoe(t1, "Sneaker", V(ix0, Tier1Y, 176f), V(x1, Tier1Y + 1f, 179.5f), "ShoeRed");
            Shoe(t1, "Slipper", V(ix0 + 0.6f, Tier1Y, 170f), V(x1 - 1.6f, Tier1Y + 0.6f, 173f), "ShoeBlue");
            Sphere(t1, "Socks", V(57f, Tier1Y + 0.7f, 166.5f), 0.7f, "Socks");

            // Шнурок: от кеда на 2-м ярусе через дыру вниз почти до пола 1-го яруса
            var hole = LaceHole.center;
            Shoe(p, "Tier_2_Sneaker", V(ix0, Tier2Y, LaceHole.yMax + 0.2f), V(LaceHole.xMax - 0.3f, Tier2Y + 1f, LaceHole.yMax + 3.6f), "ShoeWhite");
            Rope(p, "Lace", V(hole.x, Tier1Y + 0.2f, hole.y), V(hole.x, Tier2Y + 0.6f, hole.y), "Lace",
                Tier2Y, Vector3.right, 2.1f, V(1.6f, 0f, 1.6f));

            // 2 ярус
            var t2 = Group(p, "Tier_2");
            Box(t2, "Brush", V(x1 - 3.5f, Tier2Y, 170f), V(x1, Tier2Y + 0.5f, 172f), "WoodDark");
            Box(t2, "Brush_Bristles", V(x1 - 3.4f, Tier2Y + 0.5f, 170.1f), V(x1 - 0.1f, Tier2Y + 0.75f, 171.9f), "Bristles");
            Cyl(t2, "PolishTin", V(ix0 + 1.6f, Tier2Y, 175f), 1.2f, 0.8f, "PolishTin");
            Shoe(t2, "Boot", V(ix0, Tier2Y, 177.5f), V(x1, Tier2Y + 1.1f, 180.5f), "BootLeather");

            // 3 ярус — просто обувь для вида
            var t3 = Group(p, "Tier_3");
            Shoe(t3, "Slippers_Pair", V(ix0 + 0.5f, Tier3Y, 164f), V(x1 - 1f, Tier3Y + 0.6f, 169f), "ShoeBlue");
            Shoe(t3, "Sneakers_Pair", V(ix0 + 0.5f, Tier3Y, 174f), V(x1 - 0.5f, Tier3Y + 1f, 180f), "ShoeWhite");

            // Верх: сумка (ремешок свисает до 2-го яруса), перчатка, ключи, кепка и батарейка
            var top = Group(p, "Top_Items");
            Box(top, "Bag", V(ix0 + 0.3f, BenchTopY, 177f), V(x1 - 3f, BenchTopY + 3f, 183.5f), "BagLeather");
            var strapTop = Box(top, "Strap_Top", V(x1 - 3f, BenchTopY + 2.4f, 182.8f), V(x1 + 0.2f, BenchTopY + 2.6f, 183.2f), "BagStrap");
            Object.DestroyImmediate(strapTop.GetComponent<Collider>());
            Rope(top, "Strap", V(x1 + 0.1f, Tier2Y + 0.4f, 183f), V(x1 + 0.1f, BenchTopY + 2.6f, 183f), "BagStrap",
                BenchTopY, Vector3.left, 1.7f, V(2f, 0f, 1.4f), anchorX: x1 + 0.55f);
            Box(top, "Glove", V(ix0 + 0.5f, BenchTopY, 164f), V(ix0 + 4f, BenchTopY + 0.5f, 168.5f), "Wool");
            Box(top, "Keys_Ring", V(x1 - 2.4f, BenchTopY, 169.6f), V(x1 - 1.6f, BenchTopY + 0.1f, 170.4f), "Metal");
            Box(top, "Keys_Key", V(x1 - 1.6f, BenchTopY, 169.85f), V(x1 - 0.6f, BenchTopY + 0.1f, 170.15f), "Brass");
            Cyl(top, "Cap", V(ix0 + 2f, BenchTopY, 173.5f), 1.3f, 0.9f, "Paint_Blue");
            Box(top, "Cap_Brim", V(ix0 + 3.1f, BenchTopY, 172.6f), V(ix0 + 4.4f, BenchTopY + 0.1f, 174.4f), "Paint_Blue");
            Battery(top, "Battery_ShoeBench", V(x1 - 1.8f, BenchTopY + BatteryRadius, 175.5f), V(90, 0, 0));
        }

        // Обувь — сплошной брусок-подошва и верх чуть уже (оба с коллайдером: через неё прыгают)
        static void Shoe(Transform p, string name, Vector3 min, Vector3 max, string mat)
        {
            var g = Group(p, name);
            float sole = Mathf.Min(0.3f, (max.y - min.y) * 0.35f);
            Box(g, "Sole", min, V(max.x, min.y + sole, max.z), "ShoeSole");
            Box(g, "Upper", V(min.x + 0.15f, min.y + sole, min.z + 0.2f), V(max.x - 0.15f, max.y, max.z - 0.2f), mat);
        }

        // Висящий шнурок/ремешок: тонкая полоска без коллайдера + триггер ClimbRope вокруг неё.
        // anchorX — где висит игрок по X (для ремешка снаружи тумбочки), по умолчанию — на оси шнурка.
        static void Rope(Transform p, string name, Vector3 bottom, Vector3 top, string mat, float exitY, Vector3 exitDir,
            float exitDistance, Vector3 grabSize, float? anchorX = null)
        {
            var visual = Box(p, name, bottom - V(0.1f, 0, 0.12f), top + V(0.1f, 0, 0.12f), mat);
            Object.DestroyImmediate(visual.GetComponent<Collider>());

            var grab = new GameObject(name + "_Climb");
            grab.transform.SetParent(p, false);
            grab.transform.position = V(anchorX ?? bottom.x, (bottom.y + exitY) * 0.5f, bottom.z);
            var box = grab.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = V(grabSize.x, exitY - bottom.y, grabSize.z);
            var rope = grab.AddComponent<ClimbRope>();
            rope.topY = exitY;
            rope.exitDirection = exitDir;
            rope.exitDistance = exitDistance;
        }

        static void CorridorLights(Transform p)
        {
            PointLight(p, "Corridor_Lamp_S", V(72, H - 5, 145), new Color(1f, 0.95f, 0.88f), 70f, 900f);
            PointLight(p, "Corridor_Lamp_N", V(72, H - 5, 200), new Color(1f, 0.95f, 0.88f), 70f, 900f);
            PointLight(p, "Landing_Lamp", V(102, H - 8, 175), new Color(1f, 0.93f, 0.85f), 55f, 500f);
            PointLight(p, "Stairwell_Glow", V(170, -30, 175), new Color(1f, 0.8f, 0.6f), 80f, 400f);
            // под абажуром люстры спальни (PendantLamp свисает от потолка примерно на 37)
            PointLight(p, "Room2_Lamp", V(75, H - 38, (Room2Z0 + Room2Z1) * 0.5f + 8), new Color(1f, 0.93f, 0.82f), 140f, 2500f);
        }

        static void CorridorMaterials()
        {
            Mat("RugRunner", new Color(0.25f, 0.33f, 0.45f), 0f, 0.05f);
            Mat("GatePanel", new Color(0.85f, 0.95f, 1f, 0.12f), 0f, 0.5f, transparent: true);
            // Без отражений окружения: иначе в панели виден «небосвод», а не лестница за ней
            mats["GatePanel"].SetFloat("_EnvironmentReflections", 0f);
            mats["GatePanel"].EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mats["GatePanel"].SetFloat("_SpecularHighlights", 0f);
            mats["GatePanel"].EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            Mat("GateWhite", new Color(0.95f, 0.95f, 0.93f), 0f, 0.5f);
            Mat("BenchWood", new Color(0.86f, 0.74f, 0.55f), 0f, 0.35f);
            Mat("BenchWoodDark", new Color(0.7f, 0.58f, 0.42f), 0f, 0.35f);
            Mat("Cushion", new Color(0.42f, 0.43f, 0.45f), 0f, 0.1f);
            Mat("ShoeSole", new Color(0.93f, 0.92f, 0.9f), 0f, 0.3f);
            Mat("ShoeRed", new Color(0.8f, 0.2f, 0.18f), 0f, 0.3f);
            Mat("ShoeBlue", new Color(0.25f, 0.4f, 0.7f), 0f, 0.15f);
            Mat("ShoeWhite", new Color(0.9f, 0.9f, 0.92f), 0f, 0.3f);
            Mat("BootLeather", new Color(0.3f, 0.2f, 0.13f), 0f, 0.55f);
            Mat("Socks", new Color(0.55f, 0.6f, 0.65f), 0f, 0.05f);
            Mat("Lace", new Color(0.97f, 0.97f, 0.95f), 0f, 0.2f);
            Mat("Bristles", new Color(0.12f, 0.1f, 0.08f), 0f, 0.1f);
            Mat("PolishTin", new Color(0.15f, 0.15f, 0.17f), 0.8f, 0.6f);
            Mat("BagLeather", new Color(0.55f, 0.3f, 0.18f), 0f, 0.45f);
            Mat("BagStrap", new Color(0.35f, 0.2f, 0.12f), 0f, 0.4f);
            Mat("Wool", new Color(0.7f, 0.25f, 0.3f), 0f, 0.05f);
            Mat("PaperTwoSided", new Color(0.97f, 0.97f, 0.95f), 0f, 0.2f);
            mats["PaperTwoSided"].SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);   // крылья видно с обеих сторон
            BedroomMaterials();
        }

        // Ветки бота: проход в коридор и вторую комнату, участки тумбочки без лазания
        // (подъём по шнурку и ремешку проверяется в Play — бот лазать не умеет)
        static IEnumerable<(string, Node[])> CorridorBranches()
        {
            yield return ("Коридор и вторая комната", new[]
            {
                new Node("Пол мастерской у двери", 92, 0, 100),
                new Node("Щель приоткрытой двери", 85, 0, 121),
                new Node("Коридор", 84, 0, 132),
                new Node("Середина коридора", 72, 0, 175),
                new Node("У двери во вторую комнату", 72, 0, 214),
                new Node("Порог спальни", 72, 0, 232),
                new Node("Спальня (под столом со шредером)", 80, 0, 248),
            });
            yield return ("Тумбочка: 1 ярус", new[]
            {
                new Node("Пол перед тумбочкой", 64, 0, 183),
                new Node("Нижняя полка", 58.3f, Tier1Y, 183, jump: true),
                new Node("Через кроссовок", 57.5f, Tier1Y, 174.5f, jump: true),
                new Node("Через тапок", 56, Tier1Y, 168.8f, jump: true),
                new Node("Под шнурком", LaceHole.center.x + 0.3f, Tier1Y, LaceHole.center.y + 0.3f),
            });
            yield return ("Тумбочка: 2 ярус", new[]
            {
                new Node("Вылез из дыры", LaceHole.center.x + 2.1f, Tier2Y, LaceHole.center.y),
                new Node("Вдоль полки", 57.8f, Tier2Y, 168),
                new Node("Мимо щётки", 57.8f, Tier2Y, 175, jump: true),
                new Node("Через ботинок", 57.8f, Tier2Y, 182.5f, jump: true),
                new Node("Край у ремешка", BenchX1 - 0.6f, Tier2Y, 183.3f),
            });
            yield return ("Тумбочка: верх", new[]
            {
                new Node("Вылез по ремешку", BenchX1 - 1.2f, BenchTopY, 183),
                new Node("К батарейке", BenchX1 - 1.2f, BenchTopY, 177.5f),
            });
            yield return ("Стена: к шарфу", new[]
            {
                new Node("Верх тумбочки у стены", CorX0 + 2.5f, BenchTopY, 161.5f),
                new Node("Ключница 15", CorX0 + 1.3f, 15f, 156f, jump: true),
                new Node("Рамка зеркала 17", CorX0 + 1f, 17f, 146f, jump: true),
                new Node("Край рамки у шарфа", CorX0 + 1f, 17f, 144.6f),
            });
            yield return ("Стена: планка с крючками", new[]
            {
                new Node("Слез с шарфа", CorX0 + 1.2f, RailTop, 141f),
                new Node("Через шапку", CorX0 + 1.2f, RailTop, 133.5f, jump: true),
                new Node("Под гирляндой", CorX0 + 1.2f, RailTop, 131.5f),
            });
            if (bedBranch != null) yield return ("Спальня: по кровати на тумбочку", bedBranch);
            if (ratBranch != null) yield return ("Чердак: в крысиную дыру на комод", ratBranch);
            if (dresserBranch != null) yield return ("Спальня: по книгам к ящику комода", dresserBranch);
            if (middleDrawerBranch != null) yield return ("Спальня: выбраться из среднего ящика комода", middleDrawerBranch);
            if (lampBranch != null) yield return ("Спальня: с провода к фонарику", lampBranch);
            yield return ("Полочка над дверью", new[]
            {
                new Node("Слез с гирлянды", CorX0 + 1.6f, PaperShelfTop, 129f),
                new Node("К листам бумаги", CorX0 + 19.5f, PaperShelfTop, 128f),
            });
        }
    }
}
