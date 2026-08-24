using System;
using UnityEngine;

namespace Denizinyeri.Recycling
{
    /// <summary>
    /// Atik kategorileri. Sayilar acikca yazildi: sira degistirilirse sahnedeki ve
    /// prefablardaki serilestirilmis degerler baska kategoriye kayar. Yeni kategori
    /// eklerken sona, bir sonraki bos sayiyla ekle.
    /// </summary>
    public enum WasteCategory
    {
        Paper = 0,
        Plastic = 1,
        Glass = 2,
        Metal = 3,
        Organic = 4,
        Household = 5
    }

    /// <summary>
    /// Bir kategoriye ait tum sabitler: Turkce ad, renk ve kutu prefabinin yolu.
    /// Kategori bilgisi baska hicbir yerde tekrar edilmez; kutu, etiket, dunya UI'i
    /// ve editor araclari hep buradan okur.
    /// </summary>
    public readonly struct WasteCategoryInfo
    {
        public WasteCategoryInfo(WasteCategory category, string turkishName, Color color, string binPrefabPath)
        {
            Category = category;
            TurkishName = turkishName;
            Color = color;
            BinPrefabPath = binPrefabPath;
        }

        public WasteCategory Category { get; }
        public string TurkishName { get; }
        public Color Color { get; }
        public string BinPrefabPath { get; }
    }

    public static class WasteCategoryExtensions
    {
        /// <summary>
        /// Oyunda gosterilme sirasi: organik, plastik, cam, metal, kagit, evsel.
        /// Kutular ve etiketler bu sirayla dizilir; enum sirasindan bagimsizdir.
        /// </summary>
        public static readonly WasteCategory[] DisplayOrder =
        {
            WasteCategory.Organic,
            WasteCategory.Plastic,
            WasteCategory.Glass,
            WasteCategory.Metal,
            WasteCategory.Paper,
            WasteCategory.Household
        };

        private const string PrefabRoot = "Assets/Denizinyeri/Prefabs/";

        private static readonly WasteCategoryInfo[] Table =
        {
            new(WasteCategory.Paper, "Kâğıt", new Color(0.12f, 0.48f, 0.95f), PrefabRoot + "P_Kutu_Kagit.prefab"),
            new(WasteCategory.Plastic, "Plastik", new Color(0.98f, 0.72f, 0.08f), PrefabRoot + "P_Kutu_Plastik.prefab"),
            new(WasteCategory.Glass, "Cam", new Color(0.12f, 0.68f, 0.34f), PrefabRoot + "P_Kutu_Cam.prefab"),
            new(WasteCategory.Metal, "Metal", new Color(0.88f, 0.16f, 0.14f), PrefabRoot + "P_Kutu_Metal.prefab"),
            new(WasteCategory.Organic, "Organik", new Color(0.45f, 0.29f, 0.14f), PrefabRoot + "P_Kutu_Organik.prefab"),
            // Evsel gri, acik duvar onundeki dunya yazisinda okunabilsin diye
            // kutu govdesinden (M_KutuGri) belirgin sekilde koyu tutuldu.
            new(WasteCategory.Household, "Evsel", new Color(0.30f, 0.32f, 0.35f), PrefabRoot + "P_Kutu_Evsel.prefab")
        };

        public static WasteCategoryInfo GetInfo(this WasteCategory category)
        {
            foreach (WasteCategoryInfo info in Table)
            {
                if (info.Category == category)
                    return info;
            }

            throw new ArgumentOutOfRangeException(
                nameof(category),
                category,
                "Kategori WasteCategoryExtensions.Table icinde tanimli degil.");
        }

        public static string ToTurkishName(this WasteCategory category)
        {
            return category.GetInfo().TurkishName;
        }

        public static Color ToDisplayColor(this WasteCategory category)
        {
            return category.GetInfo().Color;
        }

        public static string ToBinPrefabPath(this WasteCategory category)
        {
            return category.GetInfo().BinPrefabPath;
        }
    }
}
