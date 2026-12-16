using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Splash screen: the line band runs from the last station to this one while the main menu loads in the background.
    /// The band is a Filled/Horizontal image; its pointed tip is a separate object that rides on the end of the fill,
    /// so it stays whole. When the bar is full the track punches, the screen fades to black and the menu opens.
    /// </summary>
    public class SplashController : MonoBehaviour
    {
        [SerializeField] RectTransform bandTrack;
        [SerializeField] Image bandFill;
        [SerializeField] RectTransform bandTip;
        [SerializeField] TMP_Text percentText;
        [SerializeField] CanvasGroup fader;
        [SerializeField] int steps = 5;
        [SerializeField] float stepHold = 0.42f;

        /// <summary>Seconds the screen takes to turn black before the menu opens.</summary>
        public const float FadeOutTime = 0.4f;

        /// <summary>0..1, how far the band has been asked to go. The flow test reads it.</summary>
        public float Progress { get; private set; }

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameSettings.Apply();
            bandFill.fillAmount = 0f;
            fader.alpha = 0f;

            // The first frames of the application can be very long; wait for them so the animation is not skipped.
            yield return null;
            yield return null;
            yield return new WaitForSecondsRealtime(0.45f);   // the boards drop first

            AsyncOperation loading = SceneManager.LoadSceneAsync(SceneFlow.MainMenu);
            loading.allowSceneActivation = false;
            for (int step = 1; step <= steps; step++)
            {
                float target = step / (float)steps;
                // Unity reports 0.9 when a scene is loaded and waits for activation.
                while (loading.progress / 0.9f < target - 0.001f) yield return null;
                SetProgress(target);
                yield return new WaitForSecondsRealtime(stepHold);
            }
            bandTrack.DOPunchScale(Vector3.one * 0.12f, 0.3f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return fader.DOFade(1f, FadeOutTime).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(gameObject).WaitForCompletion();
            yield return null;   // one black frame before the switch
            loading.allowSceneActivation = true;
        }

        void SetProgress(float progress)
        {
            Progress = progress;
            bandFill.DOFillAmount(progress, 0.35f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>The tip and the percent follow what the bar really shows.</summary>
        void LateUpdate()
        {
            float amount = bandFill.fillAmount;
            bandTip.anchoredPosition = new Vector2(bandFill.rectTransform.rect.width * amount, bandTip.anchoredPosition.y);
            percentText.text = UiFormat.Percent(amount);
        }
    }
}
