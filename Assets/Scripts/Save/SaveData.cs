using System;
using UnityEngine;

namespace HouseCreators
{
    // Содержимое файла сохранения (JSON). Предметы указываются номерами Pickup.saveId — их раздаёт генератор сцены.
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public float runTime;                 // сколько длится прохождение (для «Спринтера»)

        [Header("Игрок")]
        public Vector3 playerPosition;
        public float playerYaw, playerPitch;

        [Header("Инвентарь")]
        public int[] inventory;               // предметы в порядке стопок
        public int heldId = -1;
        public string[] everHad;
        public int collectedTotal;

        [Header("Предметы в мире")]
        public int[] gone;                    // уничтожены: съедены, брошены в автомат, ушли на верстак
        public int[] collected;               // хоть раз подобраны (для журнала задач)
        public WorldItem[] world;             // лежат в мире: где и включены ли

        [Header("Пульт и капсула")]
        public int capsuleState;
        public int[] bayBatteries;
        public bool mechanismOpened;
        public int[] mechanismGears;

        [Header("Головоломки")]
        public int trapSpacer = -1;           // распорка в мышеловке (-1 — не обезврежена)
        public bool trapCaughtRat;            // крысу заманили в мышеловку
        public Vector3 ratPosition;           // где лежит пойманная крыса
        public Quaternion ratRotation;
        public bool gapDone;
        public bool pultRopeDown;             // верёвка от пульта спущена до пола
        public int gumballGiven;
        public int flashlightOnSpot = -1;
        public bool[] recipesCrafted;

        [Header("Пистолет с присоской")]
        public int gunStage;
        public Quaternion gunModelRotation;
        public Vector3 gunPosition;
        public Quaternion gunRotation;

        [Header("Задачи")]
        public bool journalUnlocked;
        public string[] events;
        public int[] eventCounts;

        [Header("DLC")]
        public bool dlcActive;                // мир сохранён с загруженным DLC (гостиная/кухня уже сгенерированы)
    }

    [Serializable]
    public class WorldItem
    {
        public int id;
        public bool active;
        public Vector3 position;
        public Quaternion rotation;
    }
}
