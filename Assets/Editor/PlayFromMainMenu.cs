using UnityEditor;
using UnityEditor.SceneManagement;

namespace HouseCreators.EditorTools
{
    // Кнопка Play в редакторе всегда запускает игру с главного меню, какая бы сцена ни была открыта
    // (как в собранной игре, где MainMenu — первая сцена). Отключить: Tools/HouseCreators/Play From Main Menu.
    [InitializeOnLoad]
    public static class PlayFromMainMenu
    {
        const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        const string MenuPath = "Tools/HouseCreators/Play From Main Menu";
        const string PrefKey = "HouseCreators.PlayFromMainMenu";

        static PlayFromMainMenu()
        {
            EditorApplication.delayCall += Apply;
            // На всякий случай ставим стартовую сцену и в момент нажатия Play
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) Apply();
            };
        }

        static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        [MenuItem(MenuPath)]
        static void Toggle()
        {
            Enabled = !Enabled;
            Apply();
        }

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        static void Apply()
        {
            EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuScenePath) : null;
        }
    }
}
