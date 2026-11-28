using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HouseCreators.EditorTools
{
    // Спальня — вторая комната за открытой дверью в конце коридора (x 0–150, z 226.5–326.5).
    // Сразу за дверью справа — обычный стол (75 см) с мини-шредером: забраться на него можно только на бумажном
    // самолётике с полочки над дверью мастерской. Дальше — кровать в углу с тумбочкой, письменный стол со стулом,
    // шкаф, комод и люстра.
    public static partial class WorkshopRoomBuilder
    {
        // Стол со шредером: справа от распахнутой створки (она занимает x 57–69, z 223–250)
        const float TableX0 = 76f, TableX1 = 106f, TableZ0 = 238f, TableZ1 = 258f, TableTop = 18.75f;
        static readonly Vector3 ShredderSlot = new Vector3(93f, TableTop + 2.55f, 253f);   // чуть ниже верха головки (2.9)

        static Shredder shredder;   // создаётся в Bedroom(), в него летит самолётик (PaperShelf)

        // Траектория самолётика: полочка над дверью → вдоль коридора со снижением → в проём спальни (верх 50.6) →
        // низко над столом (здесь надо спрыгнуть) → над шредером → вниз в щель
        static readonly Vector3[] PlanePath =
        {
            new Vector3(64f, 54.75f, 128f),
            new Vector3(71f, 53.5f, 140f),
            new Vector3(73f, 50f, 170f),
            new Vector3(82f, 47f, 192f),
            new Vector3(87.6f, 41f, 207f),   // вплотную к верёвке у вешалки, ниже ячеек: спрыгнуть вовремя — и схватиться
            new Vector3(85f, 40f, 218f),
            new Vector3(80f, 32f, 230f),
            new Vector3(84f, 23f, 239f),
            new Vector3(87f, TableTop + 1.9f, 244f),
            new Vector3(90f, TableTop + 1.9f, 248f),
            new Vector3(93f, TableTop + 4.6f, 252.6f),   // прямо над щелью — оттуда почти отвесно вниз
            ShredderSlot,
        };

        static void Bedroom(Transform p)
        {
            ShredderTable(Group(p, "ShredderTable"));

            var furniture = Group(p, "Furniture");
            float zMid = (Room2Z0 + Room2Z1) * 0.5f;
            var rug = Box(furniture, "Rug", V(22, 0, Room2Z1 - 78), V(78, 0.15f, Room2Z1 - 24), "BedroomRug");
            Object.DestroyImmediate(rug.GetComponent<Collider>());

            // Модели пака в разном масштабе: каждую подгоняем под настоящий размер (×25 к метрам).
            // Кровать — в северо-западный угол: изголовье к северной стене, бок к западной (ровняем по раме,
            // покрывало свисает за её край)
            var bed = PrefabAt(furniture, Nappin + "(Prb)DoubleBed.prefab", 14f, 0f, 30, Room2Z1 - 30, 0f, "DoubleBed");
            var frame = FitBounds(bed, "doubleBed_frame");
            bed.transform.position += V(T + 0.3f - frame.min.x, 0, Room2Z1 - 0.3f - frame.max.z);
            frame = FitBounds(bed, "doubleBed_frame");

            // Тумбочка с ночником вплотную справа от кровати (с кровати на неё запрыгивают)
            var nightstand = PrefabAt(furniture, Nappin + "(Prb)BedsideTable.prefab", 25f, 0f, frame.max.x + 4f, Room2Z1 - 9, 0f, "BedsideTable");
            var nb = FitBounds(nightstand, null);
            nightstand.transform.position += V(frame.max.x + 0.8f - nb.min.x, 0, Room2Z1 - 0.5f - nb.max.z);
            nb = FitBounds(nightstand, null);
            var lamp = PrefabAt(furniture, Nappin + "(Prb)BedsideLight.prefab", 14f, 180f, nb.center.x, nb.center.z, nb.max.y, "BedsideTable_Light");

            // Письменный стол спинкой к северной стене вплотную к тумбочке (с абажура на него спрыгивают),
            // стул перед ним — сиденьем к столу
            var desk = PrefabAt(furniture, Nappin + "(Prb)Desk.prefab", 13f, 90f, nb.max.x + 22f, Room2Z1 - 10, 0f, "Desk");
            var deskBox = FitBounds(desk, null);
            desk.transform.position += V(nb.max.x + 1f - deskBox.min.x, 0, Room2Z1 - 0.5f - deskBox.max.z);
            deskBox = FitBounds(desk, null);
            PrefabAt(furniture, Nappin + "(Prb)Chair1.prefab", 16f, 270f, deskBox.center.x - 3f, deskBox.min.z - 6f, 0f, "DeskChair");

            // Комод у южной стены справа от двери, свой закрытый шкаф у восточной стены
            var dresser = PrefabAt(furniture, Nappin + "(Prb)Dresser.prefab", 15.6f, 270f, 130, Room2Z0 + 8, 0f, "Dresser");
            var dresserBox = FitBounds(dresser, null);
            dresser.transform.position += V(0, 0, Room2Z0 + 0.6f - dresserBox.min.z);

            // Модель «Lamp» — подвесной светильник (вешается от точки опоры вниз): люстра посреди комнаты
            var pendant = PrefabAt(furniture, Nappin + "(Prb)Lamp.prefab", 19f, 0f, 75, zMid + 8, 0f, "PendantLamp");
            pendant.transform.position += V(0, H - FitBounds(pendant, null).max.y, 0);

            ExactColliders(furniture);
            DresserGear(Group(p, "DresserGear"), FitBounds(dresser, "dresser_dresser3"));
            MiddleDrawerExit(Group(p, "MiddleDrawerExit"), FitBounds(dresser, "dresser_dresser2"));
            BedRoute(Group(p, "BedRoute"), frame, FitBounds(bed, "doubleBed_blanket1"), FitBounds(nightstand, null), FitBounds(lamp, null), deskBox);
            var wardrobeDoor = Wardrobe(Group(p, "Wardrobe"), WardrobeX0, WardrobeZ0, WardrobeZ1, WardrobeH);
            SuctionGunOnTable(Group(p, "SuctionGun"), wardrobeDoor);
            Coins(Group(p, "Coins"));
        }

        // Ветки бота по кровати (точки зависят от моделей, поэтому собираются при постройке)
        static Node[] bedBranch, lampBranch;

        // Путь к фонарику: оранжевый плед, свисающий с южного бока кровати (лазание) → по кровати к изножью →
        // прыжок на тумбочку → провод зарядки телефона, свисающий со стола (лазание) → стол, там фонарик-брелок.
        // У модели кровати изголовье на западе, изножье на востоке (у тумбочки). Высоты берём у самих моделей.
        static void BedRoute(Transform p, Bounds bed, Bounds plaid, Bounds nightstand, Bounds lamp, Bounds desk)
        {
            float landZ = bed.min.z + 3f;                                   // куда шагаем с пледа — уже над матрасом
            float bedTop = SurfaceY(plaid.center.x, landZ, 40f);
            float deskTop = SurfaceY(desk.center.x, desk.min.z + 2f, desk.max.y + 1f);
            float shadeTop = SurfaceY(lamp.center.x, lamp.center.z, lamp.max.y + 1f);
            Debug.Log($"[Workshop] Путь к фонарику: кровать {bedTop:0.0}, тумбочка {nightstand.max.y:0.0}, абажур {shadeTop:0.0}, стол {deskTop:0.0}");

            // Плед: висим перед его свисающим краем, наверху шаг через край на кровать
            float plaidZ = plaid.min.z - 0.6f;
            ClimbZone(p, "Blanket_Climb", V(plaid.center.x, 0.3f, plaidZ), bedTop + 0.3f, Vector3.forward, landZ - plaidZ, V(4f, 0, 1.6f));

            // Провод зарядки: телефон лежит на краю письменного стола, провод свисает у тумбочки (южнее ночника).
            // С тумбочки — прыжок на провод, по нему на стол
            float cableZ = lamp.min.z - 1.5f, cableX = desk.min.x - 0.45f;
            var phone = Group(p, "Phone");
            Box(phone, "Body", V(desk.min.x + 0.8f, deskTop, cableZ - 1.6f), V(desk.min.x + 4.2f, deskTop + 0.25f, cableZ + 1.6f), "PC");
            var screen = Box(phone, "Screen", V(desk.min.x + 1f, deskTop + 0.25f, cableZ - 1.4f), V(desk.min.x + 4f, deskTop + 0.27f, cableZ + 1.4f), "Screen");
            Object.DestroyImmediate(screen.GetComponent<Collider>());
            var cableTop = Box(p, "Cable_Top", V(cableX - 0.07f, deskTop, cableZ - 0.07f), V(desk.min.x + 0.8f, deskTop + 0.14f, cableZ + 0.07f), "Lace");
            Object.DestroyImmediate(cableTop.GetComponent<Collider>());
            // белый, как у зарядки: на фоне тёмных ножек стола его видно
            Rope(p, "Cable", V(cableX, 2.5f, cableZ), V(cableX, deskTop + 0.1f, cableZ), "Lace",
                deskTop, Vector3.right, 2.8f, V(1.6f, 0f, 1.6f));

            // Мини-фонарик-брелок на столе у ночника (≈6 см): серебристый корпус, канавки у головки, кнопка,
            // колечко и кольцо для ключей. Модель вдоль локальной Y, линза — на +Y.
            var flashlight = Item(p, "Flashlight", "flashlight", "Фонарик-брелок", V(desk.min.x + 6f, deskTop + 0.17f, desk.min.z + 4f), V(0, 0, 90), 0.35f, g =>
            {
                var c = g.position;
                Cyl(g, "Body", c - V(0, 0.75f, 0), 0.15f, 1.2f, "MetalLight");
                Cyl(g, "Head", c + V(0, 0.45f, 0), 0.17f, 0.3f, "MetalLight");
                for (int i = 0; i < 3; i++) Cyl(g, "Groove", c + V(0, 0.5f + i * 0.08f, 0), 0.172f, 0.025f, "MetalDark");
                Cyl(g, "Lens", c + V(0, 0.75f, 0), 0.13f, 0.02f, "LampGlow");
                Box(g, "Button", c + V(-0.05f, 0.1f, 0.13f), c + V(0.05f, 0.2f, 0.18f), "Ink");
                Cyl(g, "Loop", c - V(0, 0.85f, 0), 0.06f, 0.1f, "Metal");
                // Кольцо для ключей — восемь звеньев по кругу в плоскости корпуса
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var link = Box(g, "KeyRing", Vector3.zero, Vector3.one, "Metal");
                    link.transform.localScale = V(0.2f, 0.04f, 0.04f);
                    link.transform.position = c + V(Mathf.Cos(a) * 0.3f, -1.15f + Mathf.Sin(a) * 0.3f, 0);
                    link.transform.rotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 90f);
                }
            });
            flashlight.handEuler = new Vector3(85f, -8f, 0f);   // в руке линзой вперёд — туда же, куда светит луч
            SettleOnSurface(flashlight.transform);

            // Одеяло в складках (перепады до 2) — по кровати идём с прыжками
            float footZ = nightstand.center.z;
            bedBranch = new[]
            {
                new Node("Слез с пледа на кровать", plaid.center.x, bedTop, landZ),
                new Node("По кровати к изножью", bed.max.x - 3f, SurfaceY(bed.max.x - 3f, footZ, 40f), footZ, jump: true),
                new Node("Тумбочка, у провода", nightstand.max.x - 1.2f, nightstand.max.y, cableZ, jump: true),
            };
            lampBranch = new[]
            {
                new Node("Слез с провода на стол", cableX + 2.8f, deskTop, cableZ),
                new Node("К фонарику", flashlight.transform.position.x - 2.5f, deskTop, desk.min.z + 4f),
            };
        }

        // Опускает (или поднимает) предмет так, чтобы низ модели лёг на поверхность под ним — без зазора и не внутри
        static void SettleOnSurface(Transform item)
        {
            var cols = item.GetComponentsInChildren<Collider>();
            foreach (var c in cols) c.enabled = false;
            var rs = item.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            Physics.SyncTransforms();
            if (Physics.Raycast(b.center + Vector3.up * b.extents.y, Vector3.down, out var hit, 30f, ~0, QueryTriggerInteraction.Ignore))
                item.position += Vector3.up * (hit.point.y - b.min.y);
            foreach (var c in cols) c.enabled = true;
        }

        // Невидимая лазалка (видна сама вещь — одеяло, абажур): только триггер ClimbRope
        static void ClimbZone(Transform p, string name, Vector3 bottom, float topY, Vector3 exitDir, float exitDistance, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            go.transform.position = V(bottom.x, (bottom.y + topY) * 0.5f, bottom.z);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = V(size.x, topY - bottom.y, size.z);
            var rope = go.AddComponent<ClimbRope>();
            rope.topY = topY;
            rope.exitDirection = exitDir;
            rope.exitDistance = exitDistance;
        }

        // Шкаф у восточной стены (1 × 0.6 × 2 м), фасадом на запад
        const float WardrobeX0 = W - T - 15f, WardrobeZ0 = Room2Z1 - 62f, WardrobeZ1 = Room2Z1 - 34f, WardrobeH = 50f;

        // Полый двухстворчатый шкаф: стенки, полка, штанга с одеждой, дверцы на петлях.
        // Внутри — тёмный слой освещения: свет комнаты не попадает, видно только с фонариком.
        // Правую дверцу приоткрывает пистолет с присоской; в щели — преграда «нужен фонарик».
        // Возвращает петли правой дверцы.
        static Transform Wardrobe(Transform p, float x0, float z0, float z1, float h)
        {
            float x1 = W - T, mid = (z0 + z1) * 0.5f, floorY = 1.6f, wall = 0.5f;
            Box(p, "Plinth", V(x0 + 0.5f, 0, z0 + 0.5f), V(x1, 1.2f, z1 - 0.5f), "WoodDark");
            Box(p, "Side_S", V(x0, 1.2f, z0), V(x1, h, z0 + wall), "WardrobeWood");
            Box(p, "Side_N", V(x0, 1.2f, z1 - wall), V(x1, h, z1), "WardrobeWood");
            Box(p, "Top", V(x0, h - wall, z0), V(x1, h, z1), "WardrobeWood");
            Box(p, "Cornice", V(x0 - 0.4f, h, z0 - 0.4f), V(x1, h + 0.8f, z1 + 0.4f), "WardrobeWood");

            // Внутренности — на тёмном слое
            var inside = Group(p, "Inside");
            Box(inside, "Floor", V(x0, 1.2f, z0 + wall), V(x1, floorY, z1 - wall), "WardrobeInside");
            Box(inside, "Back", V(x1 - wall, floorY, z0 + wall), V(x1, h - wall, z1 - wall), "WardrobeInside");
            Box(inside, "Divider", V(x0 + 1f, floorY, mid - 0.25f), V(x1 - wall, h - wall, mid + 0.25f), "WardrobeInside");
            Box(inside, "Shelf", V(x0 + 1f, h - 12f, mid + 0.25f), V(x1 - wall, h - 11.5f, z1 - wall), "WardrobeInside");
            var rod = Cyl(inside, "Rod", V(x1 - 7.5f, h - 9f, z0 + wall), 0.25f, mid - z0 - 0.75f, "Metal");
            rod.transform.rotation = Quaternion.Euler(90, 0, 0);
            rod.transform.position = V(x1 - 7.5f, h - 9f, (z0 + mid) * 0.5f);
            // Одежда на плечиках: крючок со штанги → перекладина плечиков → вещь под ней
            float rodY = h - 9f;
            for (int i = 0; i < 4; i++)
            {
                float z = z0 + 1.5f + i * 3f, zc = z + 1.1f;
                Box(inside, "Hanger_Hook", V(x1 - 7.6f, rodY - 1.2f, zc - 0.06f), V(x1 - 7.4f, rodY + 0.35f, zc + 0.06f), "Metal");
                Box(inside, "Hanger_Bar", V(x1 - 11.5f, rodY - 1.4f, zc - 0.15f), V(x1 - 3.5f, rodY - 1.1f, zc + 0.15f), "WoodDark");
                Box(inside, "Clothes", V(x1 - 11.5f, h - 30f + i * 2f, z), V(x1 - 3.5f, rodY - 1.3f, z + 2.2f), i % 2 == 0 ? "ShoeBlue" : "Curtain");
            }
            foreach (var r in inside.GetComponentsInChildren<Renderer>()) r.renderingLayerMask = DarkRenderingLayer;

            // В правой половине — автомат с жвачкой фасадом к щели; батарейка — последний приз в нём
            GumballMachine(Group(p, "GumballMachine"), V(x1 - 5.5f, floorY, (mid + z1) * 0.5f + 1f));

            // Дверцы на петлях: левая — у южного края, правая — у северного
            var hingeL = Group(p, "Door_L_Hinge");
            hingeL.position = V(x0 - 0.15f, 0, z0 + 0.4f);
            Box(hingeL, "Door_L", V(x0 - 0.3f, floorY, z0 + 0.4f), V(x0, h - 0.4f, mid - 0.1f), "WardrobeDoor");
            Box(hingeL, "Handle_L", V(x0 - 0.8f, h * 0.5f, mid - 1.4f), V(x0 - 0.3f, h * 0.5f + 5f, mid - 0.9f), "Metal");
            var hingeR = Group(p, "Door_R_Hinge");
            hingeR.position = V(x0 - 0.15f, 0, z1 - 0.4f);
            Box(hingeR, "Door_R", V(x0 - 0.3f, floorY, mid + 0.1f), V(x0, h - 0.4f, z1 - 0.4f), "WardrobeDoor");
            Box(hingeR, "Handle_R", V(x0 - 0.8f, h * 0.5f, mid + 0.9f), V(x0 - 0.3f, h * 0.5f + 5f, mid + 1.4f), "Metal");

            // Без фонарика в руке в щель не пройти: невидимая стенка сразу за дверцами правой половины
            var blocker = Box(p, "DarkPassage", V(x0 + 0.1f, floorY, mid + 0.3f), V(x0 + 1.5f, floorY + 10f, z1 - wall), "WardrobeInside");
            Object.DestroyImmediate(blocker.GetComponent<Renderer>());
            var dark = blocker.AddComponent<DarkPassage>();
            dark.displayName = "Щель в шкафу";
            dark.blocker = blocker.GetComponent<Collider>();
            // Темнота: чёрный объём на всю правую половину. Снаружи с любого угла внутри ничего не видно,
            // изнутри его грани не рисуются (видны только лицевые). С фонариком в руке он пропадает.
            var shutter = Box(p, "Darkness", V(x0 + 0.05f, floorY, mid + 0.26f), V(x1 - wall - 0.02f, h - wall - 0.02f, z1 - wall - 0.02f), "Darkness");
            Object.DestroyImmediate(shutter.GetComponent<Collider>());
            dark.darkness = shutter.GetComponent<Renderer>();

            // Подставка для фонарика на полу у входа: положенный фонарик светит на весь шкаф, руки свободны
            var pad = Box(p, "FlashlightPad", V(x0 + 2.5f, floorY, z1 - 4f), V(x0 + 4.5f, floorY + 0.12f, z1 - 2f), "Cardboard");
            var spot = pad.AddComponent<FlashlightSpot>();
            spot.displayName = "Подставка для фонарика";
            var anchor = Group(p, "FlashlightAnchor");
            anchor.SetPositionAndRotation(V(x0 + 3.5f, floorY + 0.12f + 0.17f, z1 - 3f), Quaternion.Euler(0, 0, -90));   // линзой к автомату
            spot.anchor = anchor;
            var lamp = PointLight(p, "Wardrobe_Flashlight_Light", V(x0 + 6f, floorY + 7f, (mid + z1) * 0.5f), new Color(1f, 0.95f, 0.82f), 22f, 120f);
            lamp.GetUniversalAdditionalLightData().renderingLayers = DefaultRenderingLayer | DarkRenderingLayer;
            lamp.enabled = false;
            spot.lamp = lamp;
            dark.spot = spot;
            // Внутренность правой половины — за преградой, до задней стенки
            var interior = new Bounds();
            interior.SetMinMax(V(x0 + 1.5f, floorY, mid + 0.25f), V(x1 - wall, h - wall, z1 - wall));
            dark.interior = interior;
            return hingeR;
        }

        // Мини-автомат с жвачкой (≈30 см), фасадом на запад: красная подставка с монетоприёмником, ручкой и лотком,
        // сверху стеклянный шар с шариками-жвачками и батарейкой. Четыре монетки — три жвачки и батарейка.
        static void GumballMachine(Transform p, Vector3 c)
        {
            const float baseH = 3.6f, r = 2.3f;
            float front = c.x - 2f, top = c.y + baseH;
            Box(p, "Base", c + V(-2f, 0, -2f), c + V(2f, baseH, 2f), "Plastic_Red");
            Box(p, "Plate", V(front - 0.15f, c.y + 1.2f, c.z - 0.9f), V(front, c.y + 3.2f, c.z + 0.9f), "MetalLight");
            var slot = Box(p, "CoinSlot", V(front - 0.2f, c.y + 2.7f, c.z - 0.06f), V(front - 0.15f, c.y + 3.05f, c.z + 0.06f), "Ink");
            Object.DestroyImmediate(slot.GetComponent<Collider>());
            Box(p, "Flap", V(front - 0.15f, c.y + 0.2f, c.z - 0.7f), V(front, c.y + 1f, c.z + 0.7f), "MetalDark");
            Box(p, "Neck", c + V(-1.4f, baseH, -1.4f), c + V(1.4f, baseH + 0.4f, 1.4f), "MetalLight");

            // Ручка-барашек на передней пластине: поворачивается вокруг оси, смотрящей из автомата (−X)
            var knob = Group(p, "Knob");
            knob.SetPositionAndRotation(V(front - 0.35f, c.y + 2f, c.z), Quaternion.LookRotation(Vector3.left));
            var disc = Cyl(knob, "Disc", knob.position - V(0.1f, 0, 0), 0.5f, 0.2f, "MetalLight");
            disc.transform.rotation = Quaternion.Euler(0, 0, 90);
            disc.transform.position = knob.position;
            Box(knob, "Grip", knob.position + V(-0.35f, -0.6f, -0.12f), knob.position + V(-0.1f, 0.6f, 0.12f), "MetalDark");

            // Стеклянный шар с крышкой
            Vector3 globe = V(c.x, top + 0.4f + r, c.z);
            var glass = Sphere(p, "Globe", globe, r, "CapsuleGlass");
            Cyl(p, "Lid", globe + V(0, r - 0.3f, 0), 1.1f, 0.5f, "Plastic_Red");
            Cyl(p, "Lid_Lock", globe + V(0, r + 0.2f, 0), 0.25f, 0.4f, "MetalDark");

            // Шарики-жвачки внутри (нижняя половина шара) и батарейка среди них
            string[] colors = { "Plastic_Red", "Paint_Blue", "Mug", "Paint_Green", "Book_Orange", "ShoeWhite" };
            var balls = new System.Collections.Generic.List<GameObject>();
            var rnd2 = new System.Random(5);
            for (int i = 0; i < 18; i++)
            {
                float a = i * 2.4f, rad = 0.4f + (i % 5) * 0.32f, y = -1.3f + (i / 6) * 0.65f;
                var ball = Sphere(p, "Gumball", globe + V(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad), 0.42f, colors[rnd2.Next(colors.Length)]);
                Object.DestroyImmediate(ball.GetComponent<Collider>());
                balls.Add(ball);
            }
            var batteryLook = Battery(p, "Battery_InGlobe", globe + V(0.2f, -0.05f, 0.1f), V(90, 30, 0));
            Object.DestroyImmediate(batteryLook.GetComponent<Pickup>());
            foreach (var col in batteryLook.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
            foreach (var col in glass.GetComponents<Collider>()) Object.DestroyImmediate(col);
            // Шар без коллайдера, но за ним и подставкой — общий коллайдер-коробка, чтобы не пройти сквозь
            var hull = new GameObject("Hull");
            hull.transform.SetParent(p, false);
            hull.transform.position = globe;
            hull.AddComponent<BoxCollider>().size = V(r * 2f, r * 2f, r * 2f);

            // Точки выдачи: из заслонки — на пол перед автоматом
            var chute = Group(p, "Chute");
            chute.position = V(front - 0.2f, c.y + 0.6f, c.z);
            var tray = Group(p, "Tray");
            tray.position = V(front - 1.2f, c.y + 0.35f, c.z);

            // Призы: три жвачки (съедобные, 10 с без усталости) и батарейка
            var prizes = new System.Collections.Generic.List<Pickup>();
            for (int i = 0; i < 3; i++)
            {
                var gum = Item(p, "Gum_" + (i + 1), "gum", "Жвачка", tray.position, Vector3.zero, 0.8f, g =>
                    Sphere(g, "Ball", g.position, 0.35f, colors[i]));
                gum.handEuler = Vector3.zero;
                gum.gameObject.AddComponent<Edible>().verb = "Съесть";
                prizes.Add(gum);
            }
            prizes.Add(Battery(p, "Battery_Gumball", tray.position + V(0, BatteryRadius - 0.35f, 0), V(90, 0, 0)).GetComponent<Pickup>());

            foreach (var prize in prizes) prize.gameObject.SetActive(false);
            // На корне автомата: прицел по любой его части (подставка, шар, ручка) находит автомат
            var machine = p.gameObject.AddComponent<GumballMachine>();
            machine.displayName = "Автомат с жвачкой";
            machine.prizes = prizes.ToArray();
            // Гаснут по одному: три верхних шарика за три жвачки, четвёртой — батарейка в шаре
            machine.globeBalls = new[] { balls[17], balls[16], balls[15], batteryLook };
            machine.knob = knob;
            machine.chute = chute;
            machine.tray = tray;
            machine.coinClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/coin.wav");
            machine.crankClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/crank.wav");
        }

        // Четыре монетки для автомата: у автомата, в мастерской на рабочем столе, на полочке над дверью
        // мастерской (после паркура по стене), на столе со шредером (только на самолётике)
        static void Coins(Transform p)
        {
            float wardrobeMid = (WardrobeZ0 + WardrobeZ1) * 0.5f;
            Coin(p, "Coin_Wardrobe", V(WardrobeX0 + 3.5f, 1.6f, wardrobeMid + 3f));
            Coin(p, "Coin_Workshop", V(129f, SurfaceY(129f, 58f, 40f), 58f));
            Coin(p, "Coin_PaperShelf", V(CorX0 + 17.5f, PaperShelfTop, D + 3f));
            Coin(p, "Coin_ShredderTable", V(80f, TableTop, 254f));
        }

        // Монетка ≈2 см: латунный диск, лежит плашмя
        static void Coin(Transform p, string name, Vector3 at)
        {
            var coin = Item(p, name, "coin", "Монетка", at + V(0, 0.04f, 0), Vector3.zero, 0.8f, g =>
            {
                Cyl(g, "Disc", g.position - V(0, 0.04f, 0), 0.26f, 0.08f, "Brass");
                Cyl(g, "Rim", g.position + V(0, 0.04f, 0), 0.2f, 0.01f, "Mug");
            });
            coin.handEuler = new Vector3(70f, 0f, 0f);
        }

        // Пистолет с присоской на столе со шредером: смотрит назад, к шкафу — 2 поворота по 45°
        static void SuctionGunOnTable(Transform p, Transform doorHinge)
        {
            Vector3 c = V(100f, TableTop, 250f);
            var gunRoot = Group(p, "Gun");
            gunRoot.position = c;
            var model = Group(gunRoot, "Model");
            model.position = c;
            Box(model, "Body", c + V(-0.35f, 0.9f, -1.2f), c + V(0.35f, 1.6f, 1f), "Plastic_Red");
            Box(model, "Grip", c + V(-0.3f, 0f, -1.2f), c + V(0.3f, 0.9f, -0.5f), "Plastic_Red");
            var barrel = Cyl(model, "Barrel", c, 0.28f, 1.6f, "Plastic_Blue");
            barrel.transform.rotation = Quaternion.Euler(90, 0, 0);
            barrel.transform.position = c + V(0, 1.25f, 1.8f);
            var muzzle = Group(model, "Muzzle");
            muzzle.position = c + V(0, 1.25f, 2.6f);
            var dart = Group(model, "Dart");
            dart.position = c + V(0, 1.25f, 2.75f);
            var cup = Cyl(dart, "Cup", dart.position - V(0, 0.3f, 0), 0.45f, 0.6f, "Plastic_Red");
            cup.transform.rotation = Quaternion.Euler(90, 0, 0);
            cup.transform.position = dart.position;
            var trigger = Box(model, "Trigger", c + V(-0.12f, 0.55f, -0.45f), c + V(0.12f, 0.95f, -0.25f), "MetalDark");
            foreach (var col in dart.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);

            // Цель — середина правой дверцы у ручки, на высоте ствола
            var target = Group(doorHinge, "DartTarget");
            target.SetPositionAndRotation(V(WardrobeX0 - 0.35f, c.y + 1.25f, (WardrobeZ0 + WardrobeZ1) * 0.5f + 3f), Quaternion.Euler(0, 270, 0));

            // Ствол развёрнут от шкафа на 90°: ровно два поворота по 45° — и он смотрит на дверцу.
            // Свой коллайдер у каждой детали: так прицел отдельно попадает в курок.
            Vector3 toDoor = target.position - c;
            model.rotation = Quaternion.Euler(0, Mathf.Atan2(toDoor.x, toDoor.z) * Mathf.Rad2Deg - 90f, 0);

            var gun = model.gameObject.AddComponent<SuctionGun>();
            gun.displayName = "Пистолет с присоской";
            gun.model = model;
            gun.muzzle = muzzle;
            gun.dart = dart;
            gun.target = target;
            gun.doorPivot = doorHinge;
            // Сталкиваем к ближайшему краю стола: скользит по столешнице, пока центр не уйдёт за край на 1.5
            // (задняя часть уже не над столом), потом падает на пол чуть дальше
            float[] toEdge = { c.x - TableX0, TableX1 - c.x, c.z - TableZ0, TableZ1 - c.z };
            Vector3[] outward = { Vector3.left, Vector3.right, Vector3.back, Vector3.forward };
            int edge = 0;
            for (int i = 1; i < 4; i++) if (toEdge[i] < toEdge[edge]) edge = i;
            gun.slideTo = c + outward[edge] * (toEdge[edge] + 1.5f);
            Vector3 land = c + outward[edge] * (toEdge[edge] + 3f);
            gun.fallTo = V(land.x, SurfaceY(land.x, land.z, TableTop - 1f), land.z);   // y — уровень пола
            gun.shotClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ui_click.wav");
            var trig = trigger.AddComponent<GunTrigger>();
            trig.displayName = "Курок";
            trig.gun = gun;
        }

        // У моделей пака коллайдеры-коробки больше самих моделей (невидимые стены). Убираем все коллайдеры
        // и ставим каждой видимой части коллайдер по её сетке.
        static void ExactColliders(Transform root)
        {
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.GetComponent<Renderer>() != null)
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }

        // Обычный стол на четырёх тонких ножках: рядом нет ничего, с чего на него запрыгнуть (прыжок 2.2)
        static void ShredderTable(Transform p)
        {
            const float legs = 1f, board = 0.75f;
            Box(p, "Top", V(TableX0, TableTop - board, TableZ0), V(TableX1, TableTop, TableZ1), "DeskWood");
            foreach (var (x, z) in new[] { (TableX0 + 1, TableZ0 + 1), (TableX1 - 1 - legs, TableZ0 + 1), (TableX0 + 1, TableZ1 - 1 - legs), (TableX1 - 1 - legs, TableZ1 - 1 - legs) })
                Box(p, "Leg", V(x, 0, z), V(x + legs, TableTop - board, z + legs), "WoodDark");

            // Мини-шредер (примерно 16 × 11 × 12 см): корзинка-цилиндр и головка с режущей щелью сверху.
            // Самолётик перелетает его и падает в щель сверху.
            var shred = Group(p, "Shredder");
            Vector3 c = V(ShredderSlot.x, TableTop, ShredderSlot.z);
            Cyl(shred, "Bin", c, 1.5f, 2.2f, "ShredderBin");
            var head = Box(shred, "Head", c + V(-2f, 2.2f, -1.4f), c + V(2f, 2.9f, 1.4f), "PC");
            var slot = Box(shred, "Slot", c + V(-1.5f, 2.9f, -0.15f), c + V(1.5f, 2.95f, 0.15f), "Ink");
            Object.DestroyImmediate(slot.GetComponent<Collider>());
            var led = Box(shred, "Led", c + V(1.4f, 2.9f, 0.9f), c + V(1.7f, 2.96f, 1.2f), "Glow");
            Object.DestroyImmediate(led.GetComponent<Collider>());

            // Бумажная лапша в корзинке: растёт по Y от дна (опора группы — дно корзинки)
            var pile = Group(shred, "Shreds");
            pile.position = c + V(0, 0.15f, 0);
            var strips = Box(pile, "Strips", c + V(-1.05f, 0.15f, -1.05f), c + V(1.05f, 1.15f, 1.05f), "Paper");
            Object.DestroyImmediate(strips.GetComponent<Collider>());
            pile.localScale = new Vector3(1f, 0.3f, 1f);

            shredder = head.AddComponent<Shredder>();
            shredder.pile = pile;
            shredder.pileMax = 1.8f;
            shredder.shredClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/shredder.wav");
        }

        static void BedroomMaterials()
        {
            Mat("BedroomRug", new Color(0.78f, 0.7f, 0.58f), 0f, 0.05f);
            Mat("ShredderBin", new Color(0.2f, 0.2f, 0.22f), 0.3f, 0.4f);
            Mat("WardrobeWood", new Color(0.82f, 0.7f, 0.52f), 0f, 0.35f);
            Mat("WardrobeDoor", new Color(0.88f, 0.78f, 0.6f), 0f, 0.4f);
            Mat("WardrobeInside", new Color(0.12f, 0.1f, 0.08f), 0f, 0.2f);
            // Темнота в щели шкафа — неосвещаемый чёрный материал (свет и окружение на него не влияют)
            const string darkPath = MatDir + "/Darkness.mat";
            var darkness = AssetDatabase.LoadAssetAtPath<Material>(darkPath);
            if (darkness == null)
            {
                darkness = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(darkness, darkPath);
            }
            darkness.SetColor("_BaseColor", Color.black);
            mats["Darkness"] = darkness;
        }
    }
}
