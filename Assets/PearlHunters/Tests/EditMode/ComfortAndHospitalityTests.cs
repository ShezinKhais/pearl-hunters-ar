using NUnit.Framework;
using UnityEngine;
using PearlHunters.Environment;

namespace PearlHunters.Tests
{
    public class SmoothLocomotionTests
    {
        [Test] public void InsideDeadzoneIsStill() => Assert.AreEqual(Vector2.zero, SmoothLocomotion.ApplyDeadzone(new Vector2(0.1f, 0.1f), 0.18f));

        [Test] public void FullDeflectionStaysFull() =>
            Assert.AreEqual(1f, SmoothLocomotion.ApplyDeadzone(Vector2.up, 0.18f).magnitude, 1e-4f);

        [Test] public void JustPastDeadzoneStartsGently() =>
            Assert.Less(SmoothLocomotion.ApplyDeadzone(new Vector2(0f, 0.2f), 0.18f).magnitude, 0.05f);

        [Test] public void EaseAcceleratesNoFasterThanRate()
        {
            var v = SmoothLocomotion.Ease(Vector3.zero, Vector3.forward * 2f, 5f, 9f, 0.1f);
            Assert.AreEqual(0.5f, v.magnitude, 1e-4f);
        }

        [Test] public void EaseStopsFasterThanItStarts()
        {
            var v = SmoothLocomotion.Ease(Vector3.forward, Vector3.zero, 5f, 9f, 0.1f);
            Assert.AreEqual(0.1f, v.magnitude, 1e-4f);
        }

        [Test] public void MoveBlockedWhilePausedOrSuppressed()
        {
            Assert.IsTrue(LocomotionGate.MoveAllowed(false, 0));
            Assert.IsFalse(LocomotionGate.MoveAllowed(true, 0));
            Assert.IsFalse(LocomotionGate.MoveAllowed(false, 1));
        }
    }

    public class FloorCalibrationTests
    {
        [Test] public void ControllerBelowFloorRaisesView() =>
            Assert.AreEqual(0.13f, FloorCalibration.Solve(0f, 0f, -0.1f), 1e-4f);

        [Test] public void ControllerOnFloorKeepsOffset() =>
            Assert.AreEqual(0.2f, FloorCalibration.Solve(0.2f, 0f, FloorCalibration.ControllerTouchHeight), 1e-4f);

        [Test] public void OffsetIsClamped() =>
            Assert.AreEqual(FloorCalibration.MaxOffset, FloorCalibration.Solve(0.5f, 0f, -2f), 1e-4f);
    }

    public class FinjanTests
    {
        [Test] public void TippedCupAtMouthSips() =>
            Assert.IsTrue(FinjanCup.AtLips(new Vector3(0, 1.5f, 0.05f), Quaternion.Euler(50, 0, 0) * Vector3.up, new Vector3(0, 1.52f, 0.02f), 0.14f));

        [Test] public void UprightCupDoesNotSip() =>
            Assert.IsFalse(FinjanCup.AtLips(new Vector3(0, 1.5f, 0.05f), Vector3.up, new Vector3(0, 1.52f, 0.02f), 0.14f));

        [Test] public void FarCupDoesNotSip() =>
            Assert.IsFalse(FinjanCup.AtLips(new Vector3(0, 1.0f, 0.4f), Vector3.forward, new Vector3(0, 1.52f, 0f), 0.14f));

        [Test] public void FlickerStaysInRange()
        {
            for (float t = 0; t < 30f; t += 0.37f)
            {
                float f = FlameFlicker.Flicker(t, 4.2f);
                Assert.That(f, Is.InRange(0f, 1f));
            }
        }
    }
}

namespace PearlHunters.Tests
{
    public class JourneyTests
    {
        [Test] public void VirtualRoomRouteRunsDoorToHomecoming()
        {
            var path = new[] { GameState.Puzzle, GameState.Departure, GameState.Voyage, GameState.Underwater, GameState.Chest,
                GameState.Ascent, GameState.Homecoming, GameState.Results };
            for (int i = 0; i < path.Length - 1; i++)
                Assert.IsTrue(GameFlow.CanTransition(path[i], path[i + 1]), $"{path[i]} -> {path[i + 1]}");
        }

