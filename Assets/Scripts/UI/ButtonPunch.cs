using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>Juice: the button punches its scale on every click and its label flickers once, like a lightbox tube.</summary>
    public class ButtonPunch : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] float strength = 0.06f;
        [SerializeField] float duration = 0.22f;

        Tween punch, flicker;

        /// <summary>How many times the punch has played. The flow test reads it.</summary>
        public int PunchCount { get; private set; }

        void Awake()
        {
            var button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(Play);
        }

        public void Play()
        {
            PunchCount++;
            if (punch != null && punch.IsActive()) punch.Kill();
            transform.localScale = Vector3.one;
            // SetUpdate(true): the pause menu runs with Time.timeScale 0.
            punch = transform.DOPunchScale(Vector3.one * strength, duration, 8, 0.6f).SetUpdate(true).SetLink(gameObject);
            if (label == null) return;
            if (flicker != null && flicker.IsActive()) flicker.Kill(true);
            flicker = label.DOFade(0.3f, 0.033f).SetLoops(2, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject);
        }
    }
}
