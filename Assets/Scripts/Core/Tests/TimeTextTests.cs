using NUnit.Framework;

namespace Soroka.Core.Tests
{
    public class TimeTextTests
    {
        [TestCase(0, "0:00")]
        [TestCase(7.2, "0:07")]
        [TestCase(59.6, "1:00")]
        [TestCase(125, "2:05")]
        [TestCase(3605, "60:05")]
        public void TimeText_ShowsMinutesAndSeconds(double seconds, string expected)
            => Assert.AreEqual(expected, EventDescriptions.TimeText(seconds));
    }
}
