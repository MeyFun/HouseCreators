using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HouseCreators
{
    // Сохранение прохождения в save.json (папка данных игры). Висит на игроке.
    //  Пишется: при выходе в меню, при закрытии игры и раз в autosaveInterval секунд.
    //  Читается: если игру запустили кнопкой «Продолжить» (LoadOnStart) — на первом кадре после Start всех объектов
    //  сцена приводится к сохранённому состоянию. Пройденная игра сохранение удаляет.
    public class SaveSystem : MonoBehaviour
    {
        public float autosaveInterval = 30f;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
        public static bool HasSave => File.Exists(FilePath);

        // Сохранение было сделано в мире с загруженным DLC: тогда при сбросе DLC «Продолжить» нельзя,
        // пока DLC снова не куплен — иначе игрок окажется за калиткой, которая должна быть преградой.
        public static bool SaveRequiresDlc
        {
            get
            {
                if (!HasSave) return false;
                try
                {
                    var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                    return data != null && data.dlcActive;
                }
                catch { return false; }
            }
        }

        public static bool CanContinue => HasSave && (!SaveRequiresDlc || DlcManager.IsActive);

        public static bool LoadOnStart;          // ставит меню перед загрузкой сцены
        public static float LoadedRunTime;       // время прохождения до загрузки (достижение «Спринтер»)

        // Все предметы уровня по номеру — собираются до того, как что-то будет подобрано или уничтожено
        readonly Dictionary<int, (Pickup item, GameObject go)> items = new Dictionary<int, (Pickup, GameObject)>();

        TinyPlayerController player;
        PlayerInventory inventory;
        CapsuleMachine machine;
        float nextAutosave;
        bool finished;

        void Awake()
        {
            player = GetComponent<TinyPlayerController>();
            inventory = GetComponent<PlayerInventory>();
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.saveId > 0) items[p.saveId] = (p, p.gameObject);
            if (!LoadOnStart) LoadedRunTime = 0f;
        }

        void OnEnable()
        {
            GameEvents.Happened += OnEvent;
            Application.quitting += SaveIfPlaying;
        }

        void OnDisable()
        {
            GameEvents.Happened -= OnEvent;
            Application.quitting -= SaveIfPlaying;
        }

        IEnumerator Start()
        {
            machine = FindFirstObjectByType<CapsuleMachine>();
            nextAutosave = Time.unscaledTime + autosaveInterval;
            if (!LoadOnStart) yield break;
            LoadOnStart = false;
            yield return null;   // все Start отработали — теперь можно менять состояние
            Load();
        }

        void Update()
        {
            if (Time.unscaledTime < nextAutosave) return;
            nextAutosave = Time.unscaledTime + autosaveInterval;
            Save();
        }

        void OnEvent(string id)
        {
            if (id != "game_finished") return;
            finished = true;
            Delete();
        }

        void SaveIfPlaying() => Save();

        public static void Delete()
        {
            if (HasSave) File.Delete(FilePath);
        }

        // ---------- Запись ----------

        public void Save()
        {
            if (finished || machine != null && machine.IsBusy) return;   // капсула уже запущена — сохранять нечего
            if (CinematicDirector.Playing) return;                        // во вступлении и финале не сохраняем
            if (CraftingMenu.IsOpen) FindFirstObjectByType<CraftingMenu>().Close();   // детали с верстака — обратно в инвентарь

            var data = new SaveData
            {
                runTime = LoadedRunTime + Time.timeSinceLevelLoad,
                playerPosition = player.SafePosition,
                playerYaw = player.transform.eulerAngles.y,
                playerPitch = player.Pitch,
                collectedTotal = inventory.CollectedTotal,
                everHad = inventory.EverHadIds.ToArray(),
                dlcActive = DlcManager.IsActive,
            };

            var inInventory = new HashSet<Pickup>();
            var stackIds = new List<int>();
            foreach (var stack in inventory.Stacks)
                foreach (var item in stack.items)
                {
                    inInventory.Add(item);
                    stackIds.Add(item.saveId);
                }
            data.inventory = stackIds.ToArray();
            data.heldId = inventory.Held != null ? inventory.Held.saveId : -1;

            var gone = new List<int>();
            var collected = new List<int>();
            var world = new List<WorldItem>();
            foreach (var pair in items)
            {
                var (item, go) = pair.Value;
                if (!ReferenceEquals(item, null) && item.Collected) collected.Add(pair.Key);
                if (go == null) { gone.Add(pair.Key); continue; }          // объект уничтожен
                if (item == null || inInventory.Contains(item)) continue;  // вставлен в механизм / в инвентаре
                world.Add(new WorldItem { id = pair.Key, active = go.activeSelf, position = go.transform.position, rotation = go.transform.rotation });
            }
            data.gone = gone.ToArray();
            data.collected = collected.ToArray();
            data.world = world.ToArray();

            if (machine != null)
            {
                data.capsuleState = (int)machine.State;
                if (machine.bay != null) data.bayBatteries = machine.bay.InstalledIds;
            }
            var mechanism = FindFirstObjectByType<GearMechanism>();
            if (mechanism != null) { data.mechanismOpened = mechanism.Opened; data.mechanismGears = mechanism.InstalledIds; }
            var trap = FindFirstObjectByType<MouseTrap>();
            if (trap != null) { data.trapSpacer = trap.SpacerId; data.trapCaughtRat = trap.CaughtRat; }
            var rat = FindFirstObjectByType<Rat>();
            if (rat != null && !rat.Alive) { data.ratPosition = rat.transform.position; data.ratRotation = rat.transform.rotation; }
            var gap = FindFirstObjectByType<MagnetGap>();
            if (gap != null) data.gapDone = gap.Done;
            var pultRope = FindFirstObjectByType<RopeDrop>();
            if (pultRope != null) data.pultRopeDown = pultRope.Dropped;
            var gumball = FindFirstObjectByType<GumballMachine>();
            if (gumball != null) data.gumballGiven = gumball.Given;
            var spot = FindFirstObjectByType<FlashlightSpot>();
            if (spot != null) data.flashlightOnSpot = spot.PlacedId;
            var bench = FindFirstObjectByType<Workbench>();
            if (bench != null) data.recipesCrafted = bench.recipes.Select(r => r.crafted).ToArray();
            var gun = FindFirstObjectByType<SuctionGun>();
            if (gun != null)
            {
                data.gunStage = gun.StageIndex;
                data.gunModelRotation = gun.model.rotation;
                data.gunPosition = gun.transform.position;
                data.gunRotation = gun.transform.rotation;
            }
            var journal = GetComponent<TaskJournal>();
            if (journal != null) data.journalUnlocked = journal.Unlocked;
            var (events, counts) = GameEvents.Snapshot();
            data.events = events;
            data.eventCounts = counts;

            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
        }

        // ---------- Чтение ----------

        void Load()
        {
            if (!HasSave) return;
            SaveData data;
            try { data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)); }
            catch (System.Exception e) { Debug.LogWarning("[Save] Не удалось прочитать сохранение: " + e.Message); return; }
            if (data.dlcActive && !DlcManager.IsActive)
            {
                Debug.LogWarning("[Save] Сохранение создано с DLC, но DLC сейчас недоступен — загрузка отменена");
                return;
            }

            LoadedRunTime = data.runTime;
            GameEvents.Restore(data.events, data.eventCounts);

            // Отметки «подобран» — до того, как у вставленных предметов удалится компонент
            foreach (int id in data.collected ?? new int[0]) if (Find(id) is Pickup p) p.Collected = true;
            foreach (int id in data.gone ?? new int[0]) if (items.TryGetValue(id, out var e) && e.go != null) Destroy(e.go);

            // Предметы, которые где-то стоят: батарейки в отсеке, шестерёнки, распорка, фонарик на подставке
            if (machine != null && machine.bay != null) foreach (int id in data.bayBatteries ?? new int[0]) if (Find(id) is Pickup b) machine.bay.Install(b);
            var mechanism = FindFirstObjectByType<GearMechanism>();
            if (mechanism != null)
            {
                if (data.mechanismOpened) mechanism.RestoreOpened();
                foreach (int id in data.mechanismGears ?? new int[0]) if (Find(id) is Pickup g) mechanism.Install(g);
            }
            if (data.trapSpacer > 0 && Find(data.trapSpacer) is Pickup spacer) FindFirstObjectByType<MouseTrap>()?.Disarm(spacer);
            if (data.trapCaughtRat)
            {
                FindFirstObjectByType<MouseTrap>()?.RestoreCaught();
                FindFirstObjectByType<Rat>()?.RestoreDead(data.ratPosition, data.ratRotation);
            }
            if (data.gapDone) FindFirstObjectByType<MagnetGap>()?.RestoreDone();
            if (data.pultRopeDown) FindFirstObjectByType<RopeDrop>()?.Drop();
            FindFirstObjectByType<GumballMachine>()?.RestoreGiven(data.gumballGiven);

            // Предметы в мире: включены ли и где лежат (призы автомата выкатились, подобранные спрятаны)
            foreach (var w in data.world ?? new WorldItem[0])
            {
                if (!(Find(w.id) is Pickup p)) continue;
                p.transform.SetPositionAndRotation(w.position, w.rotation);
                p.gameObject.SetActive(w.active);
            }
            if (data.flashlightOnSpot > 0 && Find(data.flashlightOnSpot) is Pickup light) FindFirstObjectByType<FlashlightSpot>()?.Place(light);

            // Инвентарь и что в руках
            foreach (int id in data.inventory ?? new int[0]) if (Find(id) is Pickup p) inventory.Add(p, false);
            inventory.RestoreStats(data.collectedTotal, data.everHad);
            if (data.heldId > 0 && Find(data.heldId) is Pickup held)
                inventory.Hold(inventory.Stacks.ToList().FindIndex(s => s.id == held.itemId));

            var bench = FindFirstObjectByType<Workbench>();
            if (bench != null && data.recipesCrafted != null)
                for (int i = 0; i < bench.recipes.Length && i < data.recipesCrafted.Length; i++) bench.recipes[i].crafted = data.recipesCrafted[i];

            FindFirstObjectByType<SuctionGun>()?.Restore(data.gunStage, data.gunModelRotation, data.gunPosition, data.gunRotation);
            if (machine != null) machine.RestoreState((CapsuleState)data.capsuleState);

            if (data.journalUnlocked)
            {
                GetComponent<TaskJournal>()?.Unlock(true);
                var note = FindFirstObjectByType<TaskNote>();
                if (note != null) Destroy(note.gameObject);
            }

            player.RestorePose(data.playerPosition, data.playerYaw, data.playerPitch);
            Debug.Log("[Save] Прохождение загружено");
            PlayStats.Log($"Загрузил сохранение (до этого играл {data.runTime / 60f:0} мин)");
        }

        // Живой предмет по номеру (null, если уничтожен или у него уже нет компонента Pickup)
        Pickup Find(int id) => items.TryGetValue(id, out var e) && e.item != null ? e.item : null;
    }
}
