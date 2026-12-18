using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The departure box at the top of the HUD: what the train is doing, the seconds left and the car filling up in
    /// nine segments. Three things join it only when they happen: the door-closing lamp (last three seconds), the
    /// red delay strip and the combo circle.
    /// </summary>
    public class DepartureBoardView : MonoBehaviour
    {
        [Header("Box")]
        [SerializeField] TMP_Text departLabel;
        [SerializeField] TMP_Text timer;
        [SerializeField] Image[] segments;
        [SerializeField] TMP_Text boarded;
        [SerializeField] float warningSeconds = 3f;

        [Header("Only when it happens")]
        [SerializeField] GameObject doorLamp;
        [SerializeField] GameObject delayStrip;
        [SerializeField] TMP_Text delayText;
        [SerializeField] RectTransform combo;
        [SerializeField] TMP_Text comboValue;

        string timerText, delayShown;
        int shownCombo, shownWhole = -1, litSegments = -1;
        readonly float[] flashUntil = new float[16];
        Sequence comboSequence;

        /// <summary>How often the lamp, the delay strip and the combo circle came on. The flow test reads them.</summary>
        public int LampCount { get; private set; }
        public int DelayCount { get; private set; }
        public int ComboCount { get; private set; }
        /// <summary>How many whole-second ticks the digits made. The flow test may read it.</summary>
        public int TickCount { get; private set; }

        void Awake() { Clear(); }

        /// <summary>Takes the event elements off the screen at once.</summary>
        public void Clear()
        {
            if (comboSequence != null && comboSequence.IsActive()) comboSequence.Kill();
            combo.gameObject.SetActive(false);
            doorLamp.SetActive(false);
            delayStrip.SetActive(false);
        }

        /// <summary>The label of the train's state, the seconds the board shows and whether they are running down.</summary>
        static string State(Simulasyon sim, out float remaining, out bool counting)
        {
            Tren train = sim.tren;
            remaining = Mathf.Max(0.01f, sim.Sv.bekleme);
            counting = false;
            switch (train.durum)
            {
                case TrenDurum.Uzakta: remaining = Mathf.Max(0f, train.t); return "train.next";
                case TrenDurum.Geliyor: return "train.arriving";
                case TrenDurum.Indirme: return "train.unloading";
                case TrenDurum.Bindirme: remaining = Mathf.Max(0f, train.kalkisSayaci); counting = true; return "train.departsIn";
                case TrenDurum.Kapaniyor: remaining = Mathf.Max(0f, train.kalkisSayaci); return "train.closing";
                case TrenDurum.Kalkiyor: remaining = 0f; return "train.departing";
                default: remaining = 0f; return "train.next";
            }
        }

        /// <summary>The same in one phrase, for the pause board: "Departs in 7.6 s", "Doors closing".</summary>
        public static string StatusPhrase(Simulasyon sim)
        {
            float remaining;
            bool counting;
            string key = State(sim, out remaining, out counting);
            return counting ? Loc.T(key) + " " + UiFormat.Seconds(remaining) : Loc.T(key);
        }

        public void Refresh(Simulasyon sim, int localPlayer)
        {
            float remaining;
            bool counting;
            string label = Loc.T(State(sim, out remaining, out counting));
            if (departLabel.text != label) departLabel.text = label;

            // Last seconds: red digits and the blinking lamp of a door that is about to close.
            bool warning = sim.tren.durum == TrenDurum.Kapaniyor || (counting && remaining <= warningSeconds);
            timer.color = warning ? UiPalette.Red : UiPalette.White;
            string shown = UiFormat.Decimal(remaining) + (warning ? "<size=40>" : "<size=40><color=#B9BCC2>") + Loc.T("unit.seconds");
            if (shown != timerText) { timerText = shown; timer.text = shown; }
            // Each whole second of the last three the digits tick once, at the same moment as the lamp comes on.
            int whole = Mathf.CeilToInt(remaining);
            if (warning && counting && whole != shownWhole && whole >= 1) Tick();
            shownWhole = counting ? whole : -1;
            if (doorLamp.activeSelf != warning)
            {
                doorLamp.SetActive(warning);
                if (warning) LampCount++;
            }

            RefreshSegments(sim);
            RefreshDelay(sim);
            OyuncuDurumu player = sim.oyuncular[localPlayer];
            RefreshCombo(player.komboT > 0f ? player.kombo : 0);
        }

        void Tick()
        {
            TickCount++;
            if (Motion.Reduced) return;
            RectTransform digits = timer.rectTransform;
            digits.DOKill();
            digits.localScale = Vector3.one * Motion.TickScale;
            digits.DOScale(1f, Motion.TickTime).SetEase(Ease.OutQuint).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>Nine segments stand for the boarding goal of the level.</summary>
        void RefreshSegments(Simulasyon sim)
        {
            int count = sim.G.ist.binen, target = 0;
            foreach (Hedef goal in sim.Sv.hedefler)
                if (goal.tur == HedefTuru.Binen) target = Mathf.RoundToInt(goal.deger);
            int lit = target > 0 ? Mathf.Clamp(count * segments.Length / target, 0, segments.Length) : 0;
            // A square that has just lit flashes white once; when the goal is complete the whole row does.
            if (litSegments >= 0 && lit > litSegments && !Motion.Reduced)
                for (int i = lit >= segments.Length ? 0 : litSegments; i < lit && i < flashUntil.Length; i++) flashUntil[i] = Time.unscaledTime + Motion.GoalFlashTime;
            litSegments = lit;
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i].enabled = target > 0;
                segments[i].color = i < flashUntil.Length && Time.unscaledTime < flashUntil[i] ? UiPalette.White : i < lit ? UiPalette.Green : UiPalette.Unlit;
            }
            boarded.text = target > 0 ? count + "/" + target : count.ToString();
        }

        void RefreshDelay(Simulasyon sim)
        {
            float delay = sim.tren.gecikme;
            bool late = delay > 0.05f;
            bool crowded = !late && sim.G.kalabalikT > 0.5f;
            bool show = late || crowded;
            if (delayStrip.activeSelf != show)
            {
                delayStrip.SetActive(show);
                if (show) DelayCount++;
            }
            if (!show) return;
            // A platform over its capacity counts down to losing the level.
            string line = late
                ? Loc.T("hud.delay") + "  +" + UiFormat.Seconds(delay)
                : Loc.T("hud.crowded") + "  " + UiFormat.Seconds(Mathf.Max(0f, sim.A.kalabalikBasarisizlik - sim.G.kalabalikT));
            if (line != delayShown) { delayShown = line; delayText.text = line; }
        }

        /// <summary>A new combo step holds for two frames at 130%, settles, and leaves after two seconds.</summary>
        void RefreshCombo(int value)
        {
            if (value < 2)
            {
                shownCombo = 0;
                return;
            }
            if (value == shownCombo) return;
            shownCombo = value;
            ComboCount++;
            comboValue.text = UiFormat.Combo(value);
            if (comboSequence != null && comboSequence.IsActive()) comboSequence.Kill();
            combo.gameObject.SetActive(true);
            combo.localScale = Vector3.one * (Motion.Reduced ? 1f : 1.3f);
            comboSequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            if (!Motion.Reduced)
            {
                comboSequence.AppendInterval(0.033f);
                comboSequence.Append(combo.DOScale(1f, 0.11f).SetEase(Ease.OutQuint));
            }
            comboSequence.AppendInterval(2f);
            if (!Motion.Reduced) comboSequence.Append(combo.DOScale(0f, 0.08f).SetEase(Ease.InQuint));
            comboSequence.AppendCallback(() => combo.gameObject.SetActive(false));
        }
    }
}
