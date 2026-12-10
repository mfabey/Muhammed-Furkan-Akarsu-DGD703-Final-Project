using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using MetroKapisi.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>
    /// Reads the "Tabela" style guide (Docs/UiStyle.json) and turns its element lists into named UI objects.
    /// Positions, sizes, colours, fonts and texts all come from that file, so the scenes follow the design frames.
    /// </summary>
    public static class UiStyleBuilder
    {
        public const string StylePath = "Docs/UiStyle.json";
        public const string UiFolder = "Assets/Art/UI/";
        public const string ButtonPrefabPath = "Assets/Prefabs/UI/SignButton.prefab";
        public const string WorldLabelPrefabPath = "Assets/Prefabs/UI/WorldLabel.prefab";
        const string MainButtonSprite = "UI_Button_Play_Normal.png";
        const string ClickSoundPath = "Assets/Audio/SFX_Tick.wav";
        static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

        public static Dictionary<string, object> Style;
        public static Dictionary<string, TMP_FontAsset> Fonts;
        static GameObject buttonPrefab;

        /// <summary>The plate used for pop-ups, speech balloons and runner marks in the game scene.</summary>
        public static GameObject WorldLabelPrefab;

        /// <summary>Loads the style guide, applies the sprite import settings, builds the font assets and the button prefab.</summary>
        public static void Prepare()
        {
            Style = (Dictionary<string, object>)JsonReader.Parse(File.ReadAllText(StylePath));
            ImportSprites();
            EnsureDoTweenSettings();
            Fonts = FontAssetBuilder.BuildAll(Style);
            buttonPrefab = null;
            buttonPrefab = BuildButtonPrefab();
            WorldLabelPrefab = BuildWorldLabelPrefab();
        }

        // ---------- style values ----------

        public static Color Hex(string hex)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out Color color)) throw new System.Exception("Bad colour in style guide: " + hex);
            return color;
        }

        /// <summary>Colour by its style guide name, such as yamanote_yesili.</summary>
        public static Color StyleColor(string name)
        {
            var colors = (Dictionary<string, object>)Style["colors"];
            return Hex((string)((Dictionary<string, object>)colors[name])["hex"]);
        }

        public static List<object> Elements(string screen)
        {
            var screens = (Dictionary<string, object>)Style["screens"];
            return (List<object>)((Dictionary<string, object>)screens[screen])["ogeler"];
        }

        /// <summary>Element by path inside a screen, such as "MenuBox/BtnPlay".</summary>
        public static Dictionary<string, object> Element(string screen, string path)
        {
            List<object> list = Elements(screen);
            Dictionary<string, object> found = null;
            foreach (string part in path.Split('/'))
            {
                found = null;
                foreach (object item in list)
                {
                    var element = (Dictionary<string, object>)item;
                    if ((string)element["ad"] == part) { found = element; break; }
                }
                if (found == null) throw new System.Exception("Style guide element not found: " + screen + "/" + path);
                list = found.TryGetValue("cocuklar", out object children) ? (List<object>)children : new List<object>();
            }
            return found;
        }

        static float Number(object value) { return (float)System.Convert.ToDouble(value, CultureInfo.InvariantCulture); }

        static Vector2 Pair(object value)
        {
            var list = (List<object>)value;
            return new Vector2(Number(list[0]), Number(list[1]));
        }

        static string Text(Dictionary<string, object> element, string key)
        {
            return element.TryGetValue(key, out object value) ? value as string : null;
        }

        // ---------- import settings ----------

        static void ImportSprites()
        {
            AssetDatabase.Refresh();
            foreach (var pair in (Dictionary<string, object>)Style["sprites"])
            {
                var entry = (Dictionary<string, object>)pair.Value;
                string path = UiFolder + (string)entry["file"];
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new System.Exception("Sprite file missing: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = (string)entry["filter"] == "Point" ? FilterMode.Point : FilterMode.Bilinear;
                importer.maxTextureSize = (int)Number(entry["maxSize"]);
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                // Style guide order is left, right, top, bottom; Unity stores the border as (left, bottom, right, top).
                var border = entry["nineSlice_LRTB_px"] as Dictionary<string, object>;
                importer.spriteBorder = border == null
                    ? Vector4.zero
                    : new Vector4(Number(border["left"]), Number(border["bottom"]), Number(border["right"]), Number(border["top"]));
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        public static Sprite LoadSprite(string file)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiFolder + file);
            if (sprite == null) throw new System.Exception("Sprite not imported: " + file);
            return sprite;
        }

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

        // ---------- element builder ----------

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Moves the pivot without moving the object. Punch and pulse animations scale around the pivot.</summary>
        public static void SetPivot(RectTransform rect, Vector2 pivot)
        {
            Vector2 delta = pivot - rect.pivot;
            rect.pivot = pivot;
            rect.anchoredPosition += new Vector2(delta.x * rect.sizeDelta.x, delta.y * rect.sizeDelta.y);
        }

        /// <summary>Builds one element of a screen with all its children and returns it.</summary>
        public static RectTransform Build(string screen, string path, Transform parent)
        {
            return Build(Element(screen, path), parent);
        }

        public static RectTransform Build(Dictionary<string, object> element, Transform parent)
        {
            string name = (string)element["ad"];
            if (buttonPrefab != null && name.StartsWith("Btn")) return BuildButton(element, parent);

            RectTransform rect = Node(name, parent);
            ApplyRect(rect, element);
            ApplyGraphic(rect, element);
            BuildChildren(element, rect);
            return rect;
        }

        static void BuildChildren(Dictionary<string, object> element, Transform parent)
        {
            if (!element.TryGetValue("cocuklar", out object children)) return;
            foreach (object child in (List<object>)children) Build((Dictionary<string, object>)child, parent);
        }

        static void ApplyRect(RectTransform rect, Dictionary<string, object> element)
        {
            string anchor = Text(element, "anchor") ?? "top-left";
            rect.pivot = Pair(element["pivot"]);
            if (anchor == "bottom-stretch")
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.offsetMin = new Vector2(Number(element["left"]), 0f);
                rect.offsetMax = new Vector2(-Number(element["right"]), 0f);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, Number(element["height"]));
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, Number(element["posY"]));
                return;
            }
            Vector2 point;
            switch (anchor)
            {
                case "top-left": point = new Vector2(0f, 1f); break;
                case "top-right": point = new Vector2(1f, 1f); break;
                case "top-center": point = new Vector2(0.5f, 1f); break;
                case "bottom-left": point = new Vector2(0f, 0f); break;
                case "bottom-right": point = new Vector2(1f, 0f); break;
                default: throw new System.Exception("Unknown anchor in style guide: " + anchor);
            }
            rect.anchorMin = rect.anchorMax = point;
            rect.anchoredPosition = Pair(element["anchoredPosition"]);
            rect.sizeDelta = Pair(element["size"]);
        }

        static void ApplyGraphic(RectTransform rect, Dictionary<string, object> element)
        {
            string type = (string)element["tur"];
            float alpha = element.ContainsKey("alfa") ? Number(element["alfa"]) : 1f;
            if (type == "TextMeshProUGUI")
            {
                ApplyText(rect.gameObject.AddComponent<TextMeshProUGUI>(), element);
                return;
            }
            if (type == "Image (sprite)")
            {
                var image = rect.gameObject.AddComponent<Image>();
                ApplySprite(image, element, (string)element["sprite"]);
                image.raycastTarget = false;
                return;
            }
            string hex = Text(element, "renk");
            if (hex == null) return;   // empty container
            var flat = rect.gameObject.AddComponent<Image>();
            Color color = Hex(hex);
            color.a = alpha;
            flat.color = color;
            flat.raycastTarget = false;
        }

        static void ApplySprite(Image image, Dictionary<string, object> element, string file)
        {
            image.sprite = LoadSprite(file);
            image.color = Hex(Text(element, "renk") ?? "#FFFFFF");
            bool sliced = (Text(element, "imageType") ?? "Sliced") == "Sliced";
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced;
            image.pixelsPerUnitMultiplier = element.ContainsKey("pixelsPerUnitMultiplier") ? Number(element["pixelsPerUnitMultiplier"]) : 1f;
        }

        /// <summary>Dark text on a light plate gets the widened ink material, see FontAssetBuilder.Ink.</summary>
        public static bool IsDarkInk(Color color)
        {
            return color.r * 0.3f + color.g * 0.6f + color.b * 0.1f < 0.3f;
        }

        static void ApplyText(TextMeshProUGUI text, Dictionary<string, object> element)
        {
            string fontName = (string)element["font"];
            if (!Fonts.TryGetValue(fontName, out TMP_FontAsset font)) throw new System.Exception("Font asset not built: " + fontName);
            text.font = font;
            text.text = (string)element["metin"];
            text.fontSize = Number(element["punto"]);
            Color color = Hex((string)element["renk"]);
            if (element.ContainsKey("alfa")) color.a = Number(element["alfa"]);
            text.color = color;
            if (IsDarkInk(color)) text.fontSharedMaterial = FontAssetBuilder.Ink(font, text.fontSize);
            string alignment = Text(element, "hiza") ?? "Left + Middle";
            text.alignment = alignment.StartsWith("Center") ? TextAlignmentOptions.Center
                : alignment.StartsWith("Right") ? TextAlignmentOptions.Right
                : TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.extraPadding = true;
            text.raycastTarget = false;
        }

        // ---------- button prefab ----------

        /// <summary>The reusable lightbox button: sprite swap, punch, label tint and click sound. Built from the secondary button of the main menu.</summary>
        static GameObject BuildButtonPrefab()
        {
            RectTransform root = Build("Screen_MainMenu", "MenuBox/BtnSettings", null);
            root.gameObject.name = "SignButton";
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.anchoredPosition = Vector2.zero;
            SetPivot(root, Centre);   // the punch grows from the middle of the button

            var image = root.GetComponent<Image>();
            image.raycastTarget = true;
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            // The art carries every state, so Image.color stays white and only the sprite changes.
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = LoadSprite("UI_Button_Sign_Hover.png"),
                selectedSprite = LoadSprite("UI_Button_Sign_Hover.png"),
                pressedSprite = LoadSprite("UI_Button_Sign_Pressed.png"),
            };
            var source = root.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;

            var label = root.Find("Label").GetComponent<TextMeshProUGUI>();
            var labelJp = root.Find("LabelJp").GetComponent<TextMeshProUGUI>();
            var punch = root.gameObject.AddComponent<ButtonPunch>();
            SetReference(punch, "label", label);
            var tint = root.gameObject.AddComponent<ButtonLabelTint>();
            SetReferences(tint, "labels", new Object[] { label, labelJp });
            root.gameObject.AddComponent<ButtonHoverSelect>();
            var click = root.gameObject.AddComponent<ButtonClickSound>();
            SetReference(click, "clip", LoadClickSound());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, ButtonPrefabPath);
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        static RectTransform BuildButton(Dictionary<string, object> element, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, parent);
            instance.name = (string)element["ad"];
            var rect = (RectTransform)instance.transform;
            ApplyRect(rect, element);
            SetPivot(rect, Centre);
            // Frames may show a button in its hover state; in the scene every button starts from its normal sprite.
            bool main = Text(element, "sprite") == MainButtonSprite;
            ApplySprite(instance.GetComponent<Image>(), element, main ? MainButtonSprite : "UI_Button_Sign_Normal.png");

            var used = new HashSet<string>();
            if (element.TryGetValue("cocuklar", out object children))
            {
                foreach (object item in (List<object>)children)
                {
                    var child = (Dictionary<string, object>)item;
                    string childName = (string)child["ad"];
                    Transform existing = rect.Find(childName);
                    if (existing == null) { Build(child, rect); continue; }
                    used.Add(childName);
                    ApplyRect((RectTransform)existing, child);
                    ApplyText(existing.GetComponent<TextMeshProUGUI>(), child);
                }
            }
            foreach (string labelName in new[] { "Label", "LabelJp" })
                if (!used.Contains(labelName)) rect.Find(labelName).gameObject.SetActive(false);
            return rect;
        }

        static AudioClip LoadClickSound()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickSoundPath);
            if (clip == null) throw new System.Exception("Click sound missing: " + ClickSoundPath);
            return clip;
        }

        /// <summary>
        /// Turns a flat plate (the pause row of the HUD) into a button: no sprite states, but the same punch and click sound.
        /// It is used with the mouse or its own key, so it stays out of the keyboard navigation.
        /// </summary>
        public static Button MakeSimpleButton(RectTransform rect, TMP_Text label)
        {
            SetPivot(rect, Centre);
            var image = rect.GetComponent<Image>();
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var source = rect.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            SetReference(rect.gameObject.AddComponent<ButtonPunch>(), "label", label);
            SetReference(rect.gameObject.AddComponent<ButtonClickSound>(), "clip", LoadClickSound());
            return button;
        }

        /// <summary>A flat plate with one line of text. The game sets its colours, size and place.</summary>
        static GameObject BuildWorldLabelPrefab()
        {
            RectTransform root = Node("WorldLabel", null);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = Centre;
            root.sizeDelta = new Vector2(160f, 42f);
            root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var plate = root.gameObject.AddComponent<Image>();
            plate.color = UiPalette.Black;
            plate.raycastTarget = false;

            RectTransform textRect = Node("Label", root);
            Stretch(textRect);
            var text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Fonts["Murecho_ExtraBold_SDF"];
            text.fontSize = 24f;
            text.text = "ギュッ!";
            text.color = UiPalette.White;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.extraPadding = true;
            text.raycastTarget = false;

            var label = root.gameObject.AddComponent<WorldLabel>();
            SetReference(label, "plate", plate);
            SetReference(label, "text", text);
            SetReference(label, "lightInk", text.font.material);
            SetReference(label, "darkInk", FontAssetBuilder.Ink(text.font, text.fontSize));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, WorldLabelPrefabPath);
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        // ---------- scene helpers ----------

        public static RectTransform NewCanvas(string name)
        {
            var canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Pair(Style["referenceResolution"]);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = Number(Style["canvasScalerMatch"]);
            return (RectTransform)canvasObject.transform;
        }

        public static EventSystem NewEventSystem(GameObject firstSelected)
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule), typeof(UiInputSetup)).GetComponent<EventSystem>();
            eventSystem.firstSelectedGameObject = firstSelected;
            return eventSystem;
        }

        /// <summary>A hanging board: gets the drop animation and the group that switches it on and off.</summary>
        public static BoardDrop MakeBoard(RectTransform rect, bool openAtStart, float delay, float offset = 60f, float swing = 2.5f)
        {
            rect.gameObject.AddComponent<CanvasGroup>();
            var board = rect.gameObject.AddComponent<BoardDrop>();
            var serialized = new SerializedObject(board);
            serialized.FindProperty("openAtStart").boolValue = openAtStart;
            serialized.FindProperty("startDelay").floatValue = delay;
            serialized.FindProperty("offset").floatValue = offset;
            serialized.FindProperty("swing").floatValue = swing;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return board;
        }

        /// <summary>Explicit keyboard and gamepad navigation, as the style guide asks.</summary>
        public static void Navigate(Selectable from, Selectable up, Selectable down, Selectable left, Selectable right)
        {
            from.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = up,
                selectOnDown = down,
                selectOnLeft = left,
                selectOnRight = right,
            };
        }

        /// <summary>Turns the VolumeSlider element (Background, Fill, Handle) into a working Slider.</summary>
        public static Slider MakeSlider(RectTransform sliderRect)
        {
            var background = (RectTransform)sliderRect.Find("Background");
            var fill = (RectTransform)sliderRect.Find("Fill");
            var handle = (RectTransform)sliderRect.Find("Handle");
            background.GetComponent<Image>().raycastTarget = true;
            handle.GetComponent<Image>().raycastTarget = true;
            float handleSize = handle.sizeDelta.x;

            // The Slider drives these anchors itself: the fill ends and the handle is centred on the value.
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.72f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            // It stretches the handle over the full track height, so the height is given as the part that sticks out.
            handle.anchorMin = new Vector2(0.72f, 0f);
            handle.anchorMax = new Vector2(0.72f, 1f);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.anchoredPosition = Vector2.zero;
            handle.sizeDelta = new Vector2(handleSize, handleSize - sliderRect.rect.height);

            // Keyboard focus: the core of the handle turns line green. The tint multiplies a white image.
            var core = handle.Find("HandleCore").GetComponent<Image>();
            Color resting = core.color, lit = UiPalette.Green;
            core.color = Color.white;
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.ColorTint;
            slider.targetGraphic = core;
            slider.colors = new ColorBlock
            {
                normalColor = resting, highlightedColor = lit, pressedColor = lit, selectedColor = lit, disabledColor = resting,
                colorMultiplier = 1f, fadeDuration = 0.05f,
            };
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.72f;
            return slider;
        }

        // ---------- inspector references ----------

        public static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null) throw new System.Exception("Field not found: " + target.GetType().Name + "." + field);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetReferences(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null) throw new System.Exception("Field not found: " + target.GetType().Name + "." + field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Fills inspector fields from object paths under a root: Wire(view, board, "timer", "Timer", "badge", "Badge/Number").
        /// The component to assign is picked from the type of the field. A path ending in "*" fills an array field from
        /// numbered objects: "Goal*Text" finds Goal1Text, Goal2Text, ...
        /// </summary>
        public static void Wire(Component target, Transform root, params string[] fieldsAndPaths)
        {
            var serialized = new SerializedObject(target);
            for (int i = 0; i < fieldsAndPaths.Length; i += 2)
            {
                string fieldName = fieldsAndPaths[i], path = fieldsAndPaths[i + 1];
                SerializedProperty property = serialized.FindProperty(fieldName);
                FieldInfo field = FindField(target.GetType(), fieldName);
                if (property == null || field == null) throw new System.Exception("Field not found: " + target.GetType().Name + "." + fieldName);
                if (field.FieldType.IsArray)
                {
                    var values = new List<Object>();
                    for (int number = 1; ; number++)
                    {
                        Transform item = root.Find(path.Replace("*", number.ToString(CultureInfo.InvariantCulture)));
                        if (item == null) break;
                        values.Add(Pick(item, field.FieldType.GetElementType(), path));
                    }
                    if (values.Count == 0) throw new System.Exception("No object matches " + path + " under " + root.name);
                    property.arraySize = values.Count;
                    for (int k = 0; k < values.Count; k++) property.GetArrayElementAtIndex(k).objectReferenceValue = values[k];
                    continue;
                }
                Transform found = path == "." ? root : root.Find(path);
                if (found == null) throw new System.Exception("Object not found: " + root.name + "/" + path);
                property.objectReferenceValue = Pick(found, field.FieldType, path);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static Object Pick(Transform from, System.Type type, string path)
        {
            Object value = type == typeof(GameObject) ? from.gameObject : (Object)from.GetComponent(type);
            if (value == null) throw new System.Exception("No " + type.Name + " on " + path);
            return value;
        }

        static FieldInfo FindField(System.Type type, string name)
        {
            for (; type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) return field;
            }
            return null;
        }
    }
}
