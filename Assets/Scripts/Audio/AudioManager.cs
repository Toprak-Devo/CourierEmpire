using UnityEngine;

namespace CourierEmpire.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public bool IsSfxEnabled { get; private set; } = true;
        public bool IsMusicEnabled { get; private set; } = true;

        private AudioSource _sfxSource;
        private AudioSource _musicSource;
        private AudioClip _musicClip;
        private AudioClip _clickClip;
        private AudioClip _coinClip;
        private AudioClip _upgradeClip;
        private AudioClip _penaltyClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            IsSfxEnabled = PlayerPrefs.GetInt("CE_SFX", 1) == 1;
            IsMusicEnabled = PlayerPrefs.GetInt("CE_MUSIC", 1) == 1;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.volume = 0.14f;
            _musicClip = CreateAmbientLoopClip();
            _musicSource.clip = _musicClip;

            _clickClip = CreateToneClip("SFX_Click", 650f, 450f, 0.05f, 0.25f);
            _coinClip = CreateToneClip("SFX_Coin", 980f, 1320f, 0.12f, 0.3f);
            _upgradeClip = CreateToneClip("SFX_Upgrade", 520f, 1040f, 0.18f, 0.35f);
            _penaltyClip = CreateToneClip("SFX_Penalty", 340f, 180f, 0.22f, 0.28f);

            if (IsMusicEnabled)
            {
                _musicSource.Play();
            }
        }

        private void OnDestroy()
        {
            if (_musicClip != null) Destroy(_musicClip);
            if (_clickClip != null) Destroy(_clickClip);
            if (_coinClip != null) Destroy(_coinClip);
            if (_upgradeClip != null) Destroy(_upgradeClip);
            if (_penaltyClip != null) Destroy(_penaltyClip);
            if (Instance == this) Instance = null;
        }

        public void SetSfxEnabled(bool enabled)
        {
            IsSfxEnabled = enabled;
            PlayerPrefs.SetInt("CE_SFX", enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (enabled) PlayClick();
        }

        public void SetMusicEnabled(bool enabled)
        {
            IsMusicEnabled = enabled;
            PlayerPrefs.SetInt("CE_MUSIC", enabled ? 1 : 0);
            PlayerPrefs.Save();

            if (_musicSource != null)
            {
                if (enabled && !_musicSource.isPlaying) _musicSource.Play();
                else if (!enabled && _musicSource.isPlaying) _musicSource.Stop();
            }
        }

        public void PlayClick()
        {
            if (IsSfxEnabled && _sfxSource != null && _clickClip != null)
                _sfxSource.PlayOneShot(_clickClip);
        }

        public void PlayCoin()
        {
            if (IsSfxEnabled && _sfxSource != null && _coinClip != null)
                _sfxSource.PlayOneShot(_coinClip);
        }

        public void PlayUpgrade()
        {
            if (IsSfxEnabled && _sfxSource != null && _upgradeClip != null)
                _sfxSource.PlayOneShot(_upgradeClip);
        }

        public void PlayPenalty()
        {
            if (IsSfxEnabled && _sfxSource != null && _penaltyClip != null)
                _sfxSource.PlayOneShot(_penaltyClip);
        }

        private static AudioClip CreateToneClip(string clipName, float startFreq, float endFreq, float duration, float volume)
        {
            int sampleRate = 22050;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            // Faz integrasyonu ile puruzsuz frekans gecisi
            float phase = 0f;
            float dt = 1f / sampleRate;
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleCount;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq * dt;
                float envelope = 1f - t;
                samples[i] = Mathf.Sin(phase) * envelope * volume;
            }

            AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateAmbientLoopClip()
        {
            int sampleRate = 22050;
            float duration = 8.0f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            float[][] chords = new float[][]
            {
                new float[] { 261.63f, 329.63f, 392.00f },
                new float[] { 220.00f, 261.63f, 329.63f },
                new float[] { 174.61f, 220.00f, 261.63f },
                new float[] { 196.00f, 246.94f, 293.66f }
            };

            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                int chordIdx = Mathf.Clamp((int)(time / 2.0f), 0, 3);
                float localT = (time % 2.0f) / 2.0f;
                float env = Mathf.Sin(localT * Mathf.PI) * 0.25f;

                float sum = 0f;
                float[] chord = chords[chordIdx];
                for (int c = 0; c < chord.Length; c++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * chord[c] * time);
                }
                samples[i] = (sum / 3f) * env;
            }

            AudioClip clip = AudioClip.Create("BGM_Tycoon_Ambient", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
