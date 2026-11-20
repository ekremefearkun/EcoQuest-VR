using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Batch check that distance culling (LODGroups) and occlusion culling do not remove anything
/// visible: renders several XR eye-height views with and without culling and reports the share
/// of changed pixels. Large differences mean something was culled that should not be.
/// Batch: -executeMethod CullingDebug.RunBatch -dbgOut "C:\folder"   (do not pass -nographics)
/// </summary>
public static class CullingDebug
{
    private static readonly (Vector3 pos, float yaw, float pitch)[] Views =
    {
        (new Vector3(99, 2.4f, 138), 0, 5), (new Vector3(99, 2.4f, 132), 180, 5), (new Vector3(104, 2.4f, 134), 60, 5),
        (new Vector3(80, 2.4f, 140), 90, 3), (new Vector3(118, 3.5f, 147), -90, 3), (new Vector3(108, 2.4f, 146), 30, 0),
        (new Vector3(110.7f, 7.4f, 147.5f), 90, 0),
    };

    public static void RunBatch()
    {
        string folder = System.Environment.GetCommandLineArgs().SkipWhile(a => a != "-dbgOut").Skip(1).First();
        var report = new StringBuilder();
        foreach (string scenePath in new[] { "Assets/_Game/Gamze/Scenes/ClassScene.unity", "Assets/_Game/Gamze/Scenes/CanteenScene.unity", "Assets/_Game/Gamze/Scenes/GardenScene.unity" })
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var go = new GameObject("DbgCam");
            Camera cam = go.AddComponent<Camera>();
            cam.fieldOfView = 90f;
            cam.nearClipPlane = 0.05f;
            var rt = new RenderTexture(640, 360, 24);
            cam.targetTexture = rt;
            var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
            Color32[] Render()
            {
                cam.Render(); // warm-up render so per-frame state settles
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                return tex.GetPixels32();
            }

            LODGroup[] groups = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int v = 0; v < Views.Length; v++)
            {
                go.transform.SetPositionAndRotation(Views[v].pos, Quaternion.Euler(Views[v].pitch, Views[v].yaw, 0));
                foreach (LODGroup g in groups) g.enabled = true;
                cam.useOcclusionCulling = true;
                Color32[] culled = Render();
                if (v == 0 || v == 5)
                    File.WriteAllBytes(Path.Combine(folder, $"{scene.name}_v{v}_culled.png"), tex.EncodeToPNG());
                cam.useOcclusionCulling = false;
                foreach (LODGroup g in groups) g.enabled = false;
                Color32[] full = Render();
                if (v == 0 || v == 5)
                    File.WriteAllBytes(Path.Combine(folder, $"{scene.name}_v{v}_full.png"), tex.EncodeToPNG());

                int diff = 0;
                for (int i = 0; i < full.Length; i++)
                {
                    int d = Mathf.Abs(full[i].r - culled[i].r) + Mathf.Abs(full[i].g - culled[i].g) + Mathf.Abs(full[i].b - culled[i].b);
                    if (d > 40) diff++;
                }
                report.AppendLine($"{scene.name} view{v}: changed pixels {diff * 100f / full.Length:F2}%");
            }

            Object.DestroyImmediate(go);
        }

        File.WriteAllText(Path.Combine(folder, "culling.txt"), report.ToString());
        EditorApplication.Exit(0);
    }
}
