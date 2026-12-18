using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.RepairShop
{
    public enum VehicleWearTier
    {
        Good = 0,             // %0-25 Saglam
        LightWear = 1,        // %26-55 Hafif Yipranmis
        NeedsMaintenance = 2, // %56-80 Bakim Gerekli
        CriticalRepair = 3    // %81-100 Acil Tamir
    }

    public enum RepairBayState
    {
        Empty = 0,
        Repairing = 1,
        Completed = 2
    }

    [Serializable]
    public class RepairShopLevelConfig
    {
        public int level = 1;
        public int bayCapacity = 1;
        public int requiredPlayerLevel = 1;
        public double upgradeCost = 0;
        public float repairSpeedMultiplier = 1.0f;
        public float maintenanceDiscountPercent = 10f;
    }

    [Serializable]
    public class RepairBayData
    {
        public int bayId = 1;
        public string repairingVehicleUnitId = "";
        public float totalDurationSeconds = 0f;
        public float remainingSeconds = 0f;
        public double repairCostPaid = 0;
        public int state = (int)RepairBayState.Empty;

        public RepairBayState BayState
        {
            get => (RepairBayState)state;
            set => state = (int)value;
        }

        public float NormalizedProgress => totalDurationSeconds > 0.01f
            ? Mathf.Clamp01(1f - (remainingSeconds / totalDurationSeconds))
            : (BayState == RepairBayState.Completed ? 1f : 0f);
    }

    [Serializable]
    public class RepairShopSaveData
    {
        public bool initialized = false;
        public bool isOwned = false;
        public bool isActive = true;
        public int shopLevel = 1;
        public int totalRepairsCompleted = 0;
        public double totalRepairExpenses = 0;
        public double totalMaintenanceSaved = 0;
        public long lastProcessedUtcTicks = 0;
        public List<RepairBayData> bays = new List<RepairBayData>();
        public List<string> repairQueue = new List<string>();
    }
}
