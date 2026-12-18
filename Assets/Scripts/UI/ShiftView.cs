using TMPro;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>
    /// What the HUD knows about the shift: the earnings counter, the satisfaction and safety box (on screen only
    /// while one of them is low) and the moment a goal is reached.
    /// </summary>
    public class ShiftView : MonoBehaviour
    {
        [SerializeField] DigitRoll money;

        [Header("Low satisfaction or safety")]
        [SerializeField] LcdBoard warning;
        [SerializeField] TMP_Text satisfactionValue;
        [SerializeField] RectTransform satisfactionFill;
        [SerializeField] TMP_Text safetyValue;
        [SerializeField] RectTransform safetyFill;
        [SerializeField] float barWidth = 172f;
        [SerializeField] float showBelow = 40f;
        [SerializeField] float hideAbove = 50f;

        Istatistik shownStats;
        int shownLevel = -1;
        bool[] done = new bool[0];

        public DigitRoll Money { get { return money; } }
        public int GoalDoneCount { get; private set; }
        public int WarningCount { get; private set; }
        public bool IsWarning { get; private set; }

        /// <summary>Updates the HUD; returns the text of a goal that has just been reached, or null.</summary>
        public string Refresh(Simulasyon sim)
        {
            OyunDurumu state = sim.G;
            // A new level starts with a new statistics object: take its values over without any movement.
            bool restart = !ReferenceEquals(shownStats, state.ist) || shownLevel != state.seviye;
            shownStats = state.ist;
            shownLevel = state.seviye;

            money.Set(state.para, !restart);
            RefreshWarning(state, restart);
            return RefreshGoals(sim, restart);
        }

        /// <summary>Takes the warning box off the screen at once (pause and result).</summary>
        public void HideWarning()
        {
            IsWarning = false;
            warning.Snap(false);
        }

        void RefreshWarning(OyunDurumu state, bool restart)
        {
            float satisfaction = Mathf.Clamp(state.memnuniyet, 0f, 100f), safety = Mathf.Clamp(state.guvenlik, 0f, 100f);
            if (restart) HideWarning();
            float lowest = Mathf.Min(satisfaction, safety);
            if (!IsWarning && lowest < showBelow)
            {
                IsWarning = true;
                WarningCount++;
                warning.Show();
            }
            else if (IsWarning && lowest > hideAbove)
            {
                IsWarning = false;
                warning.Hide();
            }
            Gauge(satisfactionValue, satisfactionFill, satisfaction);
            Gauge(safetyValue, safetyFill, safety);
        }

        void Gauge(TMP_Text value, RectTransform fill, float amount)
        {
            value.text = Mathf.RoundToInt(amount).ToString();
            value.color = amount < showBelow ? UiPalette.Red : UiPalette.White;
            fill.sizeDelta = new Vector2(barWidth * amount / 100f, fill.sizeDelta.y);
            fill.GetComponent<UnityEngine.UI.Image>().color = amount < showBelow ? UiPalette.Red : UiPalette.Green;
        }

        string RefreshGoals(Simulasyon sim, bool restart)
        {
            Hedef[] goals = sim.Sv.hedefler;
            if (done.Length != goals.Length) done = new bool[goals.Length];
            string reached = null;
            for (int i = 0; i < goals.Length; i++)
            {
                bool complete = sim.HedefTamam(goals[i]);
                // The delay goal holds from the start and can only be lost, so it is never "reached".
                if (complete && !done[i] && !restart && goals[i].tur != HedefTuru.AzamiGecikme)
                {
                    GoalDoneCount++;
                    reached = GoalText.Describe(goals[i]);
                }
                done[i] = complete;
            }
            return reached;
        }
    }
}
