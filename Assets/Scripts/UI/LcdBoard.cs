using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// A board of the interface: an LCD that lights band by band (PowerOn), the settings box that comes down (Drop),
    /// the ability buttons that rise (Rise) or the warning box that slides in from the right (Slide).
    /// Closing is about twice as fast as opening. Rows can appear one after the other (RowReveal).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class LcdBoard : MonoBehaviour
    {
        [SerializeField] LcdMotion motion = LcdMotion.PowerOn;
        [SerializeField] bool openAtStart;
        [SerializeField] float startDelay;
        [Tooltip("Rows that appear one by one after the board is lit.")]
        [SerializeField] CanvasGroup[] rows;
        [SerializeField] float rowDelay = 0.2f;
        [SerializeField] float rowStep = 0.02f;

        const float RowLimit = 0.16f;

        RectTransform rect;
        CanvasGroup group;
        RectMask2D mask;
        Vector2 rest;
        bool ready;
        Sequence sequence;

        public bool IsOpen { get; private set; }
        /// <summary>True while the opening or closing movement runs.</summary>
        public bool IsMoving { get { return sequence != null && sequence.IsActive() && sequence.IsPlaying(); } }
        /// <summary>How many times the board has been opened. The flow test reads it.</summary>
        public int ShowCount { get; private set; }
        public LcdMotion Kind { get { return motion; } }

        void Awake() { Prepare(); }

        void Prepare()
        {
            if (ready) return;
            ready = true;
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            rest = rect.anchoredPosition;
            if (motion == LcdMotion.PowerOn)
            {
                mask = GetComponent<RectMask2D>();
                if (mask == null) mask = gameObject.AddComponent<RectMask2D>();
            }
            SetVisible(false);
        }

        System.Collections.IEnumerator Start()
        {
            if (!openAtStart) yield break;
            // The first frames after a scene load can be very long; wait for them so the movement is not skipped.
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

        /// <summary>Hides the lower part of the LCD: 1 shows everything, 0 nothing.</summary>
        void Lit(float share)
        {
            if (mask != null) mask.padding = new Vector4(0f, rect.rect.height * (1f - share), 0f, 0f);
        }

        void StopTweens()
        {
            if (sequence != null && sequence.IsActive()) sequence.Kill();
            sequence = null;
            rect.anchoredPosition = rest;
            Lit(1f);
            ShowRows(true);
        }

        void ShowRows(bool visible)
        {
            if (rows == null) return;
            foreach (CanvasGroup row in rows) if (row != null) row.alpha = visible ? 1f : 0f;
        }

        public void Show(float delay = 0f)
        {
            Prepare();
            StopTweens();
            IsOpen = true;
            ShowCount++;
            group.alpha = 0f;
            group.interactable = true;
            group.blocksRaycasts = true;
            ShowRows(false);

            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (delay > 0f) sequence.AppendInterval(delay);
            sequence.AppendCallback(() => group.alpha = 1f);
            switch (motion)
            {
                case LcdMotion.PowerOn:
                    if (Motion.Reduced) break;
                    Lit(0f);
                    sequence.Append(Motion.Progress(Motion.PowerOnTime, t => Lit(Motion.Stepped(t))));
                    break;
                case LcdMotion.Drop:
                    rect.anchoredPosition = rest + new Vector2(0f, 60f);
                    sequence.Append(rect.DOAnchorPos(rest, 0.34f).SetEase(Ease.OutQuart));
                    break;
                case LcdMotion.Rise:
                    rect.anchoredPosition = rest + new Vector2(0f, -40f);
                    sequence.Append(rect.DOAnchorPos(rest, 0.32f).SetEase(Ease.OutCirc));
                    break;
                case LcdMotion.Slide:
                    rect.anchoredPosition = rest + new Vector2(rect.rect.width + 80f, 0f);
                    sequence.Append(rect.DOAnchorPos(rest, 0.26f).SetEase(Ease.OutCubic));
                    break;
            }
            if (rows == null || rows.Length == 0) return;
            float opening = sequence.Duration(false);
            float at = delay + Mathf.Max(rowDelay, 0f);
            for (int i = 0; i < rows.Length; i++)
            {
                CanvasGroup row = rows[i];
                if (row == null) continue;
                float wait = Mathf.Min(i * rowStep, RowLimit);
                sequence.InsertCallback(at + wait, () => row.alpha = 1f);
            }
            if (opening <= 0f) ShowRows(true);
        }

        /// <summary>Jumps to the end of a running opening movement (a skipped entrance).</summary>
        public void Finish()
        {
            if (sequence != null && sequence.IsActive()) sequence.Complete(true);
            ShowRows(IsOpen);
        }

        public void Hide()
        {
            Prepare();
            bool wasVisible = group.alpha > 0f;
            StopTweens();
            IsOpen = false;
            group.interactable = false;
            group.blocksRaycasts = false;
            if (!wasVisible) { group.alpha = 0f; return; }
            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            switch (motion)
            {
                case LcdMotion.PowerOn: if (!Motion.Reduced) sequence.Append(Motion.Progress(Motion.PowerOffTime, t => Lit(1f - Motion.Stepped(t)))); break;
                case LcdMotion.Drop: sequence.Append(rect.DOAnchorPos(rest + new Vector2(0f, rect.rect.height + 140f), 0.17f).SetEase(Ease.InCubic)); break;
                case LcdMotion.Rise: sequence.Append(rect.DOAnchorPos(rest + new Vector2(0f, -40f), 0.12f).SetEase(Ease.InQuad)); break;
                case LcdMotion.Slide: sequence.Append(rect.DOAnchorPos(rest + new Vector2(rect.rect.width + 80f, 0f), 0.13f).SetEase(Ease.InQuad)); break;
            }
            sequence.AppendCallback(() =>
            {
                group.alpha = 0f;
                rect.anchoredPosition = rest;
                Lit(1f);
            });
        }

        /// <summary>Shows or hides at once, without movement (the HUD goes dark the moment the game pauses).</summary>
        public void Snap(bool open)
        {
            Prepare();
            StopTweens();
            IsOpen = open;
            SetVisible(open);
        }
    }
}
