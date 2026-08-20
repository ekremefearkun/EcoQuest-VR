using UnityEngine;

namespace Denizinyeri.Recycling
{
    public enum WasteCategory
    {
        Paper,
        Plastic,
        Glass,
        Metal
    }

    public static class WasteCategoryExtensions
    {
        public static string ToTurkishName(this WasteCategory category)
        {
            return category switch
            {
                WasteCategory.Paper => "Kâğıt",
                WasteCategory.Plastic => "Plastik",
                WasteCategory.Glass => "Cam",
                WasteCategory.Metal => "Metal",
                _ => category.ToString()
            };
        }

        public static Color ToDisplayColor(this WasteCategory category)
        {
            return category switch
            {
                WasteCategory.Paper => new Color(0.12f, 0.48f, 0.95f),
                WasteCategory.Plastic => new Color(0.98f, 0.72f, 0.08f),
                WasteCategory.Glass => new Color(0.12f, 0.68f, 0.34f),
                WasteCategory.Metal => new Color(0.88f, 0.16f, 0.14f),
                _ => Color.white
            };
        }
    }
}
