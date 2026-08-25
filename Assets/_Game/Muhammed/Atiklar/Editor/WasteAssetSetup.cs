using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RecycleGame.Muhammed.Editor
{
    public static class WasteAssetSetup
    {
        private const string Root = "Assets/_Game/Muhammed/Atiklar";
        private const string Shared = Root + "/_Shared";

        private sealed class MaterialSet
        {
            public Material SimpleItems;
            public Material SimpleProps;
            public Material GangOpaque;
            public Material GangGlass;
            public Material Apocalypse;
        }

        [MenuItem("Muhammed/Atık Assetlerini Hazırla ve Doğrula")]
        public static void BuildAndValidate()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            MaterialSet materials = CreateMaterials();
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { Root });
            string[] modelPaths = modelGuids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.Contains("/Models/", StringComparison.Ordinal))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            if (modelPaths.Length != 20)
                throw new InvalidOperationException($"20 seçilmiş model bekleniyordu, {modelPaths.Length} bulundu.");

            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string modelPath in modelPaths)
            {
                string category = GetCategory(modelPath);
                counts.TryGetValue(category, out int currentCount);
                counts[category] = currentCount + 1;
                CreatePrefab(modelPath, materials);
            }

            ValidateCategoryCount(counts, "01_Plastik", 4);
            ValidateCategoryCount(counts, "02_Kagit", 4);
            ValidateCategoryCount(counts, "03_Cam", 3);
            ValidateCategoryCount(counts, "04_Metal", 3);
            ValidateCategoryCount(counts, "05_Organik", 3);
            ValidateCategoryCount(counts, "06_Evsel", 3);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ValidatePrefabs(modelPaths);
            GeneratePreview(modelPaths);
            Debug.Log("[Muhammed/Atıklar] 20 model, 20 prefab, 6 kategori ve tüm malzeme bağlantıları doğrulandı.");
        }

        private static MaterialSet CreateMaterials()
        {
            Directory.CreateDirectory(Shared + "/Materials");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("Universal Render Pipeline/Lit shader bulunamadı.");

            Texture2D simpleItems = LoadTexture(Shared + "/Textures/SimpleItems.png");
            Texture2D simpleProps = LoadTexture(Shared + "/Textures/SimpleProps_Texture.png");
            Texture2D gang = LoadTexture(Shared + "/Textures/PolygonGangWarfare_Texture_01_A.png");
            Texture2D apocalypse = LoadTexture(Shared + "/Textures/ApocalypseInteriors_Texture.png");

            return new MaterialSet
            {
                SimpleItems = CreateOrUpdateMaterial("M_SimpleItems", shader, simpleItems),
                SimpleProps = CreateOrUpdateMaterial("M_SimpleProps", shader, simpleProps),
                GangOpaque = CreateOrUpdateMaterial("M_GangWarfare_Opaque", shader, gang),
                GangGlass = CreateOrUpdateGlassMaterial("M_GangWarfare_Glass", shader, gang),
                Apocalypse = CreateOrUpdateMaterial("M_ApocalypseInteriors", shader, apocalypse)
            };
        }

        private static Texture2D LoadTexture(string path)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
                throw new FileNotFoundException($"Doku yüklenemedi: {path}");
            return texture;
        }

        private static Material CreateOrUpdateMaterial(string name, Shader shader, Texture2D texture)
        {
            string path = $"{Shared}/Materials/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }

            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 0f);
            material.renderQueue = -1;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CreateOrUpdateGlassMaterial(string name, Shader shader, Texture2D texture)
        {
            Material material = CreateOrUpdateMaterial(name, shader, texture);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.42f));
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CreatePrefab(string modelPath, MaterialSet materials)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
                throw new InvalidOperationException($"Model yüklenemedi: {modelPath}");

            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
            if (instance == null)
                instance = UnityEngine.Object.Instantiate(model);

            try
            {
                instance.name = Path.GetFileNameWithoutExtension(modelPath);
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                instance.transform.localScale = Vector3.one;

                Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                    throw new InvalidOperationException($"Renderer bulunamadı: {modelPath}");

                foreach (Renderer renderer in renderers)
                {
                    Material[] assigned = renderer.sharedMaterials;
                    for (int index = 0; index < assigned.Length; index++)
                        assigned[index] = ChooseMaterial(modelPath, assigned[index], materials);
                    renderer.sharedMaterials = assigned;
                }

                string category = GetCategory(modelPath);
                string prefabFolder = $"{Root}/{category}/Prefabs";
                Directory.CreateDirectory(prefabFolder);
                string prefabPath = $"{prefabFolder}/{instance.name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(instance, prefabPath, out bool success);
                if (!success)
                    throw new InvalidOperationException($"Prefab kaydedilemedi: {prefabPath}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static Material ChooseMaterial(string modelPath, Material original, MaterialSet materials)
        {
            if (modelPath.Contains("AI_Item_Jar", StringComparison.Ordinal))
                return materials.Apocalypse;

            if (modelPath.Contains("SM_Prop_Alcohol", StringComparison.Ordinal) ||
                modelPath.Contains("SM_Prop_Bottle_03", StringComparison.Ordinal))
            {
                return original != null && original.name.Contains("Glass", StringComparison.OrdinalIgnoreCase)
                    ? materials.GangGlass
                    : materials.GangOpaque;
            }

            if (modelPath.Contains("SM_Prop_Cigarette", StringComparison.Ordinal))
                return materials.GangOpaque;

            return modelPath.Contains("/Items_", StringComparison.Ordinal)
                ? materials.SimpleItems
                : materials.SimpleProps;
        }

        private static string GetCategory(string modelPath)
        {
            string relative = modelPath.Substring((Root + "/").Length);
            int slash = relative.IndexOf('/');
            return slash >= 0 ? relative.Substring(0, slash) : relative;
        }

        private static void ValidateCategoryCount(Dictionary<string, int> counts, string category, int expected)
        {
            counts.TryGetValue(category, out int actual);
            if (actual != expected)
                throw new InvalidOperationException($"{category}: {expected} model bekleniyordu, {actual} bulundu.");
        }

        private static void ValidatePrefabs(IEnumerable<string> modelPaths)
        {
            foreach (string modelPath in modelPaths)
            {
                string category = GetCategory(modelPath);
                string name = Path.GetFileNameWithoutExtension(modelPath);
                string prefabPath = $"{Root}/{category}/Prefabs/{name}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                    throw new InvalidOperationException($"Prefab doğrulanamadı: {prefabPath}");

                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0 || renderers.Any(renderer => renderer.sharedMaterials.Any(material => material == null)))
                    throw new InvalidOperationException($"Eksik renderer veya malzeme: {prefabPath}");
            }
        }

        private static void GeneratePreview(IReadOnlyList<string> modelPaths)
        {
            const int width = 1200;
            const int height = 1800;
            const float spacing = 2.25f;
            string[] categories =
            {
                "01_Plastik", "02_Kagit", "03_Cam",
                "04_Metal", "05_Organik", "06_Evsel"
            };

            var previewObjects = new List<GameObject>();
            Color previousAmbient = RenderSettings.ambientLight;
            RenderTexture renderTexture = null;
            Texture2D capture = null;
            GameObject cameraObject = null;
            GameObject lightObject = null;

            try
            {
                RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f);
                foreach (string category in categories)
                {
                    string[] categoryModels = modelPaths
                        .Where(path => GetCategory(path) == category)
                        .OrderBy(path => path, StringComparer.Ordinal)
                        .ToArray();
                    int row = Array.IndexOf(categories, category);

                    for (int column = 0; column < categoryModels.Length; column++)
                    {
                        string modelPath = categoryModels[column];
                        string name = Path.GetFileNameWithoutExtension(modelPath);
                        string prefabPath = $"{Root}/{category}/Prefabs/{name}.prefab";
                        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                        GameObject instance = UnityEngine.Object.Instantiate(prefab);
                        instance.hideFlags = HideFlags.HideAndDontSave;
                        instance.transform.rotation = Quaternion.Euler(12f, -28f, 0f);
                        previewObjects.Add(instance);

                        Bounds bounds = CalculateBounds(instance);
                        float largestDimension = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                        if (largestDimension > 0.0001f)
                            instance.transform.localScale *= 1.45f / largestDimension;

                        bounds = CalculateBounds(instance);
                        Vector3 targetCenter = new Vector3((column - 1.5f) * spacing, (2.5f - row) * spacing, 0f);
                        instance.transform.position += targetCenter - bounds.center;
                    }
                }

                lightObject = new GameObject("Waste Preview Light") { hideFlags = HideFlags.HideAndDontSave };
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.35f;
                lightObject.transform.rotation = Quaternion.Euler(35f, -30f, 0f);

                cameraObject = new GameObject("Waste Preview Camera") { hideFlags = HideFlags.HideAndDontSave };
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 7.25f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.075f, 0.09f, 0.11f);
                cameraObject.transform.position = new Vector3(0f, 0f, -20f);
                cameraObject.transform.rotation = Quaternion.identity;

                renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = renderTexture;
                camera.Render();

                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = renderTexture;
                capture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                capture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                capture.Apply();
                RenderTexture.active = previous;

                string previewPath = Root + "/PREVIEW.png";
                File.WriteAllBytes(previewPath, capture.EncodeToPNG());
                AssetDatabase.ImportAsset(previewPath, ImportAssetOptions.ForceSynchronousImport);
            }
            finally
            {
                foreach (GameObject previewObject in previewObjects)
                    UnityEngine.Object.DestroyImmediate(previewObject);
                if (cameraObject != null)
                    UnityEngine.Object.DestroyImmediate(cameraObject);
                if (lightObject != null)
                    UnityEngine.Object.DestroyImmediate(lightObject);
                if (capture != null)
                    UnityEngine.Object.DestroyImmediate(capture);
                if (renderTexture != null)
                    UnityEngine.Object.DestroyImmediate(renderTexture);
                RenderSettings.ambientLight = previousAmbient;
            }
        }

        private static Bounds CalculateBounds(GameObject instance)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = renderers[0].bounds;
            for (int index = 1; index < renderers.Length; index++)
                bounds.Encapsulate(renderers[index].bounds);
            return bounds;
        }
    }
}
