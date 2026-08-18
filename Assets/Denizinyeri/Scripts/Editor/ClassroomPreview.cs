using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Denizinyeri.Tools
{
    /// <summary>
    /// Sinif sahnesinden sabit acilardan PNG onizleme alir.
    /// Editorde: Tools > Denizinyeri > Onizleme Al
    /// Batch: -executeMethod Denizinyeri.Tools.ClassroomPreview.CaptureBatch -outDir &lt;klasor&gt;
    /// </summary>
    public static class ClassroomPreview
    {
        const string ScenePath = "Assets/Denizinyeri/Scenes/DenizSinif.unity";

        struct Shot
        {
            public string Name;
            public Vector3 Pos;
            public Vector3 Look;
            public float Fov;
            public bool HideCeiling;

            public Shot(string name, Vector3 pos, Vector3 look, float fov = 60f, bool hideCeiling = false)
            {
                Name = name; Pos = pos; Look = look; Fov = fov; HideCeiling = hideCeiling;
            }
        }

        static readonly Shot[] Shots =
        {
            new Shot("01_ogrenci_bakisi", new Vector3(0f, 1.65f, -2.60f), new Vector3(0.2f, 1.45f, 3.6f), 70f),
            new Shot("02_arka_geridonusum", new Vector3(1.2f, 1.65f, 1.80f), new Vector3(0f, 0.75f, -3.6f), 70f),
            new Shot("03_pencere_tarafi", new Vector3(-3.60f, 1.70f, -2.40f), new Vector3(4.5f, 1.30f, 1.2f), 68f),
            new Shot("04_ustten_plan", new Vector3(-4.2f, 5.4f, -5.0f), new Vector3(0.2f, 0.6f, 0.6f), 55f, true),
            new Shot("05_ogretmen_kosesi", new Vector3(1.9f, 1.60f, 0.60f), new Vector3(-2.2f, 1.0f, 3.2f), 66f)
        };

        [MenuItem("Tools/Denizinyeri/Onizleme Al", false, 20)]
        public static void CaptureMenu()
        {
            // Cikti da klasorun icinde kalsin
            string dir = "Assets/Denizinyeri/Onizleme";
            Capture(dir);
            AssetDatabase.Refresh();
            EditorUtility.RevealInFinder(dir);
        }

        public static void CaptureBatch()
        {
            try
            {
                string outDir = "Onizleme";
                var args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "-outDir") outDir = args[i + 1];

                Capture(outDir);
                Debug.Log("[Denizinyeri] Onizleme yazildi: " + outDir);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("[Denizinyeri] Onizleme hatasi: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        public static void Capture(string outDir)
        {
            Directory.CreateDirectory(outDir);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var camGo = new GameObject("__PreviewCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;

            var ceiling = GameObject.Find("SINIF/01_Yapi/Tavan");
            var ceilingRenderer = ceiling != null ? ceiling.GetComponent<Renderer>() : null;
            var lampRoots = new List<GameObject>();
            var lamps = GameObject.Find("SINIF/05_Isik/TavanLambalari");
            if (lamps != null) lampRoots.Add(lamps);

            // XR rig'in isin / UI gorselleri onizlemeyi kirletmesin
            var xrRoot = GameObject.Find("SINIF/06_XR");
            if (xrRoot != null) xrRoot.SetActive(false);

            DumpHierarchy(Path.Combine(outDir, "_hiyerarsi.txt"));

            const int W = 1280, H = 720;
            foreach (var s in Shots)
            {
                if (ceilingRenderer != null) ceilingRenderer.enabled = !s.HideCeiling;
                foreach (var l in lampRoots) l.SetActive(!s.HideCeiling);

                cam.transform.position = s.Pos;
                cam.transform.rotation = Quaternion.LookRotation((s.Look - s.Pos).normalized, Vector3.up);
                cam.fieldOfView = s.Fov;

                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
                cam.targetTexture = rt;
                cam.Render();

                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;

                File.WriteAllBytes(Path.Combine(outDir, s.Name + ".png"), tex.EncodeToPNG());

                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(tex);
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }

            if (ceilingRenderer != null) ceilingRenderer.enabled = true;
            foreach (var l in lampRoots) l.SetActive(true);
            if (xrRoot != null) xrRoot.SetActive(true);
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        /// <summary>Sahnedeki tum renderer'lari konum/olcu ile birlikte metin dosyasina yazar (hata ayiklama).</summary>
        static void DumpHierarchy(string path)
        {
            var lines = new List<string>();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            int totalTris = 0, rendererCount = 0;
            foreach (var rootGo in scene.GetRootGameObjects())
            {
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                {
                    rendererCount++;
                    var tmf = r.GetComponent<MeshFilter>();
                    if (tmf != null && tmf.sharedMesh != null)
                    {
                        for (int si = 0; si < tmf.sharedMesh.subMeshCount; si++)
                            totalTris += (int)(tmf.sharedMesh.GetIndexCount(si) / 3);
                    }
                    var b = r.bounds;
                    var mf = r.GetComponent<MeshFilter>();
                    int uv2 = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.uv2.Length : -1;
                    lines.Add($"{FullPath(r.transform),-58} pos={Fmt(r.transform.position)} " +
                              $"boyut={Fmt(b.size)} mat={r.sharedMaterials.Length} " +
                              $"lm={r.lightmapIndex} lmST={r.lightmapScaleOffset} uv2={uv2}");
                }
            }
            lines.Sort();
            lines.Insert(0, $"TOPLAM: {rendererCount} renderer, {totalTris} ucgen (sahnedeki tum ornekler dahil)");
            File.WriteAllLines(path, lines);
            Debug.Log($"[Denizinyeri] Sahne: {rendererCount} renderer, {totalTris} ucgen");
        }

        static string Fmt(Vector3 v) => $"({v.x:0.00},{v.y:0.00},{v.z:0.00})";

        static string FullPath(Transform t)
        {
            string s = t.name;
            while (t.parent != null) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }
    }
}
