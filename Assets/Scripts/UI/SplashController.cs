using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MetroKapisi.UI
{
    /// <summary>
    /// Splash screen: the line band runs from the last station to this one while the main menu loads in the background.
    /// The band grows by its width (not fillAmount) so its pointed tip stays whole; at the end the track punches.
    /// </summary>
    public class SplashController : MonoBehaviour
    {
        [SerializeField] RectTransform bandTrack;
        [SerializeField] RectTransform bandFill;
        [SerializeField] TMP_Text percentText;
        [SerializeField] int steps = 5;
        [SerializeField] float stepHold = 0.42f;

        float shownPercent;

        /// <summary>0..1, how far the band has been asked to go. The flow test reads it.</summary>
        public float Progress { get; private set; }

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameSettings.Apply();
            float bandHeight = bandFill.sizeDelta.y;
            bandFill.sizeDelta = new Vector2(bandHeight, bandHeight);
            ShowPercent(0f);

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
            loading.allowSceneActivation = true;
        }

        void SetProgress(float progress)
        {
            Progress = progress;
            float height = bandFill.sizeDelta.y;
            float trackWidth = bandTrack.rect.width;
            bandFill.DOSizeDelta(new Vector2(height + (trackWidth - height) * progress, height), 0.25f)
                .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            DOTween.To(() => shownPercent, ShowPercent, progress, 0.25f).SetUpdate(true).SetLink(gameObject);
        }

        void ShowPercent(float value)
        {
            shownPercent = value;
            if (percentText != null) percentText.text = UiFormat.Percent(value);
        }
    }
}
