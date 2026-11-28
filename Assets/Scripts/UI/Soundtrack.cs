using System;
using System.IO;
using UnityEngine;

namespace HouseCreators
{
    // Покупка «Саундтрек» в магазине: музыка и звуки игры копируются в папку SoundTracks рядом с exe.
    // Откуда: в сборке — StreamingAssets/SoundTracks (туда их кладёт CopySoundtrackOnBuild при сборке),
    // в редакторе — прямо из Assets/Audio. Сброс покупок папку удаляет.
    public static class Soundtrack
    {
        public static string TargetDir => Path.Combine(Path.GetDirectoryName(Application.dataPath), "SoundTracks");

        static string SourceDir => Application.isEditor
            ? Path.Combine(Application.dataPath, "Audio")
            : Path.Combine(Application.streamingAssetsPath, "SoundTracks");

        public static bool Install()
        {
            try
            {
                if (!Directory.Exists(SourceDir)) { Debug.LogWarning("[Soundtrack] Нет папки " + SourceDir); return false; }
                Directory.CreateDirectory(TargetDir);
                foreach (var file in Directory.GetFiles(SourceDir))
                {
                    if (file.EndsWith(".meta")) continue;
                    string to = Path.Combine(TargetDir, Path.GetFileName(file));
                    if (!File.Exists(to)) File.Copy(file, to);
                }
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[Soundtrack] " + e.Message); return false; }
        }

        public static void Remove()
        {
            try { if (Directory.Exists(TargetDir)) Directory.Delete(TargetDir, true); }
            catch (Exception e) { Debug.LogWarning("[Soundtrack] " + e.Message); }
        }
    }
}
