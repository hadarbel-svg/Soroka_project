using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class DataTests
    {
        [Test]
        public void Config_AcceptsEmptyPatientCode()
        {
            Assert.IsEmpty(new SessionConfig { participantId = "" }.Validate());
        }

        [Test]
        public void Config_RejectsNegativeCountsAndTimerWithoutLength()
        {
            var config = new SessionConfig { coinCount = -1, virusCount = -1, chairCount = -1, timerEnabled = true, timerSeconds = 0 };
            Assert.AreEqual(4, config.Validate().Count);
        }

        [Test]
        public void Config_PresetNeverHasTimer()
        {
            var config = new SessionConfig { mode = SessionMode.Preset, timerEnabled = true, timerSeconds = 30 };
            Assert.IsFalse(config.HasTimer);
        }

        [Test]
        public void Difficulty_CoinSizesFollowDecisions()
        {
            CollectionAssert.AreEqual(new[] { ObjectSize.Medium }, DifficultyRules.For(Difficulty.Easy).CoinSizes);
            CollectionAssert.AreEqual(new[] { ObjectSize.Medium, ObjectSize.Big }, DifficultyRules.For(Difficulty.Medium).CoinSizes);
            CollectionAssert.AreEqual(new[] { ObjectSize.Small, ObjectSize.Medium, ObjectSize.Big }, DifficultyRules.For(Difficulty.Hard).CoinSizes);
        }

        [Test]
        public void Difficulty_BiggerCoinsComeFirstExceptInEasy()
        {
            Assert.AreEqual(0, DifficultyRules.For(Difficulty.Easy).CollectionOrderFor(ObjectSize.Medium));

            DifficultyRules hard = DifficultyRules.For(Difficulty.Hard);
            Assert.Less(hard.CollectionOrderFor(ObjectSize.Big), hard.CollectionOrderFor(ObjectSize.Medium));
            Assert.Less(hard.CollectionOrderFor(ObjectSize.Medium), hard.CollectionOrderFor(ObjectSize.Small));
        }

        [Test]
        public void Environment_GivesEachObjectItsOwnId()
        {
            var env = new EnvironmentData();
            Assert.AreEqual("coin_1", env.Put(RehabObjectType.Coin, ObjectSize.Medium).id);
            Assert.AreEqual("coin_2", env.Put(RehabObjectType.Coin, ObjectSize.Medium).id);
            env.objects.RemoveAt(0);
            Assert.AreEqual("coin_1", env.Put(RehabObjectType.Coin, ObjectSize.Medium).id);
            Assert.IsEmpty(env.Validate());
        }

        [Test]
        public void Environment_SurvivesSaveAndLoad()
        {
            var env = new EnvironmentData { roomId = "room-a" };
            env.Add(RehabObjectType.Coin, ObjectSize.Big, 2, new Vector3(1.25f, 0.5f, -3f), new Quaternion(0f, 0.6f, 0f, 0.8f));

            Assert.IsTrue(EnvironmentData.TryFromJson(env.ToJson(), out EnvironmentData loaded, out string error), error);

            Assert.AreEqual("room-a", loaded.roomId);
            Assert.AreEqual(1, loaded.objects.Count);
            EnvironmentObject o = loaded.objects[0];
            Assert.AreEqual("coin_1", o.id);
            Assert.AreEqual(RehabObjectType.Coin, o.type);
            Assert.AreEqual(ObjectSize.Big, o.size);
            Assert.AreEqual(2, o.collectionOrder);
            Assert.AreEqual(1.25f, o.position.x, 1e-5f);
            Assert.AreEqual(-3f, o.position.z, 1e-5f);
            Assert.AreEqual(0.6f, o.rotation.y, 1e-5f);
        }

        [TestCase("")]
        [TestCase("this is not json")]
        [TestCase("{\"formatVersion\":99,\"objects\":[]}")]
        [TestCase("{\"formatVersion\":1,\"objects\":[{\"id\":\"a\",\"type\":0,\"size\":0}]}")]
        [TestCase("{\"formatVersion\":1,\"objects\":[{\"id\":\"a\",\"type\":77,\"size\":0}]}")]
        [TestCase("{\"formatVersion\":1,\"objects\":[{\"id\":\"a\",\"type\":1},{\"id\":\"a\",\"type\":1}]}")]
        public void Environment_BadFileGivesReadableError(string json)
        {
            Assert.IsFalse(EnvironmentData.TryFromJson(json, out EnvironmentData loaded, out string error));
            Assert.IsNull(loaded);
            Assert.IsNotEmpty(error);
        }
    }
}
