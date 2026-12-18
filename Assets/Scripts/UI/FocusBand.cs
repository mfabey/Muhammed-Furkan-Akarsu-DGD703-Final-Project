using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>Lights the row of the control that has the focus: a darker ground with a green bar on its left.</summary>
    public class FocusBand : MonoBehaviour
    {
        [SerializeField] Image band;

        public bool IsLit { get { return band.gameObject.activeSelf; } }

        void LateUpdate()
        {
            EventSystem events = EventSystem.current;
            GameObject selected = events != null ? events.currentSelectedGameObject : null;
            bool lit = selected != null && selected.transform.IsChildOf(transform);
            if (band.gameObject.activeSelf != lit) band.gameObject.SetActive(lit);
        }
    }
}
