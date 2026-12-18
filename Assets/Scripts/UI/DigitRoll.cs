using TMPro;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The earnings counter: each digit that changes rolls in from below (50 ms, right to left, 20 ms apart),
    /// like a ticket counter. The text object sits under a RectMask2D.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class DigitRoll : MonoBehaviour
    {
        const float Turn = 0.05f, Gap = 0.02f;

        TMP_Text text;
        string shown = "";
        bool[] changed = new bool[0];
        float since = -1f;

        public int RollCount { get; private set; }
        public int Value { get; private set; }

        void Awake() { text = GetComponent<TMP_Text>(); }

        public void Set(int value, bool roll)
        {
            if (text == null) text = GetComponent<TMP_Text>();
            string next = UiFormat.Money(value);
            Value = value;
            if (next == shown) return;
            changed = new bool[next.Length];
            for (int i = 0; i < next.Length; i++)
            {
                int old = shown.Length - (next.Length - i);
                changed[i] = old < 0 || shown[old] != next[i];
            }
            shown = next;
            text.text = next;
            since = roll ? Time.unscaledTime : -1f;
            if (roll) RollCount++;
        }

        void LateUpdate()
        {
            if (since < 0f) return;
            float passed = Time.unscaledTime - since;
            text.ForceMeshUpdate();
            TMP_TextInfo info = text.textInfo;
            float height = text.fontSize * 0.9f;
            bool done = true;
            for (int i = 0; i < info.characterCount && i < changed.Length; i++)
            {
                TMP_CharacterInfo letter = info.characterInfo[i];
                if (!changed[i] || !letter.isVisible) continue;
                float t = Mathf.Clamp01((passed - (changed.Length - 1 - i) * Gap) / Turn);
                if (t < 1f) done = false;
                float drop = -height * (1f - t) * (1f - t);
                Vector3[] vertices = info.meshInfo[letter.materialReferenceIndex].vertices;
                for (int k = 0; k < 4; k++) vertices[letter.vertexIndex + k].y += drop;
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            if (done) since = -1f;
        }
    }
}
