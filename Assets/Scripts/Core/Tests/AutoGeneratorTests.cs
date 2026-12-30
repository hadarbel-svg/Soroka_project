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
            => new SessionConfig { coinCount = coins, virusCount = viruses, chairCount = chairs, difficulty = difficulty, side = side,
                coinOrder = DifficultyRules.For(difficulty).StartOrder };

        private static EnvironmentData Generate(RoomShape room, SessionConfig config, StartPlace start, int seed)
            => new AutoGenerator(room, Footprint, new System.Random(seed)).Generate(config, start, "room-a");

        private static StartPlace Middle(float width, float length, float facingX = 0, float facingZ = 1)
            => new StartPlace(new Vector3(width / 2, 1.6f, length / 2), new Vector3(facingX, 0, facingZ));

        [Test]
        public void LongCorridor_HoldsEverythingByTheRules([Values] Difficulty difficulty)
        {
            RoomShape room = Room(2, 20);
            StartPlace start = Middle(2, 20);
            for (int seed = 0; seed < Rounds; seed++)
            {
                EnvironmentData env = Generate(room, Ask(5, 5, 5, difficulty), start, seed);
                Assert.AreEqual(5, env.CountOf(RehabObjectType.Coin));
                Assert.AreEqual(5, env.CountOf(RehabObjectType.Virus));
                Assert.AreEqual(5, env.CountOf(RehabObjectType.Chair));
                Assert.IsEmpty(env.Validate());
                AssertRules(env, start, difficulty, 2, 20);
            }
        }

        [Test]
        public void StartChoices_FitInACorridorOf2By6Metres([Values] Difficulty difficulty)
        {
            SessionConfig config = new GameChoices { Difficulty = difficulty }.ToAutoConfig();
            for (int seed = 0; seed < Rounds; seed++)
            {
                EnvironmentData env = Generate(Room(2, 6), config, Middle(2, 6), seed);
                Assert.AreEqual(8, env.objects.Count);
                Assert.IsEmpty(EventDescriptions.DoesNotFit(config, env));
                AssertRules(env, Middle(2, 6), difficulty, 2, 6);
            }
        }

        [Test]
        public void ShortCorridor_LeavesOutChairsFirst([Values] Difficulty difficulty)
        {
            StartPlace start = Middle(2, 6);
            SessionConfig config = Ask(5, 5, 5, difficulty);
            for (int seed = 0; seed < Rounds; seed++)
            {
                EnvironmentData env = Generate(Room(2, 6), config, start, seed);
                Assert.Less(env.objects.Count, 15);
                Assert.AreEqual(5, env.CountOf(RehabObjectType.Coin));
                Assert.Greater(env.CountOf(RehabObjectType.Virus), env.CountOf(RehabObjectType.Chair));
                StringAssert.Contains("too small for everything", EventDescriptions.DoesNotFit(config, env));
                AssertRules(env, start, difficulty, 2, 6);
            }
        }

        [Test]
        public void NarrowRoom_StillGetsCoins()
        {
            // 80 cm wide: less than the clear way of Easy.
            for (int seed = 0; seed < Rounds; seed++)
            {
                EnvironmentData env = Generate(Room(0.8f, 5), Ask(2, 0, 0), Middle(0.8f, 5), seed);
                Assert.AreEqual(2, env.CountOf(RehabObjectType.Coin));
            }
        }

        [Test]
        public void Way_IsBlockedByAnObstacleAcrossTheCorridor()
        {
            var reach = new ReachMap(Room(2, 6), new Vector2(1, 1), 0.45f);
            var coin = new[] { new FloorCircle(new Vector2(1, 5), 0.185f) };
            Assert.IsTrue(reach.CanReachAll(coin, new FloorCircle[0]));
            Assert.IsTrue(reach.CanReachAll(coin, new[] { new FloorCircle(new Vector2(0.52f, 3), 0.452f) }));
            Assert.IsFalse(reach.CanReachAll(coin, new[] { new FloorCircle(new Vector2(0.8f, 3), 0.452f) }));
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

            SessionConfig changed = Ask(5, 0, 0, Difficulty.Medium);
            changed.coinOrder = changed.coinOrder.MoveUp(1);
            EnvironmentData medium = Generate(Room(6, 6), changed, Middle(6, 6), 1);
            Assert.AreEqual(3, medium.objects.FindAll(o => o.size == ObjectSize.Medium && o.collectionOrder == 1).Count);
            Assert.AreEqual(2, medium.objects.FindAll(o => o.size == ObjectSize.Big && o.collectionOrder == 2).Count);

            EnvironmentData hard = Generate(Room(6, 6), Ask(5, 0, 0, Difficulty.Hard), Middle(6, 6), 1);
            Assert.AreEqual(1, hard.objects.FindAll(o => o.size == ObjectSize.Big && o.collectionOrder == 1).Count);
            Assert.AreEqual(2, hard.objects.FindAll(o => o.size == ObjectSize.Medium && o.collectionOrder == 2).Count);
            Assert.AreEqual(2, hard.objects.FindAll(o => o.size == ObjectSize.Small && o.collectionOrder == 3).Count);
        }

        [TestCase(Difficulty.Medium, 5, 0, 3, 2)]
        [TestCase(Difficulty.Medium, 4, 0, 2, 2)]
        [TestCase(Difficulty.Medium, 1, 0, 1, 0)]
        [TestCase(Difficulty.Hard, 5, 2, 2, 1)]
        [TestCase(Difficulty.Hard, 1, 1, 0, 0)]
        [TestCase(Difficulty.Hard, 10, 4, 3, 3)]
        [TestCase(Difficulty.Easy, 7, 0, 7, 0)]
        public void Coins_AreSplitEvenly(Difficulty difficulty, int count, int small, int regular, int big)
        {
            Dictionary<ObjectSize, int> split = DifficultyRules.For(difficulty).SplitCoins(count);
            Assert.AreEqual(small, Get(split, ObjectSize.Small));
            Assert.AreEqual(regular, Get(split, ObjectSize.Medium));
            Assert.AreEqual(big, Get(split, ObjectSize.Big));
        }

        [Test]
        public void NoSpaceAtAll_GivesAnEmptyRoomInsteadOfAnError()
        {
            Assert.IsEmpty(Generate(Room(1, 1), Ask(3, 3, 3), Middle(1, 1), 1).objects);
        }

        [Test]
        public void SpaceForCoin_IsFoundExactlyWhenARoundGetsCoins([Values] Difficulty difficulty, [Values] PlaySide side)
        {
            foreach (float length in new[] { 1f, 1.5f, 2f, 3f, 6f })
            {
                SessionConfig config = Ask(4, 2, 2, difficulty, side);
                bool hasSpace = new AutoGenerator(Room(2, length), Footprint, new System.Random(1)).HasSpaceForCoin(config, Middle(2, length));
                bool hasCoins = Generate(Room(2, length), config, Middle(2, length), 2).CountOf(RehabObjectType.Coin) > 0;
                Assert.AreEqual(hasCoins, hasSpace, $"{length} m long");
            }
        }

        [Test]
        public void SpaceForCoin_DependsOnWhereThePatientLooks()
        {
            // The patient stands at the left wall, so only looking the other way leaves space on the left side.
            var generator = new AutoGenerator(Room(2, 6), Footprint, new System.Random(1));
            SessionConfig config = Ask(4, 2, 2, Difficulty.Easy, PlaySide.Left);
            var atWall = new Vector3(0.3f, 1.6f, 3);
            Assert.IsFalse(generator.HasSpaceForCoin(config, new StartPlace(atWall, new Vector3(0, 0, 1))));
            Assert.IsTrue(generator.HasSpaceForCoin(config, new StartPlace(atWall, new Vector3(0, 0, -1))));
        }

        private static int Get(Dictionary<ObjectSize, int> split, ObjectSize size) => split.TryGetValue(size, out int n) ? n : 0;

        private static void AssertRules(EnvironmentData env, StartPlace start, Difficulty difficulty, float width, float length)
        {
            DifficultyRules rules = DifficultyRules.For(difficulty);
            var coins = new List<FloorCircle>();
            var obstacles = new List<FloorCircle>();
            for (int i = 0; i < env.objects.Count; i++)
            {
                EnvironmentObject o = env.objects[i];
                float radius = Footprint(o.type, o.size);
                Vector3 p = o.position;

                if (o.type == RehabObjectType.Chair) Assert.AreEqual(0f, p.y);
                else Assert.That(p.y, Is.InRange(rules.LowestHeight - Tiny, rules.HighestHeight + Tiny));

                float wall = Mathf.Min(Mathf.Min(p.x, width - p.x), Mathf.Min(p.z, length - p.z));
                Assert.GreaterOrEqual(wall, radius + 0.05f - Tiny, o.id + " is too close to a wall");
                Assert.GreaterOrEqual(Flat(p - start.Head) - radius - 0.2f, 0.4f - Tiny, o.id + " starts too close to the patient");

                for (int j = 0; j < i; j++)
                {
                    EnvironmentObject other = env.objects[j];
                    float smallest = radius + Footprint(other.type, other.size) + rules.ObjectGap;
                    Assert.GreaterOrEqual(Flat(p - other.position), smallest - Tiny, o.id + " is too close to " + other.id);
                }
                (o.type == RehabObjectType.Coin ? coins : obstacles).Add(new FloorCircle(new Vector2(p.x, p.z), radius));
            }

            var reach = new ReachMap(Room(width, length), new Vector2(start.Head.x, start.Head.z), rules.ClearWay / 2);
            Assert.IsTrue(reach.CanReachAll(coins, obstacles), "A coin has no clear way");
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
