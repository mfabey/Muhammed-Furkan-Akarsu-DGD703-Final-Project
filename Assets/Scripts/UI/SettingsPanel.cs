using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The six controls of the settings box, used by the main menu and by the pause board.
    /// Every change is stored and applied at once through GameSettings.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider volumeSlider;
        [SerializeField] TMP_Text volumeValue;
        [SerializeField] SwitchPlate ambienceSwitch;
        [SerializeField] TMP_Dropdown qualityDropdown;
        [Tooltip("Whole steps of 0.1: 10 is the normal look speed.")]
        [SerializeField] Slider sensitivitySlider;
        [SerializeField] TMP_Text sensitivityValue;
        [SerializeField] SwitchPlate fullscreenSwitch;
        [Tooltip("Left window English, right window Turkish.")]
        [SerializeField] SwitchPlate languageSwitch;

        static readonly string[] QualityKeys = { "quality.low", "quality.medium", "quality.high" };

        int lastExpandedFrame = -10;

        /// <summary>The control that gets the keyboard focus when the box opens.</summary>
        public Selectable First { get { return volumeSlider; } }

        void Awake()
        {
            volumeSlider.onValueChanged.AddListener(value => { GameSettings.MasterVolume = value; ShowVolume(value); });
            sensitivitySlider.onValueChanged.AddListener(value => { GameSettings.MouseSensitivity = value / 10f; ShowSensitivity(value); });
            ambienceSwitch.Toggle.onValueChanged.AddListener(on => GameSettings.Ambience = on);
            fullscreenSwitch.Toggle.onValueChanged.AddListener(on => GameSettings.Fullscreen = on);
            qualityDropdown.onValueChanged.AddListener(choice =>
            {
                GameSettings.Quality = choice;
                var rect = (RectTransform)qualityDropdown.transform;
                rect.DOComplete();
                rect.DOPunchScale(Vector3.one * 0.08f, 0.2f, 8, 0.5f).SetUpdate(true).SetLink(gameObject);
            });
            languageSwitch.Toggle.onValueChanged.AddListener(turkish => GameSettings.Language = turkish ? Language.Turkish : Language.English);
            Loc.Changed += Refresh;
            Refresh();
        }

        void OnDestroy() { Loc.Changed -= Refresh; }

        /// <summary>Reads the stored settings into the controls. Call it every time the box opens.</summary>
        public void Refresh()
        {
            volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            ShowVolume(GameSettings.MasterVolume);
            float steps = Mathf.Round(GameSettings.MouseSensitivity * 10f);
            sensitivitySlider.SetValueWithoutNotify(steps);
            ShowSensitivity(steps);
            ambienceSwitch.Set(GameSettings.Ambience);
            // The window can also be switched by the system, so this one shows what is on the screen now.
            fullscreenSwitch.Set(Screen.fullScreen);
            // Only when it differs: after a click the block is still sliding.
            if (languageSwitch.Toggle.isOn != Loc.Turkish) languageSwitch.Set(Loc.Turkish);
            for (int i = 0; i < qualityDropdown.options.Count; i++) qualityDropdown.options[i].text = Loc.T(QualityKeys[i]);
            qualityDropdown.SetValueWithoutNotify(GameSettings.Quality);
            qualityDropdown.RefreshShownValue();
        }

        /// <summary>
        /// True when Escape belongs to the drop-down list: it is open, or the UI input module has just closed it
        /// with the same key press. The list is closed and the box stays.
        /// </summary>
        public bool ConsumeEscape()
        {
            if (qualityDropdown.IsExpanded)
            {
                qualityDropdown.Hide();
                return true;
            }
            return Time.frameCount - lastExpandedFrame <= 1;
        }

        void LateUpdate()
        {
            if (qualityDropdown.IsExpanded) lastExpandedFrame = Time.frameCount;
        }

        void ShowVolume(float value) { volumeValue.text = UiFormat.Percent(value); }

        void ShowSensitivity(float steps) { sensitivityValue.text = UiFormat.PercentOf(Mathf.RoundToInt(steps * 10f)); }
    }
}
