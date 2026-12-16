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
    /// Walks Splash -> MainMenu -> Settings -> Back -> Play -> Game HUD -> Pause -> Settings -> Resume -> Game Over
    /// with a virtual mouse and keyboard, measures the tweens and writes flow_report.txt and one screenshot per screen.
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

        /// <summary>Drops every event line of both languages on the banner and checks that it stays clear of the boards.</summary>
        IEnumerator BannerSweep(BannerSign banner, params RectTransform[] boards)
        {
            var problems = new List<string>();
            int count = 0;
            var lines = new List<string[]>(Loc.All);
            foreach (string[] line in lines)
            {
                if (Array.IndexOf(BannerLines, line[0]) < 0) continue;
                foreach (string one in line)
                {
                    banner.Show(string.Format(one, 12), "");
                    yield return WaitRealtime(0.3f);
                    count++;
                    Rect plate = ScreenRect((RectTransform)banner.transform);
                    foreach (RectTransform board in boards)
                        if (plate.Overlaps(ScreenRect(board))) problems.Add("\"" + one + "\" covers " + board.name);
                    TMP_Text message = banner.GetComponentInChildren<TMP_Text>();
                    message.ForceMeshUpdate();
                    if (message.textInfo.lineCount > 2 || message.isTextOverflowing) problems.Add("\"" + one + "\" takes " + message.textInfo.lineCount + " lines");
                }
            }
            banner.Clear();
            Check("every banner line fits, both languages", count == BannerLines.Length * 2 && problems.Count == 0, count + " banners" + (problems.Count > 0 ? ": " + string.Join("; ", problems) : ""));
        }

        static readonly string[] BannerLines =
        {
            Loc.En("sim.lastSecondSave"), Loc.En("sim.kickCount"), Loc.En("sim.melody"), Loc.En("sim.doorsClosing"), Loc.En("sim.perfectDeparture"),
            Loc.En("sim.onTime"), Loc.En("sim.delay"), Loc.En("sim.lastSecondRunner")
        };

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
            yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        /// <summary>Clicks a button with the virtual mouse; when the click does not arrive, invokes it and notes the fallback.</summary>
        IEnumerator Press(Button button, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
        {
            if (button == null) { Check("button to press exists", false, "line " + line); yield break; }
            var punch = button.GetComponent<ButtonPunch>();
            int before = punch != null ? punch.PunchCount : 0;
            yield return Click((RectTransform)button.transform);
            yield return null;
            if (punch != null && punch.PunchCount == before) { fallbacks.Add(button.name); button.onClick.Invoke(); }
        }

        static GameObject Selected => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        static string SpriteName(Component button)
        {
            var image = button.GetComponent<Image>();
            return image.overrideSprite != null ? image.overrideSprite.name : image.sprite != null ? image.sprite.name : "none";
        }

        IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        static string QualityName => QualitySettings.names[QualitySettings.GetQualityLevel()];

        static float RenderScale => GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp ? urp.renderScale : -1f;

        static string SelectedPlace
        {
            get
            {
                if (Selected == null) return "none";
                return Selected.name == "BtnBack" || Selected.transform.parent == null ? Selected.name : Selected.transform.parent.name.Replace("Cell", "");
            }
        }

        static float Alpha(Transform from)
        {
            float alpha = 1f;
            for (; from != null; from = from.parent)
                if (from.TryGetComponent(out CanvasGroup group)) alpha *= group.alpha;
            return alpha;
        }

        /// <summary>Screen rectangle of the letters that are really drawn (without the padding around the glyphs).</summary>
        static bool LetterRect(TMP_Text text, out Rect area)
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
            }
            area = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            return xMax > xMin;
        }

        /// <summary>Every visible text must be inside the screen and no two texts may cover each other.</summary>
        void Audit(string screen)
        {
            // Earnings are judged at rest, not in the middle of their punch.
            foreach (ShiftPlateView plate in FindObjectsByType<ShiftPlateView>()) plate.transform.Find("Money").DOComplete();
            var texts = new List<TMP_Text>();
            var areas = new List<Rect>();
            var problems = new List<string>();
            GameObject list = GameObject.Find("Dropdown List");
            foreach (TMP_Text text in FindObjectsByType<TMP_Text>())
            {
                if (list != null && !text.transform.IsChildOf(list.transform) && LetterRect(text, out Rect under) && under.Overlaps(ScreenRect((RectTransform)list.transform))) continue;
                if (!text.enabled || string.IsNullOrEmpty(text.text) || Alpha(text.transform) < 0.5f) continue;
                if (text.GetComponentInParent<Canvas>() == null || text.GetComponentInParent<WorldLabel>() != null) continue;
                if (!LetterRect(text, out Rect area)) continue;
                if (area.xMin < -1f || area.yMin < -1f || area.xMax > Screen.width + 1f || area.yMax > Screen.height + 1f) problems.Add(Where(text) + " leaves the screen");
                for (int i = 0; i < areas.Count; i++)
                    if (Mathf.Min(area.xMax, areas[i].xMax) - Mathf.Max(area.xMin, areas[i].xMin) > 1f && Mathf.Min(area.yMax, areas[i].yMax) - Mathf.Max(area.yMin, areas[i].yMin) > 1f)
                        problems.Add(Where(text) + " covers " + Where(texts[i]));
                // The event banner keeps the words it was shown with; the box with the language switch removes it first.
                if (text.GetComponentInParent<BannerSign>() == null && OtherLanguage(text.text)) problems.Add(Where(text) + " is in the other language");
                texts.Add(text);
                areas.Add(area);
            }
            Check("layout " + screen, problems.Count == 0, texts.Count + " texts" + (problems.Count > 0 ? ": " + string.Join("; ", problems) : ""));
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

        void CheckFits(string name, RectTransform box, RectTransform titleBoard)
        {
            Rect area = ScreenRect(box);
            bool inside = area.xMin >= 0f && area.yMin >= 0f && area.xMax <= Screen.width && area.yMax <= Screen.height;
            float gap = titleBoard != null && ScreenRect(titleBoard).xMax > area.xMin ? ScreenRect(titleBoard).yMin - area.yMax : 999f;
            Check(name, inside && gap > 0f, "screen " + Screen.width + "x" + Screen.height + ", box " + F(area.xMin) + "," + F(area.yMin) + " .. " + F(area.xMax) + "," + F(area.yMax)
                + (gap < 999f ? ", gap to title board " + F(gap) : ""));
        }

        /// <summary>Opens the quality list (mouse, or keyboard when already selected) and picks a row with the mouse.</summary>
        IEnumerator PickQuality(TMP_Dropdown dropdown, int choice)
        {
            yield return Click((RectTransform)dropdown.transform);
            yield return WaitRealtime(0.25f);
            if (!dropdown.IsExpanded) { fallbacks.Add("quality list"); dropdown.Show(); yield return WaitRealtime(0.25f); }
            Toggle[] rows = ListRows(dropdown);
            if (rows.Length == 3) yield return Click((RectTransform)rows[choice].transform);
            yield return WaitRealtime(0.4f);
            if (dropdown.value != choice) { fallbacks.Add("quality row " + choice); dropdown.value = choice; dropdown.Hide(); yield return WaitRealtime(0.2f); }
        }

        static Toggle[] ListRows(TMP_Dropdown dropdown)
        {
            Transform list = dropdown.transform.Find("Dropdown List");
            return list != null ? list.GetComponentsInChildren<Toggle>() : new Toggle[0];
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

        IEnumerator Run()
        {
            bool handOver = Array.IndexOf(Environment.GetCommandLineArgs(), "-otomatikTest") >= 0;

            // ---------- Splash ----------
            Check("first scene is Splash", SceneManager.GetActiveScene().name == SceneFlow.Splash, SceneManager.GetActiveScene().name);
            yield return null;
            Image fill = Find<Image>("BandFill");
            RectTransform track = Find<RectTransform>("BandTrack");
            BoardDrop splashTitle = Find<BoardDrop>("TitleBoard");
            CanvasGroup titleGroup = splashTitle.GetComponent<CanvasGroup>(), splashFade = Find<CanvasGroup>("ScreenFade");
            Check("loading bar is Filled / Horizontal", fill.type == Image.Type.Filled && fill.fillMethod == Image.FillMethod.Horizontal && fill.fillOrigin == (int)Image.OriginHorizontal.Left && fill.sprite != null,
                "type " + fill.type + ", method " + fill.fillMethod + ", sprite " + (fill.sprite != null ? fill.sprite.name : "none"));
            float fillMin = 9f, fillMax = 0f, trackPunch = 0f, splashStart = Time.realtimeSinceStartup;
            float logoScaleMin = 9f, fillStarted = -1f, fillFull = -1f, fadeMax = 0f;
            bool logoFaded = false, logoShot = false, midShot = false, fullShot = false, fadeShot = false;
            int titleShows = -1, fadeSteps = 0;
            while (SceneManager.GetActiveScene().name == SceneFlow.Splash && Time.realtimeSinceStartup - splashStart < 15f)
            {
                float now = Time.realtimeSinceStartup;
                if (splashTitle != null)
                {
                    titleShows = splashTitle.ShowCount;
                    float alpha = titleGroup.alpha, scale = splashTitle.transform.localScale.x;
                    if (titleShows > 0) logoScaleMin = Mathf.Min(logoScaleMin, scale);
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
                if (track != null) trackPunch = Mathf.Max(trackPunch, Mathf.Abs(track.localScale.x - 1f));
                float black = splashFade != null ? splashFade.alpha : -1f;
                if (black >= 0f) fadeMax = Mathf.Max(fadeMax, black);
                if (black > 0.02f && black < 0.98f) fadeSteps++;
                if (midShot && !fullShot && fillFull > 0f && now - fillFull > 0.12f) { fullShot = true; Shot("SplashFull"); Audit("Splash"); CheckFonts("on the splash"); }
                else if (!fadeShot && black > 0.35f && black < 0.85f) { fadeShot = true; Shot("SplashFade"); }
                yield return null;
            }
            float splashTime = Time.realtimeSinceStartup - splashStart;
            Check("splash board drops", titleShows == 1, "shows " + titleShows);
            Check("logo grows and appears", logoScaleMin < 0.75f && logoFaded, "scale from " + F(logoScaleMin) + ", half transparent frames " + logoFaded);
            Check("loading bar fills from empty to full in a few seconds", fillMin < 0.02f && fillMax > 0.999f && fillFull - fillStarted > 1.5f && fillFull - fillStarted < 4f,
                "fillAmount " + F(fillMin) + " -> " + F(fillMax) + " in " + F(fillFull - fillStarted) + " s");
            Check("splash band punches when full", trackPunch > 0.03f, "max scale offset " + F(trackPunch));
            Check("screen fades to black before the menu", fadeMax > 0.99f && fadeSteps > 3, "black up to " + F(fadeMax) + " over " + fadeSteps + " frames");
            Check("splash goes to MainMenu by itself", SceneManager.GetActiveScene().name == SceneFlow.MainMenu, "after " + F(splashTime) + " s");

            // ---------- MainMenu: boards drop, title breathes ----------
            CanvasGroup menuFade = Find<CanvasGroup>("ScreenFade");
            float menuBlack = menuFade.alpha;
            yield return null;
            RectTransform title = Find<RectTransform>("TitleBoard");
            BoardDrop menuBox = Find<BoardDrop>("MenuBox"), settingsBox = Find<BoardDrop>("SettingsBox");
            var play = Find<Button>("BtnPlay"); var settings = Find<Button>("BtnSettings"); var quit = Find<Button>("BtnQuit");
            var menu = Find<MainMenuController>("MenuController");
            var menuGroup = menuBox.GetComponent<CanvasGroup>();
            float titleMin = 9f, titleMax = 0f, menuStart = Time.realtimeSinceStartup, firstAlpha = menuGroup.alpha, dropFrom = 0f, swingMax = 0f;
            var menuRect = (RectTransform)menuBox.transform; float restY = menuRect.anchoredPosition.y;
            while (Time.realtimeSinceStartup - menuStart < 4.2f)
            {
                titleMin = Mathf.Min(titleMin, title.localScale.x); titleMax = Mathf.Max(titleMax, title.localScale.x);
                if (menuGroup.alpha > 0.01f)
                {
                    dropFrom = Mathf.Max(dropFrom, menuRect.anchoredPosition.y - restY);
                    swingMax = Mathf.Max(swingMax, Mathf.Abs(Mathf.DeltaAngle(0f, menuRect.localEulerAngles.z)));
                }
                yield return null;
            }
            Shot("MainMenu");
            Audit("MainMenu");
            Check("menu opens from black", menuBlack > 0.9f && menuFade.alpha < 0.01f && !menuFade.blocksRaycasts, "black " + F(menuBlack) + " -> " + F(menuFade.alpha));
            Check("title breathes", titleMin > 0.99f && titleMax > 1.02f && titleMax < 1.04f, "scale " + F(titleMin) + " .. " + F(titleMax));
            Check("menu boards drop from above and swing", firstAlpha < 0.05f && menuGroup.alpha > 0.99f && dropFrom > 20f && swingMax > 0.5f && menu.IsIntroComplete
                && Mathf.Abs(menuRect.anchoredPosition.y - restY) < 0.5f,
                "alpha " + F(firstAlpha) + " -> " + F(menuGroup.alpha) + ", from +" + F(dropFrom) + " px, swing " + F(swingMax) + " deg");
            Check("menu has the three buttons", play != null && settings != null && quit != null
                && Label(play) == "Play" && Label(settings) == "Settings" && Label(quit) == "Quit" && GameSettings.Language == Language.English, Label(play) + " / " + Label(settings) + " / " + Label(quit));
            CheckFonts("in the menu");
            Check("Play is selected for keyboard and gamepad", Selected == play.gameObject, Selected != null ? Selected.name : "none");

            // ---------- keyboard navigation ----------
            string route = "";
            foreach (Key key in new[] { Key.DownArrow, Key.RightArrow, Key.LeftArrow, Key.UpArrow })
            {
                yield return PressKey(key);
                yield return WaitRealtime(0.1f);
                route += (route.Length > 0 ? ">" : "") + (Selected != null ? Selected.name : "none");
            }
            Check("arrow keys move between the menu buttons", route == settings.name + ">" + quit.name + ">" + settings.name + ">" + play.name, route);

            // ---------- hover and pressed look ----------
            MoveMouse(ScreenPoint((RectTransform)settings.transform), false);
            yield return WaitRealtime(0.3f);
            if (Selected != settings.gameObject)
            {
                fallbacks.Add("hover");
                ExecuteEvents.Execute(settings.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
                yield return WaitRealtime(0.2f);
            }
            Shot("MainMenuHover");
            Check("hover lights the button", Selected == settings.gameObject && SpriteName(settings) == "UI_Button_Sign_Hover",
                "selected " + (Selected != null ? Selected.name : "none") + ", sprite " + SpriteName(settings) + (fallbacks.Contains("hover") ? " (event fallback)" : " (virtual mouse)"));
            var settingsRect = (RectTransform)settingsBox.transform; var settingsGroup = settingsBox.GetComponent<CanvasGroup>();
            float settingsRest = settingsRect.anchoredPosition.y;   // before the click: a closed board rests in its place
            TMP_Text settingsLabel = settings.transform.Find("Label").GetComponent<TMP_Text>();
            Color restInk = settingsLabel.color;
            MoveMouse(ScreenPoint((RectTransform)settings.transform), true);
            yield return null; yield return null; yield return null;
            string pressedSprite = SpriteName(settings); Color pressedInk = settingsLabel.color;
            MoveMouse(ScreenPoint((RectTransform)settings.transform), false);
            yield return null; yield return null;
            MoveMouse(new Vector2(4f, 4f), false);
            Check("pressed button turns its label black", pressedSprite == "UI_Button_Sign_Pressed" && pressedInk.r < 0.2f && restInk.r > 0.9f,
                "sprite " + pressedSprite + ", ink " + ColorUtility.ToHtmlStringRGB(restInk) + " -> " + ColorUtility.ToHtmlStringRGB(pressedInk));

            // ---------- settings box (the click above already opened it when the virtual mouse works) ----------
            var settingsPunch = settings.GetComponent<ButtonPunch>();
            if (settingsPunch.PunchCount == 0) { fallbacks.Add("BtnSettings"); settings.onClick.Invoke(); }
            float punchMax = 0f, openStart = Time.realtimeSinceStartup, settingsFrom = 0f, popMin = 9f, openEnd = openStart;
            bool sawMenuLeave = false, popFaded = false;
            while (Time.realtimeSinceStartup - openStart < 0.9f)
            {
                punchMax = Mathf.Max(punchMax, Mathf.Abs(settings.transform.localScale.x - 1f));
                if (menuGroup.alpha < 0.5f) sawMenuLeave = true;
                if (settingsGroup.alpha > 0.01f)
                {
                    settingsFrom = Mathf.Max(settingsFrom, settingsRect.anchoredPosition.y - settingsRest);
                    popMin = Mathf.Min(popMin, settingsRect.localScale.x);
                }
                if (settingsGroup.alpha > 0.02f && settingsGroup.alpha < 0.98f) popFaded = true;
                if (settingsGroup.alpha < 0.99f || Mathf.Abs(settingsRect.localScale.x - 1f) > 0.005f) openEnd = Time.realtimeSinceStartup;
                yield return null;
            }
            Shot("Settings");
            Audit("Settings");
            Check("button punches on click", settingsPunch.PunchCount == 1 && punchMax > 0.03f, "punches " + settingsPunch.PunchCount + ", max scale offset " + F(punchMax));
            Check("settings box drops in place of the menu box", settingsBox.IsOpen && !menuBox.IsOpen && sawMenuLeave && settingsGroup.alpha > 0.99f && settingsFrom > 20f,
                "menu alpha " + F(menuGroup.alpha) + ", settings alpha " + F(settingsGroup.alpha) + ", from +" + F(settingsFrom) + " px");
            Check("settings box pops and fades in", popMin < 0.95f && popFaded, "scale from " + F(popMin) + ", half transparent frames " + popFaded);
            CheckFits("settings box fits the screen", settingsRect, title);

            var panel = settingsBox.transform;
            Slider slider = panel.Find("VolumeCell/ValueSlider").GetComponent<Slider>();
            Slider look = panel.Find("SensitivityCell/ValueSlider").GetComponent<Slider>();
            Toggle ambience = panel.Find("AmbienceCell/Switch").GetComponent<Toggle>();
            Toggle fullscreen = panel.Find("FullscreenCell/Switch").GetComponent<Toggle>();
            TMP_Dropdown quality = panel.Find("QualityCell/QualityList").GetComponent<TMP_Dropdown>();
            Toggle language = panel.Find("LanguageCell/Switch").GetComponent<Toggle>();
            var back = panel.Find("BtnBack").GetComponent<Button>();
            TMP_Text volumeText = panel.Find("VolumeCell/Value").GetComponent<TMP_Text>(), lookText = panel.Find("SensitivityCell/Value").GetComponent<TMP_Text>();
            Check("settings has six controls, volume selected first", Selected == slider.gameObject && ambience.isOn && !language.isOn && quality.options.Count == 3 && quality.value == 2
                && quality.options[0].text == "Low" && quality.options[1].text == "Medium" && quality.options[2].text == "High" && look.value == 10f && lookText.text == "100%",
                "selected " + SelectedPlace + ", quality " + quality.options[quality.value].text + ", sensitivity " + lookText.text);

            // ---------- volume slider ----------
            yield return Click((RectTransform)slider.transform, 0.3f);
            yield return WaitRealtime(0.2f);
            bool sliderByMouse = Mathf.Abs(slider.value - 0.3f) < 0.1f;
            if (!sliderByMouse) { fallbacks.Add("volume slider"); slider.value = 0.3f; yield return null; }
            Shot("SettingsVolume");
            Check("volume slider changes the volume", Mathf.Abs(AudioListener.volume - slider.value) < 0.001f && Mathf.Abs(GameSettings.MasterVolume - slider.value) < 0.001f && slider.value < 0.45f
                && volumeText.text == UiFormat.Percent(slider.value),
                "slider " + F(slider.value) + ", listener " + F(AudioListener.volume) + ", label " + volumeText.text + (sliderByMouse ? " (virtual mouse)" : " (set from code)"));

            // ---------- keyboard order ----------
            EventSystem.current.SetSelectedGameObject(slider.gameObject);
            yield return null;
            float volumeBeforeKey = slider.value;
            yield return PressKey(Key.RightArrow);
            float volumeAfterKey = slider.value;
            Check("left and right change the slider value", volumeAfterKey > volumeBeforeKey + 0.01f && Mathf.Abs(AudioListener.volume - slider.value) < 0.001f, "slider " + F(volumeBeforeKey) + " > " + F(volumeAfterKey));
            string walk = SelectedPlace; int lit = 0;
            for (int i = 0; i < 7; i++)
            {
                yield return PressKey(Key.DownArrow);
                walk += ">" + SelectedPlace;
                int bands = 0;
                foreach (FocusBand band in settingsBox.GetComponentsInChildren<FocusBand>()) if (band.IsLit) bands++;
                if (Selected != back.gameObject && bands == 1) lit++;
                if (i == 1) Shot("SettingsFocus");
            }
            Check("up and down walk through every row", walk == "Volume>Ambience>Quality>Sensitivity>Fullscreen>Language>BtnBack>Volume", walk);
            Check("the focused row is lit", lit == 6, lit + " of 6 rows lit one at a time");
            yield return PressKey(Key.DownArrow);
            yield return PressKey(Key.RightArrow);
            string across = SelectedPlace;
            yield return PressKey(Key.LeftArrow);
            across += ">" + SelectedPlace;
            yield return PressKey(Key.UpArrow);
            across += ">" + SelectedPlace;
            yield return PressKey(Key.DownArrow);
            yield return PressKey(Key.DownArrow);
            yield return PressKey(Key.RightArrow);
            across += ">" + SelectedPlace;
            yield return PressKey(Key.LeftArrow);
            across += ">" + SelectedPlace;
            Check("left and right change columns on the other rows", across == "Fullscreen>Ambience>Volume>Language>Quality", across);

            // ---------- station ambience ----------
            EventSystem.current.SetSelectedGameObject(ambience.gameObject);
            yield return null;
            yield return PressKey(Key.Enter);
            yield return WaitRealtime(0.3f);
            bool offStored = !GameSettings.Ambience && !ambience.isOn;
            Shot("SettingsAmbienceOff");
            var block = (RectTransform)ambience.transform.Find("Block");
            float offX = block.anchoredPosition.x;
            yield return Click((RectTransform)ambience.transform);
            yield return WaitRealtime(0.3f);
            if (!ambience.isOn) { fallbacks.Add("ambience switch"); ambience.isOn = true; yield return WaitRealtime(0.3f); }
            Check("ambience switch slides and is stored", offStored && GameSettings.Ambience && block.anchoredPosition.x > offX + 20f, "off x " + F(offX) + ", on x " + F(block.anchoredPosition.x));

            // ---------- quality ----------
            EventSystem.current.SetSelectedGameObject(quality.gameObject);
            yield return null;
            yield return PressKey(Key.Enter);
            yield return WaitRealtime(0.4f);
            Toggle[] rows = ListRows(quality);
            Shot("SettingsDropdown");
            bool listOpen = quality.IsExpanded && rows.Length == 3, listInside = true, ownArt = true;
            foreach (Toggle row in rows)
            {
                Rect area = ScreenRect((RectTransform)row.transform);
                listInside &= area.xMin >= 0f && area.yMin >= 0f && area.xMax <= Screen.width && area.yMax <= Screen.height;
                foreach (Image image in row.GetComponentsInChildren<Image>()) ownArt &= image.sprite == null;
            }
            Check("quality list opens with three rows on the screen", listOpen && listInside && ownArt, "rows " + rows.Length + ", inside " + listInside + ", no default sprite " + ownArt);
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(0.6f);
            Check("Esc closes the open list and keeps the settings box", !quality.IsExpanded && settingsBox.IsOpen && settingsGroup.alpha > 0.99f && Selected == quality.gameObject,
                "expanded " + quality.IsExpanded + ", box open " + settingsBox.IsOpen + ", selected " + SelectedPlace);
            yield return PressKey(Key.Enter);
            yield return WaitRealtime(0.4f);
            yield return PressKey(Key.UpArrow);
            yield return PressKey(Key.Enter);
            yield return WaitRealtime(0.5f);
            Check("quality can be chosen with the keyboard", quality.value == 1 && GameSettings.Quality == 1 && QualityName == "Medium" && Mathf.Abs(RenderScale - 0.85f) < 0.001f,
                "level " + QualityName + ", render scale " + F(RenderScale));
            yield return PickQuality(quality, 0);
            Check("quality Low lowers the picture", GameSettings.Quality == 0 && QualityName == "Low" && Mathf.Abs(RenderScale - 0.6f) < 0.001f, "level " + QualityName + ", render scale " + F(RenderScale));

            // ---------- mouse sensitivity ----------
            EventSystem.current.SetSelectedGameObject(look.gameObject);
            yield return null;
            yield return PressKey(Key.RightArrow);
            yield return PressKey(Key.RightArrow);
            yield return PressKey(Key.RightArrow);
            Check("sensitivity slider is stored", look.value == 13f && Mathf.Abs(GameSettings.MouseSensitivity - 1.3f) < 0.001f && lookText.text == "130%",
                "slider " + F(look.value) + ", stored " + F(GameSettings.MouseSensitivity) + ", label " + lookText.text);

            // ---------- full screen (the test runs in a window) ----------
            int width = Screen.width, height = Screen.height;
            bool startedFull = Screen.fullScreen;
            EventSystem.current.SetSelectedGameObject(fullscreen.gameObject);
            yield return null;
            yield return PressKey(Key.Enter);
            yield return WaitRealtime(2.5f);
            bool wentFull = Screen.fullScreen; string fullSize = Screen.width + "x" + Screen.height;
            string before = "selected " + SelectedPlace + ", switch " + fullscreen.isOn + ", focused " + Application.isFocused;
            yield return PressKey(Key.Enter);
            yield return WaitRealtime(2.5f);
            bool cameBack = !Screen.fullScreen;
            string second = before + " > switch " + fullscreen.isOn + ", stored " + GameSettings.Fullscreen + ", mode " + Screen.fullScreenMode + ", focused " + Application.isFocused;
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            yield return WaitRealtime(2f);
            Check("full screen switch works both ways", !startedFull && wentFull && cameBack, "full " + wentFull + " (" + fullSize + "), windowed again " + cameBack + ", window " + Screen.width + "x" + Screen.height + "; " + second);

            // ---------- language, applied while the box is open ----------
            TMP_Text boxTitle = null;
            foreach (LocalizedText text in settingsBox.GetComponentsInChildren<LocalizedText>(true)) if (text.Key == "settings.title") boxTitle = text.GetComponent<TMP_Text>();
            EventSystem.current.SetSelectedGameObject(language.gameObject);
            yield return null;
            yield return Click((RectTransform)language.transform);
            yield return WaitRealtime(0.4f);
            if (!language.isOn) { fallbacks.Add("language switch"); language.isOn = true; yield return WaitRealtime(0.4f); }
            string ambienceOn = ambience.transform.Find("OnText").GetComponent<TMP_Text>().text;
            Check("language switch turns the open screens to Turkish", GameSettings.Language == Language.Turkish && boxTitle != null && boxTitle.text == "Ayarlar"
                && quality.options[0].text == "Düşük" && quality.options[1].text == "Orta" && quality.options[2].text == "Yüksek" && quality.captionText.text == "Düşük"
                && ambienceOn == "Açık" && lookText.text == "%130" && Label(play) == "Oyna" && Label(settings) == "Ayarlar" && Label(quit) == "Çıkış",
                "title " + (boxTitle != null ? boxTitle.text : "none") + ", quality " + quality.captionText.text + ", sensitivity " + lookText.text + ", menu " + Label(play) + " / " + Label(settings) + " / " + Label(quit));
            yield return InTurkish("Settings");
            GameSettings.Language = Language.Turkish;
            yield return Click((RectTransform)quality.transform);
            yield return WaitRealtime(0.4f);
            yield return InTurkish("SettingsDropdown");
            GameSettings.Language = Language.Turkish;
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(0.6f);

            // ---------- closing with Esc is quicker than opening ----------
            EventSystem.current.SetSelectedGameObject(back.gameObject);
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            float pressed = Time.realtimeSinceStartup, closedAt = -1f, hideAt = -1f, shrink = 1f;
            while (Time.realtimeSinceStartup - pressed < 1f)
            {
                if (hideAt < 0f && !settingsBox.IsOpen) hideAt = Time.realtimeSinceStartup;
                if (hideAt >= 0f) shrink = Mathf.Min(shrink, settingsRect.localScale.x > 0.999f && settingsGroup.alpha < 0.01f ? shrink : settingsRect.localScale.x);
                if (hideAt >= 0f && closedAt < 0f && settingsGroup.alpha <= 0.001f) closedAt = Time.realtimeSinceStartup;
                yield return null;
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            float openTime = openEnd - openStart, closeTime = closedAt - hideAt;
            Check("Esc closes the box, faster than it opened", !settingsBox.IsOpen && menuBox.IsOpen && closedAt > 0f && closeTime < openTime * 0.8f && shrink < 0.99f && Selected == settings.gameObject,
                "open " + F(openTime) + " s, close " + F(closeTime) + " s, shrinks to " + F(shrink));

            // ---------- back button, values survive closing ----------
            yield return WaitRealtime(0.5f);
            yield return Press(settings);
            yield return WaitRealtime(0.8f);
            bool kept = settingsBox.IsOpen && quality.value == 0 && look.value == 13f && ambience.isOn && Mathf.Abs(slider.value - volumeAfterKey) < 0.001f;
            yield return Press(back);
            yield return WaitRealtime(0.7f);
            Check("back returns to the menu box", !settingsBox.IsOpen && menuBox.IsOpen && menuGroup.alpha > 0.99f && settingsGroup.alpha < 0.01f && Selected == settings.gameObject,
                "menu alpha " + F(menuGroup.alpha) + ", settings alpha " + F(settingsGroup.alpha) + ", selected " + (Selected != null ? Selected.name : "none"));
            Check("the box shows the stored values again", kept, "kept " + kept);
            GameSettings.MasterVolume = 0.8f;
            yield return WaitRealtime(0.3f);
            yield return InTurkish("MainMenu");
            GameSettings.Language = Language.Turkish;

            // ---------- play ----------
            yield return Press(play);
            float playStart = Time.realtimeSinceStartup;
            while (SceneManager.GetActiveScene().name != SceneFlow.Game && Time.realtimeSinceStartup - playStart < 10f) yield return null;
            Check("Play loads the Game scene", SceneManager.GetActiveScene().name == SceneFlow.Game, "after " + F(Time.realtimeSinceStartup - playStart) + " s");
            float gameStart = Time.realtimeSinceStartup;
            while ((Oyun.I == null || Oyun.I.sim == null || Oyun.I.sim.G.mod != OyunModu.Oynaniyor) && Time.realtimeSinceStartup - gameStart < 8f) yield return null;
            bool playing = Oyun.I != null && Oyun.I.sim != null && Oyun.I.sim.G.mod == OyunModu.Oynaniyor;
            Check("the shift starts without another prompt", playing, "after " + F(Time.realtimeSinceStartup - gameStart) + " s");
            Check("scene order", string.Join(">", scenes) == "Splash>MainMenu>Game", string.Join(">", scenes));
            if (!playing) yield break;
            if (handOver)
            {
                // The gameplay bot drives the Game scene from here; pausing would disturb its measurements.
                report.AppendLine("SKIP  in-game screens  (-otomatikTest takes over; run -flowTest alone for HUD, Pause and Game Over)");
                yield return WaitRealtime(1.5f);
                Shot("Game");
                yield return WaitRealtime(0.4f);
                yield break;
            }
            var shiftLabel = Find<BoardDrop>("ShiftPlate").transform;
            yield return WaitRealtime(0.5f);
            Check("chosen language stays in the game scene", GameSettings.Language == Language.Turkish && Shows(shiftLabel, Loc.T(Oyun.I.sim.Vd.ad)) && Loc.T(Oyun.I.sim.Vd.ad) != Loc.En(Oyun.I.sim.Vd.ad),
                "shift " + Loc.T(Oyun.I.sim.Vd.ad));
            GameSettings.Language = Language.English;
            yield return null;
            Check("chosen quality stays in the game scene", QualityName == "Low" && Mathf.Abs(RenderScale - 0.6f) < 0.001f, "level " + QualityName + ", render scale " + F(RenderScale));
            yield return WaitRealtime(1.5f);
            Shot("GameQualityLow");
            yield return null;
            yield return GameScreens();
        }

        static bool Shows(Transform board, string line)
        {
            foreach (TMP_Text text in board.GetComponentsInChildren<TMP_Text>()) if (text.text == line) return true;
            return false;
        }

        static string Label(Component button)
        {
            Transform label = button.transform.Find("Label");
            return label != null ? label.GetComponent<TMP_Text>().text : "";
        }

        /// <summary>Game HUD, Pause, in-game Settings and the three result boards.</summary>
        IEnumerator GameScreens()
        {
            Oyun game = Oyun.I; Simulasyon sim = game.sim; GameHud hud = game.hud;
            BoardDrop departureBoard = Find<BoardDrop>("DepartureBoard"), shiftPlate = Find<BoardDrop>("ShiftPlate"), abilityStand = Find<BoardDrop>("AbilityStand");
            BoardDrop pauseBoard = Find<BoardDrop>("PauseBoard"), settingsBox = Find<BoardDrop>("SettingsBox"), resultBoard = Find<BoardDrop>("ResultBoard");
            var departure = departureBoard.GetComponent<DepartureBoardView>(); var shift = shiftPlate.GetComponent<ShiftPlateView>();
            var result = resultBoard.GetComponent<ResultBoardView>(); var banner = Find<BannerSign>("Pankart");

            // ---------- Game HUD ----------
            yield return WaitRealtime(1.2f);
            Check("HUD is three boards", hud.Current == GameHud.View.Play && departureBoard.IsOpen && shiftPlate.IsOpen && abilityStand.IsOpen && !pauseBoard.IsOpen && !resultBoard.IsOpen
                && FindObjectsByType<Canvas>().Length == 1,
                "view " + hud.Current + ", boards " + departureBoard.ShowCount + "/" + shiftPlate.ShowCount + "/" + abilityStand.ShowCount);

            // Nobody pushes in this test. Money and combo are fed in by hand so their boards can be measured.
            float wait = Time.realtimeSinceStartup;
            while (sim.tren.durum != TrenDurum.Bindirme && Time.realtimeSinceStartup - wait < 25f) yield return null;
            yield return WaitRealtime(1f);
            int moneyPunches = shift.MoneyPunchCount, comboPunches = departure.ComboPunchCount;
            sim.G.para += 260;
            var player = sim.oyuncular[game.yerel];
            player.kombo = 2; player.komboT = 60f;
            yield return WaitRealtime(0.5f);
            player.kombo = 3;
            float comboMax = 0f, moneyMax = 0f, fedAt = Time.realtimeSinceStartup;
            RectTransform comboBlock = Find<RectTransform>("ComboBlock"), money = (RectTransform)shiftPlate.transform.Find("Money");
            while (Time.realtimeSinceStartup - fedAt < 0.6f)
            {
                comboMax = Mathf.Max(comboMax, Mathf.Abs(comboBlock.localScale.x - 1f)); moneyMax = Mathf.Max(moneyMax, Mathf.Abs(money.localScale.x - 1f));
                yield return null;
            }
            Check("money counts up and punches", shift.MoneyPunchCount > moneyPunches && moneyMax > 0.03f && money.GetComponent<TMP_Text>().text.StartsWith("¥"),
                "punches " + (shift.MoneyPunchCount - moneyPunches) + ", max scale offset " + F(moneyMax) + ", label " + money.GetComponent<TMP_Text>().text);
            Check("combo block punches", departure.ComboPunchCount > comboPunches && comboBlock.gameObject.activeInHierarchy && comboMax > 0.03f,
                "punches " + (departure.ComboPunchCount - comboPunches) + ", max scale offset " + F(comboMax));

            // The design frame shows the board with 7,6 s to departure.
            wait = Time.realtimeSinceStartup;
            while (sim.tren.durum == TrenDurum.Bindirme && sim.tren.kalkisSayaci > 7.6f && Time.realtimeSinceStartup - wait < 30f) { player.komboT = 60f; yield return null; }
            Shot("GameHUD");
            Audit("GameHUD");
            yield return null;
            yield return InTurkish("GameHUD");

            // Last seconds, doors closing, late train: timer pulse, banner drop, red delay bar.
            int pulses = departure.PulseCount, banners = banner.ShowCount, slides = departure.DelaySlideCount;
            bool warningShot = false; RectTransform delayBar = (RectTransform)departureBoard.transform.Find("DelayBar");
            wait = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - wait < 45f && sim.G.mod == OyunModu.Oynaniyor)
            {
                player.komboT = 0f;
                if (!warningShot && delayBar.gameObject.activeInHierarchy && banner.IsShowing && departure.DelaySlideCount > slides) { yield return WaitRealtime(0.35f); warningShot = true; Shot("GameHUDWarning"); }
                if (warningShot && departure.PulseCount > pulses) break;
                if (sim.tren.durum == TrenDurum.Kalkiyor || sim.tren.durum == TrenDurum.Uzakta) break;
                yield return null;
            }
            if (!warningShot) Shot("GameHUDWarning");
            if (sim.G.mod == OyunModu.Oynaniyor) yield return InTurkish("GameHUDWarning");
            Check("timer pulses in the last seconds", departure.PulseCount > pulses, "pulses " + (departure.PulseCount - pulses));
            Check("banner drops on an event", banner.ShowCount > banners, "banners " + (banner.ShowCount - banners));
            Check("red delay bar slides in when the train is late", departure.DelaySlideCount > slides && warningShot, "slides " + (departure.DelaySlideCount - slides));

            // ---------- Pause ----------
            var pauseRect = (RectTransform)pauseBoard.transform; float pauseRest = pauseRect.anchoredPosition.y;
            var pauseRowPunch = Find<ButtonPunch>("PauseRow"); int rowPunches = pauseRowPunch.PunchCount;
            MoveMouse(new Vector2(4f, 4f), false);   // away from the boards: a button under the pointer would take the selection
            yield return null;
            yield return PressKey(Key.Escape);
            float pausedAt = Time.realtimeSinceStartup, pauseFrom = 0f; double simTime = sim.G.zaman;
            while (Time.realtimeSinceStartup - pausedAt < 0.9f)
            {
                if (pauseBoard.GetComponent<CanvasGroup>().alpha > 0.01f) pauseFrom = Mathf.Max(pauseFrom, pauseRect.anchoredPosition.y - pauseRest);
                yield return null;
            }
            Shot("Pause");
            Audit("Pause");
            var resume = Find<Button>("BtnResume"); var pauseSettings = (Button)null; var pauseMenu = (Button)null;
            foreach (Button b in pauseBoard.GetComponentsInChildren<Button>(true)) { if (b.name == "BtnSettings") pauseSettings = b; if (b.name == "BtnMainMenu") pauseMenu = b; }
            Check("Esc pauses the game", game.duraklat && Time.timeScale == 0f && hud.Current == GameHud.View.Pause && Math.Abs(sim.G.zaman - simTime) < 0.001 && pauseRowPunch.PunchCount == rowPunches + 1,
                "timeScale " + F(Time.timeScale) + ", view " + hud.Current + ", pause row punches " + (pauseRowPunch.PunchCount - rowPunches));
            Check("pause board drops while time stands still", pauseBoard.IsOpen && !departureBoard.IsOpen && !abilityStand.IsOpen && shiftPlate.IsOpen && pauseFrom > 20f
                && Mathf.Abs(pauseRect.anchoredPosition.y - pauseRest) < 0.5f, "from +" + F(pauseFrom) + " px at timeScale " + F(Time.timeScale));
            Check("pause has the three buttons", Label(resume) == "Resume" && Label(pauseSettings) == "Settings" && Label(pauseMenu) == "Main menu" && Selected == resume.gameObject,
                Label(resume) + " / " + Label(pauseSettings) + " / " + Label(pauseMenu) + ", selected " + (Selected != null ? Selected.name : "none"));
            yield return InTurkish("Pause");

            // ---------- Settings inside the game ----------
            var pausePunch = pauseSettings.GetComponent<ButtonPunch>();
            yield return Press(pauseSettings);
            float pressedAt = Time.realtimeSinceStartup, pausePunchMax = 0f;
            while (Time.realtimeSinceStartup - pressedAt < 0.8f) { pausePunchMax = Mathf.Max(pausePunchMax, Mathf.Abs(pauseSettings.transform.localScale.x - 1f)); yield return null; }
            Shot("PauseSettings");
            Check("buttons punch while paused", pausePunch.PunchCount == 1 && pausePunchMax > 0.03f && Time.timeScale == 0f, "punches " + pausePunch.PunchCount + ", max scale offset " + F(pausePunchMax));
            Check("settings box replaces the pause board", hud.Current == GameHud.View.Settings && settingsBox.IsOpen && !pauseBoard.IsOpen, "view " + hud.Current);
            Audit("PauseSettings");
            var panel = settingsBox.transform;
            CheckFits("settings box fits the screen while paused", (RectTransform)panel, null);
            Slider slider = panel.Find("VolumeCell/ValueSlider").GetComponent<Slider>();
            Slider look = panel.Find("SensitivityCell/ValueSlider").GetComponent<Slider>();
            Toggle ambience = panel.Find("AmbienceCell/Switch").GetComponent<Toggle>();
            TMP_Dropdown quality = panel.Find("QualityCell/QualityList").GetComponent<TMP_Dropdown>();
            Check("in-game settings show the stored values", quality.value == 0 && look.value == 13f && ambience.isOn && Selected == slider.gameObject,
                "quality " + quality.value + ", sensitivity " + F(look.value) + ", selected " + SelectedPlace);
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

            Toggle language = panel.Find("LanguageCell/Switch").GetComponent<Toggle>();
            yield return Click((RectTransform)language.transform);
            yield return WaitRealtime(0.4f);
            if (!language.isOn) { fallbacks.Add("language switch in game"); language.isOn = true; yield return WaitRealtime(0.4f); }
            bool pausedTurkish = GameSettings.Language == Language.Turkish && Label(resume) == "Devam et" && Label(pauseMenu) == "Ana menü" && Shows(shiftPlate.transform, Loc.T(sim.Vd.ad));
            yield return InTurkish("PauseSettings");
            GameSettings.Language = Language.Turkish;
            yield return Click((RectTransform)language.transform);
            yield return WaitRealtime(0.4f);
            if (language.isOn) { fallbacks.Add("language switch back"); language.isOn = false; yield return WaitRealtime(0.4f); }
            Check("language changes inside the game, both ways", pausedTurkish && GameSettings.Language == Language.English && Label(resume) == "Resume" && Shows(shiftPlate.transform, Loc.En(sim.Vd.ad)),
                "Turkish " + pausedTurkish + ", back " + Label(resume));

            yield return PickQuality(quality, 2);
            Check("quality changes inside the game", QualityName == "High" && Mathf.Abs(RenderScale - 1f) < 0.001f, "level " + QualityName + ", render scale " + F(RenderScale));
            yield return Click((RectTransform)quality.transform);
            yield return WaitRealtime(0.4f);
            Shot("PauseSettingsDropdown");
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(0.6f);
            Check("Esc closes the list first while paused", !quality.IsExpanded && hud.Current == GameHud.View.Settings && settingsBox.IsOpen, "view " + hud.Current);
            MoveMouse(new Vector2(4f, 4f), false);
            yield return null;
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(0.7f);
            Check("Esc closes the settings box, not the pause", hud.Current == GameHud.View.Pause && game.duraklat && pauseBoard.IsOpen && !settingsBox.IsOpen && Selected == pauseSettings.gameObject,
                "view " + hud.Current + ", selected " + (Selected != null ? Selected.name : "none"));

            // ---------- resume, with the keyboard ----------
            yield return PressKey(Key.UpArrow);
            yield return WaitRealtime(0.1f);
            bool resumeSelected = Selected == resume.gameObject;
            yield return PressKey(Key.Enter);
            yield return WaitRealtime(0.8f);
            Check("arrow up and Enter work while paused", resumeSelected, "selected before Enter: " + (resumeSelected ? resume.name : "other"));
            Check("Resume resumes the shift", !game.duraklat && Time.timeScale > 0f && hud.Current == GameHud.View.Play && departureBoard.IsOpen && abilityStand.IsOpen && !pauseBoard.IsOpen && sim.G.zaman > simTime,
                "timeScale " + F(Time.timeScale) + ", view " + hud.Current);

            // ---------- mouse sensitivity moves the view ----------
            yield return Look(game.girdi, 2f);
            float fast = looked;
            yield return Look(game.girdi, 0.5f);
            float slow = looked;
            GameSettings.MouseSensitivity = 1f;
            Check("mouse sensitivity changes the look speed", Cursor.lockState == CursorLockMode.Locked && slow > 0.01f && Mathf.Abs(fast / slow - 4f) < 0.2f,
                "100 px turns " + F(fast) + " rad at 200%, " + F(slow) + " rad at 50%");

            // ---------- Game Over: lost ----------
            // The quickest honest way to lose: safety runs out, the simulation ends the level by its own rule.
            MoveMouse(new Vector2(4f, 4f), false);
            sim.G.guvenlik = -5;
            float lostAt = Time.realtimeSinceStartup;
            while (sim.G.mod != OyunModu.Sonuc && Time.realtimeSinceStartup - lostAt < 3f) yield return null;
            int reveals = result.RevealCount; bool sawRevealing = false; float resultStart = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - resultStart < 4f) { if (result.IsRevealing) sawRevealing = true; else if (sawRevealing) break; yield return null; }
            yield return WaitRealtime(0.5f);
            Shot("GameOverLose");
            Audit("GameOverLose");
            Button retry = null, loseMenu = null, next = null, winRetry = null, winMenu = null;
            foreach (Button b in resultBoard.GetComponentsInChildren<Button>(true))
            {
                bool inNext = b.transform.parent.name == "NextActions";
                if (b.name == "BtnNext") next = b;
                else if (b.name == "BtnRetry") { if (inNext) winRetry = b; else retry = b; }
                else if (b.name == "BtnMainMenu") { if (inNext) winMenu = b; else loseMenu = b; }
            }
            string header = resultBoard.transform.Find("Header/Result").GetComponent<TMP_Text>().text;
            Check("lost level shows the result board", hud.Current == GameHud.View.Result && resultBoard.IsOpen && !departureBoard.IsOpen && header == "Level failed"
                && retry.gameObject.activeInHierarchy && loseMenu.gameObject.activeInHierarchy && !next.gameObject.activeInHierarchy && Label(retry) == "Retry" && Label(loseMenu) == "Main menu",
                header + ": " + Label(retry) + " / " + Label(loseMenu) + ", reason " + resultBoard.transform.Find("Reason").GetComponent<TMP_Text>().text);
            Check("result rows open one after another", result.RevealCount == reveals + 1 && sawRevealing && !result.IsRevealing && Selected == retry.gameObject,
                "reveals " + (result.RevealCount - reveals) + ", selected " + (Selected != null ? Selected.name : "none"));

            yield return InTurkish("GameOverLose", () => { result.Show(sim); result.Finish(); });

            // ---------- Retry, then a won level ----------
            yield return Press(retry);
            yield return WaitRealtime(1.0f);
            Check("Retry restarts the level", sim.G.mod == OyunModu.Oynaniyor && sim.G.seviye == 0 && sim.G.para == 0 && hud.Current == GameHud.View.Play && departureBoard.IsOpen,
                "mode " + sim.G.mod + ", view " + hud.Current);

            // Break between two shifts and a won level cannot be played out by a test that does not push.
            // The end-of-shift and end-of-level rules of the simulation are called directly; the numbers on these two boards are test data.
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Simulasyon).GetMethod("VardiyaBitti", flags).Invoke(sim, null);
            yield return WaitRealtime(2.6f);
            Shot("ShiftBreak");
            Audit("ShiftBreak");
            Check("break between shifts uses the same board", sim.G.mod == OyunModu.Ara && hud.Current == GameHud.View.Result && Label(retry) == "Continue"
                && resultBoard.transform.Find("Header/Result").GetComponent<TMP_Text>().text == "Shift over", resultBoard.transform.Find("Header/Result").GetComponent<TMP_Text>().text + ": " + Label(retry));
            yield return InTurkish("ShiftBreak", () => { result.Show(sim); result.Finish(); });
            yield return WaitRealtime(0.3f);
            yield return Press(retry);
            yield return WaitRealtime(1.0f);
            Check("Continue starts the next shift", sim.G.mod == OyunModu.Oynaniyor && sim.G.vardiya == 1 && hud.Current == GameHud.View.Play, "shift " + sim.G.vardiya + ", view " + hud.Current);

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
            yield return WaitRealtime(2.8f);
            Shot("GameOverWin");
            Audit("GameOverWin");
            header = resultBoard.transform.Find("Header/Result").GetComponent<TMP_Text>().text;
            Check("won level offers the next one", !sim.G.basarisiz && header == "Level complete" && next.gameObject.activeInHierarchy && winRetry.gameObject.activeInHierarchy && winMenu.gameObject.activeInHierarchy
                && !retry.gameObject.activeInHierarchy && Label(next) == "Next level" && Label(winRetry) == "Retry" && Label(winMenu) == "Main menu" && Selected == next.gameObject,
                header + ": " + Label(next) + " / " + Label(winRetry) + " / " + Label(winMenu) + ", money " + resultBoard.transform.Find("Money").GetComponent<TMP_Text>().text);
            yield return InTurkish("GameOverWin", () => { result.Show(sim); result.Finish(); });
            yield return WaitRealtime(0.3f);
            yield return Press(next);
            yield return WaitRealtime(1.0f);
            Check("Next level starts level 2", sim.G.mod == OyunModu.Oynaniyor && sim.G.seviye == 1 && hud.Current == GameHud.View.Play, "level " + (sim.G.seviye + 1) + ", view " + hud.Current);

            // ---------- the longest values the boards can get ----------
            yield return WaitRealtime(1.0f);
            wait = Time.realtimeSinceStartup;
            while (sim.tren.durum != TrenDurum.Bindirme && Time.realtimeSinceStartup - wait < 25f) yield return null;
            player = sim.oyuncular[game.yerel];
            sim.G.para = 98500; player.kombo = 12; player.komboT = 60f;
            sim.G.ist.binen = 135; sim.G.ist.itilen = 128; sim.G.ist.durdurulanKosucu = 112; sim.G.ist.kusursuzItis = 104; sim.G.ist.azamiGecikme = 12.4f;
            yield return WaitRealtime(1.0f);
            Shot("StressHUD");
            Audit("StressHUD");
            yield return null;
            yield return InTurkish("StressHUD");
            yield return BannerSweep(banner, (RectTransform)departureBoard.transform, (RectTransform)shiftPlate.transform);
            sim.tren.gecikme = 12.4f;
            yield return WaitRealtime(0.6f);
            Shot("StressHUDDelay");
            Audit("StressHUDDelay");
            yield return null;
            yield return InTurkish("StressHUDDelay");
            sim.G.ist.azamiKombo = 12; sim.G.ist.tekme = 112;
            typeof(Simulasyon).GetMethod("SeviyeBitir", flags).Invoke(sim, new object[] { false, "" });
            yield return WaitRealtime(2.8f);
            Shot("StressResult");
            Audit("StressResult");
            yield return InTurkish("StressResult", () => { result.Show(sim); result.Finish(); });
            yield return WaitRealtime(0.3f);
            yield return Press(winRetry.gameObject.activeInHierarchy ? winRetry : retry);
            yield return WaitRealtime(1.0f);

            // ---------- back to the main menu from Pause ----------
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(0.8f);
            yield return Press(pauseMenu);
            float leaveStart = Time.realtimeSinceStartup;
            while (SceneManager.GetActiveScene().name != SceneFlow.MainMenu && Time.realtimeSinceStartup - leaveStart < 8f) yield return null;
            yield return WaitRealtime(1.2f);
            Check("Main menu returns to the main menu", SceneManager.GetActiveScene().name == SceneFlow.MainMenu && Time.timeScale == 1f && Cursor.lockState == CursorLockMode.None,
                "scene " + SceneManager.GetActiveScene().name + ", timeScale " + F(Time.timeScale));

            var menu = Find<MainMenuController>("MenuController");
            var settings = Find<Button>("BtnSettings");
            yield return Press(settings);
            yield return WaitRealtime(0.8f);
            Transform box = Find<BoardDrop>("SettingsBox").transform;
            int shownQuality = box.Find("QualityCell/QualityList").GetComponent<TMP_Dropdown>().value;
            Check("settings are still there back in the menu", menu.IsIntroComplete && shownQuality == 2 && QualityName == "High", "quality " + QualityName);
        }
    }
}
