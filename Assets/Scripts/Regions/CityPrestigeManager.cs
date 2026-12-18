using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Regions
{
    [Serializable]
    public class CityHubData
    {
        public string cityName;
        public int requiredLevel;
        public double unlockCost;
        public float incomeMultiplier;
        public bool isUnlocked;
    }

    public class CityPrestigeManager : MonoBehaviour
    {
        public static CityPrestigeManager Instance { get; private set; }

        public List<CityHubData> Cities { get; private set; } = new List<CityHubData>
        {
            new CityHubData { cityName = "Sehir 1: Merkez Ilce", requiredLevel = 1, unlockCost = 0, incomeMultiplier = 1.0f, isUnlocked = true },
            new CityHubData { cityName = "Sehir 2: Istanbul Metropol", requiredLevel = 15, unlockCost = 85000, incomeMultiplier = 1.30f, isUnlocked = false },
            new CityHubData { cityName = "Sehir 3: Avrupa Global Hub", requiredLevel = 30, unlockCost = 350000, incomeMultiplier = 1.65f, isUnlocked = false }
        };

        public int ActiveCityIndex { get; private set; } = 0;

        public float ActiveCityIncomeMultiplier =>
            (Cities != null && ActiveCityIndex >= 0 && ActiveCityIndex < Cities.Count)
                ? Cities[ActiveCityIndex].incomeMultiplier
                : 1.0f;

        public event Action OnCitiesChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            LoadLegacyPrefsFallback();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool TryUnlockOrSwitchCity(int index)
        {
            if (index < 0 || index >= Cities.Count) return false;
            var city = Cities[index];

            if (city.isUnlocked)
            {
                if (ActiveCityIndex == index) return false;
                ActiveCityIndex = index;
                OnCitiesChanged?.Invoke();
                return true;
            }

            int lvl = PlayerLevelSystem.Instance != null
                ? PlayerLevelSystem.Instance.CurrentLevel
                : (FleetManager.Instance != null ? FleetManager.Instance.GetCompanyLevel() : 1);
            if (lvl < city.requiredLevel) return false;
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(city.unlockCost)) return false;

            city.isUnlocked = true;
            ActiveCityIndex = index;
            OnCitiesChanged?.Invoke();
            return true;
        }

        public List<int> GetUnlockedCityIndices()
        {
            var indices = new List<int>();
            for (int i = 0; i < Cities.Count; i++)
            {
                if (Cities[i].isUnlocked) indices.Add(i);
            }
            return indices;
        }

        public void LoadState(List<int> unlockedIndices, int activeIndex)
        {
            for (int i = 0; i < Cities.Count; i++)
            {
                Cities[i].isUnlocked = (i == 0) || (unlockedIndices != null && unlockedIndices.Contains(i));
            }

            ActiveCityIndex = Mathf.Clamp(activeIndex, 0, Cities.Count - 1);
            if (!Cities[ActiveCityIndex].isUnlocked) ActiveCityIndex = 0;
            OnCitiesChanged?.Invoke();
        }

        public void ResetCities()
        {
            for (int i = 0; i < Cities.Count; i++)
            {
                Cities[i].isUnlocked = (i == 0);
                PlayerPrefs.DeleteKey($"CE_CITY_{i}");
            }
            ActiveCityIndex = 0;
            PlayerPrefs.DeleteKey("CE_ACTIVE_CITY");
            PlayerPrefs.Save();
            OnCitiesChanged?.Invoke();
        }

        private void LoadLegacyPrefsFallback()
        {
            for (int i = 0; i < Cities.Count; i++)
                Cities[i].isUnlocked = PlayerPrefs.GetInt($"CE_CITY_{i}", i == 0 ? 1 : 0) == 1;
            ActiveCityIndex = Mathf.Clamp(PlayerPrefs.GetInt("CE_ACTIVE_CITY", 0), 0, Cities.Count - 1);
            if (!Cities[ActiveCityIndex].isUnlocked) ActiveCityIndex = 0;
        }
    }
}
