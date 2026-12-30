using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class SessionManagerTests
    {
        private GameObject holder;
        private SessionManager manager;
        private FakeTime time;
        private List<SessionEvent> events;
        private List<RoundSummary> summaries;

        [SetUp]
        public void SetUp()
        {
            holder = new GameObject("SessionManagerTests");
            manager = holder.AddComponent<SessionManager>();
            time = new FakeTime();
            manager.Clock = time.CreateClock();
            events = new List<SessionEvent>();
            summaries = new List<RoundSummary>();
            manager.EventRaised += events.Add;
            manager.RoundEnded += summaries.Add;
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(holder);

        [Test]
        public void AllCoins_EndsTheRoundOnce()
        {
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            time.Advance(12.5);
            manager.ReportContact("coin_1", BodyPart.LeftHand);
            manager.EndRound(RoundEndReason.EndButton);

            Assert.IsFalse(manager.IsRoundRunning);
            Assert.AreEqual(1, summaries.Count);
            Assert.AreEqual(RoundEndReason.AllCoins, summaries[0].EndReason);
            Assert.AreEqual(12.5, summaries[0].DurationSeconds, 1e-6);
            CollectionAssert.AreEqual(
                new[] { SessionEventType.RoundStart, SessionEventType.CoinCollected, SessionEventType.RoundEnd },
                events.ConvertAll(e => e.Type));
        }

        [Test]
        public void EveryMode_LogsTheCoinOrder()
        {
            EnvironmentData env = Build.OneOfEach();
            env.Put(RehabObjectType.Coin, ObjectSize.Small);
            manager.StartRound(new SessionConfig { mode = SessionMode.Manual, coinOrder = CoinOrder.BiggerFirst.MoveUp(2) }, env);
            StringAssert.Contains(";coin_order=big>small>medium;", events[0].Details);
            StringAssert.Contains("coin order: small, then regular", events[0].Description);
            manager.EndRound(RoundEndReason.EndButton);

            manager.StartRound(new SessionConfig { mode = SessionMode.Manual }, Build.OneOfEach());
            StringAssert.Contains(";coin_order=any;", events[2].Details);
            StringAssert.Contains("coins in any order", events[2].Description);
            manager.EndRound(RoundEndReason.EndButton);

            manager.StartRound(new GameChoices { Difficulty = Difficulty.Hard }.ToAutoConfig(), Build.OneOfEach());
            StringAssert.Contains(";asked_chairs=2;coin_order=big>medium>small;", events[4].Details);
        }

        [Test]
        public void PresetRound_LogsTheLayout()
        {
            manager.StartRound(new SessionConfig
            {
                mode = SessionMode.Preset, coinOrder = CoinOrder.BiggerFirst, layoutName = "Layout 3 2026-12-23 14:40:05",
                layoutChanged = true, objectsLeftOut = 2
            }, Build.OneOfEach());
            StringAssert.Contains(";layout=Layout 3 2026-12-23 14:40:05;changed=yes;other_room=no;left_out=2;coin_order=big>medium>small;", events[0].Details);
            StringAssert.Contains("Layout 3 2026-12-23 14:40:05 with unsaved changes, coin order: regular", events[0].Description);
            StringAssert.Contains("do not fit in the room: 2.", events[0].Description);
        }

        [Test]
        public void EndButton_EndsTheRound()
        {
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            manager.EndRound(RoundEndReason.EndButton);
            Assert.AreEqual(RoundEndReason.EndButton, summaries[0].EndReason);
        }

        [Test]
        public void Timer_EndsTheRoundWhenTimeIsUp()
        {
            manager.StartRound(new SessionConfig { timerEnabled = true, timerSeconds = 30 }, Build.OneOfEach());
            time.Advance(29.9);
            manager.CheckTimer();
            Assert.IsTrue(manager.IsRoundRunning);
            time.Advance(0.2);
            manager.CheckTimer();
            Assert.AreEqual(RoundEndReason.Timer, summaries[0].EndReason);
        }

        [Test]
        public void Timer_IsIgnoredInPresetMode()
        {
            manager.StartRound(new SessionConfig { mode = SessionMode.Preset, timerEnabled = true, timerSeconds = 30 }, Build.OneOfEach());
            time.Advance(500);
            manager.CheckTimer();
            Assert.IsTrue(manager.IsRoundRunning);
        }

        [Test]
        public void AppClosed_EndsTheRound()
        {
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            manager.EndSession(RoundEndReason.AppClosed);
            Assert.AreEqual(RoundEndReason.AppClosed, summaries[0].EndReason);
            Assert.IsNull(manager.Session);
        }

        [Test]
        public void PausedTime_DoesNotCount()
        {
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            long startMs = manager.Clock.UnixMs;
            time.Advance(5);
            manager.Clock.Pause();
            time.Advance(60);
            manager.Clock.Resume();
            time.Advance(5);
            Assert.AreEqual(10, manager.Clock.RoundSeconds, 1e-6);
            Assert.AreEqual(70000, manager.Clock.UnixMs - startMs);
        }

        [Test]
        public void RealTime_NeverGoesBackwardsWhenDeviceClockChanges()
        {
            long before = manager.Clock.UnixMs;
            manager.Clock.Pause();
            time.Utc = time.Utc.AddHours(-1);
            manager.Clock.Resume();
            Assert.GreaterOrEqual(manager.Clock.UnixMs, before);
        }

        [Test]
        public void ContactsOutsideARound_AreIgnored()
        {
            Assert.IsFalse(manager.ReportContact("coin_1", BodyPart.LeftHand).Counted);
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            manager.EndRound(RoundEndReason.EndButton);
            Assert.IsFalse(manager.ReportContact("virus_1", BodyPart.LeftHand).Counted);
            Assert.AreEqual(0, manager.Round.VirusesHit);
        }

        [Test]
        public void ChangingSettingsDuringTheRound_ChangesNothing()
        {
            var config = new SessionConfig { timerEnabled = true, timerSeconds = 30 };
            EnvironmentData env = Build.OneOfEach();
            manager.StartRound(config, env);

            config.timerSeconds = 1;
            env.objects[0].size = ObjectSize.Small;
            time.Advance(5);
            manager.CheckTimer();
            manager.ReportContact("coin_1", BodyPart.LeftHand);

            Assert.AreEqual(RoundEndReason.AllCoins, summaries[0].EndReason);
            Assert.AreEqual(1, summaries[0].Score);
        }

        [Test]
        public void SamePatient_KeepsTheSession_NewPatientStartsAnother()
        {
            PlayRound(" P014 ");
            SessionInfo first = manager.Session;
            PlayRound("P014");
            Assert.AreSame(first, manager.Session);
            Assert.AreEqual(2, manager.RoundId);

            PlayRound("P015");
            Assert.AreNotSame(first, manager.Session);
            Assert.AreEqual("P015", manager.Session.ParticipantId);
            Assert.AreEqual(1, manager.RoundId);
        }

        [Test]
        public void EmptyCode_UsesStartTimeAsSessionId()
        {
            PlayRound("  ");
            Assert.AreEqual("", manager.Session.ParticipantId);
            StringAssert.IsMatch(@"^\d{4}-\d{2}-\d{2}_\d{2}-\d{2}-\d{2}$", manager.Session.SessionId);
        }

        [Test]
        public void SecondStart_IsRefusedWhileARoundRuns()
        {
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            using (var errors = new ExpectedErrors())
            {
                Assert.IsFalse(manager.StartRound(new SessionConfig(), Build.OneOfEach()));
                errors.AssertCaught(1, "already running");
            }
            Assert.AreEqual(1, manager.RoundId);
        }

        [Test]
        public void BadSettings_AreRefusedWithoutOpeningASession()
        {
            using (var errors = new ExpectedErrors())
            {
                Assert.IsFalse(manager.StartRound(new SessionConfig { coinCount = -1 }, new EnvironmentData()));
                errors.AssertCaught(1, "cannot be negative");
            }
            Assert.IsNull(manager.Session);
        }

        [Test]
        public void Spawner_IsToldWhatToDo()
        {
            var spawner = new RecordingSpawner();
            manager.Spawner = spawner;
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            manager.ReportContact("chair_1", BodyPart.Body);
            manager.ReportContact("coin_1", BodyPart.LeftHand);
            CollectionAssert.AreEqual(new[] { "spawn 4", "remove coin_1", "clear" }, spawner.Calls);
        }

        private void PlayRound(string participantId)
        {
            manager.StartRound(new SessionConfig { participantId = participantId }, Build.OneOfEach());
            manager.EndRound(RoundEndReason.EndButton);
        }

        private sealed class RecordingSpawner : IObjectSpawner
        {
            public readonly List<string> Calls = new List<string>();
            public void Spawn(EnvironmentData environment) => Calls.Add("spawn " + environment.objects.Count);
            public void Remove(string objectId) => Calls.Add("remove " + objectId);
            public void Clear() => Calls.Add("clear");
        }
    }
}
