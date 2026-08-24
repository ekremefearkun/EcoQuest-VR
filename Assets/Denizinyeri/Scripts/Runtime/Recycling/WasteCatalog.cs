using System;
using System.Collections.Generic;
using UnityEngine;

namespace Denizinyeri.Recycling
{
    /// <summary>
    /// Oyunda spawn olabilecek atiklarin listesi. Bir varlik dosyasidir:
    /// Project'te sag tik > Create > Denizinyeri > Atik Listesi.
    ///
    /// Her satir bir model + kategori. Modelin uzerinde WasteItem olmasi
    /// gerekmez; spawn aninda eklenip bu satirdaki kategori yazilir. Yani
    /// pet sise modelini listeye surukleyip kategorisini "Plastik" secmek yeterli.
    /// </summary>
    [CreateAssetMenu(menuName = "Denizinyeri/Atık Listesi", fileName = "WasteCatalog")]
    public sealed class WasteCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Sahneye kopyalanacak model. Uzerinde WasteItem olmasi gerekmez.")]
            public GameObject prefab;

            [Tooltip("Bu atigin hangi kutuya gitmesi gerektigi.")]
            public WasteCategory category = WasteCategory.Plastic;

            [Tooltip("Yanlis kutuya atilinca ekranda gorunen ad. Bos ise model adindan turetilir.")]
            public string displayName;

            [Min(0.01f), Tooltip("Kilogram. Cam agir, kagit hafif hissettirir.")]
            public float mass = 0.15f;

            [Min(0), Tooltip("Cikma sansi. 0 = hic cikmaz, 2 = digerlerinin iki kati.")]
            public int weight = 1;

            public bool IsValid => prefab != null && weight > 0;

            public string ResolvedDisplayName =>
                string.IsNullOrWhiteSpace(displayName)
                    ? (prefab != null ? prefab.name : category.ToTurkishName() + " atığı")
                    : displayName;
        }

        [SerializeField] private List<Entry> entries = new();

        public IReadOnlyList<Entry> Entries => entries;

        /// <summary>Verilen kategorilerden herhangi birine uyan gecerli satirlar.</summary>
        public List<Entry> GetEntries(ICollection<WasteCategory> categories)
        {
            var result = new List<Entry>();
            foreach (Entry entry in entries)
            {
                if (!entry.IsValid)
                    continue;
                if (categories != null && categories.Count > 0 && !categories.Contains(entry.category))
                    continue;

                result.Add(entry);
            }

            return result;
        }

        /// <summary>
        /// Agirliga gore rastgele bir satir secer. Ayni kategoride iki model varsa
        /// weight'i buyuk olan daha sik cikar.
        /// </summary>
        public Entry PickRandom(List<Entry> candidates, System.Random random)
        {
            if (candidates == null || candidates.Count == 0)
                return null;

            int totalWeight = 0;
            foreach (Entry entry in candidates)
                totalWeight += entry.weight;

            if (totalWeight <= 0)
                return null;

            int roll = random.Next(totalWeight);
            foreach (Entry entry in candidates)
            {
                roll -= entry.weight;
                if (roll < 0)
                    return entry;
            }

            return candidates[^1];
        }

        /// <summary>Listede bulunan kategoriler — kutusu olmayan kategoriyi ayiklamak icin.</summary>
        public HashSet<WasteCategory> GetAvailableCategories()
        {
            var found = new HashSet<WasteCategory>();
            foreach (Entry entry in entries)
            {
                if (entry.IsValid)
                    found.Add(entry.category);
            }

            return found;
        }

#if UNITY_EDITOR
        /// <summary>Editor araclari icin: listeye satir ekler, ayni prefab varsa eklemez.</summary>
        public bool TryAddEntry(GameObject prefab, WasteCategory category, string displayName, float mass)
        {
            if (prefab == null)
                return false;

            foreach (Entry existing in entries)
            {
                if (existing.prefab == prefab)
                    return false;
            }

            entries.Add(new Entry
            {
                prefab = prefab,
                category = category,
                displayName = displayName,
                mass = mass,
                weight = 1
            });

            return true;
        }
#endif
    }
}
