using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// A button on an LCD. The selected one is a solid line-green block with black letters, the others are a steel
    /// frame with white letters; mouse and keyboard share the same selection. Pressing pushes the button 3 px in
    /// (PressIn 45 ms) and releasing lets it back (90 ms).
    /// </summary>
    [RequireComponent(typeof(Button), typeof(AudioSource))]
    public class LcdButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        [SerializeField] Image fill;
        [SerializeField] GameObject frame;
        [SerializeField] TMP_Text[] labels;
        [SerializeField] Material lightInk;
        [SerializeField] Material darkInk;
        [SerializeField] GameObject[] onlySelected;
        [SerializeField] GameObject[] onlyUnselected;
        [Tooltip("Grows from 0.8 in 110 ms when the button gets the selection (the chip of a menu stop).")]
        [SerializeField] RectTransform grow;
        [SerializeField] AudioClip clip;

        const float Deep = 0.96f, Sink = 3f;

        Button button;
        AudioSource source;
        Sequence press;
        Vector2 rest;
        bool selected, held;

        public bool IsLit { get { return selected; } }
        /// <summary>How many times the button was pressed. The flow test reads it.</summary>
        public int PressCount { get; private set; }

        void Awake()
        {
            button = GetComponent<Button>();
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            rest = ((RectTransform)transform).anchoredPosition;
            button.onClick.AddListener(Clicked);
            Draw(false);
        }

        void OnEnable()
        {
            held = false;
            Draw(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject);
        }

        void Clicked()
        {
            PressCount++;
            if (clip != null && source.isActiveAndEnabled) source.PlayOneShot(clip, 0.8f);
        }

        /// <summary>The same press a click shows; used when a key stands for the button (Esc for Back).</summary>
        public void Play()
        {
            Clicked();
            Press(true);
        }

        public void OnSelect(BaseEventData data)
        {
            Draw(true);
            if (grow == null) return;
            grow.DOKill();
            grow.localScale = Vector3.one * 0.8f;
            grow.DOScale(1f, 0.11f).SetEase(Ease.OutExpo).SetUpdate(true).SetLink(gameObject);
        }

        public void OnDeselect(BaseEventData data)
        {
            Draw(false);
            if (grow == null || !isActiveAndEnabled) return;
            // Keep the chip for the length of the shrink; the idle look takes its place afterwards.
            Looks(true);
            grow.DOKill();
            grow.DOScale(0.8f, 0.11f).SetEase(Ease.OutExpo).SetUpdate(true).SetLink(gameObject)
                .OnComplete(() => Looks(selected));
        }

        public void OnPointerEnter(PointerEventData data)
        {
            if (button != null && button.IsInteractable() && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || !button.IsInteractable()) return;
            held = true;
            Press(false);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (!held) return;
            held = false;
            Release();
        }

        public void OnSubmit(BaseEventData data) { if (button.IsInteractable()) Press(true); }

        void Press(bool releaseAfter)
        {
            if (press != null && press.IsActive()) press.Kill();
            var rect = (RectTransform)transform;
            press = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            press.Append(rect.DOScale(Deep, 0.045f).SetEase(Ease.InQuad));
            press.Join(rect.DOAnchorPosY(rest.y - Sink, 0.045f).SetEase(Ease.InQuad));
            if (!releaseAfter) return;
            press.Append(rect.DOScale(1f, 0.09f).SetEase(Ease.OutQuad));
            press.Join(rect.DOAnchorPosY(rest.y, 0.09f).SetEase(Ease.OutQuad));
        }

        void Release()
        {
            if (press != null && press.IsActive()) press.Kill();
            var rect = (RectTransform)transform;
            press = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            press.Append(rect.DOScale(1f, 0.09f).SetEase(Ease.OutQuad));
            press.Join(rect.DOAnchorPosY(rest.y, 0.09f).SetEase(Ease.OutQuad));
        }

        void Draw(bool lit)
        {
            selected = lit;
            if (fill != null) fill.color = lit ? UiPalette.Green : Color.clear;
            if (frame != null) frame.SetActive(!lit);
            if (labels != null)
                foreach (TMP_Text label in labels)
                {
                    if (label == null) continue;
                    label.color = lit ? UiPalette.Black : UiPalette.White;
                    Material ink = lit ? darkInk : lightInk;
                    if (ink != null) label.fontSharedMaterial = ink;
                }
            Looks(lit);
        }

        void Looks(bool lit)
        {
            if (onlySelected != null) foreach (GameObject item in onlySelected) if (item != null) item.SetActive(lit);
            if (onlyUnselected != null) foreach (GameObject item in onlyUnselected) if (item != null) item.SetActive(!lit);
        }
    }
}
