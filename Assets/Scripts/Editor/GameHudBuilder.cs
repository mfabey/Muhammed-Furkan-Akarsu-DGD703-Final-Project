using MetroKapisi.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>
    /// Builds the in-game interface of the Game scene: HUD boards, pause board, settings box and result board.
    /// Everything is a named scene object taken from the style guide (Docs/UiStyle.json) through UiStyleBuilder.
    /// </summary>
    public static class GameHudBuilder
    {
        const string Hud = "Screen_GameHUD";
        const string Warning = "Screen_GameHUD_Warning";
        const string Pause = "Screen_Pause";
        const string Win = "Screen_GameOver_Win";
        const string Lose = "Screen_GameOver_Lose";
        static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

        /// <summary>Call UiStyleBuilder.Prepare() first. The scene with the game object must be open.</summary>
        public static void Build(Oyun game)
        {
            RectTransform canvas = UiStyleBuilder.NewCanvas("HudCanvas");
            var hud = canvas.gameObject.AddComponent<GameHud>();
            var labels = canvas.gameObject.AddComponent<WorldLabels>();

            RectTransform worldLayer = UiStyleBuilder.Node("WorldLayer", canvas);
            UiStyleBuilder.Stretch(worldLayer);
            BuildCrosshair(canvas);
            BuildAbilityStand(canvas);
            BuildDepartureBoard(canvas);
            BuildShiftPlate(canvas);
            BuildBanner(canvas);
            RectTransform pauseBoard = UiStyleBuilder.Build(Pause, "PauseBoard", canvas);
            UiStyleBuilder.MakeBoard(pauseBoard, false, 0f);
            RectTransform settingsBox = BuildSettingsBox(canvas, pauseBoard);
            RectTransform resultBoard = BuildResultBoard(canvas);

            var resume = Button(pauseBoard, "BtnResume");
            var settings = Button(pauseBoard, "BtnSettings");
            var pauseMenu = Button(pauseBoard, "BtnMainMenu");
            UiStyleBuilder.Navigate(resume, null, settings, null, null);
            UiStyleBuilder.Navigate(settings, resume, null, null, pauseMenu);
            UiStyleBuilder.Navigate(pauseMenu, resume, null, settings, null);

            var back = Button(settingsBox, "BtnBack");
            Slider slider = MenuSceneBuilder.BuildVolume(settingsBox);
            UiStyleBuilder.Navigate(back, slider, null, null, null);
            UiStyleBuilder.Navigate(slider, null, back, null, null);

            var next = Button(resultBoard, "NextActions/BtnNext");
            var nextRetry = Button(resultBoard, "NextActions/BtnRetry");
            var nextMenu = Button(resultBoard, "NextActions/BtnMainMenu");
            UiStyleBuilder.Navigate(next, null, nextRetry, null, null);
            UiStyleBuilder.Navigate(nextRetry, next, null, null, nextMenu);
            UiStyleBuilder.Navigate(nextMenu, next, null, nextRetry, null);
            var main = Button(resultBoard, "RetryActions/BtnRetry");
            var retryMenu = Button(resultBoard, "RetryActions/BtnMainMenu");
            UiStyleBuilder.Navigate(main, null, retryMenu, null, null);
            UiStyleBuilder.Navigate(retryMenu, main, null, null, null);

            UiStyleBuilder.NewEventSystem(null);

            UiStyleBuilder.SetReference(labels, "labelPrefab", UiStyleBuilder.WorldLabelPrefab.GetComponent<WorldLabel>());
            UiStyleBuilder.SetReference(labels, "layer", worldLayer);
            UiStyleBuilder.Wire(hud, canvas,
                "canvas", ".", "worldLabels", ".", "crosshair", "Crosshair", "banner", "Pankart",
                "departureBoard", "DepartureBoard", "shiftPlate", "ShiftPlate", "abilityStand", "AbilityStand",
                "pauseBoard", "PauseBoard", "settingsBox", "SettingsBox", "resultBoard", "ResultBoard",
                "departure", "DepartureBoard", "shift", "ShiftPlate", "ability", "AbilityStand", "result", "ResultBoard",
                "pauseClock", "PauseBoard/StatusRow/Clock", "pauseTrainCount", "PauseBoard/StatusRow/TrainCount",
                "pauseRowButton", "ShiftPlate/PauseRow", "resumeButton", "PauseBoard/BtnResume", "settingsButton", "PauseBoard/BtnSettings",
                "backButton", "SettingsBox/BtnBack", "nextButton", "ResultBoard/NextActions/BtnNext", "mainButton", "ResultBoard/RetryActions/BtnRetry");
            UiStyleBuilder.SetReferences(hud, "retryButtons", new Object[] { nextRetry });
            UiStyleBuilder.SetReferences(hud, "mainMenuButtons", new Object[] { pauseMenu, nextMenu, retryMenu });
            UiStyleBuilder.SetReference(game, "hud", hud);
        }

        static Button Button(Transform root, string path)
        {
            Transform found = root.Find(path);
            if (found == null) throw new System.Exception("Button not found: " + root.name + "/" + path);
            return found.GetComponent<Button>();
        }

        static Image Flat(string name, Transform parent, Vector2 size, Color color)
        {
            RectTransform rect = UiStyleBuilder.Node(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = Centre;
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>The game's aiming mark: a black square with a white core, and four marks that fly out on a hit.</summary>
        static void BuildCrosshair(Transform canvas)
        {
            Image plate = Flat("Crosshair", canvas, new Vector2(10f, 10f), UiPalette.Black);
            Flat("Dot", plate.transform, new Vector2(4f, 4f), UiPalette.White);
            var marks = new Object[]
            {
                Flat("HitMarkLeft", plate.transform, new Vector2(12f, 4f), UiPalette.White),
                Flat("HitMarkRight", plate.transform, new Vector2(12f, 4f), UiPalette.White),
                Flat("HitMarkUp", plate.transform, new Vector2(4f, 12f), UiPalette.White),
                Flat("HitMarkDown", plate.transform, new Vector2(4f, 12f), UiPalette.White),
            };
            UiStyleBuilder.SetReferences(plate.gameObject.AddComponent<Crosshair>(), "marks", marks);
        }

        static void BuildDepartureBoard(Transform canvas)
        {
            RectTransform board = UiStyleBuilder.Build(Hud, "DepartureBoard", canvas);
            // The red delay bar of the warning frame lies over the quiet delay row and is switched on when the train is late.
            RectTransform bar = UiStyleBuilder.Build(Warning, "DepartureBoard/DelayBar", board);
            bar.SetSiblingIndex(board.Find("ComboBlock").GetSiblingIndex());
            // Pulse and punch scale around the pivot: keep the number on its right edge and the combo block in place.
            UiStyleBuilder.SetPivot((RectTransform)board.Find("Timer"), new Vector2(1f, 0.5f));
            UiStyleBuilder.SetPivot((RectTransform)board.Find("ComboBlock"), Centre);
            UiStyleBuilder.MakeBoard(board, false, 0f);

            var view = board.gameObject.AddComponent<DepartureBoardView>();
            UiStyleBuilder.Wire(view, board,
                "departLabel", "DepartLabel", "departLabelJp", "DepartLabelJp", "timer", "Timer", "timerUnit", "TimerUnit",
                "clock", "Clock", "trainCount", "TrainCount", "countdownBand", "CountdownBand",
                "quietDelayValue", "DelayValue", "delayBar", "DelayBar",
                "delayBarLabel", "DelayBar/DelayLabel", "delayBarValue", "DelayBar/DelayValue", "delayBarJp", "DelayBar/DelayJp",
                "comboBlock", "ComboBlock", "comboValue", "ComboBlock/ComboValue");
            UiStyleBuilder.SetReferences(view, "quietDelayRow", new Object[]
            {
                board.Find("DelayLabel").gameObject, board.Find("DelayValue").gameObject, board.Find("DelayJp").gameObject,
            });
        }

        static void BuildShiftPlate(Transform canvas)
        {
            RectTransform plate = UiStyleBuilder.Build(Hud, "ShiftPlate", canvas);
            UiStyleBuilder.SetPivot((RectTransform)plate.Find("Money"), new Vector2(1f, 0.5f));
            for (int i = 1; plate.Find("Goal" + i + "Mark") != null; i++) UiStyleBuilder.SetPivot((RectTransform)plate.Find("Goal" + i + "Mark"), Centre);
            var pauseRow = (RectTransform)plate.Find("PauseRow");
            UiStyleBuilder.MakeSimpleButton(pauseRow, pauseRow.Find("PauseLabel").GetComponent<TMP_Text>());
            UiStyleBuilder.MakeBoard(plate, false, 0f);

            var view = plate.gameObject.AddComponent<ShiftPlateView>();
            UiStyleBuilder.Wire(view, plate,
                "levelName", "LevelName", "shiftName", "ShiftName", "money", "Money",
                "satisfactionValue", "SatisfactionValue", "satisfactionFill", "SatisfactionBar/Fill",
                "safetyValue", "SafetyValue", "safetyFill", "SafetyBar/Fill",
                "goalMarks", "Goal*Mark", "goalTexts", "Goal*Text", "goalValues", "Goal*Value");
        }

        static void BuildAbilityStand(Transform canvas)
        {
            RectTransform stand = UiStyleBuilder.Build(Hud, "AbilityStand", canvas);
            // The frame shows a waiting kick and a ready whistle. Each skill needs both states, so each gets the part it lacks.
            UiStyleBuilder.Build(Hud, "AbilityStand/SegWhistle/ReadyBand", stand.Find("SegKick"));
            UiStyleBuilder.Build(Hud, "AbilityStand/SegKick/Cooldown", stand.Find("SegWhistle"));
            // The stand rises from the floor on its legs: it comes from below and does not swing.
            UiStyleBuilder.MakeBoard(stand, false, 0f, -60f, 0f);

            var view = stand.gameObject.AddComponent<AbilityStandView>();
            UiStyleBuilder.Wire(view, stand,
                "energyFill", "EnergyBar/Fill", "energyThreshold", "EnergyBar/Threshold", "energyValue", "EnergyValue",
                "action", "SegContext/Action", "actionKeyPlate", "SegContext/ActionKey", "actionKey", "SegContext/ActionKey/Key",
                "doorLabel", "SegContext/DoorLabel", "doorValue", "SegContext/DoorValue", "pushProgress", "SegContext/PushProgress",
                "kickLabel", "SegKick/Label", "kickKeyPlate", "SegKick/Key", "kickCooldown", "SegKick/Cooldown", "kickReadyBand", "SegKick/ReadyBand",
                "whistleLabel", "SegWhistle/Label", "whistleKeyPlate", "SegWhistle/Key", "whistleCooldown", "SegWhistle/Cooldown", "whistleReadyBand", "SegWhistle/ReadyBand");
        }

        static void BuildBanner(Transform canvas)
        {
            RectTransform banner = UiStyleBuilder.Build(Warning, "Pankart", canvas);
            banner.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            var sign = banner.gameObject.AddComponent<BannerSign>();
            UiStyleBuilder.Wire(sign, banner, "japanese", "Jp", "turkish", "Tr");
        }

        /// <summary>The settings box of the main menu, hung where the pause board hangs.</summary>
        static RectTransform BuildSettingsBox(Transform canvas, RectTransform pauseBoard)
        {
            RectTransform box = UiStyleBuilder.Build("Screen_Settings", "SettingsBox", canvas);
            box.anchorMin = box.anchorMax = pauseBoard.anchorMin;
            // Same left edge and same top edge as the pause board.
            float left = pauseBoard.anchoredPosition.x - pauseBoard.sizeDelta.x * pauseBoard.pivot.x;
            box.anchoredPosition = new Vector2(left + box.sizeDelta.x * box.pivot.x, pauseBoard.anchoredPosition.y);
            var pauseRod = (RectTransform)pauseBoard.Find("Rod1");
            foreach (string rodName in new[] { "Rod1", "Rod2" })
            {
                var rod = (RectTransform)box.Find(rodName);
                rod.sizeDelta = new Vector2(rod.sizeDelta.x, pauseRod.sizeDelta.y);
                rod.anchoredPosition = new Vector2(rod.anchoredPosition.x, pauseRod.anchoredPosition.y);
            }
            UiStyleBuilder.MakeBoard(box, false, 0f);
            return box;
        }

        /// <summary>
        /// One board for a won level, a lost level and the break between shifts. The two button layouts of the
        /// win and lose frames live in two groups; the view switches one of them on.
        /// </summary>
        static RectTransform BuildResultBoard(Transform canvas)
        {
            RectTransform board = UiStyleBuilder.Build(Win, "ResultBoard", canvas);
            UiStyleBuilder.SetPivot((RectTransform)board.Find("Money"), new Vector2(1f, 0.5f));

            RectTransform nextActions = UiStyleBuilder.Node("NextActions", board);
            UiStyleBuilder.Stretch(nextActions);
            foreach (string item in new[] { "BtnNext", "DivH3", "BtnRetry", "DivV2", "BtnMainMenu" }) board.Find(item).SetParent(nextActions, false);

            RectTransform retryActions = UiStyleBuilder.Node("RetryActions", board);
            UiStyleBuilder.Stretch(retryActions);
            foreach (string item in new[] { "BtnRetry", "DivH3", "BtnMainMenu" }) UiStyleBuilder.Build(Lose, "ResultBoard/" + item, retryActions);
            retryActions.gameObject.SetActive(false);

            UiStyleBuilder.MakeBoard(board, false, 0f);
            var view = board.gameObject.AddComponent<ResultBoardView>();
            UiStyleBuilder.Wire(view, board,
                "header", "Header", "result", "Header/Result", "resultJp", "Header/ResultJp", "level", "Header/Level", "day", "Header/Day",
                "reason", "Reason", "goalStates", "Goal*State", "goalStateTexts", "Goal*State/State", "goalTexts", "Goal*Text", "goalValues", "Goal*Value",
                "money", "Money", "statLabels", "Stat*Label", "statValues", "Stat*Value",
                "nextActions", "NextActions", "retryActions", "RetryActions",
                "nextButton", "NextActions/BtnNext", "mainButton", "RetryActions/BtnRetry",
                "mainLabel", "RetryActions/BtnRetry/Label", "mainLabelJp", "RetryActions/BtnRetry/LabelJp");
            return board;
        }
    }
}
