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
        [SerializeField] TMP_Text japanese;
        [SerializeField] TMP_Text turkish;
        [SerializeField] float hold = 1.6f;
        [SerializeField] float hiddenY = 16f;
        [SerializeField] float padding = 36f;
        [SerializeField] float minWidth = 240f;
        [Tooltip("Wider than this and the banner would touch the boards at 16:10.")]
        [SerializeField] float maxWidth = 420f;

        RectTransform rect;
        CanvasGroup group;
        float restY, japaneseSize, turkishSize;
        Sequence sequence;

        public int ShowCount { get; private set; }
        public bool IsShowing { get { return sequence != null && sequence.IsActive(); } }

        void Awake()
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            restY = rect.anchoredPosition.y;
            japaneseSize = japanese.fontSize;
            turkishSize = turkish.fontSize;
            group.alpha = 0f;
        }

        /// <summary>kind is the class of the game event: iyi, uyari, kusursuz or empty.</summary>
        public void Show(string japaneseLine, string turkishLine, string kind)
        {
            Clear();
            ShowCount++;
            japanese.text = japaneseLine;
            turkish.text = turkishLine;
            japanese.color = kind == "uyari" ? UiPalette.Red : UiPalette.Black;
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

        /// <summary>The plate is as wide as its longest line; lines that would not fit get a smaller size.</summary>
        void Fit()
        {
            float inner = maxWidth - padding * 2f;
            japanese.fontSize = japaneseSize;
            turkish.fontSize = turkishSize;
            float japaneseWidth = japanese.GetPreferredValues(japanese.text).x;
            if (japaneseWidth > inner) { japanese.fontSize = japaneseSize * inner / japaneseWidth; japaneseWidth = inner; }
            float turkishWidth = turkish.GetPreferredValues(turkish.text).x;
            if (turkishWidth > inner) { turkish.fontSize = turkishSize * inner / turkishWidth; turkishWidth = inner; }
            float width = Mathf.Clamp(Mathf.Max(japaneseWidth, turkishWidth) + padding * 2f, minWidth, maxWidth);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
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
