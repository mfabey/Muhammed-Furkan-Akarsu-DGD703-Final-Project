# Passenger Pusher

*(formerly Metro Kapısı İttiricileri)*

> You are an *oshiya*, a white-gloved platform attendant at Shinjuku station, and your job is to pack every passenger into the rush-hour train before the doors close.

Name: Muhammed Furkan Akarsu · Student No: 240404025 · GitHub: mfabey

Unity version: 6000.6.7f1

Figma board: https://www.figma.com/design/Bu2VCPGgWviD2elskXDp9A/MetroKapisi_UI_Board_DGD703

## 1. Concept

Passenger Pusher is a first-person arcade game about the morning rush hour in Tokyo. Trains arrive one after another, the platform fills with commuters, and the player pushes, kicks and whistles the crowd into the carriages before the departure melody ends. It is for players who like short, physical, slightly silly action games where every hit feels heavy. A shift lasts a few minutes and the game has two levels with different goals.

## 2. Core Mechanic

- The player: walks along the platform, pushes passengers who are stuck in a door, kicks the whole queue in when a door is jammed, frees trapped bags, stops late runners with the whistle or by hand, and can send the train off early.
- Win when: the goals of the shift are met before the last train leaves. Level 1: board 35 passengers, push 5, keep the total delay under 12 seconds. Level 2: board 50 passengers, stop 3 runners, land 3 perfect pushes.
- Lose when: passenger satisfaction or safety drops to zero, or the platform stays overcrowded for too long.

## 3. Controls

| Key / Input | Action |
| --- | --- |
| W A S D | Walk along the platform |
| Mouse | Look around |
| Left Shift | Sprint |
| Space / Left mouse button | Push |
| C / Right mouse button | Kick (clears a jammed door) |
| F | Blow the whistle (stops runners) |
| E | Interact (free a stuck bag, stop a runner by hand) |
| Q | Send the train off early |
| Esc | Pause / resume; closes the Quality list first, then the settings box (in the menu too) |
| Arrow keys, Enter (menus) | Move between buttons and settings rows and press the selected one; on a slider, left and right change the value |
| Mouse (menus) | Hover and click buttons, drag the sliders, open the Quality list, flip the switches |

A gamepad is also supported in the Game scene (left stick move, right stick look).

## 4. UI Vision

- Feel: a Yamanote Line platform at rush hour. The interface is the station's own signage: the white enamel station-name sign, the black departure lightbox, the green line band. Every board hangs from the ceiling on rods and drops in with a small swing.
- Inspirations: JR East station-name signs (station number badge, line band with a "you are here" block), departure boards with time and delay, the yellow 出口 exit sign. Game references by name only: Mini Metro (line colour carries information), Overcooked! 2 (information in the corners, chaos in the middle), Densha de GO!! (real line identity).
- How UI helps: the HUD has three pieces in the corners (departure lightbox, shift plate, ability stand) so the centre of the screen and the doors stay clear. The departure timer is the largest element. Menus are lightbox compartments: the main action is the biggest one, so a new player is in the game with one click. Pause and the result screen are boards that drop from the ceiling; the screen behind them is not dimmed.

## 5. Style Guide

