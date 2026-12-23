using System;
using System.IO;
using UnityEngine;

namespace HouseCreators
{
    // Что лежит в manifest.json папки DLC_Kitchen рядом с игрой
    [Serializable]
    public class DlcManifest
    {
        public string id = DlcManager.KitchenId;
        public string title = "Кухня";
        public string bundle = "dlc_kitchen.unity3d";
        public string prefab = "Kitchen";
    }

    // Переходник DLC «Кухня». DLC — отдельная папка DLC_Kitchen рядом с exe (в редакторе — в корне проекта):
    //   manifest.json       — id, название, имя AssetBundle и префаба локации
    //   dlc_kitchen.unity3d — AssetBundle с префабом Kitchen
    // Базовая игра сама находит папку, проверяет покупку в магазине, загружает префаб и ставит его в якорь DLC_Anchor.
    // Код основной игры при добавлении DLC менять не нужно.
    public static class DlcManager
    {
        public const string KitchenId = "dlc_kitchen";
        public const string FolderName = "DLC_Kitchen";

        // В сборке — папка с exe; в редакторе — корень проекта (рядом с Assets)
        public static string GameRoot => Path.GetDirectoryName(Application.dataPath);
        public static string DlcDir => Path.Combine(GameRoot, FolderName);

        // Откуда магазин копирует папку при покупке: в сборке и редакторе это StreamingAssets/DLC_Kitchen
        public static string SourceDir => Path.Combine(Application.streamingAssetsPath, FolderName);

        public static bool IsOwned => PlayerPrefs.GetInt("shop_" + KitchenId, 0) == 1;

        static DlcManifest cachedManifest;
        static bool manifestChecked;
        static string cachedDir;
        static AssetBundle loadedBundle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            manifestChecked = false;
            cachedManifest = null;
            cachedDir = null;
            loadedBundle = null;
        }

        // Папка DLC на месте и в ней есть и manifest.json, и AssetBundle
        public static bool HasContent
        {
            get
            {
                try { return ReadManifest() != null; }
                catch { return false; }
            }
        }

        // Куплено и файлы DLC на месте
        public static bool IsActive => IsOwned && HasContent;

        public static void Invalidate()
        {
            manifestChecked = false;
            cachedManifest = null;
        }

        public static DlcManifest ReadManifest()
        {
            string dir = DlcDir;
            if (manifestChecked && cachedDir == dir) return cachedManifest;
            manifestChecked = true;
            cachedDir = dir;
            cachedManifest = null;
            try
            {
                string path = Path.Combine(dir, "manifest.json");
                if (!File.Exists(path)) return null;
                var m = JsonUtility.FromJson<DlcManifest>(File.ReadAllText(path));
                if (m == null || string.IsNullOrEmpty(m.bundle) || string.IsNullOrEmpty(m.prefab)) return null;
                if (!File.Exists(Path.Combine(dir, m.bundle))) return null;
                cachedManifest = m;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DLC] Не удалось прочитать manifest.json: " + e.Message);
            }
            return cachedManifest;
        }

        // Копирует папку DLC из StreamingAssets в корень игры (как Soundtrack.Install у саундтрека).
        // Если папка уже лежит в корне — просто сообщает, что она есть.
        public static bool InstallFromStreaming()
        {
            try
            {
                Invalidate();
                if (Directory.Exists(DlcDir)) return true;
                if (!Directory.Exists(SourceDir)) return false;
                CopyDirectory(SourceDir, DlcDir);
                Invalidate();
                return Directory.Exists(DlcDir);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DLC] Не удалось скопировать папку DLC: " + e.Message);
                return false;
            }
        }

        static void CopyDirectory(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var file in Directory.GetFiles(from))
            {
                if (file.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
            }
            foreach (var dir in Directory.GetDirectories(from))
                CopyDirectory(dir, Path.Combine(to, Path.GetFileName(dir)));
        }

        // Загружает префаб локации из AssetBundle и ставит его в якорь сцены.
        public static GameObject Spawn(Transform anchor)
        {
            if (anchor == null || !IsActive) return null;
            try
            {
                var m = ReadManifest();
                if (m == null) return null;
                if (loadedBundle == null)
                {
                    string bundlePath = Path.Combine(DlcDir, m.bundle);
                    loadedBundle = AssetBundle.LoadFromFile(bundlePath);
                    if (loadedBundle == null)
                    {
                        Debug.LogWarning("[DLC] Не удалось загрузить AssetBundle: " + bundlePath);
                        return null;
                    }
                }
                var prefab = loadedBundle.LoadAsset<GameObject>(m.prefab);
                if (prefab == null)
                {
                    Debug.LogWarning("[DLC] В AssetBundle нет префаба «" + m.prefab + "»");
                    return null;
                }
                var instance = UnityEngine.Object.Instantiate(prefab, anchor);
                instance.name = prefab.name + " (DLC)";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                Debug.Log("[DLC] Локация «" + m.title + "» загружена из " + DlcDir);
                return instance;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DLC] Ошибка загрузки локации: " + e.Message);
                return null;
            }
        }
    }
}
