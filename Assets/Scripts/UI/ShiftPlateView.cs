using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The white shift plate of the HUD: level, shift, earnings, satisfaction, safety and the level goals.
    /// Juice: MoneyPunch (the number counts up and punches) and GoalDone (the mark turns green and punches).
    /// </summary>
    public class ShiftPlateView : MonoBehaviour
    {
        [SerializeField] TMP_Text levelName;
        [SerializeField] TMP_Text shiftName;
        [SerializeField] TMP_Text money;
        [SerializeField] TMP_Text satisfactionValue;
        [SerializeField] Image satisfactionFill;
        [SerializeField] TMP_Text safetyValue;
        [SerializeField] Image safetyFill;
        [SerializeField] float barWidth = 388f;
        [Tooltip("Below this value a gauge turns red.")]
        [SerializeField] float lowValue = 40f;
        [SerializeField] Image[] goalMarks;
        [SerializeField] TMP_Text[] goalTexts;
        [SerializeField] TMP_Text[] goalValues;

        [Header("Long level name")]
        [Tooltip("Widest earnings the level name has to leave room for.")]
        [SerializeField] string widestMoney = "¥99999";
        [Tooltip("Free space kept between the level name and the earnings.")]
        [SerializeField] float nameGap = 16f;
        [Tooltip("A level name may shrink to this share of its size before it breaks into two lines.")]
        [SerializeField] float smallestOneLine = 0.78f;
        [Tooltip("Font size of a level name that needs two lines.")]
        [SerializeField] float twoLineSize = 22f;
        [Tooltip("How far a two line name grows upwards and pushes the shift name down.")]
        [SerializeField] float twoLineRise = 8f;
        [SerializeField] float twoLineDrop = 18f;

        string fittedName;
        float nameSize;
        Vector2 namePosition, nameBox, shiftPosition;

        Istatistik shownStats;
        int shownLevel = -1, targetMoney, shownMoney;
        bool[] done = new bool[0];
        Tween count;

        /// <summary>How many times the earnings punched and a goal mark turned green. The flow test reads them.</summary>
        public int MoneyPunchCount { get; private set; }
        public int GoalDoneCount { get; private set; }

        public void Refresh(Simulasyon sim)
        {
            OyunDurumu state = sim.G;
            // A new level starts with a new statistics object: take its values over without any animation.
            bool restart = !ReferenceEquals(shownStats, state.ist) || shownLevel != state.seviye;
            shownStats = state.ist;
            shownLevel = state.seviye;

            FitLevelName(Loc.T(sim.Sv.ad));
            shiftName.text = Loc.T(sim.Vd.ad);
            RefreshMoney(state.para, restart);
            SetGauge(satisfactionValue, satisfactionFill, state.memnuniyet);
            SetGauge(safetyValue, safetyFill, state.guvenlik);
            RefreshGoals(sim, restart);
        }

        /// <summary>
        /// The level name shares its row with the earnings. A name that is slightly too long is set a little smaller;
        /// a long one ("Last-Second Runners") goes on two lines and the shift name moves down.
        /// </summary>
        void FitLevelName(string content)
        {
            if (content == fittedName) return;
            RectTransform rect = levelName.rectTransform;
            if (fittedName == null)
            {
                nameSize = levelName.fontSize;
                namePosition = rect.anchoredPosition;
                nameBox = rect.sizeDelta;
                shiftPosition = shiftName.rectTransform.anchoredPosition;
            }
            fittedName = content;

            float plateWidth = ((RectTransform)transform).rect.width;
            float moneyRight = -money.rectTransform.anchoredPosition.x;
            float room = plateWidth - namePosition.x - moneyRight - money.GetPreferredValues(widestMoney).x - nameGap;

            levelName.enableAutoSizing = false;
            levelName.fontSize = nameSize;
            levelName.textWrappingMode = TextWrappingModes.NoWrap;
            levelName.lineSpacing = 0f;
            levelName.text = content;
            float width = levelName.GetPreferredValues(content).x;
            bool twoLines = false;
            if (width > room)
            {
                // A name that is only a little too long stays on its row, slightly smaller.
                if (nameSize * room / width >= nameSize * smallestOneLine) levelName.fontSize = nameSize * room / width;
                else twoLines = true;
            }
            if (twoLines)
            {
                levelName.textWrappingMode = TextWrappingModes.Normal;
                levelName.lineSpacing = -20f;
                levelName.fontSizeMin = 14f;
                levelName.fontSizeMax = twoLineSize;
                levelName.enableAutoSizing = true;
            }
            rect.anchoredPosition = twoLines ? namePosition + new Vector2(0f, twoLineRise) : namePosition;
            rect.sizeDelta = twoLines ? new Vector2(room, nameBox.y + twoLineRise + twoLineDrop + 6f) : nameBox;
            shiftName.rectTransform.anchoredPosition = twoLines ? shiftPosition - new Vector2(0f, twoLineDrop) : shiftPosition;
        }

        void RefreshMoney(int value, bool restart)
        {
            if (restart || value < targetMoney)
            {
                if (count != null && count.IsActive()) count.Kill();
                targetMoney = shownMoney = value;
                money.text = UiFormat.Money(value);
                return;
            }
            if (value == targetMoney) return;
            targetMoney = value;
            MoneyPunchCount++;
            if (count != null && count.IsActive()) count.Kill();
            count = DOTween.To(() => shownMoney, v => { shownMoney = v; money.text = UiFormat.Money(v); }, value, 0.4f)
                .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            var rect = money.rectTransform;
            rect.DOKill();
            rect.localScale = Vector3.one;
            rect.DOPunchScale(Vector3.one * 0.18f, 0.3f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
        }

        void SetGauge(TMP_Text value, Image fill, float amount)
        {
            amount = Mathf.Clamp(amount, 0f, 100f);
            value.text = Mathf.RoundToInt(amount).ToString();
            fill.rectTransform.sizeDelta = new Vector2(barWidth * amount / 100f, fill.rectTransform.sizeDelta.y);
            fill.color = amount < lowValue ? UiPalette.Red : UiPalette.Green;
        }

        void RefreshGoals(Simulasyon sim, bool restart)
        {
            Hedef[] goals = sim.Sv.hedefler;
            if (done.Length != goalMarks.Length) done = new bool[goalMarks.Length];
            for (int i = 0; i < goalMarks.Length; i++)
            {
                bool used = i < goals.Length;
                if (goalMarks[i].gameObject.activeSelf != used)
                {
                    goalMarks[i].gameObject.SetActive(used);
                    goalTexts[i].gameObject.SetActive(used);
                    goalValues[i].gameObject.SetActive(used);
                }
                if (!used) { done[i] = false; continue; }

                Hedef goal = goals[i];
                bool complete = sim.HedefTamam(goal);
                goalTexts[i].text = GoalText.Describe(goal);
                goalValues[i].text = GoalText.Value(sim, goal);
                // The delay goal is kept from the start and can only be lost: lost is red.
                bool lost = goal.tur == HedefTuru.AzamiGecikme && !complete;
                goalMarks[i].color = complete ? UiPalette.Green : lost ? UiPalette.Red : UiPalette.Black;
                if (complete && !done[i] && !restart)
                {
                    GoalDoneCount++;
                    var mark = goalMarks[i].rectTransform;
                    mark.DOKill();
                    mark.localScale = Vector3.one;
                    mark.DOPunchScale(Vector3.one * 0.3f, 0.3f, 6, 0.5f).SetUpdate(true).SetLink(gameObject);
                }
                done[i] = complete;
            }
        }
    }
}
