using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Generates low-cost architectural detail for the campus: plinths that hug the real wall
/// surfaces (found by ray casting the building meshes), downspouts on outer corners, kerb stones
/// around the courtyard sidewalk and wall lamps at the canteen entrance.
/// Every detail type is merged into ONE static mesh per scene (one draw call per material),
/// saved as an asset so the scene references survive reloads. Re-running replaces the old output.
/// </summary>
public static class BuildingDetailGenerator
{
    private const string GeneratedRoot = "Assets/_Game/Environment/Generated";
    private const string RootName = "_ArchitecturalDetails";

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector3> normals = new();
        private readonly List<Vector2> uvs = new();
        private readonly List<int> triangles = new();

        public bool IsEmpty => vertices.Count == 0;

        public void AddBox(Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            void Face(Vector3 normal, Vector3 u, Vector3 v)
            {
                int start = vertices.Count;
                Vector3 n = rotation * normal;
                Vector3 c = center + rotation * Vector3.Scale(normal, h);
                Vector3 du = rotation * Vector3.Scale(u, h);
                Vector3 dv = rotation * Vector3.Scale(v, h);
                vertices.Add(c - du - dv); vertices.Add(c + du - dv); vertices.Add(c + du + dv); vertices.Add(c - du + dv);
                for (int i = 0; i < 4; i++) normals.Add(n);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }

            Face(Vector3.forward, Vector3.left, Vector3.up);
            Face(Vector3.back, Vector3.right, Vector3.up);
            Face(Vector3.right, Vector3.forward, Vector3.up);
            Face(Vector3.left, Vector3.back, Vector3.up);
            Face(Vector3.up, Vector3.right, Vector3.forward);
            Face(Vector3.down, Vector3.left, Vector3.forward);
        }

        public void AddCylinder(Vector3 bottom, float height, float radius, int segments = 8)
        {
            int ring = vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices.Add(bottom + n * radius); normals.Add(n); uvs.Add(new Vector2(i / (float)segments, 0));
                vertices.Add(bottom + n * radius + Vector3.up * height); normals.Add(n); uvs.Add(new Vector2(i / (float)segments, 1));
            }

