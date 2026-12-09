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
    /// Automatic check of the screen flow and menu juice. Runs only when the game is started with "-flowTest folder".
    /// Walks Splash -> MainMenu -> Settings -> Back -> Play -> Game with a virtual mouse, measures the tweens and writes flow_report.txt.
    /// </summary>
    public class FlowAutoTest : MonoBehaviour
    {
        string outputFolder;
        Mouse mouse;
        readonly StringBuilder report = new StringBuilder();
        readonly List<string> scenes = new List<string>();
        int failures, shots;
        bool usedEventFallback;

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
            foreach (T item in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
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
            report.Insert(0, "FLOW_TEST failures=" + failures + " scenes=" + string.Join(">", scenes) + " eventFallback=" + usedEventFallback + "\n");
            File.WriteAllText(Path.Combine(outputFolder, "flow_report.txt"), report.ToString());
            InputSystem.RemoveDevice(mouse);
            // With "-otomatikTest" the gameplay bot takes over from here and closes the game itself.
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-otomatikTest") >= 0) { Destroy(gameObject); yield break; }
            yield return WaitRealtime(0.5f);
            Application.Quit();
        }

        IEnumerator Run()
        {
            float savedVolume = GameSettings.MasterVolume;

            // ---------- Splash ----------
            Check("first scene is Splash", SceneManager.GetActiveScene().name == SceneFlow.Splash, SceneManager.GetActiveScene().name);
            yield return null;
            Image fill = Find<Image>("LoadingBarFill");
            RectTransform bar = Find<RectTransform>("LoadingBar");
            float fillMin = 1f, fillMax = 0f, barPunch = 0f, splashStart = Time.realtimeSinceStartup;
            bool shotTaken = false;
            while (SceneManager.GetActiveScene().name == SceneFlow.Splash && Time.realtimeSinceStartup - splashStart < 15f)
            {
                if (fill != null) { fillMin = Mathf.Min(fillMin, fill.fillAmount); fillMax = Mathf.Max(fillMax, fill.fillAmount); }
                if (bar != null) barPunch = Mathf.Max(barPunch, Mathf.Abs(bar.localScale.x - 1f));
                if (!shotTaken && fill != null && fill.fillAmount > 0.55f) { shotTaken = true; Shot("Splash"); }
                yield return null;
            }
            float splashTime = Time.realtimeSinceStartup - splashStart;
            Check("splash bar fills", fillMin < 0.05f && fillMax > 0.99f, "fill " + F(fillMin) + " -> " + F(fillMax));
            Check("splash bar punches when full", barPunch > 0.03f, "max scale offset " + F(barPunch));
            Check("splash goes to MainMenu by itself", SceneManager.GetActiveScene().name == SceneFlow.MainMenu, "after " + F(splashTime) + " s");

            // ---------- MainMenu: intro + title ----------
            yield return null;
            RectTransform title = Find<RectTransform>("TitleGroup");
            var buttons = new[] { Find<RectTransform>("PlayButton"), Find<RectTransform>("SettingsButton"), Find<RectTransform>("QuitButton") };
            var intro = Find<MenuIntroSequence>("MenuController");
            float[] appear = { -1f, -1f, -1f };
            float titleMin = 9f, titleMax = 0f, menuStart = Time.realtimeSinceStartup, firstAlpha = buttons[2].GetComponent<CanvasGroup>().alpha;
            bool introShot = false;
            while (Time.realtimeSinceStartup - menuStart < 3.6f)
            {
                float t = Time.realtimeSinceStartup - menuStart;
                titleMin = Mathf.Min(titleMin, title.localScale.x); titleMax = Mathf.Max(titleMax, title.localScale.x);
                for (int i = 0; i < 3; i++) if (appear[i] < 0f && buttons[i].GetComponent<CanvasGroup>().alpha > 0.5f) appear[i] = t;
                if (!introShot && appear[0] >= 0f && appear[2] < 0f) { introShot = true; Shot("MainMenuIntro"); }
                yield return null;
            }
            Shot("MainMenu");
            Check("title breathes", titleMax - titleMin > 0.03f, "scale " + F(titleMin) + " .. " + F(titleMax));
            Check("buttons enter one after another", firstAlpha < 0.05f && appear[0] >= 0f && appear[0] < appear[1] && appear[1] < appear[2] && intro.IsComplete,
                "visible at " + F(appear[0]) + " / " + F(appear[1]) + " / " + F(appear[2]) + " s");

            // ---------- hover ----------
            var hover = buttons[0].GetComponent<ButtonHoverScale>();
            MoveMouse(ScreenPoint(buttons[0]), false);
            yield return WaitRealtime(0.45f);
            if (!hover.IsHovered)
            {
                usedEventFallback = true;
                ExecuteEvents.Execute(buttons[0].gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
                yield return WaitRealtime(0.45f);
            }
            Shot("MainMenuHover");
            Check("button grows on hover", buttons[0].localScale.x > 1.05f, "scale " + F(buttons[0].localScale.x) + (usedEventFallback ? " (event fallback)" : " (virtual mouse)"));

            // ---------- settings panel ----------
            var panel = Find<PanelTransition>("SettingsPanel");
            var group = panel.GetComponent<CanvasGroup>();
            RectTransform window = Find<RectTransform>("SettingsWindow");
            var settingsPunch = buttons[1].GetComponent<ButtonPunch>();
            yield return Click(buttons[1]);
            if (!panel.IsOpen) { usedEventFallback = true; buttons[1].GetComponent<Button>().onClick.Invoke(); }
            float punchMax = 0f, alphaMin = 1f, windowMin = 9f, openStart = Time.realtimeSinceStartup;
            bool panelShot = false;
            while (Time.realtimeSinceStartup - openStart < 0.6f)
            {
                punchMax = Mathf.Max(punchMax, Mathf.Abs(buttons[1].localScale.x - 1.08f));
                alphaMin = Mathf.Min(alphaMin, group.alpha); windowMin = Mathf.Min(windowMin, window.localScale.x);
                if (!panelShot && group.alpha > 0.35f) { panelShot = true; Shot("SettingsOpening"); }
                yield return null;
            }
            Shot("Settings");
            Check("button punches on click", settingsPunch.PunchCount == 1 && punchMax > 0.03f, "punches " + settingsPunch.PunchCount + ", max offset " + F(punchMax));
            Check("settings panel opens with scale and fade", panel.IsOpen && alphaMin < 0.5f && group.alpha > 0.99f && windowMin < 0.95f && Mathf.Abs(window.localScale.x - 1f) < 0.01f,
                "alpha " + F(alphaMin) + " -> " + F(group.alpha) + ", scale " + F(windowMin) + " -> " + F(window.localScale.x));

            // ---------- volume slider ----------
            Slider slider = Find<Slider>("VolumeSlider");
            TMP_Text volumeText = Find<TMP_Text>("VolumeValueText");
            yield return Click((RectTransform)slider.transform, 0.3f);
            yield return WaitRealtime(0.2f);
            bool sliderByMouse = Mathf.Abs(slider.value - 0.3f) < 0.1f;
            if (!sliderByMouse) { usedEventFallback = true; slider.value = 0.3f; yield return null; }
            Shot("SettingsVolume");
            Check("volume slider changes the volume", Mathf.Abs(AudioListener.volume - slider.value) < 0.001f && Mathf.Abs(GameSettings.MasterVolume - slider.value) < 0.001f && slider.value < 0.45f,
                "slider " + F(slider.value) + ", listener " + F(AudioListener.volume) + ", label " + volumeText.text + (sliderByMouse ? " (virtual mouse)" : " (set from code)"));

            // ---------- back ----------
            RectTransform back = Find<RectTransform>("BackButton");
            yield return Click(back);
            if (panel.IsOpen) { usedEventFallback = true; back.GetComponent<Button>().onClick.Invoke(); }
            yield return WaitRealtime(0.5f);
            Check("back closes the panel", !panel.IsOpen && !panel.gameObject.activeSelf, "active " + panel.gameObject.activeSelf);
            GameSettings.MasterVolume = savedVolume;

            // ---------- play ----------
            yield return Click(buttons[0]);
            yield return WaitRealtime(0.1f);
            if (buttons[0] != null && buttons[0].GetComponent<ButtonPunch>().PunchCount == 0) { usedEventFallback = true; buttons[0].GetComponent<Button>().onClick.Invoke(); }
            float playStart = Time.realtimeSinceStartup;
            while (SceneManager.GetActiveScene().name != SceneFlow.Game && Time.realtimeSinceStartup - playStart < 10f) yield return null;
            Check("Play loads the Game scene", SceneManager.GetActiveScene().name == SceneFlow.Game, "after " + F(Time.realtimeSinceStartup - playStart) + " s");
            float gameStart = Time.realtimeSinceStartup;
            while ((Oyun.I == null || Oyun.I.sim == null || Oyun.I.sim.G.mod != OyunModu.Oynaniyor) && Time.realtimeSinceStartup - gameStart < 8f) yield return null;
            bool playing = Oyun.I != null && Oyun.I.sim != null && Oyun.I.sim.G.mod == OyunModu.Oynaniyor;
            Check("the shift starts without another prompt", playing, "after " + F(Time.realtimeSinceStartup - gameStart) + " s");
            yield return WaitRealtime(3f);
            Shot("Game");
            yield return WaitRealtime(0.4f);
            Check("scene order", string.Join(">", scenes) == "Splash>MainMenu>Game", string.Join(">", scenes));
        }
    }
}
