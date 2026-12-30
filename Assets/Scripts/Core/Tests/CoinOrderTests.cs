using NUnit.Framework;

namespace Soroka.Core.Tests
{
    public class CoinOrderTests
    {
        [Test]
        public void Any_GivesNoOrderToAnySize()
        {
            Assert.IsFalse(CoinOrder.Any.Matters);
            Assert.AreEqual(0, CoinOrder.Any.CollectionOrderFor(ObjectSize.Big));
            Assert.AreEqual(0, CoinOrder.Any.CollectionOrderFor(ObjectSize.Small));
            Assert.AreEqual("any", CoinOrder.Any.ToLogText());
        }

        [Test]
        public void TwoMovesUp_ReachEveryPlace_AndLeaveTheFirstListUnchanged()
        {
            CoinOrder smallFirst = CoinOrder.BiggerFirst.MoveUp(2).MoveUp(1);
            CollectionAssert.AreEqual(new[] { ObjectSize.Small, ObjectSize.Big, ObjectSize.Medium }, smallFirst.Sizes);
            Assert.AreEqual(1, smallFirst.CollectionOrderFor(ObjectSize.Small));
            Assert.AreEqual(3, smallFirst.CollectionOrderFor(ObjectSize.Medium));
            Assert.AreEqual("small>big>medium", smallFirst.ToLogText());
            Assert.AreEqual("big>medium>small", CoinOrder.BiggerFirst.ToLogText());
        }

        [Test]
        public void MoveUp_IgnoresRowsThatCannotMove()
        {
            Assert.AreSame(CoinOrder.BiggerFirst, CoinOrder.BiggerFirst.MoveUp(0));
            Assert.AreSame(CoinOrder.BiggerFirst, CoinOrder.BiggerFirst.MoveUp(3));
        }

        [Test]
        public void TryFromSizes_TakesNothingOrEverySizeOnce()
        {
            Assert.IsTrue(CoinOrder.TryFromSizes(new ObjectSize[0], out CoinOrder any));
            Assert.IsFalse(any.Matters);
            Assert.IsTrue(CoinOrder.TryFromSizes(new[] { ObjectSize.Small, ObjectSize.Big, ObjectSize.Medium }, out CoinOrder order));
            Assert.AreEqual("small>big>medium", order.ToLogText());
            Assert.IsFalse(CoinOrder.TryFromSizes(new[] { ObjectSize.Small, ObjectSize.Small, ObjectSize.Big }, out _));
            Assert.IsFalse(CoinOrder.TryFromSizes(new[] { ObjectSize.Small }, out _));
            Assert.IsFalse(CoinOrder.TryFromSizes(null, out _));
        }

        [Test]
        public void Describe_LeavesOutSizesThatAreNotInTheRoom()
        {
            var env = new EnvironmentData();
            env.Put(RehabObjectType.Coin, ObjectSize.Small);
            env.Put(RehabObjectType.Coin, ObjectSize.Medium);
            env.Put(RehabObjectType.Virus);
            Assert.AreEqual("regular, then small", CoinOrder.BiggerFirst.Describe(env));
        }

        [Test]
        public void PatientNote_IsOnlyThereWhenTheOrderMatters()
        {
            Assert.AreEqual("Collect the coins in this order: big, then small.", CoinOrder.BiggerFirst.PatientNote(size => size != ObjectSize.Medium));
            Assert.IsEmpty(CoinOrder.BiggerFirst.PatientNote(size => size == ObjectSize.Big));
            Assert.IsEmpty(CoinOrder.Any.PatientNote(size => true));
        }
    }
}
