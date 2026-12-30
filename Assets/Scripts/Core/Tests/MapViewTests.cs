using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class MapViewTests
    {
        private static readonly Vector2 Area = new Vector2(200, 400);

        private static MapView Corridor(float width, float length, Vector2 facing)
            => new MapView(new[] { new Vector2(0, 0), new Vector2(width, length) }, facing, Area);

        private static void AssertAt(float x, float y, Vector2 actual)
        {
            Assert.AreEqual(x, actual.x, 0.01f);
            Assert.AreEqual(y, actual.y, 0.01f);
        }

        [Test]
        public void WhatIsInFront_IsUp_AndRightStaysRight()
        {
            MapView map = Corridor(2, 8, new Vector2(0, 1));
            Assert.AreEqual(50f, map.UnitsPerMetre, 0.01f);
            AssertAt(50, 400, map.ToMap(new Vector2(0, 0)));
            AssertAt(150, 0, map.ToMap(new Vector2(2, 8)));
        }

        [Test]
        public void LookingTheOtherWay_TurnsTheMapAround()
        {
            MapView map = Corridor(2, 8, new Vector2(0, -1));
            AssertAt(150, 0, map.ToMap(new Vector2(0, 0)));
            AssertAt(50, 400, map.ToMap(new Vector2(2, 8)));
        }

        [Test]
        public void LongSideOfTheRoom_StandsUpright()
        {
            // Looking along x: the room's z is then to the left.
            MapView map = Corridor(8, 2, new Vector2(1, 0.2f));
            AssertAt(150, 400, map.ToMap(new Vector2(0, 0)));
            AssertAt(50, 0, map.ToMap(new Vector2(8, 2)));
            Assert.AreEqual(0f, map.TurnOf(new Vector2(1, 0)), 0.01f);
            Assert.AreEqual(90f, map.TurnOf(new Vector2(0, 1)), 0.01f);
        }

        [Test]
        public void OneObject_IsInTheMiddle()
        {
            var map = new MapView(new[] { new Vector2(3, 5) }, new Vector2(0, 1), Area);
            AssertAt(100, 200, map.ToMap(new Vector2(3, 5)));
            Assert.AreEqual(150f, map.UnitsPerMetre);
        }
    }
}
