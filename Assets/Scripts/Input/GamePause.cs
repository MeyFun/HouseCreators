using UnityEngine;

namespace HouseCreators
{
    // Общий флаг паузы: пока он поднят, игровые скрипты не читают ввод (ходьба, E, инвентарь),
    // а время стоит. Ставит и снимает его меню паузы.
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }

        public static void Set(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }

        // При загрузке сцены (например, выход в главное меню) пауза не должна «переехать» с нами
        public static void Reset()
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }
}
