using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Menu.Editor
{
    /// <summary>
    /// Menunun tum arayuz gorselleri kodla uretilir: yuvarlak kose panelleri,
    /// dugme zeminleri ve ikonlar. Proje zaten dokularini uretiyor
    /// (Scripts/Editor/TextureKit.cs); ayni yaklasim burada da surdurulur, boylece
    /// disaridan sprite paketi gerekmez ve renk/kose degeri tek yerden degisir.
    ///
    /// Butun gorseller beyaz + alfa uretilir; renk, Image.color ile verilir.
    /// </summary>
    public static class MenuTextureKit
    {
        public const string Root = "Assets/Denizinyeri/Menu/Textures";

        public const string Panel = Root + "/T_Menu_Panel.png";
        public const string Card = Root + "/T_Menu_Card.png";
        public const string Outline = Root + "/T_Menu_Outline.png";
        public const string Bar = Root + "/T_Menu_Bar.png";
        public const string Circle = Root + "/T_Menu_Circle.png";
        public const string IconPlay = Root + "/T_Icon_Play.png";
        public const string IconLevels = Root + "/T_Icon_Levels.png";
        public const string IconHowTo = Root + "/T_Icon_HowTo.png";
        public const string IconSettings = Root + "/T_Icon_Settings.png";
        public const string IconCredits = Root + "/T_Icon_Credits.png";
        public const string IconExit = Root + "/T_Icon_Exit.png";
        public const string IconBack = Root + "/T_Icon_Back.png";
        public const string IconStar = Root + "/T_Icon_Star.png";
        public const string IconLock = Root + "/T_Icon_Lock.png";

        /// <summary>Kenar yumusatma genisligi (piksel). Tek yerden ayarlanir.</summary>
        private const float EdgeSoftness = 1.35f;

        public static void GenerateAll()
        {
            EnsureFolder(Root);

            // 9-dilim paneller: kenar payi yaricaptan buyuk olmali, yoksa
            // gerilirken koseler bozulur.
            SaveShape(Panel, 96, 96, p => RoundedRect(p, new Vector2(48f, 48f), 26f), new Vector4(30, 30, 30, 30));
            SaveShape(Card, 64, 64, p => RoundedRect(p, new Vector2(32f, 32f), 16f), new Vector4(20, 20, 20, 20));
            SaveShape(Outline, 64, 64, p => Ring(RoundedRect(p, new Vector2(32f, 32f), 16f), 2.5f), new Vector4(20, 20, 20, 20));
            SaveShape(Bar, 32, 32, p => RoundedRect(p, new Vector2(16f, 16f), 15f), new Vector4(15, 15, 15, 15));
            SaveShape(Circle, 64, 64, p => p.magnitude - 31f, Vector4.zero);

            SaveShape(IconPlay, 128, 128, p => Polygon(p, Triangle(44f)), Vector4.zero);
            SaveShape(IconLevels, 128, 128, LevelsIcon, Vector4.zero);
            SaveShape(IconHowTo, 128, 128, HowToIcon, Vector4.zero);
            SaveShape(IconSettings, 128, 128, GearIcon, Vector4.zero);
            SaveShape(IconCredits, 128, 128, p => Polygon(p, Star(4, 52f, 14f, 45f)), Vector4.zero);
            SaveShape(IconExit, 128, 128, PowerIcon, Vector4.zero);
            SaveShape(IconBack, 128, 128, ChevronIcon, Vector4.zero);
            SaveShape(IconStar, 128, 128, p => Polygon(p, Star(5, 56f, 24f, 90f)), Vector4.zero);
            SaveShape(IconLock, 128, 128, LockIcon, Vector4.zero);

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Sekli isaretli mesafe fonksiyonundan piksellere dokur. Negatif deger
        /// seklin icini, sifir kenari gosterir; gecis <see cref="EdgeSoftness"/>
        /// piksel boyunca yumusatilir.
        /// </summary>
        private static void SaveShape(string path, int width, int height, Func<Vector2, float> distance, Vector4 border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Piksel merkezleri: sekil dokunun tam ortasina otursun.
                    var point = new Vector2(x + 0.5f - width * 0.5f, y + 0.5f - height * 0.5f);
                    float alpha = Mathf.Clamp01(0.5f - distance(point) / EdgeSoftness);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            File.WriteAllBytes(ToSystemPath(path), texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = Mathf.Max(width, height);
            importer.SaveAndReimport();
        }

        // --- Sekil fonksiyonlari ---------------------------------------------

        private static float RoundedRect(Vector2 point, Vector2 halfSize, float radius)
        {
            Vector2 outside = new(
                Mathf.Abs(point.x) - halfSize.x + radius,
                Mathf.Abs(point.y) - halfSize.y + radius);

            float outsideDistance = new Vector2(Mathf.Max(outside.x, 0f), Mathf.Max(outside.y, 0f)).magnitude;
            float insideDistance = Mathf.Min(Mathf.Max(outside.x, outside.y), 0f);
            return outsideDistance + insideDistance - radius;
        }

        /// <summary>Dolu sekli belli kalinlikta cerceveye cevirir.</summary>
        private static float Ring(float distance, float halfThickness) => Mathf.Abs(distance) - halfThickness;

        private static float Circle2(Vector2 point, Vector2 center, float radius) => (point - center).magnitude - radius;

        private static float Union(float a, float b) => Mathf.Min(a, b);
        private static float Subtract(float shape, float hole) => Mathf.Max(shape, -hole);

        private static float Polygon(Vector2 point, IReadOnlyList<Vector2> vertices)
        {
            float distance = Vector2.Dot(point - vertices[0], point - vertices[0]);
            float sign = 1f;

            for (int i = 0, j = vertices.Count - 1; i < vertices.Count; j = i++)
            {
                Vector2 edge = vertices[j] - vertices[i];
                Vector2 toPoint = point - vertices[i];
                float projection = Mathf.Clamp01(Vector2.Dot(toPoint, edge) / Vector2.Dot(edge, edge));
                Vector2 closest = toPoint - edge * projection;
                distance = Mathf.Min(distance, Vector2.Dot(closest, closest));

                // Kenar gecislerini sayarak ic/dis isaretini bul.
                bool c1 = point.y >= vertices[i].y;
                bool c2 = point.y < vertices[j].y;
                bool c3 = edge.x * toPoint.y > edge.y * toPoint.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                    sign = -sign;
            }

            return sign * Mathf.Sqrt(distance);
        }

        private static Vector2[] Triangle(float radius)
        {
            return new[]
            {
                Polar(radius, 0f),
                Polar(radius, 120f),
                Polar(radius, 240f)
            };
        }

        private static Vector2[] Star(int points, float outerRadius, float innerRadius, float startAngle)
        {
            var vertices = new Vector2[points * 2];
            for (int index = 0; index < points * 2; index++)
            {
                float angle = startAngle + index * 180f / points;
                vertices[index] = Polar(index % 2 == 0 ? outerRadius : innerRadius, angle);
            }

            return vertices;
        }

        private static Vector2 Polar(float radius, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians) * radius, Mathf.Sin(radians) * radius);
        }

        private static float LevelsIcon(Vector2 point)
        {
            const float offset = 26f;
            const float half = 20f;
            const float radius = 6f;

            float result = RoundedRect(point - new Vector2(-offset, offset), new Vector2(half, half), radius);
            result = Union(result, RoundedRect(point - new Vector2(offset, offset), new Vector2(half, half), radius));
            result = Union(result, RoundedRect(point - new Vector2(-offset, -offset), new Vector2(half, half), radius));
            result = Union(result, RoundedRect(point - new Vector2(offset, -offset), new Vector2(half, half), radius));
            return result;
        }

        /// <summary>Soru isareti yerine okunakli bir "i" rozeti: cember + govde.</summary>
        private static float HowToIcon(Vector2 point)
        {
            float badge = Ring(Circle2(point, Vector2.zero, 48f), 6f);
            float dot = Circle2(point, new Vector2(0f, 24f), 7f);
            float stem = RoundedRect(point - new Vector2(0f, -8f), new Vector2(6.5f, 22f), 6f);
            return Union(Union(badge, dot), stem);
        }

        private static float GearIcon(Vector2 point)
        {
            float body = Circle2(point, Vector2.zero, 34f);
            for (int index = 0; index < 8; index++)
            {
                float angle = index * 45f;
                Vector2 toothCenter = Polar(40f, angle);
                Vector2 local = Rotate(point - toothCenter, -angle);
                body = Union(body, RoundedRect(local, new Vector2(13f, 9f), 4f));
            }

            return Subtract(body, Circle2(point, Vector2.zero, 15f));
        }

        private static float PowerIcon(Vector2 point)
        {
            float ring = Ring(Circle2(point, Vector2.zero, 40f), 7f);

            // Cemberin ust kismi kesilerek klasik guc simgesi boslugu acilir.
            float gap = RoundedRect(point - new Vector2(0f, 42f), new Vector2(16f, 22f), 4f);
            float body = Subtract(ring, gap);
            float stem = RoundedRect(point - new Vector2(0f, 30f), new Vector2(7f, 28f), 7f);
            return Union(body, stem);
        }

        /// <summary>Sola bakan ok ucu: geri dugmesi icin.</summary>
        private static float ChevronIcon(Vector2 point)
        {
            // Saga bakan sekil x ekseninde aynalanir.
            Vector2 mirrored = new(-point.x, point.y);
            float upper = RoundedRect(Rotate(mirrored - new Vector2(4f, 18f), -45f), new Vector2(8f, 30f), 7f);
            float lower = RoundedRect(Rotate(mirrored - new Vector2(4f, -18f), 45f), new Vector2(8f, 30f), 7f);
            return Union(upper, lower);
        }

        private static float LockIcon(Vector2 point)
        {
            float body = RoundedRect(point - new Vector2(0f, -18f), new Vector2(34f, 28f), 9f);
            float shackle = Subtract(
                Ring(Circle2(point, new Vector2(0f, 18f), 22f), 7f),
                RoundedRect(point - new Vector2(0f, -12f), new Vector2(30f, 24f), 0f));
            return Union(body, shackle);
        }

        private static Vector2 Rotate(Vector2 point, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(point.x * cos - point.y * sin, point.x * sin + point.y * cos);
        }

        private static string ToSystemPath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            return Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent ?? "Assets", name);
        }
    }
}
