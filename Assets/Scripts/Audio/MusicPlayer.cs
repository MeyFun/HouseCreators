using UnityEngine;

namespace HouseCreators
{
    // Фоновая музыка: один проигрыватель на всю игру. Переживает смену сцен (меню → мастерская → меню),
    // поэтому музыка не начинается заново при каждой загрузке. Громкость — GameAudio.Music.
    public class MusicPlayer : MonoBehaviour
    {
        static MusicPlayer instance;
        AudioSource source;

        public static void Play(AudioClip clip)
        {
            if (clip == null) return;
            if (instance == null)
            {
                var go = new GameObject("Music");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<MusicPlayer>();
                instance.source = go.AddComponent<AudioSource>();
                instance.source.loop = true;
                instance.source.playOnAwake = false;
                instance.source.spatialBlend = 0f;
                instance.source.ignoreListenerPause = true;
            }
            instance.ApplyVolume();
            if (instance.source.clip == clip && instance.source.isPlaying) return;
            instance.source.clip = clip;
            instance.source.Play();
        }

        void OnEnable() => GameAudio.Changed += ApplyVolume;
        void OnDisable() => GameAudio.Changed -= ApplyVolume;

        void ApplyVolume() => source.volume = GameAudio.Music;
    }
}
