using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The result screen: level complete, level failed, or the break between two shifts. One big result, then the
    /// goals and the earnings, then the buttons. It comes on behind the closed doors; any key skips to the end.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ResultBoardView : MonoBehaviour
    {
        [Header("Big result")]
        [Tooltip("Filled / Horizontal: the colour of the result runs across the dark screen.")]
        [SerializeField] Image colourFill;
        [SerializeField] LcdBoard words;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subline;
        [SerializeField] Material lightInk;
        [SerializeField] Material darkInk;
        [SerializeField] Material lightSmallInk;
        [SerializeField] Material darkSmallInk;

        [Header("Details")]
        [SerializeField] GoalRow[] goals;
        [SerializeField] CanvasGroup[] goalGroups;
        [SerializeField] DigitRoll earnings;

        [Header("Buttons")]
        [SerializeField] CanvasGroup buttons;
        [SerializeField] Button primaryButton;
        [SerializeField] TMP_Text primaryLabel;
        [SerializeField] Button secondButton;
        [SerializeField] TMP_Text secondLabel;
        [SerializeField] Button thirdButton;

        CanvasGroup group;
        Sequence sequence;
        float skipFrom;

        public ResultAction Primary { get; private set; }
        public ResultAction Second { get; private set; }

        /// <summary>True until the buttons are there.</summary>
        public bool IsRevealing { get { return sequence != null && sequence.IsActive() && sequence.IsPlaying(); } }

        /// <summary>How many times the reveal has started. The flow test reads it.</summary>
        public int RevealCount { get; private set; }

        /// <summary>The button a keyboard or gamepad starts on.</summary>
        public Button DefaultButton { get { return primaryButton; } }
        public string Title { get { return title.text; } }
        public DigitRoll Earnings { get { return earnings; } }

        CanvasGroup Group { get { return group != null ? group : group = GetComponent<CanvasGroup>(); } }

        void Awake() { if (RevealCount == 0) Hide(); }

        public void Hide()
        {
            Stop();
            Group.alpha = 0f;
            Group.interactable = false;
            Group.blocksRaycasts = false;
        }

        /// <summary>Fills the screen from the game state. delay is the time until the doors open.</summary>
        public void Show(Simulasyon sim, float delay)
        {
            OyunDurumu state = sim.G;
            bool shiftBreak = state.mod == OyunModu.Ara;
            bool won = !shiftBreak && !state.basarisiz;
            bool onwards = won && state.seviye + 1 < sim.A.seviyeler.Length;
            bool red = !shiftBreak && !won;

            title.text = Loc.T(shiftBreak ? "result.shiftOver" : won ? "result.won" : "result.lost");
            // Win and break boards are dark so the screen does not turn green; only the red board is a colour.
            title.color = subline.color = UiPalette.White;
            title.fontSharedMaterial = lightInk;
            subline.fontSharedMaterial = lightSmallInk;
            colourFill.color = red ? UiPalette.Red : UiPalette.Black;
            subline.text = Subline(sim, shiftBreak, won);

            Hedef[] list = sim.Sv.hedefler;
            for (int i = 0; i < goals.Length; i++)
            {
                goals[i].gameObject.SetActive(i < list.Length);
                if (i < list.Length) goals[i].Set(sim, list[i]);
            }

            Primary = shiftBreak || onwards ? ResultAction.Next : ResultAction.Retry;
            Second = !shiftBreak && onwards ? ResultAction.Retry : ResultAction.MainMenu;
            primaryLabel.text = Loc.T(shiftBreak ? "result.continue" : onwards ? "result.nextLevel" : "result.retry");
            secondLabel.text = Loc.T(Second == ResultAction.Retry ? "result.retry" : "button.mainMenu");
            thirdButton.gameObject.SetActive(!shiftBreak && onwards);

            Reveal(state.para, red, delay);
        }

        static string Subline(Simulasyon sim, bool shiftBreak, bool won)
        {
            if (shiftBreak)
            {
                Vardiya[] shifts = sim.Sv.vardiyalar;
                return Loc.F("result.nextShift", Loc.T(shifts[Mathf.Min(sim.G.vardiya + 1, shifts.Length - 1)].ad));
            }
            if (!won) return Loc.T(sim.G.sonucMetni);
            int met = 0;
            foreach (Hedef goal in sim.Sv.hedefler) if (sim.HedefTamam(goal)) met++;
            int all = sim.Sv.hedefler.Length;
            return met == all ? Loc.F("result.subAll", Loc.T(sim.Sv.ad), all) : Loc.F("result.subSome", Loc.T(sim.Sv.ad), met, all);
        }

        void Reveal(int money, bool red, float delay)
        {
            Stop();
            RevealCount++;
            skipFrom = Time.unscaledTime + delay;
            Group.alpha = 0f;
            Group.interactable = true;
            Group.blocksRaycasts = true;
            colourFill.enabled = true;
            colourFill.fillAmount = 0f;
            words.Snap(false);
            foreach (CanvasGroup row in goalGroups) row.alpha = 0f;
            earnings.Set(0, false);
            ShowButtons(false);

            // SetUpdate(true): the result is shown while the game clock may be stopped.
            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            sequence.InsertCallback(Mathf.Max(0f, delay - 0.1f), () => Group.alpha = 1f);
            sequence.Insert(delay + 0.2f, DOTween.To(() => colourFill.fillAmount, v => colourFill.fillAmount = v, 1f, 0.28f).SetEase(Ease.InOutSine));
            sequence.InsertCallback(delay + 0.48f, () => words.Show());
            if (red)
                // The warning lamp language: the red ground goes dark twice and stays.
                for (int i = 0; i < 4; i++)
                {
                    bool on = i % 2 == 1;
                    sequence.InsertCallback(delay + 0.72f + i * 0.075f, () => colourFill.enabled = on);
                }
            for (int i = 0; i < goalGroups.Length; i++)
            {
                CanvasGroup row = goalGroups[i];
                sequence.InsertCallback(delay + 0.76f + i * 0.04f, () => row.alpha = 1f);
            }
            sequence.InsertCallback(delay + 0.9f, () => earnings.Set(money, true));
            sequence.InsertCallback(delay + 1f, () => ShowButtons(true));
        }

        void ShowButtons(bool on)
        {
            buttons.alpha = on ? 1f : 0f;
            buttons.interactable = on;
            buttons.blocksRaycasts = on;
        }

        void Stop()
        {
            if (sequence != null && sequence.IsActive()) sequence.Kill();
            sequence = null;
        }

        void Update()
        {
            if (!IsRevealing || Time.unscaledTime < skipFrom) return;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            bool pressed = (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (pressed) Finish();
        }

        /// <summary>Jumps to the end: every row there, the earnings at their value, the buttons ready.</summary>
        public void Finish()
        {
            if (sequence == null || !sequence.IsActive()) return;
            sequence.Complete(true);
            colourFill.enabled = true;
            words.Snap(true);
        }
    }
}
