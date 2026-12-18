using TMPro;
using UnityEngine;

namespace MetroKapisi.UI
{
    /// <summary>The shift box of the pause screen: everything the HUD leaves out, in one place.</summary>
    public class PauseBoardView : MonoBehaviour
    {
        [SerializeField] TMP_Text levelName;
        [SerializeField] TMP_Text money;
        [SerializeField] TMP_Text status;
        [SerializeField] GoalRow[] goals;
        [SerializeField] TMP_Text satisfaction;
        [SerializeField] TMP_Text safety;

        public GoalRow[] Goals { get { return goals; } }
        public string Status { get { return status.text; } }

        /// <summary>Written every frame while paused, so it follows a change of language.</summary>
        public void Refresh(Simulasyon sim)
        {
            OyunDurumu state = sim.G;
            levelName.text = Loc.T(sim.Sv.ad);
            money.text = UiFormat.Money(state.para);
            int trains = sim.Vd.trenSayisi;
            status.text = Loc.F("pause.line", DepartureBoardView.StatusPhrase(sim), Mathf.Min(state.trenSayaci + 1, trains), trains);
            Hedef[] list = sim.Sv.hedefler;
            for (int i = 0; i < goals.Length; i++)
            {
                goals[i].gameObject.SetActive(i < list.Length);
                if (i < list.Length) goals[i].Set(sim, list[i]);
            }
            satisfaction.text = Mathf.RoundToInt(Mathf.Clamp(state.memnuniyet, 0f, 100f)).ToString();
            safety.text = Mathf.RoundToInt(Mathf.Clamp(state.guvenlik, 0f, 100f)).ToString();
        }
    }
}
