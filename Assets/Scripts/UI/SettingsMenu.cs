using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HouseCreators
{
    // Настройки графики и звука. Значения сохраняются в PlayerPrefs и применяются при каждом запуске сцены.
    // Яркость — экспозиция глобального Volume (постобработка камеры), громкость — GameAudio (общая, музыка, звуки).
    // Чтобы яркость меняла и само меню, холст меню рисуется через камеру (Screen Space - Camera), а не поверх неё.
    // Разрешение экрана меняется только в собранной игре: в редакторе размер окна Game задаёт сам редактор.
    public class SettingsMenu : MonoBehaviour
    {
        public Dropdown resolution;
        public Slider brightness;
        public Slider master;
        public Slider music;
        public Slider effects;
        public Volume volume;
        public AudioClip musicClip;          // фоновая музыка, играет и в меню, и в игре
        public float maxExposure = 1.5f;   // яркость 0 → −1.5, 50 → 0, 100 → +1.5

        List<Resolution> resolutions;
        ColorAdjustments colorAdjustments;

        void Awake()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.nearClipPlane + 0.05f;   // ближе любого предмета в сцене
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        void Start()
        {
            if (volume != null) volume.profile.TryGet(out colorAdjustments);

            // Список разрешений без повторов (одно разрешение бывает с разной частотой обновления)
            resolutions = Screen.resolutions.GroupBy(r => (r.width, r.height)).Select(g => g.First()).ToList();
            resolution.ClearOptions();
            resolution.AddOptions(resolutions.Select(r => $"{r.width}×{r.height}").ToList());
            // Текущее окно может не совпадать ни с одним разрешением (например, окно Game в редакторе) —
            // тогда показываем разрешение монитора
            int currentIndex = resolutions.FindIndex(r => r.width == Screen.width && r.height == Screen.height);
            if (currentIndex < 0)
                currentIndex = resolutions.FindIndex(r => r.width == Screen.currentResolution.width && r.height == Screen.currentResolution.height);
            resolution.SetValueWithoutNotify(currentIndex >= 0 ? currentIndex : resolutions.Count - 1);

            Init(brightness, "settings_brightness", 50f, SetBrightness);
            Init(master, "settings_master", 100f, GameAudio.SetMaster);
            Init(music, "settings_music", 60f, GameAudio.SetMusic);
            Init(effects, "settings_effects", 80f, GameAudio.SetSfx);
            MusicPlayer.Play(musicClip);
            resolution.onValueChanged.AddListener(SetResolution);
        }

        static void Init(Slider slider, string key, float fallback, UnityEngine.Events.UnityAction<float> apply)
        {
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(key, fallback));
            apply(slider.value);
            slider.onValueChanged.AddListener(apply);
            slider.onValueChanged.AddListener(v => PlayStats.Setting(SettingName(key), $"{v:0}"));   // статистика
        }

        static string SettingName(string key) => key switch
        {
            "settings_brightness" => "Яркость",
            "settings_master" => "Общая громкость",
            "settings_music" => "Музыка",
            "settings_effects" => "Звуки",
            _ => key,
        };

        void SetResolution(int index)
        {
            var r = resolutions[index];
            Screen.SetResolution(r.width, r.height, Screen.fullScreenMode);
            PlayStats.Setting("Разрешение", $"{r.width}×{r.height}");
#if UNITY_EDITOR
            Debug.Log($"[Settings] Разрешение {r.width}×{r.height} применится в собранной игре (в редакторе окно Game не меняется)");
#endif
        }

        void SetBrightness(float value)
        {
            if (colorAdjustments != null)
            {
                colorAdjustments.postExposure.overrideState = true;
                colorAdjustments.postExposure.value = (value - 50f) / 50f * maxExposure;
            }
            Save("settings_brightness", value);
        }

        static void Save(string key, float value)
        {
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
        }
    }
}
