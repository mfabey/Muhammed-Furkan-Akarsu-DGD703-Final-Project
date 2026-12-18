using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MetroKapisi.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MetroKapisi
{
    /// <summary>
    /// Automatic check of the six screens and their motion. Runs only when the game is started with "-flowTest folder".
    /// Walks Splash -> MainMenu -> Settings -> Back -> Play -> Game HUD -> Pause -> Settings -> Resume -> Result
    /// with a virtual mouse and keyboard, measures the movements and writes flow_report.txt and one screenshot per screen.
    /// The player's stored settings are put aside at the start and put back at the end.
    /// </summary>
    public class FlowAutoTest : MonoBehaviour
    {
        string outputFolder;
        Mouse mouse;
        Keyboard keyboard;
        readonly StringBuilder report = new StringBuilder();
        readonly List<string> scenes = new List<string>();
        int failures, shots;
        readonly List<string> fallbacks = new List<string>();   // steps where the virtual mouse did not arrive and the event was sent directly
        readonly List<InputDevice> silenced = new List<InputDevice>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-flowTest");
            if (index < 0 || index + 1 >= args.Length) return;
            StoreSettings();   // the test starts from the default settings
            // Same walk with the calmer motion of the style guide ("reducedMotion"); motion checks then differ.
            if (Array.IndexOf(args, "-reducedMotion") >= 0) MetroKapisi.UI.Motion.Reduced = true;
            var go = new GameObject("FlowAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<FlowAutoTest>().outputFolder = args[index + 1];
        }

        static readonly string[] SettingKeys = { GameSettings.VolumeKey, GameSettings.AmbienceKey, GameSettings.QualityKey, GameSettings.SensitivityKey, GameSettings.FullscreenKey, GameSettings.LanguageKey };
        static readonly Dictionary<string, object> stored = new Dictionary<string, object>();

        static void StoreSettings()
        {
            stored.Clear();
            foreach (string key in SettingKeys)
            {
                if (!PlayerPrefs.HasKey(key)) continue;
                bool isFloat = key == GameSettings.VolumeKey || key == GameSettings.SensitivityKey;
                stored[key] = isFloat ? (object)PlayerPrefs.GetFloat(key) : PlayerPrefs.GetInt(key);
                PlayerPrefs.DeleteKey(key);
            }
        }

        static void RestoreSettings()
        {
            foreach (string key in SettingKeys)
            {
                PlayerPrefs.DeleteKey(key);
                if (!stored.TryGetValue(key, out object value)) continue;
                if (value is float number) PlayerPrefs.SetFloat(key, number); else PlayerPrefs.SetInt(key, (int)value);
            }
            PlayerPrefs.Save();
        }

        void Check(string name, bool ok, string detail)
        {
            if (!ok) failures++;
            report.AppendLine((ok ? "PASS  " : "FAIL  ") + name + "  " + detail);
            WriteReport("FLOW_TEST running");   // so a stopped run still leaves its results
        }

        void WriteReport(string head)
        {
            File.WriteAllText(Path.Combine(outputFolder, "flow_report.txt"), head + "\n" + report);
        }

        void Shot(string name)
        {
            shots++;
            ScreenCapture.CaptureScreenshot(Path.Combine(outputFolder, shots.ToString("00") + "_" + name + ".png"));
        }

        int turkishShots;

        /// <summary>Shows the open screen in Turkish, checks its layout, saves a picture next to the English ones and goes back to English.</summary>
        IEnumerator InTurkish(string name, Action redraw = null)
        {
            yield return null;   // a picture asked for in this frame is taken at its end
            Language before = GameSettings.Language;
            GameSettings.Language = Language.Turkish;
            if (redraw != null) redraw();
            yield return WaitRealtime(0.25f);
            string folder = outputFolder.TrimEnd('/') + "Tr";
            Directory.CreateDirectory(folder);
            turkishShots++;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, turkishShots.ToString("00") + "_" + name + ".png"));
            Audit("TR " + name);
            yield return null;
            GameSettings.Language = before;
            if (redraw != null) redraw();
            yield return null;
        }

        /// <summary>Every letter of both languages must be in every font of the interface.</summary>
        void CheckFonts(string screen)
        {
            var fonts = new HashSet<TMP_FontAsset>();
            foreach (TMP_Text text in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include)) if (text.font != null) fonts.Add(text.font);
            var letters = new HashSet<char>();
            foreach (string[] line in Loc.All)
                foreach (string one in line)
                    foreach (char c in System.Text.RegularExpressions.Regex.Replace(one, @"\{\d\}", "")) if (!char.IsWhiteSpace(c)) letters.Add(c);
            var missing = new List<string>();
            foreach (TMP_FontAsset font in fonts)
            {
                string lost = "";
                foreach (char c in letters) if (!font.HasCharacter(c, true, false)) lost += c;
                if (lost.Length > 0) missing.Add(font.name + " lacks " + lost);
            }
            Check("fonts have every letter " + screen, fonts.Count > 0 && missing.Count == 0, fonts.Count + " fonts, " + letters.Count + " letters" + (missing.Count > 0 ? ": " + string.Join("; ", missing) : ""));
        }

        static string F(float value) => value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);

        static T Find<T>(string objectName) where T : Component
        {
            foreach (T item in FindObjectsByType<T>(FindObjectsInactive.Include))
                if (item.name == objectName) return item;
            return null;
        }

        static Vector2 ScreenPoint(RectTransform rect, float normalizedX = 0.5f)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return new Vector2(Mathf.Lerp(corners[0].x, corners[2].x, normalizedX), (corners[0].y + corners[2].y) * 0.5f);
        }

        void MoveMouse(Vector2 position, bool pressed)
        {
            var state = new MouseState { position = position };
            if (pressed) state = state.WithButton(MouseButton.Left, true);
            InputSystem.QueueStateEvent(mouse, state);
        }

        IEnumerator Click(RectTransform target, float normalizedX = 0.5f)
        {
            Vector2 point = ScreenPoint(target, normalizedX);
            MoveMouse(point, false);
            yield return null; yield return null;
            MoveMouse(point, true);
            yield return null; yield return null;
            MoveMouse(point, false);
            yield return null;
            MoveMouse(new Vector2(4f, 4f), false);
            yield return null;
        }

        IEnumerator PressKey(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            // Released on the next frame: a key held over a slow frame (a quality change) would repeat.
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null; yield return null;
        }

        static GameObject Selected => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        static string QualityName => QualitySettings.names[QualitySettings.GetQualityLevel()];

        static float RenderScale => GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp ? urp.renderScale : -1f;

        static float Alpha(Transform from)
        {
            float alpha = 1f;
            for (; from != null; from = from.parent)
                if (from.TryGetComponent(out CanvasGroup group)) alpha *= group.alpha;
            return alpha;
        }

        /// <summary>Screen rectangle of the letters that are really drawn (without the padding around the glyphs).</summary>
        static bool LetterRect(TMP_Text text, out Rect area, List<Rect> each = null)
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            TMP_TextInfo info = text.textInfo;
            float trim = text.fontSize * 0.09f;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo letter = info.characterInfo[i];
                if (!letter.isVisible) continue;
                Vector3 low = text.transform.TransformPoint(letter.bottomLeft + new Vector3(trim, trim));
                Vector3 high = text.transform.TransformPoint(letter.topRight - new Vector3(trim, trim));
                xMin = Mathf.Min(xMin, low.x); yMin = Mathf.Min(yMin, low.y);
                xMax = Mathf.Max(xMax, high.x); yMax = Mathf.Max(yMax, high.y);
                if (each != null) each.Add(Rect.MinMaxRect(low.x, low.y, high.x, high.y));
            }
            area = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            return xMax > xMin;
        }

        /// <summary>True when a text is a line of the language that is not chosen and of no line of the chosen one.</summary>
        static bool OtherLanguage(string content)
        {
            int now = Loc.Turkish ? 1 : 0;
            bool other = false;
            foreach (string[] line in Loc.All)
            {
                if (line[0] == line[1]) continue;
                if (Says(content, line[now])) return false;
                other |= Says(content, line[1 - now]);
            }
            return other;
        }

        static bool Says(string content, string template)
        {
            string pattern = System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Escape(template), @"\\\{\d\}", ".+");
            return System.Text.RegularExpressions.Regex.IsMatch(content, "^" + pattern + "$");
        }

        static string Where(TMP_Text text) => text.transform.parent.name + "/" + text.name + " \"" + text.text + "\"";

        static Rect ScreenRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        static AudioSource AmbienceSource()
        {
            foreach (AudioSource source in FindObjectsByType<AudioSource>())
                if (source.loop && source.clip != null && source.clip.name.Contains("Ambience")) return source;
            return null;
        }

        float looked;

        /// <summary>Moves the virtual mouse by 100 pixels and measures how far the player turns.</summary>
        IEnumerator Look(YerelGirdi input, float sensitivity)
        {
            GameSettings.MouseSensitivity = sensitivity;
            var still = new MouseState { position = new Vector2(4f, 4f) };
            InputSystem.QueueStateEvent(mouse, still);
            yield return null; yield return null;
            float before = input.yaw;
            var moved = still; moved.delta = new Vector2(100f, 0f);
            InputSystem.QueueStateEvent(mouse, moved);
            yield return null; yield return null; yield return null;
            looked = input.yaw - before;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(outputFolder);
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mouse = InputSystem.AddDevice<Mouse>("FlowTestMouse");
            keyboard = InputSystem.AddDevice<Keyboard>("FlowTestKeyboard");
            // The real pointer would hover and select buttons while the test runs; it is switched off until the test ends.
            foreach (InputDevice device in InputSystem.devices)
                if (device is Pointer && device != mouse && device.enabled) { InputSystem.DisableDevice(device); silenced.Add(device); }
            SceneManager.sceneLoaded += (scene, mode) => scenes.Add(scene.name);
            scenes.Add(SceneManager.GetActiveScene().name);
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error) { failures++; report.AppendLine("LOG   " + type + ": " + message); }
            };
            // Nested steps are run from this stack, so an exception in any of them ends the run with a report.
            var steps = new Stack<IEnumerator>();
            steps.Push(Run());
            while (steps.Count > 0)
            {
                bool more;
                try { more = steps.Peek().MoveNext(); }
                catch (Exception e) { failures++; report.AppendLine("FAIL  exception  " + e); break; }
                if (!more) { steps.Pop(); continue; }
                if (steps.Peek().Current is IEnumerator inner) { steps.Push(inner); continue; }
                yield return steps.Peek().Current;
            }
            WriteReport("FLOW_TEST failures=" + failures + " scenes=" + string.Join(">", scenes) + " eventFallback=" + (fallbacks.Count == 0 ? "none" : string.Join(",", fallbacks)));
            RestoreSettings();
            foreach (InputDevice device in silenced) InputSystem.EnableDevice(device);
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            // With "-otomatikTest" the gameplay bot takes over from here and closes the game itself.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-otomatikTest") >= 0) { Destroy(gameObject); yield break; }
            yield return WaitRealtime(0.5f);
            Application.Quit();
        }

        /// <summary>Clicks a button with the virtual mouse; when the click does not arrive, invokes it and notes the fallback.</summary>
        IEnumerator Press(Button button, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
        {
            if (button == null) { Check("button to press exists", false, "line " + line); yield break; }
            var look = button.GetComponent<LcdButton>();
            int before = look != null ? look.PressCount : 0;
            yield return Click((RectTransform)button.transform);
            yield return null;
            if (look != null && look.PressCount == before) { fallbacks.Add(button.name); button.onClick.Invoke(); }
        }

        /// <summary>The name of the row that has the focus, or the name of the button.</summary>
        static string SelectedPlace
        {
            get
            {
                if (Selected == null) return "none";
                Transform parent = Selected.transform.parent;
                return parent != null && parent.name.EndsWith("Row") ? parent.name.Replace("Row", "") : Selected.name;
            }
        }

        static T At<T>(Component root, string path) where T : Component
        {
            Transform found = root.transform.Find(path);
            return found != null ? found.GetComponent<T>() : null;
        }

        static string Words(Component root, string path)
        {
            TMP_Text text = At<TMP_Text>(root, path);
            return text != null ? text.text : "";
        }

        /// <summary>The words a button shows now (a menu stop has one set for selected and one for idle).</summary>
        static string Label(Component button)
        {
            foreach (string path in new[] { "Label", "Selected/Chip/ChipLabel", "Idle/IdleLabel" })
            {
                Transform label = button.transform.Find(path);
                if (label != null && label.gameObject.activeInHierarchy) return label.GetComponent<TMP_Text>().text;
            }
            return "";
        }

        static bool Shows(Component board, string line)
        {
            foreach (TMP_Text text in board.GetComponentsInChildren<TMP_Text>()) if (text.text == line) return true;
            return false;
        }

        static bool InsideScreen(RectTransform rect)
        {
            Rect area = ScreenRect(rect);
            return area.xMin >= -0.5f && area.yMin >= -0.5f && area.xMax <= Screen.width + 0.5f && area.yMax <= Screen.height + 0.5f;
        }

        static string Area(RectTransform rect)
        {
            Rect area = ScreenRect(rect);
            return F(area.xMin) + "," + F(area.yMin) + " .. " + F(area.xMax) + "," + F(area.yMax) + " on " + Screen.width + "x" + Screen.height;
        }

        static bool Cover(Rect a, Rect b) => Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin) > 1f && Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) > 1f;

        /// <summary>Letter by letter: the tail of a comma may reach under a word that is beside it.</summary>
        static bool Cover(List<Rect> a, List<Rect> b)
        {
            foreach (Rect one in a) foreach (Rect other in b) if (Cover(one, other)) return true;
            return false;
        }

        /// <summary>Every visible text must be inside the screen and no two texts may cover each other.</summary>
        void Audit(string screen)
        {
            var texts = new List<TMP_Text>();
            var areas = new List<Rect>();
            var glyphs = new List<List<Rect>>();
            var problems = new List<string>();
            foreach (TMP_Text text in FindObjectsByType<TMP_Text>())
            {
                if (!text.enabled || string.IsNullOrEmpty(text.text) || Alpha(text.transform) < 0.5f) continue;
                if (text.GetComponentInParent<Canvas>() == null || text.GetComponentInParent<WorldLabel>() != null) continue;
                text.ForceMeshUpdate();
                var letters = new List<Rect>();
                if (!LetterRect(text, out Rect area, letters)) continue;
                // The running line is clipped by its strip: only the part inside the strip is on the screen.
                BannerSign strip = text.GetComponentInParent<BannerSign>();
                if (strip != null)
                {
                    Transform delay = strip.transform.parent.Find("DelayStrip");
                    if (delay != null && delay.gameObject.activeInHierarchy) continue;   // the delay strip lies over the line
                    Rect clip = ScreenRect((RectTransform)strip.transform);
                    if (clip.height < 1f || !clip.Overlaps(area)) continue;
                    area = Rect.MinMaxRect(Mathf.Max(area.xMin, clip.xMin), area.yMin, Mathf.Min(area.xMax, clip.xMax), area.yMax);
                }
                if (area.xMin < -1f || area.yMin < -1f || area.xMax > Screen.width + 1f || area.yMax > Screen.height + 1f) problems.Add(Where(text) + " leaves the screen");
                for (int i = 0; i < areas.Count; i++)
                    if (Cover(area, areas[i]) && Cover(letters, glyphs[i]))
                        problems.Add(Where(text) + " covers " + Where(texts[i]));
                // The event line keeps the words it was shown with.
                if (strip == null && OtherLanguage(text.text)) problems.Add(Where(text) + " is in the other language");
                texts.Add(text);
                areas.Add(area);
                glyphs.Add(letters);
            }
            Check("layout " + screen, problems.Count == 0, texts.Count + " texts" + (problems.Count > 0 ? ": " + string.Join("; ", problems) : ""));
        }

        /// <summary>Runs every event line of both languages on the strip and checks that it stays clear of the boards.</summary>
        IEnumerator BannerSweep(BannerSign banner, params RectTransform[] boards)
        {
            var problems = new List<string>();
            int count = 0;
            var message = banner.GetComponentInChildren<TMP_Text>();
            foreach (string[] line in new List<string[]>(Loc.All))
            {
                if (Array.IndexOf(BannerLines, line[0]) < 0) continue;
                foreach (string one in line)
                {
                    banner.Clear();
                    banner.Show(string.Format(one, 12), "");
                    yield return WaitRealtime(0.25f);
                    count++;
                    Rect strip = ScreenRect((RectTransform)banner.transform);
                    foreach (RectTransform board in boards)
                        if (strip.Overlaps(ScreenRect(board))) problems.Add("\"" + one + "\" covers " + board.name);
                    message.ForceMeshUpdate();
                    if (message.textInfo.lineCount > 1 || message.isTextOverflowing) problems.Add("\"" + one + "\" takes " + message.textInfo.lineCount + " lines");
                }
            }
            // A short line runs in from the right, rests and leaves to the left before the strip closes.
            banner.Clear();
            banner.Show("OK", "");
            float stripWidth = ((RectTransform)banner.transform).rect.width, high = float.MinValue, low = float.MaxValue, began = Time.realtimeSinceStartup;
            int frames = 0;
            while (Time.realtimeSinceStartup - began < 10f && banner.IsShowing)
            {
                float x = message.rectTransform.anchoredPosition.x;
                high = Mathf.Max(high, x);
                low = Mathf.Min(low, x);
                frames++;
                yield return null;
            }
            float shownFor = Time.realtimeSinceStartup - began;
            banner.Clear();
            Check("a short line runs in from the right and leaves to the left", high >= stripWidth - 1f && low < 0f && shownFor > 1.5f && shownFor < 5f, "x from " + F(high) + " to " + F(low) + " in " + F(shownFor) + " s, " + frames + " frames, time scale " + F(Time.timeScale));
            Check("every event line fits the strip, both languages", count == BannerLines.Length * 2 && problems.Count == 0, count + " lines" + (problems.Count > 0 ? ": " + string.Join("; ", problems) : ""));
        }

        static readonly string[] BannerLines =
        {
            Loc.En("sim.lastSecondSave"), Loc.En("sim.kickCount"), Loc.En("sim.melody"), Loc.En("sim.doorsClosing"), Loc.En("sim.perfectDeparture"),
            Loc.En("sim.onTime"), Loc.En("sim.delay"), Loc.En("sim.lastSecondRunner")
        };

        IEnumerator Run()
        {
            bool handOver = Array.IndexOf(Environment.GetCommandLineArgs(), "-otomatikTest") >= 0;

            yield return SplashScreen();
            yield return MenuScreens();

            // ---------- play ----------
            var play = Find<Button>("BtnPlay");
            DoorWings menuDoors = Find<DoorWings>("DoorWings");
            int closes = menuDoors.CloseCount;
            yield return Press(play);
            float playStart = Time.realtimeSinceStartup;
            bool doorsShot = false;
            while (SceneManager.GetActiveScene().name != SceneFlow.Game && Time.realtimeSinceStartup - playStart < 10f)
            {
                if (!doorsShot && menuDoors != null && menuDoors.CloseCount > closes && Time.realtimeSinceStartup - playStart > 0.3f) { doorsShot = true; Shot("MenuDoorsClosing"); }
                yield return null;
            }
            Check("Play closes the doors and loads the Game scene", SceneManager.GetActiveScene().name == SceneFlow.Game, "after " + F(Time.realtimeSinceStartup - playStart) + " s");
            float gameStart = Time.realtimeSinceStartup;
            while ((Oyun.I == null || Oyun.I.sim == null || Oyun.I.sim.G.mod != OyunModu.Oynaniyor) && Time.realtimeSinceStartup - gameStart < 8f) yield return null;
            bool playing = Oyun.I != null && Oyun.I.sim != null && Oyun.I.sim.G.mod == OyunModu.Oynaniyor;
            Check("the shift starts without another prompt", playing, "after " + F(Time.realtimeSinceStartup - gameStart) + " s");
            Check("scene order", string.Join(">", scenes) == "Splash>MainMenu>Game", string.Join(">", scenes));
            if (!playing) yield break;
            if (handOver)
            {
                // The gameplay bot drives the Game scene from here; pausing would disturb its measurements.
                report.AppendLine("SKIP  in-game screens  (-otomatikTest takes over; run -flowTest alone for HUD, Pause and Result)");
                yield return WaitRealtime(1.5f);
                Shot("Game");
                yield return WaitRealtime(0.4f);
                yield break;
            }
            yield return WaitRealtime(0.7f);
            var departure = Find<DepartureBoardView>("DepartureBoard");
            var banner = Find<BannerSign>("Ticker");
            Check("chosen language stays in the game scene", GameSettings.Language == Language.Turkish && banner.ShowCount > 0 && banner.Line.Contains(Loc.T(Oyun.I.sim.Vd.ad)),
                "strip \"" + banner.Line + "\"");
            GameSettings.Language = Language.English;
            yield return null;
            Check("chosen quality stays in the game scene", QualityName == "Low" && Mathf.Abs(RenderScale - 0.6f) < 0.001f, "level " + QualityName + ", render scale " + F(RenderScale));
            yield return WaitRealtime(1.5f);
            Shot("GameQualityLow");
            yield return null;
            yield return GameScreens();
        }

        // ---------- Splash ----------
        IEnumerator SplashScreen()
        {
            Check("first scene is Splash", SceneManager.GetActiveScene().name == SceneFlow.Splash, SceneManager.GetActiveScene().name);
            yield return null;
            var splash = Find<SplashController>("SplashController");
            var fill = Find<Image>("BandFill");
            var fader = Find<CanvasGroup>("ScreenFade");
            var doors = Find<DoorWings>("DoorWings");
            var status = Find<LcdBoard>("StatusRow");
            var statusText = Find<TMP_Text>("StatusText");
            var lastStation = Find<Image>("Station4");
            Check("loading bar is Filled / Horizontal", fill.type == Image.Type.Filled && fill.fillMethod == Image.FillMethod.Horizontal && fill.fillOrigin == (int)Image.OriginHorizontal.Left && fill.sprite != null,
                "type " + fill.type + ", method " + fill.fillMethod + ", sprite " + (fill.sprite != null ? fill.sprite.name : "none"));

            float start = Time.realtimeSinceStartup, fillMin = 9f, fillMax = 0f, scaleMin = 9f, scaleMax = 0f, fillStarted = -1f, fillFull = -1f, fadeMax = 0f, longest = 0f;
            bool logoFaded = false, logoShot = false, midShot = false, fullShot = false, doorShot = false, lit = false;
            int fadeSteps = 0, statusShows = 0, closes = 0;
            string words = "";
            while (SceneManager.GetActiveScene().name == SceneFlow.Splash && Time.realtimeSinceStartup - start < 20f)
            {
                float now = Time.realtimeSinceStartup;
                if (splash != null)
                {
                    float alpha = splash.LogoAlpha, scale = splash.LogoScale;
                    scaleMin = Mathf.Min(scaleMin, scale); scaleMax = Mathf.Max(scaleMax, scale);
                    if (alpha > 0.02f && alpha < 0.98f) logoFaded = true;
                    if (!logoShot && alpha > 0.3f && alpha < 0.95f) { logoShot = true; Shot("SplashLogo"); }
                }
                if (fill != null)
                {
                    float amount = fill.fillAmount;
                    fillMin = Mathf.Min(fillMin, amount); fillMax = Mathf.Max(fillMax, amount);
                    if (fillStarted < 0f && amount > 0.005f) fillStarted = now;
                    if (fillFull < 0f && amount >= 0.999f) fillFull = now;
                    if (!midShot && amount > 0.55f) { midShot = true; Shot("Splash"); }
                }
                if (status != null) { statusShows = status.ShowCount; words = statusText.text; }
                if (lastStation != null && fillFull > 0f && lastStation.color == UiPalette.Green) lit = true;
                if (doors != null) closes = doors.CloseCount;
                if (splash != null) longest = Mathf.Max(longest, Time.unscaledDeltaTime);
                float black = fader != null ? fader.alpha : -1f;
                if (black >= 0f) fadeMax = Mathf.Max(fadeMax, black);
                if (black > 0.02f && black < 0.98f) fadeSteps++;
                if (!fullShot && fillFull > 0f && now - fillFull > 0.3f && closes == 0) { fullShot = true; Shot("SplashFull"); Audit("Splash"); CheckFonts("on the splash"); }
                else if (!doorShot && closes > 0 && doors.IsMoving) { doorShot = true; Shot("SplashDoors"); }
                yield return null;
            }
            float time = Time.realtimeSinceStartup - start;
            Check("logo grows and appears", scaleMin < 0.95f && scaleMax > 0.999f && logoFaded, "scale " + F(scaleMin) + " -> " + F(scaleMax) + ", half transparent frames " + logoFaded + ", longest frame " + F(longest) + " s");
            Check("loading bar fills from empty to full in a few seconds", fillMin < 0.02f && fillMax > 0.999f && fillFull - fillStarted > 1.5f && fillFull - fillStarted < 5f,
                "fillAmount " + F(fillMin) + " -> " + F(fillMax) + " in " + F(fillFull - fillStarted) + " s");
            Check("the screen reacts when the bar is full", statusShows > 0 && words == Loc.En("splash.opening") && lit, "status \"" + words + "\", last station lit " + lit);
            Check("doors close, then the screen goes black", closes == 1 && fadeMax > 0.99f && fadeSteps > 3, "door closes " + closes + ", black up to " + F(fadeMax) + " over " + fadeSteps + " frames");
            Check("splash goes to MainMenu by itself", SceneManager.GetActiveScene().name == SceneFlow.MainMenu, "after " + F(time) + " s");
        }

        // ---------- MainMenu and Settings ----------
        IEnumerator MenuScreens()
        {
            var doors = Find<DoorWings>("DoorWings");
            bool closedFirst = doors.IsClosed || doors.IsMoving;
            var menu = Find<MainMenuController>("MenuController");
            var menuBoard = Find<LcdBoard>("MenuBoard");
            var settingsBox = Find<LcdBoard>("SettingsBoard");
            var menuGroup = menuBoard.GetComponent<CanvasGroup>();
            var settingsGroup = settingsBox.GetComponent<CanvasGroup>();
            var play = Find<Button>("BtnPlay"); var settings = Find<Button>("BtnSettings"); var quit = Find<Button>("BtnQuit");
            float start = Time.realtimeSinceStartup;
            bool shotOpening = false;
            float lit = -1f, done = -1f;
            int introShots = 0;
            float[] introAt = { 0.15f, 0.4f, 0.65f, 0.9f };
            while (Time.realtimeSinceStartup - start < 2f)
            {
                if (!shotOpening && doors.IsMoving) { shotOpening = true; yield return WaitRealtime(0.1f); Shot("MenuDoorsOpening"); }
                if (lit < 0f && menuBoard.ShowCount > 0) lit = Time.realtimeSinceStartup;
                if (lit >= 0f && introShots < introAt.Length && Time.realtimeSinceStartup - lit >= introAt[introShots] && !menu.IsIntroComplete) { introShots++; Shot("MainMenuIntro" + introShots); }
                if (done < 0f && menu.IsIntroComplete) done = Time.realtimeSinceStartup;
                yield return null;
            }
            Shot("MainMenu");
            Check("the entrance runs once and ends within 1.2 s", lit >= 0f && done >= 0f && done - lit <= 1.2f, "from the first lit frame to the end " + F(done - lit) + " s");
            Audit("MainMenu");
            Check("menu opens from behind the doors", closedFirst && doors.OpenCount == 1 && !doors.IsMoving && !doors.IsClosed, "closed at first " + closedFirst + ", opens " + doors.OpenCount);
            Check("menu board lights up", menuBoard.ShowCount == 1 && menuBoard.IsOpen && menuGroup.alpha > 0.99f && menu.IsIntroComplete && menuBoard.Kind == LcdMotion.PowerOn, "shows " + menuBoard.ShowCount);
            Check("menu has the three stops", play != null && settings != null && quit != null
                && Label(play) == "Play" && Label(settings) == "Settings" && Label(quit) == "Quit" && GameSettings.Language == Language.English, Label(play) + " / " + Label(settings) + " / " + Label(quit));
            Rect board = ScreenRect((RectTransform)menuBoard.transform.Find("Screen")), chip = ScreenRect((RectTransform)play.transform.Find("Selected/Chip"));
            float margin = Mathf.Min(chip.xMin - board.xMin, chip.yMin - board.yMin, board.xMax - chip.xMax, board.yMax - chip.yMax);
            Check("Play stays inside the board with room around it", margin >= 8f * Screen.width / 1920f, "smallest margin " + F(margin) + " px");
            CheckFonts("in the menu");
            Check("Play is selected for keyboard and gamepad", Selected == play.gameObject && play.GetComponent<LcdButton>().IsLit, Selected != null ? Selected.name : "none");

            // ---------- keyboard navigation, the train follows ----------
            var train = Find<TrainMarker>("LineTrack");
            var trainRect = (RectTransform)train.transform.Find("TrainMarker");
            float atPlay = trainRect.anchoredPosition.x;
            string route = "";
            foreach (Key key in new[] { Key.DownArrow, Key.RightArrow, Key.LeftArrow, Key.UpArrow })
            {
                yield return PressKey(key);
                yield return WaitRealtime(0.1f);
                route += (route.Length > 0 ? ">" : "") + (Selected != null ? Selected.name : "none");
            }
            Check("arrow keys move between the stops", route == settings.name + ">" + quit.name + ">" + settings.name + ">" + play.name, route);
            yield return PressKey(Key.RightArrow);
            yield return WaitRealtime(0.6f);
            float atSettings = trainRect.anchoredPosition.x;
            Shot("MainMenuTrain");
            Check("the train runs to the selected stop", train.MoveCount >= 4 && train.Stop == 1 && atSettings > atPlay + 100f, "x " + F(atPlay) + " -> " + F(atSettings) + ", moves " + train.MoveCount);
            yield return PressKey(Key.LeftArrow);

            // ---------- hover and press ----------
            var settingsLook = settings.GetComponent<LcdButton>();
            MoveMouse(ScreenPoint((RectTransform)settings.transform), false);
            yield return WaitRealtime(0.3f);
            if (Selected != settings.gameObject)
            {
                fallbacks.Add("hover");
                ExecuteEvents.Execute(settings.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
                yield return WaitRealtime(0.2f);
            }
            Shot("MainMenuHover");
            Check("hover selects and lights the stop", Selected == settings.gameObject && settingsLook.IsLit && !play.GetComponent<LcdButton>().IsLit,
                "selected " + (Selected != null ? Selected.name : "none") + (fallbacks.Contains("hover") ? " (event fallback)" : " (virtual mouse)"));
            var settingsRect = (RectTransform)settingsBox.transform;
            float rest = settingsRect.anchoredPosition.y;
            int presses = settingsLook.PressCount;
            MoveMouse(ScreenPoint((RectTransform)settings.transform), true);
            yield return WaitRealtime(0.12f);
            float deep = settings.transform.localScale.x;
            MoveMouse(ScreenPoint((RectTransform)settings.transform), false);
            yield return null; yield return null;
            MoveMouse(new Vector2(4f, 4f), false);
            if (settingsLook.PressCount == presses) { fallbacks.Add("BtnSettings"); settings.onClick.Invoke(); }
            Check("a held button sinks", deep < 0.99f, "scale " + F(deep));

            // ---------- settings box comes down ----------
            var rows = new List<CanvasGroup>();
            foreach (string name in new[] { "SoundHeading", "VolumeRow", "AmbienceRow", "DisplayHeading", "QualityRow", "FullscreenRow", "LanguageRow", "ControlsHeading", "SensitivityRow", "BtnBack" })
                rows.Add(At<CanvasGroup>(settingsBox, "Screen/" + name));
            float openStart = Time.realtimeSinceStartup, openEnd = openStart, from = 0f;
            bool menuLeft = false, oneByOne = false, midShot = false;
            while (Time.realtimeSinceStartup - openStart < 1.2f)
            {
                if (menuGroup.alpha < 0.5f) menuLeft = true;
                int shown = 0;
                foreach (CanvasGroup row in rows) if (row.alpha > 0.5f) shown++;
                if (settingsGroup.alpha > 0.5f)
                {
                    from = Mathf.Max(from, settingsRect.anchoredPosition.y - rest);
                    if (shown > 0 && shown < rows.Count) oneByOne = true;
                    if (!midShot && shown < rows.Count) { midShot = true; Shot("SettingsOpening"); }
                }
                if (settingsGroup.alpha < 0.99f || shown < rows.Count || Mathf.Abs(settingsRect.anchoredPosition.y - rest) > 0.5f) openEnd = Time.realtimeSinceStartup;
                yield return null;
            }
            Shot("Settings");
            Audit("Settings");
            Check("settings box comes down in place of the menu board", settingsBox.IsOpen && !menuBoard.IsOpen && menuLeft && settingsGroup.alpha > 0.99f && from > 20f && settingsBox.Kind == LcdMotion.Drop,
                "menu alpha " + F(menuGroup.alpha) + ", settings alpha " + F(settingsGroup.alpha) + ", from +" + F(from) + " px");
            Check("settings rows appear one after the other", oneByOne, "partly lit frames " + oneByOne);
            Check("settings box fits the screen", InsideScreen(settingsRect), Area(settingsRect));

            Slider slider = At<Slider>(settingsBox, "Screen/VolumeRow/ValueSlider"), look = At<Slider>(settingsBox, "Screen/SensitivityRow/ValueSlider");
            Toggle ambience = At<Toggle>(settingsBox, "Screen/AmbienceRow/Switch"), fullscreen = At<Toggle>(settingsBox, "Screen/FullscreenRow/Switch"), language = At<Toggle>(settingsBox, "Screen/LanguageRow/Switch");
            SegmentSelector quality = At<SegmentSelector>(settingsBox, "Screen/QualityRow/QualitySelector");
            var back = At<Button>(settingsBox, "Screen/BtnBack");
            Check("settings has six controls, volume selected first", Selected == slider.gameObject && ambience.isOn && !language.isOn && quality.Count == 3 && quality.Value == 2
                && quality.Label(0).text == "Low" && quality.Label(1).text == "Medium" && quality.Label(2).text == "High" && look.value == 10f && Words(settingsBox, "Screen/SensitivityRow/Value") == "1.0x",
                "selected " + SelectedPlace + ", quality " + quality.Label(quality.Value).text + ", sensitivity " + Words(settingsBox, "Screen/SensitivityRow/Value"));

            // ---------- volume slider ----------
            yield return Click((RectTransform)slider.transform, 0.3f);
            yield return WaitRealtime(0.2f);
            bool byMouse = Mathf.Abs(slider.value - 0.3f) < 0.1f;
            if (!byMouse) { fallbacks.Add("volume slider"); slider.value = 0.3f; yield return null; }
            Shot("SettingsVolume");
            Check("volume slider changes the volume", Mathf.Abs(AudioListener.volume - slider.value) < 0.001f && Mathf.Abs(GameSettings.MasterVolume - slider.value) < 0.001f && slider.value < 0.45f
                && Words(settingsBox, "Screen/VolumeRow/Value") == UiFormat.Percent(slider.value),
                "slider " + F(slider.value) + ", listener " + F(AudioListener.volume) + ", label " + Words(settingsBox, "Screen/VolumeRow/Value") + (byMouse ? " (virtual mouse)" : " (set from code)"));

            // ---------- keyboard order ----------
            EventSystem.current.SetSelectedGameObject(slider.gameObject);
            yield return null;
            float volumeBefore = slider.value;
            yield return PressKey(Key.RightArrow);
            float volumeAfter = slider.value;
            Check("left and right change the slider value", volumeAfter > volumeBefore + 0.01f && Mathf.Abs(AudioListener.volume - slider.value) < 0.001f, "slider " + F(volumeBefore) + " > " + F(volumeAfter));
            string walk = SelectedPlace; int litRows = 0;
            for (int i = 0; i < 7; i++)
            {
                yield return PressKey(Key.DownArrow);
                walk += ">" + SelectedPlace;
                int bands = 0;
                foreach (FocusBand band in settingsBox.GetComponentsInChildren<FocusBand>()) if (band.IsLit) bands++;
                if (Selected != back.gameObject && bands == 1) litRows++;
                if (i == 1) Shot("SettingsFocus");
            }
            Check("up and down walk through every row", walk == "Volume>Ambience>Quality>Fullscreen>Language>Sensitivity>BtnBack>Volume", walk);
            Check("the focused row is lit", litRows == 6, litRows + " of 6 rows lit one at a time");

            // ---------- station ambience ----------
            EventSystem.current.SetSelectedGameObject(ambience.gameObject);
            yield return null;
            var block = (RectTransform)ambience.transform.Find("Block");
            float onX = block.anchoredPosition.x;
            yield return PressKey(Key.Enter);
            yield return WaitRealtime(0.3f);
            bool offStored = !GameSettings.Ambience && !ambience.isOn;
            float offX = block.anchoredPosition.x;
            Shot("SettingsAmbienceOff");
            yield return PressKey(Key.RightArrow);
            yield return WaitRealtime(0.3f);
            bool rightOn = GameSettings.Ambience && ambience.isOn;
            yield return PressKey(Key.LeftArrow);
            yield return WaitRealtime(0.3f);
            bool leftOff = !GameSettings.Ambience && !ambience.isOn;
            yield return Click((RectTransform)ambience.transform);
            yield return WaitRealtime(0.3f);
            if (!ambience.isOn) { fallbacks.Add("ambience switch"); ambience.isOn = true; yield return WaitRealtime(0.3f); }
            Check("ambience switch slides and is stored", offStored && rightOn && leftOff && GameSettings.Ambience && Mathf.Abs(block.anchoredPosition.x - onX) < 1f && Mathf.Abs(onX - offX) > 20f,
                "on x " + F(onX) + ", off x " + F(offX) + ", right arrow on " + rightOn + ", left arrow off " + leftOff);

            // ---------- quality ----------
            EventSystem.current.SetSelectedGameObject(quality.gameObject);
            yield return null;
            yield return PressKey(Key.LeftArrow);
            yield return WaitRealtime(0.3f);
            Check("quality can be chosen with the keyboard", quality.Value == 1 && GameSettings.Quality == 1 && QualityName == "Medium" && Mathf.Abs(RenderScale - 0.85f) < 0.001f,
                "level " + QualityName + ", render scale " + F(RenderScale));
            yield return Click((RectTransform)quality.transform, 0.17f);
            yield return WaitRealtime(0.3f);
            if (quality.Value != 0) { fallbacks.Add("quality segment"); EventSystem.current.SetSelectedGameObject(quality.gameObject); yield return PressKey(Key.LeftArrow); yield return WaitRealtime(0.3f); }
            Check("quality Low lowers the picture", GameSettings.Quality == 0 && QualityName == "Low" && Mathf.Abs(RenderScale - 0.6f) < 0.001f, "level " + QualityName + ", render scale " + F(RenderScale));

            // ---------- mouse sensitivity ----------
            EventSystem.current.SetSelectedGameObject(look.gameObject);
            yield return null;
            yield return PressKey(Key.RightArrow);
            yield return PressKey(Key.RightArrow);
            yield return PressKey(Key.RightArrow);
            Check("sensitivity slider is stored", look.value == 13f && Mathf.Abs(GameSettings.MouseSensitivity - 1.3f) < 0.001f && Words(settingsBox, "Screen/SensitivityRow/Value") == "1.3x",
                "slider " + F(look.value) + ", stored " + F(GameSettings.MouseSensitivity) + ", label " + Words(settingsBox, "Screen/SensitivityRow/Value"));

            // ---------- full screen (the test runs in a window) ----------
            // A locked screen cannot leave full screen again, and every later picture would have the wrong size:
            // "-keepWindow" skips this one check and says so in the report.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-keepWindow") >= 0) report.AppendLine("SKIP  full screen switch works both ways  -keepWindow");
            else
            {
                int width = Screen.width, height = Screen.height;
                bool startedFull = Screen.fullScreen;
                EventSystem.current.SetSelectedGameObject(fullscreen.gameObject);
                yield return null;
                yield return PressKey(Key.Enter);
                yield return WaitRealtime(2.5f);
                bool wentFull = Screen.fullScreen; string fullSize = Screen.width + "x" + Screen.height;
                string before = "selected " + SelectedPlace + ", switch " + fullscreen.isOn + ", focused " + Application.isFocused;
                yield return PressKey(Key.Enter);
                // macOS animates leaving full screen; on a busy machine that can take longer than a fixed wait.
                float leftAt = 0f;
                while (Screen.fullScreen && leftAt < 8f) { yield return WaitRealtime(0.25f); leftAt += 0.25f; }
                yield return WaitRealtime(0.5f);
                bool cameBack = !Screen.fullScreen;
                string second = before + " > switch " + fullscreen.isOn + ", stored " + GameSettings.Fullscreen + ", mode " + Screen.fullScreenMode + ", focused " + Application.isFocused;
                Screen.SetResolution(width, height, FullScreenMode.Windowed);
                yield return WaitRealtime(2f);
                Check("full screen switch works both ways", !startedFull && wentFull && cameBack, "full " + wentFull + " (" + fullSize + "), windowed again " + cameBack + " after " + F(leftAt) + " s" + ", window " + Screen.width + "x" + Screen.height + "; " + second);
            }

            // ---------- language, applied while the box is open ----------
            yield return Click((RectTransform)language.transform);
            yield return WaitRealtime(0.4f);
            if (!language.isOn) { fallbacks.Add("language switch"); language.isOn = true; yield return WaitRealtime(0.4f); }
            string title = Words(settingsBox, "Screen/TitleStrip/Title"), ambienceWord = Words(ambience, "OnText");
            Check("language switch turns the open screens to Turkish", GameSettings.Language == Language.Turkish && title == "Ayarlar"
                && quality.Label(0).text == "Düşük" && quality.Label(1).text == "Orta" && quality.Label(2).text == "Yüksek"
                && ambienceWord == "Açık" && Words(settingsBox, "Screen/SensitivityRow/Value") == "1,3x" && Label(play) == "Oyna" && Label(settings) == "Ayarlar" && Label(quit) == "Çıkış",
                "title " + title + ", sensitivity " + Words(settingsBox, "Screen/SensitivityRow/Value") + ", menu " + Label(play) + " / " + Label(settings) + " / " + Label(quit));
            yield return InTurkish("Settings");
            GameSettings.Language = Language.Turkish;
            yield return WaitRealtime(0.3f);

            // ---------- closing with Esc is quicker than opening ----------
            EventSystem.current.SetSelectedGameObject(back.gameObject);
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            float pressed = Time.realtimeSinceStartup, closedAt = -1f, hideAt = -1f, lifted = 0f;
            while (Time.realtimeSinceStartup - pressed < 1f)
            {
                if (hideAt < 0f && !settingsBox.IsOpen) hideAt = Time.realtimeSinceStartup;
                if (hideAt >= 0f && settingsGroup.alpha > 0.01f) lifted = Mathf.Max(lifted, settingsRect.anchoredPosition.y - rest);
                if (hideAt >= 0f && closedAt < 0f && settingsGroup.alpha <= 0.001f) closedAt = Time.realtimeSinceStartup;
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            float openTime = openEnd - openStart, closeTime = closedAt - hideAt;
            Check("Esc closes the box, faster than it opened", !settingsBox.IsOpen && menuBoard.IsOpen && closedAt > 0f && closeTime < openTime * 0.8f && lifted > 20f && Selected == settings.gameObject,
                "open " + F(openTime) + " s, close " + F(closeTime) + " s, lifts " + F(lifted) + " px");

            // ---------- back button, values survive closing ----------
            yield return WaitRealtime(0.5f);
            yield return Press(settings);
            yield return WaitRealtime(0.9f);
            bool kept = settingsBox.IsOpen && quality.Value == 0 && look.value == 13f && ambience.isOn && Mathf.Abs(slider.value - volumeAfter) < 0.001f;
            yield return Press(back);
            yield return WaitRealtime(0.9f);
            Check("back returns to the menu board", !settingsBox.IsOpen && menuBoard.IsOpen && menuGroup.alpha > 0.99f && settingsGroup.alpha < 0.01f && Selected == settings.gameObject,
                "menu alpha " + F(menuGroup.alpha) + ", settings alpha " + F(settingsGroup.alpha) + ", selected " + (Selected != null ? Selected.name : "none"));
            Check("the box shows the stored values again", kept, "kept " + kept);
            GameSettings.MasterVolume = 0.8f;
            yield return WaitRealtime(0.3f);
            yield return InTurkish("MainMenu");
            GameSettings.Language = Language.Turkish;
            yield return WaitRealtime(0.2f);
        }

        /// <summary>Game HUD, Pause, in-game Settings and the three results.</summary>
        IEnumerator GameScreens()
        {
            Oyun game = Oyun.I; Simulasyon sim = game.sim; GameHud hud = game.hud;
            var departureBoard = Find<LcdBoard>("DepartureBoard"); var moneyBoard = Find<LcdBoard>("MoneyBoard"); var stand = Find<LcdBoard>("AbilityStand");
            var warningBoard = Find<LcdBoard>("WarningBoard"); var pauseBoard = Find<LcdBoard>("PauseMenu"); var shiftBox = Find<LcdBoard>("ShiftBox"); var settingsBox = Find<LcdBoard>("SettingsBoard");
            var departure = departureBoard.GetComponent<DepartureBoardView>(); var shift = moneyBoard.GetComponent<ShiftView>(); var ability = stand.GetComponent<AbilityStandView>();
            var pauseView = shiftBox.GetComponent<PauseBoardView>(); var result = Find<ResultBoardView>("ResultBoard"); var banner = Find<BannerSign>("Ticker");
            var doors = Find<DoorWings>("DoorWings");
            var doorLamp = departureBoard.transform.parent.Find("DoorLamp").gameObject;
            var delayStrip = departureBoard.transform.parent.Find("DelayStrip").gameObject;
            var combo = (RectTransform)departureBoard.transform.parent.Find("ComboBadge");
            var player = sim.oyuncular[game.yerel];

            // ---------- Game HUD ----------
            float wait = Time.realtimeSinceStartup;
            while (banner.IsShowing && Time.realtimeSinceStartup - wait < 12f) yield return null;
            Check("HUD is three boards on one canvas", hud.Current == GameHud.View.Play && departureBoard.IsOpen && moneyBoard.IsOpen && stand.IsOpen && !pauseBoard.IsOpen && !shiftBox.IsOpen
                && FindObjectsByType<Canvas>().Length == 1, "view " + hud.Current + ", boards " + departureBoard.ShowCount + "/" + moneyBoard.ShowCount + "/" + stand.ShowCount);
            Check("event parts are away while nothing happens", !doorLamp.activeSelf && !delayStrip.activeSelf && !combo.gameObject.activeSelf && !warningBoard.IsOpen && !ability.IsChipShown && !banner.IsShowing,
                "lamp " + doorLamp.activeSelf + ", delay " + delayStrip.activeSelf + ", combo " + combo.gameObject.activeSelf + ", warning " + warningBoard.IsOpen + ", chip " + ability.IsChipShown + ", strip " + banner.IsShowing);
            var moneyRect = (RectTransform)moneyBoard.transform; var standRect = (RectTransform)stand.transform;
            Check("corner parts stay on the screen", InsideScreen(moneyRect) && InsideScreen((RectTransform)ability.Push.transform) && InsideScreen((RectTransform)ability.Whistle.transform),
                "money " + Area(moneyRect));

            // Nobody pushes in this test. Money and combo are fed in by hand so their boards can be measured.
            wait = Time.realtimeSinceStartup;
            while (sim.tren.durum != TrenDurum.Bindirme && Time.realtimeSinceStartup - wait < 25f) yield return null;
            yield return WaitRealtime(1f);
            int rolls = shift.Money.RollCount, combos = departure.ComboCount;
            sim.G.para += 260;
            player.kombo = 3; player.komboT = 60f;
            float comboMax = 0f, fedAt = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - fedAt < 0.6f) { comboMax = Mathf.Max(comboMax, Mathf.Abs(combo.localScale.x - 1f)); yield return null; }
            var moneyText = shift.Money.GetComponent<TMP_Text>();
            Check("money rolls up like a counter", shift.Money.RollCount > rolls && moneyText.text == UiFormat.Money(shift.Money.Value), "rolls " + (shift.Money.RollCount - rolls) + ", label " + moneyText.text);
            Check("combo circle pops when there is a combo", departure.ComboCount > combos && combo.gameObject.activeInHierarchy && comboMax > 0.03f,
                "shows " + (departure.ComboCount - combos) + ", max scale offset " + F(comboMax));
            Shot("GameHUDCombo");

            // ---------- the three door buttons answer the keys ----------
            MoveMouse(new Vector2(4f, 4f), false);
            int pushes = ability.Push.PressCount, whistles = ability.Whistle.PressCount;
            yield return PressKey(Key.Space);
            yield return WaitRealtime(0.3f);
            yield return PressKey(Key.F);
            yield return WaitRealtime(0.5f);
            Shot("GameHUDButtons");
            Check("Space presses the Push button", ability.Push.PressCount > pushes, "presses " + (ability.Push.PressCount - pushes));
            Check("F presses the Whistle button and it recharges", ability.Whistle.PressCount > whistles && !ability.Whistle.IsReady, "presses " + (ability.Whistle.PressCount - whistles) + ", ready " + ability.Whistle.IsReady);

            // The picture of the design: a calm platform with 7,6 s to departure.
            wait = Time.realtimeSinceStartup;
            while (banner.IsShowing && Time.realtimeSinceStartup - wait < 8f) yield return null;
            wait = Time.realtimeSinceStartup;
            while (sim.tren.durum == TrenDurum.Bindirme && sim.tren.kalkisSayaci > 7.6f && Time.realtimeSinceStartup - wait < 30f) yield return null;
            Shot("GameHUD");
            Audit("GameHUD");
            yield return null;
            yield return InTurkish("GameHUD");

            // ---------- low satisfaction brings the warning box ----------
            int warnings = shift.WarningCount;
            float satisfaction = sim.G.memnuniyet;
            sim.G.memnuniyet = 25;
            yield return WaitRealtime(0.8f);
            bool warned = warningBoard.IsOpen && shift.IsWarning && shift.WarningCount == warnings + 1;
            Shot("GameHUDLowSatisfaction");
            Audit("GameHUDLowSatisfaction");
            yield return InTurkish("GameHUDLowSatisfaction");
            sim.G.memnuniyet = 90;
            yield return WaitRealtime(0.6f);
            Check("warning box comes on when satisfaction is low and leaves when it is fine", warned && !warningBoard.IsOpen && !shift.IsWarning, "came " + warned + ", left " + !warningBoard.IsOpen);
            sim.G.memnuniyet = satisfaction;

            // Last seconds, doors closing, late train: door lamp, strip, red delay.
            int lamps = departure.LampCount, lines = banner.ShowCount, delays = departure.DelayCount;
            int ticks = departure.TickCount;
            bool warningShot = false, lampShot = false;
            wait = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - wait < 45f && sim.G.mod == OyunModu.Oynaniyor)
            {
                if (!lampShot && doorLamp.activeSelf) { lampShot = true; yield return WaitRealtime(0.1f); Shot("GameHUDLastSeconds"); }
                if (!warningShot && delayStrip.activeSelf) { yield return WaitRealtime(0.35f); warningShot = true; Shot("GameHUDDelay"); Audit("GameHUDDelay"); }
                if (warningShot && departure.LampCount > lamps) break;
                if (sim.tren.durum == TrenDurum.Kalkiyor || sim.tren.durum == TrenDurum.Uzakta) break;
                yield return null;
            }
            if (!warningShot) Shot("GameHUDDelay");
            if (sim.G.mod == OyunModu.Oynaniyor) yield return InTurkish("GameHUDDelayNow");
            Check("door lamp comes on in the last seconds", departure.LampCount > lamps, "lamp " + (departure.LampCount - lamps));
            Check("the digits tick when the last seconds begin", departure.TickCount > ticks, "ticks " + (departure.TickCount - ticks));
            Check("an event runs on the strip", banner.ShowCount > lines, "lines " + (banner.ShowCount - lines));
            Check("delay strip comes on when the train is late", departure.DelayCount > delays && warningShot, "shows " + (departure.DelayCount - delays));

            // ---------- Pause ----------
            MoveMouse(new Vector2(4f, 4f), false);   // away from the boards: a button under the pointer would take the selection
            yield return null;
            var resume = At<Button>(pauseBoard, "Screen/BtnResume"); var pauseSettings = At<Button>(pauseBoard, "Screen/BtnSettings"); var pauseMenu = At<Button>(pauseBoard, "Screen/BtnMainMenu");
            yield return PressKey(Key.Escape);
            bool hudGone = departureBoard.GetComponent<CanvasGroup>().alpha < 0.01f && stand.GetComponent<CanvasGroup>().alpha < 0.01f;
            float pausedAt = Time.realtimeSinceStartup; double simTime = sim.G.zaman;
            bool lighting = false;
            while (Time.realtimeSinceStartup - pausedAt < 0.9f)
            {
                if (pauseBoard.IsMoving) lighting = true;
                yield return null;
            }
            Shot("Pause");
            Audit("Pause");
            Check("Esc pauses the game", game.duraklat && Time.timeScale == 0f && hud.Current == GameHud.View.Pause && Math.Abs(sim.G.zaman - simTime) < 0.001, "timeScale " + F(Time.timeScale) + ", view " + hud.Current);
            Check("pause boards light up while time stands still", hudGone && lighting && pauseBoard.IsOpen && shiftBox.IsOpen && !departureBoard.IsOpen && !stand.IsOpen && !moneyBoard.IsOpen,
                "HUD off at once " + hudGone + ", lighting seen " + lighting);
            Check("pause lists the goals and the train", pauseView.Goals.Length == 3 && pauseView.Status.Length > 0 && Shows(shiftBox, Loc.T(sim.Sv.ad)), pauseView.Status);
            Check("pause has the three buttons", Label(resume) == "Resume" && Label(pauseSettings) == "Settings" && Label(pauseMenu) == "Main menu" && Selected == resume.gameObject,
                Label(resume) + " / " + Label(pauseSettings) + " / " + Label(pauseMenu) + ", selected " + (Selected != null ? Selected.name : "none"));
            yield return InTurkish("Pause");

            // ---------- Settings inside the game ----------
            yield return Press(pauseSettings);
            yield return WaitRealtime(1f);
            Shot("PauseSettings");
            Check("settings box replaces the pause boards", hud.Current == GameHud.View.Settings && settingsBox.IsOpen && !pauseBoard.IsOpen && !shiftBox.IsOpen && Time.timeScale == 0f, "view " + hud.Current);
            Audit("PauseSettings");
            Check("settings box fits the screen while paused", InsideScreen((RectTransform)settingsBox.transform), Area((RectTransform)settingsBox.transform));
            Slider slider = At<Slider>(settingsBox, "Screen/VolumeRow/ValueSlider"), look = At<Slider>(settingsBox, "Screen/SensitivityRow/ValueSlider");
            Toggle ambience = At<Toggle>(settingsBox, "Screen/AmbienceRow/Switch"), language = At<Toggle>(settingsBox, "Screen/LanguageRow/Switch");
            SegmentSelector quality = At<SegmentSelector>(settingsBox, "Screen/QualityRow/QualitySelector");
            Check("in-game settings show the stored values", quality.Value == 0 && look.value == 13f && ambience.isOn && Selected == slider.gameObject,
                "quality " + quality.Value + ", sensitivity " + F(look.value) + ", selected " + SelectedPlace);
            float volumeBefore = GameSettings.MasterVolume;
            yield return Click((RectTransform)slider.transform, 0.6f);
            yield return WaitRealtime(0.2f);
            if (Mathf.Abs(slider.value - 0.6f) > 0.1f) { fallbacks.Add("volume slider in game"); slider.value = 0.6f; yield return null; }
            Check("volume works inside the game", Mathf.Abs(AudioListener.volume - slider.value) < 0.001f && Mathf.Abs(slider.value - 0.6f) < 0.1f, "slider " + F(slider.value) + ", listener " + F(AudioListener.volume));
            GameSettings.MasterVolume = volumeBefore;

            AudioSource hum = AmbienceSource();
            bool humBefore = hum != null && hum.isPlaying && !hum.mute;
            yield return Click((RectTransform)ambience.transform);
            yield return WaitRealtime(0.3f);
            bool humMuted = hum != null && hum.mute;
            yield return Click((RectTransform)ambience.transform);
            yield return WaitRealtime(0.3f);
            Check("ambience switch silences the station hum", humBefore && humMuted && hum != null && !hum.mute, "playing " + humBefore + ", muted " + humMuted);

            yield return Click((RectTransform)language.transform);
            yield return WaitRealtime(0.4f);
            if (!language.isOn) { fallbacks.Add("language switch in game"); language.isOn = true; yield return WaitRealtime(0.4f); }
            bool pausedTurkish = GameSettings.Language == Language.Turkish && Label(resume) == "Devam et" && Label(pauseMenu) == "Ana menü" && Words(settingsBox, "Screen/TitleStrip/Title") == "Ayarlar";
            yield return InTurkish("PauseSettings");
            GameSettings.Language = Language.Turkish;
            yield return Click((RectTransform)language.transform);
            yield return WaitRealtime(0.4f);
            if (language.isOn) { fallbacks.Add("language switch back"); language.isOn = false; yield return WaitRealtime(0.4f); }
            Check("language changes inside the game, both ways", pausedTurkish && GameSettings.Language == Language.English && Label(resume) == "Resume", "Turkish " + pausedTurkish + ", back " + Label(resume));

            yield return Click((RectTransform)quality.transform, 0.83f);
            yield return WaitRealtime(0.3f);
            if (quality.Value != 2) { fallbacks.Add("quality segment in game"); EventSystem.current.SetSelectedGameObject(quality.gameObject); yield return PressKey(Key.RightArrow); yield return PressKey(Key.RightArrow); yield return WaitRealtime(0.3f); }
            Check("quality changes inside the game", QualityName == "High" && Mathf.Abs(RenderScale - 1f) < 0.001f, "level " + QualityName + ", render scale " + F(RenderScale));
            MoveMouse(new Vector2(4f, 4f), false);
            yield return null;
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(0.9f);
            Check("Esc closes the settings box, not the pause", hud.Current == GameHud.View.Pause && game.duraklat && pauseBoard.IsOpen && !settingsBox.IsOpen && Selected == pauseSettings.gameObject,
                "view " + hud.Current + ", selected " + (Selected != null ? Selected.name : "none"));

            // ---------- resume, with the keyboard ----------
            yield return PressKey(Key.UpArrow);
            yield return WaitRealtime(0.1f);
            bool resumeSelected = Selected == resume.gameObject;
            yield return PressKey(Key.Enter);
            yield return WaitRealtime(0.9f);
            Check("arrow up and Enter work while paused", resumeSelected, "selected before Enter: " + (resumeSelected ? resume.name : "other"));
            Check("Resume resumes the shift", !game.duraklat && Time.timeScale > 0f && hud.Current == GameHud.View.Play && departureBoard.IsOpen && stand.IsOpen && moneyBoard.IsOpen && !pauseBoard.IsOpen && !shiftBox.IsOpen && sim.G.zaman > simTime,
                "timeScale " + F(Time.timeScale) + ", view " + hud.Current);

            // ---------- mouse sensitivity moves the view ----------
            yield return Look(game.girdi, 2f);
            float fast = looked;
            yield return Look(game.girdi, 0.5f);
            float slow = looked;
            GameSettings.MouseSensitivity = 1f;
            Check("mouse sensitivity changes the look speed", Cursor.lockState == CursorLockMode.Locked && slow > 0.01f && Mathf.Abs(fast / slow - 4f) < 0.2f,
                "100 px turns " + F(fast) + " rad at 200%, " + F(slow) + " rad at 50%");

            // ---------- Result: lost ----------
            // The quickest honest way to lose: safety runs out, the simulation ends the level by its own rule.
            MoveMouse(new Vector2(4f, 4f), false);
            int reveals = result.RevealCount, closes = doors.CloseCount;
            sim.G.guvenlik = -5;
            float lostAt = Time.realtimeSinceStartup;
            while (sim.G.mod != OyunModu.Sonuc && Time.realtimeSinceStartup - lostAt < 3f) yield return null;
            var primary = At<Button>(result, "ResultButtons/BtnPrimary"); var second = At<Button>(result, "ResultButtons/BtnSecond"); var third = At<Button>(result, "ResultButtons/BtnThird");
            var buttons = At<CanvasGroup>(result, "ResultButtons");
            bool sawRevealing = false, buttonsLate = false, lostShot = false;
            float resultStart = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - resultStart < 4f)
            {
                if (result.IsRevealing)
                {
                    sawRevealing = true;
                    if (buttons.alpha < 0.01f) buttonsLate = true;
                    if (!lostShot && Time.realtimeSinceStartup - resultStart > 0.7f) { lostShot = true; Shot("ResultLoseRevealing"); }
                }
                else if (sawRevealing) break;
                yield return null;
            }
            yield return WaitRealtime(0.6f);
            Shot("ResultLose");
            Audit("ResultLose");
            Check("lost level shows one big result", hud.Current == GameHud.View.Result && result.Title == "Level failed" && !departureBoard.IsOpen
                && primary.gameObject.activeInHierarchy && second.gameObject.activeInHierarchy && !third.gameObject.activeInHierarchy && Label(primary) == "Retry" && Label(second) == "Main menu",
                result.Title + ": " + Label(primary) + " / " + Label(second) + ", " + Words(result, "ResultBanner/Screen/Words/Subline"));
            Check("result opens behind the doors, then step by step", doors.CloseCount > closes && result.RevealCount == reveals + 1 && sawRevealing && buttonsLate && !result.IsRevealing && Selected == primary.gameObject,
                "door closes " + (doors.CloseCount - closes) + ", reveals " + (result.RevealCount - reveals) + ", selected " + (Selected != null ? Selected.name : "none"));
            Action redraw = () => { result.Show(sim, 0f); result.Finish(); };
            yield return InTurkish("ResultLose", redraw);

            // ---------- Retry, then a won level ----------
            yield return WaitRealtime(0.3f);
            yield return Press(primary);
            yield return WaitRealtime(1.2f);
            Check("Retry restarts the level", sim.G.mod == OyunModu.Oynaniyor && sim.G.seviye == 0 && sim.G.para == 0 && hud.Current == GameHud.View.Play && departureBoard.IsOpen && !doors.IsClosed,
                "mode " + sim.G.mod + ", view " + hud.Current);

            // The break between two shifts and a won level cannot be played out by a test that does not push.
            // The end-of-shift and end-of-level rules of the simulation are called directly; the numbers on these two boards are test data.
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Simulasyon).GetMethod("VardiyaBitti", flags).Invoke(sim, null);
            yield return WaitRealtime(3f);
            Shot("ShiftBreak");
            Audit("ShiftBreak");
            Check("break between shifts uses the same screen", sim.G.mod == OyunModu.Ara && hud.Current == GameHud.View.Result && Label(primary) == "Next shift" && result.Title == "Shift complete",
                result.Title + ": " + Label(primary));
            yield return InTurkish("ShiftBreak", redraw);
            yield return WaitRealtime(0.3f);
            yield return Press(primary);
            yield return WaitRealtime(1.2f);
            Check("Next shift starts the next shift", sim.G.mod == OyunModu.Oynaniyor && sim.G.vardiya == 1 && hud.Current == GameHud.View.Play, "shift " + sim.G.vardiya + ", view " + hud.Current);

            foreach (Hedef goal in sim.Sv.hedefler)
            {
                int value = Mathf.CeilToInt(goal.deger);
                if (goal.tur == HedefTuru.Binen) sim.G.ist.binen = value + 6;
                else if (goal.tur == HedefTuru.Itilen) sim.G.ist.itilen = value + 3;
                else if (goal.tur == HedefTuru.DurdurulanKosucu) sim.G.ist.durdurulanKosucu = value;
                else if (goal.tur == HedefTuru.AzamiGecikme) sim.G.ist.azamiGecikme = goal.deger * 0.6f;
                else sim.G.ist.kusursuzItis = value + 1;
            }
            sim.G.ist.azamiKombo = 5; sim.G.ist.tekme = 2; sim.G.para = 940;
            typeof(Simulasyon).GetMethod("SeviyeBitir", flags).Invoke(sim, new object[] { false, "" });
            yield return WaitRealtime(3.2f);
            Shot("ResultWin");
            Audit("ResultWin");
            Check("won level offers the next one", !sim.G.basarisiz && result.Title == "Level complete" && third.gameObject.activeInHierarchy
                && Label(primary) == "Next level" && Label(second) == "Retry" && Label(third) == "Main menu" && Selected == primary.gameObject && result.Earnings.Value == 940,
                result.Title + ": " + Label(primary) + " / " + Label(second) + " / " + Label(third) + ", earnings " + result.Earnings.Value);
            yield return InTurkish("ResultWin", redraw);
            yield return WaitRealtime(0.3f);
            yield return Press(primary);
            yield return WaitRealtime(1.2f);
            Check("Next level starts level 2", sim.G.mod == OyunModu.Oynaniyor && sim.G.seviye == 1 && hud.Current == GameHud.View.Play, "level " + (sim.G.seviye + 1) + ", view " + hud.Current);

            // ---------- the longest values the boards can get ----------
            yield return WaitRealtime(1.0f);
            wait = Time.realtimeSinceStartup;
            while (sim.tren.durum != TrenDurum.Bindirme && Time.realtimeSinceStartup - wait < 25f) yield return null;
            player = sim.oyuncular[game.yerel];
            sim.G.para = 98500; player.kombo = 12; player.komboT = 60f;
            sim.G.ist.binen = 135; sim.G.ist.itilen = 128; sim.G.ist.durdurulanKosucu = 112; sim.G.ist.kusursuzItis = 104; sim.G.ist.azamiGecikme = 12.4f;
            sim.G.memnuniyet = 12; sim.G.guvenlik = 9;
            yield return WaitRealtime(1.0f);
            banner.Clear();
            Shot("StressHUD");
            Audit("StressHUD");
            yield return null;
            yield return InTurkish("StressHUD");
            yield return BannerSweep(banner, (RectTransform)departureBoard.transform, moneyRect);
            sim.tren.gecikme = 12.4f;
            yield return WaitRealtime(0.3f);
            banner.Clear();
            yield return null;
            Shot("StressHUDDelay");
            Audit("StressHUDDelay");
            yield return null;
            yield return InTurkish("StressHUDDelay");
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(1f);
            Shot("StressPause");
            Audit("StressPause");
            yield return InTurkish("StressPause");
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(0.9f);
            sim.G.memnuniyet = 80; sim.G.guvenlik = 80;
            sim.G.ist.azamiKombo = 12; sim.G.ist.tekme = 112;
            typeof(Simulasyon).GetMethod("SeviyeBitir", flags).Invoke(sim, new object[] { false, "" });
            yield return WaitRealtime(3.2f);
            Shot("StressResult");
            Audit("StressResult");
            yield return InTurkish("StressResult", redraw);
            yield return WaitRealtime(0.3f);
            yield return Press(third.gameObject.activeInHierarchy ? second : primary);
            yield return WaitRealtime(1.2f);

            // ---------- back to the main menu from Pause ----------
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(0.9f);
            yield return Press(pauseMenu);
            float leaveStart = Time.realtimeSinceStartup;
            while (SceneManager.GetActiveScene().name != SceneFlow.MainMenu && Time.realtimeSinceStartup - leaveStart < 8f) yield return null;
            yield return WaitRealtime(1.6f);
            Check("Main menu returns to the main menu", SceneManager.GetActiveScene().name == SceneFlow.MainMenu && Time.timeScale == 1f && Cursor.lockState == CursorLockMode.None,
                "scene " + SceneManager.GetActiveScene().name + ", timeScale " + F(Time.timeScale));

            var menu = Find<MainMenuController>("MenuController");
            yield return Press(Find<Button>("BtnSettings"));
            yield return WaitRealtime(0.9f);
            SegmentSelector shown = At<SegmentSelector>(Find<LcdBoard>("SettingsBoard"), "Screen/QualityRow/QualitySelector");
            Check("settings are still there back in the menu", menu.IsIntroComplete && shown.Value == 2 && QualityName == "High", "quality " + QualityName);
        }
    }
}
