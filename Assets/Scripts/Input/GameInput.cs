using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace HouseCreators
{
    public enum GameAction { Forward, Back, Left, Right, Jump, Run, Crouch, Interact, Inventory, Tasks, Pause }

    // Все клавиши игры в одном месте. Экран «Управление» меняет их на лету; назначения живут, пока игра запущена.
    // Игровые скрипты спрашивают не конкретную клавишу, а действие: GameInput.Held(GameAction.Jump).
    public static class GameInput
    {
        static readonly Dictionary<GameAction, Key> Defaults = new Dictionary<GameAction, Key>
        {
            { GameAction.Forward, Key.W }, { GameAction.Back, Key.S }, { GameAction.Left, Key.A }, { GameAction.Right, Key.D },
            { GameAction.Jump, Key.Space }, { GameAction.Run, Key.LeftCtrl }, { GameAction.Crouch, Key.LeftShift },
            { GameAction.Interact, Key.E }, { GameAction.Inventory, Key.Q }, { GameAction.Tasks, Key.Tab },
            { GameAction.Pause, Key.Escape },
        };

        static readonly Dictionary<GameAction, Key> bindings = new Dictionary<GameAction, Key>(Defaults);

        public static Key Get(GameAction action) => bindings[action];

        // Новая клавиша для действия. Если она уже занята другим действием — меняем их местами, чтобы не было дублей.
        public static void Rebind(GameAction action, Key key)
        {
            foreach (var pair in new Dictionary<GameAction, Key>(bindings))
                if (pair.Key != action && pair.Value == key) bindings[pair.Key] = bindings[action];
            bindings[action] = key;
        }

        public static bool Held(GameAction action) => Control(action)?.isPressed ?? false;
        public static bool Pressed(GameAction action) => Control(action)?.wasPressedThisFrame ?? false;
        public static bool Released(GameAction action) => Control(action)?.wasReleasedThisFrame ?? false;

        static KeyControl Control(GameAction action) => Keyboard.current?[bindings[action]];

        // Короткое имя клавиши для экрана управления и подсказок («E», «Space», «L Ctrl»)
        public static string KeyName(GameAction action) => KeyName(bindings[action]);

        public static string KeyName(Key key)
        {
            switch (key)
            {
                case Key.LeftShift: return "L Shift";
                case Key.RightShift: return "R Shift";
                case Key.LeftCtrl: return "L Ctrl";
                case Key.RightCtrl: return "R Ctrl";
                case Key.LeftAlt: return "L Alt";
                case Key.RightAlt: return "R Alt";
                case Key.Escape: return "Esc";
                case Key.Space: return "Space";
                case Key.Tab: return "Tab";
                case Key.Enter: return "Enter";
                case Key.Backspace: return "Backspace";
                case Key.UpArrow: return "↑";
                case Key.DownArrow: return "↓";
                case Key.LeftArrow: return "←";
                case Key.RightArrow: return "→";
            }
            // Имя по физической клавише, а не по раскладке: при русской раскладке E не превращается в «У»
            return key.ToString().Replace("Digit", "").Replace("Numpad", "Num ");
        }
    }
}
