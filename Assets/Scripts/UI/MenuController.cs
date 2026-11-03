using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HouseCreators
{
    public enum MenuMode { MainMenu, InGame }

    // Переходы между экранами меню (схема из ЛР2). Один и тот же префаб GameMenus стоит в обеих сценах:
    //  MainMenu — сразу открыт главный экран;
    //  InGame   — меню скрыто, клавиша паузы (Esc) открывает паузу, оттуда — настройки или выход в главное меню.
    // «Назад» (кнопка или Esc) возвращает на предыдущий экран.
    public class MenuController : MonoBehaviour
    {
        public MenuMode mode = MenuMode.MainMenu;
        public string gameScene = "Workshop_Room";
        public string menuScene = "MainMenu";

        [Header("Экраны")]
        public GameObject mainScreen;
        public GameObject pauseScreen;
        public GameObject[] allScreens;

        readonly Stack<GameObject> history = new Stack<GameObject>();
        GameObject current;

        void Start()
        {
            GamePause.Reset();
            Show(null);
            if (mode == MenuMode.MainMenu)
            {
                Show(mainScreen);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void Update()
        {
            if (ControlsMenu.ConsumesEscape) return;   // Esc отменил переназначение клавиши — это не «Назад»

            if (mode == MenuMode.InGame && GameInput.Pressed(GameAction.Pause) && CraftingMenu.IsOpen)
            {
                // Esc в окне крафта закрывает окно, а не открывает паузу
                FindFirstObjectByType<CraftingMenu>().Close();
            }
            else if (mode == MenuMode.InGame && GameInput.Pressed(GameAction.Pause))
            {
                if (!GamePause.IsPaused) OpenPause();
                else Back();
            }
            else if (mode == MenuMode.MainMenu && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Back();
        }

        public void Open(GameObject screen)
        {
            history.Push(current);
            Show(screen);
        }

        public void Back()
        {
            if (history.Count == 0)
            {
                if (mode == MenuMode.InGame) Resume();
                return;
            }
            Show(history.Pop());
        }

        public void OpenPause()
        {
            GamePause.Set(true);
            history.Clear();
            Show(pauseScreen);
        }

        public void Resume()
        {
            history.Clear();
            Show(null);
            GamePause.Set(false);
        }

        public void NewGame()
        {
            GamePause.Reset();
            SceneManager.LoadScene(gameScene);
        }

        public void ExitToMenu()
        {
            GamePause.Reset();
            SceneManager.LoadScene(menuScene);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Show(GameObject screen)
        {
            foreach (var s in allScreens) s.SetActive(s == screen);
            current = screen;
        }
    }
}
