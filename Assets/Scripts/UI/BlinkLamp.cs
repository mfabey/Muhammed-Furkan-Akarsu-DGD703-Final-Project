using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>The door-closing lamp: hard on and off, 250 ms each, while the object is active.</summary>
    [RequireComponent(typeof(Image))]
    public class BlinkLamp : MonoBehaviour
    {
        [SerializeField] float half = 0.25f;

        Image lamp;
        float since;

        void Awake() { lamp = GetComponent<Image>(); }

        void OnEnable() { since = Time.unscaledTime; }

        void Update() { lamp.enabled = Motion.Reduced || Mathf.Repeat(Time.unscaledTime - since, half * 2f) < half; }
    }
}
