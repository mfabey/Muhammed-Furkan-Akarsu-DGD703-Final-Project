using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The result board: level won, level lost, or the break between two shifts.
    /// Juice: ResultRows. The rows open one after the other, the numbers count up from zero and the earnings punch;
    /// any key or click finishes the sequence at once.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ResultBoardView : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] Image header;
        [SerializeField] TMP_Text result;
        [SerializeField] TMP_Text resultJp;
        [SerializeField] TMP_Text level;
        [SerializeField] TMP_Text day;
        [SerializeField] TMP_Text reason;

        [Header("Goals")]
        [SerializeField] Image[] goalStates;
        [SerializeField] TMP_Text[] goalStateTexts;
        [SerializeField] TMP_Text[] goalTexts;
        [SerializeField] TMP_Text[] goalValues;

        [Header("Numbers")]
        [SerializeField] TMP_Text money;
        [SerializeField] TMP_Text[] statLabels;
        [SerializeField] TMP_Text[] statValues;

        [Header("Buttons")]
        [SerializeField] GameObject nextActions;
        [SerializeField] GameObject retryActions;
        [SerializeField] Button nextButton;
        [SerializeField] Button mainButton;
        [SerializeField] TMP_Text mainLabel;
        [SerializeField] TMP_Text mainLabelJp;

        [SerializeField] float rowStep = 0.08f;
        [SerializeField] float countTime = 0.3f;

        CanvasGroup group;
        Sequence sequence;

        /// <summary>True when the big button continues with the next shift instead of repeating the level.</summary>
        public bool MainContinues { get; private set; }

        /// <summary>True while the rows are still opening; the buttons take no input until they are done.</summary>
        public bool IsRevealing { get { return sequence != null && sequence.IsActive() && sequence.IsPlaying(); } }

        /// <summary>How many times the row sequence has started. The flow test reads it.</summary>
        public int RevealCount { get; private set; }

        /// <summary>The button a keyboard or gamepad starts on.</summary>
        public Button DefaultButton { get { return nextActions.activeSelf ? nextButton : mainButton; } }

        void Awake() { group = GetComponent<CanvasGroup>(); }

        /// <summary>Fills the board from the game state and starts the row sequence. Call it right after the board is opened.</summary>
        public void Show(Simulasyon sim)
        {
            OyunDurumu state = sim.G;
            Istatistik stats = state.ist;
            bool shiftBreak = state.mod == OyunModu.Ara;
            bool won = !shiftBreak && !state.basarisiz;
            bool hasNext = state.seviye + 1 < sim.A.seviyeler.Length;

            bool red = !shiftBreak && !won;
            Color ink = red ? UiPalette.White : UiPalette.Black;
            header.color = red ? UiPalette.Red : UiPalette.Green;
            result.text = shiftBreak ? "Vardiya bitti" : won ? "Seviye tamam" : "Seviye başarısız";
            resultJp.text = shiftBreak ? "" : won ? "終点" : "回送";
            level.text = sim.Sv.ad;
            day.text = sim.Sv.gun;
            result.color = resultJp.color = level.color = day.color = ink;
            if (shiftBreak)
            {
                Vardiya[] shifts = sim.Sv.vardiyalar;
                reason.text = "Sıradaki vardiya: " + shifts[Mathf.Min(state.vardiya + 1, shifts.Length - 1)].ad;
            }
            else reason.text = state.sonucMetni;

            Hedef[] goals = sim.Sv.hedefler;
            for (int i = 0; i < goalStates.Length; i++)
            {
                bool used = i < goals.Length;
                goalStates[i].gameObject.SetActive(used);
                goalTexts[i].gameObject.SetActive(used);
                goalValues[i].gameObject.SetActive(used);
                if (!used) continue;
                bool complete = sim.HedefTamam(goals[i]);
                bool open = shiftBreak && !complete;
                goalStates[i].color = complete ? UiPalette.Green : open ? UiPalette.White : UiPalette.Red;
                goalStateTexts[i].text = complete ? "Tamam" : open ? "Sürüyor" : "Eksik";
                goalStateTexts[i].color = complete || open ? UiPalette.Black : UiPalette.White;
                goalTexts[i].text = GoalText.Describe(goals[i]);
                goalValues[i].text = GoalText.Value(sim, goals[i]);
            }

            bool next = won && hasNext;
            nextActions.SetActive(next);
            retryActions.SetActive(!next);
            MainContinues = shiftBreak;
            mainLabel.text = shiftBreak ? "Devam et" : "Tekrar oyna";
            mainLabelJp.text = shiftBreak ? "再開" : "もう一度";

            Reveal(stats, state.para);
        }

        void Reveal(Istatistik stats, int earned)
        {
            Stop();
            RevealCount++;
            // SetUpdate(true): the result is shown while the game clock may be stopped.
            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            float time = 0.2f;   // the board is still dropping

            for (int i = 0; i < goalStates.Length; i++)
            {
                if (!goalStates[i].gameObject.activeSelf) continue;
                Row(time, goalStates[i].rectTransform, goalTexts[i].rectTransform, goalValues[i].rectTransform);
                time += rowStep;
            }

            int[] numbers = { stats.binen, stats.itilen, stats.kusursuzItis, stats.azamiKombo, stats.tekme, stats.durdurulanKosucu, stats.kurtarilanEsya };
            for (int i = 0; i < statValues.Length; i++)
            {
                Row(time, statLabels[i].rectTransform, statValues[i].rectTransform);
                TMP_Text value = statValues[i];
                if (i < numbers.Length)
                {
                    bool combo = i == 3;
                    int target = numbers[i];
                    Count(time, target, n => value.text = combo ? UiFormat.Combo(Mathf.RoundToInt(n)) : Mathf.RoundToInt(n).ToString());
                }
                else Count(time, stats.azamiGecikme, n => value.text = UiFormat.Seconds(n));
                time += rowStep;
            }

            money.rectTransform.localScale = Vector3.one;
            Count(time, earned, n => money.text = UiFormat.Money(Mathf.RoundToInt(n)), 0.4f);
            sequence.Insert(time + 0.4f, money.rectTransform.DOPunchScale(Vector3.one * 0.18f, 0.3f, 6, 0.5f));
            sequence.OnComplete(() => group.blocksRaycasts = group.interactable);
        }

        void Row(float time, params RectTransform[] items)
        {
            foreach (RectTransform item in items)
            {
                item.localScale = new Vector3(1f, 0f, 1f);
                sequence.Insert(time, item.DOScaleY(1f, rowStep).SetEase(Ease.OutQuad));
            }
        }

        void Count(float time, float target, System.Action<float> write, float duration = -1f)
        {
            write(0f);
            float shown = 0f;
            sequence.Insert(time, DOTween.To(() => shown, n => { shown = n; write(n); }, target, duration > 0f ? duration : countTime).SetEase(Ease.OutQuad));
        }

        void Stop()
        {
            if (sequence != null && sequence.IsActive()) sequence.Kill(true);
            sequence = null;
        }

        void Update()
        {
            if (!IsRevealing) return;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            bool pressed = (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
                || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (pressed) Finish();
        }

        // The board that carries this view switches its own raycasts on when it lands, so the block is renewed
        // at the end of every frame: a click or Enter that only skips the rows can never press a button.
        void LateUpdate()
        {
            if (IsRevealing) group.blocksRaycasts = false;
        }

        /// <summary>Jumps to the end of the row sequence: every row open, every number at its final value.</summary>
        public void Finish()
        {
            if (sequence != null && sequence.IsActive()) sequence.Complete(true);
        }
    }
}
