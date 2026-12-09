using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>Main menu logic: Play, Settings (volume) and Quit.</summary>
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] Button playButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;
        [SerializeField] Button backButton;
        [SerializeField] PanelTransition settingsPanel;
        [SerializeField] Slider volumeSlider;
        [SerializeField] TMP_Text volumeValueText;
        [SerializeField] float leaveDelay = 0.35f;

        bool leaving;

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameSettings.Apply();

            volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            ShowVolume(GameSettings.MasterVolume);

            playButton.onClick.AddListener(Play);
            settingsButton.onClick.AddListener(settingsPanel.Show);
            backButton.onClick.AddListener(settingsPanel.Hide);
            quitButton.onClick.AddListener(Quit);
            volumeSlider.onValueChanged.AddListener(ChangeVolume);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && settingsPanel.IsOpen) settingsPanel.Hide();
        }

        void Play()
        {
            if (leaving) return;
            leaving = true;
            SceneFlow.StartGameImmediately = true;
            // Short wait so the click punch is visible before the scene changes.
            DOVirtual.DelayedCall(leaveDelay, () => SceneManager.LoadScene(SceneFlow.Game)).SetUpdate(true).SetLink(gameObject);
        }

        void Quit()
        {
            if (leaving) return;
            leaving = true;
            DOVirtual.DelayedCall(leaveDelay, Application.Quit).SetUpdate(true).SetLink(gameObject);
        }

        void ChangeVolume(float value)
        {
            GameSettings.MasterVolume = value;
            ShowVolume(value);
        }

        void ShowVolume(float value)
        {
            volumeValueText.text = "%" + Mathf.RoundToInt(value * 100f);
        }
    }
}
