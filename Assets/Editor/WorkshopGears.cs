using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HouseCreators.EditorTools
{
    // Шестерёнки для механизма пульта капсулы. Все батарейки вставлены, рычаг включают — его заклинивает,
    // крышку отсека отбрасывает, внутри механизм без трёх шестерёнок. Где они:
    //  1. Мастерская — на комоде у капсулы; туда только сверху, через крысиную дыру в углу чердака.
    //  2. Коридор — в ячейке вешалки у двери спальни; туда — спрыгнуть с самолётика и схватиться за верёвку.
    //  3. Спальня — в нижнем ящике комода; к нему лесенка из стопок книг, выбраться — по клубку носков.
    public static partial class WorkshopRoomBuilder
    {
        // Дыра, прогрызенная крысой в углу чердака прямо над комодом мастерской (x 10–14, z 2.5–6)
        static readonly Rect RatHole = new Rect(10f, 2.5f, 4f, 3.5f);

        static Node[] ratBranch, dresserBranch, middleDrawerBranch;

        // ================= Крыса на чердаке =================
        // Модель — серая крыса из бесплатного пакета Overaction (CC0, Assets/RatPack): одна сетка без скелета,
        // нос смотрит в −Z. Ростом ~8 см (×25 = 2.4), втрое длиннее героя. Ходит кругом по чердаку.

        const float RatScale = 2.4f;
        static GameObject ratModel;   // для иконки достижения (снимает BakeItemIcons)

        static void AtticRat(Transform p)
        {
            var pack = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RatPack/RatPack.fbx");
            var source = pack != null ? pack.transform.Find("Rat2") : null;
            if (source == null) { Debug.LogWarning("[Workshop] Нет модели крысы Assets/RatPack/RatPack.fbx"); return; }

            // Круг: вход в светильник → на запад через балки → вдоль западной стены в обход утеплителя →
            // мимо крысиной дыры → по югу чердака → вдоль корпуса светильника обратно. На двух точках принюхивается.
            var r = RatHole;
            var points = new[]
            {
                (V(71f, AtticFloor, 87f), 1.5f),            // у входа в светильник (перекрывает лаз к лампе)
                (V(50f, AtticFloor, 87f), 0f),
                (V(33f, AtticFloor, 80f), 0f),
                (V(4.6f, AtticFloor, 66f), 0f),
                (V(4.6f, AtticFloor, 26f), 0f),
                (V(r.center.x + 4f, AtticFloor, r.yMax + 3.8f), 2f),   // у крысиной дыры
                (V(40f, AtticFloor, 14f), 0f),
                (V(60f, AtticFloor, 30f), 0f),
                (V(62f, AtticFloor, 60f), 0f),
                (V(62f, AtticFloor, 86f), 0f),
            };

            var rat = new GameObject("Rat");
            rat.transform.SetParent(p, false);
            rat.transform.SetPositionAndRotation(points[0].Item1, Quaternion.LookRotation(points[1].Item1 - points[0].Item1));

            // Модель: ноги на полу, середина тела (без хвоста) — в точке крысы, нос вперёд (+Z крысы)
            var body = Object.Instantiate(source.gameObject, rat.transform);
            body.name = "Body";
            var bounds = body.GetComponent<MeshFilter>().sharedMesh.bounds;
            const float bodyCenterZ = -0.56f;   // середина туловища в осях модели (хвост — от 0.27 до 1.1)
            body.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            body.transform.localScale = Vector3.one * RatScale;
            body.transform.localPosition = new Vector3(0f, -bounds.min.y * RatScale, bodyCenterZ * RatScale);
            foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            ratModel = body;

            var control = rat.AddComponent<Rat>();
            control.body = body.transform;
            control.length = 4f;
            control.path = points.Select(t => new Rat.Waypoint { position = t.Item1, sniff = t.Item2 }).ToArray();
            control.squeak = RatSqueak();
            control.steps = Enumerable.Range(0, 4).Select(i => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/step_{i}.wav")).ToArray();
        }

        // Писк крысы: два коротких свиста с подъёмом тона и дрожью (синтез, без внешних файлов)
        static AudioClip RatSqueak()
        {
            const string path = "Assets/Audio/rat_squeak.wav";
            if (!File.Exists(path))
            {
                const int rate = 44100;
                var samples = new System.Collections.Generic.List<float>();
                foreach (var (from, to, len) in new[] { (2700f, 3900f, 0.13f), (3000f, 4300f, 0.17f) })
                {
                    int n = (int)(rate * len);
                    double phase = 0;
                    for (int i = 0; i < n; i++)
                    {
                        float t = (float)i / n;
                        float freq = Mathf.Lerp(from, to, t) + Mathf.Sin(i / (float)rate * 2f * Mathf.PI * 38f) * 180f;
                        phase += 2 * System.Math.PI * freq / rate;
                        float env = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((1f - t) / 0.35f);
                        samples.Add((float)System.Math.Sin(phase) * env * 0.5f + (float)System.Math.Sin(phase * 2) * env * 0.12f);
                    }
                    for (int i = 0; i < rate * 0.06f; i++) samples.Add(0f);   // пауза между писками
                }
                WriteWav(path, samples.ToArray(), rate);
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static void WriteWav(string path, float[] samples, int rate)
        {
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = samples.Length * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (var s in samples) w.Write((short)(Mathf.Clamp(s, -1f, 1f) * short.MaxValue));
            }
        }

        // Шестерёнка: зубчатый диск с осевым отверстием, лежит плашмя (ось — Y), радиус r
        static void GearModel(Transform g, Vector3 c, float r, string mat)
        {
            Cyl(g, "Disc", c - V(0, 0.12f, 0), r * 0.82f, 0.24f, mat);
            for (int i = 0; i < 10; i++)
            {
                var tooth = Box(g, "Tooth", Vector3.zero, Vector3.one, mat);
                tooth.transform.localScale = V(r * 0.32f, 0.24f, r * 0.26f);
                float a = i * 36f;
                tooth.transform.SetPositionAndRotation(c + Quaternion.Euler(0, a, 0) * V(0, 0, r * 0.88f), Quaternion.Euler(0, a, 0));
            }
            Cyl(g, "Hub", c - V(0, 0.14f, 0), r * 0.25f, 0.28f, "MetalDark");
        }

        static Pickup GearItem(Transform p, string name, Vector3 onSurface)
        {
            var gear = Item(p, name, "gear", "Шестерёнка", onSurface + V(0, 0.14f, 0), Vector3.zero, 0.6f,
                g => GearModel(g, g.position, 0.65f, "Brass"));
            gear.handEuler = new Vector3(70f, 0f, 0f);
            return gear;
        }

        // Отсек в юго-западном углу уступа пульта (34), в стороне от места, куда маршрут спрыгивает на уступ:
        // невысокий короб с прикрученной крышкой, внутри механизм — 5 осей зигзагом, на двух шестерёнки, на трёх пусто
        static GearMechanism GearCompartment(Transform p)
        {
            const float y = 34f, x0 = 61.2f, x1 = 66.6f, z0 = 18.2f, z1 = 21.4f, wallH = 0.7f;
            Box(p, "Plate", V(x0, y, z0), V(x1, y + 0.1f, z1), "MachineDark");
            Box(p, "Wall_S", V(x0, y, z0), V(x1, y + wallH, z0 + 0.2f), "Machine");
            Box(p, "Wall_N", V(x0, y, z1 - 0.2f), V(x1, y + wallH, z1), "Machine");
            Box(p, "Wall_W", V(x0, y, z0), V(x0 + 0.2f, y + wallH, z1), "Machine");
            Box(p, "Wall_E", V(x1 - 0.2f, y, z0), V(x1, y + wallH, z1), "Machine");

            // Крышка с четырьмя винтами (её отбрасывает) — отдельная группа, чтобы улетала целиком
            var lid = Group(p, "Lid");
            lid.position = V((x0 + x1) * 0.5f, y + wallH, (z0 + z1) * 0.5f);
            Box(lid, "Panel", V(x0 - 0.1f, y + wallH, z0 - 0.1f), V(x1 + 0.1f, y + wallH + 0.2f, z1 + 0.1f), "Metal");
            foreach (var (sx, sz) in new[] { (x0 + 0.4f, z0 + 0.4f), (x1 - 0.4f, z0 + 0.4f), (x0 + 0.4f, z1 - 0.4f), (x1 - 0.4f, z1 - 0.4f) })
                Cyl(lid, "Screw", V(sx, y + wallH + 0.2f, sz), 0.15f, 0.06f, "MetalDark");

            // Ряд осей: 0 и 3 — с шестерёнками, 1, 2, 4 — пустые
            float zc = (z0 + z1) * 0.5f, gearY = y + 0.1f + 0.14f;
            var empty = new System.Collections.Generic.List<Transform>();
            var spinning = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < 5; i++)
            {
                var c = V(x0 + 0.85f + i * 0.92f, gearY, zc + (i % 2 == 0 ? -0.5f : 0.5f));
                Cyl(p, "Axle", V(c.x, y + 0.1f, c.z), 0.09f, 0.5f, "MetalLight");
                var axle = Group(p, "Axle_Point_" + i);
                axle.position = c;
                if (i == 0 || i == 3)
                {
                    GearModel(axle, c, 0.65f, "Brass");
                    spinning.Add(axle);
                }
                else empty.Add(axle);
            }

            var mechanism = p.gameObject.AddComponent<GearMechanism>();
            mechanism.displayName = "Отсек механизма";
            mechanism.lid = lid;
            mechanism.emptyAxles = empty.ToArray();
            mechanism.spinning = spinning.ToArray();
            mechanism.popClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/mousetrap_snap.wav");
            return mechanism;
        }

        // Неровные погрызенные края дыры и опилки вокруг неё на настиле чердака
        static void RatHoleEdges(Transform p)
        {
            var r = RatHole;
            float y = AtticFloor + 0.05f;

            // Зона внутри дыры, от потолка мастерской до настила чердака: пролез — достижение «Крысиная тропа»
            var zone = new GameObject("RatHole_Zone").AddComponent<ProgressZone>();
            zone.transform.SetParent(p, false);
            zone.eventId = "rathole";
            zone.area = new Bounds(V(r.center.x, (H + AtticFloor) * 0.5f, r.center.y), V(r.width, AtticFloor - H + 4f, r.height));
            var rng = new System.Random(3);
            for (int i = 0; i < 14; i++)
            {
                float t = i / 14f;
                Vector2 e = i % 4 == 0 ? new Vector2(r.xMin + t * 4 * r.width % r.width, r.yMin)
                         : i % 4 == 1 ? new Vector2(r.xMax, r.yMin + (t * 4 % 1) * r.height)
                         : i % 4 == 2 ? new Vector2(r.xMin + (t * 4 % 1) * r.width, r.yMax)
                         : new Vector2(r.xMin, r.yMin + (t * 4 % 1) * r.height);
                float s = 0.25f + (float)rng.NextDouble() * 0.35f;
                var chip = Box(p, "Chewed", V(e.x - s, y, e.y - s), V(e.x + s, y + 0.15f, e.y + s), "AtticBoards");
                Object.DestroyImmediate(chip.GetComponent<Collider>());
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i * 0.9f, d = 2.6f + (float)rng.NextDouble() * 1.5f;
                var crumb = Box(p, "Sawdust", V(r.center.x + Mathf.Cos(a) * d, y, r.center.y + 2f + Mathf.Sin(a) * d),
                    V(r.center.x + Mathf.Cos(a) * d + 0.3f, y + 0.06f, r.center.y + 2f + Mathf.Sin(a) * d + 0.2f), "Pegboard");
                Object.DestroyImmediate(crumb.GetComponent<Collider>());
            }
            // От лестницы из коробок вокруг люка (x 2–18, z 104–118) и мимо утеплителя (x 8–26, z 30–60) в угол
            ratBranch = new[]
            {
                new Node("Чердак 71", 5.5f, AtticFloor, 121),
                new Node("Обойти люк", 22f, AtticFloor, 121),
                new Node("Мимо люка, через трубу", 22f, AtticFloor, 98, jump: true),
                new Node("К стене", 5f, AtticFloor, 64),
                new Node("Вдоль стены мимо утеплителя", 5f, AtticFloor, 20),
                new Node("Угол чердака у дыры", r.center.x, AtticFloor, r.yMax + 2.5f),
                new Node("В крысиную дыру — на комод", r.center.x, 15f, r.center.y),
            };
        }

        // Вешалка у двери спальни: в средней ячейке шестерёнка. Коллайдер-коробку модели меняем на сетку, чтобы
        // ячейки были настоящими. Перед вешалкой свисает верёвка — за неё хватаются, спрыгнув с самолётика.
        static void HangerGear(Transform p, GameObject hanger)
        {
            ExactColliders(hanger.transform);
            var b = FitBounds(hanger, null);
            float cx = b.center.x, cz = b.center.z;
            // Ячейки открыты спереди, сверху доска: пол ищем лучом изнутри ячейки
            float cubbyFloor = SurfaceY(cx, cz, b.max.y - 0.6f);
            GearItem(p, "Gear_Hanger", V(cx, cubbyFloor, cz - 1.8f));
            Debug.Log($"[Workshop] Вешалка: низ {b.min.y:0.0}, пол ячейки {cubbyFloor:0.0}, верх {b.max.y:0.0}");

            // Верёвка висит с крючка у верха вешалки; долез до пола ячейки — шаг в неё спереди
            float ropeX = b.min.x - 0.7f;
            Box(p, "Hook_Loop", V(ropeX - 0.06f, b.max.y - 0.3f, cz - 0.06f), V(b.min.x + 0.1f, b.max.y - 0.15f, cz + 0.06f), "Curtain");
            Rope(p, "HangerRope", V(ropeX, 30f, cz), V(ropeX, b.max.y - 0.15f, cz), "Curtain",
                cubbyFloor + 0.05f, Vector3.right, cx - ropeX, V(3.2f, 0f, 5f));
        }

        // Комод в спальне: шестерёнка в нижнем выдвинутом ящике. К краю ящика (9.4) — лесенка из стопок книг,
        // внутри ящика клубок носков — по нему выбраться обратно
        static void DresserGear(Transform p, Bounds drawer)
        {
            // У модели ящика нет дна, а габарит по Z включает ручки: переднюю стенку нижнего ящика и стенку
            // среднего (он нависает сверху) находим лучами. Открытая часть ящика — щель между ними.
            float rim = drawer.max.y, front = drawer.max.z;
            Physics.SyncTransforms();
            Physics.Raycast(V(drawer.center.x, drawer.center.y, front + 5f), Vector3.back, out var lowHit, 20f);
            Physics.Raycast(V(drawer.center.x, rim + 2f, front + 5f), Vector3.back, out var midHit, 20f);
            float lowFace = lowHit.point.z, midFace = midHit.point.z;
            float inner = (midFace + lowFace) * 0.5f - 0.25f, gapWidth = lowFace - 0.5f - midFace;
            float inside = drawer.min.y + 0.5f;
            Box(p, "Drawer_Bottom", V(drawer.min.x + 0.6f, drawer.min.y + 0.2f, drawer.min.z + 0.3f), V(drawer.max.x - 0.6f, inside, lowFace - 0.3f), "WoodLight");
            GearItem(p, "Gear_Drawer", V(drawer.center.x + 3f, inside, inner));
            // «Носки» брикетом у края ящика: с них дотягиваешься до края и выбираешься
            Box(p, "Socks", V(drawer.min.x + 1.2f, inside, inner - gapWidth * 0.45f), V(drawer.min.x + 3.6f, inside + 2f, inner + gapWidth * 0.45f), "Socks");
            Debug.Log($"[Workshop] Ящик комода: дно {inside:0.0}, край {rim:0.0}, щель z {midFace:0.0}–{lowFace:0.0} ({gapWidth:0.0})");

            // Лесенка из книг перед ящиком: каждая следующая стопка выше на 1.5, последняя вплотную к ящику
            var steps = new System.Collections.Generic.List<Node> { new Node("Пол у комода", drawer.max.x + 6f, 0, front + 8f) };
            for (int i = 0; i < 5; i++)
            {
                int count = 3 + i * 2;
                float x = drawer.max.x - 2f - i * 4f;
                BookStack(p, $"Drawer_Books_{i + 1}", V(x, 0, front + 2.6f), count, 3.5f, 4.5f);
                steps.Add(new Node($"Книги {count * Book:0.0}", x, count * Book, front + 2.6f, jump: true));
            }
            steps.Add(new Node("Через край в ящик", drawer.max.x - 18f, inside, inner, jump: true));
            steps.Add(new Node("К шестерёнке", drawer.center.x + 1.2f, inside, inner));
            dresserBranch = steps.ToArray();
        }

        // Средний ящик комода тоже выдвинут: в щель над ним можно провалиться, а с его дна (9.4) до края (13.7)
        // не допрыгнуть. Коробочка у западной стенки — ступенька: с неё прыжком через край в нижний ящик
        static void MiddleDrawerExit(Transform p, Bounds drawer)
        {
            float floor = drawer.min.y + 0.2f, front = drawer.max.z;
            Physics.SyncTransforms();
            Physics.Raycast(V(drawer.center.x, drawer.center.y, front + 5f), Vector3.back, out var faceHit, 20f);
            float face = faceHit.point.z;                       // внутренняя сторона передней стенки
            Box(p, "Box_Step", V(drawer.min.x + 1.2f, floor, face - 4.2f), V(drawer.min.x + 4.2f, floor + 2f, face - 0.6f), "Socks");
            Debug.Log($"[Workshop] Средний ящик: дно {floor:0.0}, край {drawer.max.y:0.0}, передняя стенка z {face:0.0}");
            middleDrawerBranch = new[]
            {
                new Node("Дно среднего ящика", drawer.center.x, floor, face - 2.5f),
                new Node("Коробочка в ящике", drawer.min.x + 2.7f, floor + 2f, face - 1.4f, jump: true),
                new Node("Через край в нижний ящик", drawer.min.x + 6f, drawer.min.y - 3.8f, face + 0.65f, jump: true),
            };
        }
    }
}
