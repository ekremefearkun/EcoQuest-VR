using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Denizinyeri.Recycling.Tests
{
    /// <summary>
    /// Kategori tablosu tek gercek kaynak oldugu icin eksik satir sessizce degil,
    /// testte patlar. Yeni kategori ekleyen kisi burada uyarilir.
    /// </summary>
    public sealed class WasteCategoryTests
    {
        [Test]
        public void EveryCategory_HasNameColorAndBinPrefab()
        {
            foreach (WasteCategory category in Enum.GetValues(typeof(WasteCategory)))
            {
                WasteCategoryInfo info = category.GetInfo();

                Assert.That(info.TurkishName, Is.Not.Null.And.Not.Empty, $"{category} icin Turkce ad yok.");
                Assert.That(info.BinPrefabPath, Does.EndWith(".prefab"), $"{category} icin kutu prefab yolu gecersiz.");
                Assert.That(info.Color.a, Is.GreaterThan(0f), $"{category} rengi seffaf.");
            }
        }

        [Test]
        public void DisplayOrder_ContainsEveryCategoryExactlyOnce()
        {
            var seen = new HashSet<WasteCategory>();
            foreach (WasteCategory category in WasteCategoryExtensions.DisplayOrder)
                Assert.That(seen.Add(category), Is.True, $"{category} DisplayOrder icinde iki kez var.");

            Assert.That(seen.Count, Is.EqualTo(Enum.GetValues(typeof(WasteCategory)).Length),
                "DisplayOrder tum kategorileri kapsamiyor.");
        }

        [Test]
        public void BinPrefabPaths_AreUnique()
        {
            var paths = new HashSet<string>();
            foreach (WasteCategory category in Enum.GetValues(typeof(WasteCategory)))
                Assert.That(paths.Add(category.ToBinPrefabPath()), Is.True,
                    $"{category} baska bir kategoriyle ayni kutu prefabini paylasiyor.");
        }

        /// <summary>
        /// Enum degerleri sabit kalmali: sira degisirse sahnedeki serilestirilmis
        /// atiklar baska kategoriye kayar ve oyun sessizce yanlis calisir.
        /// </summary>
        [TestCase(WasteCategory.Paper, 0)]
        [TestCase(WasteCategory.Plastic, 1)]
        [TestCase(WasteCategory.Glass, 2)]
        [TestCase(WasteCategory.Metal, 3)]
        [TestCase(WasteCategory.Organic, 4)]
        [TestCase(WasteCategory.Household, 5)]
        public void EnumValues_StayStable(WasteCategory category, int expectedValue)
        {
            Assert.That((int)category, Is.EqualTo(expectedValue));
        }
    }
}
