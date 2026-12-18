using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MetroKapisi.UI
{
    /// <summary>
    /// The in-game interface: decides what is on screen (play, pause, settings, result), passes the game state to
    /// the views and reports button presses to the game. While playing only seven things stay on screen; the rest
    /// appears when it happens. The scene behind the boards is never dimmed.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        public enum View { None, Play, Pause, Settings, Result }

        [SerializeField] Canvas canvas;
        [SerializeField] WorldLabels worldLabels;
        [SerializeField] Crosshair crosshair;
        [SerializeField] DoorWings doors;

        [Header("While playing")]
        [SerializeField] CanvasGroup[] playGroups;
        [SerializeField] LcdBoard departureBoard;
        [SerializeField] LcdBoard moneyBoard;
        [SerializeField] LcdBoard abilityStand;
        [SerializeField] BannerSign banner;
        [SerializeField] DepartureBoardView departure;
        [SerializeField] ShiftView shift;
        [SerializeField] AbilityStandView ability;

        [Header("Boards")]
        [SerializeField] LcdBoard pauseMenu;
        [SerializeField] LcdBoard shiftBox;
        [SerializeField] PauseBoardView pause;
        [SerializeField] LcdBoard settingsBox;
        [SerializeField] SettingsPanel settingsPanel;
        [SerializeField] ResultBoardView result;

        [Header("Buttons")]
        [SerializeField] Button resumeButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button leaveButton;
        [SerializeField] Button backButton;
        [SerializeField] Button primaryButton;
        [SerializeField] Button secondButton;
        [SerializeField] Button thirdButton;
        [Tooltip("Seconds the Main menu button waits, so the doors can close.")]
        [SerializeField] float leaveDelay = 0.4f;

        bool settingsOpen, leaving, opened;
        Istatistik announced;
        int announcedShift = -1;
        TrenDurum trainState;
        Sequence transition;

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
            SetPlayGroups(false);
            resumeButton.onClick.AddListener(() => Raise(ResumeRequested));
            settingsButton.onClick.AddListener(() => settingsOpen = true);
            backButton.onClick.AddListener(() => settingsOpen = false);
            leaveButton.onClick.AddListener(ToMainMenu);
            primaryButton.onClick.AddListener(() => Do(result.Primary));
            secondButton.onClick.AddListener(() => Do(result.Second));
            thirdButton.onClick.AddListener(ToMainMenu);
        }

        void Do(ResultAction action)
        {
            if (action == ResultAction.Next) Raise(NextRequested);
            else if (action == ResultAction.Retry) Raise(RetryRequested);
            else ToMainMenu();
        }

        void Raise(Action request)
        {
            if (!leaving && request != null) request();
        }

        void ToMainMenu() { if (!leaving) StartCoroutine(Leave()); }

        IEnumerator Leave()
        {
            leaving = true;
            doors.Close();
            yield return new WaitForSecondsRealtime(leaveDelay);
            if (MainMenuRequested != null) MainMenuRequested();
        }

        /// <summary>Esc: closes the in-game settings and returns true; false when there was nothing to close.</summary>
        public bool Back()
        {
            if (Current == View.Pause) resumeButton.GetComponent<LcdButton>().Play();
            if (Current != View.Settings) return false;
            backButton.GetComponent<LcdButton>().Play();
            settingsOpen = false;
            return true;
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
                case OlayTuru.Itis: crosshair.Hit(true); ability.Push.Press(); break;
                case OlayTuru.BosItis: crosshair.Hit(false); ability.Push.Press(); break;
            }
        }

        /// <summary>Runs on real time, so the pop-ups keep moving during a hit stop.</summary>
        public void Tick(float deltaTime) { worldLabels.Tick(deltaTime); }

        /// <summary>Call once a frame, after the camera is placed.</summary>
        public void Refresh(Simulasyon sim, Camera view, YolcuGorunumleri passengers, int localPlayer, bool paused)
        {
            if (canvas.enabled == Hidden) canvas.enabled = !Hidden;
            // The scene was entered through closing doors; they open on the platform.
            if (!opened) { opened = true; doors.Open(); }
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
                string reached = shift.Refresh(sim);
                Announce(sim);
                if (reached != null) banner.Show(Loc.F("hud.goalDone", reached), "kusursuz");
                worldLabels.Refresh(sim, view, passengers, canvas.scaleFactor);
            }
            if (Current == View.Pause) pause.Refresh(sim);
            KeepSelection();
        }

        /// <summary>The lines the HUD writes itself: a new shift and an arriving train.</summary>
        void Announce(Simulasyon sim)
        {
            OyunDurumu state = sim.G;
            if (!ReferenceEquals(announced, state.ist) || announcedShift != state.vardiya)
            {
                announced = state.ist;
                announcedShift = state.vardiya;
                banner.Show(Loc.F("hud.shiftStart", Loc.T(sim.Sv.ad), Loc.T(sim.Vd.ad)), "");
            }
            TrenDurum now = sim.tren.durum;
            if (now == TrenDurum.Geliyor && trainState != TrenDurum.Geliyor)
                banner.Show(Loc.F("hud.trainArriving", Mathf.Min(state.trenSayaci + 1, sim.Vd.trenSayisi), sim.Vd.trenSayisi), "");
            trainState = now;
        }

        void SetPlayGroups(bool visible)
        {
            foreach (CanvasGroup item in playGroups)
            {
                item.alpha = visible ? 1f : 0f;
                item.interactable = false;
                item.blocksRaycasts = false;
            }
        }

        void Switch(View wanted, Simulasyon sim)
        {
            View from = Current;
            Current = wanted;
            bool play = wanted == View.Play;
            bool paused = from == View.Pause || from == View.Settings;
            if (transition != null && transition.IsActive()) transition.Kill();

            crosshair.gameObject.SetActive(play);
            if (from == View.Result)
            {
                result.Hide();
                doors.Snap(true);
                doors.Open();
            }

            if (play)
            {
                SetPlayGroups(true);
                float after = paused ? 0.12f : 0f;   // the pause boards go dark first
                departureBoard.Show(after);
                moneyBoard.Show(after);
                abilityStand.Show(after + 0.12f);
            }
            else if (wanted == View.Result)
            {
                // The shift is over: the doors close over the HUD and open on the result.
                doors.Close();
                transition = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
                transition.AppendInterval(DoorWings.CloseTime);
                transition.AppendCallback(HidePlay);
                transition.AppendInterval(0.1f);
                transition.AppendCallback(() => doors.Open());
                result.Show(sim, DoorWings.CloseTime + 0.1f);
            }
            else HidePlay();

            Set(pauseMenu, wanted == View.Pause, from == View.Settings ? 0.12f : 0f);
            Set(shiftBox, wanted == View.Pause, (from == View.Settings ? 0.12f : 0f) + 0.08f);
            if (wanted == View.Pause) pause.Refresh(sim);
            if (wanted == View.Settings) settingsPanel.Refresh();
            Set(settingsBox, wanted == View.Settings, 0.06f);

            Select(wanted == View.Pause ? (from == View.Settings ? settingsButton : resumeButton) : wanted == View.Settings ? settingsPanel.First : null);
        }

        void HidePlay()
        {
            departureBoard.Snap(false);
            moneyBoard.Snap(false);
            abilityStand.Snap(false);
            banner.Clear();
            departure.Clear();
            shift.HideWarning();
            worldLabels.Clear();
            SetPlayGroups(false);
        }

        static void Set(LcdBoard board, bool open, float delay)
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
            if (events == null || leaving) return;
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
