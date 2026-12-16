using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>Lights the green band under a settings cell while its control (or its open list) has the focus.</summary>
    public class FocusBand : MonoBehaviour
    {
        [SerializeField] Image band;

        public bool IsLit { get { return band.enabled; } }

        void LateUpdate()
        {
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            band.enabled = selected != null && selected.transform.IsChildOf(transform);
        }
    }
}
