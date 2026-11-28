using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HouseCreators.EditorTools
{
    // После сборки игры кладём музыку и звуки (Assets/Audio) в <Игра>_Data/StreamingAssets/SoundTracks:
    // оттуда их копирует покупка «Саундтрек» в магазине. В проекте файлы не дублируются.
    public class CopySoundtrackOnBuild : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64 && report.summary.platform != BuildTarget.StandaloneWindows) return;
            string exe = report.summary.outputPath;
            string data = Path.Combine(Path.GetDirectoryName(exe), Path.GetFileNameWithoutExtension(exe) + "_Data");
            string target = Path.Combine(data, "StreamingAssets", "SoundTracks");
            Directory.CreateDirectory(target);
            int n = 0;
            foreach (var file in Directory.GetFiles(Path.Combine(Application.dataPath, "Audio")))
            {
                if (file.EndsWith(".meta")) continue;
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
                n++;
            }
            Debug.Log($"[Build] Саундтрек: {n} файлов → {target}");
        }
    }
}
