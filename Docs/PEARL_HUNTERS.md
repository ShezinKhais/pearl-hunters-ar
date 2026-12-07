# Pearl Hunters AR — build notes

Unity 6000.6.4f1 · URP 17.6 · XR Interaction Toolkit 3.7 · OpenXR 1.19 · AR Foundation 6.7 · Meta OpenXR 2.7
Target: Meta Quest 3 (passthrough MR), with a virtual-majlis fallback and an editor simulator path.

## Quick start

1. Open the project in Unity 6000.6.4f1.
2. Menu **Pearl Hunters → Build Everything**. This generates every texture, material, mesh, both scenes, build settings and the Quest XR config from code, so the whole project can be rebuilt with one click.
3. Menu **Pearl Hunters → Play From Main Scene**. Without a headset, the XR Interaction Simulator drives the rig.
4. In Play mode, press **F1** for the debug keys. **F2** advances one story step, which takes you from Menu to Results in about ten presses.

The delivered build is **PC VR**: `Builds/PC/PearlHuntersAR.exe` (OpenXR, played on a Quest 3 over Quest Link or Air Link; keyboard and mouse when no headset is connected). Rebuild it with **Pearl Hunters → Build PC VR (exe)**. A standalone Quest APK needs **Android Build Support** added to 6000.6.4f1 in Unity Hub, then the Android OpenXR features (Meta Quest Support, Touch controller profiles) enabled in XR Plug-in Management before building.

## Flow (single GameManager state machine)

Menu → (Tutorial, first run only) → Scan → Riddle → Hunt → Puzzle → PortalOpen → Underwater → Chest → Results → Replay or Menu

`GameFlow.CanTransition` enforces the order: you cannot skip the puzzle or open the chest before diving. Every other system listens to `GameManager.StateChanged`.

## Rubric coverage (Task 2, 50 marks)

| Rubric item | Where it lives |
|---|---|
| Immersive virtual environment (10) | `PH_Underwater`: rolling seabed, dhow wreck with ribs and a fallen mast, about 100 coral pieces (branch, fan, brain), swaying kelp forest, rocks, oyster beds, 3 instanced fish schools, bubbles, marine snow, light shafts, animated caustics cookie, teal exponential fog. The virtual majlis fallback has a Sadu rug, majlis seating, a dallah, lanterns and ceiling beams. |
| Teleportation (5) | 3 glowing `TeleportationAnchor`s (arrival, wreck, treasure) 5 to 6 m apart. Teleport and snap turn are on only underwater (`LocomotionGate`); the AR room is room-scale walking. |
| Grab / scale / reposition (10) | `XRGrabInteractable` clues. Thumbstick scales 0.5× to 3× (`ScaleWhileHeld`). Wrist sockets accept only their own item (`InventorySocket`). Shell + map combine into the Pearl Map, which lands in the same hand. Left hand ray, right hand direct, B toggles the right-hand ray. |
| Haptics + audio (5) | Hot/cold hint on vibration, chime pitch/volume and glow together (`HotColdHint`). Eight distinct vibration patterns (`HapticsService`). 3D sound on the portal hum, the guide's voice, clue chimes, wreck creak and bubbles. |
| UI (5) | World-space menu, tutorial, settings, heritage gallery, scan prompt, lazy-follow subtitles, fact toasts, puzzle panel, results, wrist pause menu and wrist objective HUD. Hover and press give a tick sound and haptic. |
| Lighting (2) | Baked GI in both scenes (Progressive GPU, Shadowmask, AO): one lightmap each, with a mixed directional light, baked lanterns and window fill in the majlis, and a 128-probe grid underwater. The room walls are real-size meshes with generated lightmap UVs, so they bake cleanly. Underwater, only the seabed, ridges and rocks are lightmapped, and the wreck, coral and props take light from the probes. Emissive clues stand in for big virtual lights in AR. **Pearl Hunters → Bake Lighting** bakes both scenes. |
| Story (10) | "The Moon of Bu Saeed": a prologue, 5 chapters and an epilogue with title cards and a fully voiced guide (82 lines, English and Arabic). Riddles chain map → shell → key, the story unlocks facts as they are spoken, and the run ends with the Pearl Quiz. See `Docs/STORY.md`. |
| Realistic scenarios (3) | Real pearling tools placed underwater (dayeen basket, hajar stone, fattam nose clip, rope). The 4-step season puzzle teaches the real order of a pearling season. |

## Features beyond the spec

