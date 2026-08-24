using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Tools
{
    /// <summary>
    /// Organik ve evsel kategorileri icin eksik kutu ve atik prefablarini uretir.
    /// ClassroomBuilder.BuildBatch'ten farki: sahneye hic dokunmaz ve var olan
    /// malzemeleri silip yeniden yaratmaz, boylece GUID'ler korunur ve sahnedeki
    /// referanslar kopmaz.
    ///
    /// Menu:  Tools/Denizinyeri/Atik/Eksik Kutu ve Atiklari Uret
    /// Batch: -executeMethod Denizinyeri.Tools.RecyclingAssetBuilder.BuildBatch
    /// </summary>
    public static class RecyclingAssetBuilder
    {
        const string Root = "Assets/Denizinyeri";

        [MenuItem("Tools/Denizinyeri/Atik/Eksik Kutu ve Atiklari Uret", false, 20)]
        public static void BuildBatch()
        {
            EnsureFolder(Root + "/Meshes");
            EnsureFolder(Root + "/Prefabs");
            EnsureFolder(Root + "/Materials");

            var mats = Palette.Load();
            var created = new List<string>();

            // ---- Kutular ----
            created.Add(SaveIfMissing(
                "P_Kutu_Organik",
                () => MakeBin(mats.BinBrown, mats.LabelBrown, "Organik")));
            created.Add(SaveIfMissing(
                "P_Kutu_Evsel",
                () => MakeBin(mats.BinGray, mats.LabelGray, "Evsel")));

            // ---- Organik atiklar ----
            created.Add(SaveIfMissing("P_Cop_ElmaCopu", () => MakeAppleCore(mats)));
            created.Add(SaveIfMissing("P_Cop_MuzKabugu", () => MakeBananaPeel(mats)));

            // ---- Evsel atiklar ----
            created.Add(SaveIfMissing("P_Cop_Pecete", () => MakeNapkin(mats)));
            created.Add(SaveIfMissing("P_Cop_KirikSeramik", () => MakeCeramicShard(mats)));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            created.RemoveAll(string.IsNullOrEmpty);
            Debug.Log(created.Count == 0
                ? "[Denizinyeri] Yeni uretilecek varlik yok; hepsi zaten mevcut."
                : "[Denizinyeri] Uretilenler:\n   " + string.Join("\n   ", created));
        }

        // ==================================================================
        // Malzemeler — var olani yeniden kullanir, yoksa yaratir
        // ==================================================================

        sealed class Palette
        {
            public Material BinBrown, BinGray, LabelBrown, LabelGray;
            public Material Apple, AppleCore, Banana, Napkin, Ceramic, Stem;

            public static Palette Load()
            {
                var p = new Palette();

                Texture2D labelBrown = EnsureLabel("T_EtiketKahve", new Color(0.45f, 0.29f, 0.14f));
                Texture2D labelGray = EnsureLabel("T_EtiketGri", new Color(0.42f, 0.44f, 0.47f));

                p.BinBrown = Ensure("M_KutuKahve", new Color(0.42f, 0.27f, 0.13f), 0.22f);
                p.BinGray = Ensure("M_KutuGri", new Color(0.40f, 0.42f, 0.45f), 0.22f);
                p.LabelBrown = Ensure("M_EtiketKahve", Color.white, 0.25f, 0f, labelBrown);
                p.LabelGray = Ensure("M_EtiketGri", Color.white, 0.25f, 0f, labelGray);

                p.Apple = Ensure("M_Elma", new Color(0.72f, 0.16f, 0.14f), 0.34f);
                p.AppleCore = Ensure("M_ElmaIci", new Color(0.94f, 0.90f, 0.72f), 0.16f);
                p.Stem = Ensure("M_Sap", new Color(0.32f, 0.22f, 0.12f), 0.14f);
                p.Banana = Ensure("M_MuzKabugu", new Color(0.90f, 0.78f, 0.22f), 0.28f);
                p.Napkin = Ensure("M_Pecete", new Color(0.90f, 0.88f, 0.83f), 0.05f);
                p.Ceramic = Ensure("M_Seramik", new Color(0.88f, 0.86f, 0.80f), 0.55f);

                return p;
            }

            static Texture2D EnsureLabel(string name, Color background)
            {
                string path = Root + "/Textures/" + name + ".png";
                var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                return existing != null ? existing : TextureKit.BinLabel(name, background);
            }

            static Material Ensure(string name, Color color, float smoothness, float metallic = 0f, Texture2D tex = null)
            {
                string path = Root + "/Materials/" + name + ".mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null)
                    return existing;

                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
                if (tex != null)
                    m.SetTexture("_BaseMap", tex);

                AssetDatabase.CreateAsset(m, path);
                return AssetDatabase.LoadAssetAtPath<Material>(path);
            }
        }

        // ==================================================================
        // Prop yardimcisi — ClassroomBuilder'daki ile ayni mantik
        // ==================================================================

        enum Col { None, Mesh, Box, Convex }

        sealed class Prop
        {
            readonly List<MeshKit.Part> _parts = new();
            readonly List<Material> _mats = new();

            int Idx(Material m)
            {
                int i = _mats.IndexOf(m);
                if (i < 0) { _mats.Add(m); i = _mats.Count - 1; }
                return i;
            }

            public void Box(Vector3 center, Vector3 size, Material mat, float bevel = 0.008f,
                            float uv = 1f, Quaternion? rot = null)
            {
                _parts.Add(new MeshKit.Part(
                    MeshKit.Box(size, bevel, uv),
                    Matrix4x4.TRS(center, rot ?? Quaternion.identity, Vector3.one),
                    Idx(mat)));
            }

            public void Cyl(Vector3 center, float rBottom, float rTop, float height, int sides, Material mat,
                            Quaternion? rot = null)
            {
                _parts.Add(new MeshKit.Part(
                    MeshKit.Cylinder(rBottom, rTop, height, sides, true, true, 1f),
                    Matrix4x4.TRS(center, rot ?? Quaternion.identity, Vector3.one),
                    Idx(mat)));
            }

            public void Panel(Vector3 center, Vector2 size, Material mat, Quaternion? rot = null)
            {
                _parts.Add(new MeshKit.Part(
                    MeshKit.Panel(size),
                    Matrix4x4.TRS(center, rot ?? Quaternion.identity, Vector3.one),
                    Idx(mat)));
            }

            public void Ball(Vector3 center, float radius, Material mat, int seg = 12, int rings = 8,
                             Vector3? scale = null, Quaternion? rot = null)
            {
                _parts.Add(new MeshKit.Part(
                    MeshKit.Sphere(radius, seg, rings),
                    Matrix4x4.TRS(center, rot ?? Quaternion.identity, scale ?? Vector3.one),
                    Idx(mat)));
            }

            public GameObject Build(string name, Col collider = Col.Mesh)
            {
                var mesh = MeshKit.Combine("M_" + name, _parts, out List<int> used);
                foreach (var part in _parts)
                    Object.DestroyImmediate(part.Mesh);

                Unwrapping.GenerateSecondaryUVSet(mesh);

                string path = Root + "/Meshes/M_" + name + ".asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

                var go = new GameObject(name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;

                var materials = new Material[used.Count];
                for (int i = 0; i < used.Count; i++)
                    materials[i] = _mats[used[i]];
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;

                switch (collider)
                {
                    case Col.Mesh:
                        go.AddComponent<MeshCollider>().sharedMesh = mesh;
                        break;
                    case Col.Convex:
                        var mc = go.AddComponent<MeshCollider>();
                        mc.sharedMesh = mesh;
                        mc.convex = true;
                        break;
                    case Col.Box:
                        var bc = go.AddComponent<BoxCollider>();
                        bc.center = mesh.bounds.center;
                        bc.size = mesh.bounds.size;
                        break;
                }

                return go;
            }
        }

        // ==================================================================
        // Geometri
        // ==================================================================

        /// <summary>ClassroomBuilder'daki kutu ile ayni olculer — dizide tutarli dursun.</summary>
        static GameObject MakeBin(Material body, Material label, string suffix)
        {
            var p = new Prop();
            p.Cyl(new Vector3(0f, 0.30f, 0f), 0.20f, 0.245f, 0.60f, 14, body);
            p.Cyl(new Vector3(0f, 0.615f, 0f), 0.255f, 0.255f, 0.04f, 14, body);
            p.Cyl(new Vector3(0f, 0.655f, 0f), 0.250f, 0.235f, 0.05f, 14, body);
            p.Box(new Vector3(0f, 0.682f, 0f), new Vector3(0.26f, 0.02f, 0.075f), DarkPlastic(), 0.005f);
            p.Box(new Vector3(0f, 0.36f, 0.214f), new Vector3(0.17f, 0.17f, 0.012f), body, 0.004f);
            p.Panel(new Vector3(0f, 0.36f, 0.2225f), new Vector2(0.19f, 0.19f), label);
            p.Cyl(new Vector3(0f, 0.02f, 0f), 0.19f, 0.19f, 0.03f, 14, DarkPlastic());
            return p.Build("Kutu_" + suffix, Col.Mesh);
        }

        /// <summary>Yenmis elma: ustte ve altta kirmizi kabuk, ortada daralan ic.</summary>
        static GameObject MakeAppleCore(Palette m)
        {
            var p = new Prop();
            p.Ball(new Vector3(0f, 0.052f, 0f), 0.038f, m.Apple, 10, 6, new Vector3(1f, 0.62f, 1f));
            p.Ball(new Vector3(0f, -0.020f, 0f), 0.038f, m.Apple, 10, 6, new Vector3(1f, 0.70f, 1f));
            p.Cyl(new Vector3(0f, 0.018f, 0f), 0.017f, 0.017f, 0.055f, 8, m.AppleCore);
            p.Cyl(new Vector3(0f, 0.088f, 0f), 0.004f, 0.004f, 0.030f, 5, m.Stem,
                  Quaternion.Euler(0f, 0f, 12f));
            return p.Build("Cop_ElmaCopu", Col.Convex);
        }

        /// <summary>Muz kabugu: merkezden disa acilan uc yassi dilim.</summary>
        static GameObject MakeBananaPeel(Palette m)
        {
            var p = new Prop();
            p.Ball(new Vector3(0f, 0.012f, 0f), 0.030f, m.Banana, 8, 5, new Vector3(1f, 0.45f, 1f));
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120f;
                var rot = Quaternion.Euler(0f, angle, 18f);
                Vector3 offset = rot * new Vector3(0.055f, 0.004f, 0f);
                p.Box(offset + new Vector3(0f, 0.010f, 0f), new Vector3(0.115f, 0.014f, 0.042f),
                      m.Banana, 0.006f, 1f, rot);
            }
            return p.Build("Cop_MuzKabugu", Col.Convex);
        }

        /// <summary>Burusuk pecete: ic ice gecmis birkac yassi kure.</summary>
        static GameObject MakeNapkin(Palette m)
        {
            var p = new Prop();
            var rnd = new System.Random(17);
            for (int i = 0; i < 4; i++)
            {
                var offset = new Vector3(
                    (float)rnd.NextDouble() - 0.5f,
                    (float)rnd.NextDouble() * 0.4f,
                    (float)rnd.NextDouble() - 0.5f) * 0.045f;
                p.Ball(offset, 0.036f + (float)rnd.NextDouble() * 0.010f, m.Napkin, 7, 5,
                       new Vector3(1f, 0.68f, 1f));
            }
            return p.Build("Cop_Pecete", Col.Convex);
        }

        /// <summary>Kirik seramik: farkli acilarda duran uc yassi parca.</summary>
        static GameObject MakeCeramicShard(Palette m)
        {
            var p = new Prop();
            p.Box(new Vector3(0f, 0.010f, 0f), new Vector3(0.105f, 0.014f, 0.072f), m.Ceramic, 0.004f,
                  1f, Quaternion.Euler(0f, 12f, 0f));
            p.Box(new Vector3(0.038f, 0.026f, 0.024f), new Vector3(0.068f, 0.012f, 0.050f), m.Ceramic, 0.004f,
                  1f, Quaternion.Euler(8f, -34f, 14f));
            p.Box(new Vector3(-0.034f, 0.024f, -0.020f), new Vector3(0.056f, 0.012f, 0.044f), m.Ceramic, 0.004f,
                  1f, Quaternion.Euler(-6f, 52f, -11f));
            return p.Build("Cop_KirikSeramik", Col.Convex);
        }

        // ==================================================================
        // Yardimcilar
        // ==================================================================

        static Material _darkPlastic;

        static Material DarkPlastic()
        {
            if (_darkPlastic == null)
                _darkPlastic = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/M_PlastikKoyu.mat");
            return _darkPlastic;
        }

        static string SaveIfMissing(string prefabName, System.Func<GameObject> factory)
        {
            string path = Root + "/Prefabs/" + prefabName + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                return null;

            GameObject go = factory();
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return path;
        }

        static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'),
                                           System.IO.Path.GetFileName(path));
        }
    }
}
