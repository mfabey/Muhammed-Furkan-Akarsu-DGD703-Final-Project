using DG.Tweening;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>Juice: the title slowly breathes in and out (scale loop with Yoyo).</summary>
    public class TitleBreathing : MonoBehaviour
    {
        [SerializeField] float maxScale = 1.03f;
        [SerializeField] float halfPeriod = 1.6f;

        void OnEnable()
        {
            transform.localScale = Vector3.one;
            transform.DOScale(maxScale, halfPeriod).SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
    }
}
