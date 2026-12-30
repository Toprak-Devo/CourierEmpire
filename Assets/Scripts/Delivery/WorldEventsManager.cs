using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.UI;
using CourierEmpire.Vehicles;
using CourierEmpire.World;

namespace CourierEmpire.Delivery
{
    public class WorldEventsManager : MonoBehaviour
    {
        public static WorldEventsManager Instance { get; private set; }

        [Header("VIP Sandik ve Etkinlik Ayarlari")]
        [SerializeField] private float crateSpawnInterval = 18f;
        [SerializeField] private float rushHourCooldown = 45f;
        [SerializeField] private float rushHourDuration = 20f;

        private readonly Vector3[] _spawnLocations = new Vector3[]
        {
            new Vector3(-8f, 0f, 0f),
            new Vector3(0f, 0f, 0f),
            new Vector3(8f, 0f, 0f),
            new Vector3(-8f, 0f, 8f),
            new Vector3(0f, 0f, 9f),
            new Vector3(8f, 0f, -6f),
            new Vector3(14f, 0f, -11.5f),
            new Vector3(-12f, 0f, 6f)
        };

        private WorldBonusCrate _activeCrate;
        private Material _crateMaterial;
        private float _spawnTimer = 6f;
        private float _rushTimer = 15f;
        private float _activeRushRemaining;
        private bool _wasRushActive;

        public bool IsRushHourActive => _activeRushRemaining > 0f;
        public float RushHourRemaining => _activeRushRemaining;
        public float RushHourMultiplier => IsRushHourActive ? 2.0f : 1.0f;

        // Dinamik Hava Durumu & Talep Sistemi
        public enum WeatherType { Sunny = 0, Rainy = 1, Heatwave = 2, Storm = 3 }
        [SerializeField] private float weatherChangeInterval = 95f;
        private float _weatherTimer = 60f;
        public WeatherType CurrentWeather { get; private set; } = WeatherType.Sunny;

        public string WeatherLabelTR => CurrentWeather switch
        {
            WeatherType.Rainy    => "Yağmurlu",
            WeatherType.Heatwave => "Sıcak Hava",
            WeatherType.Storm    => "Fırtına",
            _                    => "Güneşli"
        };

        public string WeatherBonusSummaryTR => CurrentWeather switch
        {
            WeatherType.Rainy    => "Acil +%40 bahşiş • Araç kirlenme 1.5x",
            WeatherType.Heatwave => "Soğuk Zincir +%40 bahşiş • Yakıt +15%",
            WeatherType.Storm    => "Tüm teslimatlar +%50 prim • Kirlenme 1.8x",
            _                    => "Normal talep • Dengeli koşullar"
        };

        public float UrgentTipMultiplier     => CurrentWeather == WeatherType.Rainy ? 1.40f : 1.0f;
        public float ColdChainTipMultiplier  => CurrentWeather == WeatherType.Heatwave ? 1.40f : 1.0f;
        public float DirtRateMultiplier      => CurrentWeather == WeatherType.Storm ? 1.80f : (CurrentWeather == WeatherType.Rainy ? 1.50f : 1.0f);
        public float GlobalWeatherMultiplier => CurrentWeather == WeatherType.Storm ? 1.50f : 1.0f;

        public event Action<Vector3, double> OnVipCrateCollected;
        public event Action OnRushHourStateChanged;
        public event Action OnWeatherChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (_crateMaterial != null)
            {
                Destroy(_crateMaterial);
                _crateMaterial = null;
            }
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            HandleCrateSpawning();
            HandleRushHour();
            HandleDynamicWeather();
            HandleWorldTapInput();
        }

        private void HandleDynamicWeather()
        {
            _weatherTimer -= Time.deltaTime;
            if (_weatherTimer > 0f) return;

            _weatherTimer = weatherChangeInterval;
            int roll = UnityEngine.Random.Range(0, 100);
            WeatherType next = roll < 42 ? WeatherType.Sunny
                : (roll < 68 ? WeatherType.Rainy
                : (roll < 88 ? WeatherType.Heatwave : WeatherType.Storm));

            if (next != CurrentWeather)
            {
                CurrentWeather = next;
                OnWeatherChanged?.Invoke();
                UIManager.Instance?.ShowToast($"Hava durumu: {WeatherLabelTR} ({WeatherBonusSummaryTR})", isWarning: false);
            }
        }

