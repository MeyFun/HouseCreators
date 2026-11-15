using System.Collections.Generic;
using UnityEngine;

namespace HouseCreators.EditorTools
{
    // Второй этаж за дверью мастерской — буква «Т» (вид сверху):
    //  перекладина — коридор от нашей двери на север до открытой двери во вторую комнату;
    //  ножка — из середины коридора на восток: площадка и лестница вниз (закрыта детскими воротами, низ — DLC:
    //  гостиная с гонкой и кухня).
    // У западной стены коридора — тумбочка для обуви: паркур по 1-му ярусу → шнурок → 2-й ярус → ремешок сумки →
    // верх, где лежит батарейка.
    public static partial class WorkshopRoomBuilder
    {
        // Дверной проём мастерской (северная стена) — в нём стоит модель двери
        const float DoorX0 = 56f, DoorX1 = 88f, DoorTop = 52.5f;
        // У рамки модели высокий порог (2.4 — выше прыжка): утапливаем модель в пол, порог выступает на 0.07
        const float DoorSink = 2.45f;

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
            Room2(Group(p, "Room_2"));
            Stairs(Group(p, "Stairwell"));
            CorridorDecor(Group(p, "Corridor_Decor"));
            ShoeBench(Group(p, "ShoeBench"));
        }

        // Открывает полотно двери (часть модели door_body) вокруг петель на западном краю.
        // Положительный угол — внутрь помещения перед дверью (к −Z), отрицательный — за неё (к +Z).
        // Коллайдер-коробка рамки закрывает весь проём — меняем коллайдеры модели на сетку, чтобы в проём можно было пройти.
        static void OpenDoorLeaf(GameObject doorModel, float angle)
        {
            UseMeshColliders(doorModel);
            var leaf = doorModel.transform.Find("door/door_body") ?? FindDeep(doorModel.transform, "door_body");
            var b = leaf.GetComponentInChildren<Renderer>().bounds;
            leaf.RotateAround(new Vector3(b.min.x, 0f, b.center.z), Vector3.up, angle);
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
            Box(p, "Wall_N_W", V(0, 0, CorZ1), V(DoorX0, top, Room2Z0), "Wall");
            Box(p, "Wall_N_E", V(DoorX1, 0, CorZ1), V(W, top, Room2Z0), "Wall");
            Box(p, "Wall_N_Top", V(DoorX0, DoorTop, CorZ1), V(DoorX1, top, Room2Z0), "Wall");

            // Дверь во вторую комнату: та же модель, что у мастерской, распахнута внутрь комнаты
            var door = PrefabFit(p, Nappin + "(Prb)Door.prefab", 90f, V(DoorX0, -DoorSink, CorZ1 - 5), V(DoorX1, DoorTop, CorZ1), "Door_Room2");
            OpenDoorLeaf(door, -70f);
        }

        // Пустая коробка второй комнаты: наполним, когда решим, что это за комната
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
            Box(p, "Wall_E", V(StairX1, bottom, StemZ0 - T), V(StairX1 + T, top, StemZ1 + T), "Wall");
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
            PrefabAt(p, Nappin + "(Prb)CoatHanger.prefab", 10.6f, 180f, CorX1 - 1.3f, CorZ1 - 18, 40f, "CoatHanger");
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
            PointLight(p, "Room2_Lamp", V(75, H - 6, (Room2Z0 + Room2Z1) * 0.5f), new Color(1f, 0.96f, 0.9f), 140f, 2500f);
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
                new Node("Порог второй комнаты", 70, 0, 232),
                new Node("Вторая комната", 70, 0, 250),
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
        }
    }
}
