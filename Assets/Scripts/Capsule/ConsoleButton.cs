using System.Collections;
using UnityEngine;

namespace HouseCreators
{
    // Большая кнопка на пульте: переключает режим капсулы (уменьшение ↔ увеличение) и вдавливается при нажатии.
    // Цвет кнопки показывает текущий режим — как таблички рядом: синяя — уменьшение, красная — увеличение.
    // Табличка текущего режима светится, другая притушена.
    public class ConsoleButton : Interactable
    {
        public CapsuleMachine machine;
        public float pressDepth = 0.4f;
        public float pressTime = 0.15f;
        public Renderer shrinkLabel, growLabel;

        static readonly Color ShrinkColor = new Color(0.15f, 0.45f, 1f);
        static readonly Color GrowColor = new Color(1f, 0.2f, 0.15f);

        bool pressing;
        bool? shownGrow;
        Material buttonMat, shrinkMat, growMat;

        public override string GetAction(PlayerInteractor player) =>
            machine.IsBusy ? "" : machine.IsGrowMode
                ? "Сейчас: УВЕЛИЧЕНИЕ — вернуть уменьшение"
                : "Сейчас: УМЕНЬШЕНИЕ — включить увеличение";

        void Start()
        {
            // Свои копии материалов: меняем цвет только у этой кнопки и табличек
            buttonMat = GetComponent<Renderer>().material;
            if (shrinkLabel != null) shrinkMat = shrinkLabel.material;
            if (growLabel != null) growMat = growLabel.material;
        }

        // Режим меняется кнопкой и при загрузке сохранения — цвет догоняет его здесь
        void Update()
        {
            bool grow = machine.IsGrowMode;
            if (shownGrow == grow) return;
            shownGrow = grow;
            Glow(buttonMat, grow ? GrowColor : ShrinkColor, 1.5f);
            Glow(shrinkMat, ShrinkColor, grow ? 0f : 2f);
            Glow(growMat, GrowColor, grow ? 2f : 0f);
        }

        static void Glow(Material m, Color c, float intensity)
        {
            if (m == null) return;
            m.SetColor("_BaseColor", intensity > 0f ? c : c * 0.35f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
        }

        public override string GetStatus(PlayerInteractor player) => "Капсула уже работает";

        public override void Interact(PlayerInteractor player)
        {
            machine.ToggleGrowMode();
            PlayStats.Log(machine.IsGrowMode ? "Переключил капсулу в режим увеличения" : "Переключил капсулу в режим уменьшения");
            PressVisual();
        }

        // Только анимация нажатия (для вступления: учёный нажимает кнопку, режим не переключаем)
        public void PressVisual()
        {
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
