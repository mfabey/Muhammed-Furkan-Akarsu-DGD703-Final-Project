# Metro Kapısı İttiricileri (Metro Door Pushers)

> You are an *oshiya*, a white-gloved platform attendant at Shinjuku station, and your job is to pack every passenger into the rush-hour train before the doors close.

Name: Muhammed Furkan Akarsu · Student No: 240404025 · GitHub: mfabey

Unity version: 6000.6.7f1

Figma board: https://www.figma.com/design/Bu2VCPGgWviD2elskXDp9A/MetroKapisi_UI_Board_DGD703

## 1. Concept

Metro Kapısı İttiricileri is a first-person arcade game about the morning rush hour in Tokyo. Trains arrive one after another, the platform fills with commuters, and the player pushes, kicks and whistles the crowd into the carriages before the departure melody ends. It is for players who like short, physical, slightly silly action games where every hit feels heavy. A shift lasts a few minutes and the game has two levels with different goals.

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
| Esc | Pause / resume |
| M | Back to the main menu (while paused or on the result screen) |
| Enter | Continue after a shift / retry |
| Mouse (menus) | Hover and click buttons, drag the volume slider |

A gamepad is also supported in the Game scene (left stick move, right stick look).

## 4. UI Vision

- Feel: a busy Japanese railway station early in the morning. Clear, bold, a little cheeky. Big readable signs like platform boards, with bouncy feedback on everything the player touches.
- Inspirations: Tokyo metro signage and the yellow tactile strip on platform edges; arcade score screens; the punchy menus of small Japanese party games.
- How UI helps: the HUD shows only what the attendant needs in the moment (time to departure, satisfaction, safety, goals), and Japanese pop-up words confirm good pushes without making the player read during action. Menus are three large buttons so a new player is in the game within two clicks.

## 5. Style Guide

| Item | Choice |
| --- | --- |
| Font(s) | Dela Gothic One for the title and button labels, BIZ UDPGothic Bold for body text. Both are TextMesh Pro font assets (`DelaGothicOne_Regular_SDF`, `BIZUDPGothic_Bold_SDF`) that contain the Turkish letters (ç ğ ı İ ö ş ü) and every Japanese character the game shows. |
| Colours | Platform concrete `#B9B8B0` (background) · Tactile paving yellow `#F2C200` (accents, safety bar) · Yamanote green `#80C241` (hover, satisfaction bar) · Floor paint white `#F4F4EE` (title, numbers) · Ink `#1C1F1D` (text, number boxes) · Danger red `#E5402B` |
| Button style | "Platform Floor" style: a white arrow-shaped floor marking with a black number box on the left (1, 2, 3 like door numbers), dark heavy label. Sprite swap: white normal, light green hover, dark green pressed (`UI_Button_Normal / Hover / Pressed / Disabled.png`, 9-sliced). Grows on hover, punches on click. |
| Reference resolution | 1920 × 1080, Match 0.5 |

## 6. Project Structure

```
Assets/
├── Scenes/        Splash, MainMenu, Game
├── Scripts/       one script per class
│   ├── UI/        menu and juice scripts (ButtonPunch, TitleBreathing, ...)
│   └── Editor/    setup scripts that build the scenes and prefabs
├── Art/
│   ├── UI/        buttons, panels, bars, backgrounds (UI_*.png)
│   ├── Characters/  passenger models (.glb)
│   ├── Animations/  idle, walk and run clips
│   ├── Materials/
│   └── Shaders/
├── Fonts/         font file, its licence and the TMP font asset
├── Prefabs/
│   ├── UI/        MenuButton (styled, reusable button)
│   └── Characters/  passenger prefabs
├── Audio/         sound effects (SFX_*.wav)
├── Resources/     balance settings, character catalogue, audio library
├── Settings/      URP render settings
├── Plugins/       DOTween (stays where it installs itself)
└── TextMesh Pro/  TMP essential resources (stays where it installs itself)
```

Scenes in Build order: 0 Splash/Loading · 1 MainMenu · 2 Game

Naming: PascalCase, no spaces, no Turkish characters (e.g. `UI_Button_Play.png`, `PauseMenu.cs`)

## 7. Screen List

