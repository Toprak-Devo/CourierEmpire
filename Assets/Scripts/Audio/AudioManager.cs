using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Inspector'dan Atanabilir SFX Varyasyon Dizileri (Assets/Audio/SFX)")]
        [SerializeField] private AudioClip[] uiClickClips;
        [SerializeField] private AudioClip[] uiTabSwitchClips;
        [SerializeField] private AudioClip[] uiCancelOrErrorClips;
        [SerializeField] private AudioClip[] purchaseSuccessClips;
        [SerializeField] private AudioClip[] coinRewardClips;
        [SerializeField] private AudioClip[] xpOrQuestCompleteClips;
        [SerializeField] private AudioClip[] levelUpClips;
        [SerializeField] private AudioClip[] constructionStartClips;
        [SerializeField] private AudioClip[] constructionCompleteClips;
        [SerializeField] private AudioClip[] notificationPingClips;

        [Header("Ses Ayarlari & Havuz")]
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;
        [SerializeField] private float defaultCooldownSeconds = 0.05f;
        [SerializeField] private int sfxPoolSize = 6;

        public bool IsSfxEnabled { get; private set; } = true;
        public bool IsMusicEnabled { get; private set; } = true;
        public float SfxVolume => sfxVolume;

        private readonly List<AudioSource> _sfxPool = new List<AudioSource>(8);
        private int _nextPoolIndex;
        private readonly Dictionary<string, float> _lastPlayedTimes = new Dictionary<string, float>(16);
        private float _lastAnySfxTime = -10f;
        private float _lastRewardSfxTime = -10f;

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
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("CE_SFX_VOL", 1f));

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxPool.Clear();
            _sfxPool.Add(_sfxSource);
            for (int i = 1; i < Mathf.Max(2, sfxPoolSize); i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                _sfxPool.Add(src);
            }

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

        public void SetSfxVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat("CE_SFX_VOL", sfxVolume);
            PlayerPrefs.Save();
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

        private void PlayPooled(string key, AudioClip[] customClips, AudioClip fallbackClip, float volumeScale = 1f, float pitchJitter = 0.06f, float cooldown = -1f)
        {
            if (!IsSfxEnabled || _sfxPool.Count == 0) return;

            float now = Time.unscaledTime;
            bool isRewardKey = key == "coin" || key == "quest" || key == "levelup" || key == "purchase" || key == "build_done";

            // Odul / gorev odullerinde tek bir ses calar; art arda veya ust uste binmez (0.35s kilit)
            if (isRewardKey && now - _lastRewardSfxTime < 0.35f)
                return;

            // Genel cakisim onleyici: cok kisa aralikta ust uste click+baska ses binmesini engeller
            if (key == "click" && now - _lastRewardSfxTime < 0.30f)
                return;
            if (now - _lastAnySfxTime < 0.05f && !isRewardKey)
                return;

            float cd = cooldown >= 0f ? cooldown : defaultCooldownSeconds;
            if (_lastPlayedTimes.TryGetValue(key, out float last) && now - last < cd)
                return;

            AudioClip clip = PickRandomClip(customClips) ?? fallbackClip;
            if (clip == null) return;

            _lastPlayedTimes[key] = now;
            _lastAnySfxTime = now;
            if (isRewardKey) _lastRewardSfxTime = now;

            AudioSource src = _sfxPool[_nextPoolIndex];
            _nextPoolIndex = (_nextPoolIndex + 1) % _sfxPool.Count;
            if (src == null) return;

            // Ayni anda ust uste binmeyi onlemek icin odul sesinde onceki aktif kanal yumusakca durdurulur
            if (isRewardKey)
            {
                for (int i = 0; i < _sfxPool.Count; i++)
                {
                    if (_sfxPool[i] != null && _sfxPool[i].isPlaying)
                        _sfxPool[i].Stop();
                }
            }

            src.pitch = pitchJitter > 0f ? Random.Range(1f - pitchJitter, 1f + pitchJitter) : 1f;
            src.volume = Mathf.Clamp01(sfxVolume * volumeScale);
            src.PlayOneShot(clip);
        }

        private static AudioClip PickRandomClip(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return null;
            int valid = 0;
            for (int i = 0; i < clips.Length; i++) if (clips[i] != null) valid++;
            if (valid == 0) return null;
            int target = Random.Range(0, valid);
            int seen = 0;
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] == null) continue;
                if (seen == target) return clips[i];
                seen++;
            }
            return null;
        }

        // Mevcut metod isimleri (tam geriye uyumlu) + yeni kategoriler
        public void PlayUIClick() => PlayClick();
        public void PlayClick() => PlayPooled("click", uiClickClips, _clickClip, 0.9f, 0.06f, 0.05f);
        public void PlayTabSwitch() => PlayPooled("tab_switch", uiTabSwitchClips, _clickClip, 0.78f, 0.05f, 0.05f);
        public void PlayCancelOrError() => PlayPooled("error", uiCancelOrErrorClips, _penaltyClip, 0.85f, 0.04f, 0.08f);
        public void PlayPurchaseSuccess() => PlayPooled("purchase", purchaseSuccessClips, _upgradeClip, 0.95f, 0f, 0.06f);
        public void PlayCoinReward() => PlayCoin();
        public void PlayCoin() => PlayPooled("coin", coinRewardClips, _coinClip, 0.9f, 0.08f, 0.05f);
        public void PlayQuestComplete() => PlayPooled("quest", xpOrQuestCompleteClips, _applauseClip, 0.85f, 0.04f, 0.12f);
        public void PlayLevelUp() => PlayPooled("levelup", levelUpClips, _applauseClip, 0.95f, 0.02f, 0.25f);
        public void PlayConstructionStart() => PlayPooled("build_start", constructionStartClips, _hammerClip, 0.9f, 0.05f, 0.10f);
        public void PlayConstructionComplete() => PlayPooled("build_done", constructionCompleteClips, _upgradeClip, 0.95f, 0.03f, 0.12f);
        public void PlayNotificationPing() => PlayPooled("notify", notificationPingClips, _coinClip, 0.72f, 0.05f, 0.15f);

        public void PlayUpgrade() => PlayPurchaseSuccess();
        public void PlayError() => PlayCancelOrError();
        public void PlayPenalty() => PlayCancelOrError();
        public void PlayHammer() => PlayConstructionStart();
        public void PlayApplause() => PlayQuestComplete();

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