| Item | Choice |
| --- | --- |
| Font(s) | Murecho ExtraBold (titles, button labels, sign labels) and Murecho SemiBold (small labels); M PLUS 2 ExtraBold and Bold for all numbers and romaji. Static TTFs in `Assets/Fonts`, TextMesh Pro assets `Murecho_ExtraBold_SDF`, `Murecho_SemiBold_SDF`, `MPLUS2_ExtraBold_SDF`, `MPLUS2_Bold_SDF`. The setup script builds them with the Turkish letters (ç ğ ı İ ö ş ü) and the Japanese characters used on the station signs, and reports no missing character. Dark text on light plates uses a slightly widened material (`*_InkSmall`, `*_InkLarge`), because the project renders in linear colour space and dark strokes would look thinner than in the design. |
| Colours | Sign black `#1C1E18` (lightboxes, frames, text), enamel white `#F7F6FB` (sign face, text on black), Yamanote green `#9ACD32` (line band, main button, done), warning red `#F62E36` (delay, last 3 seconds, failed), exit yellow `#F2D01F` (only the 出口 block on the Quit button). Not equal: black and white cover most of the screen, green is the accent, red and yellow are rare. |
| Button style | "Lightbox compartment": a black compartment of the departure lightbox with a white label, no icons. The main action (Play, Resume, Next level; in Turkish: Oyna, Devam et, Sonraki bölüm) is 220 px tall with the green line band always lit. Hover and selected: the green band lights up with a white "you are here" block. Pressed: the compartment turns green with a black band and the label turns black. Sprite swap with 9-sliced sprites (`UI_Button_Play_Normal`, `UI_Button_Sign_Normal`, `UI_Button_Sign_Hover`, `UI_Button_Sign_Pressed`); one prefab, `Assets/Prefabs/UI/SignButton.prefab`. Every button punches on click. |
| Reference resolution | 1920 × 1080, Match 0.5. Boards are anchored to the screen corners; checked at 16:10 (1920 × 1200) and 21:9 (2520 × 1080). |
| Language | English by default, Turkish as the second language; the choice in Settings applies at once and is saved. All words are in one table (`Assets/Scripts/Loc.cs`). Japanese appears only as station sign decoration (station names, the 出口 exit block, signs in the 3D station), never as a translation line. |

## 6. Project Structure

```
Assets/
├── Scenes/        Splash, MainMenu, Game
├── Scripts/       one script per class (GameSettings = saved settings, Loc = English and Turkish texts)
│   ├── UI/        menu, HUD and juice scripts (ButtonPunch, BoardDrop, GameHud, SettingsPanel, SwitchPlate, ...)
│   └── Editor/    setup scripts that build the scenes and prefabs
├── Art/
│   ├── UI/        sign sprites: buttons, line band, station badge, white plate (UI_*.png)
│   ├── Characters/  passenger models (.glb)
│   ├── Animations/  idle, walk and run clips
│   ├── Materials/
│   └── Shaders/
├── Fonts/         font files, their licences and the TMP font assets
├── Prefabs/
│   ├── UI/        SignButton (reusable sign button), WorldLabel (small pop-up plate)
│   └── Characters/  passenger prefabs
├── Audio/         sound effects (SFX_*.wav)
├── Resources/     balance settings, character catalogue, audio library
├── Settings/      URP render settings (assets behind the Low, Medium and High quality levels)
├── Plugins/       DOTween (stays where it installs itself)
└── TextMesh Pro/  TMP essential resources (stays where it installs itself)
```

Scenes in Build order: 0 Splash/Loading · 1 MainMenu · 2 Game

Naming: PascalCase, no spaces, no Turkish characters (e.g. `UI_Button_Play.png`, `PauseMenu.cs`)

## 7. Screen List

| # | Screen | What's on it | Goes to | Status |
| --- | --- | --- | --- | --- |
| 1 | Splash / Loading | Station-name sign with the title Passenger Pusher that drops, grows and fades in; loading board with a status line, a Filled / Horizontal green line band and the percentage; the screen fades to black when the bar is full | Main Menu (automatic) | Done |
| 2 | Main Menu | Live platform scene behind; station-name sign with the title; lightbox with Play (Oyna), Settings (Ayarlar), Quit (Çıkış); version plate | Game, Settings, Quit | Done |
| 3 | Settings | Lightbox that pops and fades in where the menu box was, six controls in two columns: Volume slider, Mouse sensitivity slider, Station noise on/off, Full screen on/off, Quality drop-down (Low, Medium, High), Language / Dil (English, Türkçe); Back (Geri). The same box opens from Pause | Main Menu, Pause | Done |
| 4 | Game HUD | Three boards in the corners: departure lightbox (time to departure, clock, train count, delay, combo), shift plate (level, earnings, satisfaction, safety, goals, pause row), ability stand (energy, push, kick, whistle). A banner sign for events and small plates over passengers | Pause, Game Over / Win | Done |
| 5 | Pause | Board that drops from the ceiling, the screen is not dimmed: "Service suspended" header, Resume (Devam et), Settings (Ayarlar), Main menu (Ana menü) | Game, Settings, Main Menu | Done |
| 6 | Game Over / Win | Result board: green "Level complete" or red "Level failed" header, goals, statistics, earnings; Next level (Sonraki bölüm, after a win), Retry (Tekrar oyna), Main menu (Ana menü). The same board shows the break between two shifts | Game (next level / retry), Main Menu | Done |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