- **Underwater heritage moments:** signal the seib with the rope, wear the fattam and hold your breath, open oysters (most are empty), and play the nahham's drum to start the crew's song.
- **Emirati Arabic phrases:** 9 native-voiced Gulf Arabic phrases, with transliterated subtitles.
- **World building (seabed):** sunlit sea surface overhead, reef ridges framing the basin, a seagrass meadow with a grazing dugong, green and hawksbill turtles, two stingrays, hammour and a 60-strong sardine shoal, table corals, tube sponges, anemones, lattice sea fans, spilled jahla jars and a grapnel anchor by the wreck.
- **World building (majlis):** arish palm-frond ceiling, masnad bolsters, a brass-studded mandoos chest, a smoking mabkhara, finjan cups, a model sambuk on a shelf, a latticed window onto the Gulf at golden hour, and a barjeel vent.
- **UAE chart:** the Pearl Map and the wall chart show the real UAE coastline with Abu Dhabi, Dubai, Sharjah, Ras Al Khaimah, Dalma, Marawah, Sir Bani Yas, the pearl beds and the wreck.
- **New things to do:** pour gahwa from the dallah into a finjan (beside Bu Saeed in any room), find the crew's 5 lost pearls on the seabed, spot the dugong, and point at the mandoos and barjeel to learn about them. These add 5 facts (21 in total) and 5 quiz questions.
- **Wreck and reef detail:** the sambuk wreck has lengthwise planking with stepped strakes, a raised stern castle with a broken rail, sagging rigging from the mast stump, and splintered plank ends at the breach. Brain corals have meandering grooves with a normal map, and the sea fans are an organic branching lattice.
- **Surface detail:** normal maps on sand, wood, wreck timber, rock, plaster, fabric and palm matting; textured fish skins; turtle scutes.
- **Budget:** after optimisation the underwater scene is about 262k triangles before culling and the main scene (majlis, shore and sambuk) about 221k. Verify 72 FPS on the headset with the OVR Metrics Tool.
- **Heritage codex:** 21 facts, unlocked by finding clues, storing them, solving the puzzle, inspecting underwater tools and opening the chest. Browsable in the gallery and saved between sessions.
- **Pause, resume and save:** the wrist menu pauses the timer, hints and haptics. Progress checkpoints to JSON, and **Continue hunt** restores the timer, hints and found clues.
- **Accessibility:**
  - Seated mode: clues spawn within reach, the right-hand ray stays on, and you can point and trigger to enter the portal.
  - High-contrast theme and a subtitle size slider.
  - Subtitles are forced on when there is no voice clip.
  - Colour-blind-safe clue colours (Okabe-Ito) with distinct shapes.
  - Repeat-riddle button and a boundary vignette at the edge of the play space.
- **Procedural sound library (`SynthKit` / `SfxLibrary`):** 28 cues (chimes, thuds, whooshes, rumbles, bubbles, wood creak, a Hijaz-scale music pad), all licence-free. Any cue can be replaced with a recorded or AI-generated clip through a `SfxOverrides` asset in `Resources/PearlHunters/`.
- **Voice lines:** all 82 lines are voiced with one multilingual neural voice (Microsoft Edge TTS, `en-US-AndrewMultilingualNeural`), English and Arabic alike, in `Resources/PearlHunters/Voice/` (.ogg), and play spatially from the guide. Regenerate them with `python Tools/make_voices_mixed.py`.
- **Pearl Quiz:** 3 questions on the facts met this run, with feedback on every answer, a rank, and a saved best.
- **Sound board:** run **Pearl Hunters → Export Sound Board**, then `python Tools/build_soundboard.py`. This writes `Docs/SoundBoard/index.html`, which plays every game sound (all except the voice lines), grouped by where it is heard and labelled as a recording or synthesised. Serve the folder with `python -m http.server` so the audio plays in a browser.
- **Debug and testing:** F-key console with an FPS overlay, an editor simulator guard, 100 EditMode tests (**Pearl Hunters → Run Tests**, results in `Docs/test-results.txt`), and preview shots (**Pearl Hunters → Capture Preview Shots**, saved to `Docs/Screenshots`).

## Scoring

1000 − time penalty (1 point per second after the first 5 minutes, capped at 500) − 100 per hint. 3 pearls at 800 or more, 2 pearls at 500 or more, otherwise 1.

## Code map

`Assets/PearlHunters/Scripts`
- `Core/`: GameManager, GameFlow, ScoreCalculator, SaveSystem, HeritageDatabase, StoryLines, PlayerRig, HapticsService
- `Interaction/`: ClueItem, HotColdHint, ScaleWhileHeld, InventorySocket, GlowVisual, HandModeController
- `Gameplay/`: ClueDirector, CluePlacement, FloorScanner, EnvironmentModeController, PortalController, SceneFlow, ScreenFader, SequencePuzzle, PearlChest, GuideSpirit, Narrator, LocomotionGate, BoundaryWarning
- `Environment/`: ProcMesh, ProcTextures, FishSchool, UnderwaterEnvironment, UnderwaterDirector, FactProp, AmbientMotion, AmbientEmitter
- `UI/`: UIManager, UIFactory, UITheme, Themed, WorldPanel, WristHud
- `Audio/`: SynthKit, SfxLibrary, SfxOverrides, AudioService
- `Editor/`: AssetForge, MainSceneBuilder, UnderwaterSceneBuilder, PearlHuntersMenu, PreviewShots, TestReport

## Still to do

- Install Android Build Support, build to Quest, and profile with the OVR Metrics Tool (target 72 FPS).
- **Rebuild Scenes** regenerates both scenes and discards the bake, so run **Pearl Hunters → Bake Lighting** again after any rebuild (about two minutes).
- Optional: replace the procedural dhow wreck, chest and guide with higher-detail models. Record every asset's name, author and licence in the credits.
- In the editor, the XR Interaction Simulator reports the head at floor height after the underwater move. This is a simulator tracking-mode quirk; check head height on device.

## Asset credits

Textures, meshes and most sound effects are generated by code in this project. Underwater ambience, bubbles, the hull creak, plunge, water whooshes, latch, coins, the shell snap, the seib's rope, the chest creak, the map page turn, breaths, the shoreline and the UI click are curated from the Sonniss #GameAudioGDC 2023/2024 bundles (royalty-free, no attribution required, licence in the bundle folders). The guide's voice lines were generated with Microsoft Edge neural text-to-speech (voice `en-US-AndrewMultilingualNeural`); credit it in the video. Add an entry here for each imported asset.
