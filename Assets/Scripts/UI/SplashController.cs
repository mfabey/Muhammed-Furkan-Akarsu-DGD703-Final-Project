using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>Splash screen: the logo fades in, the loading bar fills, punches, then the main menu loads.</summary>
    public class SplashController : MonoBehaviour
    {
        [SerializeField] CanvasGroup logoGroup;
        [SerializeField] RectTransform logo;
        [SerializeField] Image fillImage;
        [SerializeField] RectTransform loadingBar;
        [SerializeField] Text loadingText;
        [SerializeField] float fillDuration = 2.2f;

        void Start()
        {
            Time.timeScale = 1f;
            GameSettings.Apply();
            fillImage.fillAmount = 0f;
            logoGroup.alpha = 0f;
            logo.localScale = Vector3.one * 0.85f;

            var sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            sequence.Append(logoGroup.DOFade(1f, 0.6f));
            sequence.Join(logo.DOScale(1f, 0.6f).SetEase(Ease.OutBack));
            sequence.Append(fillImage.DOFillAmount(1f, fillDuration).SetEase(Ease.InOutQuad).OnUpdate(ShowProgress));
            sequence.Append(loadingBar.DOPunchScale(Vector3.one * 0.12f, 0.35f, 8, 0.7f));
            sequence.AppendInterval(0.25f);
            sequence.OnComplete(() => SceneManager.LoadScene(SceneFlow.MainMenu));
        }

        void ShowProgress()
        {
            if (loadingText != null) loadingText.text = "Yükleniyor  %" + Mathf.RoundToInt(fillImage.fillAmount * 100f);
        }
    }
}
