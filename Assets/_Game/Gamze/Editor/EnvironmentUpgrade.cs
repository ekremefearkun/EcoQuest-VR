using System.Collections.Generic;
using System.IO;
using System.Linq;
using Denizinyeri.Recycling;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Repeatable realism/performance pass over the three gameplay scenes.
///  Assets: CC0 PBR textures (Poly Haven) -> import settings, packed mask maps, PBR materials,
///          terrain layers; Toon materials of the gameplay scenes -> URP Lit / World Aligned Lit;
///          mobile URP shadow settings; texture size caps for Android.
///  Scenes: terrain repaint (grass / pavers / asphalt / gravel), static + shadow flags,
///          per-scene sun / ambient / fog, prop fixes.
/// Batch: -executeMethod EnvironmentUpgrade.RunBatch -upgradeStep assets|scenes|all
/// </summary>
public static class EnvironmentUpgrade
{
    private const string EnvRoot = "Assets/_Game/Environment";
    private const string TexRoot = EnvRoot + "/Textures/PolyHaven";
    private const string MatRoot = EnvRoot + "/Materials";
    private const string LayerRoot = EnvRoot + "/TerrainLayers";
    private const string WorldShaderName = "RecycleGame/World Aligned Lit";
    private const string LitShaderName = "Universal Render Pipeline/Lit";

    private static readonly string[] GameplayScenes =
    {
        "Assets/_Game/Gamze/Scenes/ClassScene.unity",
        "Assets/_Game/Gamze/Scenes/CanteenScene.unity",
        "Assets/_Game/Gamze/Scenes/GardenScene.unity",
    };

    private static readonly List<string> Log = new();

