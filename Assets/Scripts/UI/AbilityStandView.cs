using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The bottom left of the HUD: the energy bar and the three door buttons. Above them a small chip appears only
    /// when the nearest door asks for something: a stuck bag to free, or a squeezed passenger being pushed in.
    /// </summary>
    public class AbilityStandView : MonoBehaviour
    {
        [Header("Energy")]
        [SerializeField] RectTransform energyFill;
        [Tooltip("White part behind the green one: what was just spent.")]
        [SerializeField] RectTransform energyLost;
        [SerializeField] float energyWidth = 488f;

        [Header("Buttons")]
        [SerializeField] AbilityButton push;
        [SerializeField] AbilityButton kick;
        [SerializeField] AbilityButton whistle;
        [SerializeField] TMP_Text pushKey;

        [Header("Door chip")]
        [SerializeField] GameObject chip;
        [SerializeField] TMP_Text chipText;
        [SerializeField] GameObject chipKey;
        [SerializeField] RectTransform chipBar;
        [SerializeField] GameObject chipBarTrack;
        [SerializeField] float chipBarWidth = 268f;

        float shownEnergy = -1f;
        string keyShown, chipShown;
        Tween lost;

        public AbilityButton Push { get { return push; } }
        public AbilityButton Kick { get { return kick; } }
        public AbilityButton Whistle { get { return whistle; } }
        public bool IsChipShown { get { return chip.activeSelf; } }

        public void Refresh(Simulasyon sim, int localPlayer)
        {
            OyuncuDurumu player = sim.oyuncular[localPlayer];
            DengeAyarlari balance = sim.A;

            float energy = Mathf.Clamp01(player.dayaniklilik / balance.dayaniklilik);
            RefreshEnergy(energy);
            push.SetState(0f, 1f, player.dayaniklilik >= balance.itisDayaniklilik);
            kick.SetState(player.tekmeBekleme, balance.tekmeBekleme, energy >= balance.tekmeDayaniklilikOran);
            whistle.SetState(player.dudukBekleme, balance.dudukBekleme, true);

            string key = Loc.T("action.push") + "  " + Loc.T("key.space");
            if (key != keyShown)
            {
                keyShown = key;
                pushKey.text = key;
                var plate = (RectTransform)pushKey.transform.parent;
                plate.sizeDelta = new Vector2(pushKey.GetPreferredValues(key).x + 20f, plate.sizeDelta.y);
            }
            RefreshChip(sim, player);
        }

        /// <summary>Green drops at once; the spent part stays white and melts away.</summary>
        void RefreshEnergy(float energy)
        {
            float width = energyWidth * energy, height = energyFill.sizeDelta.y;
            energyFill.sizeDelta = new Vector2(width, height);
            if (shownEnergy >= 0f && energy < shownEnergy - 0.01f)
            {
                if (lost != null && lost.IsActive()) lost.Kill();
                energyLost.sizeDelta = new Vector2(energyWidth * shownEnergy, height);
                lost = energyLost.DOSizeDelta(new Vector2(width, height), 0.3f).SetEase(Ease.OutSine).SetUpdate(true).SetLink(gameObject);
            }
            else if (lost == null || !lost.IsActive()) energyLost.sizeDelta = new Vector2(width, height);
            shownEnergy = energy;
        }

        void RefreshChip(Simulasyon sim, OyuncuDurumu player)
        {
            Kapi door = sim.EnYakinKapi(player);
            bool rescue = door != null && door.esya;
            bool stuck = door != null && !rescue && door.sikisan != null;
            bool show = rescue || stuck;
            if (chip.activeSelf != show) chip.SetActive(show);
            if (!show) return;

            string line = rescue ? Loc.T("action.rescue") : Loc.F("hud.door", door.i + 1) + "  " + door.dolu + "/" + door.kapasite;
            if (line != chipShown) { chipShown = line; chipText.text = line; }
            chipKey.SetActive(rescue);
            chipBarTrack.SetActive(stuck);
            if (stuck) chipBar.sizeDelta = new Vector2(chipBarWidth * Mathf.Clamp01(door.sikisan.itilme), chipBar.sizeDelta.y);
        }
    }
}
