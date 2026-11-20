using UnityEngine;

namespace Denizinyeri.Recycling
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class RecyclingFeedbackAudio : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;

        private const int SampleRate = 22050;
        private AudioSource audioSource;
        private AudioClip correctClip;
        private AudioClip incorrectClip;
        private AudioClip completeClip;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.dopplerLevel = 0f;

            correctClip = CreateToneSequence("Correct feedback", 0.34f, 660f, 880f, 0.52f);
            incorrectClip = CreateToneSequence("Incorrect feedback", 0.30f, 220f, 155f, 0.48f);
            completeClip = CreateToneSequence("Round complete feedback", 0.55f, 523.25f, 1046.5f, 0.50f);
        }

        private void OnDestroy()
        {
            // Clips are generated at runtime and are not assets; release them with the component.
            DestroyClip(ref correctClip);
            DestroyClip(ref incorrectClip);
            DestroyClip(ref completeClip);
        }

        private static void DestroyClip(ref AudioClip clip)
        {
            if (clip != null)
                Destroy(clip);
            clip = null;
        }

        public void PlayCorrect()
        {
            Play(correctClip);
        }

        public void PlayIncorrect()
        {
            Play(incorrectClip);
        }

        public void PlayRoundComplete()
        {
            Play(completeClip);
        }

        private void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip, volume);
        }

        private static AudioClip CreateToneSequence(string clipName, float duration, float firstFrequency, float secondFrequency, float amplitude)
        {
            int sampleCount = Mathf.CeilToInt(duration * SampleRate);
            float[] samples = new float[sampleCount];
            float midpoint = duration * 0.5f;

            for (int index = 0; index < sampleCount; index++)
            {
                float time = index / (float)SampleRate;
                float frequency = time < midpoint ? firstFrequency : secondFrequency;
                float attack = Mathf.Clamp01(time / 0.025f);
                float release = Mathf.Clamp01((duration - time) / 0.06f);
                float envelope = Mathf.Min(attack, release);
                samples[index] = Mathf.Sin(2f * Mathf.PI * frequency * time) * amplitude * envelope;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
