using UnityEngine;
using UnityEngine.EventSystems;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The largest 16:9 box in the middle of its parent. Parts that belong to a corner of the screen live in it:
    /// on an ultrawide screen they stay near the middle, on a 16:10 screen they keep the same small margin above
    /// and below, and the layout is the one that was measured.
    /// </summary>
    [ExecuteAlways]
    public class SafeArea16x9 : UIBehaviour
    {
        protected override void OnEnable()
        {
            base.OnEnable();
            Fit();
        }

        protected override void OnRectTransformDimensionsChange()
        {
            Fit();
        }

        /// <summary>Set while the rect is being written: every write calls back into this class.</summary>
        bool fitting;

        void Fit()
        {
            var rect = (RectTransform)transform;
            var parent = rect.parent as RectTransform;
            if (fitting || parent == null) return;
            float x = Mathf.Max(0f, (parent.rect.width - parent.rect.height * 16f / 9f) * 0.5f);
            float y = Mathf.Max(0f, (parent.rect.height - parent.rect.width * 9f / 16f) * 0.5f);
            var centre = new Vector2(0.5f, 0.5f);
            var size = new Vector2(-2f * x, -2f * y);
            if (rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one && rect.pivot == centre
                && (rect.sizeDelta - size).sqrMagnitude < 0.01f && rect.anchoredPosition.sqrMagnitude < 0.01f) return;

            fitting = true;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = centre;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            fitting = false;
        }
    }
}
