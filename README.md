# Pearl Hunters AR

A VR and mixed-reality heritage game about UAE pearl diving, built in Unity 6 for Meta Quest 3.

Bu Saeed, an old pearl diver, lost Al-Qamar, the finest pearl of his life, when a shamal storm sank his dhow. The player hunts down his crew's lost treasures in his majlis, sails a sambuk out to the pearl bank, gears up like a real *ghais* and dives to bring the pearl home.

![Pearl Hunters AR overview](Docs/Showcase/00_overview_collage.png)

**Showcase video:** [PearlHunters_Showcase.mp4](https://github.com/ShezinKhais/pearl-hunters-ar/releases/tag/showcase) (9 min 37 s, 1080p)
**Game Design Document:** [Docs/Report/PearlHunters_GDD.pdf](Docs/Report/PearlHunters_GDD.pdf)

## Features

- **Two routes, one story.** Play in your own room through passthrough, where a portal opens on the floor, or in a fully virtual majlis whose door opens onto a shore, a jetty and a sambuk.
- **A voiced guide.** 82 lines in English and Gulf Arabic, with subtitles, loudness-driven lip-sync, blinking and mood-matched gestures. Arabic terms are spoken from Arabic script so the pronunciation is right.
- **A treasure hunt.** Riddles lead to a map piece, a shell and a key. A chime and controller vibration grow stronger as you get closer, and the treasure stays dark until it is found. Grab, scale (0.5x to 3x), store on the wrist inventory, and combine the shell and map into the Pearl Map.
- **The pearling season puzzle.** Put the season in order: prepare the dhow, dive, open the oysters, trade the pearls.
- **The voyage and the dive.** Sail to the pearl bank, put on the fattam, khabat and dayeen, take hold of the hajar and sink to a reef with a wreck, corals, seagrass, turtles, rays, a dugong and schools of fish. Underwater you teleport between three anchors.
- **Hands-on heritage moments.** Tug the rope to signal the seib, hold your breath with the fattam, prise open oysters (most are empty) and strike the nahham's drum.
- **Learning that sticks.** 24 heritage facts unlock as you play and collect in a gallery, and a Pearl Quiz at the end asks about the facts you met on that run.
- **Comfort and accessibility.** Seated mode, snap turn with a blink, subtitle size, high-contrast UI, vibration strength and a boundary warning in passthrough.

## Tech

| | |
|---|---|
| Engine | Unity 6000.6.4f1, Universal Render Pipeline |
| XR | OpenXR, XR Interaction Toolkit 3.7, AR Foundation 6.7, Meta OpenXR |
| Target | Meta Quest 3 over Quest Link / Air Link (PC VR); keyboard and mouse without a headset |
| Content | Scenes, meshes, materials and textures generated from code (menu **Pearl Hunters > Build Everything**); boat, creatures and reef modelled with Blender scripts in `Tools/blender` |
| Shaders | Gerstner-wave sea with shore foam and sun glitter; vertex-animated swimming for fish, rays, the dugong and seagrass |
| Audio | Edge neural TTS voice pipeline (`Tools/make_voices_mixed.py`), spatial audio, Sonniss GDC sound effects |
| Tests | 100 EditMode tests for game flow, scoring, hints, quiz and content |

### Architecture

- `GameManager` runs a state machine (Menu, Tutorial, Scan, Riddle, Hunt, Puzzle, PortalOpen / Departure, Voyage, Underwater, Chest, Ascent, Homecoming, Results); `GameFlow.CanTransition` enforces the order.
- Systems talk through events, so the narrator, UI, audio and haptics react to state changes without depending on each other.
- Pure logic (scoring, flow, hints, quiz selection, gear targets) lives in plain classes with unit tests.
- `DesktopControls` turns on automatically when no headset is found and drives the same XR interactors from the mouse and keyboard.

```
Assets/PearlHunters/
  Scripts/     Core, Gameplay, Interaction, Environment, Audio, UI, DebugTools
  Editor/      scene and asset builders, PC builds, test report
  Shaders/     sea, swimming and glow shaders
  Tests/       EditMode tests
  Scenes/      PH_Main (majlis, shore, boat), PH_Underwater (the pearl beds)
Docs/          design document, story, screenshots, sound board
Tools/         voice, audio and Blender pipelines
```

## Running it

1. Open the folder in Unity Hub with **Unity 6000.6.4f1**.
2. Open `Assets/PearlHunters/Scenes/PH_Main.unity` and press Play.
3. For VR, connect a Quest 3 with Quest Link or Air Link, with Meta Quest Link set as the OpenXR runtime. Without a headset the game switches to keyboard and mouse on its own.

To build:

- **Pearl Hunters > Build PC VR (exe)** writes the VR player to `Builds/PC`.
- **Pearl Hunters > Build PC Desktop (no VR, keyboard and mouse)** writes a borderless 1080p build to `Builds/PC_Desktop` that never starts OpenXR.

Run the tests from **Window > General > Test Runner** (EditMode), or with `PearlHunters.EditorTools.TestReport.Run()`, which writes `Docs/test-results.txt`.

## Controls

| Action | Quest Touch | Keyboard and mouse |
|---|---|---|
| Move | Left stick | WASD |
| Turn / look | Right stick (45° snap turn) | Hold right mouse button |
| Grab, press buttons | Grip, trigger | Left click |
| Use the held item (put on gear, tug the rope, join map and shell) | Trigger, or the matching movement | F |
| Pour | Tilt your hand | Hold R and move the mouse left or right |
| Scale the held item | Right stick up / down | Scroll |
| Store on the wrist | Place it in a wrist slot | I |
| Teleport (underwater) | Aim at a glowing anchor | Click a glowing anchor |
| Right-hand ray | B | |
| Menu | Left menu button | M |
| Help | | H |

## Credits

Designed and developed by **Mohammad Shezin Khaiser** for Virtual and Augmented Reality (CSCI388).

- Bu Saeed's base avatar: [Microsoft Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox) (MIT licence)
- Sound effects: [Sonniss #GameAudioGDC](https://sonniss.com/gameaudiogdc) bundles
- Guide voice: Microsoft Edge neural text-to-speech
