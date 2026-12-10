using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>Main menu logic: Play, Settings and Quit. The settings box drops in the place of the menu box.</summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] Button playButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;
        [SerializeField] Button backButton;
        [SerializeField] BoardDrop titleBoard;
        [SerializeField] BoardDrop menuBox;
        [SerializeField] BoardDrop settingsBox;
        [SerializeField] TMP_Text versionText;
        [SerializeField] float leaveDelay = 0.3f;

        bool leaving, settingsOpen;

        /// <summary>True once the boards have dropped and the menu can be used. The flow test waits for it.</summary>
        public bool IsIntroComplete { get; private set; }

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameSettings.Apply();
            versionText.text = "Sürüm " + Application.version;
            // The plate was drawn for a short number; a longer one widens it towards the left.
            var versionTag = (RectTransform)versionText.transform.parent;
            float inset = versionText.rectTransform.anchoredPosition.x;
            float needed = versionText.GetPreferredValues(versionText.text).x + inset * 2f;
            if (needed > versionTag.sizeDelta.x) versionTag.sizeDelta = new Vector2(needed, versionTag.sizeDelta.y);

            playButton.onClick.AddListener(Play);
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(Quit);
            backButton.onClick.AddListener(CloseSettings);

            // The first frames after a scene load can be very long; wait for them so the drop is not skipped.
            yield return null;
            yield return null;
            titleBoard.Show();
            menuBox.Show(0.06f);   // boards land 0.06 s apart
            yield return new WaitForSecondsRealtime(0.5f);
            Select(playButton);
            IsIntroComplete = true;
        }

        void Update()
        {
            if (!IsIntroComplete || leaving) return;
            Keyboard keyboard = Keyboard.current;
            if (settingsOpen && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                backButton.GetComponent<ButtonPunch>().Play();
                CloseSettings();
            }
            // A click on the empty platform clears the selection; keyboard and gamepad would lose their place.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) Select(settingsOpen ? backButton : playButton);
        }

        static void Select(Selectable target)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        void OpenSettings()
        {
            if (leaving) return;
            settingsOpen = true;
            menuBox.Hide();
            settingsBox.Show(0.12f);
            Select(backButton);
        }

        void CloseSettings()
        {
            if (leaving || !settingsOpen) return;
            settingsOpen = false;
            settingsBox.Hide();
            menuBox.Show(0.12f);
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

        /// <summary>Waits for the button punch to finish, then loads the scene (or quits when there is no scene name).</summary>
        IEnumerator Leave(string scene)
        {
            yield return new WaitForSecondsRealtime(leaveDelay);
            if (scene != null) { SceneManager.LoadScene(scene); yield break; }
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
