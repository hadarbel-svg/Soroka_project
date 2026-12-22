using NUnit.Framework;

namespace Soroka.Core.Tests
{
    public class TouchTrackerTests
    {
        private TouchTracker tracker;
        private int hits;

        [SetUp]
        public void SetUp()
        {
            tracker = new TouchTracker();
            hits = 0;
            Away(0);
        }

        private void Step(bool touching, bool near, double now)
        {
            if (!tracker.IsNewTouch(touching, near, now)) return;
            hits++;
            tracker.StartPause(now);
        }

        private void Touch(double now) => Step(true, true, now);
        private void AlmostTouch(double now) => Step(false, true, now);
        private void Away(double now) => Step(false, false, now);

        [Test]
        public void FirstTouch_CountsOnce()
        {
            Touch(1);
            Touch(1.01);
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void StayingInside_CountsOnce()
        {
            for (double t = 1; t < 11; t += 0.02) Touch(t);
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void SwayingAgainstTheObject_CountsOnce()
        {
            for (double t = 1; t < 11; t += 0.04)
            {
                Touch(t);
                AlmostTouch(t + 0.02);
            }
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void MovedAwayAndPauseOver_CountsAgain()
        {
            Touch(1);
            Away(1.5);
            Touch(3);
            Assert.AreEqual(2, hits);
        }

        [Test]
        public void BackDuringPause_IsTheSameHit_UntilMovedAwayAgain()
        {
            Touch(1);
            Away(1.5);
            Touch(2);
            Touch(5);
            Assert.AreEqual(1, hits);

            Away(6);
            Touch(7);
            Assert.AreEqual(2, hits);
        }

        [Test]
        public void AlreadyTouchingAtRoundStart_IsIgnoredUntilMovedAway()
        {
            tracker = new TouchTracker();
            Touch(0);
            Touch(5);
            Assert.AreEqual(0, hits);

            Away(6);
            Touch(6.1);
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void TouchCausedByAPositionJump_IsIgnoredUntilMovedAway()
        {
            tracker.Restart();
            Touch(1);
            Touch(5);
            Assert.AreEqual(0, hits);

            Away(6);
            Touch(6.1);
            Assert.AreEqual(1, hits);
        }

        // Numbers from the first headset tests (2026-12-22).
        [TestCase(2.61f, 0.18, true, TestName = "Jump_HeadsetPutBackOn")]
        [TestCase(0.86f, 0.028, true, TestName = "Jump_PositionCorrected")]
        [TestCase(0.03f, 0.014, false, TestName = "Jump_FastWalking_IsNot")]
        [TestCase(0.60f, 0.40, false, TestName = "Jump_WalkingDuringAFrozenFrame_IsNot")]
        public void Jump(float distance, double seconds, bool expected)
        {
            Assert.AreEqual(expected, TouchRules.IsJump(distance, seconds));
        }

        [Test]
        public void TouchThatWasNotCounted_StartsNoPause()
        {
            Assert.IsTrue(tracker.IsNewTouch(true, true, 1));
            Assert.IsTrue(tracker.IsNewTouch(true, true, 1.02));
        }
    }
}
