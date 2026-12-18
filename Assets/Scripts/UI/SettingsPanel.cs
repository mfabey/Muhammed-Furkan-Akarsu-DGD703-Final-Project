using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The six controls of the settings box, used by the main menu and by the pause screen.
    /// Every change is stored and applied at once through GameSettings.
    /// </summary>
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] Slider volumeSlider;
        [SerializeField] TMP_Text volumeValue;
        [SerializeField] SwitchPlate ambienceSwitch;
        [SerializeField] SegmentSelector qualitySelector;
        [Tooltip("Whole steps of 0.1: 10 is the normal look speed.")]
        [SerializeField] Slider sensitivitySlider;
        [SerializeField] TMP_Text sensitivityValue;
        [SerializeField] SwitchPlate fullscreenSwitch;
        [Tooltip("Left window English, right window Turkish.")]
        [SerializeField] SwitchPlate languageSwitch;

        /// <summary>The control that gets the keyboard focus when the box opens.</summary>
        public Selectable First { get { return volumeSlider; } }

        void Awake()
        {
            volumeSlider.onValueChanged.AddListener(value => { GameSettings.MasterVolume = value; ShowVolume(value); });
            sensitivitySlider.onValueChanged.AddListener(value => { GameSettings.MouseSensitivity = value / 10f; ShowSensitivity(value); });
            ambienceSwitch.Toggle.onValueChanged.AddListener(on => GameSettings.Ambience = on);
            fullscreenSwitch.Toggle.onValueChanged.AddListener(on => GameSettings.Fullscreen = on);
            qualitySelector.Changed += choice => GameSettings.Quality = choice;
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
            if (qualitySelector.Value != GameSettings.Quality) qualitySelector.Set(GameSettings.Quality);
            else if (!qualityDrawn) { qualitySelector.Set(GameSettings.Quality); qualityDrawn = true; }
        }

        bool qualityDrawn;

        void ShowVolume(float value) { volumeValue.text = UiFormat.Percent(value); }

        void ShowSensitivity(float steps) { sensitivityValue.text = UiFormat.Decimal(steps / 10f) + "x"; }
    }
}
