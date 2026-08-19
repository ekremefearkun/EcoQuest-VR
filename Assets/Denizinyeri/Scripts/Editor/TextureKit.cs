using System.IO;
using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Tools
{
    /// <summary>
    /// Sinif icin kucuk, tekrarlanabilir (tileable) dokular uretir.
    /// Duz renkli low-poly gorunumu bozmadan yuzeylere doku detayi katar.
    /// </summary>
    public static class TextureKit
    {
        const string Dir = "Assets/Denizinyeri/Textures";

        public static Texture2D FloorTile(string name)
        {
            return Make(name, 256, 256, (x, y, rnd) =>
            {
                float u = x / 256f, v = y / 256f;
                // 2x2 karo, aralarinda derz. Benek/gurultu bilerek yok:
                // yakindan bakildiginda kumlu bir yuzey hissi veriyordu.
                float gx = Mathf.Min(Frac(u * 2f), 1f - Frac(u * 2f));
                float gy = Mathf.Min(Frac(v * 2f), 1f - Frac(v * 2f));
                float grout = Mathf.SmoothStep(0f, 1f, Mathf.Min(gx, gy) / 0.010f);

                int tile = (Mathf.FloorToInt(u * 2f) + Mathf.FloorToInt(v * 2f)) % 2;
                Color baseCol = tile == 0
                    ? new Color(0.815f, 0.800f, 0.755f)
                    : new Color(0.790f, 0.775f, 0.730f);

                return Color.Lerp(new Color(0.660f, 0.650f, 0.615f), baseCol, grout);
            });
        }

        /// <summary>
        /// Ahsap: tek yonde uzanan ince, duz damar cizgileri.
        /// Sinus bant/dalga yok - dalgali desen yuzeyde kum tepecigi gibi okunuyordu.
        /// Cizgi araliklari sabit tohumlu rastgelelikle degisiyor, boylece
        /// tekrar eden bir bant hissi olusmuyor.
        /// </summary>
        public static Texture2D Wood(string name, Color light, Color dark)
        {
            const int S = 256;
            var rnd = new System.Random(2024);
            var line = new float[S];

            int y = rnd.Next(4);
            while (y < S)
            {
                float strength = 0.30f + (float)rnd.NextDouble() * 0.70f;
                int w = rnd.NextDouble() > 0.80 ? 2 : 1;      // arada bir daha kalin damar
                for (int k = 0; k < w && y + k < S; k++)
                    line[y + k] = Mathf.Max(line[y + k], strength);
                y += 3 + rnd.Next(9);                          // 3-11 px arali
            }

            // Keskin piksel cizgisi kalmasin diye komsularla yumusat
            var soft = new float[S];
            for (int i = 0; i < S; i++)
                soft[i] = line[(i + S - 1) % S] * 0.25f + line[i] * 0.50f + line[(i + 1) % S] * 0.25f;

            return Make(name, S, S, (px, py, _) => Color.Lerp(light, dark, soft[py] * 0.32f));
        }

        public static Texture2D WallPaint(string name, Color c)
        {
            return Make(name, 128, 128, (x, y, rnd) =>
            {
                // Duz boya. Onceden eklenen gurultu, duvarda portakal kabugu dokusu yapiyordu.
                return c;
            });
        }

        /// <summary>Geri donusum kosesi tabelasi: krem zemin, 4 renk kutucugu ve ucgen.</summary>
        public static Texture2D SignBoard(string name)
        {
            const int W = 512, H = 72;
            var px = new Color[W * H];
            Color bg = new Color(0.96f, 0.95f, 0.90f);
            Color ink = new Color(0.20f, 0.34f, 0.24f);
            for (int i = 0; i < px.Length; i++) px[i] = bg;

            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (x < 5 || y < 5 || x > W - 6 || y > H - 6) px[y * W + x] = ink;

            // Sol tarafta geri donusum ucgeni
            Vector2 c0 = new Vector2(48f, H * 0.5f);
            float r = 22f;
            for (int i = 0; i < 3; i++)
            {
                float a0 = Mathf.Deg2Rad * (90f + i * 120f);
                float a1 = Mathf.Deg2Rad * (90f + (i + 1) * 120f - 25f);
                Vector2 p0 = c0 + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r;
                Vector2 p1 = c0 + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r;
                Line(px, W, H, p0, p1, ink, 5f);
            }

            // Sagda 4 kutu rengi
            Color[] cols =
            {
                new Color(0.16f, 0.38f, 0.72f), new Color(0.93f, 0.72f, 0.13f),
                new Color(0.20f, 0.55f, 0.28f), new Color(0.74f, 0.24f, 0.20f)
            };
            for (int i = 0; i < 4; i++)
            {
                int x0 = 110 + i * 98;
                for (int y = 18; y < H - 18; y++)
                    for (int x = x0; x < x0 + 78; x++)
                        px[y * W + x] = cols[i];
            }
            return Save(name, W, H, px);
        }

        /// <summary>Yesil kara tahta: tebesir izleri ve kose koseli bir geri donusum ucgeni.</summary>
        public static Texture2D Chalkboard(string name)
        {
            const int W = 768, H = 256;
            var px = new Color[W * H];
            var rnd = new System.Random(4242);

            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    Color c = new Color(0.10f, 0.22f, 0.16f);
                    // Silinmis tebesir bulutlari (yumusak, piksel gurultusu yok)
                    float smear = Mathf.PerlinNoise(x * 0.010f, y * 0.016f);
                    if (smear > 0.66f) c += new Color(0.09f, 0.11f, 0.09f) * (smear - 0.66f) * 1.8f;
                    px[y * W + x] = c;
                }
            }

            Color chalk = new Color(0.88f, 0.92f, 0.88f);
            // Geri donusum ucgeni (uc ok)
            Vector2 c0 = new Vector2(120, 128);
            float r = 62f;
            for (int i = 0; i < 3; i++)
            {
                float a0 = Mathf.Deg2Rad * (90f + i * 120f);
                float a1 = Mathf.Deg2Rad * (90f + (i + 1) * 120f - 22f);
                Vector2 p0 = c0 + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r;
                Vector2 p1 = c0 + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r;
                Line(px, W, H, p0, p1, chalk, 3f);
                // Ok ucu
                Vector2 dir = (p1 - p0).normalized;
                Vector2 nrm = new Vector2(-dir.y, dir.x);
                Line(px, W, H, p1, p1 - dir * 16f + nrm * 10f, chalk, 3f);
                Line(px, W, H, p1, p1 - dir * 16f - nrm * 10f, chalk, 3f);
            }

            // Sag tarafa birkac tebesir satiri (yazi hissi)
            for (int row = 0; row < 5; row++)
            {
                float y = 60f + row * 30f;
                float x0 = 280f;
                float x1 = x0 + 150f + (float)rnd.NextDouble() * 290f;
                Line(px, W, H, new Vector2(x0, y), new Vector2(x1, y), chalk * 0.75f, 2f);
            }

            return Save(name, W, H, px);
        }

        /// <summary>Geri donusum kutusu etiketi: renkli zemin + beyaz ok ucgeni.</summary>
        public static Texture2D BinLabel(string name, Color bg)
        {
            const int S = 128;
            var px = new Color[S * S];
            for (int i = 0; i < px.Length; i++) px[i] = bg;

            Color white = Color.white;
            Vector2 c0 = new Vector2(S * 0.5f, S * 0.5f);
            float r = S * 0.30f;
            for (int i = 0; i < 3; i++)
            {
                float a0 = Mathf.Deg2Rad * (90f + i * 120f);
                float a1 = Mathf.Deg2Rad * (90f + (i + 1) * 120f - 25f);
                Vector2 p0 = c0 + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r;
                Vector2 p1 = c0 + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r;
                Line(px, S, S, p0, p1, white, 5f);
                Vector2 dir = (p1 - p0).normalized;
                Vector2 nrm = new Vector2(-dir.y, dir.x);
                Line(px, S, S, p1, p1 - dir * 14f + nrm * 9f, white, 5f);
                Line(px, S, S, p1, p1 - dir * 14f - nrm * 9f, white, 5f);
            }
            return Save(name, S, S, px);
        }

        /// <summary>Basit poster: renkli zemin, cerceve ve serit desenler.</summary>
        public static Texture2D Poster(string name, Color bg, Color ink, int style)
        {
            const int W = 256, H = 340;
            var px = new Color[W * H];
            var rnd = new System.Random(91 + style);
            for (int i = 0; i < px.Length; i++) px[i] = bg;

            // Kenar cercevesi
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (x < 8 || y < 8 || x > W - 9 || y > H - 9) px[y * W + x] = ink * 0.85f;

            if (style == 0)
            {
                // Buyuk geri donusum ucgeni
                Vector2 c0 = new Vector2(W * 0.5f, H * 0.62f);
                float r = W * 0.30f;
                for (int i = 0; i < 3; i++)
                {
                    float a0 = Mathf.Deg2Rad * (90f + i * 120f);
                    float a1 = Mathf.Deg2Rad * (90f + (i + 1) * 120f - 25f);
                    Vector2 p0 = c0 + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r;
                    Vector2 p1 = c0 + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r;
                    Line(px, W, H, p0, p1, ink, 10f);
                    Vector2 dir = (p1 - p0).normalized;
                    Vector2 nrm = new Vector2(-dir.y, dir.x);
                    Line(px, W, H, p1, p1 - dir * 26f + nrm * 16f, ink, 10f);
                    Line(px, W, H, p1, p1 - dir * 26f - nrm * 16f, ink, 10f);
                }
                for (int row = 0; row < 2; row++)
                    Line(px, W, H, new Vector2(40, 44 + row * 26), new Vector2(W - 40, 44 + row * 26), ink * 0.9f, 7f);
            }
            else if (style == 1)
            {
                // Renk kutucuklari (kutu renk kodlari afisi)
                Color[] cols =
                {
                    new Color(0.20f, 0.45f, 0.80f), new Color(0.95f, 0.75f, 0.15f),
                    new Color(0.25f, 0.62f, 0.32f), new Color(0.80f, 0.28f, 0.24f)
                };
                for (int i = 0; i < 4; i++)
                {
                    int y0 = 40 + i * 72, y1 = y0 + 54;
                    for (int y = y0; y < y1; y++)
                        for (int x = 26; x < 106; x++)
                            px[y * W + x] = cols[i];
                    Line(px, W, H, new Vector2(120, (y0 + y1) * 0.5f), new Vector2(W - 30, (y0 + y1) * 0.5f), ink, 8f);
                }
            }
            else
            {
                // Sematik dunya / grafik hissi
                for (int i = 0; i < 22; i++)
                {
                    float x0 = (float)rnd.NextDouble() * (W - 60) + 30;
                    float y0 = (float)rnd.NextDouble() * (H - 80) + 40;
                    float w = 18 + (float)rnd.NextDouble() * 60;
                    Line(px, W, H, new Vector2(x0, y0), new Vector2(x0 + w, y0), ink * (0.5f + (float)rnd.NextDouble() * 0.5f), 9f);
                }
            }

            return Save(name, W, H, px);
        }

        // ------------------------------------------------------------------
        // Yardimcilar
        // ------------------------------------------------------------------
        static float Frac(float v) => v - Mathf.Floor(v);

        static float Noise(float x, float y, System.Random rnd)
        {
            return Mathf.PerlinNoise(x * 0.05f + 13.7f, y * 0.05f + 7.3f);
        }

        static void Line(Color[] px, int w, int h, Vector2 a, Vector2 b, Color c, float thickness)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f) + 1;
            float r = thickness * 0.5f;
            for (int s = 0; s <= steps; s++)
            {
                Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
                for (int y = Mathf.FloorToInt(p.y - r); y <= Mathf.CeilToInt(p.y + r); y++)
                {
                    for (int x = Mathf.FloorToInt(p.x - r); x <= Mathf.CeilToInt(p.x + r); x++)
                    {
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        if (Vector2.Distance(new Vector2(x, y), p) > r) continue;
                        px[y * w + x] = c;
                    }
                }
            }
        }

        static Texture2D Make(string name, int w, int h, System.Func<int, int, System.Random, Color> fn)
        {
            var rnd = new System.Random(1234);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = fn(x, y, rnd);
            return Save(name, w, h, px);
        }

        static Texture2D Save(string name, int w, int h, Color[] px)
        {
            Directory.CreateDirectory(Dir);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.SetPixels(px);
            tex.Apply();

            string path = $"{Dir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Bilinear;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 4;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.maxTextureSize = 1024;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
