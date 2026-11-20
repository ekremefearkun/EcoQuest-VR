using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Performance/visual audit of the build scenes: object, renderer, triangle, material,
/// light and shadow-caster counts plus eye-level screenshots from the XR rig position.
/// Batch: -executeMethod SceneAuditor.AuditBatch -auditOut "C:\path"   (do NOT pass -nographics)
/// Optional: -auditScenes "GardenScene,ClassScene"  -auditShots "x,y,z,yaw;x,y,z,yaw"
/// </summary>
public static class SceneAuditor
{
    [MenuItem("Tools/RecycleGame/Audit Build Scenes")]
    public static void AuditFromMenu()
    {
        string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Temp", "SceneAudit");
        Audit(folder, null, null);
        EditorUtility.RevealInFinder(folder);
    }

    public static void AuditBatch()
    {
        string folder = Arg("-auditOut") ?? Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Temp", "SceneAudit");
        string scenes = Arg("-auditScenes");
        string shots = Arg("-auditShots");
        Audit(folder, scenes?.Split(','), shots);
        EditorApplication.Exit(0);
    }

    private static string Arg(string name)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == name)
                return args[i + 1];
        }

        return null;
    }

    private static void Audit(string folder, string[] onlyScenes, string extraShots)
    {
        Directory.CreateDirectory(folder);
        var report = new StringBuilder();
        foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
        {
            if (!buildScene.enabled || !File.Exists(buildScene.path))
                continue;

            string sceneName = Path.GetFileNameWithoutExtension(buildScene.path);
            if (onlyScenes != null && !onlyScenes.Contains(sceneName))
                continue;

            Scene scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
            report.AppendLine(Stats(scene));
            Capture(scene, folder, extraShots);
        }

        File.WriteAllText(Path.Combine(folder, "audit.txt"), report.ToString());
        Debug.Log("[SceneAuditor]\n" + report);
    }

    private static string Stats(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        Transform[] all = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
        Renderer[] renderers = all.Select(t => t.GetComponent<Renderer>()).Where(r => r != null && r.enabled && r.gameObject.activeInHierarchy).ToArray();
        Light[] lights = all.Select(t => t.GetComponent<Light>()).Where(l => l != null && l.enabled && l.gameObject.activeInHierarchy).ToArray();
        Collider[] colliders = all.Select(t => t.GetComponent<Collider>()).Where(c => c != null && c.enabled && c.gameObject.activeInHierarchy).ToArray();

        long triangles = 0;
        var meshes = new HashSet<Mesh>();
        foreach (Renderer r in renderers)
        {
            Mesh mesh = MeshOf(r);
            if (mesh == null)
                continue;
            meshes.Add(mesh);
            triangles += TriCount(mesh);
        }

        Material[] materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToArray();
        int shadowCasters = renderers.Count(r => r.shadowCastingMode != ShadowCastingMode.Off);
        int staticRenderers = renderers.Count(r => GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.BatchingStatic));
        int meshColliders = colliders.Count(c => c is MeshCollider);
        var terrains = roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)).ToArray();

        var shaders = materials.GroupBy(m => m.shader != null ? m.shader.name : "<null>")
            .OrderByDescending(g => g.Count()).Take(8).Select(g => $"{g.Key} x{g.Count()}");
        var heavy = renderers
            .Select(r => (r, mesh: MeshOf(r)))
            .Where(x => x.mesh != null)
            .OrderByDescending(x => TriCount(x.mesh))
            .Take(12)
            .Select(x => $"{TriCount(x.mesh),8} tris  {PathOf(x.r.transform)} [{x.mesh.name}]");
        var big = materials.SelectMany(m => m.GetTexturePropertyNames().Select(p => m.GetTexture(p)))
            .Where(t => t != null).Distinct().OrderByDescending(t => (long)t.width * t.height).Take(10)
            .Select(t => $"{t.width}x{t.height} {t.name}");

        var sb = new StringBuilder();
        sb.AppendLine($"==== {scene.name}");
        sb.AppendLine($"GameObjects {all.Length} | renderers {renderers.Length} (static {staticRenderers}) | unique meshes {meshes.Count} | triangles {triangles:N0}");
        sb.AppendLine($"materials {materials.Length} | shadow casters {shadowCasters} | colliders {colliders.Length} (mesh {meshColliders}) | terrains {terrains.Length}");
        sb.AppendLine("lights: " + string.Join("; ", lights.Select(l => $"{l.name} {l.type} {l.lightmapBakeType} shadows={l.shadows} int={l.intensity:0.##}")));
        sb.AppendLine($"ambient {RenderSettings.ambientMode} sky={RenderSettings.skybox?.name} fog={RenderSettings.fog} sun={RenderSettings.sun?.name} lightmaps={LightmapSettings.lightmaps.Length}");
        sb.AppendLine("shaders: " + string.Join(", ", shaders));
        sb.AppendLine("heaviest meshes:\n  " + string.Join("\n  ", heavy));
        sb.AppendLine("largest textures: " + string.Join(", ", big));
        return sb.ToString();
    }

    private static void Capture(Scene scene, string folder, string extraShots)
    {
        var shots = new List<(Vector3 pos, float yaw, float pitch, string tag)>();
        XROrigin origin = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<XROrigin>(true)).FirstOrDefault();
        Vector3 eye = origin != null ? origin.transform.position + Vector3.up * 1.6f : Vector3.up * 1.6f;
        float baseYaw = origin != null ? origin.transform.eulerAngles.y : 0f;
        for (int i = 0; i < 4; i++)
            shots.Add((eye, baseYaw + i * 90f, 8f, $"eye{i}"));
        shots.Add((eye + Vector3.up * 14f - Quaternion.Euler(0, baseYaw, 0) * Vector3.forward * 14f, baseYaw, 35f, "overview"));

        if (!string.IsNullOrEmpty(extraShots))
        {
            int n = 0;
            foreach (string spec in extraShots.Split(';'))
            {
                float[] v = spec.Split(',').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                if (v.Length >= 4)
                    shots.Add((new Vector3(v[0], v[1], v[2]), v[3], v.Length > 4 ? v[4] : 8f, $"extra{n++}"));
            }
        }

        var go = new GameObject("AuditCamera");
        SceneManager.MoveGameObjectToScene(go, scene);
        Camera cam = go.AddComponent<Camera>();
        cam.fieldOfView = 90f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 600f;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

        foreach (var shot in shots)
        {
            go.transform.SetPositionAndRotation(shot.pos, Quaternion.Euler(shot.pitch, shot.yaw, 0f));
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, $"{scene.name}_{shot.tag}.png"), tex.EncodeToPNG());
        }

        cam.targetTexture = null;
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }

    private static Mesh MeshOf(Renderer renderer)
    {
        if (renderer is SkinnedMeshRenderer skinned)
            return skinned.sharedMesh;
        return renderer.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
    }

    private static long TriCount(Mesh mesh)
    {
        long count = 0;
        for (int i = 0; i < mesh.subMeshCount; i++)
            count += mesh.GetIndexCount(i) / 3;
        return count;
    }

    private static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (; t != null; t = t.parent)
            parts.Insert(0, t.name);
        return string.Join("/", parts);
    }
}
