using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>Juice: the button punches its scale every time it is clicked.</summary>
    [RequireComponent(typeof(Button))]
    public class ButtonPunch : MonoBehaviour
    {
        [SerializeField] float strength = 0.18f;
        [SerializeField] float duration = 0.3f;
        [SerializeField] int vibrato = 8;

        /// <summary>How many punches were played (read by the automatic flow test).</summary>
        public int PunchCount { get; private set; }

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Punch);
        }

        public void Punch()
        {
            // Finish any running scale tween on this button first so punches never stack up.
            DOTween.Kill(gameObject, true);
            transform.DOPunchScale(Vector3.one * strength, duration, vibrato, 0.6f)
                .SetId(gameObject).SetUpdate(true).SetLink(gameObject);
            PunchCount++;
        }
    }
}
