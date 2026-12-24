using System;
using UnityEngine;

namespace CourierEmpire.World.LivingWorld
{
    /// <summary>
    /// Gun-gece dongusu, hava durumu (Acik/Yagmur/Kar) ve mobil performans butcesini yonetir.
    /// </summary>
    public class LivingWorldEnvironmentService : MonoBehaviour
    {
        public static LivingWorldEnvironmentService Instance { get; private set; }

        [SerializeField] private LivingWorldConfigSO config;
        [SerializeField] private Light directionalSun;

        private LivingWorldStatePOCO _state = new LivingWorldStatePOCO();
        private WeatherRule _activeRule;
        private ParticleSystem _weatherPs;
        private float _weatherTimer;
        private float _dayTimeNormalized = 0.35f;

        public LivingWorldConfigSO Config => config;
        public LivingWorldStatePOCO State => _state;
        public WeatherType CurrentWeather => _activeRule != null ? _activeRule.type : WeatherType.Clear;
        public float CurrentDeliveryTimeMultiplier => _activeRule != null ? _activeRule.deliveryTimeMultiplier : 1f;
        public float CurrentWashDirtMultiplier => _activeRule != null ? _activeRule.washDirtMultiplier : 1f;
        public bool IsLowQualityMode => _state.lowQualityMode;

        public event Action<WeatherType> OnWeatherChanged;
        public event Action<float> OnDayPhaseChanged;
        public event Action<bool> OnQualityModeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (config == null)
                config = Resources.Load<LivingWorldConfigSO>("Configs/DefaultLivingWorldConfig")
                    ?? LivingWorldConfigSO.CreateDefaultRuntime();

            if (directionalSun == null)
            {
                Light[] lights = FindObjectsByType<Light>();
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i].type == LightType.Directional) { directionalSun = lights[i]; break; }
                }
            }

            CreateWeatherEmitter();
            ApplyWeatherRule(PickWeatherRule());
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float cycle = Mathf.Max(60f, config.dayCycleDurationSeconds);
            _dayTimeNormalized = (_dayTimeNormalized + dt / cycle) % 1f;
            UpdateSunLighting();

            _weatherTimer -= dt;
            if (_weatherTimer <= 0f)
            {
                ApplyWeatherRule(PickWeatherRule());
            }
        }

        public void SetLowQualityMode(bool enabled)
        {
            if (_state.lowQualityMode == enabled) return;
            _state.lowQualityMode = enabled;
            ApplyWeatherEmitterSettings();
            OnQualityModeChanged?.Invoke(enabled);
        }

        public void ForceWeather(WeatherType type)
        {
            for (int i = 0; i < config.weatherRules.Count; i++)
            {
                if (config.weatherRules[i].type == type)
                {
                    ApplyWeatherRule(config.weatherRules[i]);
                    return;
                }
            }
        }

        private WeatherRule PickWeatherRule()
        {
            var rules = config.weatherRules;
            if (rules == null || rules.Count == 0) return new WeatherRule();

            float totalWeight = 0f;
            for (int i = 0; i < rules.Count; i++) totalWeight += Mathf.Max(0f, rules[i].weight);
            float roll = UnityEngine.Random.value * Mathf.Max(0.001f, totalWeight);
            float acc = 0f;
            for (int i = 0; i < rules.Count; i++)
            {
                acc += Mathf.Max(0f, rules[i].weight);
                if (roll <= acc) return rules[i];
            }
            return rules[0];
        }

        private void ApplyWeatherRule(WeatherRule rule)
        {
            _activeRule = rule;
            _weatherTimer = UnityEngine.Random.Range(rule.minDurationSec, rule.maxDurationSec);
            ApplyWeatherEmitterSettings();
            OnWeatherChanged?.Invoke(rule.type);
        }

        private void UpdateSunLighting()
        {
            if (directionalSun == null) return;
            float daylight = Mathf.Clamp01(Mathf.Sin(_dayTimeNormalized * Mathf.PI));
            float factor = _activeRule != null ? _activeRule.lightIntensityFactor : 1f;
            directionalSun.intensity = Mathf.Lerp(config.sunNightIntensity, config.sunDayIntensity, daylight) * factor;

            Color c = daylight < 0.35f
                ? Color.Lerp(config.sunNightColor, config.sunDuskColor, daylight / 0.35f)
                : Color.Lerp(config.sunDuskColor, config.sunDayColor, (daylight - 0.35f) / 0.65f);
            directionalSun.color = c;
            OnDayPhaseChanged?.Invoke(_dayTimeNormalized);
        }

        private void CreateWeatherEmitter()
        {
            GameObject go = new GameObject("Weather_Particle_Emitter");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(-6f, 18f, -6f);

            _weatherPs = go.AddComponent<ParticleSystem>();
            _weatherPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _weatherPs.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = _weatherPs.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 1f, 44f);
        }

        private void ApplyWeatherEmitterSettings()
        {
            if (_weatherPs == null || _activeRule == null) return;
            int budget = _state.lowQualityMode ? config.lowQualityMaxParticles : config.highQualityMaxParticles;
            int maxCount = Mathf.Min(_activeRule.maxParticles, budget);

            if (maxCount <= 0 || _activeRule.type == WeatherType.Clear)
            {
                _weatherPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }

            var main = _weatherPs.main;
            main.maxParticles = maxCount;
            bool isSnow = _activeRule.type == WeatherType.Snow;
            main.startSpeed = isSnow ? 2.2f : 16f;
            main.startSize = isSnow ? 0.24f : 0.08f;
            main.startLifetime = isSnow ? 6.5f : 1.3f;
            main.startColor = isSnow ? new Color(0.95f, 0.98f, 1f, 0.85f) : new Color(0.68f, 0.82f, 0.98f, 0.65f);

            var em = _weatherPs.emission;
            em.rateOverTime = isSnow ? maxCount * 0.25f : maxCount * 0.9f;
            if (!_weatherPs.isPlaying) _weatherPs.Play();
        }
    }
}
