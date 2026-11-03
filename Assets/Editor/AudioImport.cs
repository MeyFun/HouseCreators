using UnityEditor;
using UnityEngine;

namespace HouseCreators.EditorTools
{
    // Настройки импорта звуков из Assets/Audio:
    //  короткие эффекты (шаги, прыжок, приземление, отдышка) — загружены заранее и без сжатия,
    //  чтобы играли сразу по событию, без задержки на распаковку;
    //  музыка — потоком со сжатием, чтобы не держать 30+ секунд в памяти целиком.
    public class AudioImport : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            bool music = assetPath.Contains("music");
            settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = 0.7f;
            settings.preloadAudioData = !music;
            importer.defaultSampleSettings = settings;
            importer.loadInBackground = false;
        }
    }
}
