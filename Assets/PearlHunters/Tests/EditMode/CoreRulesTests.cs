using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace PearlHunters.Tests
{
    public class ScoreTests
    {
        [Test] public void PerfectRunScoresFullMarks() => Assert.AreEqual(1000, ScoreCalculator.Score(120f, 0));
        [Test] public void EachHintCostsOneHundred() => Assert.AreEqual(800, ScoreCalculator.Score(100f, 2));
        [Test] public void TimePenaltyStartsAfterPar() => Assert.AreEqual(940, ScoreCalculator.Score(ScoreCalculator.ParSeconds + 60f, 0));
        [Test] public void TimePenaltyIsCapped() => Assert.AreEqual(ScoreCalculator.MaxTimePenalty, ScoreCalculator.TimePenalty(99999f));
        [Test] public void ScoreNeverNegative() => Assert.AreEqual(0, ScoreCalculator.Score(99999f, 50));

        [TestCase(1000, 3)]
        [TestCase(800, 3)]
        [TestCase(799, 2)]
        [TestCase(500, 2)]
        [TestCase(499, 1)]
        [TestCase(0, 1)]
        public void StarsFollowThresholds(int score, int stars) => Assert.AreEqual(stars, ScoreCalculator.Stars(score));

        [Test] public void FormatsTime() => Assert.AreEqual("3:05", ScoreCalculator.FormatTime(185.7f));
    }

    public class FlowTests
    {
        [Test]
        public void HappyPathIsAllowed()
        {
            var path = new[] { GameState.Boot, GameState.Menu, GameState.Tutorial, GameState.Scan, GameState.Riddle, GameState.Hunt,
                GameState.Puzzle, GameState.PortalOpen, GameState.Underwater, GameState.Chest, GameState.Results, GameState.Scan };
            for (int i = 0; i < path.Length - 1; i++)
                Assert.IsTrue(GameFlow.CanTransition(path[i], path[i + 1]), $"{path[i]} -> {path[i + 1]}");
        }

        [Test] public void CannotSkipThePuzzle() => Assert.IsFalse(GameFlow.CanTransition(GameState.Hunt, GameState.PortalOpen));
        [Test] public void CannotOpenChestBeforeDiving() => Assert.IsFalse(GameFlow.CanTransition(GameState.Puzzle, GameState.Chest));
        [Test] public void MenuReachableFromAnywhereButBoot() => Assert.IsTrue(GameFlow.CanTransition(GameState.Underwater, GameState.Menu));
        [Test] public void SelfTransitionRejected() => Assert.IsFalse(GameFlow.CanTransition(GameState.Hunt, GameState.Hunt));

        [Test]
        public void TimerRunsOnlyDuringTheHunt()
        {
            Assert.IsFalse(GameFlow.IsTimed(GameState.Menu));
            Assert.IsFalse(GameFlow.IsTimed(GameState.Scan));
            Assert.IsTrue(GameFlow.IsTimed(GameState.Hunt));
            Assert.IsTrue(GameFlow.IsTimed(GameState.Chest));
            Assert.IsFalse(GameFlow.IsTimed(GameState.Results));
        }

        [TestCase(GameState.Riddle, GameState.Hunt)]
        [TestCase(GameState.Hunt, GameState.Hunt)]
        [TestCase(GameState.Underwater, GameState.Puzzle)]
        [TestCase(GameState.Chest, GameState.Puzzle)]
        public void ResumePoints(GameState saved, GameState expected) => Assert.AreEqual(expected, GameFlow.ResumePoint(saved));
    }

    public class PuzzleTests
    {
        [Test]
        public void CorrectOrderSolves()
        {
            var p = new SequenceLogic();
            Assert.AreEqual(SequenceLogic.Result.Correct, p.Choose(0));
            Assert.AreEqual(SequenceLogic.Result.Correct, p.Choose(1));
            Assert.AreEqual(SequenceLogic.Result.Correct, p.Choose(2));
            Assert.AreEqual(SequenceLogic.Result.Solved, p.Choose(3));
            Assert.IsTrue(p.Solved);
        }

        [Test]
        public void WrongTileResetsAndCountsMistake()
        {
            var p = new SequenceLogic();
            p.Choose(0);
            Assert.AreEqual(SequenceLogic.Result.Wrong, p.Choose(3));
            Assert.AreEqual(0, p.Progress);
            Assert.AreEqual(1, p.Mistakes);
        }

        [Test]
        public void ShuffleIsAPermutationAndNeverSorted()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var s = SequenceLogic.Shuffled(seed);
                CollectionAssert.AreEquivalent(new[] { 0, 1, 2, 3 }, s);
                Assert.IsFalse(s.SequenceEqual(new[] { 0, 1, 2, 3 }), $"seed {seed}");
            }
        }
    }

    public class SaveTests
    {
        [Test]
        public void RoundTripKeepsEverything()
        {
            var d = new SaveData { bestScore = 870, bestStars = 3, runsCompleted = 4 };
            d.settings.highContrast = true;
            d.settings.environment = EnvironmentMode.VirtualRoom;
            d.Unlock("dhow");
            d.checkpoint = new CheckpointData { valid = true, state = GameState.Hunt, elapsed = 42f, hints = 1, found = new List<ClueType> { ClueType.Key } };

            var back = SaveSystem.FromJson(SaveSystem.ToJson(d));
            Assert.AreEqual(870, back.bestScore);
            Assert.IsTrue(back.settings.highContrast);
            Assert.AreEqual(EnvironmentMode.VirtualRoom, back.settings.environment);
            Assert.Contains("dhow", back.unlockedFacts);
            Assert.AreEqual(GameState.Hunt, back.checkpoint.state);
            Assert.AreEqual(ClueType.Key, back.checkpoint.found[0]);
        }

        [Test] public void CorruptJsonFallsBackToDefaults() => Assert.IsNotNull(SaveSystem.FromJson("{not json").settings);
        [Test] public void UnlockIsIdempotent()
        {
            var d = new SaveData();
            Assert.IsTrue(d.Unlock("fattam"));
            Assert.IsFalse(d.Unlock("fattam"));
            Assert.AreEqual(1, d.unlockedFacts.Count);
        }
    }

    public class ContentTests
    {
        [Test]
        public void FactIdsAreUniqueAndReferencedFactsExist()
        {
            var ids = HeritageDatabase.All.Select(f => f.id).ToList();
            Assert.AreEqual(ids.Count, ids.Distinct().Count());
            foreach (ClueType t in System.Enum.GetValues(typeof(ClueType)))
                Assert.IsTrue(HeritageDatabase.TryGet(HeritageDatabase.FactForClue(t), out _), t.ToString());
            foreach (var id in new[] { "seib", "marawah", "fattam", "hajar", "dayeen", "ghais" })
                Assert.IsTrue(HeritageDatabase.TryGet(id, out _), id);
        }

        [Test]
        public void EveryLineUsedInCodeExists()
        {
            foreach (var id in new[] { "prologue_1", "prologue_2", "prologue_3", "prologue_4", "wreck_memory", "epilogue_1", "epilogue_2", "riddle_map", "riddle_shell", "riddle_key", "puzzle", "puzzle_wrong", "puzzle_hint",
                         "puzzle_right", "underwater", "wreck", "chest", "chest_open", "need_combine", "hunt_tip", "store_tip", "boundary", "scan" })
                Assert.IsTrue(StoryLines.Has(id), id);
        }

        [Test]
        public void ResultsFactPrefersThisRun()
        {
            var f = HeritageDatabase.PickResultsFact(new[] { "hajar" }, 7);
            Assert.AreEqual("hajar", f.id);
        }
    }

    public class StoryTests
    {
        [Test]
        public void ChaptersRunPrologueToEpilogue()
        {
            Assert.AreEqual(StoryLines.EpilogueNumber + 1, StoryLines.Chapters.Count);
            for (int i = 0; i < StoryLines.Chapters.Count; i++) Assert.AreEqual(i, StoryLines.Chapters[i].number);
            Assert.AreEqual("PROLOGUE", StoryLines.Chapter(0).Label);
            Assert.AreEqual("EPILOGUE", StoryLines.Chapter(StoryLines.EpilogueNumber).Label);
        }

        [Test]
        public void StoryTeachesRealFacts()
        {
            foreach (var id in StoryLines.AllIds)
            {
                var fact = StoryLines.FactForLine(id);
                if (fact != null) Assert.IsTrue(HeritageDatabase.TryGet(fact, out _), $"{id} -> {fact}");
            }
        }

        [Test]
        public void LinesFitOnASubtitlePanel()
        {
            foreach (var id in StoryLines.AllIds)
                Assert.LessOrEqual(StoryLines.Get(id).Length, 200, id);
        }
    }

    public class ArabicAndMomentTests
    {
        [Test]
        public void EveryArabicPreludeHasScriptAndSubtitle()
        {
            foreach (var id in StoryLines.AllIds)
            {
                var ar = StoryLines.ArabicPrelude(id);
                if (ar == null) continue;
                Assert.IsTrue(StoryLines.Has(ar), ar + " subtitle");
                Assert.IsTrue(StoryLines.ArabicScript.ContainsKey(ar), ar + " script");
                Assert.IsTrue(StoryLines.IsArabic(ar));
            }
            foreach (var kv in StoryLines.ArabicScript)
                Assert.IsTrue(StoryLines.Has(kv.Key), kv.Key + " needs a transliterated subtitle");
        }

        [Test]
        public void MomentsCountOnceAndReset()
        {
            Environment.MomentTracker.Reset();
            Assert.IsTrue(Environment.MomentTracker.Complete("oysters"));
            Assert.IsFalse(Environment.MomentTracker.Complete("oysters"));
            Assert.AreEqual(1, Environment.MomentTracker.Count);
            Environment.MomentTracker.Reset();
            Assert.AreEqual(0, Environment.MomentTracker.Count);
        }
    }

    public class QuizTests
    {
        [Test]
        public void EveryQuestionTeachesAKnownFact()
        {
            foreach (var q in HeritageQuiz.All)
            {
                Assert.IsTrue(HeritageDatabase.TryGet(q.factId, out _), q.factId);
                Assert.AreEqual(3, q.options.Length, q.question);
                Assert.AreEqual(q.options.Length, q.options.Distinct().Count(), q.question);
            }
        }

        [Test]
        public void RoundPrefersFactsFromThisRunAndHasNoRepeats()
        {
            var round = HeritageQuiz.PickRound(new[] { "hajar", "qafal" }, 11);
            Assert.AreEqual(HeritageQuiz.QuestionsPerRound, round.Count);
            Assert.AreEqual(round.Count, round.Select(q => q.factId).Distinct().Count());
            CollectionAssert.IsSubsetOf(new[] { "hajar", "qafal" }, round.Select(q => q.factId).ToList());
        }

        [Test]
        public void ShuffleTracksTheCorrectAnswer()
        {
            var q = HeritageQuiz.All[0];
            for (int seed = 0; seed < 50; seed++)
            {
                var order = HeritageQuiz.ShuffleOptions(q, seed, out int correct);
                Assert.AreEqual(0, order[correct]);
            }
        }

        [Test] public void RanksCoverEveryScore() => Assert.AreEqual("Heritage Scholar", HeritageQuiz.Rank(3));
    }

    public class PlacementTests
    {
        [Test]
        public void CluesRespectSpacingAndHeight()
        {
            var r = CluePlacement.Rules.Standing;
            for (int seed = 0; seed < 100; seed++)
            {
                var player = new Vector3(0, 1.6f, 0);
                var portal = new Vector3(0, 0, 2f);
                var pts = CluePlacement.Place(3, Vector3.zero, 0f, player, portal, 2.2f, r, seed);
                Assert.AreEqual(3, pts.Count);
                for (int i = 0; i < 3; i++)
                {
                    Assert.That(pts[i].y, Is.InRange(r.minHeight - 1e-3f, r.maxHeight + 1e-3f));
                    var flat = new Vector2(pts[i].x, pts[i].z);
                    Assert.GreaterOrEqual(flat.magnitude, r.minSeparation - 0.05f, "too close to player");
                    for (int j = i + 1; j < 3; j++)
                        Assert.GreaterOrEqual((pts[i] - pts[j]).magnitude, r.minSeparation - 0.05f, $"seed {seed}: clues {i},{j}");
                }
            }
        }
    }

    public class PlacementAvoidanceTests
    {
        [Test]
        public void CluesAvoidBlockedAreas()
        {
            // Block everything on the +X side (e.g. a wall of cushions); clues must land on the -X side.
            for (int seed = 0; seed < 50; seed++)
            {
                var pts = CluePlacement.Place(3, Vector3.zero, 0f, new Vector3(0, 1.6f, 0), new Vector3(0, 0, 2f), 2.2f,
                    CluePlacement.Rules.Standing, seed, p => p.x > 0.3f);
                foreach (var p in pts) Assert.LessOrEqual(p.x, 0.3f, $"seed {seed}: {p}");
            }
        }
    }

    public class FeedbackTests
    {
        [Test] public void JoystickMoveWorksUnlessPausedOrScaling()
        {
            Assert.IsTrue(LocomotionGate.MoveAllowed(false, 0), "free to move");
            Assert.IsFalse(LocomotionGate.MoveAllowed(true, 0), "paused");
            Assert.IsFalse(LocomotionGate.MoveAllowed(false, 1), "thumbstick is scaling a held clue");
            Assert.IsFalse(LocomotionGate.TeleportAllowed(GameState.Hunt, false, 0), "no teleport in the room");
            Assert.IsTrue(LocomotionGate.TeleportAllowed(GameState.Underwater, false, 0), "teleport underwater");
        }

        [Test] public void GullsBlendSmoothlyBetweenFlappingAndGliding()
        {
            float prevW = PearlHunters.Environment.SeagullFlight.FlapWeight(0f);
            float prevA = PearlHunters.Environment.SeagullFlight.WingAngle(0f, prevW);
            bool flapped = false, glided = false;
            for (float t = 0.01f; t < 21f; t += 0.01f)
            {
                float w = PearlHunters.Environment.SeagullFlight.FlapWeight(t);
                float a = PearlHunters.Environment.SeagullFlight.WingAngle(t, w);
                Assert.Less(Mathf.Abs(w - prevW), 0.05f, $"flap weight jumps at t={t}");
                Assert.Less(Mathf.Abs(a - prevA), 7f, $"wing angle jumps at t={t}");
                Assert.That(a, Is.InRange(-40f, 45f));
                if (w > 0.99f) flapped = true;
                if (w < 0.01f) glided = true;
                prevW = w; prevA = a;
            }
            Assert.IsTrue(flapped && glided, "the cycle includes real flapping and real gliding");
        }

        [Test] public void ChapterCardsAreQueuedNotSpoken()
        {
            Assert.IsTrue(Narrator.IsChapterCard("#chapter:1"));
            Assert.IsFalse(Narrator.IsChapterCard("prologue_1"));
            Assert.Greater(Narrator.ChapterHold, 2f, "the card has time to be read before the voice starts");
        }

        [Test] public void HeatIsZeroOutsideRadius() => Assert.AreEqual(0f, HotColdHint.HeatFor(2f, 1.5f));
        [Test] public void HeatIsOneAtContact() => Assert.AreEqual(1f, HotColdHint.HeatFor(0f, 1.5f));
        [Test] public void HeatRisesWhenCloser() => Assert.Greater(HotColdHint.HeatFor(0.5f, 1.5f), HotColdHint.HeatFor(1.0f, 1.5f));
        [Test]
        public void CluesPreferConcealedSpots()
        {
            // Concealment says only the west half of the room has hiding places: most clues should go there.
            int west = 0, total = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var pts = CluePlacement.Place(3, Vector3.zero, 0f, new Vector3(0, 1.6f, 0), new Vector3(0, 0, 2.5f), 2.2f,
                    CluePlacement.Rules.Standing, seed, null, null, p => p.x < -0.3f ? 1f : 0f);
                foreach (var p in pts) { total++; if (p.x < -0.3f) west++; }
            }
            Assert.Greater(west / (float)total, 0.6f, $"{west}/{total} clues in the concealed half");
        }

        [Test]
        public void HidingSpotsArePickedApartAndAwayFromThePortal()
        {
            var spots = new List<Vector3>
            {
                new Vector3(-1.72f, 0f, -1.1f), new Vector3(-1.95f, 0f, 2.385f), new Vector3(1.99f, 0.18f, 2.2f),
                new Vector3(2.38f, 1.27f, 1.2f), new Vector3(0.42f, 0f, -2.3f), new Vector3(2f, 0.18f, -0.4f),
                new Vector3(-2f, 0.18f, 0.45f), new Vector3(0.2f, 0f, 1.5f)   // last one is right by the portal
            };
            var player = new Vector3(0, 1.6f, 0); var portal = new Vector3(0, 0, 1.4f);
            var used = new HashSet<int>();
            for (int seed = 0; seed < 40; seed++)
            {
                var pick = CluePlacement.PickSpots(spots, 3, player, portal, CluePlacement.Rules.Standing, seed);
                Assert.IsNotNull(pick);
                Assert.AreEqual(3, pick.Count);
                CollectionAssert.DoesNotContain(pick, 7, "never next to the portal");
                for (int a = 0; a < 3; a++)
                {
                    used.Add(pick[a]);
                    for (int b = a + 1; b < 3; b++) Assert.GreaterOrEqual((spots[pick[a]] - spots[pick[b]]).magnitude, 1f);
                }
            }
            Assert.GreaterOrEqual(used.Count, 5, "the hunt should vary between runs");
            Assert.IsNull(CluePlacement.PickSpots(spots.GetRange(0, 2), 3, player, portal, CluePlacement.Rules.Standing, 1));
        }

        [Test]
        public void SettledCluesRestOnTheSurface()
        {
            var pts = CluePlacement.Place(3, Vector3.zero, 0f, new Vector3(0, 1.6f, 0), new Vector3(0, 0, 2.5f), 2.2f,
                CluePlacement.Rules.Standing, 7, null, p => new Vector3(p.x, 0.04f, p.z));
            foreach (var p in pts) Assert.AreEqual(0.04f, p.y, 1e-4f);
        }

        [Test] public void ChimeSilentBeyondChimeRadius() => Assert.AreEqual(0f, HotColdHint.ChimeVolume(1.0f, 0.8f, 0.6f, false, 0.15f));
        [Test] public void ChimeAudibleWhenVeryClose() => Assert.Greater(HotColdHint.ChimeVolume(0.1f, 0.8f, 0.6f, false, 0.15f), 0.3f);
        [Test] public void ChimeDuckedWhileGuideSpeaks() =>
            Assert.Less(HotColdHint.ChimeVolume(0.1f, 0.8f, 0.6f, true, 0.15f), HotColdHint.ChimeVolume(0.1f, 0.8f, 0.6f, false, 0.15f) * 0.2f);
        [Test] public void ScaleClamped()
        {
            Assert.AreEqual(ScaleWhileHeld.MinScale, ScaleWhileHeld.Clamp(0.01f));
            Assert.AreEqual(ScaleWhileHeld.MaxScale, ScaleWhileHeld.Clamp(10f));
        }
        [Test] public void TeleportOnlyUnderwater()
        {
            Assert.IsFalse(LocomotionGate.TeleportAllowed(GameState.Hunt, false, 0));
            Assert.IsTrue(LocomotionGate.TeleportAllowed(GameState.Underwater, false, 0));
            Assert.IsFalse(LocomotionGate.TeleportAllowed(GameState.Underwater, true, 0));
            Assert.IsFalse(LocomotionGate.TeleportAllowed(GameState.Underwater, false, 1));
        }
        [Test] public void BoundaryRampsAtEdge()
        {
            Assert.AreEqual(0f, BoundaryWarning.EdgeFactor(0.5f, 2f, 0.5f));
            Assert.AreEqual(1f, BoundaryWarning.EdgeFactor(2.1f, 2f, 0.5f));
        }
        [Test] public void SeatedPlayersGetTheRightRay() =>
            Assert.IsTrue(HandModeController.RightRayWanted(false, true, false, GameState.Hunt));

        [Test]
        public void LoopsAreSeamless()
        {
            var d = SynthKit.MakeLoop(SynthKit.Hum(2f, 55f), 0.2f);
            Assert.Less(Mathf.Abs(d[0] - d[d.Length - 1]), 0.2f);
        }
    }
}
