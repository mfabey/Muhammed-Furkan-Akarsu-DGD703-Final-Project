using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The departure light box of the HUD: time to departure, clock, train count, delay and combo.
    /// Juice: TimerPulse (last 3 seconds), DelayBarSlide (red bar grows from the left), ComboPunch.
    /// </summary>
    public class DepartureBoardView : MonoBehaviour
    {
        [Header("Top row")]
        [SerializeField] TMP_Text departLabel;
        [SerializeField] TMP_Text departLabelJp;
        [SerializeField] TMP_Text timer;
        [SerializeField] TMP_Text timerUnit;
        [SerializeField] TMP_Text clock;
        [SerializeField] TMP_Text trainCount;
        [SerializeField] Image countdownBand;
        [SerializeField] float bandWidth = 740f;
        [SerializeField] float bandMinWidth = 40f;
        [SerializeField] float warningSeconds = 3f;

        [Header("Delay")]
        [SerializeField] GameObject[] quietDelayRow;
        [SerializeField] TMP_Text quietDelayValue;
        [SerializeField] RectTransform delayBar;
        [SerializeField] TMP_Text delayBarLabel;
        [SerializeField] TMP_Text delayBarValue;
        [SerializeField] TMP_Text delayBarJp;

        [Header("Combo")]
        [SerializeField] RectTransform comboBlock;
        [SerializeField] TMP_Text comboValue;

        const float LabelGap = 20f;
        float labelSize, labelWidth, barFullWidth, barValueGap, barJpGap;
        string labelText, timerText;
        int lastWhole = -1, lastCombo;
        bool barShown, warning;

        /// <summary>How many times the timer pulsed and the delay bar slid in. The flow test reads them.</summary>
        public int PulseCount { get; private set; }
        public int DelaySlideCount { get; private set; }
        public int ComboPunchCount { get; private set; }

        void Awake()
        {
            labelSize = departLabel.fontSize;
            labelWidth = departLabel.rectTransform.sizeDelta.x;
            barFullWidth = delayBar.sizeDelta.x;
            // Distances between the three texts of the delay bar, taken from the layout as it was built.
            barValueGap = delayBarValue.rectTransform.anchoredPosition.x - delayBarLabel.rectTransform.anchoredPosition.x - delayBarLabel.GetPreferredValues(delayBarLabel.text).x;
            barJpGap = delayBarJp.rectTransform.anchoredPosition.x - delayBarValue.rectTransform.anchoredPosition.x - delayBarValue.GetPreferredValues(delayBarValue.text).x;
            delayBar.gameObject.SetActive(false);
            comboBlock.gameObject.SetActive(false);
        }

        public void Refresh(Simulasyon sim, int localPlayer)
        {
            OyunDurumu state = sim.G;
            Tren train = sim.tren;
            float total = Mathf.Max(0.01f, sim.Sv.bekleme);
            float remaining = total, ratio = 1f;
            string label, labelJp = "";
            bool counting = false, late = false;
            switch (train.durum)
            {
                case TrenDurum.Uzakta:
                    label = "Sonraki tren";
                    remaining = Mathf.Max(0f, train.t);
                    ratio = remaining / Mathf.Max(sim.A.trenArasi, sim.A.ilkTrenBekleme);
                    break;
                case TrenDurum.Geliyor: label = "Tren geliyor"; labelJp = "電車がまいります"; break;
                case TrenDurum.Indirme: label = "Yolcular iniyor"; break;
                case TrenDurum.Bindirme:
                    label = "Kalkışa"; labelJp = "発車まで";
                    remaining = Mathf.Max(0f, train.kalkisSayaci);
                    ratio = remaining / total;
                    counting = true;
                    break;
                case TrenDurum.Kapaniyor:
                    label = "Kapılar kapanıyor"; labelJp = "ドアが閉まります";
                    remaining = Mathf.Max(0f, train.kalkisSayaci);
                    ratio = remaining / total;
                    late = true;
                    break;
                case TrenDurum.Kalkiyor: label = "Tren kalkıyor"; remaining = 0f; ratio = 0f; break;
                default: label = "Sonraki tren"; remaining = 0f; ratio = 0f; break;
            }

            // Last seconds: red, and the big number jumps on every full second (TimerPulse).
            warning = late || (counting && remaining <= warningSeconds);
            Color tone = warning ? UiPalette.Red : UiPalette.White;
            timer.color = tone;
            timerUnit.color = tone;
            countdownBand.color = warning ? UiPalette.Red : UiPalette.Green;
            int whole = Mathf.CeilToInt(remaining);
            if (counting && remaining <= warningSeconds && remaining > 0f && whole != lastWhole && lastWhole >= 0) Pulse();
            lastWhole = counting ? whole : -1;

            string shown = UiFormat.Decimal(remaining);
            bool refit = false;
            if (shown != timerText) { refit = timerText == null || shown.Length != timerText.Length; timerText = shown; timer.text = shown; }
            if (label != labelText) { labelText = label; departLabel.text = label; refit = true; }
            if (departLabelJp.text != labelJp) departLabelJp.text = labelJp;
            if (refit) FitLabel();

            var band = countdownBand.rectTransform;
            countdownBand.enabled = ratio > 0f;   // at zero only the arrow tip would be left behind
            band.sizeDelta = new Vector2(Mathf.Max(bandMinWidth, bandWidth * Mathf.Clamp01(ratio)), band.sizeDelta.y);

            clock.text = UiFormat.Clock(state.saat);
            trainCount.text = "Tren " + Mathf.Min(state.trenSayaci + 1, sim.Vd.trenSayisi) + "/" + sim.Vd.trenSayisi;

            RefreshDelay(sim);
            OyuncuDurumu player = sim.oyuncular[localPlayer];
            RefreshCombo(player.komboT > 0f ? player.kombo : 0);
        }

        /// <summary>The label must not run into the big number: it shrinks when the number gets longer.</summary>
        void FitLabel()
        {
            var timerRect = timer.rectTransform;
            float timerLeft = timerRect.anchoredPosition.x - timerRect.pivot.x * timerRect.sizeDelta.x + timerRect.sizeDelta.x - timer.GetPreferredValues(timer.text).x;
            float room = Mathf.Max(labelWidth, timerLeft - LabelGap - departLabel.rectTransform.anchoredPosition.x);
            departLabel.fontSize = labelSize;
            float width = departLabel.GetPreferredValues(departLabel.text).x;
            if (width > room) departLabel.fontSize = Mathf.Max(20f, labelSize * room / width);
        }

        void Pulse()
        {
            PulseCount++;
            var rect = timer.rectTransform;
            rect.DOKill();
            rect.localScale = Vector3.one;
            rect.DOScale(1.12f, 0.125f).SetLoops(2, LoopType.Yoyo).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        void RefreshDelay(Simulasyon sim)
        {
            float delay = sim.tren.gecikme;
            bool late = delay > 0.05f;
            bool crowded = !late && sim.G.kalabalikT > 0.5f;
            bool show = late || crowded;
            if (show != barShown)
            {
                barShown = show;
                delayBar.gameObject.SetActive(show);
                foreach (GameObject item in quietDelayRow) item.SetActive(!show);
                if (show)
                {
                    DelaySlideCount++;
                    // DelayBarSlide: the red bar grows from the left edge.
                    delayBar.DOKill();
                    delayBar.DOSizeDelta(new Vector2(barFullWidth, delayBar.sizeDelta.y), 0.2f).From(new Vector2(0f, delayBar.sizeDelta.y))
                        .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
                }
            }
            if (!show) { quietDelayValue.text = UiFormat.Seconds(Mathf.Max(0f, delay)); return; }

            if (late)
            {
                SetBar("Gecikme", "+" + UiFormat.Seconds(delay), "遅れ");
            }
            else
            {
                // The platform is over its capacity; this is the time left before the level is lost.
                float left = Mathf.Max(0f, sim.A.kalabalikBasarisizlik - sim.G.kalabalikT);
                SetBar("Peron çok kalabalık", UiFormat.Seconds(left), "");
            }
        }

        void SetBar(string label, string value, string japanese)
        {
            bool sameLayout = delayBarLabel.text == label && delayBarValue.text.Length == value.Length;
            delayBarValue.text = value;
            if (delayBarJp.text != japanese) delayBarJp.text = japanese;
            if (sameLayout) return;
            delayBarLabel.text = label;
            float x = delayBarLabel.rectTransform.anchoredPosition.x + delayBarLabel.GetPreferredValues(label).x + barValueGap;
            delayBarValue.rectTransform.anchoredPosition = new Vector2(x, delayBarValue.rectTransform.anchoredPosition.y);
            x += delayBarValue.GetPreferredValues(value).x + barJpGap;
            delayBarJp.rectTransform.anchoredPosition = new Vector2(x, delayBarJp.rectTransform.anchoredPosition.y);
        }

        void RefreshCombo(int combo)
        {
            // The red bar uses the same row, so the combo block waits while it is shown.
            bool show = combo >= 2 && !barShown;
            if (comboBlock.gameObject.activeSelf != show) comboBlock.gameObject.SetActive(show);
            if (show) comboValue.text = UiFormat.Combo(combo);
            if (show && combo > lastCombo)
            {
                ComboPunchCount++;
                comboBlock.DOKill();
                comboBlock.localScale = Vector3.one;
                comboBlock.DOPunchScale(Vector3.one * 0.25f, 0.25f, 8, 0.5f).SetUpdate(true).SetLink(gameObject);
            }
            lastCombo = combo;
        }
    }
}
