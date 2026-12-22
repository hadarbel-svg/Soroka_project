using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class AutoGeneratorTests
    {
        private const int Rounds = 15;
        private const float Tiny = 0.0001f;

        // The real sizes of the prefabs in Assets/Prefab/Core.
        private static float Footprint(RehabObjectType type, ObjectSize size)
        {
            if (type == RehabObjectType.Chair) return 0.452f;
            if (type == RehabObjectType.Virus) return 0.223f;
            return size == ObjectSize.Big ? 0.371f : size == ObjectSize.Small ? 0.093f : 0.185f;
        }

        private static RoomShape Room(float width, float length)
        {
            var room = new RoomShape();
            room.AddFloor(new[] { new Vector2(0, 0), new Vector2(width, 0), new Vector2(width, length), new Vector2(0, length) });
            return room;
        }

        private static SessionConfig Ask(int coins, int viruses, int chairs, Difficulty difficulty = Difficulty.Easy, PlaySide side = PlaySide.Both)
            => new SessionConfig { coinCount = coins, virusCount = viruses, chairCount = chairs, difficulty = difficulty, side = side };

        private static EnvironmentData Generate(RoomShape room, SessionConfig config, StartPlace start, int seed)
            => new AutoGenerator(room, Footprint, new System.Random(seed)).Generate(config, start, "room-a");

        private static StartPlace Middle(float width, float length, float facingX = 0, float facingZ = 1)
            => new StartPlace(new Vector3(width / 2, 1.6f, length / 2), new Vector3(facingX, 0, facingZ));

        [Test]
        public void LargeRoom_HoldsEverythingByTheRules([Values] Difficulty difficulty)
        {
            RoomShape room = Room(6, 6);
            StartPlace start = Middle(6, 6);
            float spacing = DifficultyRules.For(difficulty).MinSpacing;

            for (int seed = 0; seed < Rounds; seed++)
            {
                EnvironmentData env = Generate(room, Ask(5, 5, 5, difficulty), start, seed);
                Assert.AreEqual(5, env.CountOf(RehabObjectType.Coin));
                Assert.AreEqual(5, env.CountOf(RehabObjectType.Virus));
                Assert.AreEqual(5, env.CountOf(RehabObjectType.Chair));
                Assert.IsEmpty(env.Validate());
                AssertRules(env, start, spacing, 6, 6);
            }
        }

        [Test]
        public void SmallRoom_LeavesOutChairsFirst()
        {
            StartPlace start = Middle(3, 3);
            for (int seed = 0; seed < Rounds; seed++)
            {
                EnvironmentData env = Generate(Room(3, 3), Ask(5, 5, 5), start, seed);
                Assert.Less(env.objects.Count, 15);
                Assert.AreEqual(5, env.CountOf(RehabObjectType.Coin));
                Assert.GreaterOrEqual(env.CountOf(RehabObjectType.Virus), env.CountOf(RehabObjectType.Chair));
                AssertRules(env, start, 0.6f, 3, 3);
            }
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        [TestCase(-0.6f, -0.8f)]
        public void Side_IsMeasuredFromWhereThePatientFaces(float facingX, float facingZ)
        {
            StartPlace start = Middle(6, 6, facingX, facingZ);
            foreach (PlaySide side in new[] { PlaySide.Left, PlaySide.Right })
            {
                for (int seed = 0; seed < Rounds; seed++)
                {
                    EnvironmentData env = Generate(Room(6, 6), Ask(3, 3, 2, Difficulty.Easy, side), start, seed);
                    Assert.AreEqual(8, env.objects.Count);
                    foreach (EnvironmentObject o in env.objects)
                    {
                        // Unity's own way to find what is on the right: up x forward.
                        Vector3 right = Vector3.Cross(Vector3.up, new Vector3(facingX, 0, facingZ));
                        float distance = Vector3.Dot(o.position - start.Head, right) * (side == PlaySide.Right ? 1 : -1);
                        Assert.GreaterOrEqual(distance, Footprint(o.type, o.size) - Tiny, o.id);
                    }
                }
            }
        }

        [Test]
        public void Coins_GetTheSizesAndOrderOfTheDifficulty()
        {
            EnvironmentData easy = Generate(Room(6, 6), Ask(5, 0, 0), Middle(6, 6), 1);
            Assert.IsTrue(easy.objects.TrueForAll(o => o.size == ObjectSize.Medium && o.collectionOrder == 0));

            EnvironmentData hard = Generate(Room(6, 6), Ask(5, 0, 0, Difficulty.Hard), Middle(6, 6), 1);
            Assert.AreEqual(2, hard.objects.FindAll(o => o.size == ObjectSize.Big && o.collectionOrder == 1).Count);
            Assert.AreEqual(2, hard.objects.FindAll(o => o.size == ObjectSize.Medium && o.collectionOrder == 2).Count);
            Assert.AreEqual(1, hard.objects.FindAll(o => o.size == ObjectSize.Small && o.collectionOrder == 3).Count);
        }

        [TestCase(Difficulty.Medium, 5, 0, 3, 2)]
        [TestCase(Difficulty.Medium, 4, 0, 2, 2)]
        [TestCase(Difficulty.Hard, 5, 1, 2, 2)]
        [TestCase(Difficulty.Hard, 1, 0, 1, 0)]
        [TestCase(Difficulty.Hard, 10, 3, 4, 3)]
        [TestCase(Difficulty.Easy, 7, 0, 7, 0)]
        public void Coins_AreSplitEvenly(Difficulty difficulty, int count, int small, int regular, int big)
        {
            Dictionary<ObjectSize, int> split = AutoGenerator.SplitCoins(count, DifficultyRules.For(difficulty).CoinSizes);
            Assert.AreEqual(small, Get(split, ObjectSize.Small));
            Assert.AreEqual(regular, Get(split, ObjectSize.Medium));
            Assert.AreEqual(big, Get(split, ObjectSize.Big));
        }

        [Test]
        public void NoSpaceAtAll_GivesAnEmptyRoomInsteadOfAnError()
        {
            Assert.IsEmpty(Generate(Room(1, 1), Ask(3, 3, 3), Middle(1, 1), 1).objects);
        }

        private static int Get(Dictionary<ObjectSize, int> split, ObjectSize size) => split.TryGetValue(size, out int n) ? n : 0;

        private static void AssertRules(EnvironmentData env, StartPlace start, float spacing, float width, float length)
        {
            for (int i = 0; i < env.objects.Count; i++)
            {
                EnvironmentObject o = env.objects[i];
                float radius = Footprint(o.type, o.size);
                Vector3 p = o.position;

                if (o.type == RehabObjectType.Chair) Assert.AreEqual(0f, p.y);
                else Assert.That(p.y, Is.InRange(0.9f - Tiny, 1.3f + Tiny));

                float wall = Mathf.Min(Mathf.Min(p.x, width - p.x), Mathf.Min(p.z, length - p.z));
                Assert.GreaterOrEqual(wall, radius + 0.05f - Tiny, o.id + " is too close to a wall");
                Assert.GreaterOrEqual(Flat(p - start.Head) - radius - 0.2f, 0.4f - Tiny, o.id + " starts too close to the patient");

                for (int j = 0; j < i; j++)
                {
                    EnvironmentObject other = env.objects[j];
                    float smallest = Mathf.Max(spacing, radius + Footprint(other.type, other.size) + 0.2f);
                    Assert.GreaterOrEqual(Flat(p - other.position), smallest - Tiny, o.id + " is too close to " + other.id);
                }
            }
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
