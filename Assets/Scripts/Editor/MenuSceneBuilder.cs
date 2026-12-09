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

        // Style B "Platform Floor" palette (Docs/UiStyle.json).
        static readonly Color Ink = new Color32(0x1C, 0x1F, 0x1D, 0xFF);
        static readonly Color Accent = new Color32(0xF2, 0xC2, 0x00, 0xFF);
        static readonly Color Paper = new Color32(0xF4, 0xF4, 0xEE, 0xFF);
        static readonly Color Green = new Color32(0x80, 0xC2, 0x41, 0xFF);

        static TMP_FontAsset font;
        static TMP_FontAsset bodyFont;

        public static void BuildAll()
        {
            ImportSprites();
            EnsureDoTweenSettings();
            FontAssetBuilder.Summary = "";
            font = FontAssetBuilder.BuildTitle();
            bodyFont = FontAssetBuilder.BuildBody();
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
            // name -> 9-slice border in pixels as (left, right, top, bottom), from the style guide
            var borders = new Dictionary<string, Vector4>
            {
                { "UI_Button_Normal", new Vector4(140, 76, 8, 8) },
                { "UI_Button_Hover", new Vector4(140, 76, 8, 8) },
                { "UI_Button_Pressed", new Vector4(140, 76, 8, 8) },
                { "UI_Button_Disabled", new Vector4(140, 76, 8, 8) },
                { "UI_Panel_Settings", new Vector4(28, 28, 92, 28) },
                { "UI_Panel_Pause", new Vector4(28, 28, 92, 28) },
                { "UI_Panel_GameOver", new Vector4(28, 28, 92, 28) },
                { "UI_Panel_HudChip", new Vector4(14, 14, 14, 14) },
                { "UI_Bar_Frame", new Vector4(12, 12, 12, 12) },
                { "UI_Bar_Fill", new Vector4(12, 12, 10, 10) },
                { "UI_Slider_Track", new Vector4(12, 12, 10, 10) },
                { "UI_Slider_Fill", new Vector4(12, 12, 10, 10) },
                { "UI_Dropdown_Box", new Vector4(16, 76, 12, 12) },
            };
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/UI" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = name.StartsWith("UI_Background") ? 2048 : name.StartsWith("UI_Icon") ? 256 : 1024;
                // Unity stores the border as (left, bottom, right, top).
                importer.spriteBorder = borders.TryGetValue(name, out Vector4 b) ? new Vector4(b.x, b.w, b.y, b.z) : Vector4.zero;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.textureCompression = name.StartsWith("UI_Background") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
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

        static TextMeshProUGUI AddText(RectTransform rect, string content, int size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool body = false)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = body ? bodyFont : font;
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

        static RectTransform NewUiScene(string canvasName, bool interactive, string backgroundSprite)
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
            AddImage(background, backgroundSprite, Color.white, false);
            return (RectTransform)canvasObject.transform;
        }

        // ---------- prefab ----------

        static GameObject BuildButtonPrefab()
        {
            RectTransform root = Node("MenuButton", null);
            Place(root, 0f, 0f, 560f, 132f);
            Image image = AddImage(root, "UI_Button_Normal", Color.white, true, true);
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = LoadSprite("UI_Button_Hover"),
                selectedSprite = LoadSprite("UI_Button_Hover"),
                pressedSprite = LoadSprite("UI_Button_Pressed"),
                disabledSprite = LoadSprite("UI_Button_Disabled"),
            };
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

            // Label starts 164 px from the left edge, after the black number box (136 px wide).
            RectTransform label = Node("ButtonText", root);
            Stretch(label, 164f, 0f, 70f, 0f);
            TextMeshProUGUI labelText = AddText(label, "BUTTON", 66, Ink, TextAlignmentOptions.Left);
            labelText.characterSpacing = 4f;
            labelText.enableAutoSizing = true;
            labelText.fontSizeMin = 36f;
            labelText.fontSizeMax = 66f;

            RectTransform number = Node("ButtonNumberText", root);
            number.anchorMin = new Vector2(0f, 0f);
            number.anchorMax = new Vector2(0f, 1f);
            number.pivot = new Vector2(0f, 0.5f);
            number.anchoredPosition = Vector2.zero;
            number.sizeDelta = new Vector2(136f, 0f);
            AddText(number, "1", 62, Paper);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, ButtonPrefabPath);
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        static Button AddButton(GameObject prefab, Transform parent, string name, string label, string number, float x, float y)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            Place((RectTransform)instance.transform, x, y, 560f, 132f);
            Transform text = instance.transform.GetChild(0);
            text.name = name + "Text";
            text.GetComponent<TextMeshProUGUI>().text = label;
            Transform numberText = instance.transform.GetChild(1);
            numberText.name = name + "NumberText";
            numberText.GetComponent<TextMeshProUGUI>().text = number;
            return instance.GetComponent<Button>();
        }

        // ---------- scenes ----------

        static void BuildSplash()
        {
            RectTransform canvas = NewUiScene("SplashCanvas", false, "UI_Background_Splash");

            RectTransform logo = Node("LogoGroup", canvas);
            Place(logo, 0f, 150f, 720f, 448f);
            var logoGroup = logo.gameObject.AddComponent<CanvasGroup>();
            RectTransform title = Node("LogoTitleImage", logo);
            Stretch(title);
            AddImage(title, "UI_Title_MainMenu", Color.white, false);

            RectTransform bar = Node("LoadingBar", canvas);
            Place(bar, 0f, -140f, 820f, 44f);
            AddImage(bar, "UI_Bar_Frame", Color.white, true);
            RectTransform fill = Node("LoadingBarFill", bar);
            Stretch(fill, 6f, 6f, 6f, 6f);
            Image fillImage = AddImage(fill, "UI_Bar_Fill", Accent, false);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 0f;

            RectTransform loading = Node("LoadingText", canvas);
            Place(loading, 0f, -195f, 820f, 44f);
            TextMeshProUGUI loadingText = AddText(loading, "Yükleniyor  %0", 30, Ink, TextAlignmentOptions.Center, true);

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
            RectTransform canvas = NewUiScene("MenuCanvas", true, "UI_Background_MainMenu");

            // Style guide positions are top-left pixels on 1920x1080: title at 150,300; buttons at x 1180, y 420 / 590 / 760.
            RectTransform titleGroup = Node("TitleGroup", canvas);
            Place(titleGroup, -360f, -40f, 900f, 560f);
            titleGroup.gameObject.AddComponent<TitleBreathing>();
            RectTransform title = Node("TitleImage", titleGroup);
            Stretch(title);
            AddImage(title, "UI_Title_MainMenu", Color.white, false);

            RectTransform buttons = Node("ButtonGroup", canvas);
            Place(buttons, 500f, -116f, 560f, 472f);
            Button play = AddButton(buttonPrefab, buttons, "PlayButton", "OYNA", "1", 0f, 170f);
            Button settings = AddButton(buttonPrefab, buttons, "SettingsButton", "AYARLAR", "2", 0f, 0f);
            Button quit = AddButton(buttonPrefab, buttons, "QuitButton", "ÇIKIŞ", "3", 0f, -170f);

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
            Place(window, 0f, 0f, 800f, 600f);
            AddImage(window, "UI_Panel_Settings", Color.white, true, true);
            SetField(transition, "window", window);

            RectTransform panelTitle = Node("SettingsTitleText", window);
            Place(panelTitle, 0f, 257f, 700f, 78f);
            AddText(panelTitle, "AYARLAR", 40, Ink);
            RectTransform volumeLabel = Node("VolumeLabelText", window);
            Place(volumeLabel, -110f, 120f, 380f, 50f);
            AddText(volumeLabel, "Ses düzeyi", 34, Ink, TextAlignmentOptions.Left, true);
            RectTransform volumeValue = Node("VolumeValueText", window);
            Place(volumeValue, 150f, 120f, 300f, 50f);
            TextMeshProUGUI volumeValueText = AddText(volumeValue, "%80", 34, Ink, TextAlignmentOptions.Right, true);

            Slider slider = BuildSlider(window);
            Button back = AddButton(buttonPrefab, window, "BackButton", "GERİ", "←", 0f, -170f);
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
            Place(root, 0f, 40f, 600f, 56f);
            var slider = root.gameObject.AddComponent<Slider>();

            RectTransform background = Node("SliderBackground", root);
            background.anchorMin = new Vector2(0f, 0.5f);
            background.anchorMax = new Vector2(1f, 0.5f);
            background.sizeDelta = new Vector2(0f, 24f);
            AddImage(background, "UI_Slider_Track", Color.white, true, true);

            RectTransform fillArea = Node("SliderFillArea", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(-28f, 24f);
            fillArea.anchoredPosition = new Vector2(-14f, 0f);
            RectTransform fill = Node("SliderFill", fillArea);
            fill.sizeDelta = new Vector2(24f, 0f);
            AddImage(fill, "UI_Slider_Fill", Green, true);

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
