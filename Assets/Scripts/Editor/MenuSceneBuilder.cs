using System.Collections.Generic;
using MetroKapisi.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>Builds the Splash and MainMenu scenes and the reusable menu button prefab from code, so every object gets a clear name.</summary>
    public static class MenuSceneBuilder
    {
        public const string SplashPath = "Assets/Scenes/Splash.unity";
        public const string MenuPath = "Assets/Scenes/MainMenu.unity";
        public const string ButtonPrefabPath = "Assets/Prefabs/UI/MenuButton.prefab";
        const string UiFolder = "Assets/Art/UI/";

        // Placeholder palette until the style guide lands (station night blue, platform yellow, paper white).
        static readonly Color Ink = new Color32(0x0E, 0x13, 0x1C, 0xFF);
        static readonly Color Accent = new Color32(0xF5, 0xC4, 0x00, 0xFF);
        static readonly Color Paper = new Color32(0xF4, 0xF1, 0xE8, 0xFF);
        static readonly Color Muted = new Color32(0x9A, 0xA3, 0xB2, 0xFF);

        static TMP_FontAsset font;

        public static void BuildAll()
        {
            ImportSprites();
            EnsureDoTweenSettings();
            font = FontAssetBuilder.Build();
            GameObject buttonPrefab = BuildButtonPrefab();
            BuildSplash();
            BuildMainMenu(buttonPrefab);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SplashPath, true),
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(Kurulum.Sahne, true),
            };
            AssetDatabase.SaveAssets();
        }

        // ---------- DOTween setup ----------

        /// <summary>Same result as pressing "Setup DOTween" in its utility panel: a settings asset with the modules this project uses.</summary>
        static void EnsureDoTweenSettings()
        {
            const string path = "Assets/Resources/DOTweenSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<DG.Tweening.Core.DOTweenSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<DG.Tweening.Core.DOTweenSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }
            var serialized = new SerializedObject(settings);
            foreach (string module in new[] { "uiEnabled", "audioEnabled", "physicsEnabled", "physics2DEnabled", "spriteEnabled" })
            {
                var property = serialized.FindProperty("modules." + module);
                if (property == null) throw new System.Exception("DOTween module switch not found: " + module);
                property.boolValue = true;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        // ---------- import settings ----------

        static void ImportSprites()
        {
            // name -> 9-slice border in pixels (0 = not sliced) and max texture size
            var rules = new Dictionary<string, Vector2Int>
            {
                { "UI_Button_Primary", new Vector2Int(44, 128) },
                { "UI_Panel_Settings", new Vector2Int(40, 128) },
                { "UI_Bar_Frame", new Vector2Int(30, 64) },
                { "UI_Bar_Mask", new Vector2Int(30, 64) },
                { "UI_Bar_Fill", new Vector2Int(0, 32) },
                { "UI_Slider_Handle", new Vector2Int(0, 64) },
                { "UI_Background_Menu", new Vector2Int(0, 1024) },
            };
            AssetDatabase.Refresh();
            foreach (var rule in rules)
            {
                string path = UiFolder + rule.Key + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new System.Exception("UI image missing: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = rule.Value.y;
                importer.spriteBorder = Vector4.one * rule.Value.x;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        static Sprite LoadSprite(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiFolder + name + ".png");
            if (sprite == null) throw new System.Exception("Sprite not imported: " + name);
            return sprite;
        }

        // ---------- small builders ----------

        static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        static Image AddImage(RectTransform rect, string spriteName, Color color, bool sliced, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(spriteName);
            image.color = color;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = raycast;
            return image;
        }

        static TextMeshProUGUI AddText(RectTransform rect, string content, int size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            return text;
        }

        static void SetField(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null) throw new System.Exception("Field not found: " + target.GetType().Name + "." + field);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static RectTransform NewUiScene(string canvasName, bool interactive)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("MainCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            camera.orthographic = true;

            var canvasObject = new GameObject(canvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (interactive) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule), typeof(UiInputSetup));

            var background = Node("Background", canvasObject.transform);
            Stretch(background);
            AddImage(background, "UI_Background_Menu", Color.white, false);
            return (RectTransform)canvasObject.transform;
        }

        // ---------- prefab ----------

        static GameObject BuildButtonPrefab()
        {
            RectTransform root = Node("MenuButton", null);
            Place(root, 0f, 0f, 460f, 110f);
            Image image = AddImage(root, "UI_Button_Primary", Color.white, true, true);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.97f, 0.85f);
            colors.pressedColor = new Color(0.85f, 0.8f, 0.7f);
            button.colors = colors;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.Automatic;
            button.navigation = navigation;
            root.gameObject.AddComponent<CanvasGroup>();
            var source = root.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            root.gameObject.AddComponent<ButtonPunch>();
            root.gameObject.AddComponent<ButtonHoverScale>();
            var click = root.gameObject.AddComponent<ButtonClickSound>();
            SetField(click, "clip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX_Tick.wav"));

            RectTransform label = Node("ButtonText", root);
            Stretch(label, 0f, 10f, 0f, 0f);
            AddText(label, "BUTTON", 44, Ink);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, ButtonPrefabPath);
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        static Button AddButton(GameObject prefab, Transform parent, string name, string label, float x, float y, float width, float height)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            Place((RectTransform)instance.transform, x, y, width, height);
            Transform text = instance.transform.GetChild(0);
            text.name = name + "Text";
            text.GetComponent<TextMeshProUGUI>().text = label;
            return instance.GetComponent<Button>();
        }

        // ---------- scenes ----------

        static void BuildSplash()
        {
            RectTransform canvas = NewUiScene("SplashCanvas", false);

            RectTransform logo = Node("LogoGroup", canvas);
            Place(logo, 0f, 130f, 1500f, 320f);
            var logoGroup = logo.gameObject.AddComponent<CanvasGroup>();
            RectTransform title = Node("LogoTitleText", logo);
            Place(title, 0f, 50f, 1500f, 130f);
            AddText(title, "METRO KAPISI İTTİRİCİLERİ", 96, Paper);
            RectTransform subtitle = Node("LogoSubtitleText", logo);
            Place(subtitle, 0f, -70f, 1500f, 70f);
            AddText(subtitle, "押し屋  ·  Shinjuku sabah vardiyası", 44, Accent);

            RectTransform bar = Node("LoadingBar", canvas);
            Place(bar, 0f, -250f, 820f, 48f);
            AddImage(bar, "UI_Bar_Frame", Color.white, true);
            RectTransform mask = Node("LoadingBarMask", bar);
            Stretch(mask, 7f, 7f, 7f, 7f);
            AddImage(mask, "UI_Bar_Mask", Color.white, true);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RectTransform fill = Node("LoadingBarFill", mask);
            Stretch(fill);
            Image fillImage = AddImage(fill, "UI_Bar_Fill", Accent, false);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 0f;

            RectTransform loading = Node("LoadingText", canvas);
            Place(loading, 0f, -320f, 820f, 50f);
            TextMeshProUGUI loadingText = AddText(loading, "Yükleniyor  %0", 30, Muted);

            var controller = new GameObject("SplashController").AddComponent<SplashController>();
            SetField(controller, "logoGroup", logoGroup);
            SetField(controller, "logo", logo);
            SetField(controller, "fillImage", fillImage);
            SetField(controller, "loadingBar", bar);
            SetField(controller, "loadingText", loadingText);

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SplashPath);
        }

        static void BuildMainMenu(GameObject buttonPrefab)
        {
            RectTransform canvas = NewUiScene("MenuCanvas", true);

            RectTransform titleGroup = Node("TitleGroup", canvas);
            Place(titleGroup, 0f, 290f, 1500f, 300f);
            titleGroup.gameObject.AddComponent<TitleBreathing>();
            RectTransform title = Node("TitleText", titleGroup);
            Place(title, 0f, 40f, 1500f, 130f);
            AddText(title, "METRO KAPISI İTTİRİCİLERİ", 100, Paper);
            RectTransform subtitle = Node("SubtitleText", titleGroup);
            Place(subtitle, 0f, -75f, 1500f, 70f);
            AddText(subtitle, "押し屋  ·  Kapılar kapanmadan herkesi bindir", 42, Accent);

            RectTransform buttons = Node("ButtonGroup", canvas);
            Place(buttons, 0f, -110f, 520f, 460f);
            Button play = AddButton(buttonPrefab, buttons, "PlayButton", "OYNA", 0f, 140f, 460f, 110f);
            Button settings = AddButton(buttonPrefab, buttons, "SettingsButton", "AYARLAR", 0f, 0f, 460f, 110f);
            Button quit = AddButton(buttonPrefab, buttons, "QuitButton", "ÇIKIŞ", 0f, -140f, 460f, 110f);

            RectTransform version = Node("VersionText", canvas);
            version.anchorMin = version.anchorMax = version.pivot = new Vector2(1f, 0f);
            version.anchoredPosition = new Vector2(-36f, 20f);
            version.sizeDelta = new Vector2(600f, 40f);
            AddText(version, "DGD703 Final  ·  v0.1", 24, Muted, TextAlignmentOptions.BottomRight);

            // Settings panel (starts closed)
            RectTransform panel = Node("SettingsPanel", canvas);
            Stretch(panel);
            panel.gameObject.AddComponent<CanvasGroup>();
            var transition = panel.gameObject.AddComponent<PanelTransition>();
            RectTransform dimmer = Node("SettingsDimmer", panel);
            Stretch(dimmer);
            var dimmerImage = dimmer.gameObject.AddComponent<Image>();
            dimmerImage.color = new Color(0f, 0f, 0f, 0.62f);
            RectTransform window = Node("SettingsWindow", panel);
            Place(window, 0f, 0f, 780f, 520f);
            AddImage(window, "UI_Panel_Settings", Color.white, true, true);
            SetField(transition, "window", window);

            RectTransform panelTitle = Node("SettingsTitleText", window);
            Place(panelTitle, 0f, 180f, 700f, 80f);
            AddText(panelTitle, "AYARLAR", 60, Paper);
            RectTransform volumeLabel = Node("VolumeLabelText", window);
            Place(volumeLabel, -150f, 70f, 380f, 50f);
            AddText(volumeLabel, "Ses düzeyi", 34, Paper, TextAlignmentOptions.Left);
            RectTransform volumeValue = Node("VolumeValueText", window);
            Place(volumeValue, 190f, 70f, 300f, 50f);
            TextMeshProUGUI volumeValueText = AddText(volumeValue, "%80", 34, Accent, TextAlignmentOptions.Right);

            Slider slider = BuildSlider(window);
            Button back = AddButton(buttonPrefab, window, "BackButton", "GERİ", 0f, -160f, 320f, 96f);
            panel.gameObject.SetActive(false);

            var controllerObject = new GameObject("MenuController");
            var controller = controllerObject.AddComponent<MainMenuController>();
            SetField(controller, "playButton", play);
            SetField(controller, "settingsButton", settings);
            SetField(controller, "quitButton", quit);
            SetField(controller, "backButton", back);
            SetField(controller, "settingsPanel", transition);
            SetField(controller, "volumeSlider", slider);
            SetField(controller, "volumeValueText", volumeValueText);
            var intro = controllerObject.AddComponent<MenuIntroSequence>();
            SetArray(intro, "items", new Object[] { play.transform, settings.transform, quit.transform });

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), MenuPath);
        }

        static Slider BuildSlider(RectTransform parent)
        {
            RectTransform root = Node("VolumeSlider", parent);
            Place(root, 0f, 0f, 640f, 56f);
            var slider = root.gameObject.AddComponent<Slider>();

            RectTransform background = Node("SliderBackground", root);
            background.anchorMin = new Vector2(0f, 0.25f);
            background.anchorMax = new Vector2(1f, 0.75f);
            background.offsetMin = background.offsetMax = Vector2.zero;
            AddImage(background, "UI_Bar_Frame", Color.white, true, true);

            RectTransform fillArea = Node("SliderFillArea", root);
            fillArea.anchorMin = new Vector2(0f, 0.25f);
            fillArea.anchorMax = new Vector2(1f, 0.75f);
            fillArea.offsetMin = new Vector2(6f, 6f);
            fillArea.offsetMax = new Vector2(-22f, -6f);
            RectTransform fill = Node("SliderFill", fillArea);
            fill.sizeDelta = new Vector2(16f, 0f);
            AddImage(fill, "UI_Bar_Mask", Accent, true);

            RectTransform handleArea = Node("SliderHandleArea", root);
            Stretch(handleArea, 28f, 0f, 28f, 0f);
            RectTransform handle = Node("SliderHandle", handleArea);
            handle.sizeDelta = new Vector2(56f, 0f);
            Image handleImage = AddImage(handle, "UI_Slider_Handle", Color.white, false, true);

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            return slider;
        }
    }
}
