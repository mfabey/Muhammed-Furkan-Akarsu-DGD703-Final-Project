using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The scrolling LED line under the departure box. It is only on screen when something happens: the strip opens,
    /// the words run in from the right at a fixed speed, stay long enough to be read, run out to the left and the strip closes.
    /// Lines that arrive meanwhile wait their turn.
    /// </summary>
    public class BannerSign : MonoBehaviour
    {
        [SerializeField] TMP_Text message;
        [SerializeField] float height = 48f;
        [SerializeField] float padding = 16f;
        [Tooltip("Pixels per second of the running words.")]
        [SerializeField] float speed = 240f;
        [SerializeField] float showTime = 2.5f;
        [SerializeField] float shortestRest = 1.2f;

        const int Waiting = 3;

        readonly Queue<KeyValuePair<string, string>> queue = new Queue<KeyValuePair<string, string>>();
        Sequence sequence;

        public int ShowCount { get; private set; }
        public bool IsShowing { get { return sequence != null && sequence.IsActive(); } }
        /// <summary>The line on the strip. The flow test reads it.</summary>
        public string Line { get { return message.text; } }

        RectTransform Strip { get { return (RectTransform)transform; } }

        void Awake() { Close(); }

        /// <summary>kind is the class of the game event: iyi, uyari, kusursuz or empty.</summary>
        public void Show(string line, string kind)
        {
            if (string.IsNullOrEmpty(line)) return;
            // Old news is worth less than new news: a long queue drops its oldest line.
            if (queue.Count >= Waiting) queue.Dequeue();
            queue.Enqueue(new KeyValuePair<string, string>(line, kind ?? ""));
            if (!IsShowing) Next();
        }

        void Next()
        {
            if (queue.Count == 0) { Close(); return; }
            KeyValuePair<string, string> item = queue.Dequeue();
            ShowCount++;
            message.text = item.Key;
            message.color = item.Value == "uyari" ? UiPalette.Red : item.Value == "kusursuz" ? UiPalette.Yellow : UiPalette.Green;

            RectTransform strip = Strip, words = message.rectTransform;
            float width = message.GetPreferredValues(item.Key).x;
            words.sizeDelta = new Vector2(width + 4f, height);
            float room = strip.rect.width - padding * 2f;
            float start = strip.rect.width;
            // A short line rests in the middle (and leaves to the left later); a long one runs until its end has been seen.
            float rest = width <= room ? (strip.rect.width - width) * 0.5f : strip.rect.width - padding - width;
            float run = (start - rest) / speed;
            // Calmer motion: the words stand still, centred, and a long line is made to fit.
            message.enableAutoSizing = Motion.Reduced && width > room;
            if (Motion.Reduced)
            {
                words.sizeDelta = new Vector2(Mathf.Min(width + 4f, room), height);
                rest = start = (strip.rect.width - words.sizeDelta.x) * 0.5f;
                run = 0f;
            }

            strip.sizeDelta = new Vector2(strip.sizeDelta.x, 0f);
            words.anchoredPosition = new Vector2(start, words.anchoredPosition.y);
            // SetUpdate(true): the strip also finishes while the game is slowed down or stopped.
            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            sequence.Append(strip.DOSizeDelta(new Vector2(strip.sizeDelta.x, height), 0.12f).SetEase(Ease.OutCubic));
            sequence.Join(words.DOAnchorPosX(rest, run).SetEase(Ease.Linear));
            // The words leave to the left before the strip closes, also a short line that rested in the middle.
            float exit = Motion.Reduced ? 0f : Motion.BannerExitTime;
            sequence.AppendInterval(Mathf.Max(shortestRest, showTime - run - exit));
            if (exit > 0f) sequence.Append(words.DOAnchorPosX(-words.sizeDelta.x - padding, exit).SetEase(Ease.InQuad));
            sequence.Append(strip.DOSizeDelta(new Vector2(strip.sizeDelta.x, 0f), 0.09f).SetEase(Ease.InQuad));
            sequence.OnComplete(() => { sequence = null; Next(); });
        }

        void Close() { Strip.sizeDelta = new Vector2(Strip.sizeDelta.x, 0f); }

        /// <summary>Removes the strip and the waiting lines at once (pause and result boards use the screen).</summary>
        public void Clear()
        {
            queue.Clear();
            if (sequence != null && sequence.IsActive()) sequence.Kill();
            sequence = null;
            Close();
        }
    }
}