        private void HandleCrateSpawning()
        {
            if (_activeCrate != null && _activeCrate.gameObject.activeSelf) return;

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                SpawnRandomVipCrate();
                _spawnTimer = crateSpawnInterval;
            }
        }

        private void HandleRushHour()
        {
            if (_activeRushRemaining > 0f)
            {
                _activeRushRemaining -= Time.deltaTime;
                if (_activeRushRemaining <= 0f)
                {
                    _activeRushRemaining = 0f;
                    if (_wasRushActive)
                    {
                        _wasRushActive = false;
                        OnRushHourStateChanged?.Invoke();
                    }
                }
                return;
            }

            _rushTimer -= Time.deltaTime;
            if (_rushTimer <= 0f)
            {
                ActivateRushHour(rushHourDuration);
                _rushTimer = rushHourCooldown;
            }
        }

        public void ActivateRushHour(float durationSeconds)
        {
            _activeRushRemaining = Mathf.Max(_activeRushRemaining, durationSeconds);
            if (!_wasRushActive)
            {
                _wasRushActive = true;
                OnRushHourStateChanged?.Invoke();
            }
        }

        public bool TryTriggerRushHourWithGems(int gemCost = 10)
        {
            if (IsRushHourActive) return false;
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendGems(gemCost)) return false;

            ActivateRushHour(rushHourDuration * 1.5f);
            _rushTimer = rushHourCooldown;
            AudioManager.Instance?.PlayUpgrade();
            return true;
        }

        private static bool IsPointerOverUI()
        {
            if (EventSystem.current == null) return false;
            if (EventSystem.current.IsPointerOverGameObject()) return true;

            var touchscreen = Touchscreen.current;
            if (touchscreen != null && touchscreen.touches.Count > 0)
            {
                for (int i = 0; i < touchscreen.touches.Count; i++)
                {
                    var touch = touchscreen.touches[i];
                    if (touch.press.isPressed && EventSystem.current.IsPointerOverGameObject(touch.touchId.ReadValue()))
                        return true;
                }
            }
            return false;
        }

        private void HandleWorldTapInput()
        {
            if (_activeCrate == null || !_activeCrate.gameObject.activeSelf) return;
            if (IsPointerOverUI()) return;

            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector2 screenPos = pointer.position.ReadValue();
            Ray ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out RaycastHit hit, 160f))
            {
                WorldBonusCrate crate = hit.collider.GetComponentInParent<WorldBonusCrate>();
                if (crate != null)
                {
                    crate.Collect();
                }
            }
        }

        public void SpawnRandomVipCrate()
        {
            if (_activeCrate == null)
            {
                _activeCrate = CreateCrateVisual();
            }

            Vector3 pos = _spawnLocations[UnityEngine.Random.Range(0, _spawnLocations.Length)];
            int lvl = FleetManager.Instance != null ? FleetManager.Instance.GetCompanyLevel() : 1;
            float vehMult = FleetManager.Instance != null ? FleetManager.Instance.CurrentVehicleRewardMultiplier : 1f;
            double reward = Math.Round((600 + lvl * 250) * vehMult);

            _activeCrate.Init(pos, reward, OnCrateCollected, OnCrateExpired);
        }

        private void OnCrateCollected(WorldBonusCrate crate)
        {
            double reward = crate.RewardAmount;
            Vector3 pos = crate.transform.position;
            crate.gameObject.SetActive(false);

            if (EconomyManager.Instance != null)
                EconomyManager.Instance.AddMoney(reward);

            AudioManager.Instance?.PlayCoin();
            OnVipCrateCollected?.Invoke(pos, reward);
        }

        private void OnCrateExpired(WorldBonusCrate crate)
        {
            crate.gameObject.SetActive(false);
        }

        private WorldBonusCrate CreateCrateVisual()
        {
            GameObject root = new GameObject("VIP_Coin_Gift");
            root.transform.SetParent(transform);

            GameObject canvasGo = new GameObject("CoinBillboard");
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.transform.localScale = Vector3.one * 0.022f;

            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 22;

            RectTransform crt = canvasGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(110f, 110f);

            // Altin sarisi yuvarlak rozet
            Image bgCircle = canvasGo.AddComponent<Image>();
            bgCircle.sprite = WorldBuildingStatusProvider.GetCircleSprite();
            bgCircle.color = new Color(0.98f, 0.72f, 0.10f, 1f);
            bgCircle.raycastTarget = false;
            ModernUIKit.AddSoftShadow(canvasGo, -4f);

            // Ic koyu altin halka
            GameObject innerGo = new GameObject("InnerRing");
            innerGo.transform.SetParent(canvasGo.transform, false);
            Image innerImg = innerGo.AddComponent<Image>();
            innerImg.sprite = WorldBuildingStatusProvider.GetCircleSprite();
            innerImg.color = new Color(0.90f, 0.56f, 0.05f, 1f);
            innerImg.raycastTarget = false;
            RectTransform irt = innerImg.rectTransform;
            irt.anchorMin = new Vector2(0.08f, 0.08f);
            irt.anchorMax = new Vector2(0.92f, 0.92f);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;

            // Yuksek kaliteli Para (coin) ikonu
            UIKenneyIcons.PlaceIcon(
                canvasGo.transform, "coin", Color.white,
                new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), "CoinIcon");

            BoxCollider touchCol = root.AddComponent<BoxCollider>();
            touchCol.size = new Vector3(2.8f, 2.8f, 2.8f);

            WorldBonusCrate crate = root.AddComponent<WorldBonusCrate>();
            crate.SetBillboard(canvasGo.transform);
            return crate;
        }
    }
}
