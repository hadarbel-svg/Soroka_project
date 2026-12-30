using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class RoomShapeTests
    {
        private static Vector2[] Box(float left, float bottom, float right, float top)
            => new[] { new Vector2(left, bottom), new Vector2(right, bottom), new Vector2(right, top), new Vector2(left, top) };

        [Test]
        public void Circle_MustStayInsideTheWalls()
        {
            var room = new RoomShape();
            room.AddFloor(Box(0, 0, 4, 3));
            Assert.IsTrue(room.IsFree(new Vector2(0.5f, 1), 0.49f));
            Assert.IsFalse(room.IsFree(new Vector2(0.5f, 1), 0.51f));
            Assert.IsFalse(room.IsFree(new Vector2(-1, 1), 0.1f));
        }

        [Test]
        public void MissingCornerOfAnLShapedRoom_IsNotFree()
        {
            var room = new RoomShape();
            room.AddFloor(new[]
            {
                new Vector2(0, 0), new Vector2(4, 0), new Vector2(4, 2), new Vector2(2, 2), new Vector2(2, 4), new Vector2(0, 4)
            });
            Assert.IsTrue(room.IsFree(new Vector2(1, 3), 0.5f));
            Assert.IsFalse(room.IsFree(new Vector2(3, 3), 0.1f));
            Assert.IsFalse(room.IsFree(new Vector2(1.8f, 1.8f), 0.5f));
        }

        [Test]
        public void Furniture_IsKeptClear()
        {
            var room = new RoomShape();
            room.AddFloor(Box(0, 0, 4, 4));
            room.AddFurniture(Box(1, 1, 2, 2));
            Assert.IsFalse(room.IsFree(new Vector2(1.5f, 1.5f), 0.1f));
            Assert.IsFalse(room.IsFree(new Vector2(2.2f, 1.5f), 0.3f));
            Assert.IsTrue(room.IsFree(new Vector2(2.4f, 1.5f), 0.3f));
        }

        [Test]
        public void PlacesOutsideTheSafetyBoundary_AreNotFree()
        {
            var room = new RoomShape();
            room.AddFloor(Box(0, 0, 4, 4));
            Assert.IsFalse(room.HasSafeArea);
            Assert.IsTrue(room.IsFree(new Vector2(3.5f, 2), 0.2f));

            room.SetSafeArea(Box(1, 1, 3, 3));
            Assert.IsTrue(room.HasSafeArea);
            Assert.IsTrue(room.IsFree(new Vector2(2, 2), 0.5f));
            Assert.IsFalse(room.IsFree(new Vector2(3.5f, 2), 0.2f));
            Assert.IsFalse(room.IsFree(new Vector2(2.9f, 2), 0.2f));
        }

        [Test]
        public void NoSafetyBoundary_LeavesTheWholeFloorFree()
        {
            var room = new RoomShape();
            room.AddFloor(Box(0, 0, 4, 4));
            room.SetSafeArea(new Vector2[0]);
            Assert.IsFalse(room.HasSafeArea);
            Assert.IsTrue(room.IsFree(new Vector2(3.5f, 2), 0.2f));
        }

        [Test]
        public void PartBehindFurniture_CannotBeReached()
        {
            var room = new RoomShape();
            room.AddFloor(Box(0, 0, 3, 6));
            // From wall to wall, so nobody can pass.
            room.AddFurniture(Box(0, 2, 3, 3));
            var reach = new ReachMap(room, new Vector2(1.5f, 1), AutoRules.WalkingRadius);
            Assert.IsTrue(reach.CanReach(new Vector2(0.5f, 0.5f), 0.2f));
            Assert.IsFalse(reach.CanReach(new Vector2(1.5f, 5), 0.2f));
        }

        [Test]
        public void GapWideEnoughForAPerson_CanBePassed()
        {
            var room = new RoomShape();
            room.AddFloor(Box(0, 0, 3, 6));
            room.AddFurniture(Box(0, 2, 2.2f, 3));
            Assert.IsTrue(new ReachMap(room, new Vector2(1.5f, 1), AutoRules.WalkingRadius).CanReach(new Vector2(1.5f, 5), 0.2f));
        }
    }
}
