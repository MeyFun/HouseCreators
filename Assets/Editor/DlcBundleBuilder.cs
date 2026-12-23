using System.IO;
using UnityEditor;
using UnityEngine;

namespace HouseCreators.EditorTools
{
    // Сборка DLC «Кухня» в отдельную папку StreamingAssets/DLC_Kitchen:
    //   dlc_kitchen.unity3d — AssetBundle с префабом локации
    //   manifest.json       — описание для DlcManager
    // Локацию DLC делает отдельный этап: нужно положить префаб Assets/DlcKitchen/Kitchen.prefab и нажать
    // Tools → HouseCreators → DLC: Build Kitchen Bundle. При покупке в магазине папка копируется в корень игры.
    public static class DlcBundleBuilder
    {
        const string PrefabPath = "Assets/DlcKitchen/Kitchen.prefab";
        const string OutDir = "Assets/StreamingAssets/DLC_Kitchen";
        const string BundleName = "dlc_kitchen.unity3d";
        const string PrefabName = "Kitchen";

        [MenuItem("Tools/HouseCreators/DLC: Build Kitchen Bundle")]
        public static void Build()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[DLC] Нет префаба " + PrefabPath +
                    " — сначала сделайте локацию DLC «Кухня» (префаб Kitchen в Assets/DlcKitchen).");
                return;
            }
            Directory.CreateDirectory(OutDir);
            var builds = new[]
            {
                new AssetBundleBuild { assetBundleName = BundleName, assetNames = new[] { PrefabPath } }
            };
            var manifest = BuildPipeline.BuildAssetBundles(OutDir, builds, BuildAssetBundleOptions.ChunkBasedCompression,
                EditorUserBuildSettings.activeBuildTarget);
            if (manifest == null)
            {
                Debug.LogError("[DLC] Не удалось собрать AssetBundle");
                return;
            }
            var data = new DlcManifest
            {
                id = DlcManager.KitchenId,
                title = "Кухня",
                bundle = BundleName,
                prefab = PrefabName,
            };
            File.WriteAllText(Path.Combine(OutDir, "manifest.json"), JsonUtility.ToJson(data, true));
            AssetDatabase.Refresh();
            Debug.Log("[DLC] Собрано: " + OutDir + " (" + BundleName + " + manifest.json). " +
                      "Магазин скопирует эту папку в корень игры при покупке.");
        }
    }
}
