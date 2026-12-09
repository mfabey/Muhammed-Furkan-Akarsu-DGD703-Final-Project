using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Player settings that are saved between sessions. Right now: master volume.</summary>
    public static class GameSettings
    {
        const string VolumeKey = "MasterVolume";
        const float DefaultVolume = 0.8f;

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                Apply();
            }
        }

        /// <summary>Pushes the saved values into the engine.</summary>
        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
        }
    }
}
