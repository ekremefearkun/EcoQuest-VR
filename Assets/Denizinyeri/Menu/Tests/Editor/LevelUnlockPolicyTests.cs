using System.Collections.Generic;
using Denizinyeri.Menu;
using NUnit.Framework;
using UnityEngine;

namespace Denizinyeri.Menu.Tests
{
    public sealed class LevelUnlockPolicyTests
    {
        private static LevelEntry Entry(string id, int requiredStars, bool playable) =>
            new(id, id, string.Empty, "Scene_" + id, Color.white, requiredStars, playable);

        [Test]
        public void LevelWithoutRequirement_IsAlwaysOpen()
        {
            Assert.IsTrue(LevelUnlockPolicy.IsUnlocked(Entry("a", 0, true), 0));
        }

        [Test]
        public void LevelStaysLockedUntilStarsAreEarned()
        {
            LevelEntry entry = Entry("b", 3, true);

            Assert.IsFalse(LevelUnlockPolicy.IsUnlocked(entry, 2));
            Assert.IsTrue(LevelUnlockPolicy.IsUnlocked(entry, 3));
        }

        [Test]
        public void UnfinishedLevelIsNeverUnlocked()
        {
            Assert.IsFalse(LevelUnlockPolicy.IsUnlocked(Entry("c", 0, false), 99));
        }

        [Test]
        public void LockReason_TellsHowManyStarsAreMissing()
        {
            Assert.AreEqual("2 yıldız daha gerekli", LevelUnlockPolicy.LockReason(Entry("d", 5, true), 3));
            Assert.AreEqual("Yakında", LevelUnlockPolicy.LockReason(Entry("e", 0, false), 0));
            Assert.AreEqual(string.Empty, LevelUnlockPolicy.LockReason(Entry("f", 1, true), 4));
        }

        [Test]
        public void FirstPlayable_SkipsLockedLevels()
        {
            var catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.SetEntries(new List<LevelEntry>
            {
                Entry("locked", 10, true),
                Entry("open", 0, true)
            });

            Assert.AreEqual("open", catalog.FirstPlayable(0).Id);
            Object.DestroyImmediate(catalog);
        }
    }
}
