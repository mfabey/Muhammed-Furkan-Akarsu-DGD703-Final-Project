using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Splash screen: the logo comes on with scale and alpha on its LCD, the bar (Image Filled / Horizontal) runs
    /// station by station while the main menu loads in the background, the last station lights, the doors close,
    /// the screen goes black and the menu opens.
    /// </summary>
    public class SplashController : MonoBehaviour
    {
        [SerializeField] LcdBoard logoBoard;
        [SerializeField] LcdBoard loadingBoard;
        [SerializeField] RectTransform logo;
        [SerializeField] CanvasGroup logoGroup;
        [SerializeField] Image bandFill;
        [Tooltip("The gaps of the bar, left to right; the last one is the end of the line.")]
        [SerializeField] Image[] stations;
        [SerializeField] TMP_Text percentText;
        [SerializeField] LcdBoard statusRow;
        [SerializeField] TMP_Text statusText;
        [SerializeField] DoorWings doors;
        [SerializeField] CanvasGroup fader;
        [SerializeField] int steps = 8;
        [SerializeField] float stepHold = 0.3f;

        /// <summary>Seconds of the closing doors and of the black fade after them.</summary>
        public const float FadeOutTime = 0.2f;
        const float LogoFrom = 0.92f;

        /// <summary>0..1, how far the bar has been asked to go. The flow test reads it.</summary>
        public float Progress { get; private set; }
        public float LogoAlpha { get { return logoGroup.alpha; } }
        public float LogoScale { get { return logo.localScale.x; } }

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameSettings.Apply();
            bandFill.fillAmount = 0f;
            fader.alpha = 0f;
            logoGroup.alpha = 0f;
            logo.localScale = Vector3.one * LogoFrom;
            statusText.text = Loc.T("splash.status");

            // The first frames of the application can be very long; wait for them so the animation is not skipped.
            yield return null;
            yield return null;
            logoBoard.Show();
            loadingBoard.Show(0.08f);
            statusRow.Snap(true);
            // Lighting the boards for the first time can stall a frame; the logo starts after it, or it would jump to the end.
            yield return new WaitForSecondsRealtime(0.1f);
            yield return null;
            logo.DOScale(1f, 0.45f).SetDelay(0.1f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
            logoGroup.DOFade(1f, 0.45f).SetDelay(0.1f).SetEase(Ease.OutSine).SetUpdate(true).SetLink(gameObject);
            yield return new WaitForSecondsRealtime(0.6f);

            AsyncOperation loading = SceneManager.LoadSceneAsync(SceneFlow.MainMenu);
            loading.allowSceneActivation = false;
            for (int step = 1; step <= steps; step++)
            {
                float target = step / (float)steps;
                // Unity reports 0.9 when a scene is loaded and waits for activation.
                while (loading.progress / 0.9f < target - 0.001f) yield return null;
                Progress = target;
                bandFill.DOFillAmount(target, 0.25f).SetEase(Ease.Linear).SetUpdate(true).SetLink(gameObject);
                yield return new WaitForSecondsRealtime(stepHold);
            }

            // Full: the doors are about to open.
            statusText.text = Loc.T("splash.opening");
            statusRow.Snap(false);
            statusRow.Show();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return doors.Close().WaitForCompletion();
            yield return fader.DOFade(1f, FadeOutTime).SetEase(Ease.InSine).SetUpdate(true).SetLink(gameObject).WaitForCompletion();
            yield return null;   // one black frame before the switch
            loading.allowSceneActivation = true;
        }

        /// <summary>The stations and the percent follow what the bar really shows.</summary>
        void LateUpdate()
        {
            float amount = bandFill.fillAmount;
            percentText.text = UiFormat.Percent(amount);
            for (int i = 0; i < stations.Length; i++)
            {
                bool passed = amount >= (i + 1f) / stations.Length - 0.001f;
                stations[i].color = passed ? UiPalette.Green : i == stations.Length - 1 ? UiPalette.Unlit : UiPalette.Black;
            }
        }
    }
}