At least 5 different effects across the project.

| # | Where | Effect | Trigger | DOTween | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | Every button (`ButtonPunch.cs`) | Punch scale and a short lamp flicker on the label | Click | `DOPunchScale(0.06, 0.22, 8, 0.6)` + `DOFade` | Done |
| 2 | Title board (`TitleBreathing.cs`) | Slow breathing of the station-name sign, 1 to 1.03 | Always, loops | `DOScale(1.03, 1.6)` + `SetLoops(-1, LoopType.Yoyo)` | Done |
| 3 | Splash line band (`SplashController.cs`) | The Filled / Horizontal green band fills with the real loading progress, its pointed tip rides on the end, the percentage counts, the track punches when full | Scene start | `DOFillAmount(progress, 0.35)`, then `DOPunchScale(0.12, 0.3, 6, 0.5)` | Done |
| 4 | Hanging boards (`BoardDrop.cs`) | Boards drop from the ceiling and swing to rest, and rise again when they close: menu, settings, HUD, pause, result | Screen or board opens | `Sequence` with `DOAnchorPosY` (OutBack) + `DOLocalRotate` (OutElastic) | Done |
| 5 | Departure timer (`DepartureBoardView.cs`) | Turns red and pulses on every full second | Time to departure ≤ 3 s | `DOScale(1.12, 0.125)` + `SetLoops(2, LoopType.Yoyo)` | Done |
| 6 | Earnings (`ShiftPlateView.cs`, `ResultBoardView.cs`) | Counts up and punches | Money changes, result board opens | `DOTween.To` + `DOPunchScale(0.18)` | Done |
| 7 | Result board rows (`ResultBoardView.cs`) | Rows open one after another, values count from zero | Level or shift ends | `Sequence` of `DOScaleY` + `DOTween.To` | Done |
| 8 | Combo block, goal marks, delay bar (`DepartureBoardView.cs`, `ShiftPlateView.cs`) | Combo block punches; a goal square turns green with a punch; the red delay bar slides in from the left | Combo goes up, goal done, train is late | `DOPunchScale`, `DOSizeDelta` | Done |
| 9 | Banner sign (`BannerSign.cs`) | An event line in the game language drops from the top, holds, rises | Game event (melody, doors closing, perfect departure, ...) | `Sequence` of `DOAnchorPosY` (OutBack, InQuad) | Done |
| 10 | Menu and splash background (`PlatformBackdrop.cs`) | The camera drifts slowly along the live platform | Always, loops | `DOMoveX` (InOutSine) + `SetLoops(-1, LoopType.Yoyo)` | Done |
| 11 | Game: push and kick | Hit-stop, camera shake | Push / kick lands | Custom code (not DOTween) | In Unity |
| 12 | Title board on Splash and Main Menu (`BoardDrop.cs`) | The logo sign grows from 0.6 and fades in while it drops | Scene start | `DOScale(1, 0.35)` (OutBack) + `DOFade(1, 0.25)` + `DOAnchorPosY` | Done |
| 13 | Splash exit (`SplashController.cs`) | The whole screen fades to black, then the menu opens | Loading bar full | `DOFade(1, 0.4)` (InOutSine) on a full screen `CanvasGroup` | Done |
| 14 | Settings box (`BoardDrop.cs`) | Pops and fades in; closes clearly faster | Settings opened / closed | Open `DOScale(1, 0.35)` (OutBack) + `DOFade(1, 0.25)`; close 0.15 s `DOScale` + `DOFade(0)` | Done |
| 15 | Switches and Quality list (`SwitchPlate.cs`, `SettingsPanel.cs`) | The block slides under the chosen word; the Quality plate punches | A setting changes | `DOAnchorPosX(x, 0.12)`, `DOPunchScale(0.08, 0.2, 8, 0.5)` | Done |

