using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The small train of the menu's line map. It runs to the stop whose button is selected (speeds up, brakes long)
    /// and the part of the line behind it turns green.
    /// </summary>
    public class TrainMarker : MonoBehaviour
    {
        [SerializeField] Selectable[] stops;
        [SerializeField] float[] places;
        [SerializeField] RectTransform train;
        [SerializeField] RectTransform passed;

        /// <summary>Index of the stop the train is heading to.</summary>
        public int Stop { get; private set; }
        public int MoveCount { get; private set; }

        void Start() { Put(places[0]); }

        void Put(float x)
        {
            train.anchoredPosition = new Vector2(x, train.anchoredPosition.y);
            passed.sizeDelta = new Vector2(x, passed.sizeDelta.y);
        }

        void Update()
        {
            EventSystem events = EventSystem.current;
            if (events == null || events.currentSelectedGameObject == null) return;
            for (int i = 0; i < stops.Length; i++)
            {
                if (i == Stop || events.currentSelectedGameObject != stops[i].gameObject) continue;
                Stop = i;
                MoveCount++;
                float from = train.anchoredPosition.x, to = places[i];
                float time = Mathf.Clamp(0.18f + Mathf.Abs(to - from) * 0.00025f, 0.3f, 0.45f);
                train.DOKill();
                DOTween.To(() => from, Put, to, time).SetEase(Ease.InOutCubic).SetTarget(train).SetUpdate(true).SetLink(gameObject);
            }
        }
    }
}
