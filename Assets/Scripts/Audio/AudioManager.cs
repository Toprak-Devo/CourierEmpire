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
        private AudioClip _hammerClip;
        private AudioClip _applauseClip;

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
            _hammerClip = CreateHammerClip();
            _applauseClip = CreateApplauseClip();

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
            if (_hammerClip != null) Destroy(_hammerClip);
            if (_applauseClip != null) Destroy(_applauseClip);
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

        public void PlayHammer()
        {
            if (IsSfxEnabled && _sfxSource != null && _hammerClip != null)
                _sfxSource.PlayOneShot(_hammerClip, 0.85f);
        }

        public void PlayApplause()
        {
            if (IsSfxEnabled && _sfxSource != null && _applauseClip != null)
                _sfxSource.PlayOneShot(_applauseClip, 0.72f);
        }

        private static AudioClip CreateHammerClip()
        {
            const int sampleRate = 22050;
            const float duration = 1.25f;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[count];
            float[] strikeTimes = { 0.02f, 0.42f, 0.84f };
            System.Random rng = new System.Random(42);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float val = 0f;
                for (int s = 0; s < strikeTimes.Length; s++)
                {
                    float dt = t - strikeTimes[s];
                    if (dt < 0f || dt > 0.22f) continue;
                    // Metalik cekic tiklamasi + ahsap govde rezonansi
                    float env = Mathf.Exp(-dt * 28f);
                    float clang = Mathf.Sin(2f * Mathf.PI * 1180f * dt) * 0.35f + Mathf.Sin(2f * Mathf.PI * 2420f * dt) * 0.15f;
                    float thud = Mathf.Sin(2f * Mathf.PI * 185f * dt) * 0.65f;
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-dt * 65f) * 0.45f;
                    val += (clang + thud + noise) * env * 0.55f;
                }
                samples[i] = Mathf.Clamp(val, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_Construction_Hammer", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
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

        private AudioClip CreateApplauseClip()
        {
            // Yumusak ve temiz yukselen zil akoru (gurultulu alkis yerine hos bir odul sesi)
            int sampleRate = 22050;
            float duration = 0.72f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5 -> E5 -> G5 -> C6
            float[] starts = { 0.00f, 0.09f, 0.18f, 0.28f };

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float s = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float dt = t - starts[n];
                    if (dt >= 0f)
                    {
                        float env = Mathf.Exp(-dt * 7.5f) * Mathf.Clamp01(dt / 0.012f);
                        s += (Mathf.Sin(2f * Mathf.PI * notes[n] * dt) * 0.75f
                            + Mathf.Sin(4f * Mathf.PI * notes[n] * dt) * 0.25f) * env;
                    }
                }
                samples[i] = Mathf.Clamp(s * 0.22f, -0.85f, 0.85f);
            }

            AudioClip clip = AudioClip.Create("SFX_Celebration_Chime", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
