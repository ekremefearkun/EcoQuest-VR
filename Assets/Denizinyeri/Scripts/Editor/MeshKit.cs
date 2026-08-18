using System.Collections.Generic;
using UnityEngine;

namespace Denizinyeri.Tools
{
    /// <summary>
    /// Prosedurel low-poly mesh uretimi icin kucuk yardimci kutuphane.
    /// Tum sekiller flat-shaded (her ucgen kendi normaline sahip) uretilir,
    /// bu sayede klasik low-poly gorunum olusur ve normal ortalamasi gerekmez.
    /// </summary>
    public static class MeshKit
    {
        // ------------------------------------------------------------------
        // Mesh yazici
        // ------------------------------------------------------------------
        public class Builder
        {
            public readonly List<Vector3> Verts = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Tris = new List<int>();

            /// <summary>
            /// Konveks bir govdenin yuzeyi icin dortgen ekler. Sira onemli degil:
            /// normal, merkeze gore disari bakacak sekilde otomatik duzeltilir.
            /// </summary>
            public void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 center, float uvScale)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                Vector3 mid = (a + b + c + d) * 0.25f;
                if (Vector3.Dot(n, mid - center) < 0f)
                {
                    // Sirali ters cevir
                    Vector3 t = b; b = d; d = t;
                    n = -n;
                }
                AddQuad(a, b, c, d, n, uvScale);
            }

