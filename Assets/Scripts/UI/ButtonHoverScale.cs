using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MetroKapisi.UI
{
    /// <summary>Juice: the button grows a little while the pointer is over it.</summary>
    public class ButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] float hoverScale = 1.08f;
        [SerializeField] float duration = 0.15f;

        public bool IsHovered { get; private set; }

        public void OnPointerEnter(PointerEventData eventData)
        {
            IsHovered = true;
            ScaleTo(hoverScale);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            IsHovered = false;
            ScaleTo(1f);
        }

        void OnDisable()
        {
            IsHovered = false;
            DOTween.Kill(gameObject);
            transform.localScale = Vector3.one;
        }

        void ScaleTo(float target)
        {
            DOTween.Kill(gameObject);
            transform.DOScale(target, duration).SetEase(Ease.OutQuad)
                .SetId(gameObject).SetUpdate(true).SetLink(gameObject);
        }
    }
}
