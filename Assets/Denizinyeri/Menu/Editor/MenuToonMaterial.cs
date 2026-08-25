using UnityEngine;

namespace Denizinyeri.Menu.Editor
{
    /// <summary>
    /// Menü malzemeleri projenin ortak toon shader'ını kullanır
    /// (<c>Shaders/Toon.shader</c>). Palet değerleri README_Toon.md'deki ortak
    /// palettir; menü ile sınıf sahnesi aynı görsel dili konuşsun diye burada
    /// tekrar edilir, farklı bir değer verilmez.
    ///
    /// Toon shader saydam yüzey desteklemez: kararma yüzeyi URP/Unlit kalır.
    /// </summary>
    internal static class MenuToonMaterial
    {
        public const string ShaderName = "RecycleGame/Toon";
        private const string OutlinePassTag = "SRPDefaultUnlit";

        // README_Toon.md > "Ortak palet"
        private static readonly Color ShadeColor = new(0.35f, 0.39f, 0.55f);
        private static readonly Color OutlineColor = new(0.07f, 0.07f, 0.09f);
        private const float RampThreshold = 0.25f;
        private const float RampSmoothness = 0.03f;
        private const int RampSteps = 1;
        private const float OutlineWidth = 0.5f;

        /// <summary>Toon shader; bulunamazsa URP/Lit'e duser (sahne yine kurulur).</summary>
        public static Shader FindShader()
        {
            return Shader.Find(ShaderName) ?? Shader.Find("Universal Render Pipeline/Lit");
        }

        public static bool IsToon(Material material)
        {
            return material != null && material.shader != null && material.shader.name == ShaderName;
        }

        /// <summary>
        /// Ortak toon paletini uygular.
        /// </summary>
        /// <param name="giPosterize">
        /// Baked GI kademelendirmesi. Buyuk duz yuzeylerde (zemin, duvar) 0
        /// olmali — README_Toon.md'de anlatilan amip lekeleri bu yuzden olusuyor.
        /// </param>
        /// <param name="outline">Ters kabuk pass'i cizilsin mi (obje basina +1 draw call).</param>
        public static void ApplyPalette(Material material, float giPosterize, bool outline)
        {
            if (!IsToon(material))
                return;

            material.SetColor("_ShadeColor", ShadeColor);
            material.SetFloat("_RampSteps", RampSteps);
            material.SetFloat("_RampThreshold", RampThreshold);
            material.SetFloat("_RampSmoothness", RampSmoothness);
            material.SetFloat("_BakedGIStrength", 1f);
            material.SetFloat("_GIPosterize", Mathf.Clamp01(giPosterize));
            material.SetFloat("_GISteps", 4f);
            material.SetFloat("_GISmoothness", 0.12f);
            material.SetColor("_OutlineColor", OutlineColor);
            material.SetFloat("_OutlineWidth", OutlineWidth);
            material.SetShaderPassEnabled(OutlinePassTag, outline);
        }
    }
}
