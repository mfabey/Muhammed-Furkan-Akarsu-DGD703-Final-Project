using System.Collections;
using DG.Tweening;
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
        [SerializeField] SettingsPanel settingsPanel;
        [SerializeField] CanvasGroup fader;
        [SerializeField] float leaveDelay = 0.3f;

        bool leaving, settingsOpen;
        float versionWidth;

        /// <summary>True once the boards have dropped and the menu can be used. The flow test waits for it.</summary>
        public bool IsIntroComplete { get; private set; }

        /// <summary>The menu opens from black, so the fade of the splash screen has a second half.</summary>
        void Awake() { fader.alpha = 1f; }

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

            // The first frames after a scene load can be very long; wait for them so the drop is not skipped.
            yield return null;
            yield return null;
            fader.DOFade(0f, 0.35f).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject);
            titleBoard.Show();
            menuBox.Show(0.06f);   // boards land 0.06 s apart
            yield return new WaitForSecondsRealtime(0.5f);
            Select(playButton);
            IsIntroComplete = true;
        }

        void OnDestroy() { Loc.Changed -= ShowVersion; }

        /// <summary>The plate was drawn for a short number; a longer line widens it towards the left.</summary>
        void ShowVersion()
        {
            versionText.text = Loc.F("menu.version", Application.version);
            var versionTag = (RectTransform)versionText.transform.parent;
            float needed = versionText.GetPreferredValues(versionText.text).x + versionText.rectTransform.anchoredPosition.x * 2f;
            versionTag.sizeDelta = new Vector2(Mathf.Max(versionWidth, needed), versionTag.sizeDelta.y);
        }

        void Update()
        {
            if (!IsIntroComplete || leaving) return;
            Keyboard keyboard = Keyboard.current;
            if (settingsOpen && keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !settingsPanel.ConsumeEscape())
            {
                backButton.GetComponent<ButtonPunch>().Play();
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
            menuBox.Hide();
            settingsPanel.Refresh();
            settingsBox.Show(0.12f);
            Select(settingsPanel.First);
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
