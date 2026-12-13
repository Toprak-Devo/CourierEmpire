using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Vehicles;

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

        public event Action<Vector3, double> OnVipCrateCollected;
        public event Action OnRushHourStateChanged;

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
            HandleWorldTapInput();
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
            GameObject root = new GameObject("VIP_Gold_Crate");
            root.transform.SetParent(transform);

            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(root.transform);
            box.transform.localPosition = Vector3.zero;
            box.transform.localScale = new Vector3(1.15f, 1.15f, 1.15f);

            // Ic kupun gereksiz collider'ini kaldir, dis genis collider yeterli
            Collider innerCol = box.GetComponent<Collider>();
            if (innerCol != null) Destroy(innerCol);

            Renderer r = box.GetComponent<Renderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit");
                if (s == null) s = Shader.Find("Sprites/Default");
                if (s != null)
                {
                    _crateMaterial = new Material(s);
                    _crateMaterial.color = new Color(1f, 0.78f, 0.12f, 1f);
                    if (_crateMaterial.HasProperty("_Smoothness"))
                        _crateMaterial.SetFloat("_Smoothness", 0.8f);
                    r.sharedMaterial = _crateMaterial;
                }
            }

            BoxCollider touchCol = root.AddComponent<BoxCollider>();
            touchCol.size = new Vector3(2.4f, 2.4f, 2.4f);

            return root.AddComponent<WorldBonusCrate>();
        }
    }
}
