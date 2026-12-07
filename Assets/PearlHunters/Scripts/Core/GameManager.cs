using System;
using System.Collections.Generic;
using UnityEngine;

namespace PearlHunters
{
    /// <summary>
    /// Holds the game state machine, run timer, hints and clue progress.
    /// Every other system listens to <see cref="StateChanged"/> instead of talking to each other.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Boot;
        public bool IsPaused { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int HintsUsed { get; private set; }
        public SaveData Data { get; private set; }
        public SettingsData Settings => Data.settings;
        public RunResult LastResult { get; private set; }
        public IReadOnlyList<string> UnlockedThisRun => unlockedThisRun;
        public bool PearlMapMade => found.Contains(ClueType.PearlMap);
        public int CluesFound
        {
            get
            {
                int n = 0;
                if (found.Contains(ClueType.MapPiece)) n++;
                if (found.Contains(ClueType.Shell)) n++;
                if (found.Contains(ClueType.Key)) n++;
                return n;
            }
        }

        public event Action<GameState, GameState> StateChanged;
        public event Action<ClueType> ClueFound;
        public event Action<string> FactUnlocked;
        public event Action<bool> PauseChanged;
        public event Action SettingsChanged;
        public event Action<int> HintUsed;

        readonly HashSet<ClueType> found = new HashSet<ClueType>();
        readonly List<string> unlockedThisRun = new List<string>();
        CheckpointData resumeFrom;

        [Tooltip("Skip straight to the scan in the editor (handy with the XR simulator).")]
        public bool skipMenuInEditor;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Data = SaveSystem.Load();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            SetState(GameState.Menu);
#if UNITY_EDITOR
            if (skipMenuInEditor) StartNewRun();
#endif
        }

        void Update()
        {
            if (!IsPaused && GameFlow.IsTimed(State)) ElapsedSeconds += Time.deltaTime;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) WriteCheckpoint();
        }

        void OnApplicationQuit() => WriteCheckpoint();

        // ---------------------------------------------------------------- state

        public bool SetState(GameState next, bool force = false)
        {
            if (!force && !GameFlow.CanTransition(State, next))
            {
                Debug.LogWarning($"[PearlHunters] Blocked transition {State} -> {next}");
                return false;
            }
            var prev = State;
            State = next;
            if (next == GameState.Menu) SetPaused(false);
            Debug.Log($"[PearlHunters] {prev} -> {next}");
            StateChanged?.Invoke(prev, next);
            if (next == GameState.Results || next == GameState.Menu) WriteCheckpoint();
            return true;
        }

        public bool Is(GameState s) => State == s;
        public bool HasFound(ClueType t) => found.Contains(t);

        /// <summary>Begins a fresh hunt (from the menu or the results screen).</summary>
        public void StartNewRun()
        {
            ResetRun();
            resumeFrom = null;
            if (State == GameState.Menu && Settings.showTutorial)
            {
                SetState(GameState.Tutorial);
                return;
            }
            SetState(GameState.Scan, force: true);
        }

        public void FinishTutorial()
        {
            Settings.showTutorial = false;
            SaveSystem.Save(Data);
            SetState(GameState.Scan, force: true);
        }

        public bool HasCheckpoint => Data.checkpoint != null && Data.checkpoint.valid;

        /// <summary>Continues a saved run: restores the timer, hints and found clues, then rescans the room.</summary>
        public void ContinueRun()
        {
            if (!HasCheckpoint) { StartNewRun(); return; }
            ResetRun();
            resumeFrom = Data.checkpoint;
            ElapsedSeconds = resumeFrom.elapsed;
            HintsUsed = resumeFrom.hints;
            foreach (var c in resumeFrom.found) found.Add(c);
            SetState(GameState.Scan, force: true);
        }

        /// <summary>Called by the floor scanner when the room is ready. Routes to riddle or a resumed state.</summary>
        public void OnScanComplete()
        {
            var target = resumeFrom != null ? GameFlow.ResumePoint(resumeFrom.state) : GameState.Riddle;
            resumeFrom = null;
            if (target == GameState.Hunt && CluesFound == 3 && PearlMapMade) target = GameState.Puzzle;
            SetState(target, force: true);
        }

        void ResetRun()
        {
            ElapsedSeconds = 0;
            HintsUsed = 0;
            found.Clear();
            unlockedThisRun.Clear();
            Environment.MomentTracker.Reset();
            Environment.OysterMoment.ResetCount();
            Environment.LoosePearl.ResetCount();
            SetPaused(false);
        }

        // ---------------------------------------------------------------- clues

        public void RegisterClueFound(ClueType t)
        {
            if (!found.Add(t)) return;
            UnlockFact(HeritageDatabase.FactForClue(t));
            ClueFound?.Invoke(t);
            TryAdvanceFromHunt();
            WriteCheckpoint();
        }

        public void TryAdvanceFromHunt()
        {
            if (State == GameState.Hunt && CluesFound == 3 && PearlMapMade)
                SetState(GameState.Puzzle);
        }

        public void UseHint()
        {
            HintsUsed++;
            HintUsed?.Invoke(HintsUsed);
        }

        public void UnlockFact(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (!unlockedThisRun.Contains(id)) unlockedThisRun.Add(id);
            if (Data.Unlock(id))
            {
                SaveSystem.Save(Data);
                FactUnlocked?.Invoke(id);
            }
        }

        // ---------------------------------------------------------------- end of run

        public RunResult FinishRun()
        {
            var r = ScoreCalculator.Compute(ElapsedSeconds, HintsUsed, CluesFound);
            r.newBest = r.score > Data.bestScore;
            if (r.newBest)
            {
                Data.bestScore = r.score;
                Data.bestStars = r.stars;
            }
            Data.runsCompleted++;
            r.factId = HeritageDatabase.PickResultsFact(unlockedThisRun, System.Environment.TickCount).id;
            Data.checkpoint = new CheckpointData();
            SaveSystem.Save(Data);
            LastResult = r;
            SetState(GameState.Results);
            return r;
        }

        // ---------------------------------------------------------------- pause / settings

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            if (paused) WriteCheckpoint();
            PauseChanged?.Invoke(paused);
        }

        public void NotifySettingsChanged()
        {
            SaveSystem.Save(Data);
            SettingsChanged?.Invoke();
        }

        public void ResetProgress()
        {
            var keep = Data.settings;
            Data = new SaveData { settings = keep };
            SaveSystem.Save(Data);
            SettingsChanged?.Invoke();
        }

        void WriteCheckpoint()
        {
            if (Data == null) return;
            bool midRun = State >= GameState.Riddle && State <= GameState.Chest;
            if (midRun)
            {
                Data.checkpoint = new CheckpointData
                {
                    valid = true,
                    state = State,
                    elapsed = ElapsedSeconds,
                    hints = HintsUsed,
                    found = new List<ClueType>(found)
                };
            }
            else if (State == GameState.Results)
            {
                Data.checkpoint = new CheckpointData();
            }
            SaveSystem.Save(Data);
        }
    }
}
