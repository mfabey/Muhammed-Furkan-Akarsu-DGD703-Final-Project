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

- Feel: the doorway of a Yamanote Line E235 carriage at rush hour. The interface is the small LCD above the train door: a black screen with a fine LED dot grid in a stainless steel case. Screens change the way train doors do, with two steel leaves that close and open again.
- Inspirations: the E235 door-top LCD (next stop, line map with stops), the round passenger door button, the red door-closing lamp, the scrolling LED line. Game references by name only: Mini Metro (line colour carries information), Overcooked! 2 (information in the corners, chaos in the middle), Densha de GO!! (real line identity).
- How UI helps: while playing only seven things stay on screen, so the doors and the crowd stay clear. The departure box at the top has the seconds as the largest element and shows the car filling up in segments; the earnings counter is in the top right, the energy bar and the three door buttons (push, kick, whistle) in the bottom left. Everything else appears only when it happens: the door-closing lamp in the last three seconds, the red delay strip, the combo circle, the scrolling LED line for events, and the satisfaction and safety box when one of them is low. The main menu is a line map: Play, Settings and Quit are stops, and a small train runs to the selected one. The scene behind the boards is never dimmed.

## 5. Style Guide

| Item | Choice |
| --- | --- |
| Font(s) | M PLUS 2 ExtraBold (titles, the timer, numbers, main buttons) and BIZ UDPGothic Bold (labels, rows, key hints, the scrolling line). Static TTFs in `Assets/Fonts`, TextMesh Pro assets `MPLUS2_ExtraBold_SDF`, `MPLUS2_Bold_SDF`, `BIZUDPGothic_Bold_SDF`. The setup script builds them with the Turkish letters (ç ğ ı İ ö ş ü) and the Japanese characters used as decoration. Murecho ExtraBold stays only on the small plates over passengers. The logo is set in Archivo (see Credits). |
| Colours | LCD black `#151417` (screens), LCD white `#E8E8EE` (text, button faces), steel `#C3C6CA` / `#8E9297` (cases, frames), Yamanote green `#9ACD32`, warning red `#F62E36` (door-closing lamp, delay, failed), exit yellow `#F2D01F` (only the combo circle). Not equal: black, white and steel cover the screen. After the playtest green is kept for three things only: the main action, the selected stop and bars that fill. |
| Button style | "LCD button" (`LcdButton.cs`): the selected button is a solid green block with black letters, the others are a steel frame with white letters; mouse and keyboard share one selection, so two buttons never light at the same time. Pressing pushes the button 3 px in (45 ms), releasing lets it back (90 ms). One prefab, `Assets/Prefabs/UI/SignButton.prefab`. The three ability buttons in the HUD are round door buttons (`AbilityButton.cs`) with the same press. |
| Reference resolution | 1920 × 1080, Match 0.5. Boards are anchored to the screen corners; on 21:9 the corner pieces stay inside the centred 16:9 area (`SafeArea16x9.cs`). Checked at 16:9, 16:10 (1920 × 1200) and 21:9 (2520 × 1080). |
| Language | English by default, Turkish as the second language; the choice in Settings applies at once and is saved. All words are in one table (`Assets/Scripts/Loc.cs`). Japanese appears only as decoration (the 押し屋 mark, station names and signs in the 3D station), never as a translation line. |

## 6. Project Structure

