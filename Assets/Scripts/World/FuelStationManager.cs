using System;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;

namespace CourierEmpire.World
{
    /// <summary>
    /// Benzin Istasyonu seviyesini (Lv.1..10), yukseltme maliyetini ve yakit indirimini
    /// event-driven olarak yonetir.
    /// </summary>
    public class FuelStationManager : MonoBehaviour
    {
        public static FuelStationManager Instance { get; private set; }

        private const string PREF_LEVEL_KEY = "CE_FuelStationLevel_V1";
        public const int MaxStationLevel = 10;

        public int StationLevel { get; private set; } = 1;
        public bool IsMaxLevel => StationLevel >= MaxStationLevel;
        public float FuelDiscountPercent => Mathf.Clamp(5f + (StationLevel - 1) * 4.5f, 5f, 45.5f);

        public event Action OnFuelStationStateChanged;

        public static FuelStationManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("FuelStationManager");
            Instance = go.AddComponent<FuelStationManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            StationLevel = Mathf.Clamp(PlayerPrefs.GetInt(PREF_LEVEL_KEY, 1), 1, MaxStationLevel);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public double GetUpgradeCost()
        {
            if (IsMaxLevel) return 0;
            return Math.Round(5500 * Math.Pow(1.75, StationLevel - 1));
        }

        public int GetRequiredPlayerLevelForNext()
        {
            return Mathf.Max(3, 3 + (StationLevel * 2));
        }

        public bool CanUpgradeStation(out string reason)
        {
            reason = string.Empty;
            if (BuildingConstructionManager.Instance != null && !BuildingConstructionManager.Instance.IsConstructed(WorldBuildingKind.FuelStation))
            {
                reason = "Önce Benzin İstasyonu inşa edilmeli.";
                return false;
            }
            if (IsMaxLevel)
            {
                reason = "Maksimum seviyeye ulaşıldı.";
                return false;
            }
            int reqLvl = GetRequiredPlayerLevelForNext();
            int curLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (curLvl < reqLvl)
            {
                reason = $"Seviye {reqLvl} gerekli.";
                return false;
            }
            double cost = GetUpgradeCost();
            if (EconomyManager.Instance == null || !EconomyManager.Instance.CanAfford(cost))
            {
                reason = "Yetersiz bakiye";
                return false;
            }
            return true;
        }

        public bool TryUpgradeStation()
        {
            if (!CanUpgradeStation(out _)) return false;
            double cost = GetUpgradeCost();
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(cost)) return false;

            StationLevel = Mathf.Clamp(StationLevel + 1, 1, MaxStationLevel);
            PlayerPrefs.SetInt(PREF_LEVEL_KEY, StationLevel);
            PlayerPrefs.Save();

            AudioManager.Instance?.PlayUpgrade();
            PlayerLevelSystem.Instance?.AddXp(45 + StationLevel * 12, "Benzin İstasyonu Geliştirme");
            BusinessManager.Instance?.SyncFromWorldBuilding("biz_fuel_station", StationLevel);
            OnFuelStationStateChanged?.Invoke();
            return true;
        }

        public void ApplyTimedUpgradeLevel(int targetLevel)
        {
            int clamped = Mathf.Clamp(targetLevel, StationLevel, MaxStationLevel);
            if (clamped <= StationLevel) return;
            StationLevel = clamped;
            PlayerPrefs.SetInt(PREF_LEVEL_KEY, StationLevel);
            PlayerPrefs.Save();
            PlayerLevelSystem.Instance?.AddXp(45 + StationLevel * 12, "Benzin İstasyonu Geliştirme");
            BusinessManager.Instance?.SyncFromWorldBuilding("biz_fuel_station", StationLevel);
            OnFuelStationStateChanged?.Invoke();
        }

        public void ResetStation()
        {
            StationLevel = 1;
            PlayerPrefs.DeleteKey(PREF_LEVEL_KEY);
            PlayerPrefs.Save();
            OnFuelStationStateChanged?.Invoke();
        }
    }
}
