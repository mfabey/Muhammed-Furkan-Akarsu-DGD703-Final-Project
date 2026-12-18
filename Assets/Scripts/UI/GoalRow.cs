using TMPro;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>One goal on the pause or result board: a dot (filled when met), the goal and where the player stands.</summary>
    public class GoalRow : MonoBehaviour
    {
        [SerializeField] GameObject met;
        [SerializeField] GameObject open;
        [SerializeField] TMP_Text label;
        [SerializeField] TMP_Text value;
        [Tooltip("Progress bar; the result board has none.")]
        [SerializeField] GameObject barTrack;
        [SerializeField] RectTransform barFill;
        [SerializeField] float barWidth = 584f;

        public bool IsMet { get; private set; }
        public string Value { get { return value.text; } }

        public void Set(Simulasyon sim, Hedef goal)
        {
            IsMet = sim.HedefTamam(goal);
            met.SetActive(IsMet);
            open.SetActive(!IsMet);
            label.text = GoalText.Describe(goal);
            value.text = GoalText.Value(sim, goal);
            if (barTrack == null) return;
            bool counted = goal.tur != HedefTuru.AzamiGecikme;
            barTrack.SetActive(counted);
            if (counted) barFill.sizeDelta = new Vector2(barWidth * Mathf.Clamp01(sim.HedefIlerleme(goal) / Mathf.Max(1f, goal.deger)), barFill.sizeDelta.y);
        }
    }
}
