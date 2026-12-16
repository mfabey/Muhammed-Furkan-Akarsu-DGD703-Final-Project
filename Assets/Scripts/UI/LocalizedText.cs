using TMPro;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>A fixed label of the interface: shows the line of its key in the chosen language.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;

        public string Key { get { return key; } }

        void OnEnable()
        {
            Loc.Changed += Apply;
            Apply();
        }

        void OnDisable() { Loc.Changed -= Apply; }

        void Apply() { GetComponent<TMP_Text>().text = Loc.T(key); }
    }
}
