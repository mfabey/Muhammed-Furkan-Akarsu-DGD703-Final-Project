using UnityEngine;
using UnityEngine.InputSystem.UI;

namespace MetroKapisi.UI
{
    /// <summary>Makes sure the UI input module has its default pointer and navigation actions.</summary>
    [RequireComponent(typeof(InputSystemUIInputModule))]
    public class UiInputSetup : MonoBehaviour
    {
        void Awake()
        {
            var module = GetComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null) module.AssignDefaultActions();
        }
    }
}
