using System.Collections.Generic;
using PearlHunters.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PearlHunters
{
    /// <summary>Pure rules for the 4-tile pearling-season puzzle (unit tested).</summary>
    public class SequenceLogic
    {
        public static readonly string[] Steps =
        {
            "Prepare the dhow",
            "Dive for oysters",
            "Open the oysters",
            "Trade the pearls"
        };

        public int Progress { get; private set; }
        public int Mistakes { get; private set; }
        public bool Solved => Progress >= Steps.Length;

        public enum Result { Correct, Wrong, Solved, Ignored }

        public Result Choose(int stepIndex)
        {
            if (Solved || stepIndex < 0 || stepIndex >= Steps.Length) return Result.Ignored;
            if (stepIndex < Progress) return Result.Ignored; // already placed
            if (stepIndex == Progress)
            {
                Progress++;
                return Solved ? Result.Solved : Result.Correct;
            }
            Mistakes++;
            Progress = 0;
            return Result.Wrong;
        }

        public void Reset()
        {
            Progress = 0;
            Mistakes = 0;
        }

        /// <summary>Display order shuffled so the correct order is never shown first.</summary>
        public static int[] Shuffled(int seed)
        {
            var rng = new System.Random(seed);
            int[] order = { 0, 1, 2, 3 };
            for (int attempt = 0; attempt < 10; attempt++)
            {
                for (int i = order.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }
                bool sorted = true;
                for (int i = 0; i < order.Length; i++) if (order[i] != i) sorted = false;
                if (!sorted) break;
            }
            return order;
        }
    }

    /// <summary>
    /// The puzzle panel: order the pearling season. Correct tile = bright chime + single pulse;
    /// wrong order = low thud + double buzz and the guide gives a hint (GDD section 6).
    /// </summary>
    public class SequencePuzzle : MonoBehaviour
    {
        public static SequencePuzzle Instance { get; private set; }

        static readonly string[] Captions =
        {
            "Caulk the hull, load water, ropes and stone weights",
            "Divers sink on the hajar and fill the dayeen",
            "Next morning the crew opens every oyster on deck",
            "The tawawish weigh and grade each pearl"
        };

        readonly SequenceLogic logic = new SequenceLogic();
        WorldPanel panel;
        readonly List<Button> tiles = new List<Button>();
        readonly List<int> tileStep = new List<int>();
        readonly List<TextMeshProUGUI> slotTexts = new List<TextMeshProUGUI>();
        readonly List<Image> slotBgs = new List<Image>();
        TextMeshProUGUI status;
        int hintedStep = -1;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            Build();
            if (GameManager.Instance != null) GameManager.Instance.StateChanged += OnState;
        }

        void Build()
        {
            var canvas = UIFactory.WorldCanvas("PuzzlePanel", transform, new Vector2(1100, 760));
            panel = canvas.gameObject.AddComponent<WorldPanel>();
            panel.distance = 1.2f;
            panel.heightOffset = -0.2f;
            var bg = UIFactory.Panel(canvas.transform, new Vector2(1100, 760));
            UIFactory.Stretch((RectTransform)bg.transform.parent);
            var col = UIFactory.Column(canvas.transform, 20f, 40);

            UIFactory.Layout(UIFactory.Label(col.transform, "THE PEARLING SEASON", 46, ThemeRole.Title, TextAlignmentOptions.Center, FontStyles.Bold).gameObject, 60);
            UIFactory.Layout(UIFactory.Label(col.transform, "Point and press the tiles in the order the season happened.", 30, ThemeRole.Muted).gameObject, 44);

            var slots = UIFactory.Row(col.transform, 90f, 14f);
            for (int i = 0; i < 4; i++)
            {
                var img = UIFactory.Panel(slots.transform, new Vector2(220, 90), ThemeRole.Track, false);
                slotBgs.Add(img);
                var t = UIFactory.Label(img.transform, (i + 1).ToString(), 28, ThemeRole.Muted);
                UIFactory.Stretch(t.rectTransform, 6);
                slotTexts.Add(t);
            }

            var grid = UIFactory.Rect("Tiles", col.transform);
            UIFactory.Layout(grid.gameObject, 400f);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(500, 190);
            g.spacing = new Vector2(20, 20);
            g.childAlignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < 4; i++)
            {
                int captured = i;
                var b = UIFactory.Button(grid, "", () => OnTile(captured), false, 190f, 34f);
                tiles.Add(b);
                tileStep.Add(0);
            }

            status = UIFactory.Label(col.transform, "", 30, ThemeRole.Accent);
            UIFactory.Layout(status.gameObject, 44);
            Layout();
        }

        void Layout()
        {
            var order = SequenceLogic.Shuffled(System.Environment.TickCount);
            for (int i = 0; i < tiles.Count; i++)
            {
                int step = order[i];
                tileStep[i] = step;
                UIFactory.SetButtonText(tiles[i], $"<b>{SequenceLogic.Steps[step]}</b>\n<size=24>{Captions[step]}</size>");
                tiles[i].interactable = true;
                Themed.Apply(tiles[i].targetGraphic as Image, ThemeRole.SecondaryButton);
            }
            for (int i = 0; i < slotTexts.Count; i++) slotTexts[i].text = (i + 1).ToString();
            foreach (var s in slotBgs) Themed.Apply(s, ThemeRole.Track);
            status.text = "";
            hintedStep = -1;
        }

        void OnState(GameState from, GameState to)
        {
            if (to == GameState.Puzzle)
            {
                logic.Reset();
                Layout();
                panel.Show(true);
                Narrator.Chapter(4);
                Narrator.Say("puzzle", interrupt: true);
            }
            else if (panel != null && panel.Visible)
            {
                panel.Show(false);
            }
        }

        void OnTile(int tileIndex)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Puzzle || gm.IsPaused) return;
            int step = tileStep[tileIndex];
            var r = logic.Choose(step);
            var pos = panel.transform.position;
            switch (r)
            {
                case SequenceLogic.Result.Correct:
                case SequenceLogic.Result.Solved:
                    AudioService.PlayAt(Sfx.CorrectTile, pos, 1f, 1f + logic.Progress * 0.08f);
                    HapticsService.Play(HapticPattern.Correct);
                    tiles[tileIndex].interactable = false;
                    slotTexts[logic.Progress - 1].text = SequenceLogic.Steps[step];
                    Themed.Apply(slotBgs[logic.Progress - 1], ThemeRole.Fill);
                    status.text = r == SequenceLogic.Result.Solved ? "The sea opens..." : "";
                    if (r == SequenceLogic.Result.Solved) Solve();
                    break;
                case SequenceLogic.Result.Wrong:
                    AudioService.PlayAt(Sfx.WrongTile, pos);
                    HapticsService.Play(HapticPattern.Wrong);
                    status.text = "Not quite. The season starts again.";
                    for (int i = 0; i < tiles.Count; i++) tiles[i].interactable = true;
                    for (int i = 0; i < slotTexts.Count; i++) { slotTexts[i].text = (i + 1).ToString(); Themed.Apply(slotBgs[i], ThemeRole.Track); }
                    Narrator.Say(logic.Mistakes >= 2 ? "puzzle_hint" : "puzzle_wrong", interrupt: true);
                    break;
            }
        }

        void Solve()
        {
            AudioService.PlayAt(Sfx.PuzzleSolved, panel.transform.position);
            GameManager.Instance?.UnlockFact("seib");
            JourneyDirector.AfterPuzzle();
        }

        /// <summary>Paid hint: highlights the next correct tile.</summary>
        public void GiveHint()
        {
            if (logic.Solved) return;
            GameManager.Instance?.UseHint();
            hintedStep = logic.Progress;
            for (int i = 0; i < tiles.Count; i++)
                if (tileStep[i] == hintedStep)
                    Themed.Apply(tiles[i].targetGraphic as Image, ThemeRole.PrimaryButton);
            status.text = $"Hint: \"{SequenceLogic.Steps[hintedStep]}\" comes next.";
            Narrator.Say("puzzle_hint", interrupt: true);
        }

        /// <summary>Debug: solves the puzzle instantly.</summary>
        public void DebugSolve()
        {
            for (int s = logic.Progress; s < SequenceLogic.Steps.Length; s++)
            {
                for (int i = 0; i < tileStep.Count; i++) if (tileStep[i] == s) { OnTile(i); break; }
            }
        }
    }
}
