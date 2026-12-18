using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Main menu logic: Play, Settings and Quit as stops on a line map. The settings box comes down in the place of
    /// the menu board, like a door display changing its page.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] Button playButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;
        [SerializeField] Button backButton;
        [SerializeField] LcdBoard menuBoard;
        [SerializeField] LcdBoard settingsBox;
        [SerializeField] DoorWings doors;
        [SerializeField] TMP_Text versionText;
        [SerializeField] SettingsPanel settingsPanel;
        [Tooltip("The logo picture; it is written from left to right in hard steps.")]
        [SerializeField] Image logo;
        [Tooltip("The small dots of the line map, lit one after the other together with the stop buttons.")]
        [SerializeField] Image[] lineDots;
        [SerializeField] TrainMarker train;
        [Tooltip("Seconds between a press and the closing doors, so the button can spring back.")]
        [SerializeField] float leaveDelay = 0.135f;

        bool leaving, settingsOpen;
        float versionWidth;
        Sequence intro;

        /// <summary>True once the menu board is lit and can be used. The flow test waits for it.</summary>
        public bool IsIntroComplete { get; private set; }

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameSettings.Apply();
            versionWidth = ((RectTransform)versionText.transform.parent).sizeDelta.x;
            ShowVersion();
            Loc.Changed += ShowVersion;

            playButton.onClick.AddListener(Play);
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(Quit);
            backButton.onClick.AddListener(CloseSettings);

            // The first frames after a scene load can be very long; wait for them so the movement is not skipped.
            yield return null;
            yield return null;
            // The first selection is made by the entrance itself, when the train has stopped at Play.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            doors.Open();
            PlayIntro();
        }

        /// <summary>
        /// Entrance (about 1 s): the board lights band by band, the logo is written in 6 hard steps, the stops of the
        /// line light left to right 60 ms apart, the train comes in and brakes long at Play, then the Play block
        /// settles. A key or click finishes it at once; the buttons work while it runs.
        /// </summary>
        void PlayIntro()
        {
            menuBoard.Show();
            var stops = new List<KeyValuePair<float, System.Action>>();
            float lineLeft = ((RectTransform)lineDots[0].transform.parent).anchoredPosition.x;
            foreach (Image dot in lineDots)
            {
                Image lamp = dot;
                lamp.enabled = false;
                stops.Add(new KeyValuePair<float, System.Action>(lineLeft + ((RectTransform)lamp.transform).anchoredPosition.x, () => lamp.enabled = true));
            }
            foreach (Button button in new[] { playButton, settingsButton, quitButton })
            {
                CanvasGroup group = button.GetComponent<CanvasGroup>();
                if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                stops.Add(new KeyValuePair<float, System.Action>(((RectTransform)button.transform).anchoredPosition.x, () => group.alpha = 1f));
            }
            stops.Sort((a, b) => a.Key.CompareTo(b.Key));
            if (logo != null)
            {
                logo.type = Image.Type.Filled;
                logo.fillMethod = Image.FillMethod.Horizontal;
                logo.fillOrigin = 0;
                logo.fillAmount = 0f;
            }
            train.Settle();

            if (Motion.Reduced)
            {
                foreach (var stop in stops) stop.Value();
                if (logo != null) logo.fillAmount = 1f;
                Finished();
                return;
            }

            const float logoAt = 0.1f, stopsAt = 0.28f, trainAt = 0.45f;
            intro = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (logo != null) intro.Insert(logoAt, Motion.Progress(Motion.LogoWriteTime, t => logo.fillAmount = Motion.Steps(t, Motion.LogoSteps)));
            for (int i = 0; i < stops.Count; i++) intro.InsertCallback(stopsAt + i * Motion.StopStepTime, new TweenCallback(stops[i].Value));
            intro.Insert(trainAt, train.Enter(Motion.TrainEnterTime));
            intro.OnComplete(Finished);
        }

        void Finished()
        {
            if (IsIntroComplete) return;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) Select(playButton);
            IsIntroComplete = true;
        }

        /// <summary>Any key, click or pad button finishes the entrance.</summary>
        void SkipIntro()
        {
            if (intro != null && intro.IsActive()) intro.Complete(true);
            menuBoard.Finish();
            train.Settle();
            Finished();
        }

        static bool AnyInput()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                || (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
                || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame || pad.dpad.IsActuated(0.5f)));
        }

        void OnDestroy() { Loc.Changed -= ShowVersion; }

        /// <summary>The plate was drawn for a short number; a longer line widens it towards the left.</summary>
        void ShowVersion()
        {
            versionText.text = Loc.F("menu.version", Application.version);
            var versionTag = (RectTransform)versionText.transform.parent;
            float needed = versionText.GetPreferredValues(versionText.text).x + 28f;
            versionTag.sizeDelta = new Vector2(Mathf.Max(versionWidth, needed), versionTag.sizeDelta.y);
        }

        void Update()
        {
            if (!IsIntroComplete && intro != null && AnyInput()) SkipIntro();
            if (!IsIntroComplete || leaving) return;
            Keyboard keyboard = Keyboard.current;
            if (settingsOpen && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                backButton.GetComponent<LcdButton>().Play();
                CloseSettings();
            }
            // A click on the empty platform clears the selection; keyboard and gamepad would lose their place.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) Select(settingsOpen ? settingsPanel.First : playButton);
        }

        static void Select(Selectable target)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        void OpenSettings()
        {
            if (leaving) return;
            settingsOpen = true;
            menuBoard.Hide();
            settingsPanel.Refresh();
            settingsBox.Show(0.06f);
            Select(settingsPanel.First);
        }

        void CloseSettings()
        {
            if (leaving || !settingsOpen) return;
            settingsOpen = false;
            settingsBox.Hide();
            menuBoard.Show(0.17f);
            Select(settingsButton);
        }

        void Play()
        {
            if (leaving) return;
            leaving = true;
            StartCoroutine(Leave(SceneFlow.Game));
        }

        void Quit()
        {
            if (leaving) return;
            leaving = true;
            StartCoroutine(Leave(null));
        }

        /// <summary>The doors close, then the scene loads (or the game quits when there is no scene name).</summary>
        IEnumerator Leave(string scene)
        {
            yield return new WaitForSecondsRealtime(leaveDelay);
            doors.Close();
            yield return new WaitForSecondsRealtime(DoorWings.CloseTime);
            if (scene != null) { SceneManager.LoadScene(scene); yield break; }
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