            public void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 center, float uvScale)
            {
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                Vector3 mid = (a + b + c) / 3f;
                if (Vector3.Dot(n, mid - center) < 0f)
                {
                    Vector3 t = b; b = c; c = t;
                    n = -n;
                }
                AddTri(a, b, c, n, uvScale);
            }

            /// <summary>
            /// a,b,c,d sirasi Cross(b-a, c-a) = n olacak sekilde verilir.
            /// Index sirasi da ayni yonde tutulur: Unity'de goruntulenen yuz, sag el
            /// kuralina gore hesaplanan geometrik normalin baktigi taraftir. Sarim ile
            /// vertex normali ayni yone bakmazsa lightmapper yuzeyin ters tarafini bake eder.
            /// </summary>
            public void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, float uvScale)
            {
                int i = Verts.Count;
                Verts.Add(a); Verts.Add(b); Verts.Add(c); Verts.Add(d);
                for (int k = 0; k < 4; k++) Normals.Add(n);
                Uvs.Add(PlanarUv(a, n, uvScale));
                Uvs.Add(PlanarUv(b, n, uvScale));
                Uvs.Add(PlanarUv(c, n, uvScale));
                Uvs.Add(PlanarUv(d, n, uvScale));
                Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
                Tris.Add(i); Tris.Add(i + 2); Tris.Add(i + 3);
            }

            public void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector3 n, float uvScale)
            {
                int i = Verts.Count;
                Verts.Add(a); Verts.Add(b); Verts.Add(c);
                for (int k = 0; k < 3; k++) Normals.Add(n);
                Uvs.Add(PlanarUv(a, n, uvScale));
                Uvs.Add(PlanarUv(b, n, uvScale));
                Uvs.Add(PlanarUv(c, n, uvScale));
                Tris.Add(i); Tris.Add(i + 1); Tris.Add(i + 2);
            }

            static Vector2 PlanarUv(Vector3 p, Vector3 n, float scale)
            {
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                if (ax >= ay && ax >= az) return new Vector2(p.z, p.y) * scale;
                if (ay >= ax && ay >= az) return new Vector2(p.x, p.z) * scale;
                return new Vector2(p.x, p.y) * scale;
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                m.indexFormat = Verts.Count > 65000
                    ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16;
                m.SetVertices(Verts);
                m.SetNormals(Normals);
                m.SetUVs(0, Uvs);
                m.SetTriangles(Tris, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        // ------------------------------------------------------------------
        // Temel sekiller
        // ------------------------------------------------------------------

        /// <summary>Pahli (chamfer) kutu. Pah, low-poly yuzeylerde kenar isigi olusturur.</summary>
        public static Mesh Box(Vector3 size, float bevel = 0.01f, float uvScale = 1f)
        {
            var b = new Builder();
            WriteBox(b, Vector3.zero, size, bevel, uvScale);
            return b.ToMesh("Box");
        }

        public static void WriteBox(Builder b, Vector3 center, Vector3 size, float bevel, float uvScale)
        {
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            float bv = Mathf.Min(bevel, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.45f);
            bv = Mathf.Max(bv, 0f);

            // Her kosede eksen basina bir vertex: [sx,sy,sz][eksen]
            Vector3 V(int sx, int sy, int sz, int axis)
            {
                float x = sx * (axis == 0 ? hx : hx - bv);
                float y = sy * (axis == 1 ? hy : hy - bv);
                float z = sz * (axis == 2 ? hz : hz - bv);
                return center + new Vector3(x, y, z);
            }

            int[] signs = { -1, 1 };

            // 6 yuz
            for (int axis = 0; axis < 3; axis++)
            {
                foreach (int s in signs)
                {
                    int t1 = (axis + 1) % 3;
                    int t2 = (axis + 2) % 3;
                    Vector3[] q = new Vector3[4];
                    int[,] combo = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } };
                    for (int k = 0; k < 4; k++)
                    {
                        int[] sg = new int[3];
                        sg[axis] = s;
                        sg[t1] = combo[k, 0];
                        sg[t2] = combo[k, 1];
                        q[k] = V(sg[0], sg[1], sg[2], axis);
                    }
                    b.QuadOut(q[0], q[1], q[2], q[3], center, uvScale);
                }
            }

            if (bv <= 0.0001f) return;

            // 12 kenar seridi
            for (int i = 0; i < 3; i++)
            {
                for (int j = i + 1; j < 3; j++)
                {
                    int k = 3 - i - j; // ucuncu eksen
                    foreach (int si in signs)
                    {
                        foreach (int sj in signs)
                        {
                            int[] sgA = new int[3];
                            sgA[i] = si; sgA[j] = sj; sgA[k] = -1;
                            int[] sgB = new int[3];
                            sgB[i] = si; sgB[j] = sj; sgB[k] = 1;

                            Vector3 a1 = V(sgA[0], sgA[1], sgA[2], i);
                            Vector3 a2 = V(sgA[0], sgA[1], sgA[2], j);
                            Vector3 b2 = V(sgB[0], sgB[1], sgB[2], j);
                            Vector3 b1 = V(sgB[0], sgB[1], sgB[2], i);
                            b.QuadOut(a1, a2, b2, b1, center, uvScale);
                        }
                    }
                }
            }

            // 8 kose ucgeni
            foreach (int sx in signs)
                foreach (int sy in signs)
                    foreach (int sz in signs)
                        b.TriOut(V(sx, sy, sz, 0), V(sx, sy, sz, 1), V(sx, sy, sz, 2), center, uvScale);
        }

        /// <summary>Y ekseni boyunca silindir / konik. Kapaklar dahil.</summary>
        public static Mesh Cylinder(float radiusBottom, float radiusTop, float height, int sides = 12,
                                    bool capBottom = true, bool capTop = true, float uvScale = 1f)
        {
            var b = new Builder();
            WriteCylinder(b, Vector3.zero, radiusBottom, radiusTop, height, sides, capBottom, capTop, uvScale);
            return b.ToMesh("Cylinder");
        }

        public static void WriteCylinder(Builder b, Vector3 center, float rBottom, float rTop, float height,
                                         int sides, bool capBottom, bool capTop, float uvScale)
        {
            sides = Mathf.Max(3, sides);
            float hy = height * 0.5f;
            Vector3 bc = center + Vector3.down * hy;
            Vector3 tc = center + Vector3.up * hy;

            Vector3 Ring(float r, float y, int i)
            {
                float a = Mathf.PI * 2f * i / sides;
                return center + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            }

            for (int i = 0; i < sides; i++)
            {
                int n = (i + 1) % sides;
                Vector3 b0 = Ring(rBottom, -hy, i);
                Vector3 b1 = Ring(rBottom, -hy, n);
                Vector3 t1 = Ring(rTop, hy, n);
                Vector3 t0 = Ring(rTop, hy, i);

                if (rBottom < 0.0005f) b.TriOut(t0, t1, bc, center, uvScale);
                else if (rTop < 0.0005f) b.TriOut(b0, b1, tc, center, uvScale);
                else b.QuadOut(b0, b1, t1, t0, center, uvScale);

                if (capBottom && rBottom > 0.0005f) b.TriOut(bc, b0, b1, center, uvScale);
                if (capTop && rTop > 0.0005f) b.TriOut(tc, t0, t1, center, uvScale);
            }
        }

        /// <summary>
        /// Duz panel: UV'ler 0..1 araligina yayilir, yani afis / tahta / etiket gibi
        /// dokusu tam oturmasi gereken yuzeyler icin uygundur.
        /// Iki yuzlu uretilir; boylece hangi tarafa yerlestirilirse yerlestirilsin gorunur kalir.
        /// </summary>
        public static Mesh Panel(Vector2 size)
        {
            float hx = size.x * 0.5f, hy = size.y * 0.5f;
            var m = new Mesh { name = "Panel" };
            m.SetVertices(new List<Vector3>
            {
                // on yuz
                new Vector3(-hx, -hy, 0f), new Vector3(hx, -hy, 0f),
                new Vector3(hx, hy, 0f), new Vector3(-hx, hy, 0f),
                // arka yuz (ayni konum, ters normal)
                new Vector3(-hx, -hy, 0f), new Vector3(hx, -hy, 0f),
                new Vector3(hx, hy, 0f), new Vector3(-hx, hy, 0f)
            });
            m.SetNormals(new List<Vector3>
            {
                Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward,
                Vector3.back, Vector3.back, Vector3.back, Vector3.back
            });
            m.SetUVs(0, new List<Vector2>
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f)
            });
            m.SetTriangles(new List<int>
            {
                0, 1, 2, 0, 2, 3,   // on yuz (+Z)
                4, 6, 5, 4, 7, 6    // arka yuz (-Z)
            }, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Dusuk cozunurluklu UV kure.</summary>
        public static Mesh Sphere(float radius, int segments = 12, int rings = 8, float uvScale = 1f)
        {
            var b = new Builder();
            WriteSphere(b, Vector3.zero, radius, segments, rings, uvScale);
            return b.ToMesh("Sphere");
        }

        public static void WriteSphere(Builder b, Vector3 center, float radius, int segments, int rings, float uvScale)
        {
            segments = Mathf.Max(3, segments);
            rings = Mathf.Max(2, rings);

            Vector3 P(int seg, int ring)
            {
                float u = Mathf.PI * 2f * seg / segments;
                float v = Mathf.PI * ring / rings;
                return center + new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u)) * radius;
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int s2 = (s + 1) % segments;
                    Vector3 a = P(s, r);
                    Vector3 bb = P(s2, r);
                    Vector3 c = P(s2, r + 1);
                    Vector3 d = P(s, r + 1);
                    if (r == 0) b.TriOut(a, c, d, center, uvScale);
                    else if (r == rings - 1) b.TriOut(a, bb, c, center, uvScale);
                    else b.QuadOut(a, bb, c, d, center, uvScale);
                }
            }
        }

        // ------------------------------------------------------------------
        // Parca birlestirme (prop basina tek mesh + submesh)
        // ------------------------------------------------------------------
        public struct Part
        {
            public Mesh Mesh;
            public Matrix4x4 Trs;
            public int Material;

            public Part(Mesh mesh, Matrix4x4 trs, int material)
            {
                Mesh = mesh; Trs = trs; Material = material;
            }
        }

        /// <summary>
        /// Parcalari tek bir mesh'te birlestirir; her malzeme kendi submesh'ine gider.
        /// Donen mesh'in submesh sirasi, kullanilan malzeme indekslerinin artan sirasidir
        /// (usedMaterials cikti parametresi ile eslesir).
        /// </summary>
        public static Mesh Combine(string name, List<Part> parts, out List<int> usedMaterials)
        {
            usedMaterials = new List<int>();
            foreach (var p in parts)
                if (!usedMaterials.Contains(p.Material)) usedMaterials.Add(p.Material);
            usedMaterials.Sort();

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var subTris = new List<List<int>>();

            for (int i = 0; i < usedMaterials.Count; i++) subTris.Add(new List<int>());

            foreach (var p in parts)
            {
                int sub = usedMaterials.IndexOf(p.Material);
                int baseIndex = verts.Count;

                var pv = p.Mesh.vertices;
                var pn = p.Mesh.normals;
                var pu = p.Mesh.uv;
                for (int i = 0; i < pv.Length; i++)
                {
                    verts.Add(p.Trs.MultiplyPoint3x4(pv[i]));
                    normals.Add(p.Trs.MultiplyVector(pn[i]).normalized);
                    uvs.Add(i < pu.Length ? pu[i] : Vector2.zero);
                }

                var pt = p.Mesh.triangles;
                var target = subTris[sub];
                for (int i = 0; i < pt.Length; i++) target.Add(pt[i] + baseIndex);
            }

            var m = new Mesh { name = name };
            m.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(verts);
            m.SetNormals(normals);
            m.SetUVs(0, uvs);
            m.subMeshCount = subTris.Count;
            for (int i = 0; i < subTris.Count; i++) m.SetTriangles(subTris[i], i);
            m.RecalculateBounds();
            return m;
        }
    }
}
