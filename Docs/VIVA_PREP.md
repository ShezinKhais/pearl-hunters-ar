# Pearl Hunters AR: viva prep

Numbers below are counted from the code (3 Dec). Where the older docs disagree, the code wins (see "Doc mismatches" at the end).

## 1. The 60-second pitch

Pearl Hunters is a VR / mixed-reality heritage game about UAE pearl diving, built in **Unity 6000.6.4f1** with **URP**, **OpenXR** and the **XR Interaction Toolkit 3.7**, for **Meta Quest 3**. The guide, **Bu Saeed**, is the spirit of a pearl diver whose finest pearl, **Al-Qamar** ("the Moon"), sank in a shamal storm. The player:
1. Solves three riddles to find the crew's treasures (map, shell, key) using a hot/cold vibration hint.
2. Joins the shell and map into the Pearl Map, then orders the four steps of a pearling season.
3. Walks to the jetty, sails out on a sambuk and puts on real diving gear (fattam, khabat, dayeen, hajar).
4. Dives to the reef, teleports between anchors and does four hands-on heritage moments.
5. Opens the chest at the wreck, sails home (Al-Qafal), gets a score and takes the Pearl Quiz.

Everything teaches real heritage: **24 facts** in a gallery, **82 voiced lines** in English and Gulf Arabic, and a **21-question** quiz pool.

## 2. Tech stack (memorise)

| | |
|---|---|
| Engine | Unity 6000.6.4f1 (Unity 6), Universal Render Pipeline 17.6 |
| XR | OpenXR 1.19, XR Interaction Toolkit 3.7, XR Hands, AR Foundation 6.7, Meta OpenXR 2.7 (passthrough, plane detection) |
| Input | New Input System (Touch controllers, plus keyboard and mouse fallback) |
| Delivered build | Windows PC VR exe, played on Quest 3 over **Quest Link / Air Link**. No standalone APK: Android Build Support wasn't installed. |
| Scenes | `PH_Main` (majlis, shore, jetty, sambuk) and `PH_Underwater` (pearl beds), with the underwater scene loaded **additively** |
| Code | about 12,700 lines of runtime C# and 4,300 lines of editor tooling, in one `PearlHunters` assembly |
| Tests | 100 EditMode tests, all passing (`Docs/test-results.txt`) |

## 3. Architecture (the question you will almost certainly get)

- **One state machine.** `GameManager` holds the state:
  `Menu → Tutorial → Scan → Riddle → Hunt → Puzzle → (PortalOpen | Departure → Voyage) → Underwater → Chest → Ascent → Homecoming → Results`.
  - `GameFlow.CanTransition` is a pure table of allowed moves, so you can't skip the puzzle or open the chest before diving.
- **Event-driven.** Systems don't call each other. They listen to `GameManager.StateChanged`, `FactUnlocked`, `PauseChanged` and `SettingsChanged`. That keeps UI, audio, the guide and gameplay decoupled.
- **Pure logic split from MonoBehaviours, so it can be unit tested without a scene:**
  - `ScoreCalculator`, `GameFlow`, `SequenceLogic` (puzzle rules), `CluePlacement` (hiding rules), `HeritageQuiz`
  - `HotColdHint.HeatFor` / `ChimeVolume`, `DiveGear.AtTarget`
- **Services:** `AudioService` (pooled one-shots, 3D loops, volume buses), `HapticsService` (8 named patterns), `Narrator` (line queue, subtitles, spatial voice).
- **One persistent rig.** `PlayerRig` survives into the underwater scene. `SceneFlow` fades, loads the scene additively and moves the same XR rig to `UnderwaterSpawn`. The underwater scene has no rig of its own.
- **Save.** `SaveSystem` writes a JSON file in `persistentDataPath` and never throws: a corrupt file falls back to defaults. It stores best score, unlocked facts, settings and a checkpoint for **Continue hunt**.
- **Scenes generated from code.** Editor scripts (`MainSceneBuilder`, `UnderwaterSceneBuilder`, `JourneyBuilder`, `WorldDressing`, `AssetForge`) build both scenes, textures, meshes and materials. **Pearl Hunters > Build Everything** rebuilds the whole project, so merges never conflict on scene files.

## 4. Rubric item by item: what to say and where it is

