using MetroKapisi.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>
    /// Builds the Splash and MainMenu scenes from code, so every object gets a clear name.
    /// Positions, sizes, colours and texts come from the style guide (Docs/UiStyle.json) through UiStyleBuilder.
    /// </summary>
    public static class MenuSceneBuilder
    {
        public const string SplashPath = "Assets/Scenes/Splash.unity";
        public const string MenuPath = "Assets/Scenes/MainMenu.unity";

        /// <summary>Call UiStyleBuilder.Prepare() first.</summary>
        public static void BuildAll()
        {
            BuildSplash();
            BuildMainMenu();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SplashPath, true),
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(Kurulum.Sahne, true),
            };
            AssetDatabase.SaveAssets();
        }

        /// <summary>The live platform behind the menus: one object with its camera, so the scene is not empty in the Editor.</summary>
        static void BuildBackdrop()
        {
            var backdrop = new GameObject("PlatformBackdrop");
            var cameraObject = new GameObject("BackdropCamera");
            cameraObject.transform.SetParent(backdrop.transform, false);
            cameraObject.transform.SetPositionAndRotation(new Vector3(-11.5f, 1.6f, 1.1f), Quaternion.Euler(0f, 90f, 0f));
            cameraObject.tag = "MainCamera";
            var view = cameraObject.AddComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.035f, 0.04f, 0.055f);
            view.fieldOfView = 50f;   // style guide: FOV 50
            view.nearClipPlane = 0.05f;
            view.farClipPlane = 160f;
            view.allowHDR = true;
            cameraObject.AddComponent<AudioListener>();
            UiStyleBuilder.SetReference(backdrop.AddComponent<PlatformBackdrop>(), "viewCamera", view);
        }

        static void BuildSplash()
        {
            const string screen = "Screen_Splash";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildBackdrop();
            RectTransform canvas = UiStyleBuilder.NewCanvas("SplashCanvas");
            RectTransform logoBoard = UiStyleBuilder.Build(screen, "LogoBoard", canvas);
            RectTransform loadingBoard = UiStyleBuilder.Build(screen, "LoadingBoard", canvas);
            DoorWings doors = UiStyleBuilder.MakeDoors(canvas, false);
            CanvasGroup fader = UiStyleBuilder.MakeFader(canvas);

            var controller = new GameObject("SplashController").AddComponent<SplashController>();
            UiStyleBuilder.Wire(controller, logoBoard, "logoBoard", ".", "logo", "Screen/LogoArea", "logoGroup", "Screen/LogoArea");
            UiStyleBuilder.Wire(controller, loadingBoard,
                "loadingBoard", ".", "bandFill", "Screen/BandTrack/BandFill", "stations", "Screen/BandTrack/Station*",
                "percentText", "Screen/Percent", "statusRow", "Screen/StatusRow", "statusText", "Screen/StatusRow/StatusText");
            UiStyleBuilder.SetReference(controller, "doors", doors);
            UiStyleBuilder.SetReference(controller, "fader", fader);

            EditorSceneManager.SaveScene(scene, SplashPath);
        }

        static void BuildMainMenu()
        {
            const string screen = "Screen_MainMenu";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildBackdrop();
            RectTransform canvas = UiStyleBuilder.NewCanvas("MenuCanvas");

            RectTransform menuBoard = UiStyleBuilder.Build(screen, "MenuBoard", canvas);
            RectTransform corner = UiStyleBuilder.MakeSafeArea("CornerArea", canvas);
            RectTransform versionTag = UiStyleBuilder.Build(screen, "VersionTag", corner);
            RectTransform settingsBox = UiStyleBuilder.Build("Screen_Settings", "SettingsBoard", corner);
            DoorWings doors = UiStyleBuilder.MakeDoors(canvas, true);

            var play = menuBoard.Find("Screen/BtnPlay").GetComponent<Button>();
            var settings = menuBoard.Find("Screen/BtnSettings").GetComponent<Button>();
            var quit = menuBoard.Find("Screen/BtnQuit").GetComponent<Button>();
            var back = settingsBox.Find("Screen/BtnBack").GetComponent<Button>();
            SettingsPanel panel = UiStyleBuilder.MakeSettingsPanel(settingsBox);
            settingsBox.GetComponent<CanvasGroup>().alpha = 0f;

            // The stops of one line: left and right (or up and down) walk along it.
            UiStyleBuilder.Navigate(play, quit, settings, quit, settings);
            UiStyleBuilder.Navigate(settings, play, quit, play, quit);
            UiStyleBuilder.Navigate(quit, settings, play, settings, play);

            var line = menuBoard.Find("Screen/LineTrack");
            var marker = line.gameObject.AddComponent<TrainMarker>();
            UiStyleBuilder.SetReferences(marker, "stops", new Object[] { play, settings, quit });
            UiStyleBuilder.Wire(marker, line, "train", "TrainMarker", "passed", "LinePassed");
            // The train waits just before the ring of each stop.
            var places = new SerializedObject(marker);
            var list = places.FindProperty("places");
            var stops = new[] { play, settings, quit };
            list.arraySize = stops.Length;
            float lineLeft = ((RectTransform)line).anchoredPosition.x;
            for (int i = 0; i < stops.Length; i++)
                list.GetArrayElementAtIndex(i).floatValue = ((RectTransform)stops[i].transform).anchoredPosition.x - lineLeft - 30f;
            places.ApplyModifiedPropertiesWithoutUndo();

            UiStyleBuilder.NewEventSystem(play.gameObject);
            var controller = new GameObject("MenuController").AddComponent<MainMenuController>();
            UiStyleBuilder.SetReference(controller, "playButton", play);
            UiStyleBuilder.SetReference(controller, "settingsButton", settings);
            UiStyleBuilder.SetReference(controller, "quitButton", quit);
            UiStyleBuilder.SetReference(controller, "backButton", back);
            UiStyleBuilder.SetReference(controller, "menuBoard", menuBoard.GetComponent<LcdBoard>());
            UiStyleBuilder.SetReference(controller, "settingsBox", settingsBox.GetComponent<LcdBoard>());
            UiStyleBuilder.SetReference(controller, "doors", doors);
            UiStyleBuilder.SetReference(controller, "versionText", versionTag.Find("Version").GetComponent<TMP_Text>());
            UiStyleBuilder.SetReference(controller, "settingsPanel", panel);
            UiStyleBuilder.SetReference(controller, "train", marker);
            UiStyleBuilder.Wire(controller, menuBoard, "logo", "Screen/LogoArea/LogoWords", "lineDots", "Screen/LineTrack/Dot*");

            EditorSceneManager.SaveScene(scene, MenuPath);
        }
    }
}
