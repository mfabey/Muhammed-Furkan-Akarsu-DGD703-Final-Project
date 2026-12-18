using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The look of an on/off switch: two framed windows. The green block slides under the chosen word.
    /// Left and right choose a window, a click or Enter changes it.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public class SwitchPlate : MonoBehaviour, IMoveHandler
    {
        [SerializeField] RectTransform block;
        [SerializeField] TMP_Text offText;
        [SerializeField] TMP_Text onText;
        [SerializeField] Material lightInk;
        [SerializeField] Material darkInk;
        [SerializeField] AudioClip clickSound;
        [SerializeField] float offX = 4f;
        [SerializeField] float onX = 110f;

        Toggle toggle;
        AudioSource source;

        public Toggle Toggle { get { return toggle != null ? toggle : toggle = GetComponent<Toggle>(); } }

        void Awake()
        {
            source = GetComponent<AudioSource>();
            Toggle.onValueChanged.AddListener(on =>
            {
                Draw(on, true);
                if (source != null && clickSound != null) source.PlayOneShot(clickSound);
            });
            Draw(Toggle.isOn, false);
        }

        public void OnMove(AxisEventData data)
        {
            if (!Toggle.IsInteractable()) return;
            if (data.moveDir == MoveDirection.Left) Toggle.isOn = false;
            else if (data.moveDir == MoveDirection.Right) Toggle.isOn = true;
        }

        /// <summary>Shows a stored value: no event, no animation.</summary>
        public void Set(bool on)
        {
            Toggle.SetIsOnWithoutNotify(on);
            Draw(on, false);
        }

        void Draw(bool on, bool animate)
        {
            float x = on ? onX : offX;
            block.DOKill();
            if (animate) block.DOAnchorPosX(x, 0.13f).SetEase(Ease.OutExpo).SetUpdate(true).SetLink(gameObject);
            else block.anchoredPosition = new Vector2(x, block.anchoredPosition.y);
            Ink(onText, on);
            Ink(offText, !on);
        }

        /// <summary>Dark ink on the block, white letters on the dark window.</summary>
        void Ink(TMP_Text text, bool onBlock)
        {
            text.color = onBlock ? UiPalette.Black : UiPalette.White;
            text.fontSharedMaterial = onBlock ? darkInk : lightInk;
        }
    }
}
