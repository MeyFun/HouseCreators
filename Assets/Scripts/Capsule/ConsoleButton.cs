using System.Collections;
using UnityEngine;

namespace HouseCreators
{
    // Большая кнопка на пульте: переключает режим капсулы (уменьшение ↔ увеличение) и вдавливается при нажатии.
    public class ConsoleButton : Interactable
    {
        public CapsuleMachine machine;
        public float pressDepth = 0.4f;
        public float pressTime = 0.15f;

        bool pressing;

        public override string GetAction(PlayerInteractor player) =>
            machine.IsBusy ? "" : machine.IsGrowMode ? "Вернуть режим уменьшения" : "Включить режим увеличения";

        public override string GetStatus(PlayerInteractor player) => "Капсула уже работает";

        public override void Interact(PlayerInteractor player)
        {
            machine.ToggleGrowMode();
            PlayStats.Log(machine.IsGrowMode ? "Переключил капсулу в режим увеличения" : "Переключил капсулу в режим уменьшения");
            if (!pressing) StartCoroutine(Press());
        }

        IEnumerator Press()
        {
            pressing = true;
            Vector3 up = transform.localPosition;
            Vector3 down = up - Vector3.up * pressDepth;
            for (float t = 0f; t < 1f; t += Time.deltaTime / pressTime)
            {
                transform.localPosition = Vector3.Lerp(up, down, t);
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / pressTime)
            {
                transform.localPosition = Vector3.Lerp(down, up, t);
                yield return null;
            }
            transform.localPosition = up;
            pressing = false;
        }
    }
}
