using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Denizinyeri.Tools
{
    /// <summary>
    /// "Denizinyeri" sinif levelini bastan sona uretir:
    /// dokular -> malzemeler -> mesh'ler -> prefablar -> sahne.
    /// Batch: -executeMethod Denizinyeri.Tools.ClassroomBuilder.BuildBatch
    /// Uretilen her dosya Assets/Denizinyeri altinda kalir.
    /// </summary>
    public static class ClassroomBuilder
    {
        const string Root = "Assets/Denizinyeri";
        const string ScenePath = Root + "/Scenes/DenizSinif.unity";

        // Oda olculeri (metre)
        const float RoomW = 9.0f;    // X ic genislik
        const float RoomD = 7.2f;    // Z ic derinlik
        const float RoomH = 3.2f;    // tavan yuksekligi
        const float WallT = 0.15f;   // duvar kalinligi

        static Mats _m;

        // ==================================================================
        // NOT: Bu araclarin Tools menusu girisleri bilerek kaldirildi.
        // BuildAll() sahneyi bastan kurar, yani sahnede elle yapilan
        // duzenlemeleri (silinen objeler dahil) geri alir. Yanlislikla
        // tiklanmasin diye araclar yalnizca komut satirindan calisir:
        //
        //   Unity.exe -batchmode -projectPath <proje>
        //     -executeMethod Denizinyeri.Tools.ClassroomBuilder.BuildBatch
        //
        // Ayni sekilde: BakeBatch, RefreshTexturesBatch,
        // MeshyImporter.PrepareBatch, ClassroomPreview.CaptureBatch
        // ==================================================================

        /// <summary>
        /// Sadece doku PNG'lerini yeniden uretir. Malzemelere ve sahneye dokunmaz;
        /// dosya yollari ayni kaldigi icin GUID'ler korunur, sahnedeki referanslar bozulmaz.
        /// </summary>
        public static void RefreshTextures()
        {
            Directory.CreateDirectory(Root + "/Textures");
            GenerateTextures();
            AssetDatabase.Refresh();
            Debug.Log("[Denizinyeri] Dokular yenilendi (sahneye dokunulmadi).");
        }

        public static void RefreshTexturesBatch()
        {
            try
            {
                RefreshTextures();
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[Denizinyeri] Doku yenileme hatasi: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        /// <summary>Tum dokulari uretir; hem ilk kurulum hem de RefreshTextures bunu kullanir.</summary>
        static void GenerateTextures()
        {
            TextureKit.FloorTile("T_ZeminKaro");
            TextureKit.Wood("T_AhsapAcik", new Color(0.82f, 0.66f, 0.45f), new Color(0.66f, 0.48f, 0.30f));
            TextureKit.Wood("T_AhsapKoyu", new Color(0.52f, 0.36f, 0.23f), new Color(0.36f, 0.24f, 0.15f));
            TextureKit.WallPaint("T_DuvarBoya", new Color(0.88f, 0.87f, 0.82f));
            TextureKit.WallPaint("T_Lambri", new Color(0.55f, 0.66f, 0.62f));
            TextureKit.Chalkboard("T_KaraTahta");
            TextureKit.BinLabel("T_EtiketMavi", new Color(0.16f, 0.38f, 0.72f));
            TextureKit.BinLabel("T_EtiketSari", new Color(0.93f, 0.72f, 0.13f));
            TextureKit.BinLabel("T_EtiketYesil", new Color(0.20f, 0.55f, 0.28f));
            TextureKit.BinLabel("T_EtiketKirmizi", new Color(0.74f, 0.24f, 0.20f));
            TextureKit.Poster("T_PosterA", new Color(0.96f, 0.95f, 0.90f), new Color(0.16f, 0.52f, 0.30f), 0);
            TextureKit.Poster("T_PosterB", new Color(0.97f, 0.96f, 0.93f), new Color(0.20f, 0.24f, 0.30f), 1);
            TextureKit.Poster("T_PosterC", new Color(0.90f, 0.94f, 0.97f), new Color(0.18f, 0.36f, 0.56f), 2);
            TextureKit.SignBoard("T_Tabela");
        }

        /// <summary>
        /// Sahnenin isigini bake eder. Statik geometri lightmap'e, dinamik nesneler
        /// isik problarina baglanir; VR'da calisma zamani isik maliyeti neredeyse sifira iner.
        /// </summary>
        public static void BakeLighting()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            string sPath = Root + "/Settings/DenizSinif_Lighting.lighting";
            Directory.CreateDirectory(Root + "/Settings");
            var s = new LightingSettings { name = "DenizSinif Lighting" };
            s.autoGenerate = false;
            s.bakedGI = true;
            s.realtimeGI = false;
            s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            s.mixedBakeMode = MixedLightingMode.Shadowmask;
            s.lightmapMaxSize = 2048;
            s.lightmapResolution = 20f;
            s.lightmapPadding = 8;
            s.directSampleCount = 64;
            s.indirectSampleCount = 512;
            s.environmentSampleCount = 512;
            s.maxBounces = 2;
            s.ao = true;
            s.aoMaxDistance = 0.7f;
            s.filteringMode = LightingSettings.FilterMode.Auto;

            AssetDatabase.DeleteAsset(sPath);
            AssetDatabase.CreateAsset(s, sPath);
            Lightmapping.lightingSettings = AssetDatabase.LoadAssetAtPath<LightingSettings>(sPath);

            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                l.lightmapBakeType = l.type == LightType.Directional
                    ? LightmapBakeType.Mixed     // dinamik nesneler de gunes isigi alsin
                    : LightmapBakeType.Baked;    // tavan lambalari tamamen bake

            Lightmapping.Bake();
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void BakeBatch()
        {
            try
            {
                BakeLighting();
                Debug.Log("[Denizinyeri] Isik bake tamamlandi.");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[Denizinyeri] Bake hatasi: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        /// <summary>Batch mode icin giris noktasi (-executeMethod).</summary>
        public static void BuildBatch()
        {
            try
            {
                BuildAll();
                Debug.Log("[Denizinyeri] Sinif uretildi: " + ScenePath);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[Denizinyeri] Uretim hatasi: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // ==================================================================
        // Ana akis
        // ==================================================================
        public static void BuildAll()
        {
            EnsureFolders();
            _m = Mats.CreateAll();
            AssetDatabase.SaveAssets();

            BuildPrefabs();
            AssetDatabase.SaveAssets();

            BuildScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void EnsureFolders()
        {
            foreach (var d in new[] { "Scenes", "Scripts", "Materials", "Meshes", "Prefabs", "Textures", "Models" })
                Directory.CreateDirectory(Root + "/" + d);
            AssetDatabase.Refresh();
        }

        // ==================================================================
        // Malzemeler
        // ==================================================================
        class Mats
        {
            public Material Floor, Wall, Wainscot, Ceiling, Baseboard;
            public Material WoodLight, WoodDark, WoodWarm;
            public Material Metal, MetalDark, MetalWhite;
            public Material Board, BoardFrame, Chalk;
            public Material Glass, WindowFrame, Curtain;
            public Material Plastic, PlasticDark;
            public Material BinBlue, BinYellow, BinGreen, BinRed;
            public Material LabelBlue, LabelYellow, LabelGreen, LabelRed;
            public Material LampBody, LampGlow;
            public Material PosterA, PosterB, PosterC, Sign;
            public Material Leaf, Pot, Paper, CanBody, BottlePlastic, Carton;
            public Material ClockFace, ClockHand;
            public Material[] Books;

            public static Mats CreateAll()
            {
                var t = new Mats();

                GenerateTextures();
                var texFloor = Tex("T_ZeminKaro");
                var texWoodL = Tex("T_AhsapAcik");
                var texWoodD = Tex("T_AhsapKoyu");
                var texWall = Tex("T_DuvarBoya");
                var texWains = Tex("T_Lambri");
                var texBoard = Tex("T_KaraTahta");

                // Not: parlaklik (smoothness) bilerek dusuk tutuldu; yuksek degerlerde
                // yatay yuzeyler gokyuzu yansimasini toplayip dokuyu yikiyor.
                t.Floor = Make("M_Zemin", new Color(1f, 1f, 1f), 0.06f, 0f, texFloor, 1f);
                t.Wall = Make("M_Duvar", Color.white, 0.04f, 0f, texWall, 2f);
                t.Wainscot = Make("M_Lambri", Color.white, 0.08f, 0f, texWains, 2f);
                t.Ceiling = Make("M_Tavan", new Color(0.93f, 0.93f, 0.91f), 0.03f);
                t.Baseboard = Make("M_Supurgelik", new Color(0.80f, 0.79f, 0.74f), 0.10f);

                t.WoodLight = Make("M_AhsapAcik", Color.white, 0.10f, 0f, texWoodL, 1.2f);
                t.WoodWarm = Make("M_AhsapOrta", new Color(0.86f, 0.72f, 0.52f), 0.10f, 0f, texWoodL, 0.8f);
                t.WoodDark = Make("M_AhsapKoyu", Color.white, 0.09f, 0f, texWoodD, 1.0f);

                t.Metal = Make("M_Metal", new Color(0.62f, 0.64f, 0.66f), 0.45f, 0.80f);
                t.MetalDark = Make("M_MetalKoyu", new Color(0.24f, 0.25f, 0.27f), 0.38f, 0.65f);
                t.MetalWhite = Make("M_MetalBeyaz", new Color(0.90f, 0.91f, 0.90f), 0.28f, 0.20f);

                t.Board = Make("M_TahtaYuzey", Color.white, 0.12f, 0f, texBoard, 1f);
                t.BoardFrame = Make("M_TahtaCerceve", Color.white, 0.10f, 0f, texWoodD, 1.0f);
                t.Chalk = Make("M_Tebesir", new Color(0.95f, 0.95f, 0.92f), 0.06f);

                t.Glass = MakeGlass("M_Cam", new Color(0.72f, 0.84f, 0.88f, 0.22f));
                t.WindowFrame = Make("M_PencereCerceve", new Color(0.92f, 0.92f, 0.90f), 0.20f);
                t.Curtain = Make("M_Perde", new Color(0.90f, 0.86f, 0.74f), 0.06f);

                t.Plastic = Make("M_Plastik", new Color(0.85f, 0.86f, 0.86f), 0.20f);
                t.PlasticDark = Make("M_PlastikKoyu", new Color(0.16f, 0.17f, 0.18f), 0.18f);

                t.BinBlue = Make("M_KutuMavi", new Color(0.16f, 0.38f, 0.72f), 0.22f);
                t.BinYellow = Make("M_KutuSari", new Color(0.93f, 0.72f, 0.13f), 0.22f);
                t.BinGreen = Make("M_KutuYesil", new Color(0.20f, 0.55f, 0.28f), 0.22f);
                t.BinRed = Make("M_KutuKirmizi", new Color(0.74f, 0.24f, 0.20f), 0.22f);

                t.LabelBlue = Make("M_EtiketMavi", Color.white, 0.25f, 0f, Tex("T_EtiketMavi"), 1f);
                t.LabelYellow = Make("M_EtiketSari", Color.white, 0.25f, 0f, Tex("T_EtiketSari"), 1f);
                t.LabelGreen = Make("M_EtiketYesil", Color.white, 0.25f, 0f, Tex("T_EtiketYesil"), 1f);
                t.LabelRed = Make("M_EtiketKirmizi", Color.white, 0.25f, 0f, Tex("T_EtiketKirmizi"), 1f);

                t.LampBody = Make("M_LambaGovde", new Color(0.70f, 0.72f, 0.75f), 0.40f, 0.35f);
                t.LampGlow = MakeEmissive("M_LambaIsik", new Color(0.97f, 0.97f, 0.94f), new Color(1f, 0.97f, 0.88f) * 1.35f);

                t.PosterA = Make("M_PosterA", Color.white, 0.10f, 0f, Tex("T_PosterA"), 1f);
                t.PosterB = Make("M_PosterB", Color.white, 0.10f, 0f, Tex("T_PosterB"), 1f);
                t.PosterC = Make("M_PosterC", Color.white, 0.10f, 0f, Tex("T_PosterC"), 1f);
                t.Sign = Make("M_Tabela", Color.white, 0.12f, 0f, Tex("T_Tabela"), 1f);

                t.Leaf = Make("M_Yaprak", new Color(0.30f, 0.52f, 0.24f), 0.18f);
                t.Pot = Make("M_Saksi", new Color(0.72f, 0.38f, 0.26f), 0.18f);
                t.Paper = Make("M_Kagit", new Color(0.94f, 0.93f, 0.89f), 0.06f);
                t.CanBody = Make("M_TenekeKutu", new Color(0.80f, 0.82f, 0.84f), 0.62f, 0.90f);
                t.BottlePlastic = MakeGlass("M_PetSise", new Color(0.72f, 0.86f, 0.80f, 0.45f));
                t.Carton = Make("M_Karton", new Color(0.86f, 0.78f, 0.62f), 0.08f);

                t.ClockFace = Make("M_SaatKadran", new Color(0.96f, 0.96f, 0.94f), 0.20f);
                t.ClockHand = Make("M_SaatIbre", new Color(0.12f, 0.12f, 0.14f), 0.30f);

                Color[] bookCols =
                {
                    new Color(0.72f, 0.24f, 0.22f), new Color(0.20f, 0.40f, 0.62f),
                    new Color(0.86f, 0.68f, 0.22f), new Color(0.25f, 0.50f, 0.32f),
                    new Color(0.45f, 0.28f, 0.52f), new Color(0.80f, 0.45f, 0.20f)
                };
                t.Books = new Material[bookCols.Length];
                for (int i = 0; i < bookCols.Length; i++)
                    t.Books[i] = Make("M_Kitap" + (i + 1), bookCols[i], 0.22f);

                return t;
            }

            static Texture2D Tex(string name)
                => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + name + ".png");

            static Material Make(string name, Color c, float smooth, float metal = 0f, Texture2D tex = null, float tiling = 1f)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", metal);
                if (tex != null)
                {
                    m.SetTexture("_BaseMap", tex);
                    m.SetTextureScale("_BaseMap", new Vector2(tiling, tiling));
                }
                return SaveMat(m, name);
            }

            static Material MakeGlass(string name, Color c)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", 0.92f);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
                return SaveMat(m, name);
            }

            static Material MakeEmissive(string name, Color baseCol, Color emission)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", baseCol);
                m.SetFloat("_Smoothness", 0.5f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                return SaveMat(m, name);
            }

            static Material SaveMat(Material m, string name)
            {
                string path = Root + "/Materials/" + name + ".mat";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(m, path);
                return AssetDatabase.LoadAssetAtPath<Material>(path);
            }
        }

        // ==================================================================
        // Prop yardimcisi: parcalari toplayip tek mesh + coklu malzeme uretir
        // ==================================================================
        enum Col { None, Mesh, Box, Convex }

        class Prop
        {
            readonly List<MeshKit.Part> _parts = new List<MeshKit.Part>();
            readonly List<Material> _mats = new List<Material>();

            int Idx(Material m)
            {
                int i = _mats.IndexOf(m);
                if (i < 0) { _mats.Add(m); i = _mats.Count - 1; }
                return i;
            }

            public void Box(Vector3 center, Vector3 size, Material mat, float bevel = 0.008f,
                            float uv = 1f, Quaternion? rot = null)
            {
                var mesh = MeshKit.Box(size, bevel, uv);
                _parts.Add(new MeshKit.Part(mesh, Matrix4x4.TRS(center, rot ?? Quaternion.identity, Vector3.one), Idx(mat)));
            }

            public void Cyl(Vector3 center, float rBottom, float rTop, float height, int sides, Material mat,
                            Quaternion? rot = null, float uv = 1f, bool capBottom = true, bool capTop = true)
            {
                var mesh = MeshKit.Cylinder(rBottom, rTop, height, sides, capBottom, capTop, uv);
                _parts.Add(new MeshKit.Part(mesh, Matrix4x4.TRS(center, rot ?? Quaternion.identity, Vector3.one), Idx(mat)));
            }

            /// <summary>Dokunun tam oturmasi gereken duz yuzey (afis, tahta, etiket).</summary>
            public void Panel(Vector3 center, Vector2 size, Material mat, Quaternion? rot = null)
            {
                var mesh = MeshKit.Panel(size);
                _parts.Add(new MeshKit.Part(mesh, Matrix4x4.TRS(center, rot ?? Quaternion.identity, Vector3.one), Idx(mat)));
            }

            public void Ball(Vector3 center, float radius, Material mat, int seg = 12, int rings = 8, Vector3? scale = null)
            {
                var mesh = MeshKit.Sphere(radius, seg, rings);
                _parts.Add(new MeshKit.Part(mesh, Matrix4x4.TRS(center, Quaternion.identity, scale ?? Vector3.one), Idx(mat)));
            }

            public GameObject Build(string name, Col collider = Col.Mesh)
            {
                List<int> used;
                var mesh = MeshKit.Combine("M_" + name, _parts, out used);
                foreach (var p in _parts) UnityEngine.Object.DestroyImmediate(p.Mesh);

                // Isik bake'i icin ikincil UV seti sart
                Unwrapping.GenerateSecondaryUVSet(mesh);

                string path = Root + "/Meshes/M_" + name + ".asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

                var go = new GameObject(name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var arr = new Material[used.Count];
                for (int i = 0; i < used.Count; i++) arr[i] = _mats[used[i]];
                mr.sharedMaterials = arr;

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

        static GameObject SavePrefab(GameObject go, string name)
        {
            string path = Root + "/Prefabs/" + name + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        // ==================================================================
        // Prefab uretimi
        // ==================================================================
        static Dictionary<string, GameObject> _pf;

        static void BuildPrefabs()
        {
            _pf = new Dictionary<string, GameObject>();

            Add("Sira", MakeStudentDesk());
            Add("Sandalye", MakeChair());
            Add("OgretmenMasasi", MakeTeacherDesk());
            Add("OgretmenSandalyesi", MakeTeacherChair());
            Add("KaraTahta", MakeChalkboard());
            Add("Pencere", MakeWindow());
            Add("Kapi", MakeDoor());
            Add("Dolap", MakeCabinet());
            Add("Kitaplik", MakeShelf());
            Add("TavanLambasi", MakeCeilingLamp());
            Add("Kalorifer", MakeRadiator());
            Add("DuvarSaati", MakeClock());
            Add("Saksi", MakePlant());
            Add("PanoTabela", MakeBinSign());
            Add("Cop_Kagit", MakePaperBall());
            Add("Cop_Sise", MakeBottle());
            Add("Cop_TenekeKutu", MakeCan());
            Add("Cop_Karton", MakeCarton());

            Add("Kutu_Kagit", MakeBin(_m.BinBlue, _m.LabelBlue, "Kagit"));
            Add("Kutu_Plastik", MakeBin(_m.BinYellow, _m.LabelYellow, "Plastik"));
            Add("Kutu_Cam", MakeBin(_m.BinGreen, _m.LabelGreen, "Cam"));
            Add("Kutu_Metal", MakeBin(_m.BinRed, _m.LabelRed, "Metal"));

            void Add(string name, GameObject go) => _pf[name] = SavePrefab(go, "P_" + name);
        }

        // ---------- Mobilya ----------
        static GameObject MakeStudentDesk()
        {
            var p = new Prop();
            // Tabla ve on siperlik
            p.Box(new Vector3(0f, 0.745f, 0f), new Vector3(0.72f, 0.035f, 0.50f), _m.WoodLight, 0.012f, 1.2f);
            p.Box(new Vector3(0f, 0.70f, 0.245f), new Vector3(0.72f, 0.085f, 0.02f), _m.WoodLight, 0.006f, 1.2f);
            // Alt kitap rafi
            p.Box(new Vector3(0f, 0.52f, -0.02f), new Vector3(0.62f, 0.018f, 0.36f), _m.WoodLight, 0.006f, 1.2f);
            p.Box(new Vector3(0f, 0.56f, -0.20f), new Vector3(0.62f, 0.10f, 0.018f), _m.WoodLight, 0.006f, 1.2f);
            // Ayaklar + baglantilar
            float lx = 0.315f, lz = 0.20f;
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sz in new[] { -1f, 1f })
                    p.Cyl(new Vector3(sx * lx, 0.365f, sz * lz), 0.017f, 0.017f, 0.73f, 8, _m.Metal);
                p.Box(new Vector3(sx * lx, 0.10f, 0f), new Vector3(0.028f, 0.028f, 0.42f), _m.Metal, 0.004f);
                p.Box(new Vector3(sx * lx, 0.505f, 0f), new Vector3(0.026f, 0.026f, 0.42f), _m.Metal, 0.004f);
            }
            p.Box(new Vector3(0f, 0.71f, -0.20f), new Vector3(0.64f, 0.026f, 0.026f), _m.Metal, 0.004f);
            return p.Build("Sira");
        }

        static GameObject MakeChair()
        {
            var p = new Prop();
            p.Box(new Vector3(0f, 0.445f, 0f), new Vector3(0.42f, 0.028f, 0.40f), _m.WoodLight, 0.010f, 1.4f);
            p.Box(new Vector3(0f, 0.735f, -0.185f), new Vector3(0.40f, 0.26f, 0.026f), _m.WoodLight, 0.010f, 1.4f,
                  Quaternion.Euler(-8f, 0f, 0f));
            float sx0 = 0.175f, sz0 = 0.165f;
            // On ayaklar
            foreach (float sx in new[] { -1f, 1f })
                p.Cyl(new Vector3(sx * sx0, 0.222f, sz0), 0.015f, 0.015f, 0.445f, 8, _m.Metal);
            // Arka ayaklar sirtliga kadar uzanir
            foreach (float sx in new[] { -1f, 1f })
                p.Cyl(new Vector3(sx * sx0, 0.43f, -sz0), 0.015f, 0.015f, 0.86f, 8, _m.Metal);
            // Ayak baglantilari
            p.Box(new Vector3(0f, 0.14f, sz0), new Vector3(0.35f, 0.022f, 0.022f), _m.Metal, 0.004f);
            p.Box(new Vector3(0f, 0.14f, -sz0), new Vector3(0.35f, 0.022f, 0.022f), _m.Metal, 0.004f);
            foreach (float sx in new[] { -1f, 1f })
                p.Box(new Vector3(sx * sx0, 0.14f, 0f), new Vector3(0.022f, 0.022f, 0.33f), _m.Metal, 0.004f);
            return p.Build("Sandalye");
        }

        static GameObject MakeTeacherDesk()
        {
            var p = new Prop();
            p.Box(new Vector3(0f, 0.755f, 0f), new Vector3(1.60f, 0.05f, 0.76f), _m.WoodWarm, 0.014f, 0.9f);
            // Yan paneller
            foreach (float sx in new[] { -1f, 1f })
                p.Box(new Vector3(sx * 0.775f, 0.365f, 0f), new Vector3(0.045f, 0.73f, 0.72f), _m.WoodDark, 0.010f, 1f);
            // On kapama paneli
            p.Box(new Vector3(0f, 0.50f, -0.345f), new Vector3(1.50f, 0.46f, 0.03f), _m.WoodDark, 0.008f, 1f);
            // Cekmece blogu
            p.Box(new Vector3(0.45f, 0.42f, 0.02f), new Vector3(0.60f, 0.62f, 0.66f), _m.WoodDark, 0.010f, 1f);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.19f + i * 0.21f;
                p.Box(new Vector3(0.45f, y, -0.315f), new Vector3(0.55f, 0.17f, 0.02f), _m.WoodWarm, 0.006f, 1f);
                p.Box(new Vector3(0.45f, y, -0.335f), new Vector3(0.16f, 0.02f, 0.025f), _m.Metal, 0.004f);
            }
            return p.Build("OgretmenMasasi");
        }

        static GameObject MakeTeacherChair()
        {
            var p = new Prop();
            p.Box(new Vector3(0f, 0.47f, 0f), new Vector3(0.46f, 0.06f, 0.44f), _m.PlasticDark, 0.014f);
            p.Box(new Vector3(0f, 0.78f, -0.20f), new Vector3(0.44f, 0.40f, 0.05f), _m.PlasticDark, 0.014f,
                  1f, Quaternion.Euler(-10f, 0f, 0f));
            p.Cyl(new Vector3(0f, 0.28f, 0f), 0.035f, 0.035f, 0.34f, 10, _m.Metal);
            p.Cyl(new Vector3(0f, 0.055f, 0f), 0.10f, 0.06f, 0.05f, 10, _m.MetalDark);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * 2f * i / 5f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                p.Box(dir * 0.16f + new Vector3(0f, 0.055f, 0f), new Vector3(0.26f, 0.035f, 0.05f), _m.MetalDark, 0.008f,
                      1f, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f));
                p.Cyl(dir * 0.28f + new Vector3(0f, 0.028f, 0f), 0.028f, 0.028f, 0.03f, 8, _m.PlasticDark,
                      Quaternion.Euler(0f, 0f, 90f));
            }
            return p.Build("OgretmenSandalyesi");
        }

        static GameObject MakeCabinet()
        {
            var p = new Prop();
            const float w = 1.60f, h = 1.90f, d = 0.42f;
            p.Box(new Vector3(0f, h * 0.5f, -d * 0.5f + 0.01f), new Vector3(w, h, 0.02f), _m.WoodDark, 0.006f, 1f);
            foreach (float sx in new[] { -1f, 1f })
                p.Box(new Vector3(sx * (w * 0.5f - 0.01f), h * 0.5f, 0f), new Vector3(0.02f, h, d), _m.WoodWarm, 0.006f, 1f);
            p.Box(new Vector3(0f, h - 0.01f, 0f), new Vector3(w, 0.03f, d), _m.WoodWarm, 0.008f, 1f);
            p.Box(new Vector3(0f, 0.02f, 0f), new Vector3(w, 0.04f, d), _m.WoodWarm, 0.008f, 1f);

            // Raflar + kitaplar
            var rnd = new System.Random(7);
            for (int s = 0; s < 3; s++)
            {
                float y = 1.00f + s * 0.30f;
                p.Box(new Vector3(0f, y, 0f), new Vector3(w - 0.04f, 0.02f, d - 0.03f), _m.WoodWarm, 0.005f, 1f);
                float x = -w * 0.5f + 0.08f;
                while (x < w * 0.5f - 0.12f)
                {
                    float bw = 0.03f + (float)rnd.NextDouble() * 0.035f;
                    float bh = 0.19f + (float)rnd.NextDouble() * 0.06f;
                    var mat = _m.Books[rnd.Next(_m.Books.Length)];
                    p.Box(new Vector3(x + bw * 0.5f, y + 0.01f + bh * 0.5f, 0.02f),
                          new Vector3(bw, bh, 0.20f), mat, 0.004f, 1f,
                          Quaternion.Euler(0f, 0f, rnd.NextDouble() > 0.88 ? 9f : 0f));
                    x += bw + 0.006f;
                }
            }
            // Alt kapaklar
            foreach (float sx in new[] { -1f, 1f })
            {
                p.Box(new Vector3(sx * 0.39f, 0.50f, d * 0.5f - 0.012f), new Vector3(0.76f, 0.92f, 0.024f), _m.WoodWarm, 0.008f, 1f);
                p.Cyl(new Vector3(sx * 0.39f - sx * 0.32f, 0.50f, d * 0.5f + 0.01f), 0.012f, 0.012f, 0.09f, 8, _m.Metal);
            }
            return p.Build("Dolap");
        }

        static GameObject MakeShelf()
        {
            var p = new Prop();
            const float w = 1.00f, h = 1.15f, d = 0.28f;
            foreach (float sx in new[] { -1f, 1f })
                p.Box(new Vector3(sx * (w * 0.5f), h * 0.5f, 0f), new Vector3(0.025f, h, d), _m.WoodWarm, 0.005f, 1f);
            p.Box(new Vector3(0f, h * 0.5f, -d * 0.5f), new Vector3(w, h, 0.015f), _m.WoodDark, 0.004f, 1f);

            var rnd = new System.Random(21);
            for (int s = 0; s < 3; s++)
            {
                float y = 0.06f + s * 0.36f;
                p.Box(new Vector3(0f, y, 0f), new Vector3(w, 0.022f, d), _m.WoodWarm, 0.005f, 1f);
                float x = -w * 0.5f + 0.05f;
                while (x < w * 0.5f - 0.10f)
                {
                    if (rnd.NextDouble() > 0.75f) { x += 0.06f; continue; }
                    float bw = 0.035f + (float)rnd.NextDouble() * 0.03f;
                    float bh = 0.20f + (float)rnd.NextDouble() * 0.05f;
                    p.Box(new Vector3(x + bw * 0.5f, y + 0.011f + bh * 0.5f, 0f),
                          new Vector3(bw, bh, 0.19f), _m.Books[rnd.Next(_m.Books.Length)], 0.004f);
                    x += bw + 0.005f;
                }
            }
            p.Box(new Vector3(0f, h - 0.01f, 0f), new Vector3(w + 0.05f, 0.025f, d + 0.02f), _m.WoodWarm, 0.006f, 1f);
            return p.Build("Kitaplik");
        }

        // ---------- Duvar elemanlari (hepsi +Z yonune bakar) ----------
        static GameObject MakeChalkboard()
        {
            var p = new Prop();
            const float w = 4.0f, h = 1.35f;
            p.Box(new Vector3(0f, 0f, 0.015f), new Vector3(w - 0.16f, h - 0.16f, 0.03f), _m.BoardFrame, 0.004f, 1f);
            p.Panel(new Vector3(0f, 0f, 0.031f), new Vector2(w - 0.16f, h - 0.16f), _m.Board);
            // Cerceve
            p.Box(new Vector3(0f, h * 0.5f - 0.04f, 0.02f), new Vector3(w, 0.08f, 0.06f), _m.BoardFrame, 0.008f, 1f);
            p.Box(new Vector3(0f, -h * 0.5f + 0.04f, 0.02f), new Vector3(w, 0.08f, 0.06f), _m.BoardFrame, 0.008f, 1f);
            foreach (float sx in new[] { -1f, 1f })
                p.Box(new Vector3(sx * (w * 0.5f - 0.04f), 0f, 0.02f), new Vector3(0.08f, h, 0.06f), _m.BoardFrame, 0.008f, 1f);
            // Tebesir kanali
            p.Box(new Vector3(0f, -h * 0.5f - 0.02f, 0.065f), new Vector3(w - 0.1f, 0.03f, 0.11f), _m.BoardFrame, 0.006f, 1f);
            p.Box(new Vector3(0f, -h * 0.5f + 0.005f, 0.115f), new Vector3(w - 0.1f, 0.05f, 0.014f), _m.BoardFrame, 0.005f, 1f);
            // Tebesirler + silgi
            for (int i = 0; i < 3; i++)
                p.Cyl(new Vector3(-1.0f + i * 0.12f, -h * 0.5f + 0.005f, 0.075f), 0.008f, 0.008f, 0.075f, 6, _m.Chalk,
                      Quaternion.Euler(0f, 0f, 90f));
            p.Box(new Vector3(1.15f, -h * 0.5f + 0.018f, 0.075f), new Vector3(0.13f, 0.045f, 0.06f), _m.WoodDark, 0.006f);
            return p.Build("KaraTahta");
        }

        static GameObject MakeWindow()
        {
            var p = new Prop();
            const float w = 1.70f, h = 1.50f, t = 0.10f;
            // Dis cerceve
            p.Box(new Vector3(0f, h * 0.5f - 0.045f, 0f), new Vector3(w, 0.09f, t), _m.WindowFrame, 0.008f, 1f);
            p.Box(new Vector3(0f, -h * 0.5f + 0.045f, 0f), new Vector3(w, 0.09f, t), _m.WindowFrame, 0.008f, 1f);
            foreach (float sx in new[] { -1f, 1f })
                p.Box(new Vector3(sx * (w * 0.5f - 0.045f), 0f, 0f), new Vector3(0.09f, h, t), _m.WindowFrame, 0.008f, 1f);
            // Orta dikme ve yatay kayit
            p.Box(new Vector3(0f, 0f, 0f), new Vector3(0.06f, h - 0.18f, t), _m.WindowFrame, 0.006f, 1f);
            p.Box(new Vector3(0f, 0.22f, 0f), new Vector3(w - 0.18f, 0.05f, t * 0.8f), _m.WindowFrame, 0.006f, 1f);
            // Camlar
            foreach (float sx in new[] { -1f, 1f })
            {
                p.Box(new Vector3(sx * 0.41f, 0.50f, 0f), new Vector3(0.72f, 0.50f, 0.012f), _m.Glass, 0.002f);
                p.Box(new Vector3(sx * 0.41f, -0.34f, 0f), new Vector3(0.72f, 1.02f, 0.012f), _m.Glass, 0.002f);
            }
            // Denizlik (oda tarafina, yani +Z'ye tasar)
            p.Box(new Vector3(0f, -h * 0.5f - 0.03f, 0.06f), new Vector3(w + 0.14f, 0.05f, t + 0.16f), _m.WindowFrame, 0.008f, 1f);
            // Kollar
            foreach (float sx in new[] { -1f, 1f })
                p.Box(new Vector3(sx * 0.10f, -0.30f, 0.05f), new Vector3(0.03f, 0.14f, 0.03f), _m.Metal, 0.005f);
            return p.Build("Pencere");
        }

        static GameObject MakeDoor()
        {
            var p = new Prop();
            const float w = 1.00f, h = 2.10f;
            // Kasa
            foreach (float sx in new[] { -1f, 1f })
                p.Box(new Vector3(sx * (w * 0.5f + 0.05f), h * 0.5f, 0f), new Vector3(0.10f, h + 0.10f, 0.22f), _m.WoodWarm, 0.008f, 1f);
            p.Box(new Vector3(0f, h + 0.05f, 0f), new Vector3(w + 0.20f, 0.10f, 0.22f), _m.WoodWarm, 0.008f, 1f);
            // Kanat
            p.Box(new Vector3(0f, h * 0.5f, 0.03f), new Vector3(w - 0.02f, h - 0.02f, 0.045f), _m.WoodLight, 0.008f, 0.8f);
            // Kanat uzeri kabartma paneller
            p.Box(new Vector3(0f, 0.55f, 0.055f), new Vector3(0.66f, 0.72f, 0.012f), _m.WoodWarm, 0.006f, 1f);
            p.Box(new Vector3(0f, 1.45f, 0.055f), new Vector3(0.66f, 0.72f, 0.012f), _m.WoodWarm, 0.006f, 1f);
            // Kol
            p.Cyl(new Vector3(0.36f, 1.02f, 0.06f), 0.030f, 0.030f, 0.03f, 10, _m.Metal, Quaternion.Euler(90f, 0f, 0f));
            p.Box(new Vector3(0.30f, 1.02f, 0.085f), new Vector3(0.13f, 0.026f, 0.026f), _m.Metal, 0.006f);
            return p.Build("Kapi");
        }

        static GameObject MakeCeilingLamp()
        {
            var p = new Prop();
            p.Box(new Vector3(0f, -0.03f, 0f), new Vector3(1.24f, 0.07f, 0.34f), _m.LampBody, 0.008f, 1f);
            p.Box(new Vector3(0f, -0.075f, 0f), new Vector3(1.14f, 0.02f, 0.26f), _m.LampGlow, 0.004f);
            foreach (float sx in new[] { -1f, 1f })
                p.Cyl(new Vector3(sx * 0.45f, 0.03f, 0f), 0.012f, 0.012f, 0.06f, 6, _m.MetalDark);
            return p.Build("TavanLambasi", Col.None);
        }

        static GameObject MakeRadiator()
        {
            var p = new Prop();
            const int fins = 13;
            for (int i = 0; i < fins; i++)
            {
                float x = -0.60f + i * (1.20f / (fins - 1));
                p.Box(new Vector3(x, 0.30f, 0f), new Vector3(0.055f, 0.52f, 0.10f), _m.MetalWhite, 0.010f, 1f);
            }
            foreach (float y in new[] { 0.07f, 0.53f })
                p.Cyl(new Vector3(0f, y, 0f), 0.028f, 0.028f, 1.30f, 8, _m.MetalWhite, Quaternion.Euler(0f, 0f, 90f));
            p.Cyl(new Vector3(-0.62f, 0.07f, 0f), 0.018f, 0.018f, 0.14f, 6, _m.Metal);
            return p.Build("Kalorifer");
        }

        static GameObject MakeClock()
        {
            var p = new Prop();
            p.Cyl(new Vector3(0f, 0f, 0.025f), 0.155f, 0.155f, 0.05f, 16, _m.MetalWhite, Quaternion.Euler(90f, 0f, 0f));
            p.Cyl(new Vector3(0f, 0f, 0.052f), 0.135f, 0.135f, 0.008f, 16, _m.ClockFace, Quaternion.Euler(90f, 0f, 0f));
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.PI * 2f * i / 12f;
                var pos = new Vector3(Mathf.Sin(a) * 0.11f, Mathf.Cos(a) * 0.11f, 0.058f);
                p.Box(pos, new Vector3(0.010f, i % 3 == 0 ? 0.028f : 0.018f, 0.005f), _m.ClockHand, 0.002f,
                      1f, Quaternion.Euler(0f, 0f, -a * Mathf.Rad2Deg));
            }
            p.Box(new Vector3(0f, 0.030f, 0.062f), new Vector3(0.012f, 0.075f, 0.006f), _m.ClockHand, 0.002f);
            p.Box(new Vector3(0.035f, 0.010f, 0.064f), new Vector3(0.098f, 0.010f, 0.006f), _m.ClockHand, 0.002f,
                  1f, Quaternion.Euler(0f, 0f, -22f));
            p.Cyl(new Vector3(0f, 0f, 0.066f), 0.012f, 0.012f, 0.01f, 8, _m.ClockHand, Quaternion.Euler(90f, 0f, 0f));
            return p.Build("DuvarSaati", Col.Box);
        }

        static GameObject MakeBinSign()
        {
            var p = new Prop();
            p.Box(new Vector3(0f, 0f, 0f), new Vector3(2.30f, 0.42f, 0.035f), _m.WoodWarm, 0.008f, 1f);
            p.Panel(new Vector3(0f, 0f, 0.019f), new Vector2(2.16f, 0.30f), _m.Sign);
            return p.Build("PanoTabela", Col.None);
        }

        // ---------- Geri donusum ----------
        static GameObject MakeBin(Material body, Material label, string suffix)
        {
            var p = new Prop();
            p.Cyl(new Vector3(0f, 0.30f, 0f), 0.20f, 0.245f, 0.60f, 14, body);
            p.Cyl(new Vector3(0f, 0.615f, 0f), 0.255f, 0.255f, 0.04f, 14, body);          // agiz bilezigi
            p.Cyl(new Vector3(0f, 0.655f, 0f), 0.250f, 0.235f, 0.05f, 14, body);          // kapak
            p.Box(new Vector3(0f, 0.682f, 0f), new Vector3(0.26f, 0.02f, 0.075f), _m.PlasticDark, 0.005f); // atma agzi
            // Etiket tabani kutu rengiyle ayni ve etiketten kucuk tutuldu; aksi halde
            // yandan bakildiginda etiketin cevresinde koyu bir cerceve olusuyor.
            p.Box(new Vector3(0f, 0.36f, 0.214f), new Vector3(0.17f, 0.17f, 0.012f), body, 0.004f);
            p.Panel(new Vector3(0f, 0.36f, 0.2225f), new Vector2(0.19f, 0.19f), label);
            p.Cyl(new Vector3(0f, 0.02f, 0f), 0.19f, 0.19f, 0.03f, 14, _m.PlasticDark);
            return p.Build("Kutu_" + suffix, Col.Mesh);
        }

        static GameObject MakePaperBall()
        {
            var p = new Prop();
            var rnd = new System.Random(3);
            // Burusuk his icin ic ice hafif kaydirilmis kucuk kureler
            for (int i = 0; i < 5; i++)
            {
                var off = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f,
                                      (float)rnd.NextDouble() - 0.5f) * 0.035f;
                p.Ball(off, 0.045f + (float)rnd.NextDouble() * 0.012f, _m.Paper, 7, 5);
            }
            return p.Build("Cop_Kagit", Col.Convex);
        }

        static GameObject MakeBottle()
        {
            var p = new Prop();
            p.Cyl(new Vector3(0f, 0.085f, 0f), 0.037f, 0.037f, 0.17f, 10, _m.BottlePlastic);
            p.Cyl(new Vector3(0f, 0.185f, 0f), 0.037f, 0.017f, 0.03f, 10, _m.BottlePlastic);
            p.Cyl(new Vector3(0f, 0.212f, 0f), 0.017f, 0.017f, 0.025f, 10, _m.BottlePlastic);
            p.Cyl(new Vector3(0f, 0.232f, 0f), 0.020f, 0.020f, 0.018f, 10, _m.BinBlue);
            p.Cyl(new Vector3(0f, 0.085f, 0f), 0.038f, 0.038f, 0.05f, 10, _m.Paper, null, 1f, false, false);
            return p.Build("Cop_Sise", Col.Convex);
        }

        static GameObject MakeCan()
        {
            var p = new Prop();
            p.Cyl(new Vector3(0f, 0.058f, 0f), 0.032f, 0.032f, 0.105f, 12, _m.CanBody);
            p.Cyl(new Vector3(0f, 0.115f, 0f), 0.026f, 0.026f, 0.012f, 12, _m.CanBody);
            p.Cyl(new Vector3(0f, 0.058f, 0f), 0.0325f, 0.0325f, 0.06f, 12, _m.BinRed, null, 1f, false, false);
            return p.Build("Cop_TenekeKutu", Col.Convex);
        }

        static GameObject MakeCarton()
        {
            var p = new Prop();
            p.Box(new Vector3(0f, 0.095f, 0f), new Vector3(0.07f, 0.19f, 0.07f), _m.Carton, 0.006f, 4f);
            p.Box(new Vector3(0f, 0.196f, 0f), new Vector3(0.07f, 0.02f, 0.02f), _m.Carton, 0.004f, 4f);
            return p.Build("Cop_Karton", Col.Box);
        }

        static GameObject MakePlant()
        {
            var p = new Prop();
            p.Cyl(new Vector3(0f, 0.09f, 0f), 0.09f, 0.115f, 0.18f, 12, _m.Pot);
            p.Cyl(new Vector3(0f, 0.19f, 0f), 0.12f, 0.12f, 0.03f, 12, _m.Pot);
            p.Cyl(new Vector3(0f, 0.20f, 0f), 0.105f, 0.105f, 0.02f, 12, _m.WoodDark);
            var rnd = new System.Random(11);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * 2f * i / 6f + (float)rnd.NextDouble() * 0.4f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                float len = 0.20f + (float)rnd.NextDouble() * 0.12f;
                p.Box(dir * 0.07f + new Vector3(0f, 0.30f + len * 0.3f, 0f),
                      new Vector3(0.10f, len, 0.02f), _m.Leaf, 0.006f, 1f,
                      Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 28f + (float)rnd.NextDouble() * 18f));
            }
            p.Ball(new Vector3(0f, 0.33f, 0f), 0.11f, _m.Leaf, 8, 6, new Vector3(1f, 0.75f, 1f));
            return p.Build("Saksi", Col.Convex);
        }

        // ==================================================================
        // Oda kabugu
        // ==================================================================
        static GameObject BuildFloor(Transform parent)
        {
            var p = new Prop();
            p.Box(new Vector3(0f, -0.06f, 0f), new Vector3(RoomW + WallT * 2f, 0.12f, RoomD + WallT * 2f), _m.Floor, 0.01f, 1f);
            var go = p.Build("Zemin");
            go.name = "Zemin";
            go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject BuildCeiling(Transform parent)
        {
            var p = new Prop();
            p.Box(new Vector3(0f, RoomH + 0.05f, 0f), new Vector3(RoomW + WallT * 2f, 0.10f, RoomD + WallT * 2f), _m.Ceiling, 0.01f, 1f);
            var go = p.Build("Tavan");
            go.name = "Tavan";
            go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>Bosluklu duvar. Duvar yerel XY duzleminde, kalinlik Z'de; oda yerel -Z tarafinda.</summary>
        static GameObject BuildWall(Transform parent, string name, Vector3 pos, float yaw,
                                    float width, List<Rect> openings)
        {
            var p = new Prop();
            var ops = new List<Rect>(openings);
            ops.Sort((a, b) => a.xMin.CompareTo(b.xMin));

            // (x0, x1, tavana kadar bos olan yukseklik) -> lambri bu yukseklikle sinirlanir
            var solidRanges = new List<Vector3>();
            float cursor = -width * 0.5f;

            void Column(float x0, float x1)
            {
                if (x1 - x0 < 0.002f) return;
                p.Box(new Vector3((x0 + x1) * 0.5f, RoomH * 0.5f, 0f), new Vector3(x1 - x0, RoomH, WallT), _m.Wall, 0.01f, 1.4f);
                solidRanges.Add(new Vector3(x0, x1, RoomH));
            }

            foreach (var o in ops)
            {
                Column(cursor, o.xMin);
                if (o.yMin > 0.002f)
                {
                    p.Box(new Vector3(o.center.x, o.yMin * 0.5f, 0f), new Vector3(o.width, o.yMin, WallT), _m.Wall, 0.01f, 1.4f);
                    solidRanges.Add(new Vector3(o.xMin, o.xMax, o.yMin));
                }
                if (o.yMax < RoomH - 0.002f)
                    p.Box(new Vector3(o.center.x, (o.yMax + RoomH) * 0.5f, 0f),
                          new Vector3(o.width, RoomH - o.yMax, WallT), _m.Wall, 0.01f, 1.4f);
                cursor = o.xMax;
            }
            Column(cursor, width * 0.5f);

            // Lambri (bel hizasi kaplama) + supurgelik
            const float wainscotTop = 1.10f;
            foreach (var r in solidRanges)
            {
                float w = r.y - r.x;
                float cx = (r.x + r.y) * 0.5f;
                float top = Mathf.Min(wainscotTop, r.z - 0.06f);
                if (w < 0.05f || top < 0.20f) continue;

                p.Box(new Vector3(cx, top * 0.5f, -WallT * 0.5f - 0.012f),
                      new Vector3(w, top, 0.024f), _m.Wainscot, 0.006f, 1.4f);
                p.Box(new Vector3(cx, top + 0.025f, -WallT * 0.5f - 0.018f),
                      new Vector3(w, 0.05f, 0.036f), _m.Baseboard, 0.006f, 1f);
                p.Box(new Vector3(cx, 0.05f, -WallT * 0.5f - 0.018f),
                      new Vector3(w, 0.10f, 0.036f), _m.Baseboard, 0.006f, 1f);
            }

            var go = p.Build(name);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }

        // ==================================================================
        // Sahne
        // ==================================================================
        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("SINIF");
            var structure = Child(root, "01_Yapi");
            var furniture = Child(root, "02_Mobilya");
            var wallItems = Child(root, "03_DuvarElemanlari");
            var recycle = Child(root, "04_GeriDonusum");
            var lights = Child(root, "05_Isik");
            var xr = Child(root, "06_XR");

            // ---- Oda kabugu ----
            var floor = BuildFloor(structure.transform);
            BuildCeiling(structure.transform);

            float halfW = RoomW * 0.5f, halfD = RoomD * 0.5f;
            float wallOff = halfD + WallT * 0.5f;
            float sideOff = halfW + WallT * 0.5f;

            // On duvar (+Z): kapi bosluğu
            BuildWall(structure.transform, "Duvar_On", new Vector3(0f, 0f, wallOff), 0f,
                RoomW + WallT * 2f, new List<Rect> { new Rect(-4.10f, 0f, 1.10f, 2.15f) });
            // Arka duvar (-Z)
            BuildWall(structure.transform, "Duvar_Arka", new Vector3(0f, 0f, -wallOff), 180f,
                RoomW + WallT * 2f, new List<Rect>());
            // Sag duvar (+X): 3 pencere. Yerel x -> dunya -z
            BuildWall(structure.transform, "Duvar_Sag", new Vector3(sideOff, 0f, 0f), 90f,
                RoomD, new List<Rect>
                {
                    new Rect(-2.20f - 0.85f, 0.95f, 1.70f, 1.50f),
                    new Rect(0f - 0.85f, 0.95f, 1.70f, 1.50f),
                    new Rect(2.20f - 0.85f, 0.95f, 1.70f, 1.50f)
                });
            // Sol duvar (-X)
            BuildWall(structure.transform, "Duvar_Sol", new Vector3(-sideOff, 0f, 0f), -90f,
                RoomD, new List<Rect>());

            // ---- Duvar elemanlari ----
            // Kara tahta on duvarda (oyuncuya donuk -> Y 180)
            Place("KaraTahta", wallItems, new Vector3(0.35f, 1.88f, halfD + 0.012f), 180f);
            Place("DuvarSaati", wallItems, new Vector3(3.30f, 2.60f, halfD), 180f);
            Place("Kapi", wallItems, new Vector3(-3.55f, 0f, halfD + 0.01f), 180f);

            // Pencereler sag duvarda
            foreach (float z in new[] { 2.20f, 0f, -2.20f })
                Place("Pencere", wallItems, new Vector3(halfW - 0.02f, 1.70f, z), -90f);
            // Kaloriferler pencere altlarinda
            foreach (float z in new[] { 2.20f, 0f, -2.20f })
                Place("Kalorifer", wallItems, new Vector3(halfW - 0.09f, 0.16f, z), -90f);

            // Sol duvarda posterler
            PlacePoster(wallItems, "Poster_A", _m.PosterA, new Vector3(-halfW + 0.012f, 1.95f, 1.60f), 90f);
            PlacePoster(wallItems, "Poster_B", _m.PosterB, new Vector3(-halfW + 0.012f, 1.95f, 0.10f), 90f);
            PlacePoster(wallItems, "Poster_C", _m.PosterC, new Vector3(-halfW + 0.012f, 1.95f, -1.40f), 90f);

            // ---- Mobilya ----
            // Ogretmen alani: masa siniflara donuk, sandalye masanin arkasinda
            Place("OgretmenMasasi", furniture, new Vector3(-1.85f, 0f, 2.35f), 0f);
            Place("OgretmenSandalyesi", furniture, new Vector3(-1.85f, 0f, 2.98f), 180f);
            Place("Dolap", furniture, new Vector3(-3.55f, 0f, -halfD + 0.24f), 0f);
            Place("Kitaplik", furniture, new Vector3(3.30f, 0f, -halfD + 0.18f), 0f);

            // Meshy ile uretilen detay modeller (yoksa prosedurel saksi kullanilir)
            var detay = Child(furniture, "Detaylar");
            bool meshyPlant = PlaceAsset("P_Meshy_Saksi", detay, new Vector3(halfW - 0.45f, 0f, 3.05f), 20f) != null;
            PlaceAsset("P_Meshy_Saksi", detay, new Vector3(-halfW + 0.42f, 0f, -2.60f), -35f);
            PlaceAsset("P_Meshy_Saksi", detay, new Vector3(halfW - 0.42f, 1.01f, 0f), 12f);   // pencere denizliginde
            if (!meshyPlant)
            {
                Place("Saksi", detay, new Vector3(halfW - 0.55f, 0.02f, 3.05f), 0f);
                Place("Saksi", detay, new Vector3(-halfW + 0.45f, 0.02f, -2.60f), 0f);
            }
            PlaceAsset("P_Meshy_Kure", detay, new Vector3(-1.30f, 0.782f, 2.45f), -25f);       // ogretmen masasinda
            PlaceAsset("P_Meshy_Canta", detay, new Vector3(-2.55f, 0f, 0.35f), 55f);
            PlaceAsset("P_Meshy_Canta", detay, new Vector3(1.25f, 0f, -1.30f), -70f);
            PlaceAsset("P_Meshy_Canta", detay, new Vector3(3.20f, 0f, 1.55f), 15f);

            // Sira duzeni: 4 kolon x 3 sira
            float[] cols = { -2.85f, -0.95f, 0.95f, 2.85f };
            float[] rows = { 1.25f, -0.25f, -1.75f };
            var rnd = new System.Random(1907);
            int deskIndex = 0;
            var desks = Child(furniture, "Siralar");
            foreach (float z in rows)
            {
                foreach (float x in cols)
                {
                    float jitter = (float)(rnd.NextDouble() - 0.5) * 6f;
                    var d = Place("Sira", desks, new Vector3(x, 0f, z), jitter);
                    d.name = $"Sira_{++deskIndex:00}";
                    // Sandalye siranin arkasinda, sirti tahtaya ters -> ogrenci +Z'ye bakar
                    Place("Sandalye", desks, new Vector3(x + (float)(rnd.NextDouble() - 0.5) * 0.10f, 0f, z - 0.62f),
                        (float)(rnd.NextDouble() - 0.5) * 16f);
                }
            }

            // ---- Geri donusum kosesi (arka duvar) ----
            float binZ = -halfD + 0.42f;
            Place("Kutu_Kagit", recycle, new Vector3(-0.95f, 0f, binZ), 0f);
            Place("Kutu_Plastik", recycle, new Vector3(-0.30f, 0f, binZ), 0f);
            Place("Kutu_Cam", recycle, new Vector3(0.35f, 0f, binZ), 0f);
            Place("Kutu_Metal", recycle, new Vector3(1.00f, 0f, binZ), 0f);
            Place("PanoTabela", recycle, new Vector3(0.02f, 1.42f, -halfD + 0.018f), 0f);

            // Etrafa dagilmis atiklar (VR'da toplanacak)
            var trash = Child(recycle, "Atiklar");
            string[] kinds = { "Cop_Kagit", "Cop_Sise", "Cop_TenekeKutu", "Cop_Karton" };
            // Yer kotu 0.03, sira ustu 0.775 (sira tablasi 0.7625'te biter)
            var spots = new List<Vector3>
            {
                new Vector3(-3.60f, 0.03f, 0.60f),  new Vector3(2.10f, 0.03f, 2.70f),
                new Vector3(-1.90f, 0.03f, -2.95f), new Vector3(3.90f, 0.03f, -0.90f),
                new Vector3(0.95f, 0.775f, 1.30f),  new Vector3(-2.85f, 0.775f, -0.20f),
                new Vector3(-1.85f, 0.80f, 2.30f),  new Vector3(1.60f, 0.03f, -2.40f),
                new Vector3(-4.05f, 0.03f, 2.10f),  new Vector3(2.85f, 0.775f, -1.70f)
            };
            for (int i = 0; i < spots.Count; i++)
            {
                var go = Place(kinds[i % kinds.Length], trash, spots[i],
                    (float)rnd.NextDouble() * 360f);
                MakeGrabbable(go);
            }

            // Meshy pet siseleri (varsa)
            PlaceAsset("P_Meshy_PetSise", trash, new Vector3(-0.60f, 0f, -2.55f), 40f);
            PlaceAsset("P_Meshy_PetSise", trash, new Vector3(3.05f, 0.775f, 1.30f), -15f);
            PlaceAsset("P_Meshy_PetSise", trash, new Vector3(-3.95f, 0f, -0.85f), 120f);

            // ---- Isik ----
            var sun = new GameObject("Gunes_Directional");
            sun.transform.SetParent(lights.transform, false);
            var sl = sun.AddComponent<Light>();
            sl.type = LightType.Directional;
            sl.color = new Color(1f, 0.96f, 0.89f);
            sl.intensity = 1.15f;
            sl.shadows = LightShadows.Soft;
            sl.shadowStrength = 0.72f;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(-0.62f, -0.68f, -0.38f).normalized);

            var lampRoot = Child(lights, "TavanLambalari");
            foreach (float x in new[] { -2.2f, 0f, 2.2f })
            {
                foreach (float z in new[] { 1.6f, -1.6f })
                {
                    Place("TavanLambasi", lampRoot, new Vector3(x, RoomH - 0.02f, z), 90f);
                    var lgo = new GameObject($"Isik_{x}_{z}");
                    lgo.transform.SetParent(lampRoot.transform, false);
                    lgo.transform.position = new Vector3(x, RoomH - 0.32f, z);
                    var pl = lgo.AddComponent<Light>();
                    pl.type = LightType.Point;
                    pl.color = new Color(1f, 0.97f, 0.90f);
                    pl.intensity = 2.1f;
                    pl.range = 7.5f;
                    pl.shadows = LightShadows.None;
                }
            }

            // Ortam isigi
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.59f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.48f, 0.47f, 0.45f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.29f, 0.27f);
            RenderSettings.fog = false;
            RenderSettings.sun = sl;

            // Oda ici yansima: bu olmadan parlak yuzeyler gokyuzunu yansitip mavilesiyor
            var probeRefl = Child(lights, "YansimaProbu");
            probeRefl.transform.localPosition = new Vector3(0f, 1.60f, 0f);
            var rp = probeRefl.AddComponent<ReflectionProbe>();
            rp.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
            rp.size = new Vector3(RoomW + 0.4f, RoomH + 0.4f, RoomD + 0.4f);
            rp.center = Vector3.zero;
            rp.boxProjection = true;
            rp.resolution = 128;
            rp.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.Skybox;
            rp.intensity = 1f;

            // Dinamik nesnelerin (atiklar, tutulan objeler) isigi icin isik problari
            var probeGo = Child(lights, "IsikProblari");
            var probes = new List<Vector3>();
            for (float px = -3.6f; px <= 3.61f; px += 1.8f)
                for (float pz = -3.0f; pz <= 3.01f; pz += 1.5f)
                    foreach (float py in new[] { 0.35f, 1.50f, 2.70f })
                        probes.Add(new Vector3(px, py, pz));
            probeGo.AddComponent<LightProbeGroup>().probePositions = probes.ToArray();

            // ---- XR ----
            SetupXR(xr, floor);

            // Statik isaretleme (batching / lightmap)
            MarkStatic(structure);
            MarkStatic(furniture);
            MarkStatic(wallItems);

            Directory.CreateDirectory(Root + "/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // ---------- sahne yardimcilari ----------
        static GameObject Child(GameObject parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static GameObject Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject Place(string prefabKey, GameObject parent, Vector3 pos, float yaw)
            => Place(prefabKey, parent.transform, pos, yaw);

        static GameObject Place(string prefabKey, Transform parent, Vector3 pos, float yaw)
        {
            var prefab = _pf[prefabKey];
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }

        /// <summary>Prefabs klasorundeki bir varligi yerlestirir; yoksa null doner (Meshy modelleri opsiyonel).</summary>
        static GameObject PlaceAsset(string prefabName, GameObject parent, Vector3 pos, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/{prefabName}.prefab");
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
            go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }

        static void PlacePoster(GameObject parent, string name, Material mat, Vector3 pos, float yaw)
        {
            var p = new Prop();
            p.Box(new Vector3(0f, 0f, -0.004f), new Vector3(0.64f, 0.84f, 0.016f), _m.WoodDark, 0.004f);
            p.Panel(new Vector3(0f, 0f, 0.005f), new Vector2(0.60f, 0.80f), mat);
            var go = p.Build(name, Col.None);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        }

        static void MarkStatic(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                // Tutulabilir / fizikli nesneler statik olmamali
                if (t.GetComponentInParent<Rigidbody>() != null) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI |
                    StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic |
                    StaticEditorFlags.ReflectionProbeStatic);
            }
        }

        /// <summary>Atik nesnelerini VR'da tutulabilir hale getirir (XRI varsa).</summary>
        static void MakeGrabbable(GameObject go)
        {
            var rb = go.GetComponent<Rigidbody>();
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.15f;

            var grabType = FindXrType("XRGrabInteractable");
            if (grabType != null && go.GetComponent(grabType) == null)
                go.AddComponent(grabType);
        }

        static void SetupXR(GameObject parent, GameObject floor)
        {
            string[] candidates =
            {
                "Assets/VRTemplateAssets/Prefabs/Setup/Complete XR Origin Set Up Variant.prefab",
                "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab"
            };

            GameObject rig = null;
            foreach (var path in candidates)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
                rig.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, -2.30f), Quaternion.identity);
                break;
            }

            if (rig == null)
            {
                // Son care: duz bir kamera, en azindan sahne oynatilabilir kalsin
                var cam = new GameObject("Main Camera");
                cam.tag = "MainCamera";
                cam.transform.SetParent(parent.transform, false);
                cam.transform.position = new Vector3(0f, 1.65f, -2.30f);
                cam.AddComponent<Camera>();
                cam.AddComponent<AudioListener>();
                Debug.LogWarning("[Denizinyeri] XR rig prefabi bulunamadi, duz kamera eklendi.");
            }
            else
            {
                // VR sablonunun egitim baloncuklari (kumanda ipuclari) oyun sahnesinde
                // havada egri cizgiler olarak gorunuyor; kapatiliyor.
                foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Affordance Callout")) t.gameObject.SetActive(false);

                var mgrType = FindXrType("XRInteractionManager");
                if (mgrType != null && UnityEngine.Object.FindFirstObjectByType(mgrType) == null)
                {
                    var mgr = new GameObject("XR Interaction Manager");
                    mgr.transform.SetParent(parent.transform, false);
                    mgr.AddComponent(mgrType);
                }
            }

            // Zemin isinlanma alani
            var teleportType = FindXrType("TeleportationArea");
            if (teleportType != null && floor != null && floor.GetComponent(teleportType) == null)
                floor.AddComponent(teleportType);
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