        [Test] public void CannotSailBeforeThePuzzle() => Assert.IsFalse(GameFlow.CanTransition(GameState.Hunt, GameState.Departure));
        [Test] public void CannotDiveWithoutBoarding() => Assert.IsFalse(GameFlow.CanTransition(GameState.Departure, GameState.Underwater));
        [Test] public void CannotSkipTheRope() => Assert.IsFalse(GameFlow.CanTransition(GameState.Ascent, GameState.Results));

        [Test] public void JourneyIsNotTimed()
        {
            foreach (var s in new[] { GameState.Departure, GameState.Voyage, GameState.Ascent, GameState.Homecoming })
            {
                Assert.IsFalse(GameFlow.IsTimed(s), s.ToString());
                Assert.IsTrue(GameFlow.IsJourney(s), s.ToString());
            }
            Assert.IsTrue(GameFlow.IsTimed(GameState.Underwater));
        }

        [Test] public void TeleportOnTheWayBackToTheRope() => Assert.IsTrue(LocomotionGate.TeleportAllowed(GameState.Ascent, false, 0));

        [Test] public void RoutePassesThroughItsEnds()
        {
            var pts = new[] { new Vector3(0, 0, 0), new Vector3(2, 0, 10), new Vector3(8, 0, 20), new Vector3(10, 0, 30) };
            Assert.Less((JourneyDirector.PathPoint(pts, 0f) - pts[0]).magnitude, 1e-4f);
            Assert.Less((JourneyDirector.PathPoint(pts, 1f) - pts[3]).magnitude, 1e-4f);
            Assert.Less((JourneyDirector.PathPoint(pts, 1f / 3f) - pts[1]).magnitude, 1e-3f);
        }

        [Test] public void SailEaseStartsAndStopsGently()
        {
            Assert.AreEqual(0f, JourneyDirector.SailEase(0f), 1e-5f);
            Assert.AreEqual(1f, JourneyDirector.SailEase(1f), 1e-5f);
            Assert.Less(JourneyDirector.SailEase(0.05f), 0.01f);
            Assert.AreEqual(0.5f, JourneyDirector.SailEase(0.5f), 1e-5f);
        }

        [Test] public void FattamGoesOnTheNoseNotTheChin()
        {
            var head = new Vector3(0, 1.6f, 0);
            Assert.IsTrue(DiveGear.AtTarget(DiveGear.Wear.Nose, head + Vector3.forward * 0.08f, head, Vector3.up, Vector3.forward, Vector3.zero, 0.16f));
            Assert.IsFalse(DiveGear.AtTarget(DiveGear.Wear.Nose, head + Vector3.down * 0.4f, head, Vector3.up, Vector3.forward, Vector3.zero, 0.16f));
        }

        [Test] public void DayeenHangsAtTheChest()
        {
            var head = new Vector3(0, 1.6f, 0);
            Assert.IsTrue(DiveGear.AtTarget(DiveGear.Wear.Chest, new Vector3(0, 1.17f, 0.1f), head, Vector3.up, Vector3.forward, Vector3.zero, 0.22f));
        }

        [Test] public void EveryJourneyLineExists()
        {
            foreach (var id in new[] { "puzzle_right_door", "door_hint", "at_jetty", "cast_off", "sail_1", "sail_2", "sail_3", "arrive_bank", "gear_fattam",
                         "gear_khabat", "gear_dayeen", "gear_ready", "gear_wait", "descend", "ascent_tip", "surfaced", "home_shore" })
                Assert.IsTrue(StoryLines.Has(id), id);
        }
    }
}

namespace PearlHunters.Tests
{
    public class LipSyncTests
    {
        [Test] public void SilenceKeepsTheJawClosed() => Assert.AreEqual(0f, GuideSpirit.JawWeight(0f));
        [Test] public void LoudSpeechOpensFully() => Assert.AreEqual(100f, GuideSpirit.JawWeight(1.5f));
        [Test] public void HalfVoiceHalfOpen() => Assert.AreEqual(50f, GuideSpirit.JawWeight(0.5f), 1e-4f);
    }
}

namespace PearlHunters.Tests
{
    public class LipEnvelopeTests
    {
        [Test] public void SilenceStaysClosedAndSpeechOpens()
        {
            int f = 6000; var mono = new float[f];               // 0.5 s silence then 0.5 s tone
            for (int i = f / 2; i < f; i++) mono[i] = 0.3f * Mathf.Sin(i * 0.3f);
            var env = Narrator.BuildEnvelope(mono, f / 1);
            Assert.AreEqual(0f, env[2], 1e-4f);
            Assert.Greater(env[env.Length - 2], 0.8f);
        }
    }
}

