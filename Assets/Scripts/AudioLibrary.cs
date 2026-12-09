using UnityEngine;

namespace MetroKapisi
{
    /// <summary>Maps the sound ids used in code to the audio clips in Assets/Audio (wired by reference, not by file name).</summary>
    public class AudioLibrary : ScriptableObject
    {
        public string[] ids = new string[0];
        public AudioClip[] clips = new AudioClip[0];
    }
}
