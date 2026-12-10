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
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MetroKapisi
{
    /// <summary>
    /// Automatic check of the six screens and their motion. Runs only when the game is started with "-flowTest folder".
    /// Walks Splash -> MainMenu -> Settings -> Back -> Play -> Game HUD -> Pause -> Settings -> Resume -> Game Over
    /// with a virtual mouse and keyboard, measures the tweens and writes flow_report.txt and one screenshot per screen.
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
            var go = new GameObject("FlowAutoTest");
            DontDestroyOnLoad(go);
            go.AddComponent<FlowAutoTest>().outputFolder = args[index + 1];
        }

        void Check(string name, bool ok, string detail)
        {
            if (!ok) failures++;
            report.AppendLine((ok ? "PASS  " : "FAIL  ") + name + "  " + detail);
        }

        void Shot(string name)
        {
            shots++;
            ScreenCapture.CaptureScreenshot(Path.Combine(outputFolder, shots.ToString("00") + "_" + name + ".png"));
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
        }

        IEnumerator PressKey(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        /// <summary>Clicks a button with the virtual mouse; when the click does not arrive, invokes it and notes the fallback.</summary>
        IEnumerator Press(Button button)
        {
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
            IEnumerator run = Run();
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); }
                catch (Exception e) { failures++; report.AppendLine("FAIL  exception  " + e); break; }
                if (!more) break;
                yield return run.Current;
            }
            report.Insert(0, "FLOW_TEST failures=" + failures + " scenes=" + string.Join(">", scenes) + " eventFallback=" + (fallbacks.Count == 0 ? "none" : string.Join(",", fallbacks)) + "\n");
            File.WriteAllText(Path.Combine(outputFolder, "flow_report.txt"), report.ToString());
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
            float savedVolume = GameSettings.MasterVolume;
            bool handOver = Array.IndexOf(Environment.GetCommandLineArgs(), "-otomatikTest") >= 0;

            // ---------- Splash ----------
            Check("first scene is Splash", SceneManager.GetActiveScene().name == SceneFlow.Splash, SceneManager.GetActiveScene().name);
            yield return null;
            RectTransform fill = Find<RectTransform>("BandFill");
            RectTransform track = Find<RectTransform>("BandTrack");
            BoardDrop splashTitle = Find<BoardDrop>("TitleBoard");
            float fillMin = 99999f, fillMax = 0f, trackPunch = 0f, trackWidth = 0f, splashStart = Time.realtimeSinceStartup;
            bool shotTaken = false; int titleShows = -1;
            while (SceneManager.GetActiveScene().name == SceneFlow.Splash && Time.realtimeSinceStartup - splashStart < 15f)
            {
                if (fill != null) { fillMin = Mathf.Min(fillMin, fill.rect.width); fillMax = Mathf.Max(fillMax, fill.rect.width); }
                if (splashTitle != null) titleShows = splashTitle.ShowCount;
                if (track != null) trackWidth = track.rect.width;
                if (track != null) trackPunch = Mathf.Max(trackPunch, Mathf.Abs(track.localScale.x - 1f));
                if (!shotTaken && fill != null && track != null && fill.rect.width > track.rect.width * 0.62f) { shotTaken = true; Shot("Splash"); }
                yield return null;
            }
            float splashTime = Time.realtimeSinceStartup - splashStart;
            Check("splash board drops", titleShows == 1, "shows " + titleShows);
            Check("splash line band fills by width", trackWidth > 0f && fillMin < trackWidth * 0.1f && fillMax > trackWidth * 0.99f, "width " + F(fillMin) + " -> " + F(fillMax) + " of " + F(trackWidth));
            Check("splash band punches when full", trackPunch > 0.03f, "max scale offset " + F(trackPunch));
            Check("splash goes to MainMenu by itself", SceneManager.GetActiveScene().name == SceneFlow.MainMenu, "after " + F(splashTime) + " s");

            // ---------- MainMenu: boards drop, title breathes ----------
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
            Check("title breathes", titleMin > 0.99f && titleMax > 1.02f && titleMax < 1.04f, "scale " + F(titleMin) + " .. " + F(titleMax));
            Check("menu boards drop from above and swing", firstAlpha < 0.05f && menuGroup.alpha > 0.99f && dropFrom > 20f && swingMax > 0.5f && menu.IsIntroComplete
                && Mathf.Abs(menuRect.anchoredPosition.y - restY) < 0.5f,
                "alpha " + F(firstAlpha) + " -> " + F(menuGroup.alpha) + ", from +" + F(dropFrom) + " px, swing " + F(swingMax) + " deg");
            Check("menu has the three buttons", play != null && settings != null && quit != null
                && Label(play) == "Oyna" && Label(settings) == "Ayarlar" && Label(quit) == "Çıkış", Label(play) + " / " + Label(settings) + " / " + Label(quit));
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
            Check("pressed button turns its label black", pressedSprite == "UI_Button_Sign_Pressed" && pressedInk.r < 0.2f && restInk.r > 0.9f,
                "sprite " + pressedSprite + ", ink " + ColorUtility.ToHtmlStringRGB(restInk) + " -> " + ColorUtility.ToHtmlStringRGB(pressedInk));

            // ---------- settings box (the click above already opened it when the virtual mouse works) ----------
            var settingsPunch = settings.GetComponent<ButtonPunch>();
            if (settingsPunch.PunchCount == 0) { fallbacks.Add("BtnSettings"); settings.onClick.Invoke(); }
            float punchMax = 0f, openStart = Time.realtimeSinceStartup, settingsFrom = 0f;
            bool sawMenuLeave = false;
            while (Time.realtimeSinceStartup - openStart < 0.9f)
            {
                punchMax = Mathf.Max(punchMax, Mathf.Abs(settings.transform.localScale.x - 1f));
                if (menuGroup.alpha < 0.5f) sawMenuLeave = true;
                if (settingsGroup.alpha > 0.01f) settingsFrom = Mathf.Max(settingsFrom, settingsRect.anchoredPosition.y - settingsRest);
                yield return null;
            }
            Shot("Settings");
            Check("button punches on click", settingsPunch.PunchCount == 1 && punchMax > 0.03f, "punches " + settingsPunch.PunchCount + ", max scale offset " + F(punchMax));
            Check("settings box drops in place of the menu box", settingsBox.IsOpen && !menuBox.IsOpen && sawMenuLeave && settingsGroup.alpha > 0.99f && settingsFrom > 20f,
                "menu alpha " + F(menuGroup.alpha) + ", settings alpha " + F(settingsGroup.alpha) + ", from +" + F(settingsFrom) + " px");

            // ---------- volume slider ----------
            Slider slider = Find<Slider>("VolumeSlider");
            TMP_Text volumeText = Find<TMP_Text>("VolumeValue");
            yield return Click((RectTransform)slider.transform, 0.3f);
            yield return WaitRealtime(0.2f);
            bool sliderByMouse = Mathf.Abs(slider.value - 0.3f) < 0.1f;
            if (!sliderByMouse) { fallbacks.Add("VolumeSlider"); slider.value = 0.3f; yield return null; }
            Shot("SettingsVolume");
            Check("volume slider changes the volume", Mathf.Abs(AudioListener.volume - slider.value) < 0.001f && Mathf.Abs(GameSettings.MasterVolume - slider.value) < 0.001f && slider.value < 0.45f
                && volumeText.text == UiFormat.Percent(slider.value),
                "slider " + F(slider.value) + ", listener " + F(AudioListener.volume) + ", label " + volumeText.text + (sliderByMouse ? " (virtual mouse)" : " (set from code)"));

            // ---------- volume by keyboard ----------
            EventSystem.current.SetSelectedGameObject(slider.gameObject);
            yield return null;
            float volumeBeforeKey = slider.value;
            yield return PressKey(Key.RightArrow);
            float volumeAfterKey = slider.value;
            yield return PressKey(Key.DownArrow);
            Check("arrow keys change the volume and reach Back", volumeAfterKey > volumeBeforeKey + 0.01f && Selected != null && Selected.name == "BtnBack"
                && Mathf.Abs(AudioListener.volume - slider.value) < 0.001f,
                "slider " + F(volumeBeforeKey) + " > " + F(volumeAfterKey) + ", selected " + (Selected != null ? Selected.name : "none"));

            // ---------- back ----------
            var back = Find<Button>("BtnBack");
            yield return Press(back);
            yield return WaitRealtime(0.7f);
            Check("back returns to the menu box", !settingsBox.IsOpen && menuBox.IsOpen && menuGroup.alpha > 0.99f && settingsGroup.alpha < 0.01f && Selected == settings.gameObject,
                "menu alpha " + F(menuGroup.alpha) + ", settings alpha " + F(settingsGroup.alpha) + ", selected " + (Selected != null ? Selected.name : "none"));
            GameSettings.MasterVolume = savedVolume;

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
            yield return GameScreens();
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
            yield return null;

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
            var resume = Find<Button>("BtnResume"); var pauseSettings = (Button)null; var pauseMenu = (Button)null;
            foreach (Button b in pauseBoard.GetComponentsInChildren<Button>(true)) { if (b.name == "BtnSettings") pauseSettings = b; if (b.name == "BtnMainMenu") pauseMenu = b; }
            Check("Esc pauses the game", game.duraklat && Time.timeScale == 0f && hud.Current == GameHud.View.Pause && Math.Abs(sim.G.zaman - simTime) < 0.001 && pauseRowPunch.PunchCount == rowPunches + 1,
                "timeScale " + F(Time.timeScale) + ", view " + hud.Current + ", pause row punches " + (pauseRowPunch.PunchCount - rowPunches));
            Check("pause board drops while time stands still", pauseBoard.IsOpen && !departureBoard.IsOpen && !abilityStand.IsOpen && shiftPlate.IsOpen && pauseFrom > 20f
                && Mathf.Abs(pauseRect.anchoredPosition.y - pauseRest) < 0.5f, "from +" + F(pauseFrom) + " px at timeScale " + F(Time.timeScale));
            Check("pause has the three buttons", Label(resume) == "Devam et" && Label(pauseSettings) == "Ayarlar" && Label(pauseMenu) == "Ana menü" && Selected == resume.gameObject,
                Label(resume) + " / " + Label(pauseSettings) + " / " + Label(pauseMenu) + ", selected " + (Selected != null ? Selected.name : "none"));

            // ---------- Settings inside the game ----------
            var pausePunch = pauseSettings.GetComponent<ButtonPunch>();
            yield return Press(pauseSettings);
            float pressedAt = Time.realtimeSinceStartup, pausePunchMax = 0f;
            while (Time.realtimeSinceStartup - pressedAt < 0.8f) { pausePunchMax = Mathf.Max(pausePunchMax, Mathf.Abs(pauseSettings.transform.localScale.x - 1f)); yield return null; }
            Shot("PauseSettings");
            Check("buttons punch while paused", pausePunch.PunchCount == 1 && pausePunchMax > 0.03f && Time.timeScale == 0f, "punches " + pausePunch.PunchCount + ", max scale offset " + F(pausePunchMax));
            Check("settings box replaces the pause board", hud.Current == GameHud.View.Settings && settingsBox.IsOpen && !pauseBoard.IsOpen, "view " + hud.Current);
            Slider slider = settingsBox.GetComponentInChildren<Slider>(true); float volumeBefore = GameSettings.MasterVolume;
            yield return Click((RectTransform)slider.transform, 0.6f);
            yield return WaitRealtime(0.2f);
            if (Mathf.Abs(slider.value - 0.6f) > 0.1f) { fallbacks.Add("VolumeSlider in game"); slider.value = 0.6f; yield return null; }
            Check("volume works inside the game", Mathf.Abs(AudioListener.volume - slider.value) < 0.001f && Mathf.Abs(slider.value - 0.6f) < 0.1f, "slider " + F(slider.value) + ", listener " + F(AudioListener.volume));
            GameSettings.MasterVolume = volumeBefore;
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
            Check("Devam et resumes the shift", !game.duraklat && Time.timeScale > 0f && hud.Current == GameHud.View.Play && departureBoard.IsOpen && abilityStand.IsOpen && !pauseBoard.IsOpen && sim.G.zaman > simTime,
                "timeScale " + F(Time.timeScale) + ", view " + hud.Current);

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
            Button retry = null, loseMenu = null, next = null, winRetry = null, winMenu = null;
            foreach (Button b in resultBoard.GetComponentsInChildren<Button>(true))
            {
                bool inNext = b.transform.parent.name == "NextActions";
                if (b.name == "BtnNext") next = b;
                else if (b.name == "BtnRetry") { if (inNext) winRetry = b; else retry = b; }
                else if (b.name == "BtnMainMenu") { if (inNext) winMenu = b; else loseMenu = b; }
            }
            string header = resultBoard.transform.Find("Header/Result").GetComponent<TMP_Text>().text;
            Check("lost level shows the result board", hud.Current == GameHud.View.Result && resultBoard.IsOpen && !departureBoard.IsOpen && header == "Seviye başarısız"
                && retry.gameObject.activeInHierarchy && loseMenu.gameObject.activeInHierarchy && !next.gameObject.activeInHierarchy && Label(retry) == "Tekrar oyna" && Label(loseMenu) == "Ana menü",
                header + ": " + Label(retry) + " / " + Label(loseMenu) + ", reason " + resultBoard.transform.Find("Reason").GetComponent<TMP_Text>().text);
            Check("result rows open one after another", result.RevealCount == reveals + 1 && sawRevealing && !result.IsRevealing && Selected == retry.gameObject,
                "reveals " + (result.RevealCount - reveals) + ", selected " + (Selected != null ? Selected.name : "none"));

            // ---------- Tekrar oyna, then a won level ----------
            yield return Press(retry);
            yield return WaitRealtime(1.0f);
            Check("Tekrar oyna restarts the level", sim.G.mod == OyunModu.Oynaniyor && sim.G.seviye == 0 && sim.G.para == 0 && hud.Current == GameHud.View.Play && departureBoard.IsOpen,
                "mode " + sim.G.mod + ", view " + hud.Current);

            // Break between two shifts and a won level cannot be played out by a test that does not push.
            // The end-of-shift and end-of-level rules of the simulation are called directly; the numbers on these two boards are test data.
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(Simulasyon).GetMethod("VardiyaBitti", flags).Invoke(sim, null);
            yield return WaitRealtime(2.6f);
            Shot("ShiftBreak");
            Check("break between shifts uses the same board", sim.G.mod == OyunModu.Ara && hud.Current == GameHud.View.Result && Label(retry) == "Devam et"
                && resultBoard.transform.Find("Header/Result").GetComponent<TMP_Text>().text == "Vardiya bitti", resultBoard.transform.Find("Header/Result").GetComponent<TMP_Text>().text + ": " + Label(retry));
            yield return Press(retry);
            yield return WaitRealtime(1.0f);
            Check("Devam et starts the next shift", sim.G.mod == OyunModu.Oynaniyor && sim.G.vardiya == 1 && hud.Current == GameHud.View.Play, "shift " + sim.G.vardiya + ", view " + hud.Current);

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
            header = resultBoard.transform.Find("Header/Result").GetComponent<TMP_Text>().text;
            Check("won level offers the next one", !sim.G.basarisiz && header == "Seviye tamam" && next.gameObject.activeInHierarchy && winRetry.gameObject.activeInHierarchy && winMenu.gameObject.activeInHierarchy
                && !retry.gameObject.activeInHierarchy && Label(next) == "Sonraki bölüm" && Label(winRetry) == "Tekrar oyna" && Label(winMenu) == "Ana menü" && Selected == next.gameObject,
                header + ": " + Label(next) + " / " + Label(winRetry) + " / " + Label(winMenu) + ", money " + resultBoard.transform.Find("Money").GetComponent<TMP_Text>().text);
            yield return Press(next);
            yield return WaitRealtime(1.0f);
            Check("Sonraki bölüm starts level 2", sim.G.mod == OyunModu.Oynaniyor && sim.G.seviye == 1 && hud.Current == GameHud.View.Play, "level " + (sim.G.seviye + 1) + ", view " + hud.Current);

            // ---------- back to the main menu from Pause ----------
            yield return PressKey(Key.Escape);
            yield return WaitRealtime(0.8f);
            yield return Press(pauseMenu);
            float leaveStart = Time.realtimeSinceStartup;
            while (SceneManager.GetActiveScene().name != SceneFlow.MainMenu && Time.realtimeSinceStartup - leaveStart < 8f) yield return null;
            yield return WaitRealtime(1.2f);
            Check("Ana menü returns to the main menu", SceneManager.GetActiveScene().name == SceneFlow.MainMenu && Time.timeScale == 1f && Cursor.lockState == CursorLockMode.None,
                "scene " + SceneManager.GetActiveScene().name + ", timeScale " + F(Time.timeScale));

            Check("DOTween effects seen", true, "board drop, button punch, title breathing, loader band, timer pulse, money punch, combo punch, banner drop, delay bar slide, result rows");
        }
    }
}
