using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HouseCreators.EditorTools
{
    // Кинематографические вставки мастерской (часть генератора Workshop_Room):
    //  - модель учёного «Protective suit man» (Assets/Protection_suite) в масштабе мира ×25;
    //  - отдельная кинематографическая камера;
    //  - объект CinematicDirector со ссылками на игрока, капсулу, кнопку и модель.
    public static partial class WorkshopRoomBuilder
    {
        const string ScientistPrefabPath = "Assets/Protection_suite/Prefab/Mesh_protective suit.prefab";
        const string SuitTexDir = "Assets/Protection_suite/Textures/";

        static void Cinematic(Transform room)
        {
            SuitMaterials();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ScientistPrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[Workshop] Нет модели учёного " + ScientistPrefabPath + " — кинематика без модели");
                return;
            }

            var scientist = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            scientist.name = "Ucheny";
            scientist.transform.SetParent(room, false);
            PrefabUtility.UnpackPrefabInstance(scientist, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            scientist.transform.position = new Vector3(70f, 0f, 15f);
            scientist.transform.rotation = Quaternion.identity;
            scientist.transform.localScale = Vector3.one * 25f;

            // Коллайдеры не нужны: модель только для сцены
            foreach (var col in scientist.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

            // Материал костюма переводим на URP Lit с текстурами пака (родной шейдер Standard в URP не работает)
            var skin = scientist.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skin != null)
            {
                var matsForSkin = skin.sharedMaterials;
                for (int i = 0; i < matsForSkin.Length; i++)
                    matsForSkin[i] = i == 0 ? mats["Suit"] : mats["SuitGlass"];
                skin.sharedMaterials = matsForSkin;
                skin.updateWhenOffscreen = true;
            }

            var actor = scientist.AddComponent<ScientistActor>();
            scientist.SetActive(false);

            // Кинематографическая камера (включается только режиссёром)
            var camGo = new GameObject("KinematicCamera");
            camGo.transform.SetParent(room, false);
            camGo.transform.position = new Vector3(26f, 30f, 5f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 600f;
            cam.depth = 5f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            camGo.SetActive(false);

            // Режиссёр вставок
            var dirGo = new GameObject("Kinematic");
            dirGo.transform.SetParent(room, false);
            var dir = dirGo.AddComponent<CinematicDirector>();
            dir.player = Object.FindFirstObjectByType<TinyPlayerController>();
            dir.interactor = Object.FindFirstObjectByType<PlayerInteractor>();
            dir.machine = machine;
            dir.consoleButton = Object.FindFirstObjectByType<ConsoleButton>();
            dir.scientist = actor;
            dir.cinematicCamera = cam;
            dir.cinematicCameraObject = camGo;
            dir.playerCamera = dir.player != null ? dir.player.GetComponentInChildren<Camera>(true) : null;

            dir.consoleStand = new Vector3(70f, 0f, 15f);
            dir.consoleYaw = 0f;
            dir.capsuleDoor = new Vector3(43.5f, 0f, 28.5f);
            dir.capsuleStand = new Vector3(32f, 1.55f, 40f);
            dir.capsuleYaw = 135f;
            dir.scientistScale = 25f;
            dir.modelHeight = 1.88f;

            // На время вступления прячем коробки и прочие ступени маршрута у пульта — потом они появляются
            var floorRoute = room.Find("Route_1_Floor");
            dir.hideDuringIntro = floorRoute != null ? new[] { floorRoute.gameObject } : new GameObject[0];

            AssetDatabase.SaveAssets();
        }

        // Материалы учёного: URP Lit с картами костюма и прозрачное стекло шлема
        static void SuitMaterials()
        {
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(SuitTexDir + "T_Protective suit_AlbedoTransparency.tga");
            var metallic = AssetDatabase.LoadAssetAtPath<Texture2D>(SuitTexDir + "T_Protective suit_MetallicSmoothness.tga");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(SuitTexDir + "T_Protective suit_Normal.tga");
            var ao = AssetDatabase.LoadAssetAtPath<Texture2D>(SuitTexDir + "T_Protective suit_Mixed_AO.tga");

            Mat("Suit", Color.white, 0.2f, 0.55f, null, albedo);
            var suit = mats["Suit"];
            if (metallic != null)
            {
                suit.SetTexture("_MetallicGlossMap", metallic);
                suit.EnableKeyword("_METALLICSPECGLOSSMAP");
                suit.SetFloat("_Metallic", 1f);
                suit.SetFloat("_Smoothness", 1f);
            }
            if (normal != null)
            {
                suit.SetTexture("_BumpMap", normal);
                suit.EnableKeyword("_NORMALMAP");
                suit.SetFloat("_BumpScale", 1f);
            }
            if (ao != null)
            {
                suit.SetTexture("_OcclusionMap", ao);
                suit.EnableKeyword("_OCCLUSIONMAP");
                suit.SetFloat("_OcclusionStrength", 1f);
            }
            EditorUtility.SetDirty(suit);

            Mat("SuitGlass", new Color(0.72f, 0.86f, 1f, 0.32f), 0.2f, 0.92f, null, null, null, true);
            EditorUtility.SetDirty(mats["SuitGlass"]);
        }
    }
}