| # | Screen | What's on it | Goes to | Status |
| --- | --- | --- | --- | --- |
| 1 | Splash / Loading | Game logo, subtitle, loading bar that fills, loading percentage | Main Menu (automatic) | In Unity |
| 2 | Main Menu | Title, Play, Settings, Quit buttons, version label | Game, Settings, Quit | In Unity |
| 3 | Settings | Volume slider with percentage, Back button (panel over the menu) | Main Menu | In Unity |
| 4 | Game HUD | Departure timer, satisfaction and safety bars, shift goals, money, pop-up words. Temporary text HUD for now | Pause, Game Over / Win | In Unity |
| 5 | Pause | "Paused" overlay, resume and back-to-menu hints. Temporary look, buttons planned | Game, Main Menu | In Unity |
| 6 | Game Over / Win | Shift summary: boarded, pushed, delay, earnings; retry or next level. Temporary look | Game (retry / next level), Main Menu | In Unity |

Status: Planned / Wireframed / In Unity / Done

## 8. Juice List

At least 5 different effects across the project.

| # | Where | Effect | Trigger | DOTween | Status |
| --- | --- | --- | --- | --- | --- |
| 1 | Every menu button (`ButtonPunch.cs`) | Punch scale | Click | `DOPunchScale` | Done |
| 2 | Main menu title (`TitleBreathing.cs`) | Slow breathing | Always, loops | `DOScale` + `SetLoops(-1, LoopType.Yoyo)` | Done |
| 3 | Splash loading bar (`SplashController.cs`) | Bar fills, then punches when full | Scene start | `DOFillAmount` then `DOPunchScale` in a `Sequence` | Done |
| 4 | Main menu buttons (`MenuIntroSequence.cs`) | Slide up and fade in one after another | Menu opens | `Sequence` with `DOAnchorPos` + `DOFade` | Done |
| 5 | Every menu button (`ButtonHoverScale.cs`) | Grows slightly | Pointer enter / exit | `DOScale` | Done |
| 6 | Settings panel (`PanelTransition.cs`) | Opens with a scale pop and fade, closes the same way | Settings / Back | `DOScale` (OutBack) + `DOFade` | Done |
| 7 | Splash logo (`SplashController.cs`) | Fades and scales in | Scene start | `DOFade` + `DOScale` | Done |
| 8 | Game: push and kick | Hit-stop, camera shake, Japanese pop-up words | Push / kick lands | Custom code (not DOTween) | In Unity |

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
- **Station environment and UI images:** made for this project.
- **Fonts:** Dela Gothic One, Copyright 2020 The Dela Gothic Project Authors, and BIZ UDPGothic, Copyright 2022 The BIZ UDGothic Project Authors, both under the [SIL Open Font License 1.1](http://scripts.sil.org/OFL), from Google Fonts (licence texts in `Assets/Fonts`). Liberation Sans (SIL OFL 1.1) comes with the TextMesh Pro essential resources.
- **UI art:** the menu images in `Assets/Art/UI` (style "Platform Floor") were made for this project with an AI design assistant; the measurements are in `Docs/UiStyle.json`.

### Moodboard references (Figma board only, not in the build)

| Image | Author | Licence | Link |
|---|---|---|---|
| Oshiya at a Tokyo station | SnippyHolloW from Paris, France | CC BY-SA 2.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Oshiya_in_Tokyo_(3437349302).jpg) |
| Meiji-jingumae platform with tactile paving | Higa4 | CC0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Platforms_of_Meiji-jingumae_Station_with_Tactile_paving_01.jpg) |
| Shinjuku station platform 6 | シーオー2 | CC0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Shinjuku_sta_platform6_saikyo_line.jpg) |
| Tokyo Station digital signage | MaedaAkihiko | CC BY-SA 4.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:JR-East-Tokyo-STA_Digital-Signage.jpg) |
| E235 Yamanote Line train | aqz-tmin | CC0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:JRE_E235_Yamanote_Line_04_set_Tokyo_Station_2017-07-09_(35765917051).jpg) |
| Shinagawa station, crowded platform at rush hour | Nesnad | CC BY 4.0 | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Shinagawa_station_-_crowded_platform_-_rush_hour_2022_Oct_24_07-06PM.jpeg) |
| Overcooked! 2 (store screenshot) | Team17 | © publisher, reference only | [Steam](https://store.steampowered.com/app/728880/) |
| Mini Metro (store screenshot) | Dinosaur Polo Club | © publisher, reference only | [Steam](https://store.steampowered.com/app/287980/) |

Fonts on the board: Dela Gothic One and BIZ UDPGothic, both SIL Open Font License 1.1.
