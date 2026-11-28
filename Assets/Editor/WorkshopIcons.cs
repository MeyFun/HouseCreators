using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HouseCreators.EditorTools
{
    // Иконки предметов: каждый вид предмета (по itemId) отрисовывается своей же моделью на прозрачном фоне
    // в картинку 128×128 (Assets/UI/Icons/<id>.png) и прописывается всем таким предметам в Pickup.icon.
    // Новые предметы получают иконку сами при следующей сборке.
    public static partial class WorkshopRoomBuilder
    {
        const string IconDir = "Assets/UI/Icons";
        const int IconSize = 128, IconLayer = 31;

        static void BakeItemIcons()
        {
            if (!AssetDatabase.IsValidFolder(IconDir)) AssetDatabase.CreateFolder("Assets/UI", "Icons");
            var groups = Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .GroupBy(p => p.itemId).ToList();

            // Отдельная «фотостудия» далеко под сценой: своя камера и свет видят только слой иконок
            var camGo = new GameObject("IconCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = 1 << IconLayer;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 200f;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = false;
            camData.renderShadows = false;
            var lightGo = new GameObject("IconLight");
            lightGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.4f;
            light.GetUniversalAdditionalLightData().renderingLayers = DefaultRenderingLayer;
            var rt = new RenderTexture(IconSize, IconSize, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            var stage = new Vector3(0f, -800f, 0f);

            // Снимаем каждый вид предмета и крысу (её иконка нужна значку достижения «Крысиный обед»)
            var shots = groups.Select(g => (key: g.Key, go: g.First().gameObject)).ToList();
            if (ratModel != null) shots.Add(("rat", ratModel));

            foreach (var (key, source) in shots)
            {
                var src = source;
                var clone = Object.Instantiate(src);
                clone.SetActive(true);
                clone.transform.SetPositionAndRotation(stage, src.transform.rotation);
                foreach (var t in clone.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = IconLayer;
                var renderers = clone.GetComponentsInChildren<Renderer>().Where(r => !(r is LineRenderer)).ToArray();
                if (renderers.Length == 0) { Object.DestroyImmediate(clone); continue; }
                foreach (var r in renderers) r.renderingLayerMask = DefaultRenderingLayer;

                var b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                float radius = b.extents.magnitude;
                var view = new Vector3(-1f, 0.9f, -1.2f).normalized;   // три четверти сверху
                cam.transform.position = b.center + view * (radius * 4f + 1f);
                cam.transform.LookAt(b.center);
                cam.orthographicSize = radius * 1.05f;
                cam.Render();

                RenderTexture.active = rt;
                var tex = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, IconSize, IconSize), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes($"{IconDir}/{key}.png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(clone);
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(lightGo);

            AssetDatabase.Refresh();
            foreach (var (key, _) in shots)
            {
                string path = $"{IconDir}/{key}.png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                // В проекте по умолчанию спрайты импортируются листом (Multiple) — нужен один спрайт на картинку
                if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled
                    || importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                foreach (var p in groups.Where(g => g.Key == key).SelectMany(g => g))
                {
                    p.icon = sprite;
                    EditorUtility.SetDirty(p);
                }
            }
            Debug.Log($"[Workshop] Иконки предметов: {groups.Count} шт. в {IconDir}");
        }
    }
}
