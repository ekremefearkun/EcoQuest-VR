using UnityEngine;

namespace Denizinyeri.Menu
{
    public enum AudioChannel
    {
        Music = 0,
        Effects = 1
    }

    /// <summary>
    /// Bir AudioSource'u ayarlardaki ses kanalina baglar. Projede AudioMixer
    /// varligi yok; kanal seviyeleri bu bilesenle uygulanir, ana ses ise
    /// AudioListener uzerinden gecer.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class VolumeChannel : MonoBehaviour
    {
        [SerializeField] private AudioChannel channel = AudioChannel.Music;

        [SerializeField, Range(0f, 1f), Tooltip("Kaynagin kendi seviyesi; kanal degeriyle carpilir.")]
        private float baseVolume = 1f;

        private AudioSource source;

        public void Configure(AudioChannel audioChannel, float volume)
        {
            channel = audioChannel;
            baseVolume = Mathf.Clamp01(volume);
        }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            MenuSettings.Changed += ApplyVolume;
            ApplyVolume();
        }

        private void OnDisable()
        {
            MenuSettings.Changed -= ApplyVolume;
        }

        private void ApplyVolume()
        {
            if (source == null)
                return;

            float channelVolume = channel == AudioChannel.Music
                ? MenuSettings.MusicVolume
                : MenuSettings.EffectsVolume;

            source.volume = baseVolume * channelVolume;
        }
    }
}
