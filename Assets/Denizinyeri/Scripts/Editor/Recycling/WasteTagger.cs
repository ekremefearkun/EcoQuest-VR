using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Recycling.Editor
{
    /// <summary>
    /// Herhangi bir modeli tek adimda atiga cevirir: collider duzeltir, Rigidbody
    /// ve XRGrabInteractable ayarlar, WasteItem ekleyip kategorisini yazar.
    ///
    /// Kullanim:
    ///   - Sahnede veya Project'te nesneleri sec, sag tik > Denizinyeri > Atik Yap > <kategori>
    ///   - Ya da Tools > Denizinyeri > Atik > Etiketleme Penceresi
    ///
    /// Unity tag'i kullanilmaz: tag bir string oldugu icin yazim hatasi sessizce
    /// oyunu bozar. Kategori WasteItem uzerinde enum olarak durur, derleyici korur.
    /// </summary>
    public static class WasteTagger
    {
        /// <summary>Kategoriye gore makul varsayilan kutle (kg).</summary>
        public static float DefaultMass(WasteCategory category) => WasteSetup.DefaultMass(category);

        /// <summary>Nesne adindan okunabilir bir gorunen ad turetir.</summary>
        public static string SuggestDisplayName(GameObject target, WasteCategory category)
            => WasteSetup.SuggestDisplayName(target, category);

        /// <summary>
        /// Bir nesneyi atiga cevirir. Sahne nesnesi de prefab icerigi de olabilir.
        /// Kurulumun kendisi <see cref="WasteSetup"/> icinde; spawner ile ayni kod.
        /// </summary>
        public static void Apply(GameObject target, WasteCategory category, string displayName, float mass)
        {
            if (target == null)
                return;

            WasteSetup.Apply(target, category, displayName, mass);
            EditorUtility.SetDirty(target);
        }

        // ==================================================================
        // Secime uygulama
        // ==================================================================

        /// <summary>Secili her nesneye uygular; prefab varliklarini acip kaydeder.</summary>
        public static int ApplyToSelection(WasteCategory category, float mass, string displayNameOverride = null)
        {
            int applied = 0;

            foreach (Object selected in Selection.objects)
            {
                if (selected is not GameObject go)
                    continue;

                string assetPath = AssetDatabase.GetAssetPath(go);
                bool isPrefabAsset = !string.IsNullOrEmpty(assetPath) && assetPath.EndsWith(".prefab");

                if (isPrefabAsset)
                {
                    GameObject contents = PrefabUtility.LoadPrefabContents(assetPath);
                    Apply(contents, category, displayNameOverride, mass);
                    PrefabUtility.SaveAsPrefabAsset(contents, assetPath);
                    PrefabUtility.UnloadPrefabContents(contents);
                }
                else
                {
                    Undo.RegisterFullObjectHierarchyUndo(go, "Atık etiketle");
                    Apply(go, category, displayNameOverride, mass);
                }

                applied++;
            }

            if (applied > 0)
                AssetDatabase.SaveAssets();

            return applied;
        }

        // ==================================================================
        // Menuler
        // ==================================================================

        [MenuItem("GameObject/Denizinyeri/Atık Yap/Organik", false, 20)]
        static void TagOrganic() => TagFromMenu(WasteCategory.Organic);

        [MenuItem("GameObject/Denizinyeri/Atık Yap/Plastik", false, 21)]
        static void TagPlastic() => TagFromMenu(WasteCategory.Plastic);

        [MenuItem("GameObject/Denizinyeri/Atık Yap/Cam", false, 22)]
        static void TagGlass() => TagFromMenu(WasteCategory.Glass);

        [MenuItem("GameObject/Denizinyeri/Atık Yap/Metal", false, 23)]
        static void TagMetal() => TagFromMenu(WasteCategory.Metal);

        [MenuItem("GameObject/Denizinyeri/Atık Yap/Kâğıt", false, 24)]
        static void TagPaper() => TagFromMenu(WasteCategory.Paper);

        [MenuItem("GameObject/Denizinyeri/Atık Yap/Evsel", false, 25)]
        static void TagHousehold() => TagFromMenu(WasteCategory.Household);

        static void TagFromMenu(WasteCategory category)
        {
            int count = ApplyToSelection(category, DefaultMass(category));
            Debug.Log($"[Denizinyeri] {count} nesne {category.ToTurkishName()} atığı olarak etiketlendi.");
        }

        [MenuItem("Tools/Denizinyeri/Atık/Sahne Raporu", false, 40)]
        static void SceneReport()
        {
            var items = Object.FindObjectsByType<WasteItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var bins = Object.FindObjectsByType<RecycleBin>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            var itemCounts = new Dictionary<WasteCategory, int>();
            foreach (WasteItem item in items)
                itemCounts[item.Category] = itemCounts.GetValueOrDefault(item.Category) + 1;

            var binCounts = new Dictionary<WasteCategory, int>();
            foreach (RecycleBin bin in bins)
                binCounts[bin.AcceptedCategory] = binCounts.GetValueOrDefault(bin.AcceptedCategory) + 1;

            var sb = new StringBuilder();
            sb.AppendLine($"[Denizinyeri] Atık raporu — {items.Length} atık, {bins.Length} kutu");
            foreach (WasteCategory category in WasteCategoryExtensions.DisplayOrder)
            {
                int itemCount = itemCounts.GetValueOrDefault(category);
                int binCount = binCounts.GetValueOrDefault(category);
                string warning = binCount == 0 && itemCount > 0
                    ? "   ← bu kategoriyi kabul eden kutu YOK, atık asla atılamaz"
                    : binCount > 0 && itemCount == 0
                        ? "   ← kutu var ama bu kategoride atık yok"
                        : string.Empty;

                sb.AppendLine($"   {category.ToTurkishName(),-8} atık: {itemCount,2}   kutu: {binCount}{warning}");
            }

            Debug.Log(sb.ToString());
        }

    }
}