### Immersive environment (10)
- **Underwater (`UnderwaterSceneBuilder`, `WorldDressing`):**
  - Seabed, reef ridges, the sambuk wreck (ribs, fallen mast, torn sail), about 100 coral pieces, kelp, rocks and oyster beds.
  - Sea life: turtles, stingrays, a dugong, hammour and a sardine shoal.
  - Atmosphere: light shafts, caustics, marine snow and teal fog (`UnderwaterEnvironment`).
- **Majlis:**
  - Furnishings: Sadu rug, masnad bolsters, mandoos chest, mabkhara, dallah and finjan, a model dhow, a palm-frond ceiling.
  - A real 3D window view over the Gulf at golden hour (`WindowView`, `SkyFollow`, so there's no parallax on the sky).
- **Journey (`JourneyBuilder`):** a carved door, terrace, steps to the beach, jetty and the sambuk. `SambukBoat` handles the sail, spray and wake.
- **Models:** procedural meshes (`ProcMesh`, `ProcModels`, `ProcProps`, `ProcCreatures`), Blender-scripted models (coffee set, sea life), and Bu Saeed from **Microsoft Rocketbox** (MIT licence: `RocketboxGuide`, with a fallback to the Blender model in `GuideModel`).

### Teleportation (5)
- There are 3 glowing `TeleportationAnchor`s underwater (arrival, wreck, treasure), 5–6 m apart.
- `LocomotionGate` makes teleport **underwater only**. Above water you walk with `SmoothLocomotion`: the left stick moves with ease-in/out, and the rig follows the ground for stairs and the boat deck.
- Teleport is suppressed while scaling a held object, because the same thumbstick is used.
- `UnderwaterDirector` adds the teleport sound and haptics, and the guide follows you between anchors.

### Grab, scale, reposition (10)
- Clues are `XRGrabInteractable`s (`ClueItem`).
- `ScaleWhileHeld`: the thumbstick up/down scales 0.5× to 3×. Page Up/Down does the same in the simulator.
- `InventorySocket`: wrist slots accept only their own clue type, with a chime, a pulse and a fact the first time.
- The shell and map combine into the Pearl Map (`ClueDirector.Combine`), which lands in the same hand.
- Hands (`HandModeController`): the left hand has a ray plus direct grab; the right hand is direct only, and **B** toggles a right-hand ray.
- Other grabbables: the dallah (pour by tilting, `GahwaPour`), finjans (`FinjanCup`: sip, shake for "enough", hand one to Bu Saeed), keepsakes, the mandoos lid and dive gear.

### Haptics and audio (5)
- **Hot/cold (`HotColdHint`):** vibration starts within **1.5 m** and pulses faster and stronger on the **nearer hand**. A quiet chime starts within **0.8 m**, its pitch rises 0.8→1.7 as you close in, and it ducks while Bu Saeed speaks. **The clue itself stays dark until you pick it up**, so it's a real search.
- `HapticsService` has **8 named patterns**: Tick, Correct (one clean pulse), Wrong (double buzz), Combine (rising triple), PortalOpen (long rising rumble), ChestOpen (three heavy knocks then a swell), Teleport (soft whoosh) and FactUnlock (two light taps). All are scaled by a vibration slider. The hot/cold pulses are generated separately in `HotColdHint`.
- **Audio:**
  - 3D spatial voice from the guide's mouth.
  - About 40 sound cues: some synthesised in code (`SynthKit`, licence-free), and real recordings curated from the **Sonniss GDC** bundles (royalty-free).
  - Underwater mix (`UnderwaterAudio`): a reverb zone, a low-pass on the listener that deepens while wearing the fattam, and a distant "ya mal" crew song every 30–45 s.

### UI (5)
- Everything is world-space uGUI built in code (`UIFactory`, `UIManager`), at 1 px = 1 mm. `WorldPanel` fades panels in and out. Follow panels (subtitles) lazily track the head; static panels glide back into view if you turn away.
- The panels:
  - Main menu, tutorial (different pages for headset and keyboard), settings, heritage gallery.
  - Subtitles, fact toasts, chapter title cards.
  - Puzzle panel, results, Pearl Quiz, credits.
  - Wrist pause menu, and a wrist HUD (objective, treasures, time).
- Hover gives a tick sound plus haptic (`UIHoverFeedback`).
- Two themes (`UITheme`): "Pearl & Sea" and high contrast.

### Lighting (2)
- Baked GI in both scenes: Progressive GPU, Shadowmask, AO, one lightmap each.
- Majlis: a mixed directional light, baked lanterns and window fill.
- Underwater: a 128-probe light-probe grid. Only the seabed, ridges and rocks are lightmapped; the wreck, coral and props take light from the probes.
- Moving caustics come from a light cookie. Emissive clues and anchors stand in for extra real lights (cheaper).
- **Pearl Hunters > Bake Lighting** rebakes. Rebuilding the scenes discards the bake, so you rebake after.

### Story (10)
- **"The Moon of Bu Saeed":** a prologue, 7 chapters (Captain's Map, House of the Pearl, Merchant's Key, Great Season, Departure, Beneath the Waves, Homecoming) and an epilogue, each with a title card.
- Bu Saeed, Bu Rashid (the captain), Mariam (his daughter) and Al-Qamar are **fictional**. Every practice, tool and term is **real**.
- **82 voiced lines**, including **12 Gulf Arabic phrases** (marhaba, shoof, zain, yizak Allah khair, tawakkalna, yalla, masha'Allah, al-hamdulillah 'ala al-salama, ya mal, tafaddal, subhan Allah, bil-hana).
- Lines unlock gallery facts as they're spoken (`StoryLines`).
- `GuideSpirit` handles lip-sync (an amplitude envelope drives facial blendshapes), blinking and turning to face you. `GuideGestures` picks a motion-capture gesture from the mood of each sentence.

### Realistic scenarios (3)
- Real pearling tools: fattam (nose clip), khabat (finger guards), dayeen (basket), hajar (stone weight), the seib's rope.
- The season puzzle teaches the real order of a season.
- Underwater moments: `SeibRopeMoment` (tug twice), `NoseClipMoment` (breath counter, muffled sound), `OysterMoment` (most are empty, like real life), `DrumMoment` (the nahham's work song).

## 5. Things beyond the spec (good to mention)
- **Two routes:**
  - Passthrough MR: `FloorScanner` uses AR plane detection to find the floor, then a floor portal opens (`PortalController`).
  - Virtual majlis fallback: door → jetty → sambuk (`JourneyDirector`).
  - `EnvironmentModeController` picks the route: Automatic, Real room or Virtual majlis.
- **Accessibility:**
  - Seated mode (clues within reach, the ray always on, enter the portal by pointing).
  - High contrast, a subtitle size slider, subtitles forced on when there's no audio.
  - Okabe-Ito colour-blind-safe clue colours.
  - A repeat-riddle button and a boundary vignette (`BoundaryWarning`).
- **Comfort:** the fade is a head-locked quad and the camera never moves during it (`ScreenFader`). Snap turn, smooth eased walking, and creatures keep their distance.
- **Desktop fallback:** `DesktopControls` turns on automatically when no headset is found (WASD, right mouse to look, click to grab, R pour, F use, scroll scale, I wrist, M menu, H help).
- **Pause, resume and save:** the wrist menu pauses the timer, hints and haptics, and Continue restores the checkpoint.
- **Scoring:** `1000 − 1 point per second after 5 minutes (penalty capped at 500) − 100 per hint`. 3 pearls at ≥800, 2 at ≥500, otherwise 1. A best score is saved.
- **Performance:**
  - Triangle budget about 262k underwater and 221k in the main scene.
  - Fish schools in one GPU-instanced draw call each (`FishSchool`).
  - `MaterialPropertyBlock`s for glow (`GlowVisual`), so shared materials stay batched.
  - Baked lighting, and `AmbientMotion` sway/bob instead of Animators.

## 6. Challenges and how we fixed them (real ones, in the code)
1. **The PC build's render pipeline crashed every frame.** An *inactive* SSAO renderer feature had its shader resources stripped from the player build, so URP threw an exception each frame (a 386k-line log). Fix: remove the feature from `PC_Renderer`. The log dropped to about 2k lines with no exceptions.
2. **UI showed in the left eye only over Quest Link.** The Meta OpenXR package re-enables the OpenXR *Composition Layers* feature, which breaks stereo submission on PC. `XRFeatureGuard` turns it off for Standalone.
3. **The headset stuck on the Link loading screen.** XR Management tries OpenXR once at startup; if Link isn't ready yet, it fails silently. `XRStartupRetry` keeps retrying.
4. **The view dropped into the floor.** The XR Interaction Simulator fought the real headset's pose (`SimulatorGuard` only allows the simulator with no headset, and never in builds). Link without a boundary reports a wrong floor (`HeadHeightGuard` safety net, plus `FloorCalibration`: touch the real floor and pull the trigger, or nudge ±2 cm).
5. **Bu Saeed was invisible underwater.** He was a child of "Room Content", which is deactivated in underwater mode. `UnderwaterDirector` unparents him while you're underwater and restores him after.
6. **The story could stick on a riddle.** If the narrator went idle without moving on, the game stayed in Riddle. `ClueDirector` has a watchdog: after 2 s of silence it moves to Hunt and gives a tip.
7. **The gahwa didn't reset between runs.** `GahwaPour.ResetRun()`, called from `GahwaSet`.
8. **Accidental quits.** The resting controller ray pointed at Quit, so Quit (and Reset progress) now need two presses within 3 s.
9. **Arabic pronunciation in TTS.** English voices mangle words like *fattam* or *nakhuda*. `Tools/make_voices_mixed.py` sends every Arabic term to the voice in vowelled Arabic script inside the English sentence, and one multilingual voice speaks both languages, so Bu Saeed sounds like one man code-switching.
10. **Hot/cold was too easy at first,** because the glow gave the clue away. The clue now stays dark, and the hint is vibration plus a close-range chime.
11. **Scrolling, thumbstick and teleport conflicts.** The thumbstick scales held objects and also teleports, so `LocomotionGate` suppresses teleport while scaling.

## 7. Testing
- **100 EditMode tests**, in `Tests/EditMode`: `CoreRulesTests`, `ComfortAndHospitalityTests`, `HeadHeightTests`. They cover state transitions, scoring, puzzle rules, clue placement, quiz rounds, the hot/cold maths, the Arabic data, gear placement and head height.
- **Pearl Hunters > Run Tests** writes `Docs/test-results.txt`.
- `DebugConsole` (editor and dev builds): F2 advances one step (Menu to Results in about ten presses), F3 brings the nearest clue, F4 hint, F6 FPS overlay.
- `Docs/playthrough_audit.txt` is a logged run through every state.
- An expert-review pass before submission found and fixed bugs 5 to 7 above. Each was reproduced in Play mode, then re-tested.

## 8. Likely questions, short answers
- **"Where's the AR?"** "The headset path supports passthrough MR. AR Foundation plane detection finds your real floor and a portal opens in your room (`FloorScanner`, `PortalController`). Without passthrough it falls back to a virtual majlis. We delivered the PC VR build over Link because Android Build Support wasn't installed, so we couldn't build a standalone APK."
- **"Did you test on the headset?"** Answer honestly. The exe runs; VR over Link is set up, but standalone Quest performance (72 fps with the OVR Metrics Tool) wasn't profiled.
- **"Why one state machine?"** One source of truth, systems decoupled through events, and the transition rules are testable without a scene.
- **"How does lip-sync work?"** `Narrator` builds an amplitude envelope from the voice clip (`BuildEnvelope`). `MouthOpen` drives the jaw and mouth blendshapes each frame.
- **"How are clues hidden?"** `CluePlacement` rules: at least 1 m from the player, the portal and each other, inside the play area, resting on a surface. In the virtual room they use authored `ClueHideSpot`s.
- **"Why generate scenes from code?"** Reproducible, easy to diff, and the whole project rebuilds in one click.
- **"What are the AI packages in the manifest?"** `com.unity.ai.assistant` is the editor's AI assistant (editor-only). `com.unity.ai.inference` (Sentis) is installed but not used by the game code, and it only adds shader warnings at build time.
- **"Where does the voice come from?"** Microsoft Edge neural text-to-speech, voice `en-US-AndrewMultilingualNeural`, generated by our own Python tool. No API key is needed.
- **"Assets you didn't make?"** Microsoft Rocketbox avatar (MIT) for Bu Saeed, and Sonniss GDC sound recordings (royalty-free). Everything else is procedural or Blender-scripted.
- **"What would you do next?"** A Quest APK with profiling, more puzzles, multiplayer crew roles, and a recorded native Emirati voice actor.

## 9. Doc mismatches to know about
- `PEARL_HUNTERS.md` says "21 facts" and "9 Arabic phrases" in a couple of places. The code has **24 facts** and **12 phrases**.
- The rubric table and the video script say clues glow as you get close. In the code, **the clue stays dark** until picked up; the hint is vibration plus the chime.
- `ShowcaseDirector` / `ShowcaseVideo` are unfinished video-recording dev tools added after submission. They aren't in the submitted zips.
