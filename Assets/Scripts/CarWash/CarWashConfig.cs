using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Vehicles;

namespace CourierEmpire.CarWash
{
    [Serializable]
    public class CarWashBuildingLevelConfig
    {
        public int level = 1;
        public int bayCapacity = 1;
        public int requiredCompanyLevel = 1;
        public double upgradeCost = 0;
    }

    [CreateAssetMenu(fileName = "DefaultCarWashConfig", menuName = "Courier Empire/Car Wash Config")]
    public class CarWashConfig : ScriptableObject
    {
        [Header("Bina Seviyeleri ve Peron Kapasitesi")]
        public List<CarWashBuildingLevelConfig> buildingLevels = new List<CarWashBuildingLevelConfig>
        {
            new CarWashBuildingLevelConfig { level = 1, bayCapacity = 1, requiredCompanyLevel = 12, upgradeCost = 0 },
            new CarWashBuildingLevelConfig { level = 2, bayCapacity = 2, requiredCompanyLevel = 15, upgradeCost = 6000 },
            new CarWashBuildingLevelConfig { level = 3, bayCapacity = 3, requiredCompanyLevel = 18, upgradeCost = 18000 },
            new CarWashBuildingLevelConfig { level = 4, bayCapacity = 4, requiredCompanyLevel = 22, upgradeCost = 45000 },
            new CarWashBuildingLevelConfig { level = 5, bayCapacity = 5, requiredCompanyLevel = 28, upgradeCost = 110000 }
        };

        [Header("Yikama Iscisi Kapasitesi ve Ekip Verimliligi")]
        public int baseWorkerCapacity = 2;
        public int extraWorkerCapacityPerBuildingLevel = 1;
        public int maxWorkerCapacityUpgrades = 6;
        public double baseWorkerHireCost = 900;
        public float workerHireCostGrowth = 1.42f;
        public double baseWorkerCapUpgradeCost = 2200;
        public float workerCapUpgradeCostGrowth = 1.65f;
        public double baseWorkerSalaryPerMinute = 20;
        public float teamSpeedBonusPerExtraWorker = 0.16f;

        [Header("Yikama Suresi ve Verimlilik")]
        public float baseWashDurationSeconds = 180f;
        public float minWashDurationSeconds = 25f;
        public float bayEfficiencyPerLevel = 0.22f;
        public float staffEfficiencyPerLevel = 0.18f;

        [Header("Peron & Personel Gelistirme Maliyetleri")]
        public int maxBayLevel = 30;
        public double baseBayUpgradeCost = 1800;
        public float bayUpgradeCostMultiplier = 1.65f;

        public int maxStaffLevel = 30;
        public double baseStaffUpgradeCost = 1400;
        public float staffUpgradeCostMultiplier = 1.55f;

        [Header("Arac Kirlilik Dengesi")]
        public float dirtPerDelivery = 5.0f;
        public float dirtPer100Meters = 1.5f;
        public float dirtPerActiveMinute = 2.0f;
        public float dirtyVisualThreshold = 51f;
        public float veryDirtyPenaltyThreshold = 76f;
        [Range(0.5f, 1.0f)] public float veryDirtySpeedMultiplier = 0.88f;
        [Range(0.5f, 1.0f)] public float veryDirtyRewardMultiplier = 0.90f;
        public float defaultAutoWashThreshold = 75f;

        [Header("Isletme Giderleri")]
        public double washCostPerVehicle = 85;
        public double staffSalaryPerMinute = 25;
        public float salaryTickIntervalSeconds = 60f;

        public int MaxBuildingLevel => buildingLevels != null && buildingLevels.Count > 0 ? buildingLevels.Count : 1;

        public CarWashBuildingLevelConfig GetBuildingLevelConfig(int level)
        {
            if (buildingLevels == null || buildingLevels.Count == 0)
            {
                return new CarWashBuildingLevelConfig { level = 1, bayCapacity = 1, requiredCompanyLevel = 1, upgradeCost = 0 };
            }
            int idx = Mathf.Clamp(level - 1, 0, buildingLevels.Count - 1);
            return buildingLevels[idx];
        }

        public int GetBayCapacityForBuildingLevel(int level)
        {
            return Mathf.Max(1, GetBuildingLevelConfig(level).bayCapacity);
        }

        public double GetBayUpgradeCost(int currentBayLevel)
        {
            return Math.Round(baseBayUpgradeCost * Math.Pow(bayUpgradeCostMultiplier, Mathf.Max(0, currentBayLevel - 1)));
        }

        public double GetStaffUpgradeCost(int currentStaffLevel)
        {
            return Math.Round(baseStaffUpgradeCost * Math.Pow(staffUpgradeCostMultiplier, Mathf.Max(0, currentStaffLevel - 1)));
        }

        public double GetWorkerHireCost(int currentWorkerCount)
        {
            return Math.Round(baseWorkerHireCost * Math.Pow(Mathf.Max(1.05f, workerHireCostGrowth), Mathf.Max(0, currentWorkerCount - 1)));
        }