```
Assets/
├── Scenes/        Splash, MainMenu, Game
├── Scripts/       one script per class (GameSettings = saved settings, Loc = English and Turkish texts)
│   ├── UI/        menu, HUD and juice scripts (LcdBoard, LcdButton, DoorWings, Motion, GameHud, SettingsPanel, ...)
│   └── Editor/    setup scripts that build the scenes and prefabs
├── Art/
│   ├── UI/        LCD sprites: steel case, LED dot tile, door button, icons, logo (UI_*.png)
│   ├── Characters/  passenger models (.glb)
│   ├── Animations/  idle, walk and run clips
│   ├── Materials/
│   └── Shaders/
├── Fonts/         font files, their licences and the TMP font assets
├── Prefabs/
│   ├── UI/        SignButton (reusable LCD button), WorldLabel (small pop-up plate)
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
| 1 | Splash / Loading | A door-top LCD with the Passenger Pusher logo, which grows and fades in; a Filled / Horizontal bar that runs station by station while the menu loads; the last station lights, the steel doors close and the screen goes black | Main Menu (automatic) | Done |
| 2 | Main Menu | Live platform scene behind; one LCD with the logo and a line map where Play (Oyna), Settings (Ayarlar) and Quit (Çıkış) are stops and a small train runs to the selected one; version plate | Game, Settings, Quit | Done |
| 3 | Settings | A box that comes down in the place of the menu board, six controls: Volume slider, Mouse sensitivity slider, Station noise on/off, Full screen on/off, Quality (Low, Medium, High), Language / Dil (English, Türkçe); Back (Geri). The same box opens from Pause | Main Menu, Pause | Done |
| 4 | Game HUD | Departure box at the top (seconds left, the car filling in segments), earnings counter, energy bar and three round door buttons (push, kick, whistle). Shown only when they happen: door-closing lamp, delay strip, combo circle, scrolling LED line, satisfaction and safety box, a chip for the nearest door | Pause, Game Over / Win | Done |
| 5 | Pause | LCD board over the running scene, the screen is not dimmed: the shift box with everything the HUD leaves out (goals, satisfaction, safety), Resume (Devam et), Settings (Ayarlar), Main menu (Ana menü) | Game, Settings, Main Menu | Done |
| 6 | Game Over / Win | Result screen that comes on behind the closed doors: one big result ("Level complete" or "Level failed"), then the goals and the earnings, then Next level (Sonraki bölüm, after a win), Retry (Tekrar oyna), Main menu (Ana menü). Any key skips to the end. The same screen shows the break between two shifts | Game (next level / retry), Main Menu | Done |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

At least 5 different effects across the project. The shared movements are defined once in `Motion.cs` and each kind of element has its own movement, instead of one punch for everything.

| # | Where | Effect | Trigger | DOTween | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | Every LCD button (`LcdButton.cs`) | The button sinks 3 px and comes back, like a real door button; the green block of the selected button fills from the left in four hard steps, like an LCD changing its page; on confirm the label flashes once in reversed colours before the doors close | Press, release, selection, confirm | `Sequence` of `DOScale` + `DOAnchorPosY` (0.045 s InQuad, 0.09 s OutQuad); `DOTween.To` in four steps (0.1 s); `DOVirtual.DelayedCall(0.06)` | Done |
| 2 | Screen changes (`DoorWings.cs`) | Two steel door leaves close over the screen with a small rebound and open again, slowing at the end | Scene or screen change | `Sequence` of `DOAnchorPosX` (0.3 s InCubic, rebound 3 × 0.03 s, open OutQuart) + `DOTween.To` on the black alpha | Done |
| 3 | Splash logo and bar (`SplashController.cs`) | The logo grows and fades in on its LCD; the Filled / Horizontal bar runs with the real loading progress; the screen fades to black | Scene start, loading done | `DOScale(1, 0.45)` (OutCubic) + `DOFade(1, 0.45)`; `DOFillAmount(progress, 0.25)`; `DOFade(1)` | Done |
| 4 | LCD boards (`LcdBoard.cs`, `Motion.cs`) | A screen lights band by band in hard steps, without in-between shades; the settings box comes down, the ability buttons rise, the warning box slides in from the right. Closing is about twice as fast as opening | A board opens or closes | `Sequence` with `DOTween.To` (stepped) and `DOAnchorPos` (OutQuart, OutCirc, OutCubic) | Done |
| 5 | Menu entrance and line map (`MainMenuController.cs`, `TrainMarker.cs`) | Entrance in about 0.8 s: the board lights band by band, the logo is written from left to right in six hard steps, the stops light one after another 60 ms apart, and the small train drives in from the left and brakes long at Play. Any key or click skips it, and the buttons work during it. Afterwards the train runs to the selected stop and the line behind it turns green | Menu opens; selection changes | One `Sequence` with `DOTween.To` (stepped) and `InsertCallback`; train `DOTween.To` (OutQuart 0.45 s in, InOutCubic between stops) | Done |
| 6 | Departure box (`DepartureBoardView.cs`) | The timer digits tick once on every full second of the last three seconds, together with the door-closing lamp; the combo circle pops in and out; a car segment flashes white when it lights | Time to departure ≤ 3 s; combo starts, ends; a passenger boards | `DOScale` 1.08 → 1 (0.08 s OutQuint); `DOScale(1, 0.11)` (OutQuint), `DOScale(0, 0.08)` (InQuint); the flash is custom code | Done |
| 7 | Scrolling LED line (`BannerSign.cs`) | A strip opens under the departure box, the words run in from the right at a fixed speed, hold long enough to be read, run out to the left, and the strip closes | Game event (melody, doors closing, perfect departure, ...) | `Sequence` of `DOSizeDelta` (OutCubic) + `DOAnchorPosX` (Linear in, 0.4 s InQuad out) | Done |
| 8 | Switches and Quality row (`SwitchPlate.cs`, `SegmentSelector.cs`) | The green block slides to the chosen side or segment | A setting changes | `DOAnchorPosX(x, 0.13)` (OutExpo) | Done |
| 9 | Ability buttons and energy bar (`AbilityButton.cs`, `AbilityStandView.cs`) | The round button presses 3 px in; the ring shows ready; the energy bar follows smoothly | Push, kick, whistle; energy changes | `Sequence` of `DOScale` + `DOAnchorPosY`; `DOSizeDelta(size, 0.3)` (OutSine) | Done |
| 10 | Result screen (`ResultBoardView.cs`) | The result colour fills in, then goals, earnings and buttons come one after another | Level or shift ends | `Sequence` with `DOTween.To` on `fillAmount` (InOutSine) | Done |
| 11 | Menu and splash background (`PlatformBackdrop.cs`) | The camera drifts slowly along the live platform | Always, loops | `DOMoveX` (InOutSine) + `SetLoops(-1, LoopType.Yoyo)` | Done |
| 12 | Earnings counter (`DigitRoll.cs`) | Each digit that changes rolls in from below, like a ticket counter | Money changes | Custom code (not DOTween) | Done |
| 13 | Door-closing lamp (`BlinkLamp.cs`) | Red lamp, hard on and off, 250 ms each | Time to departure ≤ 3 s | Custom code (not DOTween) | Done |
| 14 | Game: push and kick | Hit-stop, camera shake | Push / kick lands | Custom code (not DOTween) | In Unity |

All UI tweens use `SetUpdate(true)` and `SetLink`, so they also run while the game is paused and stop with their object.

## 9. Playtest

Played in class on 17 December.

- Tester: classmates in the DGD703 class (names left out).
- What confused them: nobody got stuck and nobody had to ask how to play. The one clear comment was about colour: there was too much green on the screen. The interface used the same green as the train stripe, in large panels.
- What they liked: the general reaction was positive; they liked the game overall.
- What I changed after the test: I cut the green down. The large green columns on the splash, the main menu and the departure box are now dark like the rest of the LCD with only a thin green line stripe, the settings header and the "Level complete" banner are dark too, the ability rings are steel with a thin green ring only when the ability is ready, and green is kept for the main action, the selected stop or choice, and bars that fill. After the test I also replaced the earlier station-sign interface with the door-top LCD one described above, added the logo, and reworked the UI animations so that each element has its own movement (menu entrance, button feedback, the scrolling line, the timer tick). The class played the earlier interface.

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
- **Fonts:** Murecho, Copyright 2021 The Murecho Project Authors (designer Neil Summerour), M PLUS 2, Copyright 2021 The M+ FONTS Project Authors (Coji Morishita), and BIZ UDPGothic, Copyright 2022 The BIZ UDGothic Project Authors, all under the [SIL Open Font License 1.1](https://openfontlicense.org), from Google Fonts. Static weights were cut from the variable fonts; licence texts in `Assets/Fonts`. Liberation Sans (SIL OFL 1.1) comes with the TextMesh Pro essential resources.
- **UI art:** the sprites in `Assets/Art/UI` (style "door-top LCD") were drawn with code for this project, except the four icons (glove, shoe, whistle, door lamp), which were generated with an AI image model (Google Nano Banana) and cut out. The menu and splash background is the live 3D platform scene of the game, not an image. Measurements are in `Docs/UiStyle.json`.
- **Logo:** the Passenger Pusher wordmark was built from the outlines of Archivo (Omnibus-Type, SIL Open Font License 1.1) with code and a layered Photoshop file; no generated image. In the project: `Assets/Art/UI/UI_Logo_Wide.png`.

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
