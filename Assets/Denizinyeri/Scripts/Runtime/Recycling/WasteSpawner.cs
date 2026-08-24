using System.Collections.Generic;
using UnityEngine;

namespace Denizinyeri.Recycling
{
    /// <summary>
    /// Tur basinda haritadaki <see cref="WasteSpawnPoint"/> noktalarina atik listesinden
    /// rastgele atik dogurur.
    ///
    /// Level tasarimi buradan cikar: sahneye kac kutu koyarsan o kategoriler dogar.
    /// Ilk bolume uc kutu koyarsan yalnizca o uc turden atik gelir; alti kutulu
    /// bolumde altisi da gelir. Ayrica tek tek noktalara "sadece kagit" gibi
    /// kisitlama koyabilirsin.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WasteSpawner : MonoBehaviour
    {
        [Header("Kaynaklar")]
        [SerializeField, Tooltip("Dogabilecek atiklarin listesi.")]
        private WasteCatalog catalog;

        [SerializeField, Tooltip("Dogan atiklarin altina konacagi obje. Bos ise spawner'in kendisi.")]
        private Transform spawnParent;

        [Header("Tur")]
        [SerializeField, Min(0), Tooltip("Kac atik dogsun. 0 = her spawn noktasina bir tane.")]
        private int spawnCount;

        [SerializeField, Tooltip("Yalnizca sahnede kutusu olan kategorilerden atik dogsun. Bolumdeki kutu sayisini degistirmen yeterli olur.")]
        private bool onlyCategoriesWithBins = true;

        [SerializeField, Tooltip("Kutusu olan her kategoriden en az bir atik dogmasi garanti edilsin.")]
        private bool guaranteeEachCategory = true;

        [SerializeField, Tooltip("0 = her turda farkli dizilis. Sabit bir sayi verirsen dizilis hep ayni olur (test icin).")]
        private int randomSeed;

        private readonly List<GameObject> spawned = new();
        private readonly HashSet<WasteCategory> allowedCategories = new();
        private readonly HashSet<WasteCategory> pointCategories = new();

        public IReadOnlyList<GameObject> Spawned => spawned;
        public bool HasCatalog => catalog != null && catalog.Entries.Count > 0;

        /// <summary>Onceki turdan kalan atiklari siler ve yenilerini dogurur.</summary>
        public void Respawn()
        {
            Clear();

            if (!HasCatalog)
            {
                Debug.LogWarning("[Denizinyeri] Atık listesi atanmamış veya boş; hiç atık doğmadı.", this);
                return;
            }

            List<WasteSpawnPoint> points = CollectActivePoints();
            if (points.Count == 0)
            {
                Debug.LogWarning("[Denizinyeri] Sahnede aktif çöp spawn noktası yok.", this);
                return;
            }

            ResolveAllowedCategories();
            if (allowedCategories.Count == 0)
            {
                Debug.LogWarning("[Denizinyeri] Hiçbir kategori doğamıyor: kutu yok ya da atık listesi kutulardaki kategorileri içermiyor.", this);
                return;
            }

            var random = new System.Random(randomSeed != 0 ? randomSeed : System.Environment.TickCount);
            Shuffle(points, random);

            int target = spawnCount > 0 ? Mathf.Min(spawnCount, points.Count) : points.Count;
            var pending = BuildPendingCategories(target, random);

            int used = 0;
            foreach (WasteSpawnPoint point in points)
            {
                if (used >= target)
                    break;

                point.FilterCategories(allowedCategories, pointCategories);
                if (pointCategories.Count == 0)
                    continue;

                WasteCategory category = TakeCategory(pending, pointCategories, random);
                List<WasteCatalog.Entry> candidates = catalog.GetEntries(new[] { category });
                WasteCatalog.Entry entry = catalog.PickRandom(candidates, random);
                if (entry == null)
                    continue;

                SpawnAt(point, entry, random);
                used++;
            }

            if (used < target)
            {
                Debug.LogWarning(
                    $"[Denizinyeri] {target} atık istendi ama {used} tanesi doğdu. " +
                    "Spawn noktalarındaki kategori kısıtları listeyle örtüşmüyor olabilir.",
                    this);
            }
        }

        public void Clear()
        {
            foreach (GameObject item in spawned)
            {
                if (item == null)
                    continue;

                if (Application.isPlaying)
                    Destroy(item);
                else
                    DestroyImmediate(item);
            }

            spawned.Clear();
        }

        // ==================================================================

        private void SpawnAt(WasteSpawnPoint point, WasteCatalog.Entry entry, System.Random random)
        {
            point.GetSpawnPose(random, out Vector3 position, out Quaternion rotation);

            GameObject instance = Instantiate(entry.prefab, position, rotation,
                spawnParent != null ? spawnParent : transform);
            instance.name = $"Atik_{entry.category}_{spawned.Count + 1:00}";

            WasteItem item = WasteSetup.Apply(instance, entry.category, entry.ResolvedDisplayName, entry.mass);

            // Awake, konum verilmeden once calismis olabilir; dogum pozunu burada
            // sabitle, yoksa "R" ile tur sifirlaninca atiklar yanlis yere doner.
            item.CaptureSpawnPose();

            spawned.Add(instance);
        }

        private List<WasteSpawnPoint> CollectActivePoints()
        {
            var points = new List<WasteSpawnPoint>();
            foreach (WasteSpawnPoint point in FindObjectsByType<WasteSpawnPoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (point.IsActive)
                    points.Add(point);
            }

            return points;
        }

        private void ResolveAllowedCategories()
        {
            allowedCategories.Clear();
            HashSet<WasteCategory> inCatalog = catalog.GetAvailableCategories();

            if (!onlyCategoriesWithBins)
            {
                allowedCategories.UnionWith(inCatalog);
                return;
            }

            foreach (RecycleBin bin in FindObjectsByType<RecycleBin>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (inCatalog.Contains(bin.AcceptedCategory))
                    allowedCategories.Add(bin.AcceptedCategory);
            }
        }

        /// <summary>
        /// Dogacak kategorilerin sirasi. Garanti acikken her kategoriden bir tane
        /// basa konur, kalanlar rastgele doldurulur.
        /// </summary>
        private List<WasteCategory> BuildPendingCategories(int target, System.Random random)
        {
            var pending = new List<WasteCategory>();

            if (guaranteeEachCategory)
            {
                foreach (WasteCategory category in WasteCategoryExtensions.DisplayOrder)
                {
                    if (pending.Count < target && allowedCategories.Contains(category))
                        pending.Add(category);
                }
            }

            var pool = new List<WasteCategory>(allowedCategories);
            while (pending.Count < target && pool.Count > 0)
                pending.Add(pool[random.Next(pool.Count)]);

            Shuffle(pending, random);
            return pending;
        }

        /// <summary>
        /// Siradaki kategoriyi alir; bu spawn noktasi onu kabul etmiyorsa kabul
        /// ettigi ilk kategoriye duser, boylece kisitli noktalar turu bozmaz.
        /// </summary>
        private static WasteCategory TakeCategory(
            List<WasteCategory> pending,
            HashSet<WasteCategory> acceptedHere,
            System.Random random)
        {
            for (int i = 0; i < pending.Count; i++)
            {
                if (!acceptedHere.Contains(pending[i]))
                    continue;

                WasteCategory category = pending[i];
                pending.RemoveAt(i);
                return category;
            }

            var fallback = new List<WasteCategory>(acceptedHere);
            return fallback[random.Next(fallback.Count)];
        }

        private static void Shuffle<T>(IList<T> list, System.Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