            for (int i = 0; i < segments; i++)
            {
                int a = ring + i * 2;
                triangles.AddRange(new[] { a, a + 1, a + 3, a, a + 3, a + 2 });
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Unwrapping.GenerateSecondaryUVSet(mesh);
            return mesh;
        }
    }

    private struct Hit { public Vector3 Point; public Vector3 Normal; public float Distance; }

    public static string Generate(GameObject[] roots, string sceneName, Material plinthMat, Material metalMat, Material kerbMat)
    {
        foreach (GameObject root in roots.Where(r => r.name == RootName).ToArray())
            Object.DestroyImmediate(root);

        Terrain terrain = roots.SelectMany(r => r.GetComponentsInChildren<Terrain>(true)).FirstOrDefault(t => t.name == "Terrain");
        float Ground(Vector3 p) => terrain != null ? terrain.SampleHeight(p) + terrain.transform.position.y : 0.74f;

        var plinths = new MeshBuilder();
        var metal = new MeshBuilder();
        var kerbs = new MeshBuilder();
        var report = new List<string>();

        // ---- School: single FBX mesh without collider -> temporary MeshCollider for queries.
        GameObject school = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "sukulyumusak")?.gameObject;
        if (school != null)
        {
            List<Collider> temp = AddTemporaryColliders(school);
            Bounds b = BoundsOf(school);
            List<(Vector3 a, Vector3 b, Vector3 n)> runs = FindWallRuns(temp, b, Ground(b.center) + 0.3f);
            foreach (var run in runs)
                AddPlinth(plinths, run, Ground, 0.6f, 0.07f);
            int pipes = AddDownspouts(metal, temp, b, runs, Ground);
            report.Add($"school: {runs.Count} plinth runs, {pipes} downspouts");
            RemoveTemporaryColliders(temp);
        }

        // ---- Canteen: scaled cube walls.
        Transform kantin = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "Kantin");
        Transform kantinWalls = kantin != null ? kantin.Find("Environment") : null;
        if (kantinWalls != null)
        {
            List<Collider> temp = AddTemporaryColliders(kantinWalls.gameObject, r => r.name.StartsWith("Wall"));
            Bounds b = BoundsOf(kantinWalls.gameObject, r => r.name.StartsWith("Wall"));
            List<(Vector3 a, Vector3 b, Vector3 n)> runs = FindWallRuns(temp, b, Ground(b.center) + 0.25f);
            foreach (var run in runs)
                AddPlinth(plinths, run, Ground, 0.45f, 0.06f);

            int lamps = 0;
            Transform door = kantin.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "doorwayFront");
            if (door != null)
            {
                Bounds doorBounds = BoundsOf(door.gameObject);
                foreach (float side in new[] { -1f, 1f })
                {
                    var origin = new Vector3(doorBounds.center.x + side * (doorBounds.extents.x + 0.45f), doorBounds.max.y + 0.15f, doorBounds.center.z - 3f);
                    if (RaycastAll(temp, new Ray(origin, Vector3.forward), 6f, out Hit hit))
                    {
                        Vector3 p = hit.Point + hit.Normal * 0.07f;
                        metal.AddBox(p, new Vector3(0.18f, 0.26f, 0.12f), Quaternion.LookRotation(-hit.Normal));
                        metal.AddBox(p + hit.Normal * 0.07f + Vector3.down * 0.02f, new Vector3(0.14f, 0.2f, 0.02f), Quaternion.LookRotation(-hit.Normal));
                        lamps++;
                    }
                }
            }

            report.Add($"canteen: {runs.Count} plinth runs, {lamps} wall lamps");
            RemoveTemporaryColliders(temp);
        }

        // ---- Kerb stones around the courtyard sidewalk ring (same rectangle the terrain paint uses).
        Rect ring = Rect.MinMaxRect(80.6f, 115.4f, 117.8f, 155f);
        void KerbLine(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            float length = dir.magnitude;
            int pieces = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
            for (int i = 0; i < pieces; i++)
            {
                Vector3 a = from + dir * (i / (float)pieces);
                Vector3 c = a + dir / pieces * 0.5f;
                c.y = Ground(c) + 0.04f;
                kerbs.AddBox(c, new Vector3(0.16f, 0.2f, length / pieces - 0.01f), Quaternion.LookRotation(dir.normalized));
            }
        }

        float yK = 0f;
        KerbLine(new Vector3(ring.xMin, yK, ring.yMin), new Vector3(ring.xMax, yK, ring.yMin));
        KerbLine(new Vector3(ring.xMin, yK, ring.yMin), new Vector3(ring.xMin, yK, ring.yMax));
        KerbLine(new Vector3(ring.xMax, yK, ring.yMin), new Vector3(ring.xMax, yK, 137f));
        report.Add("kerbs: courtyard ring");

        // ---- Emit merged meshes.
        var rootGo = new GameObject(RootName);
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rootGo, roots[0].scene);
        Emit(rootGo, sceneName, "Plinths", plinths, plinthMat, ShadowCastingMode.Off);
        Emit(rootGo, sceneName, "Metalwork", metal, metalMat, ShadowCastingMode.On);
        Emit(rootGo, sceneName, "Kerbs", kerbs, kerbMat, ShadowCastingMode.Off);
        return string.Join("; ", report);
    }

    private static void Emit(GameObject parent, string sceneName, string name, MeshBuilder builder, Material material, ShadowCastingMode shadows)
    {
        if (builder.IsEmpty)
            return;
        if (!AssetDatabase.IsValidFolder(GeneratedRoot))
            AssetDatabase.CreateFolder("Assets/_Game/Environment", "Generated");

        string path = $"{GeneratedRoot}/{sceneName}_{name}.asset";
        Mesh mesh = builder.Build($"{sceneName}_{name}");
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            mesh = existing;
        }
        else
        {
            AssetDatabase.CreateAsset(mesh, path);
        }

        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadows;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic |
                                                   StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.ContributeGI);
    }

    private static List<Collider> AddTemporaryColliders(GameObject root, System.Func<Renderer, bool> filter = null)
    {
        var list = new List<Collider>();
        foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            Renderer r = f.GetComponent<Renderer>();
            if (f.sharedMesh == null || r == null || (filter != null && !filter(r)))
                continue;
            var c = f.gameObject.AddComponent<MeshCollider>();
            c.sharedMesh = f.sharedMesh;
            list.Add(c);
        }
        Physics.SyncTransforms();
        return list;
    }

    private static void RemoveTemporaryColliders(List<Collider> colliders)
    {
        foreach (Collider c in colliders)
            Object.DestroyImmediate(c);
    }

    private static Bounds BoundsOf(GameObject go, System.Func<Renderer, bool> filter = null)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true).Where(r => filter == null || filter(r)).ToArray();
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    private static bool RaycastAll(List<Collider> colliders, Ray ray, float distance, out Hit hit)
    {
        hit = default;
        float best = float.MaxValue;
        foreach (Collider c in colliders)
        {
            if (c.Raycast(ray, out RaycastHit h, distance) && h.distance < best)
            {
                best = h.distance;
                hit = new Hit { Point = h.point, Normal = h.normal, Distance = h.distance };
            }
        }
        return best < float.MaxValue;
    }

    /// <summary>
    /// Sweeps horizontal rays at plinth height in from each side of the bounds and groups
    /// consecutive hits on the same vertical wall plane into runs (start, end, outward normal).
    /// </summary>
    private static List<(Vector3 a, Vector3 b, Vector3 n)> FindWallRuns(List<Collider> colliders, Bounds bounds, float height)
    {
        const float step = 0.2f;
        var runs = new List<(Vector3, Vector3, Vector3)>();
        var sides = new[]
        {
            (dir: Vector3.forward, tangent: Vector3.right), (dir: Vector3.back, tangent: Vector3.right),
            (dir: Vector3.right, tangent: Vector3.forward), (dir: Vector3.left, tangent: Vector3.forward),
        };

        foreach (var side in sides)
        {
            float tMin = Vector3.Dot(bounds.min, side.tangent);
            float tMax = Vector3.Dot(bounds.max, side.tangent);
            Vector3 faceCenter = bounds.center - side.dir * (Vector3.Dot(bounds.extents, Abs(side.dir)) + 1f);
            float depth = Vector3.Dot(bounds.size, Abs(side.dir)) + 1f;

            var current = new List<Hit>();
            void Flush()
            {
                if (current.Count * step >= 1f)
                {
                    Vector3 n = current[0].Normal;
                    runs.Add((current[0].Point - side.tangent * step * 0.5f, current[^1].Point + side.tangent * step * 0.5f, n));
                }
                current.Clear();
            }

            for (float t = tMin + 0.05f; t <= tMax - 0.05f; t += step)
            {
                Vector3 origin = faceCenter + side.tangent * (t - Vector3.Dot(faceCenter, side.tangent));
                origin.y = height;
                if (RaycastAll(colliders, new Ray(origin, side.dir), depth, out Hit hit) && Vector3.Dot(hit.Normal, -side.dir) > 0.97f)
                {
                    if (current.Count > 0 && Mathf.Abs(hit.Distance - current[^1].Distance) > 0.05f)
                        Flush();
                    current.Add(hit);
                }
                else
                {
                    Flush();
                }
            }
            Flush();
        }

        return runs;
    }

    private static Vector3 Abs(Vector3 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    private static void AddPlinth(MeshBuilder builder, (Vector3 a, Vector3 b, Vector3 n) run, System.Func<Vector3, float> ground, float height, float thickness)
    {
        Vector3 along = run.b - run.a;
        float length = along.magnitude;
        if (length < 0.5f)
            return;
        Vector3 mid = (run.a + run.b) * 0.5f;
        float baseY = ground(mid) - 0.05f;
        Vector3 center = new Vector3(mid.x, baseY + height * 0.5f, mid.z) + run.n * (thickness * 0.5f);
        builder.AddBox(center, new Vector3(length + thickness * 2f, height, thickness), Quaternion.LookRotation(run.n));
    }

    private static int AddDownspouts(MeshBuilder builder, List<Collider> colliders, Bounds bounds, List<(Vector3 a, Vector3 b, Vector3 n)> runs, System.Func<Vector3, float> ground)
    {
        // Outer corners = ends of the outermost run on each side.
        var corners = new List<Vector3>();
        foreach (var group in runs.GroupBy(r => Vector3Int.RoundToInt(r.n)))
        {
            Vector3 key = group.Key;
            var outermost = group.OrderByDescending(r => Vector3.Dot((r.a + r.b) * 0.5f, key)).First();
            foreach (Vector3 end in new[] { outermost.a, outermost.b })
            {
                Vector3 inward = (end == outermost.a ? outermost.b - outermost.a : outermost.a - outermost.b).normalized;
                Vector3 p = end + inward * 0.25f + outermost.n * 0.1f;
                if (corners.All(c => Vector2.Distance(new Vector2(c.x, c.z), new Vector2(p.x, p.z)) > 1.5f))
                    corners.Add(p);
            }
        }

        int count = 0;
        foreach (Vector3 corner in corners)
        {
            // Roof height right behind the pipe.
            Vector3 probe = corner - Vector3.up * 0f;
            var downRay = new Ray(new Vector3(probe.x, bounds.max.y + 2f, probe.z) - Vector3.ProjectOnPlane(corner - bounds.center, Vector3.up).normalized * 0.4f, Vector3.down);
            float top = RaycastAll(colliders, downRay, bounds.size.y + 4f, out Hit roof) ? roof.Point.y : bounds.max.y;
            float bottom = ground(corner) + 0.05f;
            if (top - bottom < 2f)
                continue;
            builder.AddCylinder(new Vector3(corner.x, bottom, corner.z), top - bottom - 0.1f, 0.055f);
            builder.AddBox(new Vector3(corner.x, bottom + 0.12f, corner.z), new Vector3(0.16f, 0.06f, 0.16f), Quaternion.identity); // shoe
            count++;
        }

        return count;
    }
}
