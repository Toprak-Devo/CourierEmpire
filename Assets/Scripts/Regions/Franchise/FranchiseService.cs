using System;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Progression;

namespace CourierEmpire.Regions.Franchise
{
    /// <summary>
    /// Franchise / Yeni Sehir (Prestige) sistemi: Marka Puani hesaplar, kalici bonuslari yonetir
    /// ve sehir bazli ozel kurallari/diyaloglari sunar.
    /// </summary>
    public class FranchiseService : MonoBehaviour
    {
        public static FranchiseService Instance { get; private set; }

        [SerializeField] private FranchiseConfigSO config;
        private readonly FranchiseStatePOCO _state = new FranchiseStatePOCO();

        public FranchiseStatePOCO State => _state;
        public FranchiseConfigSO Config => config;
        public float PermanentIncomeMultiplier => 1f + (_state.permanentIncomeBonusLevel * config.permanentIncomeBonusPerLevel);

        public event Action OnFranchiseStateChanged;
        public event Action<string, int> OnPrestigeTriggered;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (config == null)
                config = Resources.Load<FranchiseConfigSO>("Configs/DefaultFranchiseConfig")
                    ?? FranchiseConfigSO.CreateDefaultRuntime();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public int CalculatePendingBrandPoints()
        {
            int curLv = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (curLv < config.minPlayerLevelForPrestige) return 0;

            double earned = EconomyManager.Instance != null ? EconomyManager.Instance.TotalEarned : 0;
            return Mathf.Max(1, Mathf.FloorToInt((float)(earned / Math.Max(1000.0, config.cashDivisorPerBrandPoint))));
        }

        public bool TryPrestigeToCity(string targetCityId, out int brandPointsGained)
        {
            brandPointsGained = 0;
            FranchiseCityDef city = FindCity(targetCityId);
            if (city == null) return false;

            int pending = CalculatePendingBrandPoints();
            if (pending <= 0) return false;

            if (_state.brandPoints + pending < city.requiredBrandPoints) return false;

            brandPointsGained = pending;
            _state.brandPoints += pending;
            _state.prestigeCount++;
            _state.activeCityId = city.cityId;
            if (!_state.unlockedCityIds.Contains(city.cityId))
                _state.unlockedCityIds.Add(city.cityId);

            OnPrestigeTriggered?.Invoke(city.cityId, brandPointsGained);
            OnFranchiseStateChanged?.Invoke();
            return true;
        }

        public bool TryUpgradePermanentIncomeBonus()
        {
            int cost = config.brandPointCostPerBonusLevel * (_state.permanentIncomeBonusLevel + 1);
            if (_state.brandPoints < cost) return false;
            _state.brandPoints -= cost;
            _state.permanentIncomeBonusLevel++;
            OnFranchiseStateChanged?.Invoke();
            return true;
        }

        public FranchiseCityDef GetActiveCity() => FindCity(_state.activeCityId);

        private FranchiseCityDef FindCity(string id)
        {
            for (int i = 0; i < config.cities.Count; i++)
                if (config.cities[i].cityId == id) return config.cities[i];
            return null;
        }
    }
}
