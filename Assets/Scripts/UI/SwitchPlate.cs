using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The look of an on/off switch: a sign plate with two windows. The block slides under the chosen word,
    /// white under "Off" and line green under "On".
    /// A choice between two equals (the language) keeps the green block on both sides.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public class SwitchPlate : MonoBehaviour
    {
        [SerializeField] RectTransform block;
        [SerializeField] TMP_Text offText;
        [SerializeField] TMP_Text onText;
        [SerializeField] Material lightInk;
        [SerializeField] Material darkInk;
        [SerializeField] AudioClip clickSound;
        [SerializeField] float offX = 4f;
        [SerializeField] float onX = 110f;
        [SerializeField] bool alwaysLit;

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
            if (animate) block.DOAnchorPosX(x, 0.12f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            else block.anchoredPosition = new Vector2(x, block.anchoredPosition.y);
            block.GetComponent<Image>().color = on || alwaysLit ? UiPalette.Green : UiPalette.White;
            Ink(onText, on);
            Ink(offText, !on);
        }

        /// <summary>Dark ink on the block, white letters on the black window.</summary>
        void Ink(TMP_Text text, bool onBlock)
        {
            text.color = onBlock ? UiPalette.Black : UiPalette.White;
            text.fontSharedMaterial = onBlock ? darkInk : lightInk;
        }
    }
}
