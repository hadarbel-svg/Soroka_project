using NUnit.Framework;

namespace Soroka.Core.Tests
{
    public class RoundStateTests
    {
        [TestCase(ObjectSize.Medium, 1)]
        [TestCase(ObjectSize.Big, 3)]
        [TestCase(ObjectSize.Small, 5)]
        public void Coin_GivesPointsForItsSizeAndDisappears(ObjectSize size, int points)
        {
            var env = new EnvironmentData();
            env.Put(RehabObjectType.Coin, size);
            var round = new RoundState(env);

            ContactResult result = round.ReportContact("coin_1", BodyPart.LeftHand);

            Assert.AreEqual(SessionEventType.CoinCollected, result.Type);
            Assert.IsTrue(result.Disappears);
            Assert.AreEqual(points, round.Score);
            Assert.AreEqual(1, round.CoinsCollected);
        }

        [Test]
        public void Coin_IsNotCollectedByBody()
        {
            var round = new RoundState(Build.OneOfEach());
            Assert.IsFalse(round.ReportContact("coin_1", BodyPart.Body).Counted);
            Assert.AreEqual(0, round.CoinsCollected);
        }

        [Test]
        public void Coin_CountsOnlyOnce()
        {
            var round = new RoundState(Build.OneOfEach());
            round.ReportContact("coin_1", BodyPart.LeftHand);
            Assert.IsFalse(round.ReportContact("coin_1", BodyPart.RightHand).Counted);
            Assert.AreEqual(1, round.Score);
        }

        [TestCase(BodyPart.LeftHand)]
        [TestCase(BodyPart.RightHand)]
        [TestCase(BodyPart.Body)]
        public void Virus_CostsOnePointAndDisappears(BodyPart part)
        {
            var round = new RoundState(Build.OneOfEach());
            ContactResult result = round.ReportContact("virus_1", part);

            Assert.AreEqual(SessionEventType.VirusHit, result.Type);
            Assert.IsTrue(result.Disappears);
            Assert.IsFalse(round.ReportContact("virus_1", part).Counted);
            Assert.AreEqual(-1, round.Score);
            Assert.AreEqual(1, round.VirusesHit);
        }

        [TestCase(BodyPart.LeftHand)]
        [TestCase(BodyPart.Body)]
        public void Chair_CostsNothingButIsCounted(BodyPart part)
        {
            var round = new RoundState(Build.OneOfEach());
            Assert.AreEqual(SessionEventType.ChairCollision, round.ReportContact("chair_1", part).Type);
            Assert.AreEqual(0, round.Score);
            Assert.AreEqual(1, round.ChairCollisions);
        }

        [Test]
        public void MovingObstacle_StaysAndCountsAgain()
        {
            var round = new RoundState(Build.OneOfEach());
            Assert.IsFalse(round.ReportContact("moving_obstacle_1", BodyPart.Body).Disappears);
            Assert.IsTrue(round.ReportContact("moving_obstacle_1", BodyPart.RightHand).Counted);
            Assert.AreEqual(-2, round.Score);
            Assert.AreEqual(2, round.ObstaclesHit);
            Assert.AreEqual(0, round.VirusesHit);
        }

        [Test]
        public void WrongOrder_CoinStaysAndScoresNothing()
        {
            var env = new EnvironmentData();
            string big = env.Put(RehabObjectType.Coin, ObjectSize.Big, 1).id;
            string regular = env.Put(RehabObjectType.Coin, ObjectSize.Medium, 2).id;
            var round = new RoundState(env);

            ContactResult tooEarly = round.ReportContact(regular, BodyPart.LeftHand);
            Assert.AreEqual(SessionEventType.WrongOrder, tooEarly.Type);
            Assert.IsFalse(tooEarly.Disappears);
            Assert.AreEqual("order=2;expected=1", tooEarly.Details);
            Assert.AreEqual(0, round.Score);
            Assert.AreEqual(1, round.WrongOrderTouches);

            Assert.AreEqual(SessionEventType.CoinCollected, round.ReportContact(big, BodyPart.LeftHand).Type);
            Assert.AreEqual(SessionEventType.CoinCollected, round.ReportContact(regular, BodyPart.LeftHand).Type);
            Assert.AreEqual(4, round.Score);
            Assert.IsTrue(round.AllCoinsCollected);
        }

        [Test]
        public void SameOrderNumber_CanBeCollectedInAnyOrder()
        {
            var env = new EnvironmentData();
            env.Put(RehabObjectType.Coin, ObjectSize.Big, 1);
            env.Put(RehabObjectType.Coin, ObjectSize.Big, 1);
            var round = new RoundState(env);
            Assert.AreEqual(SessionEventType.CoinCollected, round.ReportContact("coin_2", BodyPart.LeftHand).Type);
            Assert.AreEqual(SessionEventType.CoinCollected, round.ReportContact("coin_1", BodyPart.LeftHand).Type);
        }

        [Test]
        public void CoinWithoutOrder_IsAlwaysAllowed()
        {
            var env = new EnvironmentData();
            env.Put(RehabObjectType.Coin, ObjectSize.Big, 1);
            string free = env.Put(RehabObjectType.Coin, ObjectSize.Medium, 0).id;
            Assert.AreEqual(SessionEventType.CoinCollected, new RoundState(env).ReportContact(free, BodyPart.LeftHand).Type);
        }

        [Test]
        public void RoundWithoutCoins_IsNeverComplete()
        {
            var env = new EnvironmentData();
            env.Put(RehabObjectType.Chair);
            Assert.IsFalse(new RoundState(env).AllCoinsCollected);
        }

        [TestCase(null)]
        [TestCase("unknown")]
        public void UnknownObject_IsIgnored(string id)
        {
            Assert.IsFalse(new RoundState(Build.OneOfEach()).ReportContact(id, BodyPart.LeftHand).Counted);
        }
    }
}
