using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class ManualBuilderTests
    {
        private const float Line = 1.5f;
        private static readonly PlaceableKind Regular = new PlaceableKind(RehabObjectType.Coin, ObjectSize.Medium, "");
        private static readonly PlaceableKind Big = new PlaceableKind(RehabObjectType.Coin, ObjectSize.Big, "");
        private static readonly PlaceableKind Small = new PlaceableKind(RehabObjectType.Coin, ObjectSize.Small, "");
        private static readonly PlaceableKind Virus = new PlaceableKind(RehabObjectType.Virus, ObjectSize.None, "");
        private static readonly PlaceableKind Obstacle = new PlaceableKind(RehabObjectType.MovingObstacle, ObjectSize.None, "");

        // A quarter turn around the vertical axis, so the line of an obstacle runs along z instead of x.
        private static readonly Quaternion QuarterTurn = new Quaternion(0f, Mathf.Sqrt(0.5f), 0f, Mathf.Sqrt(0.5f));

        private ManualBuilder builder;

        /// <summary>A floor of 4 x 3 m with a table of 1 x 1 m in one corner. Every object has a radius of 0.2 m.</summary>
        [SetUp]
        public void SetUp()
        {
            var room = new RoomShape();
            room.AddFloor(Rectangle(0, 0, 4, 3));
            room.AddFurniture(Rectangle(3, 2, 4, 3));
            builder = new ManualBuilder(room, (type, size) => 0.2f, Line);
        }

        private static List<Vector2> Rectangle(float x1, float y1, float x2, float y2)
            => new List<Vector2> { new Vector2(x1, y1), new Vector2(x2, y1), new Vector2(x2, y2), new Vector2(x1, y2) };

        private bool Fits(RehabObjectType type, float x, float z, Quaternion? turn = null)
            => builder.FitsInRoom(type, ObjectSize.None, new Vector3(x, 1f, z), turn ?? Quaternion.identity);

        [Test]
        public void OutsideTheFloor_DoesNotFit()
        {
            Assert.IsTrue(Fits(RehabObjectType.Virus, 0.3f, 1f));
            Assert.IsFalse(Fits(RehabObjectType.Virus, 0.1f, 1f));
            Assert.IsFalse(Fits(RehabObjectType.Virus, -1f, 1f));
        }

        [Test]
        public void AboveATable_OnlyAChairDoesNotFit()
        {
            Assert.IsTrue(Fits(RehabObjectType.Coin, 3.5f, 2.5f));
            Assert.IsTrue(Fits(RehabObjectType.Virus, 3.5f, 2.5f));
            Assert.IsFalse(Fits(RehabObjectType.Chair, 3.5f, 2.5f));
            Assert.IsTrue(Fits(RehabObjectType.Chair, 1f, 1f));
        }

        [Test]
        public void SafetyBoundary_CountsToo()
        {
            var room = new RoomShape();
            room.AddFloor(Rectangle(0, 0, 4, 3));
            room.SetSafeArea(Rectangle(0, 0, 2, 3));
            builder = new ManualBuilder(room, (type, size) => 0.2f, Line);
            Assert.IsTrue(Fits(RehabObjectType.Coin, 1f, 1f));
            Assert.IsFalse(Fits(RehabObjectType.Coin, 3f, 1f));
        }

        [Test]
        public void MovingObstacle_NeedsItsWholeLine_InTheDirectionItIsTurned()
        {
            Assert.IsTrue(Fits(RehabObjectType.MovingObstacle, 1f, 0.5f));
            Assert.IsFalse(Fits(RehabObjectType.MovingObstacle, 0.8f, 0.5f));
            Assert.IsFalse(Fits(RehabObjectType.MovingObstacle, 1f, 0.5f, QuarterTurn));
            Assert.IsTrue(Fits(RehabObjectType.MovingObstacle, 0.8f, 1.5f, QuarterTurn));
        }

        [Test]
        public void PlacesOfAMovingObstacle_GoFromEndToEnd()
        {
            List<Vector3> places = builder.PlacesOf(RehabObjectType.MovingObstacle, new Vector3(2f, 1f, 1f), Quaternion.identity);
            Assert.AreEqual(1.25f, places[0].x, 1e-4f);
            Assert.AreEqual(2.75f, places[places.Count - 1].x, 1e-4f);
            Assert.AreEqual(1, builder.PlacesOf(RehabObjectType.Virus, Vector3.zero, Quaternion.identity).Count);
        }

        [Test]
        public void TooClose_IsLessThan40CmBetweenBodyAndObject()
        {
            // Body 0.2 + object 0.2 + free space 0.4 = 0.8 m between the middles.
            EnvironmentObject coin = builder.Place(Regular, new Vector3(1f, 1f, 1f), Quaternion.identity);
            CollectionAssert.AreEqual(new[] { coin }, builder.TooCloseTo(new Vector3(1.79f, 1.6f, 1f), 0f));
            Assert.IsEmpty(builder.TooCloseTo(new Vector3(1.81f, 1.6f, 1f), 0f));
            Assert.IsNotEmpty(builder.TooCloseTo(new Vector3(1.81f, 1.6f, 1f), ManualRules.StepAwayExtra));
        }

        [Test]
        public void TooClose_LooksAtTheWholeLineOfAMovingObstacle()
        {
            builder.Place(Obstacle, new Vector3(1f, 1f, 1f), Quaternion.identity);
            Assert.IsNotEmpty(builder.TooCloseTo(new Vector3(2.4f, 1.6f, 1f), 0f));
            Assert.IsEmpty(builder.TooCloseTo(new Vector3(2.6f, 1.6f, 1f), 0f));
        }

        [Test]
        public void Finish_SetsTheOrder_AndGivesNewIdsAfterADelete()
        {
            EnvironmentObject unwanted = builder.Place(Regular, Vector3.zero, Quaternion.identity);
            builder.Place(Big, new Vector3(1f, 1.2f, 2f), Quaternion.identity);
            builder.Place(Small, Vector3.one, Quaternion.identity);
            builder.Place(Virus, Vector3.one, Quaternion.identity);
            builder.Delete(unwanted);

            EnvironmentData env = builder.Finish(CoinOrder.BiggerFirst.MoveUp(2), "room-a");
            Assert.AreEqual("room-a", env.roomId);
            CollectionAssert.AreEqual(new[] { "coin_1", "coin_2", "virus_1" }, env.objects.ConvertAll(o => o.id));
            CollectionAssert.AreEqual(new[] { 1, 2, 0 }, env.objects.ConvertAll(o => o.collectionOrder));
            Assert.AreEqual(new Vector3(1f, 1.2f, 2f), env.objects[0].position);
            Assert.IsEmpty(env.Validate());
        }

        [Test]
        public void SavedLayout_IsCopied_AndWhatDoesNotFitIsLeftOutOfTheRoundOnly()
        {
            EnvironmentObject inside = builder.Place(Regular, new Vector3(1f, 1f, 1f), Quaternion.identity);
            builder.Place(Virus, new Vector3(3f, 1f, 1f), Quaternion.identity);
            EnvironmentData saved = builder.Finish(CoinOrder.Any, "room-a");

            var smaller = new RoomShape();
            smaller.AddFloor(Rectangle(0, 0, 2, 3));
            var loaded = new ManualBuilder(smaller, (type, size) => 0.2f, Line, saved);
            Assert.AreEqual(1, loaded.FittingCount);
            Assert.IsTrue(loaded.HasFittingCoin);
            Assert.AreEqual(2, loaded.Finish(CoinOrder.Any, "room-b").objects.Count);
            CollectionAssert.AreEqual(new[] { "coin_1" }, loaded.FinishForRound(CoinOrder.Any, "room-b").objects.ConvertAll(o => o.id));
            Assert.IsEmpty(loaded.TooCloseTo(new Vector3(3f, 1.6f, 1f), 0f));

            loaded.Delete(loaded.Objects[0]);
            Assert.IsFalse(loaded.HasFittingCoin);
            Assert.AreEqual(2, saved.objects.Count);
            Assert.AreEqual(inside.position, saved.objects[0].position);
        }

        [Test]
        public void UpdateRoom_ChecksTheObjectsAgain()
        {
            builder.Place(Regular, new Vector3(3f, 1f, 1f), Quaternion.identity);
            Assert.IsTrue(builder.HasFittingCoin);
            var smaller = new RoomShape();
            smaller.AddFloor(Rectangle(0, 0, 2, 3));
            builder.UpdateRoom(smaller);
            Assert.IsFalse(builder.HasFittingCoin);
        }

        [Test]
        public void HasCoin_FollowsPlacingAndDeleting()
        {
            builder.Place(Virus, Vector3.zero, Quaternion.identity);
            Assert.IsFalse(builder.HasCoin);
            EnvironmentObject coin = builder.Place(Small, Vector3.one, Quaternion.identity);
            Assert.IsTrue(builder.HasCoin);
            builder.Delete(coin);
            Assert.IsFalse(builder.HasCoin);
        }
    }
}
