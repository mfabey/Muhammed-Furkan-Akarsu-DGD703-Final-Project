using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>The volume row of the settings box: the slider writes the saved master volume and the label shows it as %72.</summary>
    public class VolumeSetting : MonoBehaviour
    {
        [SerializeField] Slider slider;
        [SerializeField] TMP_Text valueText;

        void Awake()
        {
            slider.SetValueWithoutNotify(GameSettings.MasterVolume);
            Show(slider.value);
            slider.onValueChanged.AddListener(OnChanged);
        }

        void OnChanged(float value)
        {
            GameSettings.MasterVolume = value;
            Show(value);
        }

        void Show(float value) { valueText.text = UiFormat.Percent(value); }
    }
}
