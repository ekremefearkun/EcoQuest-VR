using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Denizinyeri.Recycling.Tests
{
    /// <summary>
    /// Bolum tasarimi kuralini korur: sahnede kac kutu varsa yalnizca o
    /// kategorilerden atik dogar. Ilk bolume uc kutu konunca dorduncu bir
    /// kategoriden atik dogarsa oyuncu onu hicbir yere atamaz.
    /// </summary>
    public sealed class WasteSpawnerTests
    {
        private readonly List<GameObject> created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject item in created)
            {
                if (item != null)
                    Object.DestroyImmediate(item);
            }

            created.Clear();
        }

        [Test]
        public void Respawn_OnlyProducesCategoriesThatHaveBins()
        {
            WasteCatalog catalog = CreateCatalogWithEveryCategory();
            CreateBin(WasteCategory.Paper);
            CreateBin(WasteCategory.Plastic);
            CreateBin(WasteCategory.Glass);
            CreateSpawnPoints(9);

            WasteSpawner spawner = CreateSpawner(catalog);
            spawner.Respawn();

            var allowed = new HashSet<WasteCategory>
            {
                WasteCategory.Paper, WasteCategory.Plastic, WasteCategory.Glass
            };

            Assert.That(spawner.Spawned.Count, Is.EqualTo(9), "Her spawn noktasına bir atık doğmalı.");
            foreach (GameObject item in spawner.Spawned)
            {
                WasteItem waste = item.GetComponent<WasteItem>();
                Assert.That(waste, Is.Not.Null, "Doğan nesnede WasteItem yok.");
                Assert.That(allowed, Does.Contain(waste.Category),
                    $"{waste.Category} kutusu yok ama bu kategoriden atık doğdu.");
            }
        }

        [Test]
        public void Respawn_HonoursPerPointCategoryFilter()
        {
            WasteCatalog catalog = CreateCatalogWithEveryCategory();
            CreateBin(WasteCategory.Paper);
            CreateBin(WasteCategory.Glass);

            GameObject pointObject = CreateSpawnPoints(1)[0];
            var point = pointObject.GetComponent<WasteSpawnPoint>();
            SetPrivate(point, "allowAnyCategory", false);
            SetPrivateList(point, "allowedCategories", new List<WasteCategory> { WasteCategory.Glass });

            WasteSpawner spawner = CreateSpawner(catalog);
            spawner.Respawn();

            Assert.That(spawner.Spawned.Count, Is.EqualTo(1));
            Assert.That(spawner.Spawned[0].GetComponent<WasteItem>().Category, Is.EqualTo(WasteCategory.Glass));
        }

        [Test]
        public void Respawn_ClearsPreviousRoundBeforeSpawningAgain()
        {
            WasteCatalog catalog = CreateCatalogWithEveryCategory();
            CreateBin(WasteCategory.Metal);
            CreateSpawnPoints(4);

            WasteSpawner spawner = CreateSpawner(catalog);
            spawner.Respawn();
            spawner.Respawn();

            Assert.That(spawner.Spawned.Count, Is.EqualTo(4), "İkinci tur öncekilerin üstüne eklememeli.");
        }

        // ==================================================================

        private WasteCatalog CreateCatalogWithEveryCategory()
        {
            var catalog = ScriptableObject.CreateInstance<WasteCatalog>();
            foreach (WasteCategory category in WasteCategoryExtensions.DisplayOrder)
            {
                var source = new GameObject($"Model_{category}");
                source.AddComponent<BoxCollider>();
                created.Add(source);

                catalog.TryAddEntry(source, category, category.ToTurkishName() + " test", 0.1f);
            }

            return catalog;
        }

        private void CreateBin(WasteCategory category)
        {
            var binObject = new GameObject($"Kutu_{category}");
            binObject.AddComponent<BoxCollider>().isTrigger = true;
            binObject.AddComponent<RecycleBin>().SetCategory(category);
            created.Add(binObject);
        }

        private List<GameObject> CreateSpawnPoints(int count)
        {
            var points = new List<GameObject>();
            for (int i = 0; i < count; i++)
            {
                var pointObject = new GameObject($"CopSpawn_{i:00}");
                pointObject.transform.position = new Vector3(i, 0f, 0f);
                pointObject.AddComponent<WasteSpawnPoint>();
                created.Add(pointObject);
                points.Add(pointObject);
            }

            return points;
        }

        private WasteSpawner CreateSpawner(WasteCatalog catalog)
        {
            var spawnerObject = new GameObject("WasteSpawner");
            created.Add(spawnerObject);

            WasteSpawner spawner = spawnerObject.AddComponent<WasteSpawner>();
            SetPrivate(spawner, "catalog", catalog);
            SetPrivate(spawner, "randomSeed", 12345);
            return spawner;
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            target.GetType()
                .GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        private static void SetPrivateList(object target, string fieldName, List<WasteCategory> value)
        {
            SetPrivate(target, fieldName, value);
        }
    }
}
