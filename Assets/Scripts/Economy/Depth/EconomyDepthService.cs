using System;
using UnityEngine;
using CourierEmpire.RepairShop;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Economy.Depth
{
    /// <summary>
    /// Opsiyonel yakit dalgalanmasi, vergi/bakim gideri, atolye parca uretimi ve
    /// seviye bazli saatlik kazanc/harcama debug raporunu yonetir.
    /// </summary>
    public class EconomyDepthService : MonoBehaviour
    {
        public static EconomyDepthService Instance { get; private set; }

        [SerializeField] private EconomyDepthConfigSO config;
        private readonly EconomyDepthStatePOCO _state = new EconomyDepthStatePOCO();
        private float _fuelTimer;
        private float _partsAccumulator;

        public EconomyDepthConfigSO Config => config;
        public EconomyDepthStatePOCO State => _state;
        public int SparePartsStock => _state.sparePartsStock;
        public float FuelPriceMultiplier => _state.currentFuelPriceMultiplier;

        public event Action<int> OnSparePartsChanged;
        public event Action<float> OnFuelMultiplierChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (config == null)
                config = Resources.Load<EconomyDepthConfigSO>("Configs/DefaultEconomyDepthConfig")
                    ?? EconomyDepthConfigSO.CreateDefaultRuntime();

            _fuelTimer = config.fuelShiftIntervalSeconds;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (config.enableFuelFluctuation)
            {
                _fuelTimer -= dt;
                if (_fuelTimer <= 0f)
                {
                    _fuelTimer = config.fuelShiftIntervalSeconds;
                    _state.currentFuelPriceMultiplier = UnityEngine.Random.Range(config.fuelMinMultiplier, config.fuelMaxMultiplier);
                    OnFuelMultiplierChanged?.Invoke(_state.currentFuelPriceMultiplier);
                }
            }

            if (RepairShopManager.Instance != null && RepairShopManager.Instance.IsOwned)
            {
                int lv = Mathf.Max(1, RepairShopManager.Instance.ShopLevel);
                float ratePerSec = (config.partsPerMinuteBase + (lv - 1) * config.partsPerWorkshopLevel) / 60f;
                _partsAccumulator += ratePerSec * dt;
                if (_partsAccumulator >= 1f)
                {
                    int gained = Mathf.FloorToInt(_partsAccumulator);
                    _partsAccumulator -= gained;
                    _state.sparePartsStock += gained;
                    OnSparePartsChanged?.Invoke(_state.sparePartsStock);
                }
            }
        }

        public bool TryConsumePartsForUpgrade(int amount)
        {
            int req = amount > 0 ? amount : config.partsRequiredPerVehicleUpgrade;
            if (_state.sparePartsStock < req) return false;
            _state.sparePartsStock -= req;
            OnSparePartsChanged?.Invoke(_state.sparePartsStock);
            return true;
        }

        /// <summary>
        /// Debug araci: Belirli seviyedeki oyuncunun tahmini saatlik kazanc ve gider dengesini raporlar.
        /// </summary>
        public string BuildHourlyBalanceReport(int playerLevel)
        {
            int lv = Mathf.Max(1, playerLevel);
            int vehicles = FleetManager.Instance != null ? FleetManager.Instance.TotalOwnedVehicles : Mathf.Clamp(1 + lv / 3, 1, 10);
            double estHourlyIncome = Math.Round(1200 * Math.Pow(1.18, lv - 1) * vehicles * 0.45);
            double estTax = Math.Round(estHourlyIncome * config.softIncomeTaxRate);
            double estMaint = Math.Round(config.maintenanceCostPerVehicleHour * vehicles * _state.currentFuelPriceMultiplier);
            double netHourly = estHourlyIncome - estTax - estMaint;
            return $"[Lv.{lv}] Araç:{vehicles} | Brüt/sa: ₺{estHourlyIncome:N0} | Vergi: ₺{estTax:N0} | Bakım/Yakıt: ₺{estMaint:N0} | Net/sa: ₺{netHourly:N0}";
        }
    }
}