namespace PearlHunters.Tests
{
    public class GestureMoodTests
    {
        [Test] public void SplitsLinesIntoSentences() =>
            Assert.AreEqual(3, GuideGestures.SplitSentences("There she is, a sambuk. Teak from India! Step aboard?").Length);

        [Test] public void StormMemoryIsSad() =>
            Assert.AreEqual(GuideGestures.Sad, GuideGestures.MoodOf("On the voyage home, a shamal storm took our dhow."));

        [Test] public void InstructionPoints() =>
            Assert.AreEqual(GuideGestures.Point, GuideGestures.MoodOf("Step aboard at the plank."));

        [Test] public void ExclamationIsExcited() =>
            Assert.AreEqual(GuideGestures.Excited, GuideGestures.MoodOf("After all these years, she shines again!"));

        [Test] public void QuestionShrugs() =>
            Assert.AreEqual(GuideGestures.Question, GuideGestures.MoodOf("What must happen before anyone can dive?"));

        [Test] public void PlainTellingIsNeutral() =>
            Assert.AreEqual(GuideGestures.Neutral, GuideGestures.MoodOf("My crew named her Al-Qamar."));

        [Test] public void EveryStoryLineGetsAMood()
        {
            foreach (var id in new[] { "prologue_1", "prologue_2", "prologue_3", "prologue_4", "at_jetty", "chest_open", "gahwa_offer" })
                foreach (var s in GuideGestures.SplitSentences(StoryLines.Get(id)))
                    Assert.IsNotEmpty(GuideGestures.MoodOf(s), id);
        }
    }

    public class NarratorResumeTests
    {
        static float[] Env()
        {
            var e = new float[200];
            for (int i = 0; i < 200; i++) e[i] = (i >= 60 && i < 80) ? 0f : 0.6f;   // phrase, a third-second pause, phrase
            return e;
        }

        [Test] public void ResumesAtStartOfCurrentPhrase() => Assert.AreEqual(80f / 60f, Narrator.PhraseStart(Env(), 2.5f), 1e-3f);

        [Test] public void FirstPhraseResumesFromTheTop() => Assert.AreEqual(0f, Narrator.PhraseStart(Env(), 0.7f), 1e-3f);

        [Test] public void ShortDipIsNotAPause()
        {
            var e = Env();
            for (int i = 120; i < 125; i++) e[i] = 0f;   // a 1/12 s dip inside a word
            Assert.AreEqual(80f / 60f, Narrator.PhraseStart(e, 2.8f), 1e-3f);
        }

        [Test] public void ResumeLeadInsExist()
        {
            Assert.IsTrue(StoryLines.Has("resume_1"));
            Assert.IsTrue(StoryLines.Has("resume_2"));
        }
    }

    public class CreatureSwimSmoothnessTests
    {
        /// <summary>Exact angle between two rotations. Quaternion.Angle snaps anything under ~0.2 deg to zero, which
        /// would look like stop-start jitter at small per-frame turns.</summary>
        static float AngleDeg(Quaternion a, Quaternion b)
        {
            double dot = System.Math.Abs((double)a.x * b.x + (double)a.y * b.y + (double)a.z * b.z + (double)a.w * b.w);
            return (float)(2.0 * System.Math.Acos(System.Math.Min(1.0, dot)) * 180.0 / System.Math.PI);
        }

        [Test]
        public void RayTurnsSmoothlyWithoutShudder()
        {
            var go = new GameObject("Ray");
            var swim = go.AddComponent<CreatureSwim>();
            swim.center = Vector3.zero; swim.radius = new Vector3(5f, 0.1f, 4f); swim.speed = 0.45f; swim.bank = 16f;
            float prevStep = -1f, worstJump = 0f;
            var last = go.transform.rotation;
            for (int i = 0; i < 2400; i++)                       // 40 s at 60 fps, with uneven frame times
            {
                float dt = (i % 3 == 0) ? 1f / 45f : 1f / 72f;
                swim.Step(dt, i * dt);
                float step = AngleDeg(last, go.transform.rotation) / dt;   // degrees per second
                if (i > 120 && prevStep >= 0f) worstJump = Mathf.Max(worstJump, Mathf.Abs(step - prevStep));
                prevStep = step; last = go.transform.rotation;
            }
            Object.DestroyImmediate(go);
            Assert.Less(worstJump, 6f, "turn rate changed by " + worstJump + " deg/s between frames");
        }
    }
}
