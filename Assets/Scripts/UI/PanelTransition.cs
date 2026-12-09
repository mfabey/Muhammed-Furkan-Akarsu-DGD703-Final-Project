using DG.Tweening;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>Juice: a panel opens and closes with a scale pop and a fade.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PanelTransition : MonoBehaviour
    {
        [SerializeField] RectTransform window;
        [SerializeField] float duration = 0.3f;
        [SerializeField] float closedScale = 0.8f;

        CanvasGroup group;

        public bool IsOpen { get; private set; }

        CanvasGroup Group => group != null ? group : group = GetComponent<CanvasGroup>();

        public void Show()
        {
            gameObject.SetActive(true);
            DOTween.Kill(this);
            IsOpen = true;
            Group.alpha = 0f;
            Group.interactable = true;
            Group.blocksRaycasts = true;
            window.localScale = Vector3.one * closedScale;
            Group.DOFade(1f, duration).SetId(this).SetUpdate(true).SetLink(gameObject);
            window.DOScale(1f, duration).SetEase(Ease.OutBack).SetId(this).SetUpdate(true).SetLink(gameObject);
        }

        public void Hide()
        {
            DOTween.Kill(this);
            IsOpen = false;
            Group.interactable = false;
            Group.DOFade(0f, duration * 0.7f).SetId(this).SetUpdate(true).SetLink(gameObject);
            window.DOScale(closedScale, duration * 0.7f).SetEase(Ease.InBack).SetId(this).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => gameObject.SetActive(false));
        }
    }
}