    [MenuItem("Tools/RecycleGame/Environment Upgrade (assets + scenes)")]
    public static void RunFromMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        UpgradeAssets();
        UpgradeScenes();
        Debug.Log("[EnvironmentUpgrade]\n" + string.Join("\n", Log));
    }

    public static void RunBatch()
    {
        string step = Arg("-upgradeStep") ?? "all";
        try
        {
            if (step is "assets" or "all")
                UpgradeAssets();
            if (step is "scenes" or "all")
                UpgradeScenes();
            Debug.Log("[EnvironmentUpgrade]\n" + string.Join("\n", Log));
            EditorApplication.Exit(0);
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[EnvironmentUpgrade] FAILED: " + exception + "\n" + string.Join("\n", Log));
            EditorApplication.Exit(1);
        }
    }

    private static string Arg(string name)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }

    // ------------------------------------------------------------------ ASSETS

    public static void UpgradeAssets()
    {
        EnsureFolder(MatRoot);
        EnsureFolder(LayerRoot);
        ConfigurePolyHavenTextures();
        BuildMaskMaps();
        UpgradeArchitectureMaterials();
        ConvertToonMaterialsInGameplayScenes();
        BuildMainTerrainLayers();
        UpgradeMountainLayers();
        ConfigureMobileShadows();
        CapLargeTextures();
        AssetDatabase.SaveAssets();
    }

    private static void ConfigurePolyHavenTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexRoot }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                continue;

            bool normal = path.Contains("_nor_gl");
            bool linear = normal || path.Contains("_rough") || path.Contains("_mask");
            bool changed = false;
            void Set<T>(T current, T wanted, System.Action<T> apply)
            {
                if (!EqualityComparer<T>.Default.Equals(current, wanted)) { apply(wanted); changed = true; }
            }

            Set(importer.textureType, normal ? TextureImporterType.NormalMap : TextureImporterType.Default, v => importer.textureType = v);
            Set(importer.sRGBTexture, !linear, v => importer.sRGBTexture = v);
            Set(importer.isReadable, path.Contains("_rough"), v => importer.isReadable = v);
            Set(importer.maxTextureSize, path.Contains("_mask") ? 512 : 1024, v => importer.maxTextureSize = v);
            Set(importer.anisoLevel, 4, v => importer.anisoLevel = v);
            Set(importer.wrapMode, TextureWrapMode.Repeat, v => importer.wrapMode = v);

            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            if (!android.overridden || android.maxTextureSize != importer.maxTextureSize || android.format != TextureImporterFormat.ASTC_6x6)
            {
                android.overridden = true;
                android.maxTextureSize = importer.maxTextureSize;
                android.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                changed = true;
            }

            if (changed)
                importer.SaveAndReimport();
        }
    }

    /// <summary>
    /// Packs roughness into a small URP-style mask (G = AO 1, A = smoothness) and removes
    /// the full-size roughness source so it never ships.
    /// </summary>
    private static void BuildMaskMaps()
    {
        foreach (string dir in Directory.GetDirectories(TexRoot))
        {
            string id = Path.GetFileName(dir);
            string maskPath = $"{TexRoot}/{id}/{id}_mask.png";
            string roughPath = $"{TexRoot}/{id}/{id}_rough_1k.jpg";
            if (File.Exists(maskPath))
            {
                if (File.Exists(roughPath))
                    AssetDatabase.DeleteAsset(roughPath);
                continue;
            }

            var rough = AssetDatabase.LoadAssetAtPath<Texture2D>(roughPath);
            if (rough == null)
                continue;

            const int size = 512;
            var mask = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = rough.GetPixelBilinear((x + 0.5f) / size, (y + 0.5f) / size).r;
                pixels[y * size + x] = new Color32(0, 255, 128, (byte)Mathf.RoundToInt((1f - r) * 255f));
            }

            mask.SetPixels32(pixels);
            File.WriteAllBytes(maskPath, mask.EncodeToPNG());
            Object.DestroyImmediate(mask);
            AssetDatabase.ImportAsset(maskPath);
            AssetDatabase.DeleteAsset(roughPath);
            Log.Add($"mask map: {maskPath}");
        }

        ConfigurePolyHavenTextures();
    }

    private static Texture2D Tex(string id, string suffix) =>
        AssetDatabase.LoadAssetAtPath<Texture2D>(suffix == "mask" ? $"{TexRoot}/{id}/{id}_mask.png" : $"{TexRoot}/{id}/{id}_{suffix}_1k.jpg");

    private static void ApplyWorldAligned(Material material, string id, Color tint, float tileMeters, float smoothness, float normalStrength = 1f, float metallic = 0f)
    {
        Shader shader = Shader.Find(WorldShaderName);
        if (shader == null)
            throw new System.Exception("World Aligned Lit shader not found");
        material.shader = shader;
        material.SetTexture("_BaseMap", Tex(id, "diff"));
        material.SetTextureScale("_BaseMap", Vector2.one);
        material.SetTextureOffset("_BaseMap", Vector2.zero);
        material.SetColor("_BaseColor", tint);
        material.SetTexture("_BumpMap", Tex(id, "nor_gl"));
        material.SetFloat("_BumpScale", normalStrength);
        material.SetTexture("_MaskMap", Tex(id, "mask"));
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_TileMeters", tileMeters);
        material.enableInstancing = true;
        material.renderQueue = -1;
        EditorUtility.SetDirty(material);
    }

    private static void ApplyLit(Material material, Texture baseMap, Color tint, float smoothness, float metallic = 0f,
        string normalId = null, string maskId = null, Vector2? tiling = null)
    {
        bool alphaClip = material.IsKeywordEnabled("_ALPHATEST_ON") || (material.HasProperty("_AlphaClip") && material.GetFloat("_AlphaClip") > 0.5f);
        float cutoff = material.HasProperty("_Cutoff") ? material.GetFloat("_Cutoff") : 0.5f;
        Vector2 scale = tiling ?? (material.HasProperty("_BaseMap") ? material.GetTextureScale("_BaseMap") : Vector2.one);
        Vector2 offset = material.HasProperty("_BaseMap") ? material.GetTextureOffset("_BaseMap") : Vector2.zero;

        material.shader = Shader.Find(LitShaderName);
        material.SetFloat("_WorkflowMode", 1f);
        material.SetFloat("_Surface", 0f);
        material.SetTexture("_BaseMap", baseMap);
        material.SetTexture("_MainTex", baseMap);
        material.SetTextureScale("_BaseMap", scale);
        material.SetTextureOffset("_BaseMap", offset);
        material.SetColor("_BaseColor", tint);
        material.SetColor("_Color", tint);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_EnvironmentReflections", 1f);
        material.SetFloat("_SpecularHighlights", 1f);

        if (normalId != null)
        {
            material.SetTexture("_BumpMap", Tex(normalId, "nor_gl"));
            material.SetFloat("_BumpScale", 1f);
            material.EnableKeyword("_NORMALMAP");
        }
        else
        {
            material.SetTexture("_BumpMap", null);
            material.DisableKeyword("_NORMALMAP");
        }

        if (maskId != null)
        {
            // URP Lit metallic map: R = metallic, A = smoothness (scaled by _Smoothness).
            material.SetTexture("_MetallicGlossMap", Tex(maskId, "mask"));
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
        }
        else
        {
            material.SetTexture("_MetallicGlossMap", null);
            material.DisableKeyword("_METALLICSPECGLOSSMAP");
        }

        material.SetFloat("_AlphaClip", alphaClip ? 1f : 0f);
        material.SetFloat("_Cutoff", cutoff);
        if (alphaClip) material.EnableKeyword("_ALPHATEST_ON"); else material.DisableKeyword("_ALPHATEST_ON");
        material.SetOverrideTag("RenderType", alphaClip ? "TransparentCutout" : "Opaque");
        material.renderQueue = alphaClip ? (int)RenderQueue.AlphaTest : -1;
        material.SetShaderPassEnabled("ShadowCaster", true);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
    }

    private static Material LoadMat(string path)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
            Log.Add("WARNING missing material " + path);
        return material;
    }

    private static Color CurrentColor(Material material) =>
        material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;

    private static void UpgradeArchitectureMaterials()
    {
        // School (sukulyumusak): plaster walls, painted accent panels, metal trims, timber frames, glazing.
        Material schoolWall = LoadMat("Assets/_Game/Muhammed/sukul/Gray.005.mat");
        if (schoolWall != null)
            ApplyWorldAligned(schoolWall, "plastered_wall", new Color(0.86f, 0.86f, 0.84f), 2.5f, 0.5f, 0.7f);

        Material schoolAccent = LoadMat("Assets/_Game/Muhammed/sukul/Orange.005.mat");
        if (schoolAccent != null)
        {
            // Mustard render panels, as authored, on a clean render texture.
            ApplyWorldAligned(schoolAccent, "white_stucco_02", new Color(0.88f, 0.66f, 0.2f), 2f, 0.45f, 0.5f);
        }

        Material schoolTrim = LoadMat("Assets/_Game/Muhammed/sukul/Material.003.mat");
        if (schoolTrim != null)
            ApplyLit(schoolTrim, null, CurrentColor(schoolTrim), 0.45f, 0.35f);

        Material schoolTimber = LoadMat("Assets/_Game/Muhammed/sukul/Material.004.mat");
        if (schoolTimber != null)
            ApplyLit(schoolTimber, schoolTimber.GetTexture("_BaseMap"), CurrentColor(schoolTimber), 0.6f, 0f, "wood_planks", "wood_planks");

        // Frosted-pattern texture made the windows read as toy plastic. Real glazing: dark, very smooth,
        // reflecting the sky probe. Opaque keeps it cheap (no overdraw/sorting on Quest).
        Material schoolGlass = LoadMat("Assets/_Game/Muhammed/sukul/Material.002.mat");
        if (schoolGlass != null && schoolGlass.GetTexture("_BaseMap") != null)
            ApplyLit(schoolGlass, null, new Color(0.16f, 0.22f, 0.28f), 0.94f, 0.15f, tiling: Vector2.one);

        // Canteen walls & ceiling (scaled cubes): stucco with real-world texel density.
        Material canteenWall = LoadMat("Assets/_Game/Efe/Assets/MAT_WallPaint.mat");
        if (canteenWall != null)
            ApplyWorldAligned(canteenWall, "white_stucco_02", new Color(1f, 0.99f, 0.96f), 1.8f, 0.4f, 0.22f);

        // Garden boundary wall.
        Material gardenWall = LoadMat("Assets/_Game/Muhammed/Materials/Materials/wall2.mat");
        if (gardenWall != null)
            ApplyWorldAligned(gardenWall, "seaworn_stone_tiles", Color.white, 1.6f, 0.45f);

        Material benches = LoadMat("Assets/_Game/Muhammed/Materials/Materials/WoodBanks.mat");
        if (benches != null)
            ApplyLit(benches, benches.GetTexture("_BaseMap"), CurrentColor(benches), 0.55f, 0f, "wood_planks", "wood_planks");

        // Trees: bark on trunks; canopy gets a foliage-scale albedo/normal so the blobs read as leaf mass.
        foreach (string trunkPath in new[] { "Assets/_Game/Trees/Materials/M_TreeTrunk_Normal.mat", "Assets/_Game/Trees/Materials/M_TreeTrunk_Dry.mat" })
        {
            Material trunk = LoadMat(trunkPath);
            if (trunk != null)
            {
                Color tint = trunkPath.Contains("Dry") ? new Color(0.62f, 0.58f, 0.54f) : new Color(0.85f, 0.8f, 0.75f);
                ApplyWorldAligned(trunk, "bark_brown_02", tint, 0.8f, 0.4f, 1.2f);
            }
        }

        foreach (string leafPath in new[] { "Assets/_Game/Trees/Materials/M_TreeLeaves_Healthy.mat", "Assets/_Game/Trees/Materials/M_TreeLeaves_Yellow.mat" })
        {
            Material leaves = LoadMat(leafPath);
            if (leaves != null)
            {
                Color tint = leafPath.Contains("Yellow") ? new Color(1.3f, 1.05f, 0.35f) : new Color(0.62f, 0.95f, 0.45f);
                ApplyWorldAligned(leaves, "leafy_grass", tint, 0.9f, 0.25f, 1.5f);
            }
        }

        Log.Add("architecture materials upgraded");
    }

    private static readonly string[] KeepStylized = { "Assets/Denizinyeri/Menu/" };

    /// <summary>
    /// Every remaining RecycleGame/Toon material used by the gameplay scenes becomes URP Lit.
    /// Toon draws an extra inverted-hull outline pass per object (2x draw calls) and flat-bands
    /// lighting; Lit keeps the authored albedo but reacts physically to sun, sky and shadows.
    /// </summary>
    private static void ConvertToonMaterialsInGameplayScenes()
    {
        var used = new HashSet<string>();
        foreach (string scenePath in GameplayScenes)
        {
            foreach (string dependency in AssetDatabase.GetDependencies(scenePath, true))
            {
                if (dependency.EndsWith(".mat"))
                    used.Add(dependency);
            }
        }

        var login = new HashSet<string>(AssetDatabase.GetDependencies("Assets/_Game/Gamze/Scenes/LoginScene.unity", true));
        int converted = 0;
        foreach (string path in used)
        {
            if (login.Contains(path) || KeepStylized.Any(path.StartsWith))
                continue;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null || material.shader == null || material.shader.name != "RecycleGame/Toon")
                continue;

            string lower = path.ToLowerInvariant();
            float smoothness = lower.Contains("glass") || lower.Contains("cam") ? 0.9f
                : lower.Contains("metal") || lower.Contains("teneke") ? 0.55f
                : lower.Contains("plastik") || lower.Contains("kutu") ? 0.45f
                : lower.Contains("zemin") || lower.Contains("floor") ? 0.4f
                : 0.25f;
            float metallic = lower.Contains("metal") || lower.Contains("teneke") ? 0.6f : 0f;
            ApplyLit(material, material.GetTexture("_BaseMap"), CurrentColor(material), smoothness, metallic);
            converted++;
        }

        Log.Add($"toon->lit converted: {converted}");
    }

    private static TerrainLayer MakeLayer(string name, string id, float tile, float smoothness, Color tint)
    {
        string path = $"{LayerRoot}/{name}.terrainlayer";
        TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        bool create = layer == null;
        layer ??= new TerrainLayer();
        layer.diffuseTexture = Tex(id, "diff");
        layer.normalMapTexture = Tex(id, "nor_gl");
        layer.maskMapTexture = Tex(id, "mask");
        layer.normalScale = 1f;
        layer.tileSize = new Vector2(tile, tile);
        layer.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f);
        layer.maskMapRemapMin = Vector4.zero;
        layer.maskMapRemapMax = new Vector4(0f, 1f, 1f, smoothness);
        layer.smoothness = smoothness;
        layer.metallic = 0f;
        if (create)
            AssetDatabase.CreateAsset(layer, path);
        EditorUtility.SetDirty(layer);
        return layer;
    }

    private static TerrainLayer[] mainLayers;

    private static void BuildMainTerrainLayers()
    {
        mainLayers = new[]
        {
            MakeLayer("TL_Grass", "leafy_grass", 3f, 0.25f, new Color(0.7f, 1f, 0.55f)),
            MakeLayer("TL_Pavers", "hexagonal_concrete_paving", 1.8f, 0.4f, new Color(0.96f, 0.96f, 0.98f)),
            MakeLayer("TL_Asphalt", "asphalt_02", 5f, 0.35f, new Color(0.85f, 0.85f, 0.85f)),
            MakeLayer("TL_Gravel", "gravel_floor", 2f, 0.3f, Color.white),
        };
    }

    private static void UpgradeMountainLayers()
    {
        // Climate stages are blended at runtime by ClimateTerrainController; keep the four-stage
        // semantics but replace the single 288 m stretched paintings with tiling PBR rock/snow.
        void Update(string path, string id, float tile, float smoothness, Color tint)
        {
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null) { Log.Add("WARNING missing layer " + path); return; }
            layer.diffuseTexture = Tex(id, "diff");
            layer.normalMapTexture = Tex(id, "nor_gl");
            layer.maskMapTexture = Tex(id, "mask");
            layer.tileSize = new Vector2(tile, tile);
            layer.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f);
            layer.maskMapRemapMax = new Vector4(0f, 1f, 1f, smoothness);
            layer.smoothness = smoothness;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
        }

        Update("Assets/_Game/Gamze/Terrain/SnowCovered.terrainlayer", "snow_02", 14f, 0.35f, Color.white);
        Update("Assets/_Game/Gamze/Terrain/ThawingSnow.terrainlayer", "rock_face_03", 16f, 0.2f, new Color(0.95f, 0.95f, 0.97f));
        Update("Assets/_Game/Gamze/Terrain/DryMountain.terrainlayer", "rock_face_03", 16f, 0.12f, new Color(0.82f, 0.72f, 0.6f));
        var desert = AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/_Game/Gamze/Terrain/DesertifiedMountain.terrainlayer");
        if (desert != null)
        {
            desert.tileSize = new Vector2(40f, 40f);
            desert.smoothness = 0.05f;
            EditorUtility.SetDirty(desert);
        }
        Log.Add("mountain climate layers upgraded");
    }

    private static void ConfigureMobileShadows()
    {
        // Android/Quest uses quality level "Low" -> Performance URP Config. A 2.5 m shadow
        // distance left every building and tree shadowless; 2048 x 2 cascades over 30 m is the
        // usual standalone-VR compromise and cheaper than the previous 4096 map.
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Project Configuration/Performance URP Config.asset");
        if (asset == null) { Log.Add("WARNING performance URP asset missing"); return; }
        var so = new SerializedObject(asset);
        void SetFloat(string prop, float value) { SerializedProperty p = so.FindProperty(prop); if (p != null) p.floatValue = value; else Log.Add("URP prop missing " + prop); }
        void SetInt(string prop, int value) { SerializedProperty p = so.FindProperty(prop); if (p != null) p.intValue = value; else Log.Add("URP prop missing " + prop); }
        void SetBool(string prop, bool value) { SerializedProperty p = so.FindProperty(prop); if (p != null) p.boolValue = value; else Log.Add("URP prop missing " + prop); }
        SetFloat("m_ShadowDistance", 30f);
        SetInt("m_ShadowCascadeCount", 2);
        SetFloat("m_Cascade2Split", 0.3f);
        SetInt("m_MainLightShadowmapResolution", 2048);
        SetBool("m_SoftShadowsSupported", true);
        SetInt("m_SoftShadowQuality", 1);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
        Log.Add("URP performance shadows: 30m, 2 cascades, 2048");
    }

    /// <summary>Android cap of 1024 px for every texture the gameplay scenes reference.</summary>
    private static void CapLargeTextures()
    {
        var textures = new HashSet<string>();
        foreach (string scenePath in GameplayScenes)
        foreach (string dependency in AssetDatabase.GetDependencies(scenePath, true))
        {
            if (AssetImporter.GetAtPath(dependency) is TextureImporter)
                textures.Add(dependency);
        }

        int capped = 0;
        foreach (string path in textures)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null || importer.textureType == TextureImporterType.Sprite || importer.textureType == TextureImporterType.GUI)
                continue;
            if (Mathf.Max(texture.width, texture.height) <= 1024)
                continue;
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            if (android.overridden && android.maxTextureSize <= 1024)
                continue;
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
            capped++;
        }

        Log.Add($"android texture caps applied: {capped}");
    }

    // ------------------------------------------------------------------ SCENES

    private struct SceneMood
    {
        public Vector3 SunEuler;
        public Color SunColor;
        public float SunIntensity;
        public Color Sky, Equator, Ground;
        public Color Fog;
        public float FogStart, FogEnd;
    }

    private static SceneMood MoodFor(string sceneName) => sceneName switch
    {
        // Morning: cool, crisp, higher contrast.
        "ClassScene" => new SceneMood
        {
            SunEuler = new Vector3(38f, 318f, 0f), SunColor = new Color(1f, 0.96f, 0.9f), SunIntensity = 1.3f,
            Sky = new Color(0.56f, 0.66f, 0.82f), Equator = new Color(0.6f, 0.62f, 0.64f), Ground = new Color(0.44f, 0.42f, 0.39f),
            Fog = new Color(0.74f, 0.81f, 0.9f), FogStart = 80f, FogEnd = 520f,
        },
        // Midday: neutral, short shadows.
        "CanteenScene" => new SceneMood
        {
            SunEuler = new Vector3(58f, 12f, 0f), SunColor = new Color(1f, 0.97f, 0.93f), SunIntensity = 1.35f,
            Sky = new Color(0.55f, 0.65f, 0.8f), Equator = new Color(0.62f, 0.63f, 0.63f), Ground = new Color(0.45f, 0.43f, 0.4f),
            Fog = new Color(0.78f, 0.83f, 0.88f), FogStart = 70f, FogEnd = 480f,
        },
        // Late afternoon: warm, long shadows for the outdoor final level.
        _ => new SceneMood
        {
            SunEuler = new Vector3(27f, 48f, 0f), SunColor = new Color(1f, 0.87f, 0.7f), SunIntensity = 1.45f,
            Sky = new Color(0.52f, 0.6f, 0.76f), Equator = new Color(0.62f, 0.6f, 0.57f), Ground = new Color(0.44f, 0.4f, 0.35f),
            Fog = new Color(0.83f, 0.81f, 0.77f), FogStart = 60f, FogEnd = 420f,
        },
    };

    public static void UpgradeScenes()
    {
        if (mainLayers == null)
            BuildMainTerrainLayers();

        foreach (string scenePath in GameplayScenes)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Log.Add($"== {scene.name}");
            GameObject[] roots = scene.GetRootGameObjects();

            RepaintMainTerrain(roots);
            ApplyMood(scene.name, roots);
            FixTruckThroughWall(roots);
            AlignWalkSurfacesToTerrain(roots);
            Log.Add(BuildingDetailGenerator.Generate(roots, scene.name, DetailMaterial("M_Env_Plinth"), DetailMaterial("M_Env_Metal"), DetailMaterial("M_Env_Kerb")));
            roots = scene.GetRootGameObjects();
            ApplyStaticAndShadowFlags(roots);
            AddDistanceCulling(roots);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (Arg("-skipOcclusion") == null)
            {
                // Buildings occlude each other and the interiors; small props never occlude.
                StaticOcclusionCulling.smallestOccluder = 2.5f;
                StaticOcclusionCulling.smallestHole = 0.3f;
                StaticOcclusionCulling.backfaceThreshold = 100f;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                bool baked = StaticOcclusionCulling.Compute();
                Log.Add($"occlusion culling baked={baked} in {watch.Elapsed.TotalSeconds:F0}s");
                EditorSceneManager.SaveScene(scene);
            }
        }
    }

    /// <summary>
    /// Small static props get a single-level LODGroup that culls them below ~1.5% of screen
    /// height (a 0.5 m object disappears beyond ~16 m) - fewer draw calls with no visible pop
    /// at VR resolution. Props also lose OccluderStatic: tiny occluders only bloat the PVS.
    /// </summary>
    private static void AddDistanceCulling(GameObject[] roots)
    {
        int added = 0, removed = 0;
        static bool ExtremeScale(Transform t)
        {
            Vector3 s = t.lossyScale;
            float max = Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
            float min = Mathf.Min(Mathf.Abs(s.x), Mathf.Min(Mathf.Abs(s.y), Mathf.Abs(s.z)));
            return max > 5f || min < 0.2f;
        }

        // LODGroup screen-height maths is unreliable on meshes imported with extreme scales
        // (e.g. the xrlablogo letters at 122x were culled at 12 m). Remove those groups.
        foreach (LODGroup existing in roots.SelectMany(r => r.GetComponentsInChildren<LODGroup>(true)).ToArray())
        {
            LOD[] lods = existing.GetLODs();
            bool ours = lods.Length == 1 && Mathf.Approximately(lods[0].screenRelativeTransitionHeight, 0.015f);
            if (ours && ExtremeScale(existing.transform))
            {
                Object.DestroyImmediate(existing);
                removed++;
            }
        }

        foreach (MeshRenderer renderer in roots.SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)))
        {
            GameObject go = renderer.gameObject;
            if (ExtremeScale(go.transform))
                continue;
            StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(go);
            // includeInactive: re-runs must see the groups added last time, also on disabled objects.
            if ((flags & StaticEditorFlags.BatchingStatic) == 0 || renderer.GetComponentInParent<LODGroup>(true) != null)
                continue;

            Vector3 size = renderer.bounds.size;
            float largest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (largest >= 1.2f)
                continue;

            GameObjectUtility.SetStaticEditorFlags(go, flags & ~StaticEditorFlags.OccluderStatic);
            LODGroup group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.015f, new Renderer[] { renderer }) });
            group.RecalculateBounds();
            added++;
        }

        Log.Add($"distance culling LODGroups added: {added}, removed (extreme scale): {removed}");
    }

    private static Material DetailMaterial(string name)
    {
        string path = $"{MatRoot}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find(LitShaderName));
            AssetDatabase.CreateAsset(material, path);
        }

        switch (name)
        {
            case "M_Env_Plinth": // dark granite-like render base course
                ApplyWorldAligned(material, "plaster_grey_04", new Color(0.66f, 0.66f, 0.68f), 1.2f, 0.45f);
                break;
            case "M_Env_Kerb": // precast concrete kerb
                ApplyWorldAligned(material, "plaster_grey_04", new Color(0.8f, 0.8f, 0.79f), 1f, 0.35f);
                break;
            default: // painted galvanised steel (downspouts, lamp bodies)
                ApplyLit(material, null, new Color(0.42f, 0.43f, 0.45f), 0.5f, 0.6f, tiling: Vector2.one);
                break;
        }

        return material;
    }

    private static bool mainTerrainPainted;

    private static void RepaintMainTerrain(GameObject[] roots)
    {
        Terrain terrain = roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)).FirstOrDefault(t => t.name == "Terrain");
        if (terrain == null) { Log.Add("main terrain not found"); return; }

        // Flat ground never needs to cast shadows.
        terrain.shadowCastingMode = ShadowCastingMode.Off;
        terrain.drawInstanced = true;
        terrain.basemapDistance = 60f;
        foreach (Terrain other in roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)))
        {
            other.shadowCastingMode = ShadowCastingMode.Off; // mountains/lake basin sit beyond the 30 m shadow range
            other.drawInstanced = true;
            EditorUtility.SetDirty(other);
        }

        TerrainData data = terrain.terrainData;
        if (mainTerrainPainted)
            return; // shared TerrainData: paint once per run

        int res = data.alphamapResolution;
        float[,,] old = data.GetAlphamaps(0, 0, res, res);
        int oldLayers = old.GetLength(2);
        int roadLayer = -1;
        for (int i = 0; i < data.terrainLayers.Length; i++)
        {
            TerrainLayer existing = data.terrainLayers[i];
            Texture tex = existing != null ? existing.diffuseTexture : null;
            // Original road layer, or our own asphalt layer when re-running the pass.
            if ((tex != null && tex.name.StartsWith("asphalt_01")) || (existing != null && existing.name == "TL_Asphalt"))
                roadLayer = i;
        }

        Vector3 origin = terrain.transform.position;
        Vector3 size = data.size;

        // Courtyard (inside the garden wall) and building aprons, in world XZ.
        Rect courtyard = Rect.MinMaxRect(83.2f, 117.9f, 115.2f, 153.5f);
        Rect schoolApron = Rect.MinMaxRect(70f, 148f, 116f, 172f);
        Rect canteenApron = Rect.MinMaxRect(101f, 137f, 118.5f, 155f);
        Rect outerSidewalk = Rect.MinMaxRect(80.6f, 115.4f, 117.8f, 155f);

        var maps = new float[res, res, 4];
        for (int y = 0; y < res; y++)
        for (int x = 0; x < res; x++)
        {
            float wx = origin.x + (x + 0.5f) / res * size.x;
            float wz = origin.z + (y + 0.5f) / res * size.z;
            var p = new Vector2(wx, wz);

            float road = 0f;
            if (roadLayer >= 0 && roadLayer < oldLayers)
                road = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.75f, old[y, x, roadLayer]));

            float paved = Mathf.Max(Inside(courtyard, p, 0.6f), Mathf.Max(Inside(schoolApron, p, 0.8f), Inside(canteenApron, p, 0.8f)));
            float sidewalk = Inside(outerSidewalk, p, 0.4f) * (1f - Inside(courtyard, p, 0.1f));
            paved = Mathf.Max(paved, sidewalk);

            // Planting strip just inside the wall where the bushes are.
            float bed = Inside(courtyard, p, 0.3f) * (1f - Inside(Shrink(courtyard, 1.4f), p, 0.5f));

            float noise = Mathf.PerlinNoise(wx * 0.11f, wz * 0.11f);
            float gravelPatches = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.85f, noise)) * 0.35f;

            float asphalt = road * (1f - paved);
            float pavers = paved * (1f - bed);
            float gravel = Mathf.Max(bed * 0.75f, gravelPatches * (1f - paved) * (1f - road));
            float grass = Mathf.Max(0f, 1f - asphalt - pavers - gravel);
            if (bed > 0f) grass = Mathf.Max(grass, bed * 0.35f);

            float sum = grass + pavers + asphalt + gravel;
            maps[y, x, 0] = grass / sum;
            maps[y, x, 1] = pavers / sum;
            maps[y, x, 2] = asphalt / sum;
            maps[y, x, 3] = gravel / sum;
        }

        data.terrainLayers = mainLayers;
        data.SetAlphamaps(0, 0, maps);
        EditorUtility.SetDirty(data);
        mainTerrainPainted = true;
        Log.Add($"main terrain repainted ({res}x{res}), old road layer {roadLayer}");
    }

    private static Rect Shrink(Rect r, float by) => Rect.MinMaxRect(r.xMin + by, r.yMin + by, r.xMax - by, r.yMax - by);

    /// <summary>1 inside the rect, 0 outside, smooth ramp of the given width across the edge.</summary>
    private static float Inside(Rect r, Vector2 p, float feather)
    {
        float dx = Mathf.Min(p.x - r.xMin, r.xMax - p.x);
        float dy = Mathf.Min(p.y - r.yMin, r.yMax - p.y);
        float d = Mathf.Min(dx, dy);
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-feather, feather, d));
    }

    private static void ApplyMood(string sceneName, GameObject[] roots)
    {
        SceneMood mood = MoodFor(sceneName);
        Light sun = roots.SelectMany(r => r.GetComponentsInChildren<Light>(true)).FirstOrDefault(l => l.type == LightType.Directional);
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(mood.SunEuler);
            sun.color = mood.SunColor;
            sun.intensity = mood.SunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.35f;
            sun.lightmapBakeType = LightmapBakeType.Realtime; // nothing is baked; Mixed only implied a bake that never happened
            RenderSettings.sun = sun;
            EditorUtility.SetDirty(sun);
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = mood.Sky;
        RenderSettings.ambientEquatorColor = mood.Equator;
        RenderSettings.ambientGroundColor = mood.Ground;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.reflectionIntensity = 0.8f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = mood.Fog;
        RenderSettings.fogStartDistance = mood.FogStart;
        RenderSettings.fogEndDistance = mood.FogEnd;
        Log.Add($"mood applied: sun {mood.SunEuler} x{mood.SunIntensity}");
    }

    private static void FixTruckThroughWall(GameObject[] roots)
    {
        Transform truck = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Traffic B - Truck");
        if (truck == null)
            return;

        Bounds truckBounds = WorldBounds(truck.gameObject);
        var walls = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true))
            .Where(t => t.name.StartsWith("duvar4")).Select(t => WorldBounds(t.gameObject)).ToList();
        if (!walls.Any(w => w.Intersects(truckBounds)))
            return;

        // Park it outside the south wall (the wall line runs along z ~ 117.8).
        float wallMinZ = walls.Where(w => w.Intersects(truckBounds)).Min(w => w.min.z);
        float shift = truckBounds.max.z - wallMinZ + 0.8f;
        truck.position -= new Vector3(0f, 0f, shift);
        EditorUtility.SetDirty(truck);
        Log.Add($"truck moved {shift:F2} m out of the wall");
    }

    /// <summary>
    /// The invisible garden teleport/walk planes sat ~0.22 m above the visible terrain, so the
    /// player, waste and spawned items all hovered. Drop them onto the terrain surface.
    /// </summary>
    private static void AlignWalkSurfacesToTerrain(GameObject[] roots)
    {
        Terrain terrain = roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)).FirstOrDefault(t => t.name == "Terrain");
        if (terrain == null)
            return;

        foreach (Transform t in roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
        {
            if (!t.name.StartsWith("Teleportation Area") || t.parent == null || t.parent.name != "Garden")
                continue;
            float ground = terrain.SampleHeight(t.position) + terrain.transform.position.y + 0.01f;
            float delta = ground - t.position.y;
            if (Mathf.Abs(delta) < 0.02f)
                continue;
            t.position += new Vector3(0f, delta, 0f);
            EditorUtility.SetDirty(t);
            Log.Add($"{t.name} lowered {delta:F2} m onto terrain");
        }
    }

    private static Bounds WorldBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    private static bool IsDynamic(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            GameObject g = p.gameObject;
            if (g.GetComponent<Rigidbody>() || g.GetComponent<XRBaseInteractable>() || g.GetComponent<Animator>() ||
                g.GetComponent<NavMeshAgent>() || g.GetComponent<ParticleSystem>() || g.GetComponent<Canvas>() ||
                g.GetComponent<WasteItem>() || g.GetComponent<RecycleBin>() || g.GetComponent<XROrigin>() ||
                g.GetComponent<Camera>() || g.GetComponent<LakePollutionController>() || g.GetComponent<TMP_Text>() ||
                g.GetComponent<SpriteRenderer>() || g.GetComponent<LineRenderer>())
                return true;
        }
        return false;
    }

    private static void ApplyStaticAndShadowFlags(GameObject[] roots)
    {
        const StaticEditorFlags staticFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
                                              StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
        int madeStatic = 0, shadowsOff = 0;
        foreach (MeshRenderer renderer in roots.SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)))
        {
            Transform t = renderer.transform;
            if (IsDynamic(t))
            {
                // Small dynamic props (balls, waste) keep their contact shadow; nothing else to do.
                continue;
            }

            StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(t.gameObject);
            if ((flags & StaticEditorFlags.BatchingStatic) == 0)
            {
                flags |= staticFlags;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
                madeStatic++;
            }

            // See-through surfaces must never occlude: glass panes were hiding the canteen interior.
            bool seeThrough = renderer.sharedMaterials.Any(m => m != null &&
                (m.renderQueue >= (int)RenderQueue.AlphaTest + 50 || m.GetTag("RenderType", false) == "Transparent" ||
                 m.name.ToLowerInvariant().Contains("glass") || m.name.ToLowerInvariant().Contains("transparent")));
            if (seeThrough && (flags & StaticEditorFlags.OccluderStatic) != 0)
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags & ~StaticEditorFlags.OccluderStatic);

            Vector3 size = renderer.bounds.size;
            float largest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            string lower = t.name.ToLowerInvariant();
            bool groundCover = lower.Contains("grass") || lower.Contains("flower") || lower.Contains("fern") || lower.Contains("decal") || lower.Contains("moss");
            bool smallProp = largest < 0.45f;
            if ((smallProp || groundCover) && renderer.shadowCastingMode != ShadowCastingMode.Off)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                shadowsOff++;
            }
        }

        Log.Add($"static flags added: {madeStatic}, shadow casting disabled on small/ground-cover renderers: {shadowsOff}");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrEmpty(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
