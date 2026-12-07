using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PearlHunters.UI
{
    /// <summary>
    /// Builds and drives every world-space panel: main menu, tutorial, settings, heritage gallery,
    /// scan prompt, subtitles, fact toasts, results and the wrist pause menu.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        WorldPanel menu, tutorial, settings, gallery, scan, results, subtitles, toast;
        Canvas wristCanvas;
        TextMeshProUGUI menuBest, subtitleSpeaker, subtitleText, toastText, scanText, wristStatus, galleryCount;
        Image scanFill;
        Button continueButton, startButton;
        TextMeshProUGUI menuHint;
        TMP_Text quitLabel;
        float quitArmedUntil;
        WorldPanel returnTo;
        Coroutine toastRoutine;
        InputAction menuAction;

        // results widgets
        TextMeshProUGUI resTime, resClues, resHints, resScore, resFactTitle, resFactBody, resBest;
        readonly List<Image> pearlIcons = new List<Image>();

        // gallery
        readonly List<(TextMeshProUGUI title, TextMeshProUGUI body)> cards = new List<(TextMeshProUGUI, TextMeshProUGUI)>();
        int galleryPage;
        const int CardsPerPage = 4;

        // tutorial
        int tutorialPage;
        TextMeshProUGUI tutTitle, tutBody, tutPageLabel;
        static (string title, string body)[] TutorialPages => DesktopControls.Active ? DesktopPages : HeadsetPages;
        static readonly (string title, string body)[] DesktopPages =
        {
            ("Welcome, diver", "No headset found, so you are playing with keyboard and mouse.\nWASD walks. Hold the RIGHT mouse button and move the mouse to look around."),
            ("Grab", "Point at a treasure with the mouse and hold the LEFT button to pick it up.\nLet go of the button to drop it. Click buttons on panels the same way."),
            ("Inspect and use", "Scroll the wheel to enlarge or shrink what you hold.\nHold R to tilt it (pour the gahwa) and press F to use it."),
            ("Wrist inventory", "Your left wrist has three slots: map, shell and key.\nPress I while holding a treasure to store it there."),
            ("Hot and cold", "Treasures hum and glow more strongly as you get near.\nPress M to pause (riddle, hint, settings) and H to show or hide the controls."),
        };
        static readonly (string title, string body)[] HeadsetPages =
        {
            ("Welcome, diver", "Clear at least 2 x 2 metres of floor. You will see your room the whole time.\nYou can play standing, walking or seated (Settings > Seated mode)."),
            ("Grab", "Reach out with your right hand and squeeze the GRIP button to grab a treasure.\nYour left hand has a ray: point and squeeze grip to pull things to you."),
            ("Inspect and scale", "While holding a treasure, push the thumbstick UP to enlarge it and DOWN to shrink it (0.5x to 3x).\nPress the TRIGGER to use it."),
            ("Wrist inventory", "Your left wrist has three slots: map, shell and key.\nPlace a treasure near its slot and let go to store it."),
            ("Hot and cold", "Treasures hum, glow and make your controllers tremble when you are near.\nPress B to give your right hand a ray. Press the MENU button on your left controller to pause."),
        };

        void Awake()
        {
            Instance = this;
            menuAction = new InputAction("PH Menu", InputActionType.Button);
            menuAction.AddBinding("<XRController>{LeftHand}/menuButton");
            menuAction.AddBinding("<XRController>{LeftHand}/{Menu}");
            menuAction.AddBinding("<Keyboard>/m");
            menuAction.performed += _ => ToggleWristMenu();
            menuAction.Enable();
        }

        void OnDestroy()
        {
            menuAction?.Disable();
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            var gm = GameManager.Instance;
            UITheme.SetHighContrast(gm != null && gm.Settings.highContrast);
            BuildMenu();
            BuildTutorial();
            BuildSettings();
            BuildGallery();
            BuildScan();
            BuildSubtitles();
            BuildToast();
            BuildResults();
            BuildWristMenu();
            BuildChapterCard();
            BuildQuiz();
            BuildCredits();

            Narrator.LineStarted += OnLineStarted;
            Narrator.ChapterStarted += OnChapter;
            DesktopControls.ModeChanged += OnInputModeChanged;
            Narrator.LineEnded += OnLineEnded;
            FloorScanner.ProgressChanged += p => UIFactory.SetProgress(scanFill, p);
            if (gm != null)
            {
                gm.StateChanged += OnState;
                gm.FactUnlocked += OnFactUnlocked;
                gm.SettingsChanged += OnSettingsChanged;
                gm.PauseChanged += OnPause;
                OnState(GameState.Boot, gm.State);
            }
        }

        void OnDisable()
        {
            Narrator.LineStarted -= OnLineStarted;
            Narrator.LineEnded -= OnLineEnded;
            Narrator.ChapterStarted -= OnChapter;
            DesktopControls.ModeChanged -= OnInputModeChanged;
        }

        /// <summary>Headset found or lost: the menu hint and tutorial pages describe the controls in use.</summary>
        void OnInputModeChanged(bool desktop)
        {
            RefreshMenu();
            if (tutorial != null && tutorial.Visible) { tutorialPage = Mathf.Min(tutorialPage, TutorialPages.Length - 1); RefreshTutorial(); }
        }

        // ================================================================== state routing

        void OnState(GameState from, GameState to)
        {
            HideAllMain();
            switch (to)
            {
                case GameState.Menu:
                    RefreshMenu();
                    menu.Show(true);
                    AudioService.PlayMusic(Sfx.MenuMusicLoop);
                    break;
                case GameState.Tutorial:
                    tutorialPage = 0;
                    RefreshTutorial();
                    tutorial.Show(true);
                    AudioService.Play2D(Sfx.PageTurn, 0.5f);
                    break;
                case GameState.Scan:
                    // the "look around slowly" panel only matters when a real floor is being found
                    if (EnvironmentModeController.Instance == null || EnvironmentModeController.Instance.ShouldUsePassthrough()) scan.Show(true);
                    break;
                case GameState.Results:
                    FillResults(GameManager.Instance.LastResult);
                    results.Show(true);
                    StartCoroutine(StarPops(GameManager.Instance.LastResult.stars));
                    break;
            }
            if (to == GameState.Menu || to == GameState.Results) GameManager.Instance?.SetPaused(false);
            if (wristCanvas != null) wristCanvas.gameObject.SetActive(false);
        }

        void HideAllMain()
        {
            foreach (var p in new[] { menu, tutorial, settings, gallery, scan, results, quiz, credits })
                if (p != null && p.Visible) p.Show(false);
        }

        void OnSettingsChanged()
        {
            var st = GameManager.Instance.Settings;
            UITheme.SetHighContrast(st.highContrast);
            if (subtitles != null) subtitles.transform.localScale = Vector3.one * UIFactory.MetersPerPixel * st.subtitleScale;
        }

        // ================================================================== main menu

        void BuildMenu()
        {
            menu = MakePanel("MainMenu", new Vector2(900, 1020), 1.3f, -0.05f, out var col, spacing: 14);
            col.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;   // stays balanced with or without Continue
            var title = UIFactory.Label(col, "PEARL HUNTERS", 78, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold);
            title.characterSpacing = 6;
            title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;   // one line: it used to wrap and spill over the top edge
            title.enableAutoSizing = true; title.fontSizeMin = 48; title.fontSizeMax = 78;
            UIFactory.Layout(title.gameObject, 96);
            UIFactory.Layout(UIFactory.Label(col, "An interactive UAE pearl-diving heritage hunt", 30, ThemeRole.Muted, TextAlignmentOptions.Center, FontStyles.Italic).gameObject, 40);
            UIFactory.Divider(col, 420f);
            Spacer(col, 6);
            continueButton = UIFactory.Button(col, "Continue hunt", () => GameManager.Instance.ContinueRun(), true);
            startButton = UIFactory.Button(col, "Start the hunt", () => GameManager.Instance.StartNewRun(), true);
            UIFactory.Button(col, "How to play", () => { menu.Show(false); tutorialPage = 0; RefreshTutorial(); tutorial.Show(true); });
            UIFactory.Button(col, "Heritage gallery", () => OpenSub(gallery, menu));
            var subRow = UIFactory.Row(col, 84);
            subRow.GetComponent<LayoutElement>().flexibleHeight = 0f;   // the menu column hands spare height to flexible rows; keep this one button-sized
            UIFactory.Button(subRow.transform, "Settings", () => OpenSub(settings, menu));
            UIFactory.Button(subRow.transform, "Credits", () => OpenSub(credits, menu));
            quitLabel = UIFactory.Button(col, "Quit", Quit).GetComponentInChildren<TMP_Text>();
            Spacer(col, 4);
            menuBest = UIFactory.Label(col, "", 28, ThemeRole.Accent);
            UIFactory.Layout(menuBest.gameObject, 38);
            menuHint = UIFactory.Label(col, "", 24, ThemeRole.Muted);
            UIFactory.Layout(menuHint.gameObject, 32);
        }

        void RefreshMenu()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            continueButton.gameObject.SetActive(gm.HasCheckpoint);
            // one gold button only: Continue when there is a hunt to go back to, otherwise Start
            UIFactory.SetButtonStyle(startButton, !gm.HasCheckpoint);
            UIFactory.SetButtonText(startButton, gm.HasCheckpoint ? "New hunt" : "Start the hunt");
            menuHint.text = DesktopControls.Active ? "Click to choose    M  pause    H  controls" : "Point and pull the trigger to choose";
            menuBest.text = gm.Data.bestScore > 0
                ? $"Best score {gm.Data.bestScore}  {Stars(gm.Data.bestStars)}    Facts {gm.Data.unlockedFacts.Count}/{HeritageDatabase.Count}"
                : $"Heritage facts discovered {gm.Data.unlockedFacts.Count}/{HeritageDatabase.Count}";
        }

        /// <summary>
        /// Quit needs two presses within 3 s. The resting controller ray points at the bottom of the menu,
        /// so a single trigger press meant to start the game could land on Quit and end the session.
        /// </summary>
        void Quit()
        {
            if (Time.unscaledTime > quitArmedUntil)
            {
                quitArmedUntil = Time.unscaledTime + 3f;
                if (quitLabel != null) quitLabel.text = "Press again to quit";
                CancelInvoke(nameof(DisarmQuit));
                Invoke(nameof(DisarmQuit), 3f);
                return;
            }
            Debug.Log("[PearlHunters] Quit confirmed");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void DisarmQuit()
        {
            quitArmedUntil = 0f;
            if (quitLabel != null) quitLabel.text = "Quit";
        }

        void OpenSub(WorldPanel sub, WorldPanel from)
        {
            returnTo = from;
            if (from != null)
            {
                sub.transform.SetPositionAndRotation(from.transform.position, from.transform.rotation);
                from.Show(false);
                sub.Show(true, reposition: false);
            }
            else sub.Show(true);
            if (sub == gallery) { galleryPage = 0; RefreshGallery(); }
        }

        void CloseSub(WorldPanel sub)
        {
            sub.Show(false);
            if (returnTo != null) { returnTo.Show(true, reposition: false); returnTo = null; }
        }

        // ================================================================== tutorial

        void BuildTutorial()
        {
            tutorial = MakePanel("Tutorial", new Vector2(980, 720), 1.3f, -0.05f, out var col);
            tutTitle = UIFactory.Label(col, "", 56, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Layout(tutTitle.gameObject, 76);
            UIFactory.Divider(col, 300f);
            tutBody = UIFactory.Label(col, "", 36, ThemeRole.Body);
            tutBody.lineSpacing = 12f;
            UIFactory.Layout(tutBody.gameObject, 300);
            tutPageLabel = UIFactory.Label(col, "", 26, ThemeRole.Muted);
            UIFactory.Layout(tutPageLabel.gameObject, 36);
            var row = UIFactory.Row(col, 84);
            UIFactory.Button(row.transform, "Back", () => { if (tutorialPage > 0) { tutorialPage--; RefreshTutorial(); } });
            UIFactory.Button(row.transform, "Skip", FinishTutorial);
            UIFactory.Button(row.transform, "Next", () =>
            {
                if (tutorialPage < TutorialPages.Length - 1) { tutorialPage++; RefreshTutorial(); }
                else FinishTutorial();
            }, true);
        }

        void RefreshTutorial()
        {
            var p = TutorialPages[tutorialPage];
            tutTitle.text = p.title;
            tutBody.text = p.body;
            tutPageLabel.text = $"{tutorialPage + 1} / {TutorialPages.Length}";
        }

        void FinishTutorial()
        {
            var gm = GameManager.Instance;
            tutorial.Show(false);
            if (gm.State == GameState.Tutorial) gm.FinishTutorial();
            else menu.Show(true);
        }

        // ================================================================== settings

        void BuildSettings()
        {
            settings = MakePanel("Settings", new Vector2(1120, 1330), 1.3f, -0.05f, out var col, spacing: 8, pad: 32);
            var st = GameManager.Instance != null ? GameManager.Instance.Settings : new SettingsData();
            UIFactory.Layout(UIFactory.Label(col, "SETTINGS", 52, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold).gameObject, 62);
            UIFactory.Divider(col, 360f);
            UIFactory.Section(col, "Sound");
            UIFactory.Slider(col, "Master volume", 0, 1, st.masterVolume, v => Set(s => s.masterVolume = v));
            UIFactory.Slider(col, "Sound effects", 0, 1, st.sfxVolume, v => Set(s => s.sfxVolume = v));
            UIFactory.Slider(col, "Music", 0, 1, st.musicVolume, v => Set(s => s.musicVolume = v));
            UIFactory.Slider(col, "Guide voice", 0, 1, st.voiceVolume, v => Set(s => s.voiceVolume = v));
            UIFactory.Section(col, "Comfort and accessibility");
            UIFactory.Slider(col, "Vibration", 0, 1, st.hapticStrength, v => Set(s => s.hapticStrength = v));
            UIFactory.Slider(col, "Subtitle size", 0.8f, 1.6f, st.subtitleScale, v => Set(s => s.subtitleScale = v), v => v.ToString("0.0") + "x");
            var t1 = UIFactory.Row(col, 70, 14);
            UIFactory.Toggle(t1.transform, "Subtitles", st.subtitles, v => Set(s => s.subtitles = v));
            UIFactory.Toggle(t1.transform, "Voice guide", st.voiceGuide, v => Set(s => s.voiceGuide = v));
            var t2 = UIFactory.Row(col, 70, 14);
            UIFactory.Toggle(t2.transform, "High contrast", st.highContrast, v => Set(s => s.highContrast = v));
            UIFactory.Toggle(t2.transform, "Seated mode", st.seatedMode, v => Set(s => s.seatedMode = v));
            UIFactory.Section(col, "Room");
            Button envButton = null;
            string EnvText() => "Room: " + (GameManager.Instance.Settings.environment switch
            {
                EnvironmentMode.Passthrough => "Real room (passthrough)",
                EnvironmentMode.VirtualRoom => "Virtual majlis",
                _ => "Automatic"
            });
            envButton = UIFactory.Button(col, "Room: Automatic", () =>
            {
                Set(s => s.environment = (EnvironmentMode)(((int)s.environment + 1) % 3));
                UIFactory.SetButtonText(envButton, EnvText());
            }, false, 70f, 30f);
            UIFactory.SetButtonText(envButton, EnvText());

            // Floor height: touch the real floor with a controller and pull the trigger, or nudge by 2 cm.
            string FloorText() => $"Floor height  {-GameManager.Instance.Settings.floorOffset * 100f:+0;-0;0} cm";   // lifting the view lowers the floor
            var floorLabel = UIFactory.Label(col, FloorText(), 28, ThemeRole.Muted);
            UIFactory.Layout(floorLabel.gameObject, 40);
            FloorCalibration.Calibrated += _ => { if (floorLabel != null) floorLabel.text = FloorText(); };
            var floorRow = UIFactory.Row(col, 76);
            Button calButton = null;
            calButton = UIFactory.Button(floorRow.transform, "Calibrate floor", () =>
            {
                FloorCalibration.Instance?.Begin();
                UIFactory.SetButtonText(calButton, "Touch floor + trigger");
                FloorCalibration.Calibrated += Done;
                void Done(float _) { FloorCalibration.Calibrated -= Done; UIFactory.SetButtonText(calButton, "Calibrate floor"); }
            }, false, 76f, 28f);
            UIFactory.Button(floorRow.transform, "Floor -2 cm", () => FloorCalibration.Instance?.Nudge(0.02f), false, 76f, 28f);
            UIFactory.Button(floorRow.transform, "Floor +2 cm", () => FloorCalibration.Instance?.Nudge(-0.02f), false, 76f, 28f);

            var row = UIFactory.Row(col, 76);
            UIFactory.Button(row.transform, "Test vibration", () => HapticsService.Play(HapticPattern.PortalOpen), false, 76f, 28f);
            // erasing the best score and every discovered fact takes two presses, like Quit
            Button resetButton = null;
            float resetArmedUntil = 0f;
            resetButton = UIFactory.Button(row.transform, "Reset progress", () =>
            {
                if (Time.unscaledTime > resetArmedUntil)
                {
                    resetArmedUntil = Time.unscaledTime + 3f;
                    UIFactory.SetButtonText(resetButton, "Press again to erase");
                    Themed.Apply(resetButton.targetGraphic as Image, ThemeRole.Danger);
                    StartCoroutine(Disarm());
                    return;
                }
                resetArmedUntil = 0f;
                GameManager.Instance.ResetProgress(); RefreshMenu();
                UIFactory.SetButtonText(resetButton, "Progress erased");
                Themed.Apply(resetButton.targetGraphic as Image, ThemeRole.SecondaryButton);
            }, false, 76f, 28f);
            IEnumerator Disarm()
            {
                yield return new WaitForSecondsRealtime(3f);
                if (resetArmedUntil > 0f && Time.unscaledTime >= resetArmedUntil)
                {
                    resetArmedUntil = 0f;
                    UIFactory.SetButtonText(resetButton, "Reset progress");
                    Themed.Apply(resetButton.targetGraphic as Image, ThemeRole.SecondaryButton);
                }
            }
            Spacer(col, 4);
            UIFactory.Button(col, "Back", () => CloseSub(settings), true, 80f);
        }

        static void Set(System.Action<SettingsData> change)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            change(gm.Settings);
            gm.NotifySettingsChanged();
        }

        // ================================================================== gallery

        void BuildGallery()
        {
            gallery = MakePanel("Gallery", new Vector2(1300, 1050), 1.4f, -0.05f, out var col);
            UIFactory.Layout(UIFactory.Label(col, "HERITAGE GALLERY", 52, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold).gameObject, 64);
            UIFactory.Divider(col, 420f);
            galleryCount = UIFactory.Label(col, "", 28, ThemeRole.Muted);
            UIFactory.Layout(galleryCount.gameObject, 40);
            var grid = UIFactory.Rect("Cards", col);
            UIFactory.Layout(grid.gameObject, 640);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(590, 310);
            g.spacing = new Vector2(20, 20);
            g.childAlignment = TextAnchor.UpperCenter;
            for (int i = 0; i < CardsPerPage; i++)
            {
                var card = UIFactory.Panel(grid, new Vector2(590, 310), ThemeRole.SecondaryButton, false);
                var c = UIFactory.Column(card.transform, 8, 22, TextAnchor.UpperLeft);
                var t = UIFactory.Label(c.transform, "", 34, ThemeRole.Title, TextAlignmentOptions.TopLeft, FontStyles.Bold);
                UIFactory.Layout(t.gameObject, 48);
                var b = UIFactory.Label(c.transform, "", 25, ThemeRole.Body, TextAlignmentOptions.TopLeft);
                UIFactory.Layout(b.gameObject, 220);
                cards.Add((t, b));
            }
            var row = UIFactory.Row(col, 84);
            UIFactory.Button(row.transform, "Previous", () => { galleryPage = Mathf.Max(0, galleryPage - 1); RefreshGallery(); });
            UIFactory.Button(row.transform, "Back", () => CloseSub(gallery), true);
            UIFactory.Button(row.transform, "Next", () => { galleryPage = Mathf.Min(PageCount - 1, galleryPage + 1); RefreshGallery(); });
        }

        static int PageCount => Mathf.CeilToInt(HeritageDatabase.Count / (float)CardsPerPage);

        void RefreshGallery()
        {
            var unlocked = GameManager.Instance != null ? GameManager.Instance.Data.unlockedFacts : new List<string>();
            galleryCount.text = $"Discovered {unlocked.Count} of {HeritageDatabase.Count}  -  page {galleryPage + 1}/{PageCount}";
            for (int i = 0; i < CardsPerPage; i++)
            {
                int idx = galleryPage * CardsPerPage + i;
                var (title, body) = cards[i];
                title.transform.parent.parent.gameObject.SetActive(idx < HeritageDatabase.Count);
                if (idx >= HeritageDatabase.Count) continue;
                var f = HeritageDatabase.All[idx];
                bool open = unlocked.Contains(f.id);
                title.text = open ? (string.IsNullOrEmpty(f.arabic) ? f.title : $"{f.title}  <size=24><i>({f.arabic})</i></size>") : "Undiscovered";
                body.text = open ? f.body : "Keep hunting to reveal this piece of pearling history.";
            }
        }

        // ================================================================== scan, subtitles, toast

        void BuildScan()
        {
            scan = MakePanel("ScanPrompt", new Vector2(760, 300), 1.1f, -0.2f, out var col);
            scan.follow = true;
            UIFactory.Layout(UIFactory.Label(col, "FINDING YOUR FLOOR", 40, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold).gameObject, 56);
            scanText = UIFactory.Label(col, "Look around slowly at the floor in front of you.", 30, ThemeRole.Body);
            UIFactory.Layout(scanText.gameObject, 80);
            UIFactory.ProgressBar(col, 26, out scanFill);
        }

        void BuildSubtitles()
        {
            subtitles = MakePanel("Subtitles", new Vector2(1000, 230), 1.0f, -0.32f, out var col, spacing: 4, pad: 22);
            subtitles.follow = true;
            subtitles.followAngle = 18f;
            subtitleSpeaker = UIFactory.Label(col, "", 24, ThemeRole.Accent, TextAlignmentOptions.Left, FontStyles.Bold);
            UIFactory.Layout(subtitleSpeaker.gameObject, 32);
            subtitleText = UIFactory.Label(col, "", 32, ThemeRole.Body, TextAlignmentOptions.TopLeft);
            UIFactory.Layout(subtitleText.gameObject, 150);
            OnSettingsChanged();
        }

        void OnLineStarted(string speaker, string text)
        {
            if (string.IsNullOrEmpty(text)) { subtitles.Show(false); return; }
            subtitleSpeaker.text = speaker;
            subtitleText.text = text;
            subtitles.Show(true, reposition: !subtitles.Visible);
        }

        void OnLineEnded() => subtitles.Show(false, false);

        void BuildToast()
        {
            toast = MakePanel("FactToast", new Vector2(720, 160), 0.95f, 0.12f, out var col, pad: 18);
            toast.follow = true;
            toastText = UIFactory.Label(col, "", 28, ThemeRole.Body);
            UIFactory.Layout(toastText.gameObject, 120);
        }

        float statusUntil;

        /// <summary>Short live status near the view (breath counter, etc.).</summary>
        public void ShowStatus(string text, float seconds)
        {
            if (toastRoutine != null) { StopCoroutine(toastRoutine); toastRoutine = null; }
            toastText.text = text;
            if (!toast.Visible) toast.Show(true);
            statusUntil = Time.unscaledTime + seconds;
        }

        void OnFactUnlocked(string id)
        {
            if (!HeritageDatabase.TryGet(id, out var f)) return;
            AudioService.Play2D(Sfx.FactUnlock, 0.6f);
            HapticsService.Play(HapticPattern.FactUnlock);
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ShowToast($"<color=#F2D18B><b>Heritage fact unlocked</b></color>\n{f.title}  -  see the gallery"));
        }

        IEnumerator ShowToast(string text)
        {
            toastText.text = text;
            toast.Show(true);
            yield return new WaitForSeconds(3.2f);
            toast.Show(false, false);
        }

        // ================================================================== results

        void BuildResults()
        {
            results = MakePanel("Results", new Vector2(1000, 1170), 1.4f, -0.05f, out var col, spacing: 12);
            UIFactory.Layout(UIFactory.Label(col, "TREASURE FOUND", 60, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold).gameObject, 80);
            var pearls = UIFactory.Row(col, 110, 40);
            pearls.childForceExpandWidth = false;
            pearls.childControlWidth = false;
            pearls.childControlHeight = false;
            for (int i = 0; i < 3; i++)
            {
                var rt = UIFactory.Rect("Pearl" + i, pearls.transform);
                rt.sizeDelta = new Vector2(100, 100);
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = UIFactory.Circle;
                Themed.Apply(img, ThemeRole.Track);
                pearlIcons.Add(img);
            }
            resScore = UIFactory.Label(col, "", 64, ThemeRole.Body, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Layout(resScore.gameObject, 80);
            resBest = UIFactory.Label(col, "", 28, ThemeRole.Accent);
            UIFactory.Layout(resBest.gameObject, 36);
            var row = UIFactory.Row(col, 70);
            resTime = UIFactory.Label(row.transform, "", 30, ThemeRole.Muted);
            resClues = UIFactory.Label(row.transform, "", 30, ThemeRole.Muted);
            resHints = UIFactory.Label(row.transform, "", 30, ThemeRole.Muted);
            var factPanel = UIFactory.Panel(col, new Vector2(900, 330), ThemeRole.SecondaryButton, false);
            UIFactory.Layout(factPanel.gameObject, 330);
            var fc = UIFactory.Column(factPanel.transform, 8, 24, TextAnchor.UpperLeft);
            resFactTitle = UIFactory.Label(fc.transform, "", 34, ThemeRole.Title, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            UIFactory.Layout(resFactTitle.gameObject, 46);
            resFactBody = UIFactory.Label(fc.transform, "", 28, ThemeRole.Body, TextAlignmentOptions.TopLeft);
            UIFactory.Layout(resFactBody.gameObject, 220);
            var buttons = UIFactory.Row(col, 90);
            UIFactory.Button(buttons.transform, "Play again", () => SceneFlow.Instance?.ReturnHome(GameState.Scan), true);
            UIFactory.Button(buttons.transform, "Pearl Quiz", () => { OpenSub(quiz, results); StartQuiz(); });
            UIFactory.Button(buttons.transform, "Gallery", () => OpenSub(gallery, results));
            var buttons2 = UIFactory.Row(col, 76);   // a fifth button on the first row wraps the two-word labels
            UIFactory.Button(buttons2.transform, "Credits", () => OpenSub(credits, results), false, 76f);
            UIFactory.Button(buttons2.transform, "Main menu", () => SceneFlow.Instance?.ReturnHome(GameState.Menu), false, 76f);
        }

        static string Stars(int n) => $"({Mathf.Clamp(n, 0, 3)}/3 pearls)";

        void FillResults(RunResult r)
        {
            foreach (var p in pearlIcons) { Themed.Apply(p, ThemeRole.Track); p.transform.localScale = Vector3.one; }
            resScore.text = $"{r.score} points";
            resBest.text = r.newBest ? "New best score!" : $"Best: {GameManager.Instance.Data.bestScore}";
            resTime.text = $"Time {ScoreCalculator.FormatTime(r.seconds)}";
            resClues.text = $"Treasures {r.cluesFound}/3  -  Moments {Environment.MomentTracker.Count}/{Environment.MomentTracker.Total}  -  Pearls {Environment.LoosePearl.Collected}/{Environment.LoosePearl.Total}";
            resHints.text = $"Hints {r.hints} (-{r.hints * ScoreCalculator.HintPenalty})";
            if (HeritageDatabase.TryGet(r.factId, out var f))
            {
                resFactTitle.text = "Did you know?  " + f.title;
                resFactBody.text = f.body;
            }
        }

        IEnumerator StarPops(int stars)
        {
            yield return new WaitForSeconds(0.6f);
            for (int i = 0; i < 3 && i < stars; i++)
            {
                var icon = pearlIcons[i];
                Themed.Apply(icon, ThemeRole.Body);
                AudioService.Play2D(Sfx.StarPop, 0.8f, 1f + i * 0.12f);
                HapticsService.Play(HapticPattern.Tick);
                for (float t = 0; t < 1f; t += Time.deltaTime / 0.3f)
                {
                    icon.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * 0.35f);
                    yield return null;
                }
                icon.transform.localScale = Vector3.one;
                yield return new WaitForSeconds(0.1f);
            }
        }

        // ================================================================== wrist menu (pause)

        void BuildWristMenu()
        {
            var rig = PlayerRig.Instance;
            var parent = rig != null && rig.leftHand != null ? rig.leftHand : transform;
            wristCanvas = UIFactory.WorldCanvas("WristMenu", parent, new Vector2(520, 640));
            wristCanvas.transform.localPosition = new Vector3(0.02f, 0.12f, 0.02f);
            wristCanvas.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            wristCanvas.transform.localScale = Vector3.one * 0.0006f;
            var bg = UIFactory.Panel(wristCanvas.transform, new Vector2(520, 640));
            UIFactory.Stretch((RectTransform)bg.transform.parent);
            var col = UIFactory.Column(wristCanvas.transform, 12, 24);
            UIFactory.Layout(UIFactory.Label(col.transform, "PAUSED", 44, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold).gameObject, 56);
            wristStatus = UIFactory.Label(col.transform, "", 26, ThemeRole.Muted);
            UIFactory.Layout(wristStatus.gameObject, 70);
            UIFactory.Button(col.transform, "Resume", () => SetWristMenu(false), true, 72, 30);
            UIFactory.Button(col.transform, "Repeat riddle", () => { SetWristMenu(false); Narrator.Instance?.ReplayRiddle(); }, false, 72, 30);
            UIFactory.Button(col.transform, "Hint (-100)", () => { SetWristMenu(false); ClueDirector.Instance?.RequestHint(); }, false, 72, 30);
            UIFactory.Button(col.transform, "Settings", () => { SetWristMenu(false); GameManager.Instance.SetPaused(true); OpenSub(settings, null); }, false, 72, 30);
            UIFactory.Button(col.transform, "Main menu", () => { SetWristMenu(false); SceneFlow.Instance?.ReturnHome(GameState.Menu); }, false, 72, 30);
            wristCanvas.gameObject.SetActive(false);
        }

        void ToggleWristMenu() => SetWristMenu(!wristCanvas.gameObject.activeSelf);

        void SetWristMenu(bool open)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool playing = gm.State >= GameState.Scan && gm.State <= GameState.Homecoming;
            if (open && !playing) return;
            if (open) PlaceWristMenu();
            wristCanvas.gameObject.SetActive(open);
            if (settings.Visible && !open) settings.Show(false);
            gm.SetPaused(open);
            if (open)
            {
                wristStatus.text = $"Treasures {gm.CluesFound}/3    Time {ScoreCalculator.FormatTime(gm.ElapsedSeconds)}\nHints used {gm.HintsUsed}";
                AudioService.Play2D(Sfx.UiClick);
            }
        }

        /// <summary>On a headset the pause menu sits on the left wrist; with keyboard and mouse (hand parked out of
        /// the way) it floats in the middle of the view so it can be read and clicked.</summary>
        void PlaceWristMenu()
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            var t = wristCanvas.transform;
            if (DesktopControls.Active && rig.head != null)
            {
                t.SetParent(rig.head, false);
                t.localPosition = new Vector3(0f, -0.03f, 0.6f);
                t.localRotation = Quaternion.identity;
                t.localScale = Vector3.one * 0.0007f;
            }
            else if (rig.leftHand != null)
            {
                t.SetParent(rig.leftHand, false);
                t.localPosition = new Vector3(0.02f, 0.12f, 0.02f);
                t.localRotation = Quaternion.Euler(45f, 0f, 0f);
                t.localScale = Vector3.one * 0.0006f;
            }
        }

        void OnPause(bool paused)
        {
            if (!paused && settings != null && settings.Visible && returnTo == null) settings.Show(false);
        }

        bool subsLowered;

        void Update()
        {
            if (statusUntil > 0f && Time.unscaledTime > statusUntil) { statusUntil = 0f; toast.Show(false, false); }
            // Subtitles normally sit just below eye level. While a big panel (menu, results, quiz, gallery...) is open
            // they drop below it, so Bu Saeed's words never cover its buttons.
            bool mainUp = false;
            foreach (var p in WorldPanel.Shown)   // any big, fixed panel: menus, results, quiz, the puzzle...
                if (p != null && !p.follow && p != subtitles) { mainUp = true; break; }
            if (subtitles != null && mainUp != subsLowered)
            {
                subsLowered = mainUp;
                subtitles.heightOffset = mainUp ? -0.74f : -0.32f;
                subtitles.distance = mainUp ? 1.1f : 1.0f;
                if (subtitles.Visible) subtitles.PlaceInFront(false);
            }
            // Closing settings opened from the pause menu resumes the game.
            var gm = GameManager.Instance;
            if (gm != null && gm.IsPaused && !wristCanvas.gameObject.activeSelf && !settings.Visible && returnTo == null
                && gm.State != GameState.Menu)
                gm.SetPaused(false);
        }

        // ================================================================== chapter cards

        WorldPanel chapterCard;
        TextMeshProUGUI chapterLabel, chapterTitle, chapterArabic, chapterTagline;
        Coroutine chapterRoutine;

        void BuildChapterCard()
        {
            chapterCard = MakePanel("ChapterCard", new Vector2(980, 330), 1.4f, 0.2f, out var col, spacing: 6, pad: 28);
            chapterCard.follow = true;
            chapterLabel = UIFactory.Label(col, "", 28, ThemeRole.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            chapterLabel.characterSpacing = 12;
            UIFactory.Layout(chapterLabel.gameObject, 40);
            chapterTitle = UIFactory.Label(col, "", 64, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Layout(chapterTitle.gameObject, 84);
            chapterArabic = UIFactory.Label(col, "", 30, ThemeRole.Muted, TextAlignmentOptions.Center, FontStyles.Italic);
            UIFactory.Layout(chapterArabic.gameObject, 40);
            chapterTagline = UIFactory.Label(col, "", 30, ThemeRole.Body);
            UIFactory.Layout(chapterTagline.gameObject, 80);
        }

        void OnChapter(StoryChapter c)
        {
            chapterLabel.text = c.Label;
            chapterTitle.text = c.title;
            chapterArabic.text = c.arabic;
            chapterTagline.text = c.tagline;
            if (chapterRoutine != null) StopCoroutine(chapterRoutine);
            chapterRoutine = StartCoroutine(ShowChapterCard());
        }

        IEnumerator ShowChapterCard()
        {
            chapterCard.Show(true);
            yield return new WaitForSeconds(Narrator.ChapterHold - 0.35f);   // fades out just before Bu Saeed speaks
            chapterCard.Show(false, false);
        }

        // ================================================================== pearl quiz

        WorldPanel quiz;
        TextMeshProUGUI quizProgress, quizQuestion, quizFeedback;
        readonly List<Button> quizOptions = new List<Button>();
        Button quizNext;
        List<QuizQuestion> quizRound;
        int quizIndex, quizCorrect, quizAnswerIndex;
        int[] quizOrder;
        bool quizAnswered, quizDone;

        void BuildQuiz()
        {
            quiz = MakePanel("PearlQuiz", new Vector2(1000, 960), 1.4f, -0.05f, out var col, spacing: 14);
            UIFactory.Layout(UIFactory.Label(col, "THE PEARL QUIZ", 54, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold).gameObject, 64);
            UIFactory.Divider(col, 360f);
            quizProgress = UIFactory.Label(col, "", 28, ThemeRole.Muted);
            UIFactory.Layout(quizProgress.gameObject, 36);
            quizQuestion = UIFactory.Label(col, "", 40, ThemeRole.Body, TextAlignmentOptions.Center, FontStyles.Bold);
            UIFactory.Layout(quizQuestion.gameObject, 130);
            for (int i = 0; i < 3; i++)
            {
                int captured = i;
                quizOptions.Add(UIFactory.Button(col, "", () => AnswerQuiz(captured), false, 92, 32));
            }
            quizFeedback = UIFactory.Label(col, "", 28, ThemeRole.Accent);
            UIFactory.Layout(quizFeedback.gameObject, 130);
            var row = UIFactory.Row(col, 84);
            UIFactory.Button(row.transform, "Back", () => CloseSub(quiz));
            quizNext = UIFactory.Button(row.transform, "Next", NextQuiz, true);
        }

        public void StartQuiz()
        {
            var gm = GameManager.Instance;
            quizRound = HeritageQuiz.PickRound(gm != null ? gm.UnlockedThisRun : null, System.Environment.TickCount);
            quizIndex = 0;
            quizCorrect = 0;
            quizDone = false;
            ShowQuizQuestion();
        }

        void ShowQuizQuestion()
        {
            var q = quizRound[quizIndex];
            quizAnswered = false;
            quizProgress.text = $"Question {quizIndex + 1} of {quizRound.Count}";
            quizQuestion.text = q.question;
            quizOrder = HeritageQuiz.ShuffleOptions(q, System.Environment.TickCount + quizIndex, out quizAnswerIndex);
            for (int i = 0; i < quizOptions.Count; i++)
            {
                var b = quizOptions[i];
                b.gameObject.SetActive(i < q.options.Length);
                if (i >= q.options.Length) continue;
                UIFactory.SetButtonText(b, q.options[quizOrder[i]]);
                Themed.Apply(b.targetGraphic as Image, ThemeRole.SecondaryButton);
                b.interactable = true;
            }
            quizFeedback.text = "";
            quizNext.gameObject.SetActive(false);
        }

        public void AnswerQuiz(int i)
        {
            if (quizAnswered) return;
            quizAnswered = true;
            var q = quizRound[quizIndex];
            bool right = i == quizAnswerIndex;
            if (right) quizCorrect++;
            AudioService.Play2D(right ? Sfx.CorrectTile : Sfx.WrongTile, 0.8f);
            HapticsService.Play(right ? HapticPattern.Correct : HapticPattern.Wrong);
            Themed.Apply(quizOptions[quizAnswerIndex].targetGraphic as Image, ThemeRole.Fill);
            if (!right) Themed.Apply(quizOptions[i].targetGraphic as Image, ThemeRole.Danger);
            foreach (var b in quizOptions) b.interactable = false;
            HeritageDatabase.TryGet(q.factId, out var fact);
            quizFeedback.text = (right ? "<b>Correct!</b>  " : "<b>Not quite.</b>  ") + fact.body;
            GameManager.Instance?.UnlockFact(q.factId);
            quizNext.gameObject.SetActive(true);
            UIFactory.SetButtonText(quizNext, quizIndex + 1 < quizRound.Count ? "Next" : "Finish");
        }

        public int QuizCorrectIndex => quizAnswerIndex;
        public int QuizScore => quizCorrect;

        public void NextQuiz()
        {
            if (quizDone) { quiz.Show(false); OpenSub(credits, results); return; }   // after the last answer the button rolls the credits
            if (quizIndex + 1 < quizRound.Count)
            {
                quizIndex++;
                ShowQuizQuestion();
                return;
            }
            var gm = GameManager.Instance;
            bool best = false;
            if (gm != null && quizCorrect > gm.Data.quizBest)
            {
                gm.Data.quizBest = quizCorrect;
                SaveSystem.Save(gm.Data);
                best = true;
            }
            quizProgress.text = "Quiz complete";
            quizQuestion.text = $"{quizCorrect} of {quizRound.Count} correct\n<color=#F2D18B>{HeritageQuiz.Rank(quizCorrect)}</color>";
            quizFeedback.text = best ? "A new personal best. Bu Saeed would be proud." : "Every answer is saved in the heritage gallery.";
            foreach (var b in quizOptions) b.gameObject.SetActive(false);
            quizDone = true;
            UIFactory.SetButtonText(quizNext, "Credits");
            AudioService.Play2D(quizCorrect == quizRound.Count ? Sfx.PuzzleSolved : Sfx.FactUnlock);
        }

        // ================================================================== credits

        WorldPanel credits;

        /// <summary>The end titles: author and course. Opens after the quiz, from the results and from the main menu.</summary>
        public const string Author = "Mohammad Shezin Khaiser";

        void BuildCredits()
        {
            credits = MakePanel("Credits", new Vector2(1000, 1060), 1.4f, -0.05f, out var col, spacing: 8);
            var title = UIFactory.Label(col, "PEARL HUNTERS", 64, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold);
            title.characterSpacing = 6;
            UIFactory.Layout(title.gameObject, 80);
            UIFactory.Layout(UIFactory.Label(col, "The Moon of Bu Saeed", 30, ThemeRole.Muted, TextAlignmentOptions.Center, FontStyles.Italic).gameObject, 40);
            UIFactory.Divider(col, 420f);
            UIFactory.Section(col, "A game by");
            UIFactory.Layout(UIFactory.Label(col, Author, 38, ThemeRole.Body, TextAlignmentOptions.Center, FontStyles.Bold).gameObject, 56);
            CreditLine(col, "Design and development", 26, 38);
            Spacer(col, 6);
            UIFactory.Section(col, "Course");
            CreditLine(col, "Virtual and Augmented Reality (CSCI388)");
            CreditLine(col, "Instructor: Shahrul Sah");
            CreditLine(col, "Unity + AR Foundation  -  Mobile AR / Quest Passthrough");
            CreditLine(col, "AR Entertainment  -  Culture & Tourism");
            Spacer(col, 6);
            UIFactory.Section(col, "Thanks to");
            CreditLine(col, "Guide voice: Microsoft Edge neural TTS (Andrew Multilingual)\nSound effects: Sonniss #GameAudioGDC bundles\nBuilt with Unity 6000.6.4f1, URP, OpenXR and the XR Interaction Toolkit", 24, 104);
            Spacer(col, 6);
            UIFactory.Button(col, "Back", () => CloseSub(credits), true, 80f);
        }

        static void CreditLine(Transform col, string text, float size = 28, float height = 40)
        {
            var t = UIFactory.Label(col, text, size, ThemeRole.Body, TextAlignmentOptions.Left);
            UIFactory.Layout(t.gameObject, height);
        }

        // ================================================================== helpers

        WorldPanel MakePanel(string name, Vector2 size, float distance, float height, out Transform column, float spacing = 16, int pad = 36)
        {
            var canvas = UIFactory.WorldCanvas(name, transform, size);
            var wp = canvas.gameObject.AddComponent<WorldPanel>();
            wp.distance = distance;
            wp.heightOffset = height;
            var bg = UIFactory.Panel(canvas.transform, size);
            UIFactory.Stretch((RectTransform)bg.transform.parent);
            column = UIFactory.Column(canvas.transform, spacing, pad).transform;
            return wp;
        }

        static void Spacer(Transform parent, float h)
        {
            var rt = UIFactory.Rect("Spacer", parent);
            UIFactory.Layout(rt.gameObject, h);
        }
    }
}
