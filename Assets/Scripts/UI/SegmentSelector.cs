using DG.Tweening;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// A row of segments with one choice (Low / Medium / High). Left and right or a click change it; the green
    /// block slides to the new segment in 130 ms.
    /// </summary>
    public class SegmentSelector : Selectable, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] RectTransform block;
        [SerializeField] TMP_Text[] labels;
        [SerializeField] Material lightInk;
        [SerializeField] Material darkInk;
        [SerializeField] AudioClip clip;

        public event Action<int> Changed;

        public int Value { get; private set; }
        public int Count { get { return labels.Length; } }
        public TMP_Text Label(int index) { return labels[index]; }

        float Step { get { return ((RectTransform)transform).rect.width / labels.Length; } }

        /// <summary>Shows a stored value: no event, no movement.</summary>
        public void Set(int value)
        {
            Value = Mathf.Clamp(value, 0, labels.Length - 1);
            Draw(false);
        }

        void Choose(int value)
        {
            value = Mathf.Clamp(value, 0, labels.Length - 1);
            if (value == Value) return;
            Value = value;
            Draw(true);
            var source = GetComponent<AudioSource>();
            if (source != null && clip != null) source.PlayOneShot(clip, 0.8f);
            if (Changed != null) Changed(value);
        }

        void Draw(bool animate)
        {
            float x = Step * Value;
            block.DOKill();
            if (animate) block.DOAnchorPosX(x, 0.13f).SetEase(Ease.OutExpo).SetUpdate(true).SetLink(gameObject);
            else block.anchoredPosition = new Vector2(x, block.anchoredPosition.y);
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].color = i == Value ? UiPalette.Black : UiPalette.White;
                labels[i].fontSharedMaterial = i == Value ? darkInk : lightInk;
            }
        }

        public override void OnMove(AxisEventData data)
        {
            if (data.moveDir == MoveDirection.Left) Choose(Value - 1);
            else if (data.moveDir == MoveDirection.Right) Choose(Value + 1);
            else base.OnMove(data);
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || !IsInteractable()) return;
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out Vector2 local)) return;
            Choose(Mathf.FloorToInt((local.x - rect.rect.xMin) / Step));
        }

        public void OnSubmit(BaseEventData data) { Choose((Value + 1) % labels.Length); }

        public override void OnPointerEnter(PointerEventData data)
        {
            base.OnPointerEnter(data);
            if (Application.isPlaying && IsInteractable() && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
