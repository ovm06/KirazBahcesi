using UnityEngine;

namespace KirazBahcesi.Core
{
    /// <summary>
    /// Yumuşak, anti-kaygı ses efektleri (ahşap tıkırtısı, yumuşak çan, kurbağa zıplaması).
    /// Hata durumunda ASLA sert buzzer / kırmızı çarpı sesi çalmaz; bunun yerine
    /// merak uyandıran yumuşak bir ipucu tonu üretir.
    /// Harici ses dosyası olmasa bile prosedürel AudioClip üreterek anında çalışır.
    /// </summary>
    public class AudioHelper : MonoBehaviour
    {
        public static AudioHelper Instance { get; private set; }

        [SerializeField] private AudioSource sfxSource;
        private AudioClip _woodTapClip;
        private AudioClip _gentleChimeClip;
        private AudioClip _softHintClip;
        private AudioClip _hopClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

            _woodTapClip = CreateToneClip("WoodTap", 320f, 240f, 0.08f, 0.25f);
            _gentleChimeClip = CreateChordClip("GentleChime", new[] { 523.25f, 659.25f, 783.99f }, 0.35f, 0.22f);
            _softHintClip = CreateToneClip("SoftHint", 392f, 440f, 0.18f, 0.14f);
            _hopClip = CreateToneClip("FrogHop", 280f, 520f, 0.14f, 0.20f);
        }

        public void PlayWoodTap() => Play(_woodTapClip);
        public void PlaySuccessChime() => Play(_gentleChimeClip);
        public void PlayGentleHint() => Play(_softHintClip);
        public void PlayHop() => Play(_hopClip);

        /// <summary>
        /// 1. sınıf için okuma yükünü azaltan Türkçe sesli yönlendirme kancası.
        /// İleride Resources/Voice/ altına MP3/WAV klipler eklendiğinde otomatik oynatır.
        /// </summary>
        public void PlayVoicePrompt(string promptKey, string fallbackSubtitle)
        {
            if (!string.IsNullOrEmpty(promptKey))
            {
                var clip = Resources.Load<AudioClip>($"Voice/{promptKey}");
                if (clip != null)
                {
                    sfxSource.PlayOneShot(clip, 0.9f);
                    return;
                }
            }
            // Ses dosyası yoksa yalnızca nazik bir tık sesi verir (altyazı MascotGuide'da gösterilir)
            PlayWoodTap();
        }

        private void Play(AudioClip clip)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        private static AudioClip CreateToneClip(string name, float startFreq, float endFreq, float duration, float volume)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.FloorToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                float env = Mathf.Sin(t * Mathf.PI); // Yumuşak zarf (tıkırtısız)
                phase += 2f * Mathf.PI * freq / sampleRate;
                data[i] = Mathf.Sin(phase) * env * volume;
            }

            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(string name, float[] freqs, float duration, float volume)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.FloorToInt(sampleRate * duration));
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = (1f - t) * Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * i / sampleRate);
                }
                data[i] = (sum / freqs.Length) * env * volume;
            }

            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
