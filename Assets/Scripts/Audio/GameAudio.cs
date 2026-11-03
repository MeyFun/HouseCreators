using System;
using UnityEngine;

namespace HouseCreators
{
    // Громкость игры в одном месте (значения 0..1, хранятся в PlayerPrefs):
    //  Master — общая, действует на всё через AudioListener;
    //  Music  — фоновая музыка;
    //  Sfx    — звуки (шаги, прыжки, приземления).
    // Итоговая громкость звука = Master × своя группа.
    public static class GameAudio
    {
        public static float Master => PlayerPrefs.GetFloat("settings_master", 100f) / 100f;
        public static float Music => PlayerPrefs.GetFloat("settings_music", 60f) / 100f;
        public static float Sfx => PlayerPrefs.GetFloat("settings_effects", 80f) / 100f;

        // Источники музыки и звуков подписываются, чтобы сразу подхватить новую громкость
        public static event Action Changed;

        public static void SetMaster(float percent) => Set("settings_master", percent);
        public static void SetMusic(float percent) => Set("settings_music", percent);
        public static void SetSfx(float percent) => Set("settings_effects", percent);

        public static void Apply() => AudioListener.volume = Master;

        static void Set(string key, float percent)
        {
            PlayerPrefs.SetFloat(key, percent);
            PlayerPrefs.Save();
            Apply();
            Changed?.Invoke();
        }
    }
}
