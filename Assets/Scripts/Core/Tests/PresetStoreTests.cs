using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Soroka.Core.Tests
{
    public class PresetStoreTests
    {
        private string folder;
        private DateTime now;
        private PresetStore store;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "SorokaPresetTests_" + Guid.NewGuid().ToString("N"));
            now = new DateTime(2026, 12, 23, 14, 40, 5);
            store = new PresetStore(folder, () => now);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        private SavedLayout Save(string roomId = "room-a")
        {
            EnvironmentData env = Build.OneOfEach();
            env.roomId = roomId;
            Assert.IsTrue(store.TrySaveNew(env, CoinOrder.Any, out SavedLayout saved));
            now = now.AddMinutes(1);
            return saved;
        }

        [Test]
        public void NoFolderYet_IsAnEmptyList()
        {
            Assert.IsEmpty(store.LoadAll(out int unreadable));
            Assert.AreEqual(0, unreadable);
        }

        [Test]
        public void SavedLayout_ComesBackTheSame()
        {
            var env = new EnvironmentData { roomId = "room-a" };
            var turn = new Quaternion(0f, 0.6f, 0f, 0.8f);
            env.Add(RehabObjectType.Coin, ObjectSize.Big, 2, new Vector3(1.25f, 1.1f, -0.5f), turn);
            env.Add(RehabObjectType.Chair, ObjectSize.None, 0, new Vector3(-1f, 0f, 2f), Quaternion.identity);
            Assert.IsTrue(store.TrySaveNew(env, CoinOrder.BiggerFirst.MoveUp(1), out _));

            SavedLayout loaded = store.LoadAll(out _)[0];
            Assert.AreEqual("Layout 1, 23 Dec 14:40", loaded.Title);
            Assert.AreEqual("Layout 1 2026-12-23 14:40:05", loaded.LogName);
            Assert.AreEqual("medium>big>small", loaded.Order.ToLogText());
            Assert.AreEqual("room-a", loaded.environment.roomId);
            Assert.AreEqual(2, loaded.environment.objects.Count);
            EnvironmentObject coin = loaded.environment.objects[0];
            Assert.AreEqual(ObjectSize.Big, coin.size);
            Assert.AreEqual(new Vector3(1.25f, 1.1f, -0.5f), coin.position);
            Assert.AreEqual(0.6f, coin.rotation.y, 1e-6f);
            Assert.AreEqual(0.8f, coin.rotation.w, 1e-6f);
        }

        [Test]
        public void ChangingObjectsAfterSaving_DoesNotChangeTheSavedLayout()
        {
            EnvironmentData env = Build.OneOfEach();
            store.TrySaveNew(env, CoinOrder.Any, out SavedLayout saved);
            env.objects.Clear();
            Assert.AreEqual(4, saved.environment.objects.Count);
        }

        [Test]
        public void Numbers_GoUp_AndReplaceKeepsTheNumber()
        {
            SavedLayout first = Save();
            SavedLayout second = Save();
            Assert.AreEqual(2, second.number);

            EnvironmentData changed = Build.OneOfEach();
            changed.Put(RehabObjectType.Coin, ObjectSize.Small);
            Assert.IsTrue(store.TryReplace(first, changed, CoinOrder.BiggerFirst, out SavedLayout replaced));
            Assert.AreEqual(1, replaced.number);

            List<SavedLayout> all = store.LoadAll(out _);
            Assert.AreEqual(2, all.Count);
            Assert.AreEqual(5, all.Find(l => l.number == 1).environment.objects.Count);
            Assert.AreEqual(4, all.Find(l => l.number == 2).environment.objects.Count);
        }

        [Test]
        public void ReplaceInTheSameSecond_KeepsOnlyTheNewOne()
        {
            store.TrySaveNew(Build.OneOfEach(), CoinOrder.Any, out SavedLayout first);
            EnvironmentData changed = Build.OneOfEach();
            changed.Put(RehabObjectType.Virus);
            Assert.IsTrue(store.TryReplace(first, changed, CoinOrder.Any, out _));
            List<SavedLayout> all = store.LoadAll(out _);
            Assert.AreEqual(1, all.Count);
            Assert.AreEqual(5, all[0].environment.objects.Count);
        }

        [Test]
        public void TypedName_IsShownAndLogged_AndReplaceKeepsIt()
        {
            Assert.AreEqual("Layout 1", store.NextAutomaticName());
            Assert.IsTrue(store.TrySaveNew(Build.OneOfEach(), CoinOrder.Any, out SavedLayout saved, "Left side"));
            Assert.AreEqual("Left side, 23 Dec 14:40", saved.Title);
            Assert.AreEqual("Layout_1_Left_side_2026-12-23_14-40-05.json", Path.GetFileName(saved.file));
            Assert.AreEqual("Left side 2026-12-23 14:40:05", saved.LogName);
            Assert.AreEqual("Layout 2", store.NextAutomaticName());

            Assert.IsTrue(store.TryReplace(saved, Build.OneOfEach(), CoinOrder.Any, out _));
            Assert.AreEqual("Left side", store.LoadAll(out _)[0].Name);
        }

        [Test]
        public void Rename_ChangesOnlyTheName()
        {
            store.TrySaveNew(Build.OneOfEach(), CoinOrder.BiggerFirst, out SavedLayout saved);
            now = now.AddDays(1);
            Assert.IsTrue(store.TryRename(saved, "Easy", out _));

            List<SavedLayout> all = store.LoadAll(out _);
            Assert.AreEqual(1, all.Count);
            Assert.AreEqual("Easy, 23 Dec 14:40", all[0].Title);
            Assert.AreEqual("Layout_1_Easy_2026-12-23_14-40-05.json", Path.GetFileName(all[0].file));
            Assert.AreEqual(1, all[0].number);
            Assert.AreEqual(saved.Order.ToLogText(), all[0].Order.ToLogText());
            Assert.AreEqual(4, all[0].environment.objects.Count);
        }

        [Test]
        public void FilesFromBeforeNames_GetTheAutomaticName()
        {
            SavedLayout saved = Save();
            string json = File.ReadAllText(saved.file);
            string older = System.Text.RegularExpressions.Regex.Replace(json, "\\s*\"customName\": \"\",", "");
            Assert.AreNotEqual(json, older);
            File.WriteAllText(saved.file, older);
            Assert.AreEqual("Layout 1", store.LoadAll(out int unreadable)[0].Name);
            Assert.AreEqual(0, unreadable);
        }

        [Test]
        public void Delete_RemovesOnlyThatLayout()
        {
            SavedLayout first = Save();
            Save();
            Assert.IsTrue(store.TryDelete(first));
            CollectionAssert.AreEqual(new[] { 2 }, store.LoadAll(out _).ConvertAll(l => l.number));
        }

        [Test]
        public void DamagedFiles_AreSkippedAndCounted()
        {
            Save();
            File.WriteAllText(Path.Combine(folder, "broken.json"), "{ \"number\": 5, ");
            File.WriteAllText(Path.Combine(folder, "empty.json"), "{}");
            File.WriteAllText(Path.Combine(folder, "unfinished.json.tmp"), "{");
            Assert.AreEqual(1, store.LoadAll(out int unreadable).Count);
            Assert.AreEqual(2, unreadable);
        }

        [Test]
        public void ALayoutWithoutCoins_IsNotSaved()
        {
            var env = new EnvironmentData();
            env.Put(RehabObjectType.Virus);
            using (var errors = new ExpectedErrors())
            {
                Assert.IsFalse(store.TrySaveNew(env, CoinOrder.Any, out SavedLayout saved));
                Assert.IsNull(saved);
                errors.AssertCaught(1, "no coins");
            }
            Assert.IsEmpty(store.LoadAll(out _));
        }

        [Test]
        public void Contents_LeavesOutKindsThatAreNotThere()
        {
            var env = new EnvironmentData();
            env.Put(RehabObjectType.Coin, ObjectSize.Big);
            env.Put(RehabObjectType.Coin, ObjectSize.Small);
            env.Put(RehabObjectType.Virus);
            Assert.AreEqual("2 coins, 1 virus", EventDescriptions.Contents(env));
        }

        [Test]
        public void Sort_PutsThisRoomFirst_AndTheNewestOnTop()
        {
            Save("room-a");
            Save("room-b");
            Save("room-a");
            Save("room-b");
            List<SavedLayout> all = store.LoadAll(out _);
            SavedLayout.SortForRoom(all, "room-a");
            CollectionAssert.AreEqual(new[] { 3, 1, 4, 2 }, all.ConvertAll(l => l.number));
        }
    }
}
