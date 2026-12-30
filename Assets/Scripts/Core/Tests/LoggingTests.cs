using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class LoggingTests
    {
        private const string MotionHeader =
            "session_id,participant_id,round_id,t_unix_ms,t_round_s," +
            "head_px,head_py,head_pz,head_qx,head_qy,head_qz,head_qw," +
            "left_px,left_py,left_pz,left_qx,left_qy,left_qz,left_qw,left_tracked," +
            "right_px,right_py,right_pz,right_qx,right_qy,right_qz,right_qw,right_tracked";
        private const string EventsHeader =
            "participant_id,round_id,clock_time,t_round_s,event,description," +
            "points,score,coins_left," +
            "object_id,object_type,object_size,body_part,details," +
            "session_id,t_unix_ms";
        private const string SummaryHeader =
            "session_id,participant_id,round_id,start_time,mode,side,difficulty," +
            "final_score,coins_collected,total_coins,viruses_hit,chair_collisions,obstacles_hit," +
            "wrong_order,duration_s,end_reason";
        private const string ObjectsHeader =
            "session_id,participant_id,round_id,object_id,object_type,object_size,collection_order,px,py,pz,turn_deg";

        private GameObject holder;
        private SessionManager manager;
        private SessionLogging logging;
        private FakePoses poses;
        private FakeTime time;
        private string root;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "SorokaCoreTests", Guid.NewGuid().ToString("N"));
            holder = new GameObject("LoggingTests");
            manager = holder.AddComponent<SessionManager>();
            logging = holder.AddComponent<SessionLogging>();
            time = new FakeTime();
            poses = new FakePoses();
            manager.Clock = time.CreateClock();
            logging.RootFolder = root;
            logging.PoseSource = poses;
            logging.Connect(manager);
        }

        [TearDown]
        public void TearDown()
        {
            logging.Disconnect();
            UnityEngine.Object.DestroyImmediate(holder);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void SimulatedRound_WritesFourMatchingFiles()
        {
            // Kept after the test, so that the files can be opened and checked by eye.
            string sampleRoot = Path.Combine(Path.GetTempPath(), "SorokaCoreSample");
            DeleteOldSample(sampleRoot);
            logging.RootFolder = sampleRoot;

            var env = new EnvironmentData { roomId = "sample-room" };
            env.Put(RehabObjectType.Coin, ObjectSize.Big, 1);
            env.Put(RehabObjectType.Coin, ObjectSize.Medium, 2);
            env.Put(RehabObjectType.Virus);
            env.Put(RehabObjectType.Chair);
            var config = new SessionConfig
            {
                participantId = "P014", side = PlaySide.Left, difficulty = Difficulty.Medium,
                coinCount = 2, virusCount = 1, chairCount = 1
            };

            Assert.IsTrue(manager.StartRound(config, env));
            RunFrames(2.0);
            manager.ReportContact("coin_2", BodyPart.RightHand);
            poses.Sample.leftTracked = false;
            RunFrames(1.0);
            manager.ReportContact("chair_1", BodyPart.Body);
            manager.ReportContact("virus_1", BodyPart.LeftHand);
            RunFrames(1.0);
            manager.ReportContact("coin_1", BodyPart.RightHand);
            manager.ReportContact("coin_2", BodyPart.RightHand);
            string sessionId = manager.Session.SessionId;
            manager.EndSession();

            string[] motion = Read("P014_motion.csv");
            string[] events = Read("P014_events.csv");
            string[] summary = Read("P014_summary.csv");
            string[] objects = Read("P014_objects.csv");

            Assert.AreEqual(MotionHeader, motion[0]);
            Assert.AreEqual(EventsHeader, events[0]);
            Assert.AreEqual(SummaryHeader, summary[0]);
            Assert.AreEqual(ObjectsHeader, objects[0]);
            CollectionAssert.AreEqual(new[] { "coin_1", "coin_2", "virus_1", "chair_1" }, Column(objects, 3));

            // 4 seconds at 50 per second.
            Assert.That(motion.Length - 1, Is.InRange(196, 204));
            CollectionAssert.AreEqual(
                new[] { "round_start", "wrong_order", "chair_collision", "virus_hit", "coin_collected", "coin_collected", "round_end" },
                Column(events, 4));
            StringAssert.Contains("\"Right hand touched coin_2 (regular coin) too early, so it stays. Allowed now: coin_1.\",0,0,2,", events[2]);
            Assert.AreEqual(2, summary.Length);

            for (int i = 1; i < events.Length; i++)
            {
                StringAssert.StartsWith("P014,1,", events[i]);
                StringAssert.Contains("," + sessionId + ",", events[i]);
            }
            foreach (string[] file in new[] { motion, summary, objects })
            {
                CollectionAssert.AreEqual(Repeat(sessionId, file.Length - 1), Column(file, 0));
                CollectionAssert.AreEqual(Repeat("P014", file.Length - 1), Column(file, 1));
                CollectionAssert.AreEqual(Repeat("1", file.Length - 1), Column(file, 2));
            }

            string[] row = summary[1].Split(',');
            CollectionAssert.AreEqual(
                new[] { "Auto", "Left", "Medium", "3", "2", "2", "1", "1", "0", "1", "4.0", "all_coins" },
                new ArraySegment<string>(row, 4, 12));

            Debug.Log("[Soroka.Core] Sample log files: " + logging.SessionFolder);
        }

        [Test]
        public void UntrackedHand_HasEmptyCells()
        {
            poses.Sample.leftTracked = false;
            manager.StartRound(new SessionConfig { participantId = "P1" }, Build.OneOfEach());
            logging.RecordFrame();
            manager.EndSession();

            string[] cells = Read("P1_motion.csv")[1].Split(',');
            Assert.AreEqual(28, cells.Length);
            for (int i = 12; i < 19; i++) Assert.AreEqual("", cells[i]);
            Assert.AreEqual("0", cells[19]);
            Assert.AreEqual("0.8000", cells[20]);
            Assert.AreEqual("1", cells[27]);
        }

        [Test]
        public void Objects_AreWrittenForEveryRoundWithTheirPlace()
        {
            var env = new EnvironmentData();
            env.Add(RehabObjectType.Coin, ObjectSize.Big, 1, new Vector3(1.5f, 1.1f, -0.25f), Quaternion.identity);
            env.Add(RehabObjectType.Chair, ObjectSize.None, 0, new Vector3(-1f, 0f, 2f), new Quaternion(0f, -0.70710678f, 0f, 0.70710678f));
            for (int round = 0; round < 2; round++)
            {
                manager.StartRound(new SessionConfig { participantId = "P1" }, env);
                manager.EndRound(RoundEndReason.EndButton);
            }
            manager.EndSession();

            string[] rows = Read("P1_objects.csv");
            Assert.AreEqual(5, rows.Length);
            StringAssert.EndsWith(",P1,1,coin_1,coin,big,1,1.5000,1.1000,-0.2500,0.0", rows[1]);
            StringAssert.EndsWith(",P1,2,chair_1,chair,,0,-1.0000,0.0000,2.0000,270.0", rows[4]);
        }

        [Test]
        public void FewerObjectsThanAskedFor_IsInTheEventsFile()
        {
            var env = new EnvironmentData();
            env.Put(RehabObjectType.Coin, ObjectSize.Medium);
            manager.StartRound(new SessionConfig { participantId = "P1", coinCount = 2, chairCount = 3 }, env);
            manager.EndSession();

            string start = Read("P1_events.csv")[1];
            StringAssert.Contains("Asked for 5 objects, but only 1 fit.", start);
            StringAssert.Contains("asked_coins=2;asked_viruses=0;asked_chairs=3;coin_order=any;coins=1;viruses=0;chairs=0", start);
        }

        [Test]
        public void Motion_IsRecordedOnlyWhileARoundRuns()
        {
            manager.StartRound(new SessionConfig { participantId = "P1" }, Build.OneOfEach());
            logging.RecordFrame();
            manager.EndRound(RoundEndReason.EndButton);
            RunFrames(1.0);
            manager.EndSession();
            Assert.AreEqual(2, Read("P1_motion.csv").Length);
        }

        [Test]
        public void SlowFrame_DoesNotCreateCopies()
        {
            manager.StartRound(new SessionConfig { participantId = "P1" }, Build.OneOfEach());
            logging.RecordFrame();
            time.Advance(1.0);
            logging.RecordFrame();
            time.Advance(0.001);
            logging.RecordFrame();
            manager.EndSession();
            Assert.AreEqual(3, Read("P1_motion.csv").Length);
        }

        [Test]
        public void Data_IsOnDiskWithinASecond()
        {
            manager.StartRound(new SessionConfig { participantId = "P1" }, Build.OneOfEach());
            manager.ReportContact("virus_1", BodyPart.Body);
            RunFrames(1.1);
            // The files are still open here, as they would be if the app was killed.
            Assert.AreEqual(3, Read("P1_events.csv").Length);
            Assert.Greater(Read("P1_motion.csv").Length, 40);
        }

        [Test]
        public void EmptyCode_NamesFilesByStartTime()
        {
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            string stamp = manager.Session.StartStamp;
            manager.EndSession();

            Assert.AreEqual(Path.Combine(root, "no-code", stamp), logging.SessionFolder);
            string[] row = Read(stamp + "_summary.csv")[1].Split(',');
            Assert.AreEqual(stamp, row[0]);
            Assert.AreEqual("", row[1]);
        }

        [Test]
        public void SessionsInTheSameSecond_DoNotOverwriteEachOther()
        {
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            manager.EndSession();
            string first = logging.SessionFolder;
            manager.StartRound(new SessionConfig(), Build.OneOfEach());
            manager.EndSession();
            Assert.AreEqual(first + "_2", logging.SessionFolder);
        }

        [TestCase("P 01/..\\x", "P_01____x")]
        [TestCase("\u05d0\u05d1-7", "\u05d0\u05d1-7")]
        public void UnusualCode_GivesASafeFolderName(string code, string expected)
        {
            Assert.AreEqual(expected, LogPaths.SafeName(code));
        }

        [Test]
        public void CodeWithComma_StaysInOneCell()
        {
            manager.StartRound(new SessionConfig { participantId = "a,\"b\"" }, Build.OneOfEach());
            manager.EndSession();
            StringAssert.Contains(",\"a,\"\"b\"\"\",1,", Read("a__b__summary.csv")[1]);
        }

        [Test]
        public void Numbers_UseADecimalPointInEveryLanguage()
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");
                Assert.AreEqual("1.500", CsvFile.Number(1.5, 3));
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }

        [Test]
        public void DiskProblem_IsReportedAndTheRoundContinues()
        {
            // A file where the log folder should be makes every write fail.
            Directory.CreateDirectory(Path.GetDirectoryName(root));
            File.WriteAllText(root, "");
            try
            {
                using (var errors = new ExpectedErrors())
                {
                    Assert.IsTrue(manager.StartRound(new SessionConfig(), Build.OneOfEach()));
                    RunFrames(1.5);
                    manager.ReportContact("coin_1", BodyPart.LeftHand);
                    Assert.AreEqual(1, manager.Round.Score);
                    manager.EndSession();
                    errors.AssertCaught(4, "Cannot write");
                }
            }
            finally
            {
                File.Delete(root);
            }
        }

        private static void DeleteOldSample(string folder)
        {
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                // The old sample is open in Excel. It stays, and the new one goes to a folder next to it.
            }
        }

        /// <summary>Plays frames at 72 per second, the normal speed of the Quest.</summary>
        private void RunFrames(double seconds)
        {
            int frames = (int)Math.Round(seconds * 72);
            for (int i = 0; i < frames; i++)
            {
                logging.RecordFrame();
                time.Advance(seconds / frames);
            }
        }

        private string[] Read(string fileName)
        {
            using (var stream = new FileStream(Path.Combine(logging.SessionFolder, fileName), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            {
                return reader.ReadToEnd().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            }
        }

        private static string[] Column(string[] lines, int index)
        {
            var cells = new string[lines.Length - 1];
            for (int i = 1; i < lines.Length; i++) cells[i - 1] = lines[i].Split(',')[index];
            return cells;
        }

        private static string[] Repeat(string text, int count)
        {
            var all = new string[count];
            for (int i = 0; i < count; i++) all[i] = text;
            return all;
        }
    }
}
