using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>A small flat sign plate with one line of text that follows a point of the 3D world (pop-up, speech balloon, runner mark).</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class WorldLabel : MonoBehaviour
    {
        [SerializeField] Image plate;
        [SerializeField] TMP_Text text;
        [Tooltip("Font material for light text on a dark plate.")]
        [SerializeField] Material lightInk;
        [Tooltip("Widened font material for dark text on a light plate.")]
        [SerializeField] Material darkInk;
        [SerializeField] float paddingX = 14f;
        [SerializeField] float paddingY = 6f;

        RectTransform rect;
        CanvasGroup group;

        void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
        }

        public void Set(string content, Color plateColor, Color ink, float fontSize)
        {
            text.text = content;
            text.fontSize = fontSize;
            text.color = ink;
            Material material = ink.r * 0.3f + ink.g * 0.6f + ink.b * 0.1f < 0.3f ? darkInk : lightInk;
            if (text.fontSharedMaterial != material) text.fontSharedMaterial = material;
            plate.color = plateColor;
            rect.sizeDelta = new Vector2(text.GetPreferredValues(content).x + paddingX * 2f, fontSize * 1.25f + paddingY * 2f);
        }

        /// <summary>Position in canvas units from the bottom left corner of the screen.</summary>
        public void Place(Vector2 position, float alpha, float scale)
        {
            rect.anchoredPosition = position;
            rect.localScale = new Vector3(scale, scale, 1f);
            group.alpha = alpha;
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }
    }
}
