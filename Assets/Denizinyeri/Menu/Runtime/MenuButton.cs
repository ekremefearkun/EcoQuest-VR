using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Menu dugmelerinin ortak davranisi: uzerine gelince buyume ve renk vurgusu,
    /// ses ve kumandada kisa titresim. Button'in kendi renk gecisi kapatilir,
    /// renkleri buradan yonetiriz ki metin ve ikon da birlikte degissin.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image icon;

        [SerializeField] private Color normalColor = new(0.09f, 0.16f, 0.15f, 0.92f);
        [SerializeField] private Color hoverColor = new(0.16f, 0.78f, 0.55f, 1f);
        [SerializeField] private Color normalContentColor = Color.white;
        [SerializeField] private Color hoverContentColor = new(0.04f, 0.11f, 0.09f);

        [SerializeField, Tooltip("Uzerine gelince uygulanan buyume.")]
        private float hoverScale = 1.035f;

        [SerializeField] private bool playsBackSound;

        private Button button;
        private RectTransform rect;
        private bool hovered;
        private Vector3 baseScale = Vector3.one;
        private int lastPointerClickFrame = -1;

        private void Awake()
        {
            button = GetComponent<Button>();
            rect = (RectTransform)transform;
            baseScale = rect.localScale;
            ApplyColors(false);
        }

        private void OnDisable()
        {
            hovered = false;
            if (rect != null)
                rect.localScale = baseScale;
            ApplyColors(false);
        }

        private void Update()
        {
            if (rect == null)
                return;

            bool active = hovered && button != null && button.interactable;
            Vector3 target = active ? baseScale * hoverScale : baseScale;
            rect.localScale = Vector3.Lerp(rect.localScale, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR
            // XR Device Simulator bazen isin hover bilgisini gonderirken UI Press
            // olayini iletmiyor. Gercek XR girisine dokunmadan Editor'de sol fareyi
            // isin uzerindeki buton icin yedek tetik olarak kullan.
            if (hovered && button != null && button.interactable &&
                Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame &&
                lastPointerClickFrame != Time.frameCount)
            {
                button.onClick.Invoke();
                if (playsBackSound)
                    MenuAudio.Instance?.PlayBack();
                else
                    MenuAudio.Instance?.PlayClick();
            }
#endif
        }

        public void Configure(Image backgroundImage, TMP_Text text, Image iconImage, Color normal, Color hover, Color content, Color hoverContent, bool backSound)
        {
            background = backgroundImage;
            label = text;
            icon = iconImage;
            normalColor = normal;
            hoverColor = hover;
            normalContentColor = content;
            hoverContentColor = hoverContent;
            playsBackSound = backSound;
            ApplyColors(false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button == null || !button.interactable)
                return;

            hovered = true;
            ApplyColors(true);
            MenuAudio.Instance?.PlayHover();
            SendHaptics(eventData, 0.12f, 0.03f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            ApplyColors(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (button == null || !button.interactable)
                return;

            lastPointerClickFrame = Time.frameCount;

            if (playsBackSound)
                MenuAudio.Instance?.PlayBack();
            else
                MenuAudio.Instance?.PlayClick();

            SendHaptics(eventData, 0.35f, 0.06f);
        }

        private void ApplyColors(bool hover)
        {
            bool usable = button == null || button.interactable;
            float dim = usable ? 1f : 0.45f;

            if (background != null)
            {
                Color color = hover && usable ? hoverColor : normalColor;
                background.color = new Color(color.r, color.g, color.b, color.a * (usable ? 1f : 0.6f));
            }

            Color contentColor = hover && usable ? hoverContentColor : normalContentColor;
            contentColor = new Color(contentColor.r, contentColor.g, contentColor.b, contentColor.a * dim);

            if (label != null)
                label.color = contentColor;
            if (icon != null)
                icon.color = contentColor;
        }

        /// <summary>Isin hangi kumandadan geldiyse titresim oraya gider.</summary>
        private static void SendHaptics(PointerEventData eventData, float amplitude, float duration)
        {
            if (!MenuSettings.Haptics)
                return;

            if (eventData is TrackedDeviceEventData tracked &&
                tracked.interactor is XRBaseInputInteractor interactor)
            {
                interactor.SendHapticImpulse(amplitude, duration);
            }
        }

        /// <summary>Dugme kilitli/acik durumu degistiginde renkleri tazeler.</summary>
        public void RefreshInteractableVisuals()
        {
            ApplyColors(hovered);
        }
    }
}
