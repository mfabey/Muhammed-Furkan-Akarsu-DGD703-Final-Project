using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>Selects the button under the mouse, so mouse and keyboard never light two buttons at the same time.</summary>
    public class ButtonHoverSelect : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            var selectable = GetComponent<Selectable>();
            if (selectable == null || !selectable.IsInteractable() || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
