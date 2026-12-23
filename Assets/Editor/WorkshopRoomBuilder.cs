using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HouseCreators.EditorTools
{
    // Мастерская учёного: он зашёл в капсулу, включил её и уменьшился.
    // Чтобы переключить капсулу в режим увеличения, нужно добраться до пульта — длинный паркур через всю комнату.
    // Масштаб: игрок 1.8 м, обстановка ×25 (стол 25 м, потолок 70 м, чердак над потолком 71–77 м).
    // Все объекты с коллайдерами.
    //
    // Маршрут:
    //  1. Капсула → пол: книги, коробки, банка краски, ящик с инструментами, кресло, ведро
    //  2. Комод с выдвинутыми ящиками-лесенкой → рабочий стол
    //  3. Стопки на столе → нижняя полка → стопки → верхняя полка → стопки
    //  4. Книжный шкаф (4-й ярус): барьер, провал 6 м, лаз под упавшей книгой, стопки
    //  5. Наличник двери → платяной шкаф → чемодан, шляпная коробка, коробки лесенкой → люк в потолке
    //  6. Чердак: балки, утеплитель, труба, вентиляционный короб (ползком)
    //  7. Корпус потолочного светильника (ползком) → разбитый рассеиватель → падение на пульт
    //  8. Уступы пульта → кнопка режима (увеличение) и рычаг питания → назад в капсулу, рост
    public static partial class WorkshopRoomBuilder
    {
        const string ScenePath = "Assets/Scenes/Workshop_Room.unity";
        const string MatDir = "Assets/WorkshopRoom/Materials";

        const float W = 150f, D = 125f, H = 70f, T = 1.5f;
        const float AtticFloor = 71f, AtticRoof = 77f;
        const float Book = 0.75f;
        const float CrawlGap = 1.3f;

        static readonly Rect Hatch = new Rect(2, 104, 16, 14);           // люк на чердак (x 2–18, z 104–118)
        static readonly Rect LampHousing = new Rect(66, 37, 10, 45);      // корпус светильника (x 66–76, z 37–82)
        static readonly Rect LampHole = new Rect(67, 37, 8, 7);           // разбитый рассеиватель (x 67–75, z 37–44)

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static System.Random rnd;
        static CapsuleMachine machine;   // создаётся в Capsule(), к нему подключаются кнопка и рычаг пульта
        static Workbench workbench;      // создаётся в Desk(), рецепты добавляет CraftingPuzzles()
        static GameObject mouseTrap;     // создаётся в Attic(), становится препятствием в CraftingPuzzles()

        // Батарея отопления под окном: секции по 1.8 с шагом 2.2 — щели 0.4 (батарейка 0.36 в диаметре)
        const int RadiatorFins = 18;
        const float RadiatorX0 = 36f, RadiatorPitch = 2.2f;
        // Внутренность светильника — на своём Rendering Layer («Light Layer 1»): свет комнаты сквозь стеклянный пол
        // её не засвечивает. Обычный cullingMask у ламп не подходит — в Forward+ он игнорируется.
        const uint DefaultRenderingLayer = 1u << 0;
        const uint LampRenderingLayer = 1u << 1;
        // Внутренность шкафа спальни: свет комнаты сюда не попадает, только луч фонарика
        const uint DarkRenderingLayer = 1u << 2;

        struct Node
        {
            public Vector3 pos;
            public bool jump, run, crouch;
            public string name;
            public Node(string name, float x, float y, float z, bool jump = false, bool run = false, bool crouch = false)
            {
                this.name = name;
                pos = new Vector3(x, y, z);
                this.jump = jump;
                this.run = run;
                this.crouch = crouch;
            }
        }

        // Маршрут бота: точка на поверхности + прыжок / бег (Ctrl) / присед (Shift), нужные чтобы туда попасть.
        static readonly Node[] Route =
        {
            new Node("Старт в капсуле", 32, 1.5f, 40),
            new Node("Дверь капсулы", 39, 1.5f, 33),
            new Node("Пол", 46, 0, 26),
            // 1. Пол
            new Node("Книги 1.5", 33, 1.5f, 10, jump: true),
            new Node("Книги 3", 42, 3f, 10, jump: true),
            new Node("Обувная коробка 4.5", 52.5f, 4.5f, 10, jump: true),
            new Node("Коробка 6", 64, 6f, 10, jump: true),
            new Node("Коробка 7.5", 75, 7.5f, 10, jump: true),
            new Node("Банка краски 9", 72, 9f, 21, jump: true, run: true),
            new Node("Ящик с инструментами 10.5", 79, 10.5f, 30, jump: true, run: true),
            new Node("Сиденье кресла", 84, 13f, 23, jump: true),
            new Node("Книги у кресла 13.5", 89, 13.5f, 29.5f, jump: true),
            new Node("Мусорное ведро 15", 85, 15f, 40, jump: true, run: true),
            // 2. Комод-лесенка → стол
            new Node("Ящик 16.5", 91.5f, 16.5f, 39, jump: true),
            new Node("Ящик 18", 94.5f, 18f, 39, jump: true),
            new Node("Ящик 19.5", 97.5f, 19.5f, 39, jump: true),
            new Node("Ящик 21", 100.5f, 21f, 39, jump: true),
            new Node("Ящик 22.5", 103.5f, 22.5f, 39, jump: true),
            new Node("Ящик 24", 106.5f, 24f, 39, jump: true),
            new Node("Крышка комода 25.5", 112, 25.5f, 39, jump: true),
            new Node("Рабочий стол 25", 127, 25f, 40, jump: true),
            // 3. Стол и полки
            new Node("Вдоль стола", 128.5f, 25f, 66),
            new Node("Книги 26.5", 135.5f, 26.5f, 65, jump: true),
            new Node("Книги 28", 135.5f, 28f, 57, jump: true),
            new Node("Книги 29.5", 135.5f, 29.5f, 49, jump: true),
            new Node("Книги 31", 135.5f, 31f, 41, jump: true),
            new Node("Нижняя полка 32.5", 144.5f, 32.5f, 34, jump: true),
            new Node("Книги 34", 144.5f, 34f, 45, jump: true),
            new Node("Книги 35.5", 144.5f, 35.5f, 53, jump: true),
            new Node("Книги 37", 144.5f, 37f, 61, jump: true),
            new Node("Книги 38.5", 144.5f, 38.5f, 69, jump: true),
            new Node("Коробка 40", 144.5f, 40f, 77, jump: true),
            new Node("Верхняя полка 41.5", 144.5f, 41.5f, 85, jump: true),
            new Node("Книги 43", 144.5f, 43f, 91, jump: true),
            new Node("Книги 44.5", 144.5f, 44.5f, 99, jump: true),
            new Node("Книги 46", 144.5f, 46f, 107, jump: true),
            new Node("Книги 47.5", 144.5f, 47.5f, 115, jump: true),
            // 4. Книжный шкаф
            new Node("Книжный шкаф 49", 137, 49f, 113, jump: true),
            new Node("Барьер из книг 50.5", 130, 50.5f, 112, jump: true),
            new Node("Край перед провалом", 124.6f, 49f, 112),
            new Node("Провал в полке 6 м", 114, 49f, 112, jump: true, run: true),
            new Node("Лаз под упавшей книгой", 103.8f, 49f, 113, crouch: true),
            new Node("Стопка 50.5", 100, 50.5f, 113.5f, jump: true),
            new Node("Стопка 52", 95.5f, 52f, 115.5f, jump: true),
            new Node("Стопка 53.5", 91.5f, 53.5f, 115, jump: true),
            new Node("Стопка 55", 91.5f, 55f, 121, jump: true),
            // 5. Наличник → шкаф → люк
            new Node("Наличник двери 54.5", 85, 54.5f, 122.6f, jump: true),
            new Node("По наличнику", 57.5f, 54.5f, 122.6f),
            new Node("Платяной шкаф 56", 47, 56f, 120, jump: true, run: true),
            new Node("Чемодан 57.5", 41, 57.5f, 112, jump: true),
            new Node("Шляпная коробка 59", 30, 59f, 112, jump: true),
            new Node("Коробка 60.5", 23.5f, 60.5f, 111, jump: true),
            new Node("Коробка 62", 20.5f, 62f, 111, jump: true),
            new Node("Коробка 63.5", 17.5f, 63.5f, 111, jump: true),
            new Node("Коробка 65", 14.5f, 65f, 111, jump: true),
            new Node("Коробка 66.5", 11.5f, 66.5f, 111, jump: true),
            new Node("Коробка 68", 8.5f, 68f, 111, jump: true),
            new Node("Коробка 69.5", 5.5f, 69.5f, 113, jump: true),
            new Node("Чердак 71", 5.5f, 71f, 121, jump: true, run: true),
            // 6. Чердак
            new Node("Через балку 1", 35, 71f, 120.5f, jump: true),
            new Node("Через утеплитель", 42.5f, 71f, 120.5f, jump: true),
            new Node("Через балку 2", 51, 71f, 120.5f, jump: true),
            new Node("Через балку 3", 66, 71f, 120.5f, jump: true),
            new Node("Поворот к светильнику", 71, 71f, 113),
            new Node("Через трубу", 71, 71f, 103, jump: true),
            new Node("Под вентиляционным коробом", 71, 71f, 91, crouch: true),
            new Node("Вход в светильник", 71, 71f, 84),
            // 7. Светильник
            new Node("Внутри светильника", 71, 71f, 46, crouch: true),
            new Node("Падение на пульт 56", 71, 56f, 40, crouch: true),
            // 8. Пульт
            new Node("Уступ индикаторов 46", 68, 46f, 27.5f),
            new Node("Панель управления 34", 68, 34f, 22),
            new Node("Рычаг питания", 64.5f, 34f, 24),
            new Node("КНОПКА", 72, 34f, 24.5f),
        };

        [MenuItem("Tools/HouseCreators/Workshop: Build Room")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            rnd = new System.Random(11);
            CreateMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var room = new GameObject("Workshop").transform;

            Shell(Group(room, "Shell"));
            Attic(Group(room, "Attic"));
            Decor(Group(room, "Decor"));
            Capsule(Group(room, "ShrinkCapsule"));
            ControlConsole(Group(room, "CapsuleConsole"));
            TaskNoteOnFloor(room);
            FloorRoute(Group(room, "Route_1_Floor"));
            ChestOfDrawers(Group(room, "Route_2_Chest"));
            Desk(Group(room, "Route_3_Desk_Shelves"));
            Bookcase(Group(room, "Route_4_Bookcase"));
            DoorAndWardrobe(Group(room, "Route_5_Door_Wardrobe"));
            Corridor(Group(room, "Corridor"));
            DlcEntrance(Group(room, "DLC"));   // нижняя комната, дверь и переходник DLC
            CraftingPuzzles(Group(room, "Crafting"));
            Lighting(Group(room, "Lights"));
            LevelZonesObject(room);   // зоны с листа «Уровень» ЛР4 — для отладочной панели и журнала плейтеста

            BuildPlayer(Route[0].pos + Vector3.up * 0.05f, 135f);
            WorkshopNaming.Apply();
            Cinematic(room);   // модель учёного, кинокамера и режиссёр вступления/финала
            AddPauseMenu();   // после переименования: имена внутри префаба меню не трогаем
            BakeItemIcons();
            AssignSaveIds();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            Debug.Log("[Workshop] Built " + ScenePath);
            ValidateRoute();
        }

        // Номера предметов для сохранения: по порядку пути в иерархии (имя и номер среди соседей на каждом уровне),
        // поэтому при пересборке той же сцены номера не меняются
        static void AssignSaveIds()
        {
            var pickups = Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(p => HierarchyKey(p.transform), System.StringComparer.Ordinal).ToArray();
            for (int i = 0; i < pickups.Length; i++) pickups[i].saveId = i + 1;
            Debug.Log($"[Workshop] Номера для сохранения: {pickups.Length} предметов");
        }

        static string HierarchyKey(Transform t) =>
            t.parent == null ? $"{t.GetSiblingIndex():D4}" : $"{HierarchyKey(t.parent)}/{t.GetSiblingIndex():D4}";

        // ================= Комната и чердак =================

        static void Shell(Transform p)
        {
            Box(p, "Floor", V(0, -1, 0), V(W, 0, D), "FloorWood");
            Box(p, "Wall_S", V(0, 0, 0), V(W, AtticRoof + 1, T), "Wall");
            // Северная стена с дверным проёмом в коридор (дверь — DoorAndWardrobe)
            Box(p, "Wall_N_W", V(0, 0, D - T), V(DoorHoleX0, AtticRoof + 1, D), "Wall");
            Box(p, "Wall_N_E", V(DoorHoleX1, 0, D - T), V(W, AtticRoof + 1, D), "Wall");
            Box(p, "Wall_N_Top", V(DoorHoleX0, DoorHoleTop, D - T), V(DoorHoleX1, AtticRoof + 1, D), "Wall");
            Box(p, "Wall_W", V(0, 0, T), V(T, AtticRoof + 1, D - T), "Wall");
            Box(p, "Wall_E", V(W - T, 0, T), V(W, AtticRoof + 1, D - T), "Wall");
            Box(p, "Baseboard_S", V(T, 0, T), V(W - T, 3, T + 0.5f), "Trim");
            Box(p, "Baseboard_N_W", V(T, 0, D - T - 0.5f), V(DoorX0, 3, D - T), "Trim");
            Box(p, "Baseboard_N_E", V(DoorX1, 0, D - T - 0.5f), V(W - T, 3, D - T), "Trim");
            Box(p, "Baseboard_W", V(T, 0, T), V(T + 0.5f, 3, D - T), "Trim");
            Box(p, "Baseboard_E", V(W - T - 0.5f, 0, T), V(W - T, 3, D - T), "Trim");
            Box(p, "Cornice_S", V(T, H - 2, T), V(W - T, H, T + 1), "Trim");
            Box(p, "Cornice_E", V(W - T - 1, H - 2, T), V(W - T, H, D - T), "Trim");

            // Потолок с люком и проёмом под светильник
            var ceiling = Group(p, "Ceiling");
            SlabWithHoles(ceiling, "Ceiling", new Rect(T, T, W - 2 * T, D - 2 * T), H, AtticFloor, "Ceiling", Hatch, LampHousing, RatHole);
            // Пол корпуса светильника — матовое стекло; светятся только сами лампы-трубки внутри
            SlabWithHoles(ceiling, "LampDiffuser", LampHousing, H, AtticFloor, "DiffuserGlass", LampHole);
            // Стекло тоже на слое светильника: иначе его грани засвечивает лампа комнаты прямо под ним
            foreach (var r in ceiling.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial == mats["DiffuserGlass"]) r.renderingLayerMask = LampRenderingLayer;
            Box(ceiling, "Hatch_Frame_S", V(Hatch.xMin - 0.6f, H - 0.6f, Hatch.yMin - 0.6f), V(Hatch.xMax + 0.6f, H, Hatch.yMin), "Trim");
            Box(ceiling, "Hatch_Frame_E", V(Hatch.xMax, H - 0.6f, Hatch.yMin), V(Hatch.xMax + 0.6f, H, Hatch.yMax), "Trim");
            Box(ceiling, "Hatch_Frame_N", V(Hatch.xMin - 0.6f, H - 0.6f, Hatch.yMax), V(Hatch.xMax + 0.6f, H, Hatch.yMax + 0.6f), "Trim");
            Box(ceiling, "Diffuser_Rim_W", V(LampHousing.xMin - 0.8f, H - 0.8f, LampHousing.yMin), V(LampHousing.xMin, H, LampHousing.yMax), "MetalLight");
            Box(ceiling, "Diffuser_Rim_E", V(LampHousing.xMax, H - 0.8f, LampHousing.yMin), V(LampHousing.xMax + 0.8f, H, LampHousing.yMax), "MetalLight");
            Box(ceiling, "Diffuser_Shard_1", V(68, H - 3, 38), V(70, H - 0.2f, 38.6f), "Glass");
            Box(ceiling, "Diffuser_Shard_2", V(72.5f, H - 2, 43), V(74.5f, H - 0.2f, 43.6f), "Glass");
            foreach (var t in p.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        }

        static void Attic(Transform p)
        {
            Box(p, "Roof", V(0, AtticRoof, 0), V(W, AtticRoof + 1, D), "AtticWood");
            SlabWithHoles(p, "Boards", new Rect(T, T, W - 2 * T, D - 2 * T), AtticFloor, AtticFloor + 0.05f, "AtticBoards", Hatch, LampHousing, RatHole);
            RatHoleEdges(Group(p, "RatHole"));

            // Балки перекрытия вдоль Z
            foreach (var x in new[] { 29f, 44f, 59f, 89f, 104f, 119f, 134f })
                Box(p, "Joist_" + x, V(x, AtticFloor, T), V(x + 2, AtticFloor + 1.5f, D - T), "AtticWood");

            // Утеплитель, труба, вентиляционный короб, провода, мышеловка
            Box(p, "Insulation_Bale", V(36.5f, AtticFloor, 117), V(39.5f, AtticFloor + 1.5f, D - T), "Insulation");
            Box(p, "Insulation_Pile_1", V(8, AtticFloor, 30), V(26, AtticFloor + 2.5f, 60), "Insulation");
            Box(p, "Insulation_Pile_2", V(95, AtticFloor, 60), V(115, AtticFloor + 2, 90), "Insulation");
            var pipe = Cyl(p, "WaterPipe", V(0, 0, 0), 0.8f, W - 2 * T, "Copper");
            pipe.transform.rotation = Quaternion.Euler(0, 0, 90);
            pipe.transform.position = V(W * 0.5f, AtticFloor + 0.8f, 108);
            Box(p, "VentDuct", V(40, AtticFloor + CrawlGap, 95), V(100, AtticRoof, 100), "Duct");
            Box(p, "VentDuct_Seam_1", V(55, AtticFloor + CrawlGap - 0.2f, 94.8f), V(55.6f, AtticRoof, 100.2f), "MetalDark");
            Box(p, "VentDuct_Seam_2", V(85, AtticFloor + CrawlGap - 0.2f, 94.8f), V(85.6f, AtticRoof, 100.2f), "MetalDark");
            Box(p, "Cable_Run", V(T, AtticFloor, 72), V(66, AtticFloor + 0.3f, 73), "Cable");
            mouseTrap = MouseTrapModel(p, V(50, AtticFloor, 112));
            Sphere(p, "DustBunny_1", V(20, AtticFloor + 0.8f, 98), 0.8f, "Dust");
            Sphere(p, "DustBunny_2", V(80, AtticFloor + 0.6f, 118), 0.6f, "Dust");
            AtticRat(p);   // крыса обходит чердак (WorkshopGears.cs)

            // Корпус потолочного светильника: внутри ползком (высота 1.3)
            var lamp = Group(p, "LampHousing");
            float x0 = LampHousing.xMin, x1 = LampHousing.xMax, z0 = LampHousing.yMin, z1 = LampHousing.yMax;
            float top = AtticFloor + CrawlGap;
            // Стенки изнутри матовые: блестящий металл отражал яркое небо окружения, и внутри всё было белым
            Box(lamp, "Wall_W", V(x0, AtticFloor, z0), V(x0 + 0.5f, top + 0.5f, z1), "LampInner");
            Box(lamp, "Wall_E", V(x1 - 0.5f, AtticFloor, z0), V(x1, top + 0.5f, z1), "LampInner");
            Box(lamp, "Wall_S", V(x0, AtticFloor, z0), V(x1, top + 0.5f, z0 + 0.5f), "LampInner");
            Box(lamp, "Top", V(x0, top, z0), V(x1, top + 0.5f, z1), "LampInner");
            Box(lamp, "Ballast", V(x0 + 2, top + 0.5f, 60), V(x1 - 2, top + 1.5f, 66), "MetalDark");
            foreach (var tx in new[] { x0 + 1.3f, x1 - 1.3f })
            {
                // Лампа-трубка ~26 мм ×25 ≈ 0.65 м в диаметре, лежит на стеклянном рассеивателе
                var tube = Cyl(lamp, "Tube", V(0, 0, 0), 0.33f, z1 - z0 - 10, "TubeGlow");
                tube.transform.rotation = Quaternion.Euler(90, 0, 0);
                tube.transform.position = V(tx, AtticFloor + 0.34f, (z0 + 8 + z1) * 0.5f);
            }
            foreach (var r in lamp.GetComponentsInChildren<Renderer>()) r.renderingLayerMask = LampRenderingLayer;
        }

        static void Decor(Transform p)
        {
            // Окно: панель с окнами из Sci-Fi Office Pack, за стёклами — светящееся «небо»
            var window = Group(p, "Window");
            Box(window, "Glass_Sky", V(30, 22, T), V(80, 52, T + 0.1f), "WindowSky");
            var windowSet = PrefabFit(window, Scifi + "Wall/Wall Window Set 10.prefab", 0f, V(30, 21, T + 0.1f), V(80, 52.5f, T + 2f), "WindowSet");
            // Стёкла префаба непрозрачные — на этом экземпляре ставим прозрачное стекло, чтобы было видно «небо»
            foreach (var r in windowSet.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Glass Plane")))
                r.sharedMaterial = mats["CapsuleGlass"];
            Box(window, "Curtain_L", V(22, 18, T + 0.5f), V(29, 56, T + 2.5f), "Curtain");
            Box(window, "Curtain_R", V(81, 18, T + 0.5f), V(88, 56, T + 2.5f), "Curtain");
            Box(window, "CurtainRod", V(18, 57, T + 1f), V(92, 58, T + 2f), "Metal");
            // Батарея отопления вплотную к стене: 18 секций с узкими щелями 0.4 (в одну из них закатилась батарейка)
            var radiator = Group(p, "Radiator");
            for (int i = 0; i < RadiatorFins; i++)
                Box(radiator, "Fin_" + i, V(RadiatorX0 + i * RadiatorPitch, 4, T), V(RadiatorX0 + 1.8f + i * RadiatorPitch, 17, T + 2.6f), "Radiator");

            // Часы, чертёж капсулы, перфопанель
            var clock = Cyl(p, "Clock", V(0, 0, 0), 4f, 0.6f, "ClockFace");
            clock.transform.rotation = Quaternion.Euler(90, 0, 0);
            clock.transform.position = V(110, 58, D - T - 0.3f);
            var poster = Group(p, "BlueprintPoster");
            Box(poster, "Paper", V(W - T - 0.2f, 46, 84), V(W - T, 62, 104), "Blueprint");
            for (int i = 0; i < 4; i++)
                Box(poster, "Line_" + i, V(W - T - 0.3f, 49 + i * 3, 87 + i), V(W - T - 0.2f, 49.4f + i * 3, 101 - i * 2), "BlueprintLine");
            var peg = Group(p, "Pegboard");
            Box(peg, "Board", V(W - T - 0.6f, 34, 12), V(W - T, 52, 28), "Pegboard");
            Box(peg, "Wrench", V(W - T - 1.2f, 38, 14), V(W - T - 0.6f, 50, 16), "Metal");
            Box(peg, "Hammer_Handle", V(W - T - 1.2f, 36, 19), V(W - T - 0.6f, 48, 20.5f), "WoodLight");
            Box(peg, "Hammer_Head", V(W - T - 1.6f, 47, 17), V(W - T - 0.6f, 50, 23), "MetalDark");
            Box(peg, "Pliers", V(W - T - 1.2f, 38, 23.5f), V(W - T - 0.6f, 50, 26.5f), "Plastic_Red");

            // Ковёр из Sci-Fi Office Pack, комод (декор) и стеллаж из наборов
            PrefabFit(p, Scifi + "Carpets and Floors/Carpet 11.prefab", 90f, V(73, 0, 15.75f), V(123, 0.25f, 46.25f), "Carpet");
            PrefabFit(p, Nappin + "(Prb)Dresser.prefab", -90f, V(2, 0, T), V(22, 15, 11.1f), "Dresser");
            // Шестерёнка на комоде: сюда только сверху, через крысиную дыру в углу чердака
            GearItem(p, "Gear_Dresser", V(RatHole.center.x, 15f, RatHole.center.y + 0.5f));
            PrefabFit(p, Scifi + "Shelf without Crates.prefab", 0f, V(T, 0, 55), V(16.5f, 35.5f, 97), "Rack");
            Sphere(p, "PaperBall_1", V(106, 1.6f, 52), 1.6f, "Paper");
            Sphere(p, "PaperBall_2", V(60, 1.3f, 60), 1.3f, "Paper");
            Sphere(p, "PaperBall_3", V(110, 1.4f, 70), 1.4f, "Paper");
            Cyl(p, "Nut", V(48, 0, 22), 1.2f, 0.8f, "Metal");
            Box(p, "Screw", V(55, 0, 30), V(59, 0.4f, 30.6f), "Metal");
            Box(p, "Cable_Desk", V(118, 0, 96), V(W - T, 0.4f, 97), "Cable");
        }

        // ================= Капсула и пульт =================

        static void Capsule(Transform p)
        {
            var c = V(32, 0, 40);
            const float r = 14f, top = 52f;
            Cyl(p, "Base", c, r + 1, 1.5f, "Machine");
            var floorGlow = Cyl(p, "Floor_Glow", c + Vector3.up * 1.5f, r - 2, 0.05f, "Glow");
            Box(p, "Footprint_L", c + V(-3, 1.5f, -2), c + V(-0.5f, 1.6f, 5), "MetalDark");
            Box(p, "Footprint_R", c + V(0.5f, 1.5f, -2), c + V(3, 1.6f, 5), "MetalDark");

            // Стеклянная колба: полый цилиндр с дверным проёмом на юго-восток
            float doorAngle = -45f;
            var glass = new GameObject("Glass");
            glass.transform.SetParent(p, false);
            glass.transform.position = c + Vector3.up * 1.5f;
            var tube = SaveMesh(BuildTube(r, 0.6f, top - 1.5f, doorAngle, 24f, 72), "CapsuleGlass");
            glass.AddComponent<MeshFilter>().sharedMesh = tube;
            glass.AddComponent<MeshRenderer>().sharedMaterial = mats["CapsuleGlass"];
            glass.AddComponent<MeshCollider>().sharedMesh = tube;
            foreach (var side in new[] { doorAngle - 25f, doorAngle + 25f })
            {
                float rad = side * Mathf.Deg2Rad;
                Cyl(p, "DoorPost", c + new Vector3(Mathf.Cos(rad) * r, 1.5f, Mathf.Sin(rad) * r), 0.8f, top - 1.5f, "Machine");
            }
            Cyl(p, "Cap", c + Vector3.up * top, r + 1, 4f, "Machine");
            var emitter = Cyl(p, "Cap_Emitter", c + Vector3.up * (top - 0.6f), r - 4, 0.6f, "Glow");
            Cyl(p, "Cap_Dome", c + Vector3.up * (top + 4), r - 3, 2f, "MachineDark");

            // Зона запуска внутри колбы: войти в неё при включённом питании — увеличиться
            var zone = new GameObject("LaunchZone");
            zone.transform.SetParent(p, false);
            zone.transform.position = c + Vector3.up * 4.5f;
            var trigger = zone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = V(14, 6, 14);
            machine = zone.AddComponent<CapsuleMachine>();
            machine.platformGlow = floorGlow.GetComponent<Renderer>();
            machine.emitterGlow = emitter.GetComponent<Renderer>();
            machine.standPoint = c + Vector3.up * 1.55f;

            // Кабели к пульту
            Box(p, "Cable_1", V(46, 0, 38), V(60, 0.4f, 39.2f), "Cable");
            Box(p, "Cable_2", V(46.5f, 0, 41), V(60, 0.4f, 42.2f), "Cable");
        }

        // Пульт капсулы высотой 56 м: панель с переключателем режима и кнопкой на уступе 34 м
        static void ControlConsole(Transform p)
        {
            Box(p, "Body", V(60, 0, 30), V(76, 56, 44), "Machine");
            Box(p, "Top_Grille", V(61, 56, 31), V(75, 56.3f, 43), "MetalDark");
            Box(p, "Vent_Slots", V(59.9f, 6, 33), V(60, 26, 41), "MetalDark");
            Box(p, "Ledge_Indicators_46", V(61, 45, 25), V(75, 46, 30), "MachineDark");
            for (int i = 0; i < 5; i++)
                Cyl(p, "Indicator_" + i, V(63 + i * 2.8f, 46, 29), 0.6f, 0.3f, i % 2 == 0 ? "Glow" : "Button");
            Box(p, "Ledge_Controls_34", V(61, 33, 18), V(75, 34, 30), "MachineDark");
            Box(p, "Screen", V(62, 36, 29.9f), V(74, 43, 30), "Screen");
            // Рычаг питания: ручка и шар поворачиваются вокруг точки на основании
            var lever = Group(p, "PowerLever");
            Box(lever, "Base", V(63, 34, 25.5f), V(66, 35, 28.5f), "MetalDark");
            var pivot = Group(lever, "LeverPivot");
            pivot.position = V(64.5f, 35, 27);
            Box(pivot, "Lever", V(64, 35, 26.5f), V(65, 39, 27.5f), "Interact");
            Sphere(pivot, "Knob", V(64.5f, 39.5f, 27), 0.9f, "Interact");
            var leverControl = lever.gameObject.AddComponent<ConsoleLever>();
            leverControl.displayName = "Рычаг питания капсулы";
            leverControl.machine = machine;
            leverControl.pivot = pivot;
            leverControl.mechanism = GearCompartment(Group(p, "Gear_Compartment"));

            var shrinkLabel = Box(p, "Mode_Label_Shrink", V(62.5f, 34, 23.5f), V(64, 34.05f, 25), "Plastic_Blue");
            var growLabel = Box(p, "Mode_Label_Grow", V(65, 34, 23.5f), V(66.5f, 34.05f, 25), "Plastic_Red");
            Cyl(p, "BigButton_Base", V(72, 34, 21), 2f, 0.4f, "MetalDark");
            var button = Cyl(p, "BigButton", V(72, 34.4f, 21), 1.5f, 0.6f, "Button").AddComponent<ConsoleButton>();
            button.displayName = "Кнопка режима капсулы";
            button.machine = machine;
            button.shrinkLabel = shrinkLabel.GetComponent<Renderer>();
            button.growLabel = growLabel.GetComponent<Renderer>();

            PultRope(p);

            // Отсек питания на уступе 34 за кнопкой: 5 гнёзд, батарейки ложатся вдоль Z
            var bay = Group(p, "Battery_Bay");
            Box(bay, "Body", V(67.5f, 34, 26), V(74.5f, 35.2f, 29), "MachineDark");
            var slots = new Transform[5];
            for (int i = 0; i < slots.Length; i++)
            {
                float x = 68.4f + i * 1.3f;
                Box(bay, "Groove_" + i, V(x - 0.25f, 35.2f, 26.6f), V(x + 0.25f, 35.25f, 28.4f), "Glow");
                slots[i] = Group(bay, "Slot_" + i);
                slots[i].SetPositionAndRotation(V(x, 35.25f + BatteryRadius, 27.5f), Quaternion.Euler(90, 0, 0));
            }
            var bayControl = bay.gameObject.AddComponent<BatteryBay>();
            bayControl.displayName = "Отсек питания";
            bayControl.slots = slots;
            machine.bay = bayControl;

            // Первая батарейка — рядом с кнопкой
            Battery(p, "Battery", V(74, 34 + BatteryRadius, 24.6f), V(0, 0, 90));
        }

        // Моток верёвки на панели 34 — прямо перед местом, куда игрок спрыгивает с уступа индикаторов (x 68),
        // между отсеком механизма (x до 66.7) и большой кнопкой (x от 70).
        // Сброшенная верёвка висит перед передним краем панели (z 18) до пола: игрок висит с юга
        // и наверху шагает на панель (+Z)
        // Верёвка — у стенки отсека (x 67.4), моток — рядом, ближе к кнопке: вылезая наверх, игрок встаёт
        // на панель между ними и не упирается в моток
        const float PultRopeX = 67.4f, CoilX = 69f, CoilZ = 20.2f;

        static void PultRope(Transform p)
        {
            // Моток из трёх витков, крупный — его видно сразу; RopeDrop на верхнем
            var coil = Cyl(p, "PultRope_Coil", V(CoilX, 34.9f, CoilZ), 0.6f, 0.45f, "Jute");
            // Нижние витки — дети верхнего (прячутся вместе с ним); у Cyl масштаб — размер, поэтому
            // создаём рядом и переносим с сохранением мировых размеров
            Cyl(p, "Coil_Middle", V(CoilX, 34.45f, CoilZ), 0.75f, 0.45f, "Jute").transform.SetParent(coil.transform, true);
            Cyl(p, "Coil_Base", V(CoilX, 34f, CoilZ), 0.9f, 0.45f, "Jute").transform.SetParent(coil.transform, true);
            var drop = coil.AddComponent<RopeDrop>();
            drop.displayName = "Моток верёвки";
            drop.coil = coil;
            var hanging = Group(p, "PultRope_Hanging");
            Rope(hanging, "PultRope", V(PultRopeX, 1.2f, 17.4f), V(PultRopeX, 34.3f, 17.4f), "Jute", 34f, V(0, 0, 1), 2.2f, V(2.4f, 0f, 2.4f));
            var line = hanging.Find("PultRope");
            line.localScale = Vector3.Scale(line.localScale, V(1.8f, 1f, 1.8f));   // толще шнурков — заметна издалека
            // Узлы через каждые 2.5: видно, что по такой верёвке лезть легко
            for (float y = 2.5f; y < 33.5f; y += 2.5f)
                Object.DestroyImmediate(Sphere(hanging, "Knot", V(PultRopeX, y, 17.4f), 0.42f, "Jute").GetComponent<Collider>());
            hanging.GetComponentInChildren<ClimbRope>().staminaFactor = 0f;
            hanging.gameObject.SetActive(false);
            drop.rope = hanging.gameObject;
        }

        // Верстак в блочном стиле: куб с пиксельной текстурой (атлас 48×16: верх | бок | перед, перед смотрит в комнату −X)
        static void PlaceWorkbench(Transform p, Vector3 min, float size)
        {
            var go = new GameObject("Workbench");
            go.transform.SetParent(p, false);
            go.transform.position = min + new Vector3(size, size, size) * 0.5f;
            var mesh = SaveMesh(AtlasCube(size), "Workbench");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mats["Workbench"];
            go.AddComponent<BoxCollider>().size = Vector3.one * size;
            workbench = go.AddComponent<Workbench>();
            workbench.displayName = "Верстак";
        }

        // Куб с центром в нуле; у каждой грани своя треть атласа
        static Mesh AtlasCube(float size)
        {
            float h = size * 0.5f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void Face(Vector3 n, Vector3 u, Vector3 v, int tile)
            {
                int i = verts.Count;
                Vector3 c = n * h;
                verts.AddRange(new[] { c - u * h - v * h, c + u * h - v * h, c + u * h + v * h, c - u * h + v * h });
                float u0 = tile / 3f, u1 = (tile + 1) / 3f;
                uvs.AddRange(new[] { new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1) });
                tris.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            Face(Vector3.up, Vector3.right, Vector3.forward, 0);
            Face(Vector3.down, Vector3.right, Vector3.back, 1);
            Face(Vector3.left, Vector3.back, Vector3.up, 2);       // перед — в комнату
            Face(Vector3.right, Vector3.forward, Vector3.up, 1);
            Face(Vector3.forward, Vector3.left, Vector3.up, 1);
            Face(Vector3.back, Vector3.right, Vector3.up, 1);
            var mesh = new Mesh { name = "Workbench" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Листок в клетку на полу у выхода из капсулы: подобрал — открывается меню задач
        static void TaskNoteOnFloor(Transform p)
        {
            var note = Box(p, "TaskNote", V(44, 0, 29.5f), V(47, 0.06f, 33.5f), "PaperGrid");
            note.transform.rotation = Quaternion.Euler(0, 20, 0);
            var task = note.AddComponent<TaskNote>();
            task.displayName = "Листок в клетку";
            // Тёплый мерцающий свет над листком — первое, что видно при выходе из капсулы
            task.glow = PointLight(note.transform, "TaskNote_Glow", V(45.5f, 3f, 31.5f), new Color(1f, 0.85f, 0.45f), 9f, 40f);
        }

        // Две головоломки на батарейки (крафт на верстаке):
        //  1. Батарейка застряла в щели батареи отопления → магнит (на полке у перфопанели) + нитки (в ящике комода)
        //     = «Магнит на нитке».
        //  2. Батарейка на взведённой мышеловке на чердаке → обломок карандаша (на столе) + ластик (на чемодане)
        //     = «Распорка».
        static void CraftingPuzzles(Transform p)
        {
            // Детали, разложенные по маршруту
            var magnet = Item(p, "Magnet", "magnet", "Магнитик", V(146, 32.5f, 22), Vector3.zero, 0.6f, g =>
            {
                var c = g.position;
                Box(g, "Leg_L", c + V(-0.25f, 0, -0.08f), c + V(-0.1f, 0.45f, 0.08f), "Plastic_Red");
                Box(g, "Leg_R", c + V(0.1f, 0, -0.08f), c + V(0.25f, 0.45f, 0.08f), "Plastic_Red");
                Box(g, "Arc", c + V(-0.25f, 0.45f, -0.08f), c + V(0.25f, 0.6f, 0.08f), "Plastic_Red");
                Box(g, "Tip_L", c + V(-0.25f, 0, -0.085f), c + V(-0.1f, 0.08f, 0.085f), "Metal");
                Box(g, "Tip_R", c + V(0.1f, 0, -0.085f), c + V(0.25f, 0.08f, 0.085f), "Metal");
            });
            var thread = Item(p, "ThreadSpool", "thread", "Катушка ниток", V(97.7f, 19.5f, 43.5f), Vector3.zero, 0.6f, g =>
            {
                var c = g.position;
                Cyl(g, "Core", c, 0.12f, 0.75f, "WoodLight");
                Cyl(g, "Thread", c + V(0, 0.1f, 0), 0.28f, 0.55f, "Paint_Blue");
            });
            float deskY = SurfaceY(125.2f, 52, 30);
            var pencil = Item(p, "PencilStub", "pencil", "Обломок карандаша", V(125.2f, deskY + 0.1f, 52), V(90, 0, 0), 0.6f, g =>
            {
                var c = g.position;
                Cyl(g, "Body", c - V(0, 0.45f, 0), 0.1f, 0.75f, "Mug");
                Cyl(g, "Wood", c + V(0, 0.3f, 0), 0.07f, 0.15f, "WoodLight");
                Cyl(g, "Lead", c + V(0, 0.45f, 0), 0.03f, 0.08f, "Ink");
            });
            var eraser = Item(p, "Eraser", "eraser", "Ластик", V(38, 57.5f, 116), V(0, 25, 0), 0.6f, g =>
            {
                var c = g.position;
                Box(g, "Body", c + V(-0.3f, 0, -0.18f), c + V(0.3f, 0.25f, 0.18f), "Eraser");
            });

            // Скрафченные предметы: созданы заранее и спрятаны, верстак включает их при сборке
            var results = Group(p, "CraftResults");
            var magnetThread = Item(results, "MagnetOnThread", "magnet_thread", "Магнит на нитке", Vector3.zero, Vector3.zero, 0.45f, g =>
            {
                Box(g, "Magnet", V(-0.25f, 0, -0.08f), V(0.25f, 0.5f, 0.08f), "Plastic_Red");
                Box(g, "Thread", V(-0.02f, 0.5f, -0.02f), V(0.02f, 1.8f, 0.02f), "Paint_Blue");
                Cyl(g, "Spool", V(0, 1.8f, 0), 0.2f, 0.4f, "Paint_Blue");
            });
            var spacer = Item(results, "Spacer", "spacer", "Распорка", Vector3.zero, Vector3.zero, 0.5f, g =>
            {
                Cyl(g, "Pencil", V(0, -0.4f, 0), 0.1f, 0.8f, "Mug");
                Box(g, "Eraser", V(-0.16f, 0.4f, -0.16f), V(0.16f, 0.7f, 0.16f), "Eraser");
            });
            foreach (var hidden in new[] { magnetThread, spacer }) hidden.gameObject.SetActive(false);
            workbench.recipes = new[]
            {
                new Recipe { first = magnet.itemId, second = thread.itemId, result = magnetThread },
                new Recipe { first = pencil.itemId, second = eraser.itemId, result = spacer },
            };

            // Головоломка 1: батарейка застряла в щели между 8-й и 9-й секциями, у самого верха.
            // Достать можно только сверху: забраться на батарею по лесенке RadiatorSteps и опустить магнит.
            // Щель — от 13 до верха секций 17: с пола и с обувной коробки не дотянуться (глаза 1.6 + дотяг 3).
            float gapX = RadiatorX0 + 8 * RadiatorPitch + 1.8f + (RadiatorPitch - 1.8f) * 0.5f;
            var stuck = Battery(p, "Battery_Radiator", V(gapX, 16f, T + 1.3f), Vector3.zero).GetComponent<Pickup>();
            // Невидимая «щель» чуть шире самой щели, верх вровень с секциями — в неё попадает прицел, когда смотришь вниз
            var gap = new GameObject("RadiatorGap");
            gap.transform.SetParent(p, false);
            gap.transform.position = V(gapX, 15f, T + 1.35f);
            gap.AddComponent<BoxCollider>().size = V(1.6f, 4f, 2.7f);
            var gapControl = gap.AddComponent<MagnetGap>();
            gapControl.displayName = "Щель в батарее отопления";
            gapControl.battery = stuck;
            gapControl.liftHeight = 2.5f;   // магнит вытягивает батарейку вверх над секциями
            gapControl.liftTime = 1.4f;

            // Головоломка 2: батарейка на педали мышеловки, распорка ложится поперёк под боёк у пружин
            var bait = Battery(p, "Battery_MouseTrap", V(54.9f, MouseTrapPedalTop + BatteryRadius, 113.5f), V(90, 0, 0)).GetComponent<Pickup>();
            var spot = Group(mouseTrap.transform.parent, "SpacerSpot");
            spot.SetPositionAndRotation(V(51.6f, MouseTrapTop + 0.1f, 113.4f), Quaternion.Euler(90, 0, 0));
            var trap = mouseTrap.GetComponent<MouseTrap>();
            trap.battery = bait;
            trap.spacerSpot = spot;
        }

        const float MouseTrapTop = AtticFloor + 0.35f;          // верх дощечки
        const float MouseTrapPedalTop = MouseTrapTop + 0.08f;   // верх педали с приманкой

        // Взведённая мышеловка 6×3 (как крысоловка — в масштабе ×25 обычная была бы меньше батарейки).
        // Ось пружин поперёк дощечки посередине (x0 + 3). П-образный боёк отведён назад и лежит на дощечке,
        // фиксатор-планка тянется от бойка через ось к педали. При срабатывании боёк поворачивается вокруг оси
        // и хлопает по педали.
        static GameObject MouseTrapModel(Transform p, Vector3 at)
        {
            float x0 = at.x, z0 = at.z, top = MouseTrapTop, axisX = x0 + 3f, zMid = z0 + 1.5f;
            var trapBase = Box(p, "MouseTrap", at, V(x0 + 6, top, z0 + 3), "WoodLight");
            var parts = Group(p, "MouseTrap_Parts");

            foreach (var (name, z) in new[] { ("MouseTrap_Spring_L", z0 + 0.45f), ("MouseTrap_Spring_R", z0 + 2.05f) })
            {
                var spring = Cyl(parts, name, V(axisX, top + 0.22f, z) - Vector3.up * 0.25f, 0.22f, 0.5f, "Metal");
                spring.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
            Box(parts, "MouseTrap_Staple_L", V(axisX - 0.35f, top, z0 + 0.15f), V(axisX - 0.25f, top + 0.5f, z0 + 2.85f), "MetalDark");
            Box(parts, "MouseTrap_Staple_R", V(axisX + 0.25f, top, z0 + 0.15f), V(axisX + 0.35f, top + 0.5f, z0 + 2.85f), "MetalDark");

            // Боёк: две боковые проволоки и поперечина. Группа с опорой на оси пружин — её и вращает MouseTrap.
            var hammer = Group(parts, "MouseTrap_Striker");
            hammer.position = V(axisX, top + 0.22f, zMid);
            float hy0 = top + 0.02f, hy1 = top + 0.14f, back = x0 + 0.5f;
            Box(hammer, "Side_L", V(back, hy0, z0 + 0.25f), V(axisX, hy1, z0 + 0.37f), "Metal");
            Box(hammer, "Side_R", V(back, hy0, z0 + 2.63f), V(axisX, hy1, z0 + 2.75f), "Metal");
            Box(hammer, "Cross", V(back, hy0, z0 + 0.25f), V(back + 0.12f, hy1, z0 + 2.75f), "Metal");

            // Фиксатор: от поперечины бойка через ось до защёлки педали; при срабатывании откидывается вверх
            var holdBar = Group(parts, "MouseTrap_HoldBar");
            holdBar.position = V(back + 0.06f, hy1, zMid);
            Box(holdBar, "Bar", V(back, hy1, zMid - 0.05f), V(x0 + 4.3f, hy1 + 0.08f, zMid + 0.05f), "Metal");

            Box(parts, "MouseTrap_Pedal", V(x0 + 4.2f, top, z0 + 0.85f), V(x0 + 5.6f, MouseTrapPedalTop, z0 + 2.15f), "Metal");
            Box(parts, "MouseTrap_Catch", V(x0 + 4.2f, MouseTrapPedalTop, zMid - 0.12f), V(x0 + 4.35f, MouseTrapPedalTop + 0.2f, zMid + 0.12f), "MetalDark");

            // Детали без коллайдеров: прицел попадает в дощечку, а боёк при повороте никого не толкает
            foreach (var c in parts.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            var trap = trapBase.AddComponent<MouseTrap>();
            trap.displayName = "Мышеловка";
            trap.hammer = hammer;
            trap.holdBar = holdBar;
            trap.snapClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/mousetrap_snap.wav");
            return trapBase;
        }

        // Предмет, который можно поднять: модель собирается в build вокруг точки pos, потом поворачивается целиком
        static Pickup Item(Transform p, string name, string id, string title, Vector3 pos, Vector3 euler, float handScale,
            System.Action<Transform> build)
        {
            var g = Group(p, name);
            g.position = pos;
            build(g);
            g.rotation = Quaternion.Euler(euler);
            var item = g.gameObject.AddComponent<Pickup>();
            item.itemId = id;
            item.displayName = title;
            item.handScale = handScale;
            return item;
        }

        // Батарейка AA в масштабе мира ×25: длина ~1.25, радиус 0.18. Модель вдоль локальной оси Y, центр — в середине.
        const float BatteryRadius = 0.18f;

        static GameObject Battery(Transform p, string name, Vector3 center, Vector3 euler)
        {
            var g = Group(p, name);
            g.position = center;
            Cyl(g, "Body", center - V(0, 0.575f, 0), BatteryRadius, 0.85f, "BatteryBody");
            Cyl(g, "Top", center + V(0, 0.275f, 0), BatteryRadius, 0.3f, "BatteryCopper");
            Cyl(g, "Plus", center + V(0, 0.575f, 0), 0.07f, 0.08f, "Metal");
            g.rotation = Quaternion.Euler(euler);
            var item = g.gameObject.AddComponent<Pickup>();
            item.itemId = "battery";
            item.displayName = "Батарейка";
            return g.gameObject;
        }

        // Боковая ветка к батарее отопления: коробки лесенкой вдоль южной стены от пола до её восточного торца.
        // Ступени по +1.5 (прыжок 2.2), глубина 2 — между плинтусом и ножками кресла. С верхней ступени 16.5 —
        // на верх секций 17, оттуда магнит опускается в щель.
        const int RadiatorStepCount = 11;
        const float RadiatorStepX0 = 75.4f, RadiatorStepWidth = 2.6f;

        static void RadiatorSteps(Transform p)
        {
            var g = Group(p, "RadiatorSteps");
            for (int i = 0; i < RadiatorStepCount; i++)
            {
                float x = RadiatorStepX0 + RadiatorStepWidth * i, top = 16.5f - 1.5f * i;
                Carton(g, $"Step_Box_{top}", V(x, 0, 2f), V(x + RadiatorStepWidth, top, 4f));
            }
        }

        static Node[] RadiatorBranch()
        {
            var nodes = new List<Node> { new Node("Пол у лесенки", 103, 0, 7) };
            for (int i = RadiatorStepCount - 1; i >= 0; i--)
            {
                float top = 16.5f - 1.5f * i;
                nodes.Add(new Node($"Коробка {top}", RadiatorStepX0 + RadiatorStepWidth * (i + 0.5f), top, 3f, jump: true));
            }
            nodes.Add(new Node("Верх батареи 17", 71, 17f, 2.8f, jump: true));
            nodes.Add(new Node("Над щелью с батарейкой", 57.5f, 17f, 2.8f));
            return nodes.ToArray();
        }

        // ================= Маршрут 1: пол =================

        static void FloorRoute(Transform p)
        {
            BookStack(p, "R1_Books_1.5", V(33, 0, 10), 2, 6f, 8f);
            BookStack(p, "R2_Books_3", V(42, 0, 10), 4, 6f, 8f);
            var shoebox = Group(p, "R3_Shoebox_4.5");
            Box(shoebox, "Body", V(48, 0, 5.7f), V(57, 3.9f, 14.3f), "Shoebox");
            Box(shoebox, "Lid", V(47.8f, 3.9f, 5.5f), V(57.2f, 4.5f, 14.5f), "ShoeboxLid");
            Carton(p, "R4_Box_6", V(60, 0, 6), V(68, 6, 14));
            Carton(p, "R5_Box_7.5", V(71, 0, 6), V(79, 7.5f, 14));
            PaintCan(p, "R6_PaintCan_9", V(72, 0, 21), 3.2f, 9f, "Paint_Blue");
            PaintCan(p, "Decor_PaintCan", V(110, 0, 8), 3.2f, 6f, "Paint_Green");
            RadiatorSteps(p);

            var toolbox = Group(p, "R7_Toolbox_10.5");
            Box(toolbox, "Body", V(74, 0, 26.5f), V(84, 9.5f, 34), "Toolbox");
            Box(toolbox, "Lid", V(73.8f, 9.5f, 26.3f), V(84.2f, 10.5f, 34.2f), "ToolboxLid");
            Box(toolbox, "Latch", V(73.7f, 7.5f, 29), V(74, 9.5f, 31), "Metal");

            // Офисное кресло из Sci-Fi Office Pack, сиденьем к ящику с инструментами (спинка на юге).
            // Сиденье — ступень маршрута, его точную высоту берём лучом после установки.
            var chair = PrefabAt(p, Scifi + "Chairs and Stools/Office Chair.prefab", 24f, 180f, 88, 16, 0f, "R8_OfficeChair");
            // Газлифт опущен: кресло чуть ниже (сиденье ~12 вместо 13.2) — с ящика 10.5 видно, что запрыгнуть можно
            var scale = chair.transform.localScale;
            chair.transform.localScale = new Vector3(scale.x, scale.y * 0.91f, scale.z);
            Physics.SyncTransforms();
            SetNodeY("Сиденье кресла", SurfaceY(84, 23, 30));
            BookStack(p, "R8_Books_13.5", V(89, 0, 30), 18, 6f, 6f);

            Cyl(p, "R9_Bin", V(85, 0, 40), 5f, 14.4f, "BinMetal");
            Cyl(p, "R9_Bin_Lid", V(85, 14.4f, 40), 5.2f, 0.6f, "MetalDark");
        }

        // ================= Маршрут 2: комод с ящиками-лесенкой =================

        static void ChestOfDrawers(Transform p)
        {
            Box(p, "Body", V(108, 0, 32), V(122, 15, 46), "Wood");
            Box(p, "Top", V(107.5f, 24.5f, 31.5f), V(122.5f, 25.5f, 46.5f), "WoodDark");
            Box(p, "Back", V(121, 15, 32), V(122, 24.5f, 46), "Wood");
            float[] pulls = { 18, 15, 12, 9, 6, 3 };
            for (int i = 0; i < pulls.Length; i++)
            {
                float yTop = 16.5f + 1.5f * i, x0 = 108 - pulls[i];
                var drawer = Group(p, $"Drawer_{i}_{yTop}");
                Box(drawer, "Tray", V(x0, yTop - 1.5f, 32.5f), V(121, yTop - 0.2f, 45.5f), i % 2 == 0 ? "WoodLight" : "Wood");
                Box(drawer, "Papers", V(x0 + 0.6f, yTop - 0.2f, 33.5f), V(121, yTop, 44.5f), "Paper");
                Box(drawer, "Handle", V(x0 - 0.5f, yTop - 1.1f, 37.5f), V(x0, yTop - 0.5f, 40.5f), "Brass");
            }
        }

        // ================= Маршрут 3: стол и полки =================

        static void Desk(Transform p)
        {
            // Стол из Sci-Fi Office Pack вдоль восточной стены; столешница на высоте 25 (бортик чуть выше)
            var desk = PrefabFit(p, Scifi + "Tables/Dark Oak/Drawer Table Long Dark Oak.prefab", 90f, V(124, 0, 10), V(W - T, 25.5f, 80), "Desk");
            // Столешница в паке — «стекло» с шумной текстурой: при ходьбе по ней рябит в глазах. Ставим матовое дерево.
            ReplaceMaterial(desk, "Table set Glass", "DeskWood");
            // Коллайдер-коробка стола ниже видимой столешницы — ходим и ставим предметы по самой модели
            UseMeshColliders(desk);
            float deskY = SurfaceY(128, 50, 30);
            SetNodeY("Рабочий стол 25", deskY);
            SetNodeY("Вдоль стола", deskY);

            // Техника из Next-gen Electronics Pack и лампа из House Interior
            PrefabAt(p, Electronics + "monitor.prefab", 25f, -90f, 130, 23, deskY, "Monitor");
            PrefabAt(p, Electronics + "keyboard.prefab", 25f, -90f, 135.5f, 23, deskY, "Keyboard");
            PrefabAt(p, Electronics + "mouse.prefab", 25f, -90f, 135.5f, 33, deskY, "Mouse");
            PrefabAt(p, Electronics + "pc.prefab", 25f, -90f, 130, 55, 0f, "PC");
            PrefabAt(p, Nappin + "(Prb)DeskLight.prefab", 12.5f, -90f, 126.5f, 77, deskY, "DeskLight");
            Cyl(p, "Mug", V(132, deskY, 36), 1.8f, 4f, "Mug");
            PlaceWorkbench(p, V(140, deskY, 70), 3.2f);

            // Стопки стоят на столешнице, верх — на прежних высотах маршрута (сверху тонкая книга добирает разницу)
            BookStack(p, "D1_Books_26.5", V(135.5f, deskY, 65), 2, 6f, 6f, 26.5f);
            BookStack(p, "D2_Books_28", V(135.5f, deskY, 57), 4, 6f, 6f, 28f);
            BookStack(p, "D3_Books_29.5", V(135.5f, deskY, 49), 6, 6f, 6f, 29.5f);
            BookStack(p, "D4_Books_31", V(135.5f, deskY, 41), 8, 6f, 6f, 31f);

            // Нижняя полка 32.5 (z 10–80) и верхняя 41.5 (z 82–122): каждая собрана из полок Shelf1 (House Interior) подряд,
            // чтобы короткий префаб не растягивать на всю длину
            ShelfRow(p, "Shelf_Low_32.5", 32.5f, 10, 80, 3);
            ShelfRow(p, "Shelf_High_41.5", 41.5f, 82, D - T - 1, 2);

            BookStack(p, "E1_Books_34", V(144.5f, 32.5f, 45), 2, 6f, 6f);
            BookStack(p, "E1_Books_35.5", V(144.5f, 32.5f, 53), 4, 6f, 6f);
            BookStack(p, "E1_Books_37", V(144.5f, 32.5f, 61), 6, 6f, 6f);
            BookStack(p, "E1_Books_38.5", V(144.5f, 32.5f, 69), 8, 6f, 6f);
            Carton(p, "E1_Box_40", V(141.5f, 32.5f, 74), V(147.5f, 40, 80));
            BookStack(p, "E2_Books_43", V(144.5f, 41.5f, 91), 2, 6f, 6f);
            BookStack(p, "E2_Books_44.5", V(144.5f, 41.5f, 99), 4, 6f, 6f);
            BookStack(p, "E2_Books_46", V(144.5f, 41.5f, 107), 6, 6f, 6f);
            BookStack(p, "E2_Books_47.5", V(144.5f, 41.5f, 115), 8, 6f, 6f);
        }

        // ================= Маршрут 4: книжный шкаф =================

        static void Bookcase(Transform p)
        {
            const float x0 = 88, x1 = 141, z0 = 108, z1 = D - T;
            float[] boards = { 0, 12, 24, 36, 48, 60 };
            foreach (var by in boards)
            {
                if (Mathf.Approximately(by, 48))
                {
                    Box(p, "Board_48_West", V(x0, 48, z0), V(118, 49, z1), "WoodDark");
                    Box(p, "Board_48_East", V(124, 48, z0), V(x1, 49, z1), "WoodDark");
                }
                else Box(p, "Board_" + by, V(x0, by, z0), V(x1, by + 1, z1), "WoodDark");
            }
            Box(p, "Top", V(x0 - 0.5f, 61, z0 - 0.5f), V(x1 + 0.5f, 62, z1), "WoodDark");
            // Боковины открыты на 4-м ярусе (49–60), чтобы пройти шкаф насквозь
            foreach (var (sx, name) in new[] { (x0, "Side_W"), (x1 - 1, "Side_E") })
            {
                Box(p, name + "_Low", V(sx, 0, z0), V(sx + 1, 48, z1), "WoodDark");
                Box(p, name + "_High", V(sx, 61, z0), V(sx + 1, 62, z1), "WoodDark");
            }
            Box(p, "Divider_Low", V(114, 1, z0), V(115, 48, z1), "WoodDark");

            // Декор: ряды книг на нижних ярусах
            for (int i = 0; i < 4; i++)
            {
                float y = boards[i] + 1;
                BookRowAlongX(p, $"Row_{i}_W", 89, 113.5f, y, z0 + 2, z1, 10f);
                BookRowAlongX(p, $"Row_{i}_E", 115.5f, 140, y, z0 + 2, z1, 10f);
            }

            // 4-й ярус: барьер, провал, лаз, стопки вверх
            BookStack(p, "C_Hurdle_50.5", V(130, 49, 115.75f), 2, 4f, 15.5f);
            BookRowAlongX(p, "C_StandingBooks", 132.5f, 139.5f, 49, 117, z1, 9f);
            Box(p, "C_Tunnel_Wall_S", V(105, 49, z0), V(111, 49 + CrawlGap, z0 + 1), "Book_Brown");
            Box(p, "C_Tunnel_Wall_N", V(105, 49, z1 - 1), V(111, 49 + CrawlGap, z1), "Book_Brown");
            Box(p, "C_Tunnel_FallenBook", V(104.5f, 49 + CrawlGap, z0), V(111.5f, 53, z1), "Book_Red");
            Box(p, "C_Tunnel_FallenBook_Pages", V(104.7f, 49 + CrawlGap + 0.3f, z0 + 0.2f), V(111.3f, 52.7f, z1 - 0.2f), "Paper");
            BookStack(p, "C_Stack_50.5", V(100, 49, 113.5f), 2, 4f, 7f);
            BookStack(p, "C_Stack_52", V(95.5f, 49, 115.5f), 4, 4f, 7f);
            BookStack(p, "C_Stack_53.5", V(91.5f, 49, 115), 6, 4f, 6f);
            BookStack(p, "C_Stack_55", V(91.5f, 49, 121), 8, 4f, 5f);
        }

        // ================= Маршрут 5: дверь, платяной шкаф, люк =================

        static void DoorAndWardrobe(Transform p)
        {
            // Дверь из House Interior (с коробкой) на северной стене; сверху свой наличник — узкий карниз 2 м
            var door = Group(p, "Door");
            // Лицевая сторона рамки у модели одна — разворачиваем её в комнату (при −90° рамка была видна только из стены)
            var doorModel = PrefabFit(door, Nappin + "(Prb)Door.prefab", 90f, V(DoorX0, -DoorSink, D - T - 5), V(DoorX1, DoorTop, D - T), "Door");
            OpenDoorLeaf(doorModel, 25f, D - T * 0.5f);   // приоткрыта внутрь мастерской: щель в коридор
            Box(door, "Lintel_54.5", V(DoorX0, DoorTop, D - T - 2), V(DoorX1, DoorTop + 2, D - T), "Trim");

            // Платяной шкаф из House Interior в северо-западном углу: корпус вписан в 1.5–52 × 98–123.5, верх 56.
            // Приоткрытые дверцы и выдвинутые ящики префаба выступают в комнату.
            PrefabFit(p, Nappin + "(Prb)Wardrobe.prefab", 90f, V(T, 0, 98), V(52, 56, D - T), "Wardrobe", "wardrobe_body");

            // Хлам на шкафу: чемодан, шляпная коробка, коробки лесенкой под люк
            var suitcase = Group(p, "W_Suitcase_57.5");
            Box(suitcase, "Body", V(36, 56, 106), V(46, 57.5f, 118), "Suitcase");
            Box(suitcase, "Handle", V(46, 56.4f, 110), V(46.8f, 57.1f, 114), "MetalDark");
            Box(suitcase, "Strap", V(39, 57.5f, 106), V(40, 57.55f, 118), "Ink");
            Cyl(p, "W_HatBox_59", V(30, 56, 112), 4f, 3f, "HatBox");
            Cyl(p, "W_HatBox_Ribbon", V(30, 57.2f, 112), 4.05f, 0.4f, "Plastic_Red");
            for (int i = 0; i < 7; i++)
            {
                float top = 60.5f + 1.5f * i, x0 = 22 - 3 * i;
                float zMin = i == 6 ? 108 : 106, zMax = i == 6 ? 116 : 116;
                Carton(p, $"W_Box_{top}", V(x0, 56, zMin), V(x0 + 3, top, zMax));
            }
            Box(p, "HatchCover", V(32, 56, 100), V(46, 56.5f, 105), "Ceiling");
        }

        static void Lighting(Transform p)
        {
            var main = PointLight(p, "DiffuserLight_Main", V(71, H - 5, 62), new Color(1f, 0.97f, 0.92f), 220f, 4000f);
            main.shadows = LightShadows.Hard;
            PointLight(p, "DiffuserLight_South", V(71, H - 5, 30), new Color(1f, 0.97f, 0.92f), 120f, 1500f);
            PointLight(p, "Fill_East", V(125, H - 8, 70), new Color(1f, 0.95f, 0.88f), 120f, 1600f);
            PointLight(p, "WindowLight", V(55, 37, 12), new Color(0.75f, 0.85f, 1f), 90f, 700f);
            PointLight(p, "CapsuleGlow", V(32, 30, 40), new Color(0.3f, 0.9f, 1f), 50f, 300f);
            PointLight(p, "Attic_Hatch", V(15, AtticFloor + 4, 115), new Color(1f, 0.85f, 0.6f), 60f, 150f);
            PointLight(p, "Attic_Lamp", V(71, AtticFloor + 4, 95), new Color(1f, 0.85f, 0.6f), 60f, 150f);
            CorridorLights(p);

            // Свет комнаты не попадает внутрь корпуса светильника; там свой мягкий свет от трубок
            foreach (var l in p.GetComponentsInChildren<Light>()) l.GetUniversalAdditionalLightData().renderingLayers = DefaultRenderingLayer;
            var inside = PointLight(p, "Lamp_Inside", V(71, AtticFloor + 0.9f, 60), new Color(1f, 0.98f, 0.95f), 30f, 2f);
            inside.GetUniversalAdditionalLightData().renderingLayers = LampRenderingLayer;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.52f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.4f, 0.38f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.2f, 0.18f);
        }

        static Light PointLight(Transform p, string name, Vector3 pos, Color color, float range, float intensity)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(p, false);
            l.transform.position = pos;
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        // ================= Проверка маршрута ботом =================

        [MenuItem("Tools/HouseCreators/Workshop: Validate Route")]
        public static bool ValidateRoute()
        {
            bool main = RunBot(Route, "Маршрут");
            bool branch = RunBot(RadiatorBranch(), "Ветка к батарее отопления");
            // Спущенная верёвка у пульта: от капсулы до её низа и с её верха к кнопке (лазанье бот не проверяет)
            branch &= RunBot(new[]
            {
                new Node("Дверь капсулы", 39, 1.5f, 33),
                new Node("Пол", 46, 0, 24),
                new Node("Под верёвкой у пульта", PultRopeX, 0, 16.6f),
            }, "К верёвке у пульта");
            branch &= RunBot(new[]
            {
                new Node("Вылез по верёвке на панель", PultRopeX, 34f, 19.6f),
                new Node("К кнопке", 70, 34f, 21.5f),
            }, "С верёвки к кнопке");
            bool corridor = true;
            foreach (var (title, nodes) in CorridorBranches()) corridor &= RunBot(nodes, title);
            return main && branch && corridor;
        }

        static bool RunBot(Node[] route, string title)
        {
            var player = Object.FindFirstObjectByType<TinyPlayerController>();
            if (player == null) { Debug.LogError("[Workshop] Player not found"); return false; }
            var pcc = player.GetComponent<CharacterController>();

            var bot = new GameObject("RouteBot") { layer = 2, hideFlags = HideFlags.HideAndDontSave };
            bot.transform.position = route[0].pos + Vector3.up * 0.05f;
            var cc = bot.AddComponent<CharacterController>();
            cc.height = pcc.height;
            cc.radius = pcc.radius;
            cc.center = pcc.center;
            cc.stepOffset = pcc.stepOffset;
            cc.slopeLimit = pcc.slopeLimit;
            cc.skinWidth = pcc.skinWidth;
            bool playerWasEnabled = pcc.enabled;
            pcc.enabled = false;
            Physics.SyncTransforms();

            const float dt = 1f / 60f;
            float g = player.gravity, jumpV = Mathf.Sqrt(2f * player.jumpHeight * -g);
            float air = player.airAcceleration;
            var vel = Vector3.zero;
            var log = new StringBuilder();
            float total = 0f;
            int jumps = 0, crawls = 0;
            bool allOk = true, crouched = false;

            for (int f = 0; f < 30; f++) { vel.y += g * dt; cc.Move(vel * dt); if (cc.isGrounded) vel.y = -2f; }

            for (int i = 1; i < route.Length; i++)
            {
                var node = route[i];
                float startY = bot.transform.position.y, t = 0f;
                string result = null;
                bool jumped = false;

                // Присед как у TinyPlayerController: встать можно только если над головой свободно
                if (node.crouch && !crouched) { SetHeight(cc, player.crouchHeight); crouched = true; crawls++; }
                else if (!node.crouch && crouched && CanStand(bot.transform.position, cc.radius, player.standHeight))
                {
                    SetHeight(cc, player.standHeight);
                    crouched = false;
                }
                float speed = crouched ? player.crouchSpeed : node.run ? player.runSpeed : player.walkSpeed;

                while (result == null && t < 30f)
                {
                    t += dt;
                    var pos = bot.transform.position;
                    if (crouched && !node.crouch && cc.isGrounded && CanStand(pos, cc.radius, player.standHeight))
                    {
                        SetHeight(cc, player.standHeight);
                        crouched = false;
                        speed = node.run ? player.runSpeed : player.walkSpeed;
                    }
                    var to = new Vector3(node.pos.x - pos.x, 0f, node.pos.z - pos.z);
                    float dist = to.magnitude;
                    var wish = dist > 0.2f ? to / dist * Mathf.Min(speed, dist / dt) : Vector3.zero;
                    if (cc.isGrounded)
                    {
                        // Как игрок: прыгаем у края или перед препятствием (в приседе прыгать нельзя)
                        // Повторный прыжок разрешён только если после приземления цель всё ещё выше (как поступил бы игрок)
                        bool canJump = !jumped || node.pos.y - pos.y > 0.45f;
                        if (node.jump && canJump && !crouched && dist > 0.3f && ShouldJump(pos, to / dist))
                        {
                            vel.y = jumpV;
                            jumped = true;
                            jumps++;
                        }
                        vel.x = wish.x;
                        vel.z = wish.z;
                        if (vel.y < 0f) vel.y = -2f;
                    }
                    else
                    {
                        var h = Vector3.MoveTowards(new Vector3(vel.x, 0f, vel.z), wish, air * dt);
                        vel.x = h.x;
                        vel.z = h.z;
                    }
                    vel.y += g * dt;
                    cc.Move(vel * dt);
                    pos = bot.transform.position;
                    dist = new Vector2(node.pos.x - pos.x, node.pos.z - pos.z).magnitude;

                    if (cc.isGrounded && dist < 0.5f)
                        result = Mathf.Abs(pos.y - node.pos.y) < 0.6f ? "OK" : $"не та высота {pos.y:0.0} вместо {node.pos.y:0.0}";
                    else if (pos.y < Mathf.Min(startY, node.pos.y) - 3f)
                        result = $"упал до {pos.y:0.0} у ({pos.x:0.0}, {pos.z:0.0})";
                }
                result ??= "не дошёл за 30 с (застрял у " + bot.transform.position.ToString("F1") + ")";
                total += t;
                bool ok = result == "OK";
                allOk &= ok;
                string flags = (node.jump ? " [прыжок]" : "") + (node.run ? " [бег]" : "") + (node.crouch ? " [ползком]" : "");
                log.AppendLine($"{(ok ? "✔" : "✘")} {i,2}. {node.name}{flags}: {result} ({t:0.0} с)");
                if (!ok) break;
            }

            Object.DestroyImmediate(bot);
            pcc.enabled = playerWasEnabled;
            string summary = allOk
                ? $"[Workshop] {title} ПРОХОДИМ: {route.Length - 1} участков, {jumps} прыжков, {crawls} лаза, ~{total / 60f:0.0} мин идеального прохождения."
                : $"[Workshop] {title} НЕ ПРОХОДИМ.";
            Debug.Log(summary + "\n" + log);
            return allOk;
        }

        static void SetHeight(CharacterController cc, float height)
        {
            cc.height = height;
            cc.center = new Vector3(0f, height * 0.5f, 0f);
        }

        static bool CanStand(Vector3 feet, float radius, float standHeight)
        {
            float r = radius * 0.9f;
            return !Physics.CheckCapsule(feet + Vector3.up * (r + 0.05f), feet + Vector3.up * (standHeight - r), r, ~(1 << 2), QueryTriggerInteraction.Ignore);
        }

        // Прыгать, если в 2 м впереди опора выше шага или прямо перед ногами обрыв.
        static bool ShouldJump(Vector3 feet, Vector3 dir)
        {
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
            var far = feet + dir * 2f;
            if (Physics.Raycast(far + Vector3.up * 3f, Vector3.down, out var hitFar, 3.6f, ~0, ignore) && hitFar.point.y > feet.y + 0.45f)
                return true;
            var near = feet + dir * 0.6f;
            return !Physics.Raycast(near + Vector3.up * 0.3f, Vector3.down, 1.0f, ~0, ignore);
        }

        // ================= Пропсы =================

        // Стопка книг толщиной Book. topY > 0 — верх стопки должен быть ровно на этой высоте:
        // недостающую разницу добирает тонкая книга сверху (книги бывают разной толщины).
        static void BookStack(Transform p, string name, Vector3 baseCenter, int count, float sx, float sz, float topY = 0f)
        {
            var stack = Group(p, name);
            string[] colors = { "Book_Red", "Book_Blue", "Book_Green", "Book_Beige", "Book_Brown", "Book_Orange" };

            void AddBook(int i, float y0, float thickness)
            {
                float w = sx * Rand(0.92f, 1f), d = sz * Rand(0.94f, 1f);
                var c = new Vector3(baseCenter.x + Rand(-0.2f, 0.2f), y0 + thickness * 0.5f, baseCenter.z + Rand(-0.2f, 0.2f));
                var b = Box(stack, "Book_" + i, c - new Vector3(w, thickness, d) * 0.5f, c + new Vector3(w, thickness, d) * 0.5f, colors[rnd.Next(colors.Length)]);
                b.transform.rotation = Quaternion.Euler(0, Rand(-4f, 4f), 0);
                var pages = Box(b.transform, "Pages", Vector3.zero, Vector3.one, "Paper");
                pages.transform.localPosition = new Vector3(0.02f, 0f, 0f);
                pages.transform.localScale = new Vector3(0.97f, 0.8f, 1.002f);
            }

            for (int i = 0; i < count; i++) AddBook(i, baseCenter.y + Book * i, Book);
            float top = baseCenter.y + Book * count;
            if (topY > top + 0.05f) AddBook(count, top, topY - top);
        }

        // Ряд стоящих книг вдоль X (корешками к комнате)
        static void BookRowAlongX(Transform p, string name, float x0, float x1, float y, float z0, float z1, float maxH)
        {
            var row = Group(p, name);
            string[] colors = { "Book_Red", "Book_Blue", "Book_Green", "Book_Beige", "Book_Brown", "Book_Orange" };
            float x = x0;
            while (x < x1 - 1.2f)
            {
                float th = Rand(0.8f, 1.6f), h = maxH * Rand(0.7f, 1f);
                Box(row, "Book", V(x, y, z0 + (z1 - z0) * Rand(0.05f, 0.25f)), V(x + th, y + h, z1), colors[rnd.Next(colors.Length)]);
                x += th + 0.05f;
                if (rnd.NextDouble() < 0.06) x += Rand(2f, 4f);
            }
        }

        static void Carton(Transform p, string name, Vector3 min, Vector3 max)
        {
            var box = Box(p, name, min, max, "Cardboard");
            var tape = Box(box.transform, "Tape", Vector3.zero, Vector3.one, "Tape");
            tape.transform.localPosition = new Vector3(0, 0.5f, 0);
            tape.transform.localScale = new Vector3(0.18f, 0.01f, 1.004f);
            var label = Box(box.transform, "Label", Vector3.zero, Vector3.one, "Paper");
            label.transform.localPosition = new Vector3(0.2f, 0.1f, -0.501f);
            label.transform.localScale = new Vector3(0.3f, 0.25f, 0.005f);
        }

        static void PaintCan(Transform p, string name, Vector3 bottom, float r, float h, string labelMat)
        {
            var can = Group(p, name);
            Cyl(can, "Body", bottom, r, h - 0.4f, "MetalLight");
            Cyl(can, "Lid", bottom + Vector3.up * (h - 0.4f), r, 0.4f, labelMat);
            Cyl(can, "Label", bottom + Vector3.up * h * 0.25f, r + 0.05f, h * 0.45f, labelMat);
        }

        // Настенная полка у восточной стены из нескольких Shelf1 подряд; доска полки на высоте topY.
        // У модели над доской торчат крепления, а коллайдер-коробка закрывает их целиком — поэтому коллайдеры
        // меняем на сетку модели и поднимаем ряд так, чтобы на topY была именно доска.
        static void ShelfRow(Transform p, string name, float topY, float z0, float z1, int pieces)
        {
            var row = Group(p, name);
            const float depth = 7.5f, thick = 3.9f;
            float len = (z1 - z0) / pieces;
            for (int i = 0; i < pieces; i++)
            {
                var shelf = PrefabFit(row, Nappin + "(Prb)Shelf1.prefab", 180f,
                    V(W - T - depth, topY - thick, z0 + i * len), V(W - T, topY, z0 + (i + 1) * len), "Shelf_" + (i + 1));
                UseMeshColliders(shelf);
            }
            float boardY = SurfaceY(W - T - depth * 0.4f, z0 + len * 0.25f, topY + 0.5f);
            row.position += Vector3.up * (topY - boardY);
        }

        // Коллайдеры-коробки префаба заменяем на невыпуклые MeshCollider по его же сетке
        static void UseMeshColliders(GameObject go)
        {
            foreach (var box in go.GetComponentsInChildren<BoxCollider>())
            {
                var mf = box.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var target = box.gameObject;
                Object.DestroyImmediate(box);
                target.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
        }

        // Полый цилиндр (труба) с вырезом: внешняя и внутренняя стенки, торцы сверху/снизу и по краям выреза.
        static Mesh BuildTube(float radius, float thickness, float height, float gapCenterDeg, float gapHalfDeg, int steps)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float rIn = radius - thickness * 0.5f, rOut = radius + thickness * 0.5f;
            float start = gapCenterDeg + gapHalfDeg, span = 360f - 2f * gapHalfDeg;

            Vector3 Dir(float deg) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));
            Vector3 Tangent(float deg) => new Vector3(-Mathf.Sin(deg * Mathf.Deg2Rad), 0f, Mathf.Cos(deg * Mathf.Deg2Rad));

            // Четырёхугольник a-b-c-d; порядок треугольников подбирается так, чтобы лицевая сторона смотрела по faceNormal
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Vector3 faceNormal, float u0, float u1)
            {
                int i = verts.Count;
                verts.AddRange(new[] { a, b, c, d });
                normals.AddRange(new[] { na, nb, nc, nd });
                uvs.AddRange(new[] { new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1) });
                bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), faceNormal) < 0f;
                tris.AddRange(flip ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            for (int s = 0; s < steps; s++)
            {
                float a0 = start + span * s / steps, a1 = start + span * (s + 1) / steps;
                float u0 = (float)s / steps, u1 = (float)(s + 1) / steps;
                Vector3 d0 = Dir(a0), d1 = Dir(a1), up = Vector3.up * height;
                Quad(d0 * rOut, d1 * rOut, d1 * rOut + up, d0 * rOut + up, d0, d1, d1, d0, (d0 + d1) * 0.5f, u0, u1);
                Quad(d0 * rIn, d1 * rIn, d1 * rIn + up, d0 * rIn + up, -d0, -d1, -d1, -d0, -(d0 + d1) * 0.5f, u0, u1);
                Quad(d0 * rIn + up, d1 * rIn + up, d1 * rOut + up, d0 * rOut + up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, u0, u1);
                Quad(d0 * rIn, d1 * rIn, d1 * rOut, d0 * rOut, Vector3.down, Vector3.down, Vector3.down, Vector3.down, Vector3.down, u0, u1);
            }
            foreach (var (deg, outward) in new[] { (start, -Tangent(start)), (start + span, Tangent(start + span)) })
            {
                Vector3 d = Dir(deg), up = Vector3.up * height;
                Quad(d * rIn, d * rOut, d * rOut + up, d * rIn + up, outward, outward, outward, outward, outward, 0, 1);
            }

            var mesh = new Mesh { name = "CapsuleGlass" };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Сетка хранится ассетом, чтобы сцена ссылалась на неё, а не держала копию внутри себя
        static Mesh SaveMesh(Mesh mesh, string name)
        {
            const string dir = "Assets/WorkshopRoom/Meshes";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/WorkshopRoom", "Meshes");
            string path = $"{dir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            existing.Clear();
            existing.SetVertices(mesh.vertices);
            existing.SetNormals(mesh.normals);
            existing.SetUVs(0, mesh.uv);
            existing.SetTriangles(mesh.triangles, 0);
            existing.RecalculateBounds();
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();
            return existing;
        }

        // Плита с прямоугольными вырезами: режем по всем границам вырезов на ячейки.
        static void SlabWithHoles(Transform p, string name, Rect area, float y0, float y1, string mat, params Rect[] holes)
        {
            var xs = new SortedSet<float> { area.xMin, area.xMax };
            var zs = new SortedSet<float> { area.yMin, area.yMax };
            foreach (var h in holes)
            {
                foreach (var x in new[] { h.xMin, h.xMax }) if (x > area.xMin && x < area.xMax) xs.Add(x);
                foreach (var z in new[] { h.yMin, h.yMax }) if (z > area.yMin && z < area.yMax) zs.Add(z);
            }
            var xa = xs.ToArray();
            var za = zs.ToArray();
            for (int i = 0; i < xa.Length - 1; i++)
                for (int j = 0; j < za.Length - 1; j++)
                {
                    var center = new Vector2((xa[i] + xa[i + 1]) * 0.5f, (za[j] + za[j + 1]) * 0.5f);
                    if (holes.Any(h => h.Contains(center))) continue;
                    Box(p, $"{name}_{i}_{j}", V(xa[i], y0, za[j]), V(xa[i + 1], y1, za[j + 1]), mat);
                }
        }

        // ================= Префабы из импортированных наборов =================

        const string Nappin = "Assets/nappin/HouseInteriorPack/Prefabs/";
        const string Scifi = "Assets/ScifiOfficeLite/Prefabs/";
        const string Electronics = "Assets/Next-gen Electronics Pack/Prefabs/";

        // Экземпляр префаба с физикой: невыпуклые MeshCollider (по ним можно ходить), коллайдеры для мешей без них
        static GameObject Prefab(Transform parent, string path, string name = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new System.Exception("Prefab not found: " + path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            if (name != null) go.name = name;
            foreach (var mc in go.GetComponentsInChildren<MeshCollider>()) mc.convex = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            return go;
        }

        // Префаб, вписанный в коробку min..max (поворот кратен 90°). fitChild — часть, по которой подгонять (например, корпус шкафа без дверец).
        static GameObject PrefabFit(Transform parent, string path, float yaw, Vector3 min, Vector3 max, string name = null, string fitChild = null)
        {
            var go = Prefab(parent, path, name);
            var baseScale = go.transform.localScale;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var b = FitBounds(go, fitChild);
            var size = max - min;
            var k = new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z);
            bool swap = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f; // при повороте на 90° оси X и Z меняются местами
            go.transform.localScale = Vector3.Scale(baseScale, swap ? new Vector3(k.z, k.y, k.x) : k);
            go.transform.position += min - FitBounds(go, fitChild).min;
            return go;
        }

        // Префаб с равномерным масштабом: низ на baseY, центр по X/Z в точке (x, z)
        static GameObject PrefabAt(Transform parent, string path, float scale, float yaw, float x, float z, float baseY = 0f, string name = null)
        {
            var go = Prefab(parent, path, name);
            go.transform.localScale *= scale;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var b = FitBounds(go, null);
            go.transform.position += new Vector3(x - b.center.x, baseY - b.min.y, z - b.center.z);
            return go;
        }

        // Замена материала пака на свой только у этого экземпляра (ассет пака не меняется)
        static void ReplaceMaterial(GameObject go, string from, string to)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var list = r.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                    if (list[i] != null && list[i].name == from) list[i] = mats[to];
                r.sharedMaterials = list;
            }
        }

        static Bounds FitBounds(GameObject go, string child)
        {
            var rs = go.GetComponentsInChildren<Renderer>().Where(r => child == null || r.name == child).ToArray();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // Высота поверхности под точкой (луч сверху вниз)
        static float SurfaceY(float x, float z, float fromY)
        {
            Physics.SyncTransforms();
            return Physics.Raycast(V(x, fromY, z), Vector3.down, out var hit, fromY + 1f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : 0f;
        }

        static void SetNodeY(string name, float y)
        {
            int i = System.Array.FindIndex(Route, n => n.name == name);
            Route[i].pos.y = y;
        }

        // ================= Примитивы (все с коллайдерами) =================

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float Rand(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        static GameObject Box(Transform p, string name, Vector3 min, Vector3 max, string mat, bool trigger = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(p, false);
            go.transform.position = (min + max) * 0.5f;
            go.transform.localScale = max - min;
            go.GetComponent<Renderer>().sharedMaterial = mats[mat];
            go.GetComponent<Collider>().isTrigger = trigger;
            return go;
        }

        static GameObject Cyl(Transform p, string name, Vector3 bottom, float r, float h, string mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(p, false);
            go.transform.position = bottom + Vector3.up * h * 0.5f;
            go.transform.localScale = new Vector3(r * 2f, h * 0.5f, r * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mats[mat];
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            mc.convex = true;
            return go;
        }

        static GameObject Sphere(Transform p, string name, Vector3 center, float r, string mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(p, false);
            go.transform.position = center;
            go.transform.localScale = Vector3.one * r * 2f;
            go.GetComponent<Renderer>().sharedMaterial = mats[mat];
            return go;
        }

        static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void BuildPlayer(Vector3 position, float yaw)
        {
            var player = new GameObject("Player") { tag = "Player", layer = 2 };
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.05f;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(player.transform, false);
            pivot.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            cam.transform.SetParent(pivot, false);
            var camera = cam.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = 70f;
            cam.AddComponent<AudioListener>();
            var cameraData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (cameraData == null) cameraData = cam.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;   // яркость из настроек — через постобработку
            player.AddComponent<PlayerStamina>();
            var playerController = player.AddComponent<TinyPlayerController>();
            playerController.cameraPivot = pivot;
            playerController.killY = -130f;   // нижний этаж DLC на -71 — порог падения должен быть ниже
            player.AddComponent<AchievementTracker>();
            player.AddComponent<SaveSystem>();   // сохранение прохождения: выход в меню, закрытие игры, раз в 30 с
            player.AddComponent<BalanceLoader>();   // числа из таблицы ЛР4 (StreamingAssets/balance.csv)
            player.AddComponent<DebugOverlay>();    // отладочная панель для плейтеста, F1

            // Звуки шагов, прыжка, приземления и отдышки (Assets/Audio, синтезированы скриптом)
            var sounds = player.AddComponent<PlayerSounds>();
            sounds.steps = Enumerable.Range(0, 4).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/step_{i}.wav")).ToArray();
            sounds.jump = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/jump.wav");
            sounds.land = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/land.wav");
            sounds.breath = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/breath_loop.wav");

            // Точка «в руках»: справа снизу перед камерой
            var hand = new GameObject("Hand").transform;
            hand.SetParent(cam.transform, false);
            hand.localPosition = new Vector3(0.35f, -0.3f, 0.7f);
            var inventory = player.AddComponent<PlayerInventory>();
            inventory.handAnchor = hand;

            // Луч мини-фонарика: светит, пока фонарик в руке; достаёт и до тёмного слоя внутри шкафа спальни
            var beamGo = new GameObject("FlashlightBeam");
            beamGo.transform.SetParent(cam.transform, false);
            beamGo.transform.localPosition = new Vector3(0.25f, -0.2f, 0.3f);
            var beam = beamGo.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.spotAngle = 45f;
            beam.innerSpotAngle = 25f;
            beam.range = 45f;
            beam.intensity = 120f;
            beam.color = new Color(1f, 0.96f, 0.85f);
            beam.enabled = false;
            beam.GetUniversalAdditionalLightData().renderingLayers = DefaultRenderingLayer | DarkRenderingLayer;
            beamGo.AddComponent<FlashlightBeam>().inventory = inventory;
            player.AddComponent<RadialInventoryMenu>();
            player.AddComponent<TaskJournal>().paper = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Sprites/paper_grid.png");
            player.AddComponent<CraftingMenu>();
            player.AddComponent<AdminCheats>();
            player.AddComponent<PlayerInteractor>().viewCamera = camera;
        }

        // Меню паузы — тот же префаб, что в главном меню (Tools/HouseCreators/Build Menus), в режиме InGame
        static void AddPauseMenu()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/GameMenus.prefab");
            if (prefab == null)
            {
                Debug.LogWarning("[Workshop] Нет Assets/UI/GameMenus.prefab — сначала Tools/HouseCreators/Build Menus");
                return;
            }
            var menus = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            menus.GetComponent<MenuController>().mode = MenuMode.InGame;
        }

        // ================= Материалы =================

        static void CreateMaterials()
        {
            if (!AssetDatabase.IsValidFolder("Assets/WorkshopRoom")) AssetDatabase.CreateFolder("Assets", "WorkshopRoom");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/WorkshopRoom", "Materials");
            mats.Clear();
            var floorTex = AssetDatabase.LoadAssetAtPath<Material>("Assets/nappin/HouseInteriorPack/Materials/(Mat)Floor.mat")?.GetTexture("_BaseMap");

            Mat("FloorWood", floorTex ? new Color(0.85f, 0.72f, 0.58f) : new Color(0.55f, 0.38f, 0.24f), 0f, 0.35f, null, floorTex, new Vector2(10, 8));
            Mat("Wall", new Color(0.66f, 0.73f, 0.64f));
            Mat("Ceiling", new Color(0.95f, 0.95f, 0.93f));
            Mat("Trim", new Color(0.93f, 0.92f, 0.88f), 0f, 0.4f);
            Mat("AtticWood", new Color(0.5f, 0.38f, 0.26f), 0f, 0.2f);
            Mat("AtticBoards", floorTex ? new Color(0.6f, 0.5f, 0.42f) : new Color(0.42f, 0.33f, 0.24f), 0f, 0.1f, null, floorTex, new Vector2(10, 8));
            Mat("Insulation", new Color(0.95f, 0.6f, 0.65f), 0f, 0.05f);
            Mat("Copper", new Color(0.8f, 0.45f, 0.25f), 0.9f, 0.6f);
            Mat("Duct", new Color(0.72f, 0.74f, 0.76f), 0.8f, 0.5f);
            Mat("Dust", new Color(0.55f, 0.55f, 0.55f), 0f, 0f);
            Mat("WindowSky", new Color(0.6f, 0.8f, 1f), 0f, 0.9f, new Color(0.55f, 0.75f, 1f) * 1.4f);
            Mat("Curtain", new Color(0.75f, 0.3f, 0.25f), 0f, 0.1f);
            Mat("Jute", new Color(0.62f, 0.46f, 0.26f), 0f, 0.1f);
            Mat("Radiator", new Color(0.9f, 0.9f, 0.88f), 0.3f, 0.5f);
            Mat("DoorWood", new Color(0.45f, 0.3f, 0.2f), 0f, 0.35f);
            Mat("DoorWoodDark", new Color(0.38f, 0.25f, 0.16f), 0f, 0.35f);
            Mat("Brass", new Color(0.85f, 0.68f, 0.3f), 0.9f, 0.7f);
            Mat("WoodDark", new Color(0.33f, 0.22f, 0.14f), 0f, 0.35f);
            Mat("Wood", new Color(0.55f, 0.38f, 0.24f), 0f, 0.35f);
            Mat("WoodLight", new Color(0.72f, 0.56f, 0.38f), 0f, 0.35f);
            Mat("DeskWood", new Color(0.62f, 0.45f, 0.3f), 0f, 0.45f);
            Mat("ClockFace", new Color(0.97f, 0.96f, 0.9f), 0f, 0.6f);
            Mat("Ink", new Color(0.1f, 0.1f, 0.12f));
            Mat("Blueprint", new Color(0.12f, 0.3f, 0.6f));
            Mat("BlueprintLine", new Color(0.85f, 0.92f, 1f), 0f, 0.3f, new Color(0.4f, 0.5f, 0.7f) * 0.5f);
            Mat("Pegboard", new Color(0.78f, 0.66f, 0.48f));
            Mat("Metal", new Color(0.7f, 0.72f, 0.75f), 0.9f, 0.6f);
            Mat("MetalLight", new Color(0.82f, 0.83f, 0.85f), 0.85f, 0.55f);
            Mat("MetalDark", new Color(0.18f, 0.19f, 0.21f), 0.7f, 0.5f);
            Mat("BinMetal", new Color(0.55f, 0.58f, 0.6f), 0.8f, 0.45f);
            Mat("Rug", new Color(0.5f, 0.2f, 0.18f), 0f, 0.05f);
            Mat("Paper", new Color(0.96f, 0.95f, 0.9f), 0f, 0.2f);
            Mat("Cable", new Color(0.08f, 0.08f, 0.08f), 0f, 0.4f);
            Mat("Cardboard", new Color(0.72f, 0.55f, 0.35f), 0f, 0.15f);
            Mat("Tape", new Color(0.86f, 0.76f, 0.55f), 0f, 0.7f);
            Mat("Shoebox", new Color(0.9f, 0.45f, 0.15f), 0f, 0.25f);
            Mat("ShoeboxLid", new Color(0.95f, 0.95f, 0.95f), 0f, 0.25f);
            Mat("Suitcase", new Color(0.45f, 0.18f, 0.12f), 0.1f, 0.5f);
            Mat("HatBox", new Color(0.92f, 0.85f, 0.7f), 0f, 0.3f);
            Mat("Toolbox", new Color(0.78f, 0.12f, 0.1f), 0.5f, 0.55f);
            Mat("ToolboxLid", new Color(0.6f, 0.08f, 0.07f), 0.5f, 0.55f);
            Mat("Paint_Blue", new Color(0.15f, 0.4f, 0.85f), 0f, 0.6f);
            Mat("Paint_Green", new Color(0.2f, 0.65f, 0.3f), 0f, 0.6f);
            Mat("ChairFabric", new Color(0.15f, 0.2f, 0.32f), 0f, 0.15f);
            Mat("ChairPlastic", new Color(0.1f, 0.1f, 0.11f), 0.2f, 0.45f);
            Mat("Mug", new Color(0.95f, 0.85f, 0.3f), 0f, 0.7f);
            Mat("Glass", new Color(0.7f, 0.9f, 0.95f), 0.1f, 0.95f);
            Mat("PC", new Color(0.12f, 0.12f, 0.13f), 0.3f, 0.5f);
            Mat("Screen", new Color(0.1f, 0.2f, 0.35f), 0f, 0.9f, new Color(0.2f, 0.45f, 0.8f) * 1.2f);
            Mat("Plastic_Red", new Color(0.85f, 0.15f, 0.12f), 0f, 0.5f);
            Mat("Plastic_Blue", new Color(0.15f, 0.35f, 0.9f), 0f, 0.5f, new Color(0.1f, 0.3f, 0.9f) * 0.8f);
            Mat("Machine", new Color(0.62f, 0.65f, 0.7f), 0.85f, 0.6f);
            Mat("MachineDark", new Color(0.25f, 0.27f, 0.3f), 0.8f, 0.5f);
            Mat("MachineRingGlow", new Color(0.3f, 0.85f, 1f), 0.5f, 0.7f, new Color(0.2f, 0.8f, 1f) * 1.5f);
            Mat("Glow", new Color(0.2f, 0.8f, 1f), 0f, 0.8f, new Color(0.2f, 0.8f, 1f) * 3f);
            Mat("Button", new Color(0.9f, 0.1f, 0.08f), 0f, 0.7f, new Color(1f, 0.1f, 0.05f) * 1.5f);
            Mat("Interact", new Color(1f, 0.55f, 0.1f), 0.3f, 0.5f, new Color(1f, 0.5f, 0.1f) * 0.6f);
            Mat("Pickup", new Color(1f, 0.85f, 0.15f), 0f, 0.5f, new Color(1f, 0.8f, 0.1f) * 0.8f);
            Mat("BatteryBody", new Color(0.1f, 0.1f, 0.11f), 0.4f, 0.6f);
            Mat("Eraser", new Color(0.95f, 0.55f, 0.6f), 0f, 0.2f);
            Mat("PaperGrid", Color.white, 0f, 0.15f, null, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/Sprites/paper_grid.png"));
            Mat("Workbench", Color.white, 0f, 0.2f, null, PixelTexture("Assets/WorkshopRoom/Textures/workbench.png"));
            Mat("BatteryCopper", new Color(0.85f, 0.5f, 0.2f), 0.9f, 0.65f, new Color(0.9f, 0.5f, 0.15f) * 0.4f);
            Mat("LampGlow", Color.white, 0f, 0.5f, new Color(1f, 0.95f, 0.85f) * 2.5f);
            Mat("TubeGlow", Color.white, 0f, 0.5f, new Color(1f, 0.97f, 0.9f) * 1.6f);
            Mat("Book_Red", new Color(0.65f, 0.15f, 0.12f));
            Mat("Book_Blue", new Color(0.15f, 0.28f, 0.55f));
            Mat("Book_Green", new Color(0.18f, 0.45f, 0.25f));
            Mat("Book_Beige", new Color(0.85f, 0.78f, 0.6f));
            Mat("Book_Brown", new Color(0.42f, 0.27f, 0.16f));
            Mat("Book_Orange", new Color(0.9f, 0.5f, 0.15f));
            Mat("CapsuleGlass", new Color(0.65f, 0.9f, 1f, 0.22f), 0.1f, 0.95f, transparent: true);
            Mat("DiffuserGlass", new Color(0.92f, 0.95f, 1f, 0.35f), 0f, 0.85f, transparent: true);
            // Только лицевые грани: изнутри светильника не видно нижней грани, которую засвечивает лампа комнаты
            mats["DiffuserGlass"].SetFloat("_Cull", (float)CullMode.Back);
            Mat("LampInner", new Color(0.55f, 0.56f, 0.58f), 0f, 0.15f);
            CorridorMaterials();
            AssetDatabase.SaveAssets();
        }

        // Пиксельная текстура: без сглаживания и mip-карт, чтобы пиксели оставались чёткими квадратами
        static Texture2D PixelTexture(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer != null && importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Mat(string name, Color color, float metallic = 0f, float smoothness = 0.3f, Color? emission = null,
            Texture tex = null, Vector2? tiling = null, bool transparent = false)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.SetFloat("_Cull", 0f); // стекло видно с обеих сторон
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            mats[name] = m;
        }
    }
}
