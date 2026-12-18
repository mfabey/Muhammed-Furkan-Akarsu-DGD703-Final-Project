# Passenger Pusher: content sources and licences

No paid content and no content of unknown origin is used in this project.

## Character models and animations (third party, CC0 1.0)

Author: Quaternius (https://quaternius.com). Licence: CC0 1.0 Universal
(https://creativecommons.org/publicdomain/zero/1.0/). Downloaded from poly.pizza.

- Ultimate Modular Men Pack: https://poly.pizza/bundle/Ultimate-Modular-Men-Pack-ZiH8muWqwQ
- Ultimate Modular Women Pack: https://poly.pizza/bundle/Ultimate-Modular-Women-Pack-aCBDXDdTNN

| File in `Assets/Art/Characters/` | Source model | poly.pizza page |
|---|---|---|
| `IsAdami.glb` | Business Man | https://poly.pizza/m/JFrLIKqvCH |
| `GundelikErkek.glb` | Casual Character | https://poly.pizza/m/kZ3DmIoGip |
| `Kapusonlu.glb` | Hoodie Character | https://poly.pizza/m/gKLBoRsyKe |
| `SapkaliAmca.glb` | Farmer | https://poly.pizza/m/7pn3R6hPvE |
| `SirtCantali.glb` | Adventurer (male) | https://poly.pizza/m/5EGWBMpuXq |
| `Tatilci.glb` | Beach Character | https://poly.pizza/m/DojKLcO34E |
| `ElbiseliKadin.glb` | Animated Woman | https://poly.pizza/m/nIItLV9nxS |
| `GundelikKadin.glb` | Animated Woman | https://poly.pizza/m/qJ2gsTUBHL |
| `GezginKadin.glb` | Adventurer (female) | https://poly.pizza/m/ZwF0K7WBmu |

The model files are used unchanged. Their Idle, Walk and Run clips are copied into
`Assets/Art/Animations/` by the setup script (missing bone curves are filled with the rest pose).
Colours are reassigned in the game (suit, shirt, school uniform, hair, skin).

## Plugins and packages

- DOTween (free version) 1.3.045 by Demigiant (Daniele Giardini): https://dotween.demigiant.com,
  licence: https://dotween.demigiant.com/license.php. Lives in `Assets/Plugins/Demigiant/DOTween`.
- TextMesh Pro essential resources (part of the Unity UI package, Unity Companion Licence), in
  `Assets/TextMesh Pro`. It includes the Liberation Sans font (SIL Open Font License 1.1).
- Unity packages: Universal Render Pipeline, Input System, Unity UI, glTFast.

## Font

- Murecho (ExtraBold, SemiBold), Copyright 2021 The Murecho Project Authors (https://github.com/positype/Murecho-Project),
  and M PLUS 2 (ExtraBold, Bold), Copyright 2021 The M+ FONTS Project Authors (https://github.com/coz-m/MPLUS_FONTS),
  both SIL Open Font License 1.1 (https://openfontlicense.org), from Google Fonts.
  Files: `Assets/Fonts/Murecho_ExtraBold.ttf`, `Murecho_SemiBold.ttf`, `MPLUS2_ExtraBold.ttf`, `MPLUS2_Bold.ttf`
  (static weights cut from the variable fonts), the licence texts beside them (`Murecho_License.txt`, `MPLUS2_License.txt`),
  and the TextMesh Pro font assets and ink materials generated from them (`*_SDF.asset`, `*_SDF_Ink*.mat`).
- BIZ UDPGothic (Bold), Copyright 2022 The BIZ UDGothic Project Authors, SIL Open Font License 1.1, from Google Fonts.
  Files: `Assets/Fonts/BIZUDPGothic_Bold.ttf`, `BIZUDPGothic_License.txt`, and its TextMesh Pro assets.
- Logo wordmark `Assets/Art/UI/UI_Logo_Wide.png`: set in Archivo (Omnibus-Type, SIL Open Font License 1.1) and
  composed for this project by an AI design assistant.
- UI images in `Assets/Art/UI` (v3 "door-top LCD screen" style): bezel, dot grid, ring, circle and button face are drawn
  with code for this project by an AI design assistant. The four button icons (`UI_IconPush`, `UI_IconKick`,
  `UI_IconWhistle`, `UI_IconDoorLamp`) are AI-generated images made for this project and cut out with a colour key.
- Every screen, the in-game HUD included, uses these fonts through TextMesh Pro.

## Made for this project (no third-party source)

- Train, platform, stairs, signs, posters, handles, yellow tactile strip, door markings:
  geometry and textures generated in code (`Assets/Scripts/Cevre.cs`, `Yapici.cs`).
  The train is not a copy of a real train; it is a generic commuter train with a green stripe.
- Accessories (briefcase, shoulder bag, backpack, suitcase, headphones, cane) and the gloved
  first-person arms: geometry generated in code (`YolcuGorunum.cs`, `Kollar.cs`).
- Sounds (19 files, `Assets/Audio/`): synthesized with `Tools/generate_sounds.py` (numpy and scipy).
  No recordings or samples. The departure melody is an original tune.
- UI images (`Assets/Art/UI/`): made for this project.

## AI use

The game code, the 3D scene, the synthesized sounds and the UI design were prepared with OpenBot AI
agents (Claude, Gemini and GPT models). See the README, section 10.
