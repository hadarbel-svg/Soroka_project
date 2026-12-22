using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    /// <summary>
    /// Catches the errors a test causes on purpose, so that a red line in the Console always means a real problem.
    /// </summary>
    internal sealed class ExpectedErrors : ILogHandler, IDisposable
    {
        private readonly ILogHandler normal = Debug.unityLogger.logHandler;
        private readonly List<string> caught = new List<string>();

        public ExpectedErrors() => Debug.unityLogger.logHandler = this;

        public void AssertCaught(int count, string text)
        {
            Assert.AreEqual(count, caught.Count, string.Join("\n", caught));
            foreach (string message in caught) StringAssert.Contains(text, message);
        }

        public void LogFormat(LogType logType, UnityEngine.Object context, string format, params object[] args)
        {
            if (logType == LogType.Error) caught.Add(string.Format(format, args));
            else normal.LogFormat(logType, context, format, args);
        }

        public void LogException(Exception exception, UnityEngine.Object context) => normal.LogException(exception, context);

        public void Dispose() => Debug.unityLogger.logHandler = normal;
    }
}
