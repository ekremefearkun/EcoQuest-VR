using UnityEngine;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Menunun arayuz sesleri. Tek kaynak uzerinden calar; seviye ayarlardaki
    /// efekt kanalindan gelir, ana ses zaten AudioListener uzerinde uygulanir.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class MenuAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip hoverClip;
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioClip backClip;

        private AudioSource source;

        public static MenuAudio Instance { get; private set; }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Configure(AudioClip hover, AudioClip click, AudioClip back)
        {
            hoverClip = hover;
            clickClip = click;
            backClip = back;
        }

        public void PlayHover() => Play(hoverClip, 0.45f);
        public void PlayClick() => Play(clickClip, 1f);
        public void PlayBack() => Play(backClip != null ? backClip : clickClip, 0.8f);

        private void Play(AudioClip clip, float scale)
        {
            if (clip == null || source == null)
                return;

            float volume = MenuSettings.EffectsVolume * scale;
            if (volume <= 0.001f)
                return;

            source.PlayOneShot(clip, volume);
        }
    }
}
