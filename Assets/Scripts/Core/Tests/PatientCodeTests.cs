using System;
using System.IO;
using NUnit.Framework;

namespace Soroka.Core.Tests
{
    public class PatientCodeTests
    {
        [Test]
        public void Code_IsInCapitals_WithoutSpacesAround()
        {
            var choices = new GameChoices { PatientCode = " p014 " };
            Assert.AreEqual("P014", choices.PatientCode);
            choices.PatientCode = null;
            Assert.AreEqual("", choices.PatientCode);
        }

        [Test]
        public void NewPatient_ClearsTheCode()
        {
            var choices = new GameChoices { PatientCode = "P014" };
            choices.Reset();
            Assert.AreEqual("", choices.PatientCode);
        }

        [Test]
        public void HasLogs_OnlyForACodeWithASession()
        {
            string root = Path.Combine(Path.GetTempPath(), "SorokaCodeTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                Assert.IsFalse(LogPaths.HasLogs(root, "P014"));
                Directory.CreateDirectory(Path.Combine(root, "P014", "2026-12-29_12-00-00"));
                Directory.CreateDirectory(Path.Combine(root, "DANA_L", "2026-12-29_12-00-00"));
                Directory.CreateDirectory(Path.Combine(root, "EMPTY"));
                Assert.IsTrue(LogPaths.HasLogs(root, "P014"));
                Assert.IsTrue(LogPaths.HasLogs(root, "DANA L"));
                Assert.IsFalse(LogPaths.HasLogs(root, "P01"));
                Assert.IsFalse(LogPaths.HasLogs(root, "EMPTY"));
                Assert.IsFalse(LogPaths.HasLogs(root, ""));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
