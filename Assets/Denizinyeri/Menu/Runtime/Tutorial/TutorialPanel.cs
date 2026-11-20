using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// World-space guidance panel for the tutorial, built in code so it needs no prefab and
    /// cleans up completely. Sized for VR legibility: 1.1 m wide at ~1.5 m, 5.5 cm titles,
    /// 3.7 cm body text, 11 cm tall ray-friendly buttons. Lazily follows the player's view
    /// (re-centres only when it drifts out of a comfortable cone) so it never swims with the head.
    /// </summary>
    public sealed class TutorialPanel : MonoBehaviour
    {
        private const float PixelScale = 0.0011f; // 1 canvas px = 1.1 mm
        private const float Width = 1000f;
        private const float Height = 540f;

        private static readonly Color PanelColor = new(0.06f, 0.1f, 0.14f, 0.94f);
        private static readonly Color Accent = new(0.36f, 0.82f, 0.52f);
        private static readonly Color Warning = new(1f, 0.55f, 0.35f);
        private static readonly Color BodyColor = new(0.84f, 0.89f, 0.93f);
        private static readonly Color SecondaryButtonColor = new(0.2f, 0.27f, 0.34f);

        private Transform head;
        private TMP_Text stepLabel;
        private TMP_Text title;
        private TMP_Text body;
        private Image accentBar;
        private Button primary;
        private Button secondary;
        private TMP_Text primaryLabel;
        private TMP_Text secondaryLabel;
        private Action onPrimary;
        private Action onSecondary;
        private float offCenterTime;
        private Vector3 targetPosition;
        private Quaternion targetRotation;

        public Button PrimaryButton => primary;
        public Button SecondaryButton => secondary;
        public string Title => title != null ? title.text : string.Empty;
        public string Body => body != null ? body.text : string.Empty;

        public static TutorialPanel Create(Transform head, Camera eventCamera, TMP_FontAsset font, Sprite rounded)
        {
            var root = new GameObject("TutorialPanel", typeof(RectTransform));
            var panel = root.AddComponent<TutorialPanel>();
            panel.Build(head, eventCamera, font, rounded);
            return panel;
        }

        private void Build(Transform viewer, Camera eventCamera, TMP_FontAsset font, Sprite rounded)
        {
            head = viewer;
            var rect = (RectTransform)transform;
            rect.sizeDelta = new Vector2(Width, Height);
            rect.localScale = Vector3.one * PixelScale;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eventCamera;
            canvas.sortingOrder = 10;
            gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            gameObject.AddComponent<GraphicRaycaster>(); // mouse / XR Device Simulator in the editor

            Image background = AddImage(transform, "Background", rounded, PanelColor);
            Stretch(background.rectTransform);

            accentBar = AddImage(transform, "Accent", null, Accent);
            Place(accentBar.rectTransform, 0, 0, Width, 10);

            stepLabel = AddText(transform, "Step", font, 26, Accent, FontStyles.Bold);
            Place(stepLabel.rectTransform, 48, -36, 900, 40);
            stepLabel.characterSpacing = 4;

            title = AddText(transform, "Title", font, 54, Color.white, FontStyles.Bold);
            Place(title.rectTransform, 48, -84, 904, 76);

            body = AddText(transform, "Body", font, 36, BodyColor, FontStyles.Normal);
            Place(body.rectTransform, 48, -170, 904, 190);
            body.lineSpacing = 6;

            secondary = AddButton(transform, "Secondary", font, rounded, SecondaryButtonColor, out secondaryLabel);
            Place((RectTransform)secondary.transform, 48, -406, 400, 104);
            secondary.onClick.AddListener(() => onSecondary?.Invoke());

            primary = AddButton(transform, "Primary", font, rounded, Accent, out primaryLabel);
            Place((RectTransform)primary.transform, Width - 48 - 400, -406, 400, 104);
            primaryLabel.color = new Color(0.04f, 0.12f, 0.07f);
            primary.onClick.AddListener(() => onPrimary?.Invoke());

            Recenter(true);
        }

        /// <param name="step">Small caps line, e.g. "ALIŞTIRMA · ADIM 2 / 6".</param>
        /// <param name="primaryText">null hides the primary button (action-driven steps).</param>
        /// <param name="secondaryText">null hides the secondary button.</param>
        public void Show(string step, string heading, string text, string primaryText, Action primaryAction,
            string secondaryText, Action secondaryAction, bool warning = false)
        {
            stepLabel.text = step;
            title.text = heading;
            body.text = text;
            Color tone = warning ? Warning : Accent;
            stepLabel.color = tone;
            accentBar.color = tone;

            onPrimary = primaryAction;
            onSecondary = secondaryAction;
            primary.gameObject.SetActive(!string.IsNullOrEmpty(primaryText));
            secondary.gameObject.SetActive(!string.IsNullOrEmpty(secondaryText));
            primaryLabel.text = primaryText ?? string.Empty;
            secondaryLabel.text = secondaryText ?? string.Empty;
            gameObject.SetActive(true);
        }

        /// <summary>Snap in front of the player now (used when a new step appears far away).</summary>
        public void Recenter(bool immediate)
        {
            if (head == null)
                return;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.forward;
            forward.Normalize();
            targetPosition = head.position + forward * 1.5f + Vector3.down * 0.12f;
            targetRotation = Quaternion.LookRotation(forward, Vector3.up);
            if (immediate)
                transform.SetPositionAndRotation(targetPosition, targetRotation);
        }

        private void LateUpdate()
        {
            if (head == null)
                return;

            // Lazy follow: only re-centre after the panel has been out of a 40 degree cone
            // (or too far / too close) for half a second, then glide there.
            Vector3 toPanel = transform.position - head.position;
            float distance = toPanel.magnitude;
            float angle = Vector3.Angle(Vector3.ProjectOnPlane(head.forward, Vector3.up), Vector3.ProjectOnPlane(toPanel, Vector3.up));
            bool uncomfortable = angle > 40f || distance > 3f || distance < 0.6f;
            offCenterTime = uncomfortable ? offCenterTime + Time.unscaledDeltaTime : 0f;
            if (offCenterTime > 0.5f)
            {
                Recenter(false);
                offCenterTime = 0f;
            }

            float t = 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, targetPosition, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
        }

        private static Image AddImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 0.25f; // softer, larger corner radius
            image.color = color;
            return image;
        }

        private static TMP_Text AddText(Transform parent, string name, TMP_FontAsset font, float size, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            if (font != null)
                text.font = font;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.raycastTarget = false;
            return text;
        }

        private static Button AddButton(Transform parent, string name, TMP_FontAsset font, Sprite sprite, Color color, out TMP_Text label)
        {
            Image image = AddImage(parent, name, sprite, color);
            var button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.selectedColor = Color.white;
            colors.colorMultiplier = 1.2f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            label = AddText(image.transform, "Label", font, 34, Color.white, FontStyles.Bold);
            label.alignment = TextAlignmentOptions.Center;
            Stretch(label.rectTransform);
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>Top-left anchored placement in canvas pixels.</summary>
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x - Width * 0f, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
