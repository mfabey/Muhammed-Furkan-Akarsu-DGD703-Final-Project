using DG.Tweening;
using TMPro;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Juice: the event banner (Pankart) drops from the top edge, stays, and goes back up (PankartDrop in the motion table).
    /// Only one banner is on screen; a new one replaces the old one.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class BannerSign : MonoBehaviour
    {
        [SerializeField] TMP_Text message;
        [SerializeField] float hold = 1.6f;
        [SerializeField] float hiddenY = 16f;
        [SerializeField] float padding = 30f;
        [SerializeField] float minWidth = 240f;
        [Tooltip("Wider than this and the banner would touch the boards at 16:10.")]
        [SerializeField] float maxWidth = 420f;

        RectTransform rect;
        CanvasGroup group;
        float restY;
        Sequence sequence;

        public int ShowCount { get; private set; }
        public bool IsShowing { get { return sequence != null && sequence.IsActive(); } }

        void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            restY = rect.anchoredPosition.y;
            group.alpha = 0f;
        }

        /// <summary>kind is the class of the game event: iyi, uyari, kusursuz or empty.</summary>
        public void Show(string line, string kind)
        {
            Clear();
            ShowCount++;
            message.text = line;
            message.color = kind == "uyari" ? UiPalette.Red : UiPalette.Black;
            Fit();

            group.alpha = 1f;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, hiddenY);
            // SetUpdate(true): the banner also finishes while the game is slowed down or stopped.
            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            sequence.Append(rect.DOAnchorPosY(restY, 0.25f).SetEase(Ease.OutBack));
            sequence.AppendInterval(hold);
            sequence.Append(rect.DOAnchorPosY(hiddenY, 0.2f).SetEase(Ease.InQuad));
            sequence.OnComplete(() => group.alpha = 0f);
        }

        /// <summary>The plate is as wide as its line; a line that would not fit wraps and the plate grows downwards.</summary>
        void Fit()
        {
            float inner = maxWidth - padding * 2f;
            message.textWrappingMode = TextWrappingModes.NoWrap;
            Vector2 size = message.GetPreferredValues(message.text);
            if (size.x > inner)
            {
                message.textWrappingMode = TextWrappingModes.Normal;
                size = message.GetPreferredValues(message.text, inner, 0f);
                size.x = inner;
            }
            float width = Mathf.Clamp(size.x + padding * 2f, minWidth, maxWidth);
            float height = size.y + padding * 2f;
            rect.sizeDelta = new Vector2(width, height);
            RectTransform line = message.rectTransform;
            line.anchorMin = Vector2.zero;
            line.anchorMax = Vector2.one;
            line.offsetMin = new Vector2(padding, padding * 0.5f);
            line.offsetMax = new Vector2(-padding, -padding * 0.5f);
        }

        /// <summary>Removes the banner at once (pause and result boards use its place).</summary>
        public void Clear()
        {
            if (sequence != null && sequence.IsActive()) sequence.Kill();
            sequence = null;
            group.alpha = 0f;
        }
    }
}
