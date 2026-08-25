using System;
using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Menu.Editor
{
    /// <summary>
    /// Menu sahnesinin Meshy modellerini VR icin optimize edip prefaba cevirir.
    /// Scripts/Editor/MeshyImporter ile ayni mantik, iki farkla: bu modeller
    /// dekor oldugu icin collider ve Rigidbody almaz (isin dugmelere gitmeli,
    /// modele takilmamali) ve prefablar Menu/Prefabs altina yazilir.
    ///
    /// Batch: -executeMethod Denizinyeri.Menu.Editor.MenuMeshyImporter.PrepareBatch
    /// </summary>
    public static class MenuMeshyImporter
    {
        private const string Root = "Assets/Denizinyeri/Menu";

        private readonly struct Item
        {
            public Item(string file, string prefab, float targetHeight, int maxTexture)
            {
                File = file;
                Prefab = prefab;
                TargetHeight = targetHeight;
                MaxTexture = maxTexture;
            }

            public string File { get; }
            public string Prefab { get; }

            /// <summary>Modelin sahnedeki gercek yuksekligi (metre).</summary>
            public float TargetHeight { get; }

            public int MaxTexture { get; }
        }

        private static readonly Item[] Items =
        {
            new("Meshy_menu_logo", "P_Menu_Kure", 0.62f, 1024),
            new("Meshy_menu_mascot", "P_Menu_Maskot", 1.05f, 1024),
            new("Meshy_menu_island", "P_Menu_Ada", 0.95f, 1024),
            new("Meshy_menu_sign", "P_Menu_Tabela", 1.45f, 512)
        };

        public static void PrepareBatch()
        {
            try
            {
                Prepare();
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Denizinyeri] Menu modeli hazirlama hatasi: " + exception);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
            }
        }

        public static void Prepare()
        {
            foreach (Item item in Items)
            {
                string fbxPath = $"{Root}/Models/{item.File}.fbx";
                string texturePath = $"{Root}/Models/{item.File}_BaseColor.png";

                if (AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath) == null)
                {
                    Debug.LogWarning("[Denizinyeri] Menu modeli bulunamadi, atlaniyor: " + fbxPath);
                    continue;
                }

                Texture2D texture = ImportTexture(texturePath, item.MaxTexture);
                ImportModel(fbxPath);

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                Material material = CreateMaterial(item.File, texture);

                var root = new GameObject(item.Prefab);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.transform.SetParent(root.transform, false);
                instance.transform.localPosition = Vector3.zero;

                int vertexCount = 0;
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    var materials = new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];
                    for (int index = 0; index < materials.Length; index++)
                        materials[index] = material;

                    renderer.sharedMaterials = materials;

                    MeshFilter filter = renderer.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null)
                        vertexCount += filter.sharedMesh.vertexCount;
                }

                // FBX'in kendi olcegi korunmali, uzerine yazilmaz: Meshy santimetre
                // birimi kullaniyor, dogrudan atama modeli 100 kat yanlis buyutuyor.
                Bounds bounds = CombinedBounds(root);
                if (bounds.size.y > 0.0001f)
                    instance.transform.localScale *= item.TargetHeight / bounds.size.y;

                // Tabani y=0'a, merkezi eksene otur.
                bounds = CombinedBounds(root);
                instance.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

                string prefabPath = $"{Root}/Prefabs/{item.Prefab}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                UnityEngine.Object.DestroyImmediate(root);

                Debug.Log($"[Denizinyeri] {item.Prefab} hazir — {vertexCount} vertex, doku {item.MaxTexture}px");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static Texture2D ImportTexture(string path, int maxSize)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.maxTextureSize != maxSize)
            {
                importer.maxTextureSize = maxSize;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void ImportModel(string path)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                return;

            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.optimizeMeshVertices = true;
            importer.optimizeMeshPolygons = true;
            importer.weldVertices = true;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.isReadable = false;

            // Menu sahnesi bake edilmiyor; UV2 uretmek import suresini uzatir.
            importer.generateSecondaryUV = false;
            importer.SaveAndReimport();
        }

        /// <summary>
        /// Modeller projenin ortak toon shader'ini kullanir; menu ile oyun
        /// sahneleri ayni gorsel dilde olsun diye. Meshy dokusu korunur —
        /// kure kitalarini, maskotun renklerini tasiyan sey o.
        /// </summary>
        private static Material CreateMaterial(string fileName, Texture2D texture)
        {
            var material = new Material(MenuToonMaterial.FindShader());
            material.SetColor("_BaseColor", Color.white);
            if (texture != null)
                material.SetTexture("_BaseMap", texture);

            if (MenuToonMaterial.IsToon(material))
            {
                // Menu nesneleri esya olcegindedir: GI kademelendirmesi ve
                // outline burada toon hissini veriyor.
                MenuToonMaterial.ApplyPalette(material, 0.55f, outline: true);
            }
            else
            {
                material.SetFloat("_Smoothness", 0.22f);
                material.SetFloat("_Metallic", 0f);
                Debug.LogWarning("[Denizinyeri] Toon shader bulunamadı, menü modelleri URP/Lit ile kuruldu.");
            }

            string path = $"{Root}/Materials/M_{fileName}.mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
            return AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static Bounds CombinedBounds(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(target.transform.position, Vector3.zero);

            Bounds bounds = renderers[0].bounds;
            for (int index = 1; index < renderers.Length; index++)
                bounds.Encapsulate(renderers[index].bounds);

            return bounds;
        }
    }
}
