using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class PlacementCheckTests
    {
        private static readonly Vector3 Head = new Vector3(1f, 1.6f, 2f);

        [Test]
        public void Gap_IsMeasuredFromBodyEdgeToObjectEdge()
        {
            // 1 m apart, minus 20 cm of body and 30 cm of object.
            Assert.AreEqual(0.5f, PlacementCheck.GapToBody(Head, new Vector3(2f, 0f, 2f), 0.3f), 0.0001f);
        }

        [Test]
        public void Height_DoesNotMatter()
        {
            Assert.IsFalse(PlacementCheck.IsClear(Head, new Vector3(1f, 0f, 2f), 0.1f));
            Assert.IsFalse(PlacementCheck.IsClear(Head, new Vector3(1f, 3f, 2f), 0.1f));
        }

        [TestCase(0.69f, false)]
        [TestCase(0.71f, true)]
        public void ObjectNeeds40cmOfFreeGap(float distance, bool clear)
        {
            Assert.AreEqual(clear, PlacementCheck.IsClear(Head, Head + new Vector3(0f, 0f, distance), 0.1f));
        }
    }
}
