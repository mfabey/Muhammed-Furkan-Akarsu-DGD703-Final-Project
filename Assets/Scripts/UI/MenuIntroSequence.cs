using DG.Tweening;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>Juice: when the menu opens, the buttons slide and fade in one after another.</summary>
    public class MenuIntroSequence : MonoBehaviour
    {
        [SerializeField] RectTransform[] items = new RectTransform[0];
        [SerializeField] float startDelay = 0.25f;
        [SerializeField] float stagger = 0.12f;
        [SerializeField] float duration = 0.45f;
        [SerializeField] float offsetY = -70f;

        public bool IsComplete { get; private set; }

        void Start()
        {
            var sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            for (int i = 0; i < items.Length; i++)
            {
                RectTransform item = items[i];
                CanvasGroup group = item.GetComponent<CanvasGroup>();
                Vector2 restPosition = item.anchoredPosition;
                float startTime = startDelay + i * stagger;

                item.anchoredPosition = restPosition + new Vector2(0f, offsetY);
                sequence.Insert(startTime, item.DOAnchorPos(restPosition, duration).SetEase(Ease.OutBack));
                if (group != null)
                {
                    group.alpha = 0f;
                    sequence.Insert(startTime, group.DOFade(1f, duration * 0.8f));
                }
            }
            sequence.OnComplete(() => IsComplete = true);
        }
    }
}
