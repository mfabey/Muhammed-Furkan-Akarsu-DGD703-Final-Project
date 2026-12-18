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
    /// Reads the style guide (Docs/UiStyle.json) and turns its element lists into named UI objects.
    /// Positions, sizes, colours, fonts and texts all come from that file, so the scenes follow the design frames.
    /// </summary>
    public static class UiStyleBuilder
    {
        public const string StylePath = "Docs/UiStyle.json";
        public const string UiFolder = "Assets/Art/UI/";
        public const string ButtonPrefabPath = "Assets/Prefabs/UI/SignButton.prefab";
        public const string WorldLabelPrefabPath = "Assets/Prefabs/UI/WorldLabel.prefab";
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
                // A tiled pattern repeats on one quad only when its texture repeats.
                importer.wrapMode = entry.ContainsKey("tekrar") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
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
            string type = (string)element["tur"];
            if (type == "SignButton") return BuildSignButton(element, parent);
            if (type == "LcdButton") return BuildStopButton(element, parent);

            RectTransform rect = Node(name, parent);
            ApplyRect(rect, element);
            ApplyGraphic(rect, element);
            ApplyExtras(rect, element);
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
            if (element.ContainsKey("donus")) rect.localEulerAngles = new Vector3(0f, 0f, Number(element["donus"]));
            if (anchor == "stretch")
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(Number(element["left"]), Number(element["bottom"]));
                rect.offsetMax = new Vector2(-Number(element["right"]), -Number(element["top"]));
                return;
            }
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
                case "bottom-center": point = new Vector2(0.5f, 0f); break;
                case "middle-left": point = new Vector2(0f, 0.5f); break;
                case "middle-right": point = new Vector2(1f, 0.5f); break;
                case "center": point = Centre; break;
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
            if (type == "Frame")
            {
                Edges(rect, Hex((string)element["renk"]), Number(element["px"]));
                return;
            }
            if (type == "Logo")
            {
                ApplyLogo(rect, element);
                return;
            }
            if (type == "Image (sprite)")
            {
                var image = rect.gameObject.AddComponent<Image>();
                ApplySprite(image, element, (string)element["sprite"]);
                if (element.ContainsKey("alfa")) image.color = new Color(image.color.r, image.color.g, image.color.b, alpha);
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
            string kind = Text(element, "imageType") ?? "Sliced";
            if (kind == "Filled")
            {
                // Loading bars: Image Type Filled, Fill Method Horizontal, filling from the left.
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Horizontal;
                image.fillOrigin = (int)Image.OriginHorizontal.Left;
                image.fillAmount = 0f;
            }
            else if (kind == "Radial")
            {
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Radial360;
                image.fillOrigin = (int)Image.Origin360.Top;
                image.fillClockwise = true;
                image.fillAmount = 0f;
                image.preserveAspect = true;
            }
            else
            {
                image.type = kind == "Sliced" ? Image.Type.Sliced : kind == "Tiled" ? Image.Type.Tiled : Image.Type.Simple;
                image.preserveAspect = kind != "Sliced" && kind != "Stretched" && kind != "Tiled";
            }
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
            if (element.ContainsKey("satirKaydir")) text.textWrappingMode = TextWrappingModes.Normal;
            if (element.ContainsKey("puntoMin"))
            {
                // Long translations shrink down to this size instead of leaving their box.
                text.fontSizeMin = Number(element["puntoMin"]);
                text.fontSizeMax = text.fontSize;
                text.enableAutoSizing = true;
            }

            // A fixed label carries the key of its line, so it follows the chosen language.
            string key = Text(element, "anahtar");
            if (key == null) return;
            text.text = Loc.En(key);
            var localized = GetOrAdd<LocalizedText>(text.gameObject);
            var serialized = new SerializedObject(localized);
            serialized.FindProperty("key").stringValue = key;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Optional keys of an element: a frame line, clipping of its children and its own behaviours.</summary>
        static void ApplyExtras(RectTransform rect, Dictionary<string, object> element)
        {
            if (element.TryGetValue("cerceve", out object frame))
            {
                var line = (Dictionary<string, object>)frame;
                var outline = rect.gameObject.AddComponent<Outline>();
                outline.effectColor = Hex((string)line["renk"]);
                outline.effectDistance = new Vector2(Number(line["px"]), -Number(line["px"]));
                outline.useGraphicAlpha = false;
            }
            if (element.ContainsKey("maske")) rect.gameObject.AddComponent<RectMask2D>();
            if (element.ContainsKey("grup")) rect.gameObject.AddComponent<CanvasGroup>();
            if (!element.TryGetValue("bilesenler", out object list)) return;
            foreach (object item in (List<object>)list) AddBehaviour(rect, (Dictionary<string, object>)item);
        }

        /// <summary>
        /// Adds one script of the UI namespace, named by "tip", and copies the other keys into its serialized fields.
        /// This is how every element gets its own motion and timing from the style guide.
        /// </summary>
        static void AddBehaviour(RectTransform rect, Dictionary<string, object> entry)
        {
            string typeName = (string)entry["tip"];
            System.Type type = typeof(LcdBoard).Assembly.GetType(typeof(LcdBoard).Namespace + "." + typeName);
            if (type == null) throw new System.Exception("Unknown behaviour in style guide: " + typeName);
            Component component = rect.gameObject.AddComponent(type);
            var serialized = new SerializedObject(component);
            foreach (var pair in entry)
            {
                if (pair.Key == "tip") continue;
                SerializedProperty property = serialized.FindProperty(pair.Key);
                if (property == null) throw new System.Exception("Unknown field in style guide: " + typeName + "." + pair.Key);
                SetValue(property, pair.Value);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetValue(SerializedProperty property, object value)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Float: property.floatValue = Number(value); break;
                case SerializedPropertyType.Integer: property.intValue = (int)Number(value); break;
                case SerializedPropertyType.Boolean: property.boolValue = (bool)value; break;
                case SerializedPropertyType.String: property.stringValue = (string)value; break;
                case SerializedPropertyType.Color: property.colorValue = Hex((string)value); break;
                case SerializedPropertyType.Vector2: property.vector2Value = Pair(value); break;
                case SerializedPropertyType.Enum:
                    int index = System.Array.IndexOf(property.enumNames, (string)value);
                    if (index < 0) throw new System.Exception("Unknown value in style guide: " + property.name + " = " + value);
                    property.enumValueIndex = index;
                    break;
                default: throw new System.Exception("Field type not supported in style guide: " + property.name);
            }
        }

        // ---------- frames and logo ----------

        /// <summary>A frame line made of four thin images, so the middle stays see-through.</summary>
        static void Edges(RectTransform rect, Color color, float px)
        {
            var sides = new[] { "EdgeTop", "EdgeBottom", "EdgeLeft", "EdgeRight" };
            for (int i = 0; i < sides.Length; i++)
            {
                RectTransform edge = Node(sides[i], rect);
                edge.anchorMin = i == 0 ? new Vector2(0f, 1f) : i == 3 ? new Vector2(1f, 0f) : Vector2.zero;
                edge.anchorMax = i == 1 ? new Vector2(1f, 0f) : i == 2 ? new Vector2(0f, 1f) : Vector2.one;
                edge.pivot = new Vector2(i == 2 ? 0f : i == 3 ? 1f : 0.5f, i == 1 ? 0f : i == 0 ? 1f : 0.5f);
                edge.sizeDelta = i < 2 ? new Vector2(0f, px) : new Vector2(px, 0f);
                edge.anchoredPosition = Vector2.zero;
                var image = edge.gameObject.AddComponent<Image>();
                image.color = color;
                image.raycastTarget = false;
            }
        }

        /// <summary>
        /// The one place the logo comes from: "logo" in the style guide. Without a picture it is written with the
        /// display font; a tall area gets the name on two lines.
        /// </summary>
        static void ApplyLogo(RectTransform rect, Dictionary<string, object> element)
        {
            var logo = (Dictionary<string, object>)Style["logo"];
            string file = logo["sprite"] as string;
            if (!string.IsNullOrEmpty(file) && System.IO.File.Exists(UiFolder + file))
            {
                var image = rect.gameObject.AddComponent<Image>();
                image.sprite = LoadSprite(file);
                image.preserveAspect = true;
                image.raycastTarget = false;
                return;
            }
            bool twoLines = rect.sizeDelta.y > 200f;
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Fonts[(string)logo["font"]];
            text.text = twoLines ? ((string)logo["text"]).Replace(" ", "\n") : (string)logo["text"];
            text.fontSize = Number(element["punto"]);
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = 60f;
            text.enableAutoSizing = true;
            text.lineSpacing = -12f;
            text.color = StyleColor("lcdWhite");
            text.alignment = TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.extraPadding = true;
            text.raycastTarget = false;
        }

        // ---------- buttons ----------

        /// <summary>
        /// The reusable LCD button: a green block when selected, a steel frame otherwise. One prefab for the pause,
        /// settings and result buttons; each placed button gets its own text, size and key.
        /// </summary>
        static GameObject BuildButtonPrefab()
        {
            RectTransform root = Node("SignButton", null);
            root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
            root.sizeDelta = new Vector2(320f, 84f);
            Image hit = Plate("Plate", root, Color.clear);
            Stretch(hit.rectTransform);
            hit.raycastTarget = true;
            Image fill = Plate("Fill", root, Color.clear);
            Stretch(fill.rectTransform);
            RectTransform frame = Node("Frame", root);
            Stretch(frame);
            Edges(frame, StyleColor("steelLo"), 3f);

            RectTransform labelRect = Node("Label", root);
            Stretch(labelRect);
            var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Fonts["BIZUDPGothic_Bold_SDF"];
            label.fontSize = 32f;
            label.text = "Button";
            label.color = UiPalette.White;
            label.alignment = TextAlignmentOptions.Left;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.extraPadding = true;
            label.raycastTarget = false;

            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;   // LcdButton draws the states
            root.gameObject.AddComponent<AudioSource>().playOnAwake = false;
            var lcd = root.gameObject.AddComponent<LcdButton>();
            SetReference(lcd, "fill", fill);
            SetReference(lcd, "frame", frame.gameObject);
            SetReferences(lcd, "labels", new Object[] { label });
            SetReference(lcd, "clip", LoadClickSound());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, ButtonPrefabPath);
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        static RectTransform BuildSignButton(Dictionary<string, object> element, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(buttonPrefab, parent);
            instance.name = (string)element["ad"];
            var rect = (RectTransform)instance.transform;
            ApplyRect(rect, element);
            SetPivot(rect, Centre);   // the press shrinks towards the middle of the button

            // A button that lies on the scene needs its own dark ground.
            rect.Find("Plate").GetComponent<Image>().color = element.ContainsKey("zemin") ? StyleColor("lcdBlack") : Color.clear;

            var look = (Dictionary<string, object>)element["etiket"];
            var label = rect.Find("Label").GetComponent<TextMeshProUGUI>();
            look["renk"] = "#FFFFFF";
            ApplyText(label, look);
            float pad = Number(look["pay"]);
            label.rectTransform.offsetMin = new Vector2(pad, 0f);
            label.rectTransform.offsetMax = new Vector2(-pad, 0f);

            var lcd = instance.GetComponent<LcdButton>();
            SetReference(lcd, "lightInk", label.font.material);
            SetReference(lcd, "darkInk", FontAssetBuilder.Ink(label.font, label.fontSize));
            ApplyExtras(rect, element);
            BuildChildren(element, rect);
            return rect;
        }

        /// <summary>A stop of the menu's line map: two looks (selected chip, idle ring) over one invisible hit area.</summary>
        static RectTransform BuildStopButton(Dictionary<string, object> element, Transform parent)
        {
            RectTransform rect = Node((string)element["ad"], parent);
            ApplyRect(rect, element);
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            rect.gameObject.AddComponent<AudioSource>().playOnAwake = false;
            BuildChildren(element, rect);

            var lcd = rect.gameObject.AddComponent<LcdButton>();
            Transform selected = rect.Find("Selected"), idle = rect.Find("Idle");
            SetReferences(lcd, "onlySelected", new Object[] { selected.gameObject });
            SetReferences(lcd, "onlyUnselected", new Object[] { idle.gameObject });
            SetReference(lcd, "grow", selected.Find("Chip"));
            SetReference(lcd, "clip", LoadClickSound());
            selected.gameObject.SetActive(false);
            ApplyExtras(rect, element);
            return rect;
        }

        static AudioClip LoadClickSound()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickSoundPath);
            if (clip == null) throw new System.Exception("Click sound missing: " + ClickSoundPath);
            return clip;
        }

        static Image Plate(string name, Transform parent, Color color)
        {
            RectTransform rect = Node(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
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
            // "Expand" keeps at least the whole reference frame on screen at every aspect ratio.
            bool expand = Style.TryGetValue("screenMatchMode", out object mode) && (string)mode == "Expand";
            scaler.screenMatchMode = expand ? CanvasScaler.ScreenMatchMode.Expand : CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = Number(Style["canvasScalerMatch"]);
            return (RectTransform)canvasObject.transform;
        }

        public static EventSystem NewEventSystem(GameObject firstSelected)
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule), typeof(UiInputSetup)).GetComponent<EventSystem>();
            eventSystem.firstSelectedGameObject = firstSelected;
            return eventSystem;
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

        /// <summary>The black sheet on top of the splash screen.</summary>
        public static CanvasGroup MakeFader(RectTransform canvas)
        {
            RectTransform sheet = Node("ScreenFade", canvas);
            Stretch(sheet);
            var image = sheet.gameObject.AddComponent<Image>();
            image.color = StyleColor("lcdBlack");
            image.raycastTarget = false;
            var group = sheet.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        /// <summary>The two steel door leaves of the screen change. Add it last, so it covers everything.</summary>
        public static DoorWings MakeDoors(RectTransform canvas, bool closedAtStart)
        {
            RectTransform root = Node("DoorWings", canvas);
            Stretch(root);
            var leaves = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                RectTransform leaf = Node(i == 0 ? "LeftLeaf" : "RightLeaf", root);
                leaf.anchorMin = new Vector2(i * 0.5f, 0f);
                leaf.anchorMax = new Vector2(0.5f + i * 0.5f, 1f);
                leaf.offsetMin = leaf.offsetMax = Vector2.zero;
                var steel = leaf.gameObject.AddComponent<Image>();
                steel.color = StyleColor("steelHi");
                RectTransform seal = Plate("Seal", leaf, StyleColor("lcdBlack")).rectTransform;
                seal.anchorMin = new Vector2(1f - i, 0f);
                seal.anchorMax = new Vector2(1f - i, 1f);
                seal.pivot = new Vector2(1f - i, 0.5f);
                seal.sizeDelta = new Vector2(4f, 0f);
                seal.anchoredPosition = Vector2.zero;
                leaf.gameObject.SetActive(false);   // DoorWings switches the leaves on when it needs them
                leaves[i] = leaf;
            }
            var doors = root.gameObject.AddComponent<DoorWings>();
            SetReference(doors, "left", leaves[0]);
            SetReference(doors, "right", leaves[1]);
            var serialized = new SerializedObject(doors);
            serialized.FindProperty("closedAtStart").boolValue = closedAtStart;
            serialized.FindProperty("reducedMotion").boolValue = (bool)Style["reducedMotion"];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return doors;
        }

        /// <summary>The 16:9 box that the corner parts of a screen live in.</summary>
        public static RectTransform MakeSafeArea(string name, Transform parent)
        {
            RectTransform rect = Node(name, parent);
            Stretch(rect);
            rect.gameObject.AddComponent<SafeArea16x9>();
            return rect;
        }

        /// <summary>The component of this type, added when there is none. "??" must not be used here: in the editor
        /// GetComponent returns an empty stand-in that is not a real null.</summary>
        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var found = go.GetComponent<T>();
            return found != null ? found : go.AddComponent<T>();
        }

        /// <summary>The rows of a board that light up one after the other.</summary>
        public static void SetRows(RectTransform board, params Transform[] rows)
        {
            var values = new List<Object>();
            foreach (Transform row in rows)
                values.Add(GetOrAdd<CanvasGroup>(row.gameObject));
            SetReferences(board.GetComponent<LcdBoard>(), "rows", values.ToArray());
        }

        /// <summary>A transparent area around a thin control, so the mouse does not have to be exact.</summary>
        static void AddHitArea(RectTransform rect, float extra)
        {
            RectTransform hit = Node("Hit", rect);
            Stretch(hit);
            hit.offsetMin = new Vector2(0f, -extra);
            hit.offsetMax = new Vector2(0f, extra);
            hit.SetAsFirstSibling();
            var image = hit.gameObject.AddComponent<Image>();
            image.color = Color.clear;
        }

        /// <summary>Builds the working controls of the settings box and the panel script that connects them.</summary>
        public static SettingsPanel MakeSettingsPanel(RectTransform box)
        {
            var screen = (RectTransform)box.Find("Screen");
            var rowNames = new[] { "VolumeRow", "AmbienceRow", "QualityRow", "FullscreenRow", "LanguageRow", "SensitivityRow" };
            foreach (string name in rowNames)
            {
                Transform row = screen.Find(name);
                var band = row.Find("Highlight").GetComponent<Image>();
                SetReference(row.gameObject.AddComponent<FocusBand>(), "band", band);
                band.gameObject.SetActive(false);
            }

            Slider volume = MakeSlider((RectTransform)screen.Find("VolumeRow/ValueSlider"));
            Slider sensitivity = MakeSlider((RectTransform)screen.Find("SensitivityRow/ValueSlider"));
            sensitivity.wholeNumbers = true;
            sensitivity.minValue = 2f;
            sensitivity.maxValue = 20f;
            sensitivity.value = 10f;

            SwitchPlate ambience = MakeSwitch((RectTransform)screen.Find("AmbienceRow/Switch"));
            SwitchPlate fullscreen = MakeSwitch((RectTransform)screen.Find("FullscreenRow/Switch"));
            SwitchPlate language = MakeSwitch((RectTransform)screen.Find("LanguageRow/Switch"));
            SegmentSelector quality = MakeSegments((RectTransform)screen.Find("QualityRow/QualitySelector"));

            var panel = box.gameObject.AddComponent<SettingsPanel>();
            SetReference(panel, "volumeSlider", volume);
            SetReference(panel, "volumeValue", screen.Find("VolumeRow/Value").GetComponent<TMP_Text>());
            SetReference(panel, "ambienceSwitch", ambience);
            SetReference(panel, "qualitySelector", quality);
            SetReference(panel, "sensitivitySlider", sensitivity);
            SetReference(panel, "sensitivityValue", screen.Find("SensitivityRow/Value").GetComponent<TMP_Text>());
            SetReference(panel, "fullscreenSwitch", fullscreen);
            SetReference(panel, "languageSwitch", language);

            // One column: up and down walk in the order on the screen, left and right change the value.
            var back = screen.Find("BtnBack").GetComponent<Button>();
            var order = new Selectable[] { volume, ambience.Toggle, quality, fullscreen.Toggle, language.Toggle, sensitivity, back };
            for (int i = 0; i < order.Length; i++)
                Navigate(order[i], order[(i + order.Length - 1) % order.Length], order[(i + 1) % order.Length], null, null);

            var rows = new List<Transform>();
            foreach (string name in new[] { "SoundHeading", "DisplayHeading", "ControlsHeading" }) rows.Add(screen.Find(name));
            foreach (string name in rowNames) rows.Add(screen.Find(name));
            rows.Add(back.transform);
            SetRows(box, rows.ToArray());
            // The box is shown 60 ms after the call, so the rows start 200 ms after it with a wait of 140 ms.
            var timing = new SerializedObject(box.GetComponent<LcdBoard>());
            timing.FindProperty("rowDelay").floatValue = MetroKapisi.UI.Motion.SettingsRowsAfter - 0.06f;
            timing.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        static SwitchPlate MakeSwitch(RectTransform rect)
        {
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = hit;
            toggle.transition = Selectable.Transition.None;   // the focus band of the row shows the focus
            toggle.isOn = true;
            rect.gameObject.AddComponent<ButtonHoverSelect>();
            rect.gameObject.AddComponent<AudioSource>().playOnAwake = false;

            var on = rect.Find("OnText").GetComponent<TextMeshProUGUI>();
            var off = rect.Find("OffText").GetComponent<TextMeshProUGUI>();
            var plate = rect.gameObject.AddComponent<SwitchPlate>();
            SetReference(plate, "block", rect.Find("Block"));
            SetReference(plate, "onText", on);
            SetReference(plate, "offText", off);
            SetReference(plate, "lightInk", off.font.material);
            SetReference(plate, "darkInk", FontAssetBuilder.Ink(off.font, off.fontSize));
            SetReference(plate, "clickSound", LoadClickSound());
            var serialized = new SerializedObject(plate);
            serialized.FindProperty("offX").floatValue = off.rectTransform.anchoredPosition.x;
            serialized.FindProperty("onX").floatValue = on.rectTransform.anchoredPosition.x;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return plate;
        }

        static SegmentSelector MakeSegments(RectTransform rect)
        {
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            rect.gameObject.AddComponent<AudioSource>().playOnAwake = false;
            var selector = rect.gameObject.AddComponent<SegmentSelector>();
            selector.targetGraphic = hit;
            selector.transition = Selectable.Transition.None;
            var labels = new List<Object>();
            for (int i = 1; rect.Find("Label" + i) != null; i++) labels.Add(rect.Find("Label" + i).GetComponent<TMP_Text>());
            var first = (TMP_Text)labels[0];
            SetReference(selector, "block", rect.Find("Block"));
            SetReferences(selector, "labels", labels.ToArray());
            SetReference(selector, "lightInk", first.font.material);
            SetReference(selector, "darkInk", FontAssetBuilder.Ink(first.font, first.fontSize));
            SetReference(selector, "clip", LoadClickSound());
            return selector;
        }

        /// <summary>Turns the ValueSlider element (Background, Fill, Handle) into a working Slider.</summary>
        public static Slider MakeSlider(RectTransform sliderRect)
        {
            var background = (RectTransform)sliderRect.Find("Background");
            var fill = (RectTransform)sliderRect.Find("Fill");
            var handle = (RectTransform)sliderRect.Find("Handle");
            background.GetComponent<Image>().raycastTarget = true;
            handle.GetComponent<Image>().raycastTarget = true;

            // The Slider stretches the fill and the handle across their parents, so each gets a parent of its height.
            RectTransform fillArea = Band("FillArea", sliderRect, fill.sizeDelta.y);
            RectTransform handleArea = Band("HandleArea", sliderRect, handle.sizeDelta.y);
            float width = handle.sizeDelta.x;
            fill.SetParent(fillArea, false);
            handle.SetParent(handleArea, false);
            fill.pivot = handle.pivot = Centre;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.72f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            handle.anchorMin = new Vector2(0.72f, 0f);
            handle.anchorMax = new Vector2(0.72f, 1f);
            handle.anchoredPosition = Vector2.zero;
            handle.sizeDelta = new Vector2(width, 0f);
            AddHitArea(sliderRect, 12f);

            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;   // the focus band of the row shows the focus
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.72f;
            sliderRect.gameObject.AddComponent<ButtonHoverSelect>();
            return slider;
        }

        static RectTransform Band(string name, RectTransform parent, float height)
        {
            RectTransform area = Node(name, parent);
            area.anchorMin = new Vector2(0f, 0.5f);
            area.anchorMax = new Vector2(1f, 0.5f);
            area.sizeDelta = new Vector2(0f, height);
            area.anchoredPosition = Vector2.zero;
            return area;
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
