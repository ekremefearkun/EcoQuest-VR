using System.Collections.Generic;
using Denizinyeri.Menu;
using NUnit.Framework;
using UnityEngine;

namespace Denizinyeri.Menu.Tests
{
    public sealed class MenuProgressTests
    {
        private LevelCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            MenuSettings.Store = new MemoryMenuStore();
            catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.SetEntries(new List<LevelEntry>
            {
                new("a", "Bir", string.Empty, "SceneA", Color.white, 0, true),
                new("b", "İki", string.Empty, "SceneB", Color.white, 3, true)
            });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(catalog);
            MenuSettings.Store = new MemoryMenuStore();
        }

        [Test]
        public void Record_KeepsTheBestScoreAndStars()
        {
            MenuProgress.Record("a", 900, 3);
            MenuProgress.Record("a", 400, 1);

            LevelRecord record = MenuProgress.GetRecord("a");
            Assert.AreEqual(900, record.BestScore);
            Assert.AreEqual(3, record.BestStars);
        }

        [Test]
        public void Record_CountsEveryPlay()
        {
            MenuProgress.Record("a", 100, 1);
            MenuProgress.Record("a", 100, 1);
            MenuProgress.Record("a", 100, 1);

            Assert.AreEqual(3, MenuProgress.GetRecord("a").PlayCount);
        }

        [Test]
        public void UnplayedLevel_HasNoResult()
        {
            Assert.IsFalse(MenuProgress.GetRecord("b").HasResult);
        }

        [Test]
        public void TotalStars_SumsEveryLevel()
        {
            MenuProgress.Record("a", 500, 3);
            MenuProgress.Record("b", 500, 2);

            Assert.AreEqual(5, MenuProgress.TotalStars(catalog));
        }

        [Test]
        public void ResetAll_ClearsRecordsAndLastPlayed()
        {
            MenuProgress.Record("a", 500, 3);
            MenuProgress.SetLastPlayed("a");

            MenuProgress.ResetAll(catalog);

            Assert.AreEqual(0, MenuProgress.TotalStars(catalog));
            Assert.IsFalse(MenuProgress.GetRecord("a").HasResult);
            Assert.IsTrue(string.IsNullOrEmpty(MenuProgress.LastPlayedLevelId));
        }

        [Test]
        public void LastPlayed_SurvivesBetweenReads()
        {
            MenuProgress.SetLastPlayed("b");
            Assert.AreEqual("b", MenuProgress.LastPlayedLevelId);
        }
    }
}
