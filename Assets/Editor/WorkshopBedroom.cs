using UnityEditor;
using UnityEngine;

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
            new Vector3(72f, 50f, 170f),
            new Vector3(74f, 45f, 200f),
            new Vector3(78f, 38f, 220f),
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

            // Тумбочка с ночником справа от кровати
            var nightstand = PrefabAt(furniture, Nappin + "(Prb)BedsideTable.prefab", 25f, 0f, frame.max.x + 6f, Room2Z1 - 9, 0f, "BedsideTable");
            var nb = FitBounds(nightstand, null);
            nightstand.transform.position += V(0, 0, Room2Z1 - 0.5f - nb.max.z);
            nb = FitBounds(nightstand, null);
            PrefabAt(furniture, Nappin + "(Prb)BedsideLight.prefab", 14f, 180f, nb.center.x, nb.center.z, nb.max.y, "BedsideTable_Light");

            // Письменный стол спинкой к северной стене правее тумбочки, стул перед ним — сиденьем к столу
            var desk = PrefabAt(furniture, Nappin + "(Prb)Desk.prefab", 13f, 90f, nb.max.x + 22f, Room2Z1 - 10, 0f, "Desk");
            var deskBox = FitBounds(desk, null);
            desk.transform.position += V(0, 0, Room2Z1 - 0.5f - deskBox.max.z);
            deskBox = FitBounds(desk, null);
            PrefabAt(furniture, Nappin + "(Prb)Chair1.prefab", 16f, 270f, deskBox.center.x - 3f, deskBox.min.z - 6f, 0f, "DeskChair");

            // Комод у южной стены справа от двери, свой закрытый шкаф у восточной стены
            var dresser = PrefabAt(furniture, Nappin + "(Prb)Dresser.prefab", 15.6f, 90f, 130, Room2Z0 + 8, 0f, "Dresser");
            var dresserBox = FitBounds(dresser, null);
            dresser.transform.position += V(0, 0, Room2Z0 + 0.6f - dresserBox.min.z);
            Wardrobe(Group(furniture, "Wardrobe"), W - T - 15f, Room2Z1 - 62f, Room2Z1 - 34f, 50f);

            // Модель «Lamp» — подвесной светильник (вешается от точки опоры вниз): люстра посреди комнаты
            var pendant = PrefabAt(furniture, Nappin + "(Prb)Lamp.prefab", 19f, 0f, 75, zMid + 8, 0f, "PendantLamp");
            pendant.transform.position += V(0, H - FitBounds(pendant, null).max.y, 0);

            ExactColliders(furniture);
        }

        // Закрытый двухстворчатый шкаф (1 × 0.6 × 2 м) у восточной стены, фасадом на запад
        static void Wardrobe(Transform p, float x0, float z0, float z1, float h)
        {
            float x1 = W - T, mid = (z0 + z1) * 0.5f;
            Box(p, "Plinth", V(x0 + 0.5f, 0, z0 + 0.5f), V(x1, 1.2f, z1 - 0.5f), "WoodDark");
            Box(p, "Body", V(x0, 1.2f, z0), V(x1, h, z1), "WardrobeWood");
            Box(p, "Cornice", V(x0 - 0.4f, h, z0 - 0.4f), V(x1, h + 0.8f, z1 + 0.4f), "WardrobeWood");
            Box(p, "Door_L", V(x0 - 0.3f, 1.6f, z0 + 0.4f), V(x0, h - 0.4f, mid - 0.1f), "WardrobeDoor");
            Box(p, "Door_R", V(x0 - 0.3f, 1.6f, mid + 0.1f), V(x0, h - 0.4f, z1 - 0.4f), "WardrobeDoor");
            float hy = h * 0.5f;
            Box(p, "Handle_L", V(x0 - 0.8f, hy, mid - 1.4f), V(x0 - 0.3f, hy + 5f, mid - 0.9f), "Metal");
            Box(p, "Handle_R", V(x0 - 0.8f, hy, mid + 0.9f), V(x0 - 0.3f, hy + 5f, mid + 1.4f), "Metal");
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
        }
    }
}
