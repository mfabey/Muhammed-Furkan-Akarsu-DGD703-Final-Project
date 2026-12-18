using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Two steel door leaves that close over the screen and open again: the change between scenes and screens.
    /// Closing takes 300 ms with a small 60 ms rebound, opening 420 ms and slows down at the end.
    /// </summary>
    public class DoorWings : MonoBehaviour
    {
        [SerializeField] RectTransform left;
        [SerializeField] RectTransform right;
        [SerializeField] bool closedAtStart;
        [Tooltip("\"reducedMotion\" of the style guide; every scene has doors, so they hand it on.")]
        [SerializeField] bool reducedMotion;

        public const float CloseTime = 0.36f, OpenTime = 0.42f;
        const float Bounce = 4f;
        const float FadeTime = 0.12f;

        Sequence sequence;

        public int CloseCount { get; private set; }
        public int OpenCount { get; private set; }
        public bool IsClosed { get; private set; }
        public bool IsMoving { get { return sequence != null && sequence.IsActive() && sequence.IsPlaying(); } }

        void Awake()
        {
            if (reducedMotion) Motion.Reduced = true;
            Snap(closedAtStart);
        }

        float Away { get { return ((RectTransform)transform).rect.width * 0.5f + 20f; } }

        void Stop()
        {
            if (sequence != null && sequence.IsActive()) sequence.Kill();
            sequence = null;
        }

        /// <summary>0 = closed, 1 = fully open.</summary>
        void Place(float open)
        {
            left.anchoredPosition = new Vector2(-Away * open, 0f);
            right.anchoredPosition = new Vector2(Away * open, 0f);
        }

        void Visible(bool on)
        {
            left.gameObject.SetActive(on);
            right.gameObject.SetActive(on);
        }

        /// <summary>Calmer motion: the closed leaves turn black and only their opacity changes.</summary>
        CanvasGroup Black()
        {
            CanvasGroup group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            foreach (Image image in GetComponentsInChildren<Image>(true)) image.color = UiPalette.Black;
            return group;
        }

        public void Snap(bool closed)
        {
            Stop();
            IsClosed = closed;
            Visible(closed);
            Place(closed ? 0f : 1f);
            if (Motion.Reduced) Black().alpha = 1f;
        }

        public Tween Close()
        {
            Stop();
            CloseCount++;
            IsClosed = true;
            Visible(true);
            Place(1f);
            float away = Away;
            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (Motion.Reduced)
            {
                Place(0f);
                CanvasGroup black = Black();
                black.alpha = 0f;
                sequence.Append(DOTween.To(() => black.alpha, v => black.alpha = v, 1f, FadeTime));
                return sequence;
            }
            sequence.Append(left.DOAnchorPosX(0f, 0.3f).SetEase(Ease.InCubic));
            sequence.Join(right.DOAnchorPosX(0f, 0.3f).SetEase(Ease.InCubic));
            // The rebound: each leaf gives back a few pixels and settles.
            sequence.Append(left.DOAnchorPosX(-Bounce, 0.03f));
            sequence.Join(right.DOAnchorPosX(Bounce, 0.03f));
            sequence.Append(left.DOAnchorPosX(0f, 0.03f));
            sequence.Join(right.DOAnchorPosX(0f, 0.03f));
            return sequence;
        }

        public Tween Open(float delay = 0f)
        {
            Stop();
            OpenCount++;
            IsClosed = false;
            Visible(true);
            Place(0f);
            float away = Away;
            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (delay > 0f) sequence.AppendInterval(delay);
            if (Motion.Reduced)
            {
                CanvasGroup black = Black();
                black.alpha = 1f;
                sequence.Append(DOTween.To(() => black.alpha, v => black.alpha = v, 0f, FadeTime));
                sequence.AppendCallback(() => Visible(false));
                return sequence;
            }
            sequence.Append(left.DOAnchorPosX(-away, OpenTime).SetEase(Ease.OutQuart));
            sequence.Join(right.DOAnchorPosX(away, OpenTime).SetEase(Ease.OutQuart));
            sequence.AppendCallback(() => Visible(false));
            return sequence;
        }
    }
}
