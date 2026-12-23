using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class ReadyCheckTests
    {
        private static readonly Vector3 Head = new Vector3(0, 1.6f, 0);
        private readonly ReadyCheck check = new ReadyCheck();

        [SetUp]
        public void SetUp() => check.Restart();

        private bool Step(bool handRaised, double now) => check.Update(true, handRaised, Head, now);

        /// <summary>Hands down for a second, then a hand up at the given time.</summary>
        private void RaiseHandAt(double now)
        {
            Step(false, now - 1.5);
            Step(false, now - 0.1);
            Step(true, now);
        }

        [Test]
        public void NoHand_NeverStarts()
        {
            Assert.IsFalse(Step(false, 0));
            Assert.IsFalse(Step(false, 1000));
            Assert.AreEqual(0, check.SecondsLeft(1000));
        }

        [Test]
        public void RaisedHand_StartsAfterFiveSeconds_EvenWhenLoweredAgain()
        {
            RaiseHandAt(10);
            Assert.AreEqual(5, check.SecondsLeft(10));
            Assert.AreEqual(1, check.SecondsLeft(14.5));
            Assert.IsFalse(Step(false, 14.9));
            Assert.IsTrue(Step(false, 15));
        }

        [Test]
        public void HeadsetTakenOff_StartsOver()
        {
            RaiseHandAt(10);
            Assert.IsFalse(check.Update(false, true, Head, 14));
            Assert.IsFalse(check.IsCountingDown);
            Assert.IsFalse(Step(false, 20));
            RaiseHandAt(30);
            Assert.IsFalse(Step(true, 34.9));
            Assert.IsTrue(Step(true, 35));
        }

        [Test]
        public void HeadMovedFar_StartsOver_EvenWhenTheHeadsetSaysItIsWorn()
        {
            RaiseHandAt(10);
            Assert.IsFalse(check.Update(true, true, Head + new Vector3(0, -0.5f, 0), 12));
            Assert.IsFalse(check.IsCountingDown);
            Assert.IsFalse(Step(true, 15));
        }

        [Test]
        public void SmallHeadMovement_DoesNotStopTheCountdown()
        {
            RaiseHandAt(10);
            Assert.IsFalse(check.Update(true, true, Head + new Vector3(0.2f, 0, 0), 12));
            Assert.IsTrue(check.IsCountingDown);
        }

        [Test]
        public void HandThatPutTheHeadsetOn_MustGoDownFirst()
        {
            Step(true, 0);
            Assert.IsTrue(check.MustLowerHands);
            Step(true, 3);
            Step(false, 4);
            Step(true, 4.5);
            Assert.IsFalse(check.IsCountingDown, "Not seen for half a second is not the same as down.");
            RaiseHandAt(10);
            Assert.IsTrue(check.IsCountingDown);
            Assert.IsFalse(check.MustLowerHands);
        }
    }
}
