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
        public UnityEngine.UI.Button continueButton;   // «Продолжить» доступна, только если есть сохранение

        readonly Stack<GameObject> history = new Stack<GameObject>();
        GameObject current;

        void Start()
        {
            GamePause.Reset();
            Show(null);
            RefreshContinueButton();
            if (mode == MenuMode.MainMenu)
            {
                Show(mainScreen);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void Update()
        {
            if (CinematicDirector.Playing) return;     // во время вступления и финала пауза не открывается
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
            if (GamePause.IsPaused) PlayStats.Log("Закрыл паузу, вернулся в игру");
            history.Clear();
            Show(null);
            GamePause.Set(false);
        }

        // Новая игра стирает сохранение, «Продолжить» загружает его
        public void NewGame()
        {
            PlayStats.Log("Нажал «Новая игра»");
            SaveSystem.Delete();
            SaveSystem.LoadOnStart = false;
            CinematicDirector.PlayIntroOnStart = true;   // новая игра начинается со вступления
            GamePause.Reset();
            SceneManager.LoadScene(gameScene);
        }

        // «Продолжить» доступна, только если сохранение есть и его можно загрузить при текущем DLC
        public void RefreshContinueButton()
        {
            if (continueButton != null) continueButton.interactable = SaveSystem.CanContinue;
        }

        public void Continue()
        {
            if (!SaveSystem.CanContinue)
            {
                RefreshContinueButton();
                return;
            }
            PlayStats.Log("Нажал «Продолжить»");
            SaveSystem.LoadOnStart = true;
            CinematicDirector.PlayIntroOnStart = false;
            GamePause.Reset();
            SceneManager.LoadScene(gameScene);
        }

        public void ExitToMenu()
        {
            PlayStats.Log("Вышел в главное меню");
            var save = FindFirstObjectByType<SaveSystem>();
            if (save != null) save.Save();
            GamePause.Reset();
            SceneManager.LoadScene(menuScene);
        }

        public void Quit()
        {
            PlayStats.Log("Нажал «Выход»");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Show(GameObject screen)
        {
            if (screen != null && screen != current) PlayStats.Log($"Открыл экран «{ScreenTitle(screen.name)}»");
            foreach (var s in allScreens) s.SetActive(s == screen);
            current = screen;
        }

        // Названия экранов для статистики
        static string ScreenTitle(string name) => name switch
        {
            "Main" => "Главное меню",
            "Start" => "Начать игру",
            "Achievements" => "Достижения",
            "Settings" => "Настройки",
            "Graphics" => "Графика",
            "Sound" => "Звук",
            "Controls" => "Управление",
            "Shop" => "Магазин",
            "Pause" => "Пауза",
            _ => name,
        };
    }
}
