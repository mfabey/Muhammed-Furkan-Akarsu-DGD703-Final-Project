using System;
using UnityEngine;

namespace MetroKapisi
{
    /// <summary>
    /// Player settings, stored in PlayerPrefs and shared by the menu and the game: volume, station ambience,
    /// picture quality, mouse sensitivity, full screen and language. Apply() is called when a scene starts.
    /// </summary>
    public static class GameSettings
    {
        public const string VolumeKey = "MasterVolume";
        public const string AmbienceKey = "StationAmbience";
        public const string QualityKey = "QualityChoice";
        public const string SensitivityKey = "MouseSensitivity";
        public const string FullscreenKey = "Fullscreen";
        public const string LanguageKey = "Language";

        /// <summary>Names of the project quality levels behind the three choices of the drop-down, lowest first.</summary>
        public static readonly string[] QualityLevelNames = { "Low", "Medium", "High" };

        const float DefaultVolume = 0.8f;
        const int DefaultQuality = 2;
        const float MinSensitivity = 0.2f, MaxSensitivity = 2f;

        public static float MasterVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume)); }
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                Apply();
            }
        }

        /// <summary>The looping station hum. The game scene reads it every frame.</summary>
        public static bool Ambience
        {
            get { return PlayerPrefs.GetInt(AmbienceKey, 1) != 0; }
            set { PlayerPrefs.SetInt(AmbienceKey, value ? 1 : 0); }
        }

        /// <summary>0 low, 1 medium, 2 high.</summary>
        public static int Quality
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, DefaultQuality), 0, QualityLevelNames.Length - 1); }
            set
            {
                PlayerPrefs.SetInt(QualityKey, Mathf.Clamp(value, 0, QualityLevelNames.Length - 1));
                ApplyQuality();
            }
        }

        /// <summary>Multiplier of the look speed; 1 is the speed of the game balance.</summary>
        public static float MouseSensitivity
        {
            get { return Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity); }
            set { PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, MinSensitivity, MaxSensitivity)); }
        }

        /// <summary>Until the player chooses, the window stays the way it was started.</summary>
        public static bool Fullscreen
        {
            get { return PlayerPrefs.HasKey(FullscreenKey) ? PlayerPrefs.GetInt(FullscreenKey) != 0 : Screen.fullScreen; }
            set
            {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                ApplyFullscreen();
            }
        }

        /// <summary>English until the player picks Turkish. Open screens change at once.</summary>
        public static Language Language
        {
            get { return PlayerPrefs.GetInt(LanguageKey, 0) == 1 ? Language.Turkish : Language.English; }
            set
            {
                if (value == Language) return;
                PlayerPrefs.SetInt(LanguageKey, (int)value);
                Loc.Raise();
            }
        }

        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            ApplyQuality();
            ApplyFullscreen();
        }

        static void ApplyQuality()
        {
            int level = Array.IndexOf(QualitySettings.names, QualityLevelNames[Quality]);
            if (level >= 0 && level != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(level, true);
        }

        static void ApplyFullscreen()
        {
            if (!PlayerPrefs.HasKey(FullscreenKey)) return;
            bool full = PlayerPrefs.GetInt(FullscreenKey) != 0;
            if (full == Screen.fullScreen) return;
            // A window keeps the size of the full screen unless it is given its own.
            if (full) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }
    }
}
