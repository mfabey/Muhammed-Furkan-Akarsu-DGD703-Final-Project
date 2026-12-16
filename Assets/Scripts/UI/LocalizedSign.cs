using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>The same for a sign of the 3D station, with the unchanging parts (Japanese, arrow) around the word.</summary>
    [RequireComponent(typeof(TextMesh))]
    public class LocalizedSign : MonoBehaviour
    {
        [SerializeField] string key;
        [SerializeField] string prefix;
        [SerializeField] string suffix;

        public void Set(string newKey, string before, string after)
        {
            key = newKey;
            prefix = before;
            suffix = after;
            Apply();
        }

        void OnEnable()
        {
            Loc.Changed += Apply;
            Apply();
        }

        void OnDisable() { Loc.Changed -= Apply; }

        void Apply()
        {
            if (!string.IsNullOrEmpty(key)) GetComponent<TextMesh>().text = prefix + Loc.T(key) + suffix;
        }
    }
}
