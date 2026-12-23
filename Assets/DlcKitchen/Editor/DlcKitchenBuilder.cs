using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HouseCreators.Dlc.EditorTools
{
    // Генератор DLC-локации «Кухня» (первый этап — гостиная).
    // Живёт отдельно от базового генератора: всё, что связано с DLC, лежит в Assets/DlcKitchen.
    // Строит префаб Assets/DlcKitchen/Kitchen.prefab в локальных координатах якоря DLC_Anchor:
    // пол на y=0, +X — вглубь от лестницы, комната x -47.25..+47.25, z -45..+45, потолок 70.
    public static class DlcKitchenBuilder
    {
        const string DlcDir = "Assets/DlcKitchen";
        const string MatDir = "Assets/DlcKitchen/Materials";
        public const string PrefabPath = "Assets/DlcKitchen/Kitchen.prefab";
        const string TrackTexturePath = "Assets/DlcKitchen/Textures/racetrack.png";
        const string PaintingTexturePath = "Assets/DlcKitchen/Textures/painting.png";
        const string TileTexturePath = "Assets/DlcKitchen/Textures/kitchen_tile.png";

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        [MenuItem("Tools/HouseCreators/DLC: Build Kitchen Prefab")]
        public static void BuildPrefab()
        {
            EnsureFolder(DlcDir);
            EnsureFolder(MatDir);
            AssetDatabase.Refresh();
            CreateMaterials();

            var scene = EditorSceneManager.NewPreviewScene();
            var root = new GameObject("Kitchen");
            root.AddComponent<DlcKitchenRuntime>();
            SceneManager.MoveGameObjectToScene(root, scene);
            try
            {
                BuildLivingRoom(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log("[DLC] Префаб готов: " + PrefabPath);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/HouseCreators/DLC: Build Kitchen Prefab + Bundle")]
        public static void BuildPrefabAndBundle()
        {
            BuildPrefab();
            HouseCreators.EditorTools.DlcBundleBuilder.Build();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        // ---------- материалы DLC ----------

        static void CreateMaterials()
        {
            mats.Clear();
            var trackTex = LoadTextureClamped(TrackTexturePath);
            var paintingTex = LoadTextureClamped(PaintingTexturePath);
            var tileTex = LoadTextureClamped(TileTexturePath);
            Mat("DlcWall", new Color(0.78f, 0.72f, 0.62f), 0f, 0.12f);
            Mat("DlcTrim", new Color(0.92f, 0.90f, 0.86f), 0f, 0.35f);
            Mat("DlcDoorWood", new Color(0.55f, 0.36f, 0.22f), 0f, 0.35f);
            Mat("DlcDoorDark", new Color(0.32f, 0.20f, 0.13f), 0f, 0.30f);
            Mat("DlcBrass", new Color(0.85f, 0.68f, 0.32f), 0.9f, 0.7f);
            Mat("DlcSteel", new Color(0.35f, 0.37f, 0.40f), 0.8f, 0.5f);
            Mat("DlcCarRed", new Color(0.78f, 0.12f, 0.10f), 0.1f, 0.65f);
            Mat("DlcCarDark", new Color(0.08f, 0.08f, 0.09f), 0.2f, 0.5f);
            Mat("DlcLeather", new Color(0.22f, 0.12f, 0.10f), 0f, 0.35f);
            Mat("DlcTyre", new Color(0.05f, 0.05f, 0.055f), 0f, 0.2f);
            Mat("DlcSofa", new Color(0.25f, 0.32f, 0.45f), 0f, 0.15f);
            Mat("DlcSofaCushion", new Color(0.31f, 0.39f, 0.53f), 0f, 0.15f);
            Mat("DlcWoodLight", new Color(0.62f, 0.45f, 0.28f), 0f, 0.3f);
            Mat("DlcWoodDark", new Color(0.24f, 0.15f, 0.09f), 0f, 0.25f);
            Mat("DlcCarpet", Color.white, 0f, 0.05f, null, trackTex);
            Mat("DlcPainting", Color.white, 0f, 0.25f, null, paintingTex);
            Mat("DlcTile", Color.white, 0f, 0.25f, null, tileTex);
            Mat("DlcMirror", new Color(0.72f, 0.82f, 0.88f), 0.85f, 0.9f);
            Mat("DlcPot", new Color(0.45f, 0.46f, 0.48f), 0.85f, 0.55f);
            Mat("DlcSoup", new Color(0.42f, 0.28f, 0.12f), 0f, 0.25f);
            Mat("DlcClockFace", new Color(0.96f, 0.95f, 0.90f), 0f, 0.35f);
            Mat("DlcTerracotta", new Color(0.58f, 0.28f, 0.16f), 0f, 0.15f);
            Mat("DlcLeaf", new Color(0.16f, 0.42f, 0.20f), 0f, 0.2f);
            Mat("DlcPillow", new Color(0.76f, 0.45f, 0.28f), 0f, 0.15f);
            Mat("DlcShade", new Color(0.93f, 0.86f, 0.68f), 0f, 0.2f);
            Mat("DlcScreen", new Color(0.04f, 0.06f, 0.10f), 0f, 0.8f, new Color(0.10f, 0.25f, 0.5f) * 1.2f);
            Mat("DlcLampGlow", Color.white, 0f, 0.5f, new Color(1f, 0.9f, 0.7f) * 2.2f);
            MatSteam();
            AssetDatabase.SaveAssets();
        }

        static Texture2D LoadTextureClamped(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void Mat(string name, Color color, float metallic = 0f, float smoothness = 0.3f,
            Color? emission = null, Texture tex = null)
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
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            mats[name] = m;
        }

        // Полупрозрачный белый материал для струй пара (URP Lit, Transparent)
        static void MatSteam()
        {
            string path = $"{MatDir}/DlcSteamVis.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", new Color(0.95f, 0.97f, 1f, 0.22f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.1f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            mats["DlcSteamVis"] = m;
        }

        // ---------- примитивы ----------

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static GameObject Box(Transform parent, string name, Vector3 min, Vector3 max, string material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (min + max) * 0.5f;
            go.transform.localScale = max - min;
            go.GetComponent<Renderer>().sharedMaterial = mats[material];
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Cyl(Transform parent, string name, Vector3 center, float radius, float height,
            string material, Vector3 euler = default, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mats[material];
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Sphere(Transform parent, string name, Vector3 center, float radius, string material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = Vector3.one * (radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mats[material];
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static Light PointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        // ---------- гостиная (длина 150, глубина 250, высота 60 — чуть выше двери) ----------
        // Локальные координаты якоря DLC_Anchor: пол y=0, гостиная x -75..+75, z -125..+125,
        // стена с дверью на кухню x +75..+76.5, кухня за ней (x +76.5..+256.5), потолок 60.

        static void BuildLivingRoom(Transform root)
        {
            // Наличник и приоткрытая дверь на кухню в проёме стены x=+75 (проём z -13.75..+13.75, высота 50.6)
            var kitchenDoor = Group(root, "KitchenDoor");
            Box(kitchenDoor, "Frame_S", V(74.75f, 0f, -14.75f), V(75.05f, 52.2f, -13.45f), "DlcTrim", false);
            Box(kitchenDoor, "Frame_N", V(74.75f, 0f, 13.45f), V(75.05f, 52.2f, 14.75f), "DlcTrim", false);
            Box(kitchenDoor, "Frame_Top", V(74.75f, 50.6f, -14.75f), V(75.05f, 52.2f, 14.75f), "DlcTrim", false);
            var kp = Group(kitchenDoor, "KitchenDoorPivot");
            kp.localPosition = V(75.75f, 0f, 13.5f);
            kp.localRotation = Quaternion.Euler(0f, -78f, 0f);
            Box(kp, "KitchenDoorLeaf", V(-0.35f, 0.15f, -27f), V(0.35f, 49.7f, 0f), "DlcDoorWood");
            Cyl(kp, "KitchenDoorHandle_L", V(-0.75f, 23f, -24f), 0.35f, 0.35f, "DlcBrass", V(0f, 0f, 90f), false);
            Cyl(kp, "KitchenDoorHandle_R", V(0.75f, 23f, -24f), 0.35f, 0.35f, "DlcBrass", V(0f, 0f, 90f), false);

            // Две закрытые двери в гостиной: назначение не подписываем, просто «Дверь / Заперто»
            BuildLockedDoor(root, "Door_Closed_North", new Vector3(-48f, 0f, 123.7f), true, "DlcDoorWood");
            BuildLockedDoor(root, "Door_Closed_South", new Vector3(-48f, 0f, -123.7f), false, "DlcDoorDark");

            // Ковёр с кривой замкнутой трассой 100×160 по центру гостиной (тонкий, без коллайдера)
            var decor = Group(root, "LivingRoom");
            Box(decor, "Carpet_Track", V(-50f, 0.01f, -80f), V(50f, 0.07f, 80f), "DlcCarpet", false);

            BuildCar(decor);
            BuildSofaAndTv(decor);
            BuildPaintingAndClock(decor);
            BuildInterior(decor);
            BuildLivingExtra(decor);
            BuildStairRamp(root);
            BuildKitchen(root);

            // Свет в гостиной: базовая лампа в центре + две свои лампы под потолком (потолок 60)
            var warm = new Color(1f, 0.90f, 0.72f);
            PointLight(root, "Light_Living_W", V(-42f, 46f, -30f), warm, 150f, 1500f);
            PointLight(root, "Light_Living_E", V(42f, 46f, 30f), warm, 140f, 1500f);
            Sphere(root, "CeilingLamp_Living_Center", V(0f, 56.5f, 0f), 2.6f, "DlcLampGlow", false);
            Sphere(root, "CeilingLamp_Living_W", V(-42f, 56.5f, -30f), 2.6f, "DlcLampGlow", false);
            Sphere(root, "CeilingLamp_Living_E", V(42f, 56.5f, 30f), 2.6f, "DlcLampGlow", false);
        }

        // Наклонная деревянная дека с двумя колеями по лестнице: от пола гостиной (низ) на второй этаж (верх).
        // Локальные координаты якоря (300.5, -71, 175): верх площадки (world x=112) -> x -188.5, y 71;
        // низ лестницы (world x=224) -> x -76.5, y 0.
        static void BuildStairRamp(Transform root)
        {
            Vector3 bot = new Vector3(-76.5f, 0f, 0f);
            Vector3 top = new Vector3(-188.5f, 71f, 0f);
            Vector3 mid = (bot + top) * 0.5f;
            float dx = top.x - bot.x, dy = top.y - bot.y;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;   // локальная +X — вверх по лестнице
            var ramp = Group(root, "StairRamp");
            ramp.localPosition = mid;   // по центру лестницы, чтобы машинка могла подняться
            ramp.localRotation = Quaternion.Euler(0f, 0f, angle);
            float L = len + 2f;
            Box(ramp, "Deck", V(-L * 0.5f, -1.0f, -5.5f), V(L * 0.5f, 0f, 5.5f), "DlcWoodLight");
            // колеи для колёс машинки (тёмные полосы на деке)
            Box(ramp, "Rut_L", V(-L * 0.5f + 1f, 0f, -2.2f), V(L * 0.5f - 1f, 0.10f, -0.8f), "DlcWoodDark", false);
            Box(ramp, "Rut_R", V(-L * 0.5f + 1f, 0f, 0.8f), V(L * 0.5f - 1f, 0.10f, 2.2f), "DlcWoodDark", false);
            // бортики по краям, чтобы колёса не соскакивали
            Box(ramp, "Rail_L", V(-L * 0.5f, 0f, -6.1f), V(L * 0.5f, 1.4f, -5.0f), "DlcDoorWood");
            Box(ramp, "Rail_R", V(-L * 0.5f, 0f, 5.0f), V(L * 0.5f, 1.4f, 6.1f), "DlcDoorWood");
            // поперечные планки для вида
            for (int i = 0; i < 9; i++)
            {
                float x = -L * 0.5f + 3f + i * (L - 6f) / 8f;
                Box(ramp, "Plank_" + i, V(x - 0.35f, 0f, -5.0f), V(x + 0.35f, 0.12f, 5.0f), "DlcWoodLight", false);
            }
        }

        static void BuildLockedDoor(Transform parent, string name, Vector3 center, bool northWall, string material)
        {
            var door = Group(parent, name);
            door.localPosition = center;
            // Локальные координаты двери: +Z — от стены в комнату (для северной стены это -Z мира,
            // поэтому разворачиваем группу, чтобы лицевая сторона всегда смотрела в комнату)
            if (!northWall) door.localRotation = Quaternion.Euler(0f, 180f, 0f);

            // Рамка: стойки и перекладина (z от -0.1 до 1.3 от стены)
            Box(door, "Frame_L", V(-15.6f, 0f, -0.1f), V(-14.2f, 52.2f, 1.3f), "DlcTrim", false);
            Box(door, "Frame_R", V(14.2f, 0f, -0.1f), V(15.6f, 52.2f, 1.3f), "DlcTrim", false);
            Box(door, "Frame_Top", V(-15.6f, 50.6f, -0.1f), V(15.6f, 52.2f, 1.3f), "DlcTrim", false);

            // Полотно (с коллайдером) — на него вешаем плашку LockedPassage
            var leaf = Box(door, "Leaf", V(-13.8f, 0.15f, 0.1f), V(13.8f, 50.2f, 0.9f), material);
            var sign = leaf.AddComponent<LockedPassage>();
            sign.displayName = "Дверь";
            sign.status = "Заперто";
            // Ручка
            Cyl(door, "Handle", V(10.5f, 23f, 1.05f), 0.5f, 0.4f, "DlcBrass", V(90f, 0f, 0f), false);
            Box(door, "HandleLever", V(10.2f, 22.3f, 1.05f), V(12.4f, 22.9f, 1.45f), "DlcBrass", false);
        }

        static void BuildCar(Transform parent)
        {
            var car = Group(parent, "Car");
            // Машинка по пропорциям как обычная машина для обычного человека: ~4.6 ед. длиной
            // при росте игрока 1.8 ед. (старая модель 12 ед. уменьшена в 0.38 раза).
            car.localPosition = V(0f, 0.08f, -66f);
            car.localRotation = Quaternion.Euler(0f, 180f, 0f);   // нос в ту же сторону, куда указывают стрелки трассы
            car.localScale = Vector3.one * 0.38f;
            var carScript = car.gameObject.AddComponent<DlcCar>();

            // Колёса (ось цилиндра вдоль Z)
            Cyl(car, "Wheel_FL", V(3.8f, 1.6f, -3.3f), 1.6f, 0.9f, "DlcTyre", V(90f, 0f, 0f), true);
            Cyl(car, "Wheel_FR", V(3.8f, 1.6f, 3.3f), 1.6f, 0.9f, "DlcTyre", V(90f, 0f, 0f), true);
            Cyl(car, "Wheel_RL", V(-3.8f, 1.6f, -3.3f), 1.6f, 0.9f, "DlcTyre", V(90f, 0f, 0f), true);
            Cyl(car, "Wheel_RR", V(-3.8f, 1.6f, 3.3f), 1.6f, 0.9f, "DlcTyre", V(90f, 0f, 0f), true);

            // Кузов и кабина (открытая сверху, чтобы игрок видел руль и сиденье)
            Box(car, "Body", V(-5.5f, 2.1f, -3.0f), V(5.5f, 4.0f, 3.0f), "DlcCarRed");
            Box(car, "Hood", V(2.7f, 4.0f, -2.75f), V(5.4f, 4.25f, 2.75f), "DlcCarRed");
            Box(car, "Nose", V(5.5f, 2.3f, -2.6f), V(6.2f, 3.4f, 2.6f), "DlcCarRed");
            Box(car, "RearSpoiler", V(-6.0f, 4.0f, -2.8f), V(-5.3f, 4.45f, 2.8f), "DlcCarDark");
            Box(car, "Side_L", V(-2.8f, 4.0f, -3.05f), V(2.7f, 4.85f, -2.75f), "DlcCarRed");
            Box(car, "Side_R", V(-2.8f, 4.0f, 2.75f), V(2.7f, 4.85f, 3.05f), "DlcCarRed");
            Box(car, "Dashboard", V(2.15f, 4.0f, -2.75f), V(2.7f, 4.85f, 2.75f), "DlcCarDark");

            // Кресло водителя (это же и интерактивная точка «Сесть в машинку»)
            var seat = Box(car, "Seat", V(-1.2f, 3.95f, -1.55f), V(0.7f, 4.45f, 1.55f), "DlcLeather");
            var seatComp = seat.AddComponent<DlcCarSeat>();
            seatComp.displayName = "Кресло водителя";
            seatComp.car = carScript;
            Box(car, "SeatBack", V(-1.9f, 4.1f, -1.6f), V(-1.2f, 6.0f, 1.6f), "DlcLeather");

            // Руль: обод из сегментов, ступица и три спицы (перед панелью, чтобы его было видно из кресла)
            var steering = Group(car, "SteeringWheel");
            steering.localPosition = V(1.95f, 5.15f, 0f);
            const int ringSegs = 16;
            const float ringR = 0.95f;
            for (int i = 0; i < ringSegs; i++)
            {
                float a = i * 360f / ringSegs;
                float rad = a * Mathf.Deg2Rad;
                var seg = Box(steering, "Ring_" + i, V(-0.09f, -0.07f, -0.21f), V(0.09f, 0.07f, 0.21f), "DlcCarDark", false);
                seg.transform.localPosition = new Vector3(0f, Mathf.Sin(rad) * ringR, Mathf.Cos(rad) * ringR);
                seg.transform.localRotation = Quaternion.Euler(-(a + 90f), 0f, 0f);
            }
            Cyl(steering, "Hub", Vector3.zero, 0.26f, 0.28f, "DlcSteel", V(0f, 0f, 90f), false);
            for (int k = 0; k < 3; k++)
            {
                float a = k * 120f;
                float rad = a * Mathf.Deg2Rad;
                var spoke = Box(steering, "Spoke_" + k, V(-0.07f, -0.06f, -0.78f), V(0.07f, 0.06f, 0f), "DlcSteel", false);
                spoke.transform.localPosition = new Vector3(0f, Mathf.Sin(rad) * 0.40f, Mathf.Cos(rad) * 0.40f);
                spoke.transform.localRotation = Quaternion.Euler(-a, 0f, 0f);
            }
            Cyl(car, "SteeringColumn", V(2.20f, 4.95f, 0f), 0.15f, 0.9f, "DlcSteel", V(0f, 0f, 90f), false);

            // Замочная скважина на панели (интерактивная; коллайдер чуть больше для луча)
            var keyhole = new GameObject("CarKeyhole");
            keyhole.transform.SetParent(car, false);
            keyhole.transform.localPosition = V(2.08f, 4.60f, 1.45f);
            var kc = keyhole.AddComponent<BoxCollider>();
            kc.size = new Vector3(1.5f, 1.8f, 1.8f);
            var kh = keyhole.AddComponent<DlcCarKeyhole>();
            kh.car = carScript;
            kh.displayName = "Замочная скважина";
            Cyl(keyhole.transform, "KeyholeRing", Vector3.zero, 0.28f, 0.14f, "DlcBrass", V(0f, 0f, 90f), false);
            Cyl(keyhole.transform, "KeyholeCenter", V(-0.05f, 0f, 0f), 0.12f, 0.18f, "DlcCarDark", V(0f, 0f, 90f), false);
            var keyVisual = Box(keyhole.transform, "KeyVisual", V(-0.9f, -0.10f, -0.10f), V(0.05f, 0.10f, 0.10f), "DlcBrass", false);
            keyVisual.SetActive(false);

            // Точки посадки/выхода
            var seatPoint = new GameObject("SeatPoint").transform;
            seatPoint.SetParent(car, false);
            seatPoint.localPosition = V(-0.25f, 3.55f, 0f);
            var exitPoint = new GameObject("ExitPoint").transform;
            exitPoint.SetParent(car, false);
            exitPoint.localPosition = V(-0.5f, 0.05f, -5.2f);

            carScript.seatPoint = seatPoint;
            carScript.exitPoint = exitPoint;
            carScript.steeringWheel = steering;
            carScript.keyVisual = keyVisual;
            carScript.keyItemId = "dlc_key";
        }

        static void BuildSofaAndTv(Transform parent)
        {
            // Увеличенный диван у южной стены (~3.4 × 1.04 м, высота 1.08 м)
            var sofa = Group(parent, "Sofa");
            sofa.localPosition = V(20f, 0f, 0f);
            Box(sofa, "Base", V(-38f, 0f, -125f), V(38f, 11f, -99f), "DlcSofa");
            Box(sofa, "Seat_L", V(-37f, 11f, -122f), V(-0.8f, 14.5f, -100.5f), "DlcSofaCushion");
            Box(sofa, "Seat_R", V(0.8f, 11f, -122f), V(37f, 14.5f, -100.5f), "DlcSofaCushion");
            Box(sofa, "Back", V(-38f, 11f, -125f), V(38f, 27f, -118f), "DlcSofa");
            Box(sofa, "Arm_L", V(-43f, 0f, -125f), V(-38f, 19f, -99f), "DlcSofa");
            Box(sofa, "Arm_R", V(38f, 0f, -125f), V(43f, 19f, -99f), "DlcSofa");
            Box(sofa, "Pillow_L", V(-26f, 15f, -119f), V(-16f, 25f, -117.4f), "DlcPillow");
            Box(sofa, "Pillow_R", V(14f, 15f, -119f), V(24f, 25f, -117.4f), "DlcPillow");

            // Нормальный телевизор на тумбе у северной стены (экран ~2.0 × 1.2 м)
            var tv = Group(parent, "TV");
            tv.localPosition = V(10f, 0f, 0f);
            Box(tv, "Stand", V(-36f, 0f, 108f), V(36f, 13f, 124f), "DlcWoodLight");
            Box(tv, "Stand_Door_L", V(-35f, 1f, 107.7f), V(-0.6f, 12f, 108.02f), "DlcWoodDark", false);
            Box(tv, "Stand_Door_R", V(0.6f, 1f, 107.7f), V(35f, 12f, 108.02f), "DlcWoodDark", false);
            Box(tv, "TV_Neck", V(-5f, 13f, 115f), V(5f, 15f, 119f), "DlcCarDark", false);
            Box(tv, "TV_Body", V(-25f, 15f, 115f), V(25f, 45f, 117.5f), "DlcCarDark");
            Box(tv, "TV_Screen", V(-23f, 17f, 114.85f), V(23f, 43f, 115.05f), "DlcScreen", false);
        }

        static void BuildPaintingAndClock(Transform parent)
        {
            // Картина над диваном на южной стене (смотрит в комнату, +Z)
            var picture = Group(parent, "Painting");
            picture.localPosition = V(20f, 0f, 0f);
            // под потолком 60: картина ниже, над спинкой дивана (27)
            Box(picture, "Frame_Top", V(-21f, 55f, -125f), V(21f, 58f, -122.5f), "DlcWoodLight", false);
            Box(picture, "Frame_Bottom", V(-21f, 31f, -125f), V(21f, 34f, -122.5f), "DlcWoodLight", false);
            Box(picture, "Frame_Left", V(-21f, 34f, -125f), V(-18f, 55f, -122.5f), "DlcWoodLight", false);
            Box(picture, "Frame_Right", V(18f, 34f, -125f), V(21f, 55f, -122.5f), "DlcWoodLight", false);
            Box(picture, "Canvas", V(-18f, 34f, -124.9f), V(18f, 55f, -123f), "DlcPainting", false);

            // Часы на северной стене справа от телевизора (смотрят в комнату, -Z)
            var clock = Group(parent, "Clock");
            Cyl(clock, "Rim", V(60f, 48f, 124.8f), 6.0f, 1.2f, "DlcCarDark", V(90f, 0f, 0f), false);
            Cyl(clock, "Face", V(60f, 48f, 123.9f), 5.0f, 0.5f, "DlcClockFace", V(90f, 0f, 0f), false);
            Box(clock, "Hand_Minute", V(59.7f, 48f, 123.49f), V(60.3f, 51.8f, 123.61f), "DlcCarDark", false);
            Box(clock, "Hand_Hour", V(60f, 47.7f, 123.49f), V(62.5f, 48.3f, 123.61f), "DlcCarDark", false);
            Cyl(clock, "Hub", V(60f, 48f, 123.55f), 0.8f, 0.22f, "DlcBrass", V(90f, 0f, 0f), false);
        }

        static void BuildInterior(Transform parent)
        {
            // Шкаф у восточной стены справа от кухонной двери (2.5 × 0.68 × 2.2 м)
            var wardrobe = Group(parent, "Wardrobe");
            Box(wardrobe, "Body", V(58f, 0f, 30f), V(75f, 52f, 92f), "DlcWoodLight");
            Box(wardrobe, "Cornice", V(57f, 52f, 28.5f), V(75f, 56f, 93.5f), "DlcWoodDark");
            Box(wardrobe, "Plinth", V(57.4f, 0f, 30f), V(58f, 4f, 92f), "DlcWoodDark", false);
            Box(wardrobe, "Door_L", V(57.4f, 4f, 31.5f), V(58f, 51f, 60.2f), "DlcDoorWood");
            Box(wardrobe, "Door_R", V(57.4f, 4f, 61.8f), V(58f, 51f, 90.5f), "DlcDoorWood");
            Cyl(wardrobe, "Handle_L", V(57.0f, 27f, 58.5f), 0.7f, 6f, "DlcBrass", V(0f, 0f, 0f), false);
            Cyl(wardrobe, "Handle_R", V(57.0f, 27f, 63.5f), 0.7f, 6f, "DlcBrass", V(0f, 0f, 0f), false);

            // Журнальный столик перед диваном (1.9 × 0.56 × 0.46 м)
            var table = Group(parent, "CoffeeTable");
            table.localPosition = V(20f, 0f, 0f);
            Box(table, "Top", V(-24f, 10f, -96f), V(24f, 11.5f, -82f), "DlcWoodLight");
            Box(table, "Shelf", V(-20f, 4f, -93f), V(20f, 5f, -85f), "DlcWoodDark");
            Box(table, "Leg_FL", V(-22f, 0f, -94f), V(-19f, 10f, -91f), "DlcWoodDark");
            Box(table, "Leg_FR", V(19f, 0f, -94f), V(22f, 10f, -91f), "DlcWoodDark");
            Box(table, "Leg_BL", V(-22f, 0f, -87f), V(-19f, 10f, -84f), "DlcWoodDark");
            Box(table, "Leg_BR", V(19f, 0f, -87f), V(22f, 10f, -84f), "DlcWoodDark");

            // Растение в горшке в юго-западном углу
            var plant = Group(parent, "Plant");
            Cyl(plant, "Pot", V(-64f, 4f, -108f), 5f, 8f, "DlcTerracotta", V(0f, 0f, 0f), true);
            Cyl(plant, "Soil", V(-64f, 8.1f, -108f), 4.5f, 0.4f, "DlcWoodDark", V(0f, 0f, 0f), true);
            Cyl(plant, "Trunk", V(-64f, 15f, -108f), 1.0f, 14f, "DlcWoodDark", V(0f, 0f, 0f), true);
            Sphere(plant, "Leaves_1", V(-64f, 25f, -108f), 6f, "DlcLeaf", true);
            Sphere(plant, "Leaves_2", V(-59f, 29f, -105f), 5f, "DlcLeaf", true);
            Sphere(plant, "Leaves_3", V(-69f, 28f, -111f), 5f, "DlcLeaf", true);
            Sphere(plant, "Leaves_4", V(-64f, 33f, -108f), 4.5f, "DlcLeaf", true);

            // Торшер у дивана
            var lamp = Group(parent, "FloorLamp");
            Cyl(lamp, "Base", V(67f, 0.8f, -92f), 4.2f, 1.6f, "DlcCarDark", V(0f, 0f, 0f), true);
            Cyl(lamp, "Pole", V(67f, 21f, -92f), 0.6f, 40f, "DlcSteel", V(0f, 0f, 0f), true);
            Cyl(lamp, "Shade", V(67f, 44f, -92f), 7.5f, 9f, "DlcShade", V(0f, 0f, 0f), true);
            Sphere(lamp, "Bulb", V(67f, 42f, -92f), 2.2f, "DlcLampGlow", false);
            PointLight(parent, "Light_FloorLamp", V(67f, 42f, -92f), new Color(1f, 0.88f, 0.66f), 80f, 800f);
        }

        // Дополнительный интерьер гостиной: консоль с лампами и книгами, зеркало, полки с книгами
        static void BuildLivingExtra(Transform parent)
        {
            // Консоль у восточной стены (южнее кухонной двери)
            var console = Group(parent, "Console");
            Box(console, "Body", V(60f, 0f, -75f), V(75f, 12f, -25f), "DlcWoodLight");
            Box(console, "Top", V(59f, 12f, -76f), V(75f, 13f, -24f), "DlcWoodDark");
            for (int i = 0; i < 3; i++)
            {
                float z0 = -74f + i * 16.5f, z1 = z0 + 15.5f;
                Box(console, "Door_" + i, V(59.65f, 1.5f, z0), V(60f, 10.5f, z1), "DlcTrim", false);
                Box(console, "Handle_" + i, V(59.35f, 6.2f, z0 + 6.6f), V(59.65f, 6.8f, z0 + 8.4f), "DlcBrass", false);
            }
            BuildTableLamp(console, "TableLamp_1", V(66f, 13f, -64f), 45f, 500f);
            BuildTableLamp(console, "TableLamp_2", V(66f, 13f, -36f), 45f, 500f);
            // Стопка книг на консоли
            Box(console, "Book_1", V(64f, 13f, -52f), V(72f, 14.4f, -46f), "DlcCarRed");
            Box(console, "Book_2", V(64.8f, 14.4f, -51.2f), V(71.2f, 15.5f, -46.8f), "DlcSofa");
            Box(console, "Book_3", V(65.5f, 15.5f, -50.4f), V(70.5f, 16.4f, -47.6f), "DlcPillow");
            // Ваза с цветами
            Cyl(console, "Vase", V(68f, 17f, -40f), 2.4f, 8f, "DlcDoorDark", V(0f, 0f, 0f), true);
            Cyl(console, "FlowerStem_1", V(67.5f, 24f, -40.5f), 0.3f, 7f, "DlcLeaf", V(0f, 0f, 0f), false);
            Cyl(console, "FlowerStem_2", V(68.8f, 24f, -39.6f), 0.3f, 7f, "DlcLeaf", V(0f, 0f, 0f), false);
            Sphere(console, "Flower_1", V(67.3f, 28f, -40.6f), 1.3f, "DlcCarRed", false);
            Sphere(console, "Flower_2", V(69f, 28f, -39.4f), 1.3f, "DlcPillow", false);
            Sphere(console, "Flower_3", V(68.2f, 29f, -40f), 1.2f, "DlcLeaf", false);

            // Зеркало над консолью на восточной стене
            var mirror = Group(parent, "Mirror");
            Box(mirror, "Frame_Top", V(74.2f, 54f, -72f), V(75f, 57f, -24f), "DlcWoodLight", false);
            Box(mirror, "Frame_Bottom", V(74.2f, 31f, -72f), V(75f, 34f, -24f), "DlcWoodLight", false);
            Box(mirror, "Frame_Left", V(74.2f, 34f, -72f), V(75f, 54f, -69f), "DlcWoodLight", false);
            Box(mirror, "Frame_Right", V(74.2f, 34f, -27f), V(75f, 54f, -24f), "DlcWoodLight", false);
            Box(mirror, "Glass", V(74.4f, 34f, -69f), V(74.9f, 54f, -27f), "DlcMirror", false);

            // Полки с книгами на западной стене (севернее входа)
            var shelves = Group(parent, "WallShelves");
            string[] bookMats = { "DlcCarRed", "DlcSofa", "DlcLeaf", "DlcPillow", "DlcDoorWood", "DlcSofaCushion" };
            for (int s = 0; s < 2; s++)
            {
                float top = s == 0 ? 30f : 42f;
                Box(shelves, "Shelf_" + s, V(-75f, top - 1.5f, 22f), V(-68f, top, 62f), "DlcWoodLight");
                Box(shelves, "Shelf_" + s + "_Br1", V(-70f, top - 4f, 24f), V(-69f, top - 1.5f, 26f), "DlcWoodDark", false);
                Box(shelves, "Shelf_" + s + "_Br2", V(-70f, top - 4f, 58f), V(-69f, top - 1.5f, 60f), "DlcWoodDark", false);
                float z = 26f;
                int b = 0;
                while (z < 58f)
                {
                    float w = 1.4f + (b % 3) * 0.35f;
                    float h = 5.5f + (b % 4) * 0.8f;
                    Box(shelves, $"Book_{s}_{b}", V(-74.2f, top, z), V(-70.2f, top + h, z + w), bookMats[(b + s) % bookMats.Length]);
                    z += w + 0.45f;
                    b++;
                }
            }
            // Небольшое растение и фоторамка на полках
            Cyl(shelves, "Pot", V(-71.5f, 32f, 53f), 2.2f, 4f, "DlcTerracotta", V(0f, 0f, 0f), true);
            Sphere(shelves, "Leaves", V(-71.5f, 36f, 53f), 3f, "DlcLeaf", true);
            Box(shelves, "PhotoFrame", V(-74.2f, 42f, 36f), V(-70.8f, 47f, 42f), "DlcWoodDark");
            Box(shelves, "Photo", V(-70.8f, 43f, 37.2f), V(-70.55f, 46f, 40.8f), "DlcTrim", false);
        }

        static void BuildTableLamp(Transform parent, string name, Vector3 basePos, float intensity, float range)
        {
            var lamp = Group(parent, name);
            Cyl(lamp, "Base", basePos + V(0f, 1.5f, 0f), 2.4f, 3f, "DlcBrass", V(0f, 0f, 0f), false);
            Cyl(lamp, "Stem", basePos + V(0f, 6.5f, 0f), 0.6f, 7f, "DlcBrass", V(0f, 0f, 0f), false);
            Cyl(lamp, "Shade", basePos + V(0f, 12.5f, 0f), 4.5f, 5f, "DlcShade", V(0f, 0f, 0f), false);
            Sphere(lamp, "Bulb", basePos + V(0f, 11.5f, 0f), 1.5f, "DlcLampGlow", false);
            PointLight(lamp, "Light", basePos + V(0f, 11.5f, 0f), new Color(1f, 0.88f, 0.66f), intensity, range);
        }

        // ---------- кухня (обычная комната 150 × 125 × 60) ----------
        // Локальные координаты якоря: кухня x +76.5…+226.5, z -62.5…+62.5, потолок 60.
        // Паркур: ящики-ступени → столешница у северной стены → три кастрюли с паром →
        // полки над плитами → шкафчик с ключом от машинки; над третьей кастрюлей смертельная вытяжка.

        static void BuildKitchen(Transform root)
        {
            var heat = root.gameObject.GetComponent<DlcHeat>();
            if (heat == null) heat = root.gameObject.AddComponent<DlcHeat>();
            var kitchen = Group(root, "Kitchen");

            // Плиточный пол и фартуки
            Box(kitchen, "FloorTile", V(76.6f, 0.01f, -62.4f), V(226.4f, 0.06f, 62.4f), "DlcTile", false);
            Box(kitchen, "Backsplash_N", V(107f, 11f, 61.9f), V(209f, 31f, 62.5f), "DlcTile", false);
            Box(kitchen, "Backsplash_S", V(86f, 11f, -62.5f), V(176f, 29f, -61.9f), "DlcTile", false);

            // Ящики-ступени к столешнице (высоты 2,4,6,8,10; прыжок 2.2)
            for (int i = 0; i < 5; i++)
            {
                float x = 84f + i * 4f;
                Box(kitchen, "Step_" + (i + 1), V(x, 0f, 46f), V(x + 6f, 2f * (i + 1), 58f), "DlcWoodLight");
            }

            // Столешница с тумбами у северной стены (верх на 11)
            var counter = Group(kitchen, "Counter");
            Box(counter, "Base", V(108f, 0f, 44f), V(212f, 10f, 62.5f), "DlcWoodLight");
            Box(counter, "Top", V(107f, 10f, 43f), V(213f, 11f, 62.5f), "DlcWoodDark");
            for (int i = 0; i < 5; i++)
            {
                float x0 = 110f + i * 20.2f, x1 = x0 + 19.2f;
                Box(counter, "Door_" + i, V(x0, 1f, 43.7f), V(x1, 9f, 44.02f), "DlcTrim", false);
                Box(counter, "Handle_" + i, V(x0 + 8.1f, 6.2f, 43.4f), V(x0 + 10.9f, 6.8f, 43.75f), "DlcBrass", false);
            }

            // Пять плит с кастрюлями — паркур немного длиннее
            float[] potX = { 120f, 140f, 160f, 180f, 200f };
            float[] steamTop = { 58f, 58f, 58f, 58f, 58f };   // пар доходит до вытяжки на всех кастрюлях
            for (int i = 0; i < potX.Length; i++)
            {
                float cx = potX[i];
                Box(kitchen, "Stove_" + i, V(cx - 9.5f, 11f, 45.5f), V(cx + 9.5f, 11.3f, 61.5f), "DlcCarDark");
                Cyl(kitchen, "Burner_" + i + "_L", V(cx - 4.0f, 11.38f, 53.5f), 2.7f, 0.16f, "DlcSteel", V(0f, 0f, 0f), false);
                Cyl(kitchen, "Burner_" + i + "_R", V(cx + 4.0f, 11.38f, 53.5f), 2.7f, 0.16f, "DlcSteel", V(0f, 0f, 0f), false);
                // Кастрюля (физическая)
                var pot = Group(kitchen, "Pot_" + i);
                Cyl(pot, "Body", V(cx, 14.4f, 54f), 4.0f, 6f, "DlcPot", V(0f, 0f, 0f), true);
                Cyl(pot, "Soup", V(cx, 17.35f, 54f), 3.7f, 0.18f, "DlcSoup", V(0f, 0f, 0f), false);
                Box(pot, "Handle_L", V(cx - 5.4f, 15.2f, 52.6f), V(cx - 3.8f, 15.9f, 55.4f), "DlcSteel", false);
                Box(pot, "Handle_R", V(cx + 3.8f, 15.2f, 52.6f), V(cx + 5.4f, 15.9f, 55.4f), "DlcSteel", false);
                BuildSteam(kitchen, "Steam_" + i, cx, 54f, 11.2f, steamTop[i], heat);
            }

            // Полки над плитами: 20, 26, 32, 38, 44 — с каждой прыгаешь в следующую струю пара
            BuildShelf(kitchen, "Shelf_1", 124f, 136f, 20f);
            BuildShelf(kitchen, "Shelf_2", 144f, 156f, 26f);
            BuildShelf(kitchen, "Shelf_3", 164f, 176f, 32f);
            BuildShelf(kitchen, "Shelf_4", 184f, 196f, 38f);
            BuildShelf(kitchen, "Shelf_5", 204f, 224f, 44f);

            // Шкафчик в конце паркура (на пятой полке) — внутри ключ от машинки
            var cabinet = Group(kitchen, "KeyCabinet");
            Box(cabinet, "Side_L", V(208f, 44f, 52f), V(210f, 56f, 62.5f), "DlcWoodLight");
            Box(cabinet, "Side_R", V(222f, 44f, 52f), V(224f, 56f, 62.5f), "DlcWoodLight");
            Box(cabinet, "Top", V(208f, 54f, 52f), V(224f, 56f, 62.5f), "DlcWoodLight");
            Box(cabinet, "Back", V(210f, 44f, 62f), V(222f, 54f, 62.5f), "DlcWoodDark", false);

            var keyGo = new GameObject("CarKeyPickup");
            keyGo.transform.SetParent(kitchen, false);
            keyGo.transform.localPosition = V(216f, 44.5f, 57f);
            var kc = keyGo.AddComponent<BoxCollider>();
            kc.size = new Vector3(1.8f, 1.0f, 1.0f);
            kc.center = new Vector3(0f, 0.25f, 0f);
            var pick = keyGo.AddComponent<Pickup>();
            pick.itemId = "dlc_key";
            pick.displayName = "Ключ от машинки";
            pick.handScale = 0.55f;
            pick.handEuler = new Vector3(0f, 0f, 90f);
            // маленький ключик, по размеру подходящий к замочной скважине машинки
            Box(keyGo.transform, "KeyShaft", V(-0.5f, -0.06f, -0.06f), V(0.5f, 0.06f, 0.06f), "DlcBrass", false);
            Cyl(keyGo.transform, "KeyHead", V(-0.65f, 0f, 0f), 0.22f, 0.12f, "DlcBrass", V(90f, 0f, 0f), false);
            Box(keyGo.transform, "KeyTooth1", V(0.2f, -0.28f, -0.06f), V(0.32f, -0.06f, 0.06f), "DlcBrass", false);
            Box(keyGo.transform, "KeyTooth2", V(0.35f, -0.36f, -0.06f), V(0.47f, -0.06f, 0.06f), "DlcBrass", false);

            // Вытяжка над всем паром (над всеми пятью плитами): залетел — возврат на старт
            var hood = Group(kitchen, "RangeHood");
            Box(hood, "Body", V(114f, 56f, 50f), V(208f, 59f, 62.5f), "DlcSteel");
            Box(hood, "Lip", V(116f, 54f, 52f), V(206f, 56f, 62.5f), "DlcSteel");
            Box(hood, "Duct_L", V(128f, 59f, 55f), V(144f, 60f, 62.5f), "DlcSteel");
            Box(hood, "Duct_R", V(178f, 59f, 55f), V(194f, 60f, 62.5f), "DlcSteel");
            var deathGo = new GameObject("Hood_DeadlyZone");
            deathGo.transform.SetParent(kitchen, false);
            deathGo.transform.localPosition = V(161f, 58.25f, 53.2f);
            var dbc = deathGo.AddComponent<BoxCollider>();
            dbc.size = new Vector3(94f, 2.5f, 18.4f);
            dbc.isTrigger = true;
            var dz = deathGo.AddComponent<DlcDeadlyZone>();
            dz.heat = heat;
            dz.reason = "hood";
            dz.message = "Вытяжка! Возврат на старт";

            // Холодильник в юго-восточном углу
            var fridge = Group(kitchen, "Fridge");
            Box(fridge, "Body", V(200f, 0f, -62.5f), V(226f, 48f, -36f), "DlcTrim");
            Box(fridge, "Door_Top", V(199.5f, 25f, -61.5f), V(200f, 47f, -37f), "DlcTrim");
            Box(fridge, "Door_Bottom", V(199.5f, 1f, -61.5f), V(200f, 23.5f, -37f), "DlcTrim");
            Cyl(fridge, "Handle_Top", V(199.1f, 36f, -40f), 0.7f, 6f, "DlcSteel", V(0f, 0f, 0f), false);
            Cyl(fridge, "Handle_Bottom", V(199.1f, 12f, -40f), 0.7f, 6f, "DlcSteel", V(0f, 0f, 0f), false);

            // Мойка и тумбы у южной стены
            var sink = Group(kitchen, "Sink");
            Box(sink, "Base", V(86f, 0f, -62.5f), V(176f, 10f, -44f), "DlcWoodLight");
            Box(sink, "Top", V(85f, 10f, -62.5f), V(177f, 11f, -43f), "DlcWoodDark");
            Box(sink, "Basin", V(118f, 10.05f, -58f), V(140f, 10.7f, -48f), "DlcCarDark", false);
            Cyl(sink, "Faucet_Pipe", V(129f, 13.5f, -60f), 0.8f, 6f, "DlcSteel", V(0f, 0f, 0f), false);
            Cyl(sink, "Faucet_Spout", V(129f, 16.2f, -56.5f), 0.6f, 7f, "DlcSteel", V(90f, 0f, 0f), false);
            for (int i = 0; i < 4; i++)
            {
                float x0 = 88f + i * 21.5f, x1 = x0 + 20.5f;
                Box(sink, "Door_" + i, V(x0, 1f, -43.7f), V(x1, 9f, -43.98f), "DlcTrim", false);
            }
            // Верхние шкафчики над мойкой
            var upper = Group(kitchen, "UpperCabinets");
            Box(upper, "Body", V(96f, 28f, -62.5f), V(176f, 46f, -53f), "DlcWoodLight");
            for (int i = 0; i < 4; i++)
            {
                float x0 = 98f + i * 19f, x1 = x0 + 18f;
                Box(upper, "Door_" + i, V(x0, 30f, -53f), V(x1, 44f, -52.6f), "DlcTrim", false);
            }

            BuildKitchenDecor(kitchen);

            // Свет на кухне
            PointLight(root, "Light_Kitchen", V(151.5f, 46f, 0f), new Color(1f, 0.92f, 0.78f), 150f, 1400f);
            Sphere(root, "CeilingLamp_Kitchen", V(151.5f, 56.5f, 0f), 2.6f, "DlcLampGlow", false);
        }

        // Дополнительный интерьер кухни: обеденный стол со стульями, подвесные лампы,
        // полка с банками, часы, посуда на мойке и магниты на холодильнике
        static void BuildKitchenDecor(Transform kitchen)
        {
            // Обеденный стол (1.6 × 0.9 м, высота 0.76 м)
            var table = Group(kitchen, "DiningTable");
            Box(table, "Top", V(135f, 17f, -11f), V(175f, 19f, 11f), "DlcWoodLight");
            Box(table, "Apron", V(138f, 14f, -8f), V(172f, 17f, 8f), "DlcWoodDark");
            Box(table, "Leg_FL", V(136f, 0f, -9f), V(139f, 17f, -6f), "DlcWoodDark");
            Box(table, "Leg_FR", V(171f, 0f, -9f), V(174f, 17f, -6f), "DlcWoodDark");
            Box(table, "Leg_BL", V(136f, 0f, 6f), V(139f, 17f, 9f), "DlcWoodDark");
            Box(table, "Leg_BR", V(171f, 0f, 6f), V(174f, 17f, 9f), "DlcWoodDark");
            // Тарелка, кружка и ваза с фруктами
            Cyl(table, "Plate", V(146f, 19.15f, -4f), 3.2f, 0.3f, "DlcTrim", V(0f, 0f, 0f), false);
            Cyl(table, "Mug", V(163f, 20.3f, -3f), 1.5f, 2.6f, "DlcTrim", V(0f, 0f, 0f), true);
            Cyl(table, "Bowl", V(155f, 19.8f, 1f), 4.2f, 1.6f, "DlcPot", V(0f, 0f, 0f), true);
            Sphere(table, "Fruit_1", V(153.5f, 21.6f, 0.6f), 1.4f, "DlcPillow", true);
            Sphere(table, "Fruit_2", V(156.5f, 21.5f, 1.8f), 1.3f, "DlcCarRed", true);
            Sphere(table, "Fruit_3", V(156f, 21.9f, 0f), 1.2f, "DlcLeaf", true);

            // Стулья (два с южной стороны, один с северной)
            BuildChair(kitchen, "Chair_1", V(143f, 0f, -26f), false);
            BuildChair(kitchen, "Chair_2", V(161f, 0f, -26f), false);
            BuildChair(kitchen, "Chair_3", V(152f, 0f, 14f), true);

            // Подвесные лампы над столом
            BuildPendantLamp(kitchen, "Pendant_1", V(146f, 60f, 0f), 10f, 60f, 700f);
            BuildPendantLamp(kitchen, "Pendant_2", V(164f, 60f, 0f), 10f, 60f, 700f);

            // Полка с банками на восточной стене
            var jarShelf = Group(kitchen, "JarShelf");
            Box(jarShelf, "Board", V(218f, 22f, -25f), V(226.5f, 23.5f, 25f), "DlcWoodLight");
            Box(jarShelf, "Bracket_1", V(219f, 19f, -20f), V(220.5f, 22f, -18f), "DlcWoodDark", false);
            Box(jarShelf, "Bracket_2", V(219f, 19f, 18f), V(220.5f, 22f, 20f), "DlcWoodDark", false);
            string[] jarMats = { "DlcTrim", "DlcSoup", "DlcPillow", "DlcLeaf", "DlcShade" };
            for (int i = 0; i < 6; i++)
            {
                float z = -18f + i * 7f;
                Cyl(jarShelf, "Jar_" + i, V(222f, 25.6f, z), 1.8f, 4.2f, jarMats[i % jarMats.Length], V(0f, 0f, 0f), true);
                Cyl(jarShelf, "JarLid_" + i, V(222f, 27.9f, z), 1.9f, 0.6f, "DlcBrass", V(0f, 0f, 0f), false);
            }

            // Часы на восточной стене
            var clock = Group(kitchen, "WallClock");
            Cyl(clock, "Rim", V(225.8f, 38f, 40f), 4.6f, 1.0f, "DlcCarDark", V(0f, 0f, 90f), false);
            Cyl(clock, "Face", V(225.2f, 38f, 40f), 3.9f, 0.3f, "DlcClockFace", V(0f, 0f, 90f), false);
            Box(clock, "Hand_Hour", V(224.95f, 38f, 39.8f), V(225.08f, 40.4f, 40.2f), "DlcCarDark", false);
            Box(clock, "Hand_Minute", V(224.95f, 38f, 40f), V(225.08f, 38.25f, 41.9f), "DlcCarDark", false);
            Cyl(clock, "Hub", V(225.0f, 38f, 40f), 0.5f, 0.2f, "DlcBrass", V(0f, 0f, 90f), false);

            // Сушилка для посуды и полотенце у мойки
            var dish = Group(kitchen, "DishRack");
            Box(dish, "Base", V(150f, 11f, -58f), V(170f, 11.6f, -47f), "DlcSteel");
            for (int i = 0; i < 4; i++)
                Cyl(dish, "Plate_" + i, V(153f + i * 4.4f, 13.2f, -52.5f), 2.4f, 0.4f, "DlcTrim", V(90f, 0f, 0f), false);
            Box(dish, "Towel", V(177.5f, 5f, -53f), V(178.6f, 16f, -44f), "DlcSofa", false);

            // Магниты на холодильнике
            Box(kitchen, "Magnet_1", V(199.25f, 30f, -55f), V(199.5f, 32f, -53f), "DlcCarRed", false);
            Box(kitchen, "Magnet_2", V(199.25f, 36f, -48f), V(199.5f, 38f, -46f), "DlcPillow", false);
            Box(kitchen, "Magnet_3", V(199.25f, 40f, -58f), V(199.5f, 42f, -56f), "DlcLeaf", false);
        }

        static void BuildChair(Transform parent, string name, Vector3 seatPos, bool backOnNorth)
        {
            var chair = Group(parent, name);
            float zBack0 = backOnNorth ? seatPos.z + 10f : seatPos.z;
            float zBack1 = zBack0 + 2f;
            Box(chair, "Seat", V(seatPos.x - 7f, 9f, seatPos.z), V(seatPos.x + 7f, 10.5f, seatPos.z + 12f), "DlcWoodLight");
            Box(chair, "Back", V(seatPos.x - 7f, 10.5f, zBack0), V(seatPos.x + 7f, 24f, zBack1), "DlcWoodLight");
            Box(chair, "Leg_FL", V(seatPos.x - 6f, 0f, seatPos.z + 1f), V(seatPos.x - 4.5f, 9f, seatPos.z + 2.5f), "DlcWoodDark");
            Box(chair, "Leg_FR", V(seatPos.x + 4.5f, 0f, seatPos.z + 1f), V(seatPos.x + 6f, 9f, seatPos.z + 2.5f), "DlcWoodDark");
            Box(chair, "Leg_BL", V(seatPos.x - 6f, 0f, seatPos.z + 9.5f), V(seatPos.x - 4.5f, 9f, seatPos.z + 11f), "DlcWoodDark");
            Box(chair, "Leg_BR", V(seatPos.x + 4.5f, 0f, seatPos.z + 9.5f), V(seatPos.x + 6f, 9f, seatPos.z + 11f), "DlcWoodDark");
        }

        static void BuildPendantLamp(Transform parent, string name, Vector3 ceilingPos, float drop, float intensity, float range)
        {
            var lamp = Group(parent, name);
            Cyl(lamp, "Cord", V(ceilingPos.x, ceilingPos.y - drop * 0.5f, ceilingPos.z), 0.25f, drop, "DlcCarDark", V(0f, 0f, 0f), false);
            Cyl(lamp, "Shade", V(ceilingPos.x, ceilingPos.y - drop - 2f, ceilingPos.z), 4.5f, 4.5f, "DlcShade", V(0f, 0f, 0f), false);
            Sphere(lamp, "Bulb", V(ceilingPos.x, ceilingPos.y - drop - 3.2f, ceilingPos.z), 1.5f, "DlcLampGlow", false);
            PointLight(lamp, "Light", V(ceilingPos.x, ceilingPos.y - drop - 3.2f, ceilingPos.z), new Color(1f, 0.9f, 0.7f), intensity, range);
        }

        static void BuildShelf(Transform parent, string name, float x0, float x1, float topY)
        {
            var shelf = Group(parent, name);
            Box(shelf, "Board", V(x0, topY - 1f, 45f), V(x1, topY, 61f), "DlcWoodLight");
            Box(shelf, "Bracket_L", V(x0 + 2f, topY - 4f, 59f), V(x0 + 3f, topY - 1f, 61f), "DlcWoodDark", false);
            Box(shelf, "Bracket_R", V(x1 - 3f, topY - 4f, 59f), V(x1 - 2f, topY - 1f, 61f), "DlcWoodDark", false);
        }

        static void BuildSteam(Transform parent, string name, float cx, float cz, float bottomY, float topY, DlcHeat heat)
        {
            var zoneGo = new GameObject(name + "_Zone");
            zoneGo.transform.SetParent(parent, false);
            // зона захватывает и полосу столешницы перед кастрюлей, чтобы в пар можно было войти
            zoneGo.transform.localPosition = V(cx, (bottomY + topY) * 0.5f, cz - 2f);
            var bc = zoneGo.AddComponent<BoxCollider>();
            bc.size = new Vector3(12f, topY - bottomY, 16f);
            bc.isTrigger = true;
            var steam = zoneGo.AddComponent<DlcSteam>();
            steam.heat = heat;
            steam.liftSpeed = 8f;
            steam.heatPerSecond = 38f;

            var vis = Group(parent, name + "_Visual");
            vis.localPosition = V(cx, 0f, cz);
            int puffs = Mathf.Max(3, Mathf.RoundToInt((topY - 18f) / 3f));
            for (int i = 0; i < puffs; i++)
            {
                float t = (i + 0.5f) / puffs;
                float y = 18.5f + (topY - 18.5f) * t;
                float r = 3.6f + 0.5f * Mathf.Sin(i * 1.7f);
                Sphere(vis, "Puff_" + i, V(Mathf.Sin(i * 2.1f) * 0.8f, y, Mathf.Cos(i * 1.3f) * 0.8f), r, "DlcSteamVis", false);
            }
        }
    }
}
