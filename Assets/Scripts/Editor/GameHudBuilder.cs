using System.Collections.Generic;
using MetroKapisi.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetroKapisi.EditorAraclari
{
    /// <summary>
    /// Builds the in-game interface of the Game scene: HUD boxes, pause boards, settings box, result screen and the
    /// door leaves. Everything is a named scene object taken from the style guide (Docs/UiStyle.json).
    /// </summary>
    public static class GameHudBuilder
    {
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
            foreach (object item in UiStyleBuilder.Elements("Screen_GameHUD"))
                UiStyleBuilder.Build((Dictionary<string, object>)item, canvas);

            RectTransform boards = UiStyleBuilder.MakeSafeArea("BoardArea", canvas);
            RectTransform pauseMenu = UiStyleBuilder.Build("Screen_Pause", "PauseMenu", boards);
            RectTransform shiftBox = UiStyleBuilder.Build("Screen_Pause", "ShiftBox", boards);
            RectTransform settingsBox = UiStyleBuilder.Build("Screen_Settings", "SettingsBoard", boards);
            RectTransform resultBoard = UiStyleBuilder.Build("Screen_Result", "ResultBoard", canvas);
            DoorWings doors = UiStyleBuilder.MakeDoors(canvas, false);

            BuildDepartureBoard(canvas);
            BuildShift(canvas);
            BuildAbilityStand(canvas);
            BuildBanner(canvas);
            BuildPause(pauseMenu, shiftBox);
            SettingsPanel panel = UiStyleBuilder.MakeSettingsPanel(settingsBox);
            BuildResult(resultBoard);
            foreach (RectTransform hidden in new[] { pauseMenu, shiftBox, settingsBox, resultBoard, (RectTransform)canvas.Find("CornerArea/WarningBoard") })
                UiStyleBuilder.GetOrAdd<CanvasGroup>(hidden.gameObject).alpha = 0f;

            UiStyleBuilder.NewEventSystem(null);

            UiStyleBuilder.SetReference(labels, "labelPrefab", UiStyleBuilder.WorldLabelPrefab.GetComponent<WorldLabel>());
            UiStyleBuilder.SetReference(labels, "layer", worldLayer);
            UiStyleBuilder.Wire(hud, canvas,
                "canvas", ".", "worldLabels", ".", "crosshair", "Crosshair", "doors", "DoorWings",
                "departureBoard", "DepartureBoard", "moneyBoard", "CornerArea/MoneyBoard", "abilityStand", "CornerArea/AbilityStand",
                "banner", "Ticker", "departure", "DepartureBoard", "shift", "CornerArea/MoneyBoard", "ability", "CornerArea/AbilityStand",
                "pauseMenu", "BoardArea/PauseMenu", "shiftBox", "BoardArea/ShiftBox", "pause", "BoardArea/ShiftBox",
                "settingsBox", "BoardArea/SettingsBoard", "result", "ResultBoard",
                "resumeButton", "BoardArea/PauseMenu/Screen/BtnResume", "settingsButton", "BoardArea/PauseMenu/Screen/BtnSettings",
                "leaveButton", "BoardArea/PauseMenu/Screen/BtnMainMenu", "backButton", "BoardArea/SettingsBoard/Screen/BtnBack",
                "primaryButton", "ResultBoard/ResultButtons/BtnPrimary", "secondButton", "ResultBoard/ResultButtons/BtnSecond",
                "thirdButton", "ResultBoard/ResultButtons/BtnThird");
            UiStyleBuilder.SetReferences(hud, "playGroups", new Object[]
            {
                canvas.Find("DepartureBoard").GetComponent<CanvasGroup>(),
                canvas.Find("CornerArea/MoneyBoard").GetComponent<CanvasGroup>(),
                canvas.Find("CornerArea/AbilityStand").GetComponent<CanvasGroup>(),
            });
            UiStyleBuilder.SetReference(hud, "settingsPanel", panel);
            UiStyleBuilder.SetReference(game, "hud", hud);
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

        static void BuildDepartureBoard(RectTransform canvas)
        {
            var view = canvas.Find("DepartureBoard").gameObject.AddComponent<DepartureBoardView>();
            UiStyleBuilder.Wire(view, canvas,
                "departLabel", "DepartureBoard/Screen/DepartColumn/DepartLabel", "timer", "DepartureBoard/Screen/Timer",
                "segments", "DepartureBoard/Screen/Segment*", "boarded", "DepartureBoard/Screen/Boarded",
                "doorLamp", "DoorLamp", "delayStrip", "DelayStrip", "delayText", "DelayStrip/DelayText",
                "combo", "ComboBadge", "comboValue", "ComboBadge/ComboValue");
            foreach (string item in new[] { "DoorLamp", "DelayStrip", "ComboBadge" }) canvas.Find(item).gameObject.SetActive(false);
        }

        static void BuildShift(RectTransform canvas)
        {
            Transform money = canvas.Find("CornerArea/MoneyBoard");
            var roll = money.Find("Screen/Money").gameObject.AddComponent<DigitRoll>();
            var view = money.gameObject.AddComponent<ShiftView>();
            UiStyleBuilder.SetReference(view, "money", roll);
            UiStyleBuilder.Wire(view, canvas.Find("CornerArea/WarningBoard"),
                "warning", ".", "satisfactionValue", "Screen/SatisfactionValue", "satisfactionFill", "Screen/SatisfactionTrack/SatisfactionFill",
                "safetyValue", "Screen/SafetyValue", "safetyFill", "Screen/SafetyTrack/SafetyFill");
        }

        static void BuildAbilityStand(RectTransform canvas)
        {
            Transform stand = canvas.Find("CornerArea/AbilityStand");
            foreach (string name in new[] { "PushButton", "KickButton", "WhistleButton" })
            {
                Transform button = stand.Find(name);
                UiStyleBuilder.Wire(button.gameObject.AddComponent<AbilityButton>(), button, "face", "Face", "ring", "Ring");
            }
            var view = stand.gameObject.AddComponent<AbilityStandView>();
            UiStyleBuilder.Wire(view, stand,
                "energyFill", "EnergyTrack/EnergyFill", "energyLost", "EnergyTrack/EnergyLost",
                "push", "PushButton", "kick", "KickButton", "whistle", "WhistleButton", "pushKey", "PushButton/KeyPlate/Key",
                "chip", "DoorChip", "chipText", "DoorChip/ChipText", "chipKey", "DoorChip/ChipKey",
                "chipBar", "DoorChip/ChipBarTrack/ChipBar", "chipBarTrack", "DoorChip/ChipBarTrack");
            stand.Find("DoorChip").gameObject.SetActive(false);
        }

        static void BuildBanner(RectTransform canvas)
        {
            var strip = (RectTransform)canvas.Find("Ticker");
            var sign = strip.gameObject.AddComponent<BannerSign>();
            UiStyleBuilder.Wire(sign, strip, "message", "Message");
            strip.sizeDelta = new Vector2(strip.sizeDelta.x, 0f);
        }

        static void BuildPause(RectTransform menu, RectTransform shiftBox)
        {
            var resume = menu.Find("Screen/BtnResume").GetComponent<Button>();
            var settings = menu.Find("Screen/BtnSettings").GetComponent<Button>();
            var leave = menu.Find("Screen/BtnMainMenu").GetComponent<Button>();
            UiStyleBuilder.Navigate(resume, leave, settings, null, null);
            UiStyleBuilder.Navigate(settings, resume, leave, null, null);
            UiStyleBuilder.Navigate(leave, settings, resume, null, null);
            UiStyleBuilder.SetRows(menu, resume.transform, settings.transform, leave.transform);

            Transform screen = shiftBox.Find("Screen");
            foreach (string name in new[] { "Goal1", "Goal2", "Goal3" }) Goal((RectTransform)screen.Find(name), true);
            var view = shiftBox.gameObject.AddComponent<PauseBoardView>();
            UiStyleBuilder.Wire(view, screen,
                "levelName", "LevelName", "money", "Money", "status", "Status", "goals", "Goal*",
                "satisfaction", "SatisfactionValue", "safety", "SafetyValue");
        }

        static void Goal(RectTransform row, bool withBar)
        {
            var goal = row.gameObject.AddComponent<GoalRow>();
            UiStyleBuilder.Wire(goal, row, "met", "Met", "open", "Open", "label", "Label", "value", "Value");
            if (withBar) UiStyleBuilder.Wire(goal, row, "barTrack", "BarTrack", "barFill", "BarTrack/BarFill");
        }

        static void BuildResult(RectTransform board)
        {
            Transform banner = board.Find("ResultBanner/Screen"), details = board.Find("DetailBox/Screen"), buttons = board.Find("ResultButtons");
            var goalGroups = new List<Object>();
            foreach (string name in new[] { "Goal1", "Goal2", "Goal3" })
            {
                Goal((RectTransform)details.Find(name), false);
                goalGroups.Add(details.Find(name).GetComponent<CanvasGroup>());
            }
            var earnings = details.Find("EarningsWindow/Earnings").gameObject.AddComponent<DigitRoll>();
            var view = board.gameObject.AddComponent<ResultBoardView>();
            UiStyleBuilder.Wire(view, banner, "colourFill", "ColourFill", "words", "Words", "title", "Words/Title", "subline", "Words/Subline");
            UiStyleBuilder.Wire(view, details, "goals", "Goal*");
            UiStyleBuilder.SetReferences(view, "goalGroups", goalGroups.ToArray());
            UiStyleBuilder.SetReference(view, "earnings", earnings);
            UiStyleBuilder.Wire(view, buttons,
                "buttons", ".", "primaryButton", "BtnPrimary", "primaryLabel", "BtnPrimary/Label",
                "secondButton", "BtnSecond", "secondLabel", "BtnSecond/Label", "thirdButton", "BtnThird");

            // Light letters are for the red board, dark ink for the green one.
            TMP_Text title = banner.Find("Words/Title").GetComponent<TMP_Text>(), subline = banner.Find("Words/Subline").GetComponent<TMP_Text>();
            TMP_FontAsset display = title.font, small = subline.font;
            UiStyleBuilder.SetReference(view, "lightInk", display.material);
            UiStyleBuilder.SetReference(view, "darkInk", FontAssetBuilder.Ink(display, title.fontSize));
            UiStyleBuilder.SetReference(view, "lightSmallInk", small.material);
            UiStyleBuilder.SetReference(view, "darkSmallInk", FontAssetBuilder.Ink(small, subline.fontSize));

            // The first two buttons get their words from the result, not from a fixed key.
            foreach (string name in new[] { "BtnPrimary", "BtnSecond" })
                Object.DestroyImmediate(buttons.Find(name + "/Label").GetComponent<LocalizedText>(), true);

            var primary = buttons.Find("BtnPrimary").GetComponent<Button>();
            var second = buttons.Find("BtnSecond").GetComponent<Button>();
            var third = buttons.Find("BtnThird").GetComponent<Button>();
            UiStyleBuilder.Navigate(primary, third, second, null, second);
            UiStyleBuilder.Navigate(second, primary, third, primary, null);
            UiStyleBuilder.Navigate(third, second, primary, primary, null);
        }
    }
}
