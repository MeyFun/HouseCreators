using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HouseCreators.EditorTools
{
    // Меню по макетам ЛР2: префаб GameMenus со всеми экранами и сцена MainMenu (первая в Build Settings).
    // Картинки — Assets/UI/Sprites (взяты из папки ЛР2). Префаб генерируется кодом: ручные правки пропадут
    // при пересборке, поэтому положение и вид экранов меняем здесь. Координаты — доли экрана 1920×1080.
    public static class MenuBuilder
    {
        const string SpriteDir = "Assets/UI/Sprites";
        const string PrefabPath = "Assets/UI/GameMenus.prefab";
        const string ProfilePath = "Assets/UI/BrightnessProfile.asset";
        const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
        const string GameScenePath = "Assets/Scenes/Workshop_Room.unity";

        static readonly Color TitleColor = new Color(0.86f, 0.92f, 0.96f);
        static readonly Color PanelColor = new Color(0.16f, 0.36f, 0.46f, 0.92f);
        static readonly Color EdgeColor = new Color(0.55f, 0.8f, 0.92f, 0.8f);
        static readonly Color BarBack = new Color(0.07f, 0.18f, 0.25f, 1f);
        static readonly Color BarFill = new Color(0.33f, 0.69f, 0.93f);
        static readonly Color KeyColor = new Color(0.17f, 0.4f, 0.5f);

        static Font font;
        static DefaultControls.Resources skin;
        static MenuController controller;

        [MenuItem("Tools/HouseCreators/Build Menus")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ImportSprites();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            skin = new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
                checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
                dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
                mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
            };

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var menus = BuildMenus(BrightnessProfile());
            PrefabUtility.SaveAsPrefabAssetAndConnect(menus, PrefabPath, InteractionMode.AutomatedAction);
            MenuCamera();
            EditorSceneManager.SaveScene(scene, MenuScenePath);

            // Главное меню — первая сцена сборки, мастерская — сразу за ней
            var others = EditorBuildSettings.scenes.Where(s => s.path != MenuScenePath && s.path != GameScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MenuScenePath, true), new EditorBuildSettingsScene(GameScenePath, true) }
                .Concat(others).ToArray();
            Debug.Log("[Menu] Built " + PrefabPath + " and " + MenuScenePath);
        }

        // ================= Экраны =================

        static GameObject BuildMenus(VolumeProfile profile)
        {
            var root = new GameObject("GameMenus", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            controller = root.AddComponent<MenuController>();
            var settings = root.AddComponent<SettingsMenu>();
            var volume = root.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            settings.volume = volume;
            settings.musicClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/music_loop.wav");
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(root.transform, false);

            var t = root.transform;
            var main = MakeScreen(t, "Main", "bg_main.png");
            var start = MakeScreen(t, "Start", "bg_main.png");
            var achievements = MakeScreen(t, "Achievements", "bg_sub.png");
            var settingsScreen = MakeScreen(t, "Settings", "bg_settings.png");
            var graphics = MakeScreen(t, "Graphics", "bg_sub.png");
            var sound = MakeScreen(t, "Sound", "bg_sub.png");
            var controls = MakeScreen(t, "Controls", "bg_sub.png");
            var pause = PauseScreen(t, settingsScreen);

            // Главное меню
            OnOpen(Btn(main.transform, "btn_start.png", 0.5f, 0.60f), start);
            OnOpen(Btn(main.transform, "btn_achievements.png", 0.5f, 0.48f), achievements);
            OnOpen(Btn(main.transform, "btn_settings.png", 0.5f, 0.36f), settingsScreen);
            On(Btn(main.transform, "btn_exit.png", 0.5f, 0.24f), controller.Quit);

            // Начать игру: «Продолжить» неактивна, пока нет сохранений
            On(Btn(start.transform, "btn_new_game.png", 0.5f, 0.58f), controller.NewGame);
            Btn(start.transform, "btn_continue.png", 0.5f, 0.46f).interactable = false;
            On(Btn(start.transform, "btn_back.png", 0.5f, 0.20f), controller.Back);

            // Настройки
            OnOpen(Btn(settingsScreen.transform, "btn_graphics.png", 0.5f, 0.60f), graphics);
            OnOpen(Btn(settingsScreen.transform, "btn_sound.png", 0.5f, 0.48f), sound);
            OnOpen(Btn(settingsScreen.transform, "btn_controls.png", 0.5f, 0.36f), controls);
            On(Btn(settingsScreen.transform, "btn_back.png", 0.5f, 0.20f), controller.Back);

            GraphicsScreen(graphics.transform, settings);
            SoundScreen(sound.transform, settings);
            ControlsScreen(controls.transform);
            AchievementsScreen(achievements.transform);
            foreach (var sub in new[] { graphics, sound, controls, achievements })
                On(Btn(sub.transform, "btn_back.png", 0.5f, 0.12f, 400f), controller.Back);

            controller.mainScreen = main;
            controller.pauseScreen = pause;
            controller.allScreens = new[] { main, start, achievements, settingsScreen, graphics, sound, controls, pause };
            return root;
        }

        static GameObject PauseScreen(Transform parent, GameObject settingsScreen)
        {
            var pause = New(parent, "Pause");
            Stretch(pause);
            pause.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);

            var panel = New(pause.transform, "Panel");
            Place(panel, 0.5f, 0.5f, 560, 760);
            // Фон панели — кусок бирюзовой сетки с экранов настроек (правая часть, без шестерёнок):
            // ярко-синий чертёж из макета слишком контрастный на фоне игры
            var image = panel.AddComponent<RawImage>();
            image.texture = LoadSprite("bg_sub.png").texture;
            image.uvRect = new Rect(0.62f, 0.05f, 0.3f, 0.9f);
            image.color = new Color(0.85f, 0.85f, 0.85f, 0.96f);
            Edge(panel);
            var title = Txt(panel.transform, "МАСТЕРСКАЯ\nИЗОБРЕТАТЕЛЯ", 58, Color.white, TextAnchor.MiddleCenter, 0.5f, 0.84f, 520, 160);
            title.fontStyle = FontStyle.Bold;
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);

            On(Btn(panel.transform, "btn_continue.png", 0.5f, 0.56f, 420f), controller.Resume);
            OnOpen(Btn(panel.transform, "btn_settings.png", 0.5f, 0.42f, 420f), settingsScreen);
            On(Btn(panel.transform, "btn_exit.png", 0.5f, 0.14f, 420f), controller.ExitToMenu);
            return pause;
        }

        static void GraphicsScreen(Transform s, SettingsMenu settings)
        {
            Title(s, "ГРАФИКА");
            Label(s, "РАЗРЕШЕНИЕ ЭКРАНА", 0.60f);
            var dropdown = DefaultControls.CreateDropdown(skin);
            dropdown.transform.SetParent(s, false);
            Place(dropdown, 0.47f, 0.60f, 520, 72, new Vector2(0f, 0.5f));
            StyleDropdown(dropdown);
            settings.resolution = dropdown.GetComponent<Dropdown>();

            Label(s, "ЯРКОСТЬ", 0.48f);
            settings.brightness = MenuSlider(s, 0.48f, true);
        }

        static void SoundScreen(Transform s, SettingsMenu settings)
        {
            Title(s, "ЗВУК");
            Label(s, "ОБЩЕЕ", 0.62f);
            settings.master = MenuSlider(s, 0.62f, false);
            Label(s, "МУЗЫКА", 0.52f);
            settings.music = MenuSlider(s, 0.52f, false);
            Label(s, "ЭФФЕКТЫ", 0.42f);
            settings.effects = MenuSlider(s, 0.42f, false);
        }

        // Две колонки «действие — клавиша». Клавиша — кнопка: нажал и затем новую клавишу. Пауза (Esc) не меняется.
        static void ControlsScreen(Transform s)
        {
            Title(s, "УПРАВЛЕНИЕ");
            var menu = s.gameObject.AddComponent<ControlsMenu>();
            var left = new (string, GameAction?)[]
            {
                ("ПРЫЖОК", GameAction.Jump), ("ПАУЗА", null), ("ОТКРЫТЬ ИНВЕНТАРЬ", GameAction.Inventory),
                ("ОТКРЫТЬ ПАНЕЛЬ ЗАДАЧ", GameAction.Tasks), ("ВЗАИМОДЕЙСТВОВАТЬ", GameAction.Interact),
            };
            var right = new (string, GameAction?)[]
            {
                ("ВПЕРЁД", GameAction.Forward), ("ВЛЕВО", GameAction.Left), ("НАЗАД", GameAction.Back),
                ("ВПРАВО", GameAction.Right), ("БЕГ", GameAction.Run), ("ПРИСЕСТЬ", GameAction.Crouch),
            };
            var actions = new System.Collections.Generic.List<GameAction>();
            var labels = new System.Collections.Generic.List<Text>();

            void Row((string name, GameAction? action) row, int i, bool leftSide)
            {
                float y = 0.66f - i * 0.075f;
                float keyX = leftSide ? 0.445f : 0.555f;
                var name = Txt(s, row.name, 36, TitleColor, leftSide ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft,
                    leftSide ? 0.41f : 0.59f, y, 520, 60, new Vector2(leftSide ? 1f : 0f, 0.5f));
                name.gameObject.AddComponent<Shadow>();

                var key = New(s, "Key_" + row.name);
                Place(key, keyX, y, 120, 62);
                var image = key.AddComponent<Image>();
                image.sprite = skin.standard;
                image.type = Image.Type.Sliced;
                image.color = KeyColor;
                Edge(key);
                var text = Txt(key.transform, row.action.HasValue ? GameInput.KeyName(row.action.Value) : "Esc", 28, Color.white,
                    TextAnchor.MiddleCenter, 0.5f, 0.5f, 116, 58);
                if (!row.action.HasValue) return;

                var button = key.AddComponent<Button>();
                button.targetGraphic = image;
                AddMenuButton(key);
                UnityEventTools.AddIntPersistentListener(button.onClick, menu.StartListening, actions.Count);
                actions.Add(row.action.Value);
                labels.Add(text);
            }

            for (int i = 0; i < left.Length; i++) Row(left[i], i, true);
            for (int i = 0; i < right.Length; i++) Row(right[i], i, false);
            menu.actions = actions.ToArray();
            menu.keyLabels = labels.ToArray();
            Txt(s, "Нажмите на клавишу действия, затем новую клавишу. Esc — отмена", 28, new Color(0.7f, 0.82f, 0.9f),
                TextAnchor.MiddleCenter, 0.5f, 0.22f, 1400, 50);
        }

        static void AchievementsScreen(Transform s)
        {
            Title(s, "ДОСТИЖЕНИЯ");
            var menu = s.gameObject.AddComponent<AchievementsMenu>();
            menu.checkOn = LoadSprite("check_on.png");
            menu.checkOff = LoadSprite("check_off.png");
            string[] names = { "СОБРАТЬ ВСЕ ПРЕДМЕТЫ", "ПОДНЯТЬСЯ НА 2 МЕТРА", "ПРОЙТИ ВСЮ ИГРУ" };
            for (int i = 0; i < names.Length; i++)
            {
                float y = 0.68f - i * 0.13f;
                var check = New(s, "Check_" + i);
                Place(check, 0.262f, y, 64, 64);
                var checkImage = check.AddComponent<Image>();
                checkImage.sprite = menu.checkOff;
                checkImage.preserveAspect = true;

                var icon = New(s, "Icon_" + i);
                Place(icon, 0.318f, y, 124, 124);
                icon.AddComponent<Image>().sprite = LoadSprite($"ach_icon_{i}.png");

                var panel = New(s, "Panel_" + i);
                Place(panel, 0.35f, y, 760, 124, new Vector2(0f, 0.5f));
                panel.AddComponent<Image>().color = PanelColor;
                Edge(panel);
                var title = Txt(panel.transform, names[i], 46, Color.white, TextAnchor.MiddleLeft, 0f, 1f, 720, 64, new Vector2(0f, 1f));
                title.rectTransform.anchoredPosition = new Vector2(22, -6);
                title.gameObject.AddComponent<Shadow>();

                var bar = New(panel.transform, "Bar");
                var barRect = bar.GetComponent<RectTransform>();
                barRect.anchorMin = new Vector2(0f, 0f);
                barRect.anchorMax = new Vector2(1f, 0f);
                barRect.pivot = new Vector2(0.5f, 0f);
                barRect.offsetMin = new Vector2(18, 12);
                barRect.offsetMax = new Vector2(-18, 52);
                bar.AddComponent<Image>().color = BarBack;
                var fill = New(bar.transform, "Fill");
                Stretch(fill);
                fill.AddComponent<Image>().color = new Color(BarFill.r, BarFill.g, BarFill.b, 0.55f);
                var progress = Txt(bar.transform, "Прогресс:", 26, Color.white, TextAnchor.MiddleLeft, 0f, 0.5f, 500, 40, new Vector2(0f, 0.5f));
                progress.rectTransform.anchoredPosition = new Vector2(12, 0);
                var status = Txt(bar.transform, "ЗАБЛОКИРОВАНО", 26, Color.white, TextAnchor.MiddleRight, 1f, 0.5f, 300, 40, new Vector2(1f, 0.5f));
                status.rectTransform.anchoredPosition = new Vector2(-12, 0);

                menu.rows[i] = new AchievementsMenu.Row
                {
                    check = checkImage, fill = fill.GetComponent<RectTransform>(), progress = progress, status = status,
                };
            }
        }

        // ================= Элементы =================

        // Экран с фоном. Если для фона вырезаны шестерёнки (gears.json), берём фон без них
        // и кладём шестерёнки сверху отдельными вращающимися картинками.
        static GameObject MakeScreen(Transform parent, string name, string background)
        {
            var screen = New(parent, name);
            Stretch(screen);
            var image = screen.AddComponent<Image>();
            string key = Path.GetFileNameWithoutExtension(background).Replace("bg_", "");
            var gears = GearLayout().backgrounds.FirstOrDefault(b => b.key == key);
            image.sprite = LoadSprite(gears != null ? $"bg_{key}_nogears.png" : background);
            if (gears == null) return screen;

            foreach (var g in gears.gears)
            {
                var gear = New(screen.transform, "Gear");
                var rt = gear.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(g.x0, g.y0);
                rt.anchorMax = new Vector2(g.x1, g.y1);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var gearImage = gear.AddComponent<Image>();
                gearImage.sprite = LoadSprite(g.sprite);
                gearImage.raycastTarget = false;
                gear.AddComponent<SpinningGear>().speed = g.speed;
            }
            return screen;
        }

        // Разметка шестерёнок из скрипта подготовки картинок: прямоугольник в долях фона и скорость (°/с)
        [System.Serializable] class Gear { public string sprite; public float x0, y0, x1, y1, speed; }
        [System.Serializable] class GearBackground { public string key; public Gear[] gears; }
        [System.Serializable] class GearFile { public GearBackground[] backgrounds; }

        static GearFile GearLayout()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"{SpriteDir}/gears.json");
            return json != null ? JsonUtility.FromJson<GearFile>(json.text) : new GearFile { backgrounds = new GearBackground[0] };
        }

        // Кнопка-картинка из ЛР2 (текст нарисован на ней). Высота — по пропорциям картинки.
        static Button Btn(Transform parent, string sprite, float x, float y, float width = 470f)
        {
            var s = LoadSprite(sprite);
            var go = New(parent, Path.GetFileNameWithoutExtension(sprite));
            Place(go, x, y, width, width * s.rect.height / s.rect.width);
            var image = go.AddComponent<Image>();
            image.sprite = s;
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(0.9f, 0.9f, 0.9f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(0.9f, 0.9f, 0.9f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.75f);
            button.colors = colors;
            AddMenuButton(go);
            return button;
        }

        // Анимация наведения/нажатия и щелчок при клике
        static void AddMenuButton(GameObject go) =>
            go.AddComponent<MenuButton>().click = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ui_click.wav");

        static void On(Button button, UnityAction action) => UnityEventTools.AddPersistentListener(button.onClick, action);

        static void OnOpen(Button button, GameObject screen) =>
            UnityEventTools.AddObjectPersistentListener(button.onClick, controller.Open, screen);

        static void Title(Transform s, string text)
        {
            var title = Txt(s, text, 100, TitleColor, TextAnchor.MiddleCenter, 0.5f, 0.84f, 1400, 150);
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);
        }

        // Подпись слева от элемента настройки, выровнена по правому краю
        static void Label(Transform s, string text, float y)
        {
            var label = Txt(s, text, 42, TitleColor, TextAnchor.MiddleRight, 0.44f, y, 760, 70, new Vector2(1f, 0.5f));
            label.gameObject.AddComponent<Shadow>();
        }

        static Slider MenuSlider(Transform s, float y, bool scale)
        {
            var go = DefaultControls.CreateSlider(skin);
            go.transform.SetParent(s, false);
            Place(go, 0.47f, y, 520, 40, new Vector2(0f, 0.5f));
            go.transform.Find("Background").GetComponent<Image>().color = BarBack;
            go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = BarFill;
            var handle = go.transform.Find("Handle Slide Area/Handle");
            handle.GetComponent<Image>().color = new Color(0.78f, 0.86f, 0.9f);
            handle.GetComponent<RectTransform>().sizeDelta = new Vector2(40, 0);
            if (scale)
            {
                // Подписи шкалы 0 и 100 под концами ползунка
                Txt(go.transform, "0", 24, TitleColor, TextAnchor.MiddleCenter, 0f, 0f, 60, 30).rectTransform.anchoredPosition = new Vector2(0, -26);
                Txt(go.transform, "100", 24, TitleColor, TextAnchor.MiddleCenter, 1f, 0f, 60, 30).rectTransform.anchoredPosition = new Vector2(0, -26);
            }
            return go.GetComponent<Slider>();
        }

        static void StyleDropdown(GameObject dropdown)
        {
            dropdown.GetComponent<Image>().color = new Color(0.55f, 0.72f, 0.8f, 0.92f);
            foreach (var text in dropdown.GetComponentsInChildren<Text>(true))
            {
                text.font = font;
                text.fontSize = 36;
                text.color = new Color(0.08f, 0.18f, 0.25f);
            }
            dropdown.transform.Find("Arrow").GetComponent<Image>().color = new Color(0.08f, 0.18f, 0.25f);
            var template = dropdown.transform.Find("Template").GetComponent<RectTransform>();
            template.sizeDelta = new Vector2(0, 320);
            var item = dropdown.transform.Find("Template/Viewport/Content/Item").GetComponent<RectTransform>();
            item.sizeDelta = new Vector2(item.sizeDelta.x, 52);
            dropdown.transform.Find("Template/Viewport/Content").GetComponent<RectTransform>().sizeDelta = new Vector2(0, 56);
        }

        static Text Txt(Transform parent, string text, int size, Color color, TextAnchor align, float x, float y, float w, float h,
            Vector2? pivot = null)
        {
            var go = New(parent, "Text");
            Place(go, x, y, w, h, pivot);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        static void Edge(GameObject go)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = EdgeColor;
            outline.effectDistance = new Vector2(2, -2);
        }

        static GameObject New(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        static void Place(GameObject go, float x, float y, float w, float h, Vector2? pivot = null)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(x, y);
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = Vector2.zero;
        }

        static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // ================= Ресурсы =================

        static Sprite LoadSprite(string file) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteDir}/{file}") ?? throw new System.Exception("Нет спрайта " + file);

        // Картинки из ЛР2 импортируем как спрайты интерфейса (без mip-карт)
        static void ImportSprites()
        {
            AssetDatabase.Refresh();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SpriteDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.textureType == TextureImporterType.Sprite) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        // Профиль постобработки для яркости: Color Adjustments → Post Exposure
        static VolumeProfile BrightnessProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            if (!profile.TryGet(out ColorAdjustments adjustments))
            {
                adjustments = profile.Add<ColorAdjustments>();
                adjustments.name = "ColorAdjustments";
                AssetDatabase.AddObjectToAsset(adjustments, profile);
            }
            adjustments.postExposure.overrideState = true;
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static void MenuCamera()
        {
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cam.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            cam.AddComponent<UniversalAdditionalCameraData>();
            cam.AddComponent<AudioListener>();
        }
    }
}
