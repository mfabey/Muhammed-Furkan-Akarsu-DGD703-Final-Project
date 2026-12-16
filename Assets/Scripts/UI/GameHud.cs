using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The in-game interface: decides which sign boards hang on screen (play, pause, settings, result),
    /// passes the game state to them and reports button presses to the game.
    /// Boards drop from the ceiling; nothing dims the scene behind them.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        public enum View { None, Play, Pause, Settings, Result }

        [SerializeField] Canvas canvas;
        [SerializeField] WorldLabels worldLabels;
        [SerializeField] Crosshair crosshair;
        [SerializeField] BannerSign banner;

        [Header("Boards")]
        [SerializeField] BoardDrop departureBoard;
        [SerializeField] BoardDrop shiftPlate;
        [SerializeField] BoardDrop abilityStand;
        [SerializeField] BoardDrop pauseBoard;
        [SerializeField] BoardDrop settingsBox;
        [SerializeField] SettingsPanel settingsPanel;
        [SerializeField] BoardDrop resultBoard;

        [Header("Board contents")]
        [SerializeField] DepartureBoardView departure;
        [SerializeField] ShiftPlateView shift;
        [SerializeField] AbilityStandView ability;
        [SerializeField] ResultBoardView result;
        [SerializeField] TMP_Text pauseClock;
        [SerializeField] TMP_Text pauseTrainCount;

        [Header("Buttons")]
        [SerializeField] Button pauseRowButton;
        [SerializeField] Button resumeButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button backButton;
        [SerializeField] Button nextButton;
        [SerializeField] Button mainButton;
        [SerializeField] Button[] retryButtons;
        [SerializeField] Button[] mainMenuButtons;
        [Tooltip("Seconds the Main menu button waits, so its punch and click sound can finish.")]
        [SerializeField] float leaveDelay = 0.25f;

        bool settingsOpen, leaving;

        public event Action PauseRequested, ResumeRequested, RetryRequested, NextRequested, MainMenuRequested;

        public View Current { get; private set; }

        /// <summary>Hides the whole interface (the free camera of the test shots uses it).</summary>
        public bool Hidden { get; set; }

        // Counters the automatic play test reads.
        public int PopupCount { get; private set; }
        public int BannerCount { get; private set; }
        public int MaxCombo { get; private set; }
        public string LastJapanesePopup { get; private set; } = "";

        void Awake()
        {
            crosshair.gameObject.SetActive(false);
            pauseRowButton.onClick.AddListener(() => { if (Current == View.Play) Raise(PauseRequested); else if (Current == View.Pause || Current == View.Settings) Raise(ResumeRequested); });
            resumeButton.onClick.AddListener(() => Raise(ResumeRequested));
            settingsButton.onClick.AddListener(() => settingsOpen = true);
            backButton.onClick.AddListener(() => settingsOpen = false);
            nextButton.onClick.AddListener(() => Raise(NextRequested));
            mainButton.onClick.AddListener(() => Raise(result.MainContinues ? NextRequested : RetryRequested));
            foreach (Button button in retryButtons) button.onClick.AddListener(() => Raise(RetryRequested));
            foreach (Button button in mainMenuButtons) button.onClick.AddListener(() => { if (!leaving) StartCoroutine(Leave()); });
        }

        void Raise(Action request)
        {
            if (!leaving && request != null) request();
        }

        IEnumerator Leave()
        {
            leaving = true;
            yield return new WaitForSecondsRealtime(leaveDelay);
            if (MainMenuRequested != null) MainMenuRequested();
        }

        /// <summary>Esc: closes the in-game settings and returns true; false when there was nothing to close.</summary>
        public bool Back()
        {
            if (Current != View.Settings) return false;
            // Escape first closes the open quality list, then the box.
            if (settingsPanel.ConsumeEscape()) return true;
            settingsOpen = false;
            return true;
        }

        /// <summary>The pause row answers the Esc key the same way it answers a click.</summary>
        public void PunchPauseRow()
        {
            var punch = pauseRowButton.GetComponent<ButtonPunch>();
            if (punch != null) punch.Play();
        }

        public void OnEvent(SimOlay e)
        {
            switch (e.tur)
            {
                case OlayTuru.Popup:
                    PopupCount++;
                    if (e.sinif == "jp") LastJapanesePopup = e.metin;
                    worldLabels.AddPopup(e.metin, e.konum, e.sinif);
                    break;
                case OlayTuru.Pankart:
                    BannerCount++;
                    banner.Show(e.metin, e.sinif ?? "");
                    break;
                case OlayTuru.Balon:
                    worldLabels.AddBalloon(e.yolcu, e.metin);
                    break;
                case OlayTuru.IceriGirdi:
                    if (e.sayi >= 2) MaxCombo = Mathf.Max(MaxCombo, e.sayi);
                    break;
                case OlayTuru.Tekme:
                    if (e.sayi >= 2) MaxCombo = Mathf.Max(MaxCombo, e.sayi);
                    crosshair.Hit(true);
                    break;
                case OlayTuru.Itis: crosshair.Hit(true); break;
                case OlayTuru.BosItis: crosshair.Hit(false); break;
            }
        }

        /// <summary>Runs on real time, so the pop-ups keep moving during a hit stop.</summary>
        public void Tick(float deltaTime) { worldLabels.Tick(deltaTime); }

        /// <summary>Call once a frame, after the camera is placed.</summary>
        public void Refresh(Simulasyon sim, Camera view, YolcuGorunumleri passengers, int localPlayer, bool paused)
        {
            if (canvas.enabled == Hidden) canvas.enabled = !Hidden;
            OyunModu mode = sim.G.mod;
            if (!paused) settingsOpen = false;
            View wanted = mode == OyunModu.Menu ? View.None
                : mode == OyunModu.Ara || mode == OyunModu.Sonuc ? View.Result
                : paused ? (settingsOpen ? View.Settings : View.Pause)
                : View.Play;
            if (wanted != Current) Switch(wanted, sim);

            if (Current == View.Play)
            {
                departure.Refresh(sim, localPlayer);
                ability.Refresh(sim, localPlayer);
                worldLabels.Refresh(sim, view, passengers, canvas.scaleFactor);
            }
            if (Current == View.Play || Current == View.Pause || Current == View.Settings) shift.Refresh(sim);
            if (Current == View.Pause) ShowTrainCount(sim);
            KeepSelection();
        }

        void Switch(View wanted, Simulasyon sim)
        {
            View from = Current;
            Current = wanted;
            bool play = wanted == View.Play;
            // A board that takes the place of another one waits until the old one has gone up.
            float swap = from == View.None ? 0f : 0.12f;
            Set(departureBoard, play, swap);
            Set(shiftPlate, play || wanted == View.Pause || wanted == View.Settings, 0.06f);
            Set(abilityStand, play, 0.12f);
            Set(pauseBoard, wanted == View.Pause, swap);
            if (wanted == View.Settings) settingsPanel.Refresh();
            Set(settingsBox, wanted == View.Settings, swap);
            Set(resultBoard, wanted == View.Result, swap);

            crosshair.gameObject.SetActive(play);
            if (!play) { banner.Clear(); worldLabels.Clear(); }
            if (wanted == View.Pause)
            {
                pauseClock.text = UiFormat.Clock(sim.G.saat);
                ShowTrainCount(sim);
            }
            if (wanted == View.Result) result.Show(sim);
            Select(wanted == View.Pause ? (from == View.Settings ? settingsButton : resumeButton) : wanted == View.Settings ? settingsPanel.First : null);
        }

        // Written every frame while paused, so it follows a change of language.
        void ShowTrainCount(Simulasyon sim)
        {
            pauseTrainCount.text = Loc.F("train.count", Mathf.Min(sim.G.trenSayaci + 1, sim.Vd.trenSayisi), sim.Vd.trenSayisi);
        }

        static void Set(BoardDrop board, bool open, float delay)
        {
            if (open && !board.IsOpen) board.Show(delay);
            else if (!open && board.IsOpen) board.Hide();
        }

        static void Select(Selectable target)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target != null ? target.gameObject : null);
        }

        /// <summary>A menu board always has one lit button, so keyboard and gamepad never lose their place.</summary>
        void KeepSelection()
        {
            EventSystem events = EventSystem.current;
            if (events == null) return;
            if (Current == View.Result)
            {
                if (result.IsRevealing) { if (events.currentSelectedGameObject != null) events.SetSelectedGameObject(null); }
                else if (events.currentSelectedGameObject == null) Select(result.DefaultButton);
                return;
            }
            if (events.currentSelectedGameObject != null) return;
            if (Current == View.Pause) Select(resumeButton);
            else if (Current == View.Settings) Select(settingsPanel.First);
        }
    }
}