        public double GetWorkerCapacityUpgradeCost(int currentUpgradeCount)
        {
            return Math.Round(baseWorkerCapUpgradeCost * Math.Pow(Mathf.Max(1.1f, workerCapUpgradeCostGrowth), Mathf.Max(0, currentUpgradeCount)));
        }

        public static CarWashConfig CreateRuntimeFallback()
        {
            return CreateInstance<CarWashConfig>();
        }
    }

    /// <summary>
    /// Yikama suresi, verimlilik ve kirlilik kademesi icin tek merkezi hesaplayici.
    /// </summary>
    public static class CarWashCalculator
    {
        public static float GetBayEfficiency(int bayLevel, CarWashConfig config)
        {
            float step = config != null ? config.bayEfficiencyPerLevel : 0.22f;
            return 1f + Mathf.Max(0, bayLevel - 1) * step;
        }

        public static float GetStaffEfficiency(int staffLevel, CarWashConfig config)
        {
            float step = config != null ? config.staffEfficiencyPerLevel : 0.18f;
            return 1f + Mathf.Max(0, staffLevel - 1) * step;
        }

        /// <summary>
        /// Yikama merkezindeki toplam ve aktif calisan isci sayisina bagli gercek ekip hiz carpani.
        /// 1 isci = 1.00x, 2 isci = 1.16x, 3 isci = 1.32x ... (bosta destekci isciler de lojistik hazirlik saglar).
        /// </summary>
        public static float GetTeamWorkerSpeedMultiplier(int totalWorkers, int workingWorkers, CarWashConfig config)
        {
            if (totalWorkers <= 0) return 0.85f;
            float bonusStep = config != null ? config.teamSpeedBonusPerExtraWorker : 0.16f;
            int extraWorking = Mathf.Max(0, workingWorkers - 1);
            int idleHelpers = Mathf.Max(0, totalWorkers - workingWorkers);
            return 1f + extraWorking * bonusStep + idleHelpers * (bonusStep * 0.6f);
        }

        public static float CalculateWashDurationSeconds(
            int bayLevel,
            int staffLevel,
            CarWashConfig config,
            VehicleTierConfig vehicleTier = null,
            float extraSpeedMultiplier = 1f)
        {
            float baseSec = config != null ? config.baseWashDurationSeconds : 180f;
            float minSec = config != null ? config.minWashDurationSeconds : 25f;

            float bayEff = GetBayEfficiency(bayLevel, config);
            float staffEff = GetStaffEfficiency(staffLevel, config);
            float combinedEff = Mathf.Max(0.25f, bayEff * staffEff * Mathf.Max(0.25f, extraSpeedMultiplier));

            // Buyuk araclarin yikanmasi hafifce daha uzun surer (1.0x - 1.25x)
            float sizeFactor = 1f;
            if (vehicleTier != null && vehicleTier.dirtAccumulationMultiplier > 1f)
            {
                sizeFactor = Mathf.Clamp(1f + (vehicleTier.dirtAccumulationMultiplier - 1f) * 0.4f, 1f, 1.3f);
            }

            return Mathf.Max(minSec, (baseSec * sizeFactor) / combinedEff);
        }

        public static DirtinessTier GetDirtinessTier(float dirtiness, CarWashConfig config = null)
        {
            float d = Mathf.Clamp(dirtiness, 0f, 100f);
            float dirtyMin = config != null ? config.dirtyVisualThreshold : 51f;
            float veryDirtyMin = config != null ? config.veryDirtyPenaltyThreshold : 76f;

            if (d >= veryDirtyMin) return DirtinessTier.VeryDirty;
            if (d >= dirtyMin) return DirtinessTier.Dirty;
            if (d >= 26f) return DirtinessTier.LightlyDirty;
            return DirtinessTier.Clean;
        }

        public static string GetDirtinessLabel(DirtinessTier tier)
        {
            switch (tier)
            {
                case DirtinessTier.Clean: return "Temiz";
                case DirtinessTier.LightlyDirty: return "Hafif Kirli";
                case DirtinessTier.Dirty: return "Kirli";
                case DirtinessTier.VeryDirty: return "Cok Kirli";
                default: return "Temiz";
            }
        }

        public static void GetDirtinessPerformanceMultipliers(
            float dirtiness,
            CarWashConfig config,
            out float speedMultiplier,
            out float rewardMultiplier)
        {
            if (GetDirtinessTier(dirtiness, config) == DirtinessTier.VeryDirty)
            {
                speedMultiplier = config != null ? config.veryDirtySpeedMultiplier : 0.88f;
                rewardMultiplier = config != null ? config.veryDirtyRewardMultiplier : 0.90f;
            }
            else
            {
                speedMultiplier = 1f;
                rewardMultiplier = 1f;
            }
        }
    }
}
