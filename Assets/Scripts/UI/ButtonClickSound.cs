using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>Plays a short click sound when the button is pressed.</summary>
    [RequireComponent(typeof(Button), typeof(AudioSource))]
    public class ButtonClickSound : MonoBehaviour
    {
        [SerializeField] AudioClip clip;
        [SerializeField] float volume = 0.8f;

        AudioSource source;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            GetComponent<Button>().onClick.AddListener(Play);
        }

        void Play()
        {
            if (clip != null) source.PlayOneShot(clip, volume);
        }
    }
}
