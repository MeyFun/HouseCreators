using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseCreators
{
    // Экран «Управление»: у каждого действия кнопка с текущей клавишей. Нажал на неё — «...», нажал новую клавишу —
    // она назначена (если клавиша была занята, действия меняются клавишами). Esc — отмена.
    // Назначения хранит GameInput: они действуют до закрытия игры.
    public class ControlsMenu : MonoBehaviour
    {
        public GameAction[] actions;
        public Text[] keyLabels;

        int listening = -1;
        static bool anyListening;
        static int finishFrame = -1;

        // Пока ждём клавишу (и в кадре, где закончили), MenuController не должен считать Esc командой «Назад»
        public static bool ConsumesEscape => anyListening || finishFrame == Time.frameCount;

        void OnEnable() => Refresh();

        void OnDisable() => Stop();

        public void StartListening(int index)
        {
            listening = index;
            anyListening = true;
            // Снимаем фокус с кнопки: иначе Space/Enter, назначенные как новая клавиша, снова «нажмут» её
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            Refresh();
        }

        void Stop()
        {
            listening = -1;
            anyListening = false;
            finishFrame = Time.frameCount;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (listening < 0 || keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                Stop();
                Refresh();
                return;
            }
            foreach (var key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;
                GameInput.Rebind(actions[listening], key.keyCode);
                PlayStats.Log($"Переназначил клавишу «{actions[listening]}» на {GameInput.KeyName(key.keyCode)}");
                Stop();
                Refresh();
                return;
            }
        }

        void Refresh()
        {
            for (int i = 0; i < actions.Length; i++)
                keyLabels[i].text = i == listening ? "..." : GameInput.KeyName(actions[i]);
        }
    }
}
