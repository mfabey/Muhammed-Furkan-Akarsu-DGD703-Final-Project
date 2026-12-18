using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// One round door button of the HUD (push, kick or whistle). A green ring means ready; while it cools down the
    /// ring fills again from the game's own timer. Using it presses the button 3 px in.
    /// </summary>
    public class AbilityButton : MonoBehaviour
    {
        [Tooltip("Face and icon; faded while the skill cannot be used.")]
        [SerializeField] CanvasGroup face;
        [Tooltip("Green ring, Filled / Radial 360, over the unlit ring.")]
        [SerializeField] Image ring;
        [SerializeField] float notReadyAlpha = 0.45f;

        Sequence press;
        Vector2 rest;
        bool ready = true, started;
        float lastWait;

        public bool IsReady { get { return ready; } }
        public int PressCount { get; private set; }

        RectTransform Body { get { return (RectTransform)transform; } }

        void Prepare()
        {
            if (started) return;
            started = true;
            rest = Body.anchoredPosition;
        }

        public void Press()
        {
            Prepare();
            PressCount++;
            if (press != null && press.IsActive()) press.Kill();
            press = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            press.Append(Body.DOScale(0.96f, 0.045f).SetEase(Ease.InQuad));
            press.Join(Body.DOAnchorPosY(rest.y - 3f, 0.045f).SetEase(Ease.InQuad));
            press.Append(Body.DOScale(1f, 0.09f).SetEase(Ease.OutQuad));
            press.Join(Body.DOAnchorPosY(rest.y, 0.09f).SetEase(Ease.OutQuad));
        }

        /// <summary>wait and length are the cooldown in seconds; a jump of wait means the skill was just used.</summary>
        public void SetState(float wait, float length, bool enoughEnergy)
        {
            Prepare();
            if (wait > lastWait + 0.5f) Press();
            lastWait = wait;

            bool cooling = wait > 0f;
            bool now = !cooling && enoughEnergy;
            ring.fillAmount = cooling ? Mathf.Clamp01(1f - wait / Mathf.Max(0.01f, length)) : enoughEnergy ? 1f : 0f;
            ring.color = cooling ? UiPalette.SteelLow : UiPalette.Green;
            face.alpha = now ? 1f : notReadyAlpha;
            if (now && !ready)
            {
                // One settling step instead of an endless breathing.
                ring.rectTransform.DOKill();
                ring.rectTransform.localScale = Vector3.one * 1.15f;
                ring.rectTransform.DOScale(1f, 0.16f).SetEase(Ease.OutSine).SetUpdate(true).SetLink(gameObject);
            }
            ready = now;
        }
    }
}
