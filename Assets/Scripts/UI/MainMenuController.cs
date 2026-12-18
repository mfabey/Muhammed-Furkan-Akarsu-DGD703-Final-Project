using System.Collections;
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
        [Tooltip("Seconds between a press and the closing doors, so the button can spring back.")]
        [SerializeField] float leaveDelay = 0.135f;

        bool leaving, settingsOpen;
        float versionWidth;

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
            doors.Open();
            menuBoard.Show(0.3f);
            yield return new WaitForSecondsRealtime(0.6f);
            Select(playButton);
            IsIntroComplete = true;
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
