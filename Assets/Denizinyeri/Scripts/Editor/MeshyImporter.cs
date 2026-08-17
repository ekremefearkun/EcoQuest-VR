using System;
using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Tools
{
    /// <summary>
    /// Meshy ile uretilen FBX modelleri VR icin optimize ederek ice alir ve
    /// Assets/Denizinyeri/Prefabs altinda kullanima hazir prefab uretir.
    /// Menu: Tools > Denizinyeri > Meshy Modellerini Hazirla
    /// </summary>
    public static class MeshyImporter
    {
        const string Root = "Assets/Denizinyeri";

        struct Item
        {
            public string File;        // Models/ icindeki dosya adi (uzantisiz)
            public string Prefab;      // uretilecek prefab adi
            public float TargetHeight; // gercek dunya yuksekligi (metre)
            public bool Grabbable;     // VR'da tutulabilir mi
            public int MaxTexture;     // doku ust siniri

            public Item(string file, string prefab, float h, bool grabbable, int maxTex)
            {
                File = file; Prefab = prefab; TargetHeight = h; Grabbable = grabbable; MaxTexture = maxTex;
            }
        }

        static readonly Item[] Items =
        {
            new Item("Meshy_plant",    "P_Meshy_Saksi",    0.62f, false, 1024),
            new Item("Meshy_globe",    "P_Meshy_Kure",     0.34f, true,  512),
            new Item("Meshy_backpack", "P_Meshy_Canta",    0.46f, true,  1024),
            new Item("Meshy_bottle",   "P_Meshy_PetSise",  0.24f, true,  512)
        };

        [MenuItem("Tools/Denizinyeri/Meshy Modellerini Hazirla", false, 10)]
        public static void PrepareMenu() => Prepare();

        public static void PrepareBatch()
        {
            try
            {
                Prepare();
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[Denizinyeri] Meshy hazirlama hatasi: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        public static void Prepare()
        {
            foreach (var item in Items)
            {
                string fbxPath = $"{Root}/Models/{item.File}.fbx";
                string texPath = $"{Root}/Models/{item.File}_BaseColor.png";

                if (AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath) == null)
                {
                    Debug.LogWarning("[Denizinyeri] Model bulunamadi, atlaniyor: " + fbxPath);
                    continue;
                }

                // --- Doku: VR icin kucult ---
                var texImp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (texImp != null && texImp.maxTextureSize != item.MaxTexture)
                {
                    texImp.maxTextureSize = item.MaxTexture;
                    texImp.mipmapEnabled = true;
                    texImp.anisoLevel = 4;
                    texImp.textureCompression = TextureImporterCompression.Compressed;
                    texImp.SaveAndReimport();
                }
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

                // --- Model: kendi malzememizi kullanacagiz, mesh'i optimize et ---
                var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (imp != null)
                {
                    imp.materialImportMode = ModelImporterMaterialImportMode.None;
                    imp.importAnimation = false;
                    imp.importCameras = false;
                    imp.importLights = false;
                    imp.importBlendShapes = false;
                    imp.optimizeMeshVertices = true;
                    imp.optimizeMeshPolygons = true;
                    imp.weldVertices = true;
                    imp.meshCompression = ModelImporterMeshCompression.Medium;
                    imp.isReadable = false;
                    imp.generateSecondaryUV = true;   // lightmap UV
                    imp.SaveAndReimport();
                }

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);

                // --- Malzeme ---
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Smoothness", 0.18f);
                mat.SetFloat("_Metallic", 0f);
                if (tex != null) mat.SetTexture("_BaseMap", tex);
                string matPath = $"{Root}/Materials/M_{item.File}.mat";
                AssetDatabase.DeleteAsset(matPath);
                AssetDatabase.CreateAsset(mat, matPath);
                mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

                // --- Prefab: kok bos obje, model altinda olceklenip tabana oturtulur ---
                var go = new GameObject(item.Prefab);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.transform.SetParent(go.transform, false);
                inst.transform.localPosition = Vector3.zero;

                int verts = 0;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                {
                    var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                    r.sharedMaterials = mats;

                    var mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null) verts += mf.sharedMesh.vertexCount;
                }

                // Gercek dunya olcegine getir (kok 1:1 kalir, model olceklenir).
                // FBX'in kendi olcegi (Meshy cm birimi kullanir) korunmali, uzerine carpilir.
                var bounds = CombinedBounds(go);
                if (bounds.size.y > 0.0001f)
                    inst.transform.localScale *= item.TargetHeight / bounds.size.y;

                // Tabani y=0'a, merkezi eksene otur
                bounds = CombinedBounds(go);
                inst.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

                var final = CombinedBounds(go);
                var col = go.AddComponent<BoxCollider>();
                col.center = final.center;
                col.size = final.size;

                if (item.Grabbable)
                {
                    var rb = go.AddComponent<Rigidbody>();
                    rb.mass = 0.3f;
                    var grabType = FindXrType("XRGrabInteractable");
                    if (grabType != null) go.AddComponent(grabType);
                }

                string prefabPath = $"{Root}/Prefabs/{item.Prefab}.prefab";
                PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                UnityEngine.Object.DestroyImmediate(go);

                Debug.Log($"[Denizinyeri] {item.Prefab} hazir - {verts} vertex, doku {item.MaxTexture}px");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static Bounds CombinedBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        static Type FindXrType(string simpleName)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!asm.GetName().Name.StartsWith("Unity.XR")) continue;
                Type[] types;
                try { types = asm.GetTypes(); }
                catch { continue; }
                foreach (var t in types)
                    if (t.Name == simpleName) return t;
            }
            return null;
        }
    }
}
