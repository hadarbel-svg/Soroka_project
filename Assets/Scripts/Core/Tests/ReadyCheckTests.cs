using NUnit.Framework;

namespace Soroka.Core.Tests
{
    public class ReadyCheckTests
    {
        private readonly ReadyCheck check = new ReadyCheck();

        [SetUp]
        public void SetUp() => check.Restart();

        [Test]
        public void NoHand_NeverStarts()
        {
            Assert.IsFalse(check.Update(true, false, 0));
            Assert.IsFalse(check.Update(true, false, 1000));
            Assert.AreEqual(0, check.SecondsLeft(1000));
        }

        [Test]
        public void RaisedHand_StartsAfterFiveSeconds_EvenWhenLoweredAgain()
        {
            Assert.IsFalse(check.Update(true, true, 10));
            Assert.AreEqual(5, check.SecondsLeft(10));
            Assert.AreEqual(1, check.SecondsLeft(14.5));
            Assert.IsFalse(check.Update(true, false, 14.9));
            Assert.IsTrue(check.Update(true, false, 15));
        }

        [Test]
        public void HeadsetTakenOff_StartsOver()
        {
            check.Update(true, true, 0);
            Assert.IsFalse(check.Update(false, true, 4));
            Assert.IsFalse(check.IsCountingDown);
            Assert.IsFalse(check.Update(true, true, 20));
            Assert.IsFalse(check.Update(true, true, 24.9));
            Assert.IsTrue(check.Update(true, true, 25));
        }
    }
}
