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

            // The rods of a board reach above it, so the boxes come before the title board and nothing is masked.
            RectTransform loaderBox = UiStyleBuilder.Build(screen, "LoaderBox", canvas);
            RectTransform titleBoard = UiStyleBuilder.Build(screen, "TitleBoard", canvas);
            UiStyleBuilder.MakeBoard(titleBoard, true, 0f);
            UiStyleBuilder.MakeBoard(loaderBox, true, 0.06f);

            var controller = new GameObject("SplashController").AddComponent<SplashController>();
            UiStyleBuilder.Wire(controller, loaderBox, "bandTrack", "BandTrack", "bandFill", "BandTrack/BandFill", "percentText", "Percent");

            EditorSceneManager.SaveScene(scene, SplashPath);
        }

        static void BuildMainMenu()
        {
            const string screen = "Screen_MainMenu";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildBackdrop();
            RectTransform canvas = UiStyleBuilder.NewCanvas("MenuCanvas");

            RectTransform menuBox = UiStyleBuilder.Build(screen, "MenuBox", canvas);
            RectTransform settingsBox = UiStyleBuilder.Build("Screen_Settings", "SettingsBox", canvas);
            RectTransform titleBoard = UiStyleBuilder.Build(screen, "TitleBoard", canvas);
            RectTransform versionTag = UiStyleBuilder.Build(screen, "VersionTag", canvas);

            titleBoard.gameObject.AddComponent<TitleBreathing>();
            UiStyleBuilder.MakeBoard(titleBoard, false, 0f);
            UiStyleBuilder.MakeBoard(menuBox, false, 0f);
            UiStyleBuilder.MakeBoard(settingsBox, false, 0f);

            var play = menuBox.Find("BtnPlay").GetComponent<Button>();
            var settings = menuBox.Find("BtnSettings").GetComponent<Button>();
            var quit = menuBox.Find("BtnQuit").GetComponent<Button>();
            var back = settingsBox.Find("BtnBack").GetComponent<Button>();
            Slider slider = BuildVolume(settingsBox);

            UiStyleBuilder.Navigate(play, null, settings, null, null);
            UiStyleBuilder.Navigate(settings, play, null, null, quit);
            UiStyleBuilder.Navigate(quit, play, null, settings, null);
            UiStyleBuilder.Navigate(back, slider, null, null, null);
            // The slider keeps left and right for its value.
            UiStyleBuilder.Navigate(slider, null, back, null, null);

            UiStyleBuilder.NewEventSystem(play.gameObject);
            var controller = new GameObject("MenuController").AddComponent<MainMenuController>();
            UiStyleBuilder.SetReference(controller, "playButton", play);
            UiStyleBuilder.SetReference(controller, "settingsButton", settings);
            UiStyleBuilder.SetReference(controller, "quitButton", quit);
            UiStyleBuilder.SetReference(controller, "backButton", back);
            UiStyleBuilder.SetReference(controller, "titleBoard", titleBoard.GetComponent<BoardDrop>());
            UiStyleBuilder.SetReference(controller, "menuBox", menuBox.GetComponent<BoardDrop>());
            UiStyleBuilder.SetReference(controller, "settingsBox", settingsBox.GetComponent<BoardDrop>());
            UiStyleBuilder.SetReference(controller, "versionText", versionTag.Find("Version").GetComponent<TMP_Text>());

            EditorSceneManager.SaveScene(scene, MenuPath);
        }

        /// <summary>Makes the volume row of a settings box work: the slider and its percent label.</summary>
        public static Slider BuildVolume(RectTransform settingsBox)
        {
            Slider slider = UiStyleBuilder.MakeSlider((RectTransform)settingsBox.Find("VolumeSlider"));
            var volume = settingsBox.gameObject.AddComponent<VolumeSetting>();
            UiStyleBuilder.Wire(volume, settingsBox, "slider", "VolumeSlider", "valueText", "VolumeValue");
            return slider;
        }
    }
}
