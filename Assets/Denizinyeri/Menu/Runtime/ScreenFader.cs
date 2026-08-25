using System.Collections;
using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// VR'da sahne gecisi icin kararma. Overlay canvas VR'da islemez, bu yuzden
    /// kameranin onune yerlestirilen kucuk bir yuzey kullanilir; kamera nereye
    /// bakarsa baksin gorus alanini kapatir.
    /// </summary>
    public sealed class ScreenFader : MonoBehaviour
    {
        [SerializeField] private MeshRenderer surface;
        [SerializeField, Min(0.05f)] private float distance = 0.25f;
        [SerializeField, Min(0.05f)] private float fadeSeconds = 0.45f;

        private Material instanced;
        private float alpha;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public bool IsOpaque => alpha >= 0.999f;

        private void Awake()
        {
            if (surface == null)
                surface = GetComponentInChildren<MeshRenderer>(true);

            if (surface != null)
            {
                instanced = surface.material;
                surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                surface.receiveShadows = false;
            }

            SetAlpha(0f);
        }

        private void LateUpdate()
        {
            Camera camera = Camera.main;
            if (camera == null)
                return;

            Transform head = camera.transform;
            transform.SetPositionAndRotation(head.position + head.forward * distance, head.rotation);
        }

        public Coroutine FadeOut() => StartCoroutine(FadeTo(1f));
        public Coroutine FadeIn() => StartCoroutine(FadeTo(0f));

        public void SetOpaqueImmediate() => SetAlpha(1f);

        private IEnumerator FadeTo(float target)
        {
            float start = alpha;
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / fadeSeconds)));
                yield return null;
            }

            SetAlpha(target);
        }

        private void SetAlpha(float value)
        {
            alpha = Mathf.Clamp01(value);
            if (surface == null)
                return;

            if (instanced == null)
                instanced = surface.material;

            Color color = instanced.HasProperty(BaseColorId) ? instanced.GetColor(BaseColorId) : Color.black;
            color.a = alpha;
            if (instanced.HasProperty(BaseColorId))
                instanced.SetColor(BaseColorId, color);
            else
                instanced.color = color;

            surface.enabled = alpha > 0.001f;
        }
    }
}
