using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Denizinyeri.Menu.Editor
{
    /// <summary>
    /// Menu arayuzunun yapi taslari. Yerlesim sol-ust kokenli calisir:
    /// <c>Place(x, y, genislik, yukseklik)</c> cagrisinda x saga, y asagi buyur.
    /// Boylece kod, tasarimda olculen degerlerle birebir okunur.
    ///
    /// Metot adlari Make... ile baslar: sinif icinde Button, Slider gibi
    /// UnityEngine.UI turleriyle ad cakismasi olmasin.
    /// </summary>
    public static class MenuUiKit
    {
        // --- Renk paleti (tek kaynak) ---
        public static readonly Color Backdrop = new(0.035f, 0.070f, 0.062f, 0.96f);
        public static readonly Color Surface = new(1f, 1f, 1f, 0.055f);
        public static readonly Color SurfaceStrong = new(1f, 1f, 1f, 0.10f);
        public static readonly Color Stroke = new(1f, 1f, 1f, 0.13f);
        public static readonly Color Accent = new(0.18f, 0.82f, 0.56f);
        public static readonly Color AccentDim = new(0.18f, 0.82f, 0.56f, 0.22f);
        public static readonly Color Ink = new(0.03f, 0.10f, 0.08f);
        public static readonly Color TextPrimary = new(0.93f, 0.97f, 0.95f);
        public static readonly Color TextMuted = new(0.60f, 0.71f, 0.68f);
        public static readonly Color Danger = new(0.90f, 0.34f, 0.29f);

        public static TMP_FontAsset Font { get; set; }

        private static readonly Dictionary<string, Sprite> SpriteCache = new();

        public static Sprite LoadSprite(string path)
        {
            if (SpriteCache.TryGetValue(path, out Sprite cached) && cached != null)
                return cached;

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            SpriteCache[path] = sprite;
            return sprite;
        }

        public static void ClearCache() => SpriteCache.Clear();

        // --- Temel yerlesim -------------------------------------------------

        public static RectTransform Create(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.localScale = Vector3.one;
            return rect;
        }

        /// <summary>Sol-ust kokenli yerlestirme.</summary>
        public static RectTransform Place(this RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        /// <summary>Ebeveyni tamamen kaplar, istege bagli kenar payiyla.</summary>
        public static RectTransform Fill(this RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
            return rect;
        }

        public static Image MakePanel(string name, Transform parent, Color color, string spritePath = null)
        {
            RectTransform rect = Create(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(spritePath ?? MenuTextureKit.Panel);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image MakeIcon(string name, Transform parent, string spritePath, Color color)
        {
            RectTransform rect = Create(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(spritePath);
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI MakeText(
            string name,
            Transform parent,
            string content,
            float size,
            Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft,
            FontStyles style = FontStyles.Normal)
        {
            RectTransform rect = Create(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null)
                text.font = Font;

            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        // --- Dugmeler -------------------------------------------------------

        public sealed class ButtonParts
        {
            public RectTransform Rect;
            public Button Button;
            public MenuButton Behaviour;
            public Image Background;
            public Image Icon;
            public TextMeshProUGUI Label;
        }

        /// <summary>
        /// Menu dugmesi: zemin + istege bagli ikon + yazi. Button'in kendi renk
        /// gecisi kapatilir; renkleri MenuButton yonetir ki yazi ve ikon da donsun.
        /// </summary>
        public static ButtonParts MakeButton(
            string name,
            Transform parent,
            string label,
            float fontSize = 30f,
            string iconPath = null,
            Color? fill = null,
            Color? hover = null,
            Color? content = null,
            Color? hoverContent = null,
            bool backSound = false,
            bool centered = false)
        {
            RectTransform rect = Create(name, parent);
            var background = rect.gameObject.AddComponent<Image>();
            background.sprite = LoadSprite(MenuTextureKit.Card);
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 1f;
            background.color = fill ?? Surface;
            background.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            Image icon = null;
            float textLeft = centered ? 0f : 30f;
            if (!string.IsNullOrEmpty(iconPath))
            {
                icon = MakeIcon("Icon", rect, iconPath, content ?? TextPrimary);
                RectTransform iconRect = icon.rectTransform;
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.sizeDelta = new Vector2(34f, 34f);
                iconRect.anchoredPosition = new Vector2(28f, 0f);
                textLeft = 82f;
            }

            TextMeshProUGUI text = MakeText("Label", rect, label, fontSize, content ?? TextPrimary);
            RectTransform textRect = text.rectTransform;
            textRect.Fill();
            textRect.offsetMin = new Vector2(textLeft, 0f);
            textRect.offsetMax = new Vector2(centered ? 0f : -26f, 0f);
            text.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.NoWrap;

            var behaviour = rect.gameObject.AddComponent<MenuButton>();
            behaviour.Configure(
                background,
                text,
                icon,
                fill ?? Surface,
                hover ?? Accent,
                content ?? TextPrimary,
                hoverContent ?? Ink,
                backSound);

            return new ButtonParts
            {
                Rect = rect,
                Button = button,
                Behaviour = behaviour,
                Background = background,
                Icon = icon,
                Label = text
            };
        }

        // --- Kaydirici ------------------------------------------------------

        public static Slider MakeSlider(string name, Transform parent, float min, float max)
        {
            RectTransform rect = Create(name, parent);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;

            Image background = MakePanel("Background", rect, SurfaceStrong, MenuTextureKit.Bar);
            background.raycastTarget = true;
            RectTransform backgroundRect = background.rectTransform;
            backgroundRect.anchorMin = new Vector2(0f, 0.5f);
            backgroundRect.anchorMax = new Vector2(1f, 0.5f);
            backgroundRect.pivot = new Vector2(0.5f, 0.5f);
            backgroundRect.offsetMin = new Vector2(0f, -9f);
            backgroundRect.offsetMax = new Vector2(0f, 9f);

            RectTransform fillArea = Create("Fill Area", rect);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.offsetMin = new Vector2(0f, -9f);
            fillArea.offsetMax = new Vector2(0f, 9f);

            Image fill = MakePanel("Fill", fillArea, Accent, MenuTextureKit.Bar);
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fillRect.sizeDelta = Vector2.zero;

            RectTransform handleArea = Create("Handle Slide Area", rect);
            handleArea.Fill();
            handleArea.offsetMin = new Vector2(18f, 0f);
            handleArea.offsetMax = new Vector2(-18f, 0f);

            Image handle = MakePanel("Handle", handleArea, Color.white, MenuTextureKit.Circle);
            handle.type = Image.Type.Simple;
            handle.raycastTarget = true;
            RectTransform handleRect = handle.rectTransform;
            handleRect.anchorMin = new Vector2(0f, 0.5f);
            handleRect.anchorMax = new Vector2(0f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(36f, 36f);

            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        // --- Secenek serisi -------------------------------------------------

        public static SegmentedControl MakeSegmented(string name, Transform parent, IReadOnlyList<string> options, float height = 54f, float spacing = 8f)
        {
            RectTransform rect = Create(name, parent);
            var control = rect.gameObject.AddComponent<SegmentedControl>();

            var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            var segments = new List<SegmentedControl.Segment>(options.Count);
            foreach (string option in options)
            {
                ButtonParts parts = MakeButton(
                    $"Option_{option}",
                    rect,
                    option,
                    24f,
                    null,
                    Surface,
                    Accent,
                    TextMuted,
                    Ink,
                    false,
                    true);

                parts.Rect.sizeDelta = new Vector2(0f, height);

                // Secili durumu SegmentedControl boyuyor; MenuButton'in renk
                // yonetimi kapatilir, yalnizca ses/titresim/buyume kalir.
                parts.Behaviour.Configure(null, null, null, Surface, Accent, TextMuted, Ink, false);

                segments.Add(new SegmentedControl.Segment
                {
                    button = parts.Button,
                    background = parts.Background,
                    label = parts.Label
                });
            }

            control.Configure(segments, Accent, Surface, Ink, TextMuted);
            return control;
        }

        /// <summary>Etiket + denetim satiri. Ayar sayfasindaki her satir bu bicimde.</summary>
        public static RectTransform MakeRow(string name, Transform parent, string label, float labelWidth, float height, out RectTransform controlArea)
        {
            RectTransform row = Create(name, parent);
            row.sizeDelta = new Vector2(0f, height);

            TextMeshProUGUI text = MakeText("Label", row, label, 25f, TextPrimary);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = new Vector2(0f, 0f);
            textRect.anchorMax = new Vector2(0f, 1f);
            textRect.pivot = new Vector2(0f, 0.5f);
            textRect.sizeDelta = new Vector2(labelWidth, 0f);
            textRect.anchoredPosition = new Vector2(2f, 0f);
            text.alignment = TextAlignmentOptions.Left;

            controlArea = Create("Control", row);
            controlArea.anchorMin = Vector2.zero;
            controlArea.anchorMax = Vector2.one;
            controlArea.pivot = new Vector2(0.5f, 0.5f);
            controlArea.offsetMin = new Vector2(labelWidth + 12f, 0f);
            controlArea.offsetMax = Vector2.zero;
            return row;
        }

        public static VerticalLayoutGroup MakeColumn(RectTransform rect, float spacing, RectOffset padding = null)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childAlignment = TextAnchor.UpperLeft;
            return layout;
        }
    }
}
