using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Sprite Swap changes only the button art. This script changes the label with it:
    /// black while the button is pressed (the pressed art is green), faded when the button is disabled.
    /// </summary>
    public class ButtonLabelTint : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        [SerializeField] TMP_Text[] labels;
        [SerializeField] float disabledAlpha = 0.3f;

        const float SubmitFlash = 0.1f;   // same length as the pressed flash a Button shows on Enter

        Selectable selectable;
        bool pressed, wasInteractable = true;
        float submitUntil = -1f;

        void Awake() { selectable = GetComponent<Selectable>(); }

        void OnEnable()
        {
            pressed = false;
            submitUntil = -1f;
            Apply();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            pressed = true;
            Apply();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
            Apply();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            submitUntil = Time.unscaledTime + SubmitFlash;
            Apply();
        }

        void Update()
        {
            bool interactable = selectable == null || selectable.IsInteractable();
            bool flashOver = submitUntil >= 0f && Time.unscaledTime > submitUntil;
            if (flashOver) submitUntil = -1f;
            if (flashOver || interactable != wasInteractable) Apply();
        }

        void Apply()
        {
            wasInteractable = selectable == null || selectable.IsInteractable();
            Color color = wasInteractable && (pressed || submitUntil >= 0f) ? UiPalette.Black : UiPalette.White;
            color.a = wasInteractable ? 1f : disabledAlpha;
            foreach (TMP_Text label in labels)
                if (label != null) label.color = color;
        }
    }
}
