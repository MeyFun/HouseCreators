using UnityEngine;

namespace HouseCreators.Dlc
{
    // Небольшие правки базовой сцены, нужные только при загруженном DLC.
    // Здесь: входная дверь с лестницы открывается почти настежь к западной стене,
    // чтобы её полотно не мешало кататься по ковру-треку.
    public class DlcKitchenRuntime : MonoBehaviour
    {
        void Awake()
        {
            var entryDoor = FindFirstObjectByType<DlcDoor>();
            if (entryDoor != null) entryDoor.openAngle = 165f;
        }
    }
}