All UI tweens use `SetUpdate(true)` and `SetLink`, so they also run while the game is paused and stop with their object.

## 9. Playtest

(Filled in class on 17 December.)

- Tester:
- What confused them:
- What they liked:
- What I changed after the test:

## 10. AI Use

This project was made with heavy AI help, and I want to be clear about it.

- The game code, the 3D station scene, the synthesized sound effects and the UI design were prepared with OpenBot AI agents (Claude, Gemini and GPT models).
- The scenes, prefabs and import settings are created by editor scripts that the agents wrote (`Assets/Scripts/Editor`).
- My part was the brief, and the choices between the options the agents proposed (for example the UI direction).
- The 3D character models are not AI-made; they are CC0 assets (see Credits).

## 11. Credits & Licences

- **Character models and animations:** Quaternius, *Ultimate Modular Men* and *Ultimate Modular Women* packs, CC0 1.0. Downloaded from Poly Pizza: [Men pack](https://poly.pizza/bundle/Ultimate-Modular-Men-Pack-ZiH8muWqwQ), [Women pack](https://poly.pizza/bundle/Ultimate-Modular-Women-Pack-aCBDXDdTNN). Per-model links are in [CREDITS.md](CREDITS.md).
- **DOTween (free version) 1.3.045:** Demigiant (Daniele Giardini), [dotween.demigiant.com](https://dotween.demigiant.com), used under the [DOTween licence](https://dotween.demigiant.com/license.php).
- **Unity packages:** Universal Render Pipeline, Input System, Unity UI with TextMesh Pro, glTFast (Unity Companion Licence; glTFast is Apache 2.0).
- **Sound effects:** synthesized for this project with `Tools/generate_sounds.py`; no third-party recordings.
- **Station environment:** made for this project.
- **Fonts:** Murecho, Copyright 2021 The Murecho Project Authors (designer Neil Summerour), and M PLUS 2, Copyright 2021 The M+ FONTS Project Authors (Coji Morishita), both under the [SIL Open Font License 1.1](https://openfontlicense.org), from Google Fonts. Static weights were cut from the variable fonts; licence texts in `Assets/Fonts`. Liberation Sans (SIL OFL 1.1) comes with the TextMesh Pro essential resources.
- **UI art:** the sprites in `Assets/Art/UI` (style "Tabela", station signage) were drawn with code for this project: flat shapes and real fonts, no generated images. The menu and splash background is the live 3D platform scene of the game, not an image. Measurements are in `Docs/UiStyle.json`.

### Moodboard references (Figma board only, not in the build)

| Image | Author | Licence | Link |
|---|---|---|---|
| Harajuku station-name sign, JY19 | LERK | CC BY-SA 4.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:JREast-Yamanote-line-JY19-Harajuku-station-sign-20170907-150512.jpg) |
| Shinjuku station sign, Yamanote Line | そらみみ (Soramimi) | CC BY-SA 4.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Shinjuku_Station_Sign_(Yamanote_Line).jpg) |
| Tokyo Station digital signage | MaedaAkihiko | CC BY-SA 4.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:JR-East-Tokyo-STA_Digital-Signage.jpg) |
| JNR Nagao station sign, 1986 | Suikotei | CC BY-SA 4.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:JNR_Nagao_Station_Sign_19861229.jpg) |
| Subway platform lightbox | 16:9clue | CC BY 2.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Subway_(4920904305).jpg) |
| Shinjuku hanging signs, Yamanote Line | Tanenhaus | CC BY 2.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Shinjuku_station_signs_at_yamanote_line.jpg) |
| Oshiya at a Tokyo station | SnippyHolloW from Paris, France | CC BY-SA 2.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Oshiya_in_Tokyo_(3437349302).jpg) |
| E235 Yamanote Line train | aqz-tmin | CC0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:JRE_E235_Yamanote_Line_04_set_Tokyo_Station_2017-07-09_(35765917051).jpg) |

Game references named on the board without images (copyrighted): Mini Metro (Dinosaur Polo Club), Overcooked! 2 (Ghost Town Games / Team17), Densha de GO!! (Taito).

Fonts on the board: Murecho and M PLUS 2, both SIL Open Font License 1.1.
