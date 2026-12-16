using DG.Tweening;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Juice: a hanging sign board drops from the ceiling and swings once (BoardDrop in the motion table).
    /// Opening and closing a board replaces the old "window over a dimmed screen": nothing is dimmed.
    /// Needs a CanvasGroup on the same object.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class BoardDrop : MonoBehaviour
    {
        [SerializeField] bool openAtStart;
        [SerializeField] float startDelay;
        [Tooltip("How far above its place the board starts (negative: it rises from below).")]
        [SerializeField] float offset = 60f;
        [Tooltip("Degrees of the first swing; 0 for a board that stands on legs.")]
        [SerializeField] float swing = 2.5f;
        [Tooltip("Above 0: the board also grows from this scale and fades in (and leaves faster). 0: it only drops.")]
        [SerializeField] float popScale;

        public const float ClosePopTime = 0.15f;

        RectTransform rect;
        CanvasGroup group;
        float restY;
        bool ready;
        Sequence sequence;

        public bool IsOpen { get; private set; }

        /// <summary>True while the drop animation is still running.</summary>
        public bool IsMoving { get { return sequence != null && sequence.IsActive() && sequence.IsPlaying(); } }

        /// <summary>How many times the board has been opened. The flow test reads it.</summary>
        public int ShowCount { get; private set; }

        void Awake() { Prepare(); }

        void Prepare()
        {
            if (ready) return;
            ready = true;
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            restY = rect.anchoredPosition.y;
            SetVisible(false);
        }

        System.Collections.IEnumerator Start()
        {
            if (!openAtStart) yield break;
            // The first frames after a scene load can be very long; wait for them so the drop is not skipped.
            yield return null;
            yield return null;
            if (!IsOpen) Show(startDelay);
        }

        void SetVisible(bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }

        void StopTweens()
        {
            if (sequence != null && sequence.IsActive()) sequence.Kill();
            sequence = null;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, restY);
            rect.localEulerAngles = Vector3.zero;
            // Only a popping board owns its scale; the title board of the menu breathes with its own.
            if (popScale > 0f) rect.localScale = Vector3.one;
        }

        public void Show(float delay = 0f)
        {
            Prepare();
            StopTweens();
            IsOpen = true;
            ShowCount++;
            // Start pose: above its place and tilted. The board stays invisible until its turn comes.
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, restY + offset);
            rect.localEulerAngles = new Vector3(0f, 0f, swing);
            SetVisible(delay <= 0f);
            if (popScale > 0f)
            {
                rect.localScale = Vector3.one * popScale;
                group.alpha = 0f;
            }
            // SetUpdate(true): boards also move while the game is paused (Time.timeScale 0).
            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (delay > 0f)
            {
                sequence.AppendInterval(delay);
                sequence.AppendCallback(() =>
                {
                    SetVisible(true);
                    if (popScale > 0f) group.alpha = 0f;
                });
            }
            sequence.Append(rect.DOAnchorPosY(restY, 0.35f).SetEase(Ease.OutBack));
            if (popScale > 0f)
            {
                sequence.Join(rect.DOScale(1f, 0.35f).SetEase(Ease.OutBack));
                sequence.Join(group.DOFade(1f, 0.25f).SetEase(Ease.OutQuad));
            }
            if (swing != 0f) sequence.Join(rect.DOLocalRotate(Vector3.zero, 0.6f).SetEase(Ease.OutElastic));
        }

        public void Hide()
        {
            Prepare();
            bool wasVisible = group.alpha > 0f;
            StopTweens();
            IsOpen = false;
            group.interactable = false;
            group.blocksRaycasts = false;
            if (!wasVisible) return;
            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (popScale > 0f)
            {
                // Closing is clearly quicker than opening.
                sequence.Append(rect.DOAnchorPosY(restY + offset, ClosePopTime).SetEase(Ease.InQuad));
                sequence.Join(rect.DOScale(popScale, ClosePopTime).SetEase(Ease.InQuad));
                sequence.Join(group.DOFade(0f, ClosePopTime).SetEase(Ease.InQuad));
            }
            else sequence.Append(rect.DOAnchorPosY(restY + offset, 0.2f).SetEase(Ease.InQuad));
            sequence.AppendCallback(() =>
            {
                SetVisible(false);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, restY);
                if (popScale > 0f) rect.localScale = Vector3.one;
            });
        }

        /// <summary>Shows or hides at once, without animation.</summary>
        public void Snap(bool open)
        {
            Prepare();
            StopTweens();
            IsOpen = open;
            SetVisible(open);
        }
    }
}
