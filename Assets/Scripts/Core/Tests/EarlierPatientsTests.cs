using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Soroka.Core.Tests
{
    public class EarlierPatientsTests
    {
        private string root;

        [SetUp]
        public void SetUp() => root = Path.Combine(Path.GetTempPath(), "SorokaPatientsTests_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        private void Session(string folder, string stamp, string code = null)
        {
            string session = Path.Combine(root, folder, stamp);
            Directory.CreateDirectory(session);
            if (code != null) File.WriteAllText(Path.Combine(session, folder + "_events.csv"), "participant_id,round_id\n" + code + ",1\n");
        }

        [Test]
        public void NoLogs_GiveAnEmptyList() => Assert.AreEqual(0, EarlierPatients.Load(root).Count);

        [Test]
        public void Patients_ComeWithTheLatestFirst_AndTheCodeAsTyped()
        {
            Session("P014", "2026-12-22_10-00-00", "P014");
            Session("P014", "2026-12-24_10-00-00", "P014");
            Session("TEST_A", "2026-12-23_10-00-00", "TEST A");
            Session("TEST_A", "2026-12-29_12-54-47_2", "TEST A");
            Session("TEST_A", "2026-12-29_12-54-47", "TEST A");

            List<EarlierPatient> found = EarlierPatients.Load(root);
            Assert.AreEqual(2, found.Count);
            Assert.AreEqual("TEST A", found[0].Code);
            Assert.AreEqual(3, found[0].Sessions);
            Assert.AreEqual(new DateTime(2026, 12, 29, 12, 54, 47), found[0].LastSession);
            Assert.AreEqual("P014", found[1].Code);
            Assert.AreEqual(2, found[1].Sessions);
        }

        [Test]
        public void FoldersThatAreNoPatient_AreSkipped()
        {
            Session(LogPaths.NoCodeFolder, "2026-12-22_10-00-00", "");
            Session("P001", "something else");
            Session("P002", "2026-12-22_10-00-00"); // Without files, so only the folder tells the code.

            List<EarlierPatient> found = EarlierPatients.Load(root);
            Assert.AreEqual(1, found.Count);
            Assert.AreEqual("P002", found[0].Code);
        }
    }
}
