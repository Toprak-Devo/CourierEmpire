using System;
using System.Collections.Generic;

namespace CourierEmpire.CarWash
{
    public enum CarWashBayState
    {
        Empty = 0,
        WaitingForStaff = 1,
        WaitingForVehicle = 2,
        Washing = 3,
        Completed = 4
    }

    public enum WashQueuePriority
    {
        Fifo = 0,
        HighestDirtFirst = 1,
        HighestTierFirst = 2
    }

    public enum DirtinessTier
    {
        Clean = 0,        // 0 - 25%
        LightlyDirty = 1, // 26 - 50%
        Dirty = 2,        // 51 - 75%
        VeryDirty = 3     // 76 - 100%
    }

    public enum WashWorkerState
    {
        Idle = 0,
        Working = 1,
        Resting = 2
    }

    [Serializable]
    public class CarWashWorkerUnit
    {
        public int workerId;
        public string workerName;
        public int level = 1;
        public int assignedBayId = -1;
        public float baseSpeedBonus = 1.0f;
        public double salaryPerMinute = 20;
        public double hireCost = 900;
        public WashWorkerState state = WashWorkerState.Idle;

        public bool IsWorking => assignedBayId >= 0;
        public bool IsIdle => assignedBayId < 0;
    }

    [Serializable]
    public class CarWashBayData
    {
        public int bayId;
        public int level = 1;
        public int assignedStaffId = -1;
        public string washingVehicleUnitId = "";
        public float totalDurationSeconds;
        public float remainingSeconds;
        public bool washFeeCharged;
        public CarWashBayState state = CarWashBayState.Empty;

        public float NormalizedProgress
        {
            get
            {
                if (state == CarWashBayState.Completed) return 1f;
                if (state != CarWashBayState.Washing || totalDurationSeconds <= 0.01f) return 0f;
                return UnityEngine.Mathf.Clamp01(1f - (remainingSeconds / totalDurationSeconds));
            }
        }
    }

    [Serializable]
    public class CarWashSaveData
    {
        public bool initialized;
        public int buildingLevel = 1;
        public bool autoWashEnabled = true;
        public float autoWashThreshold = 75f;
        public int queuePriorityMode = 0;
        public List<CarWashBayData> bays = new List<CarWashBayData>();
        public List<string> queuedVehicleUnitIds = new List<string>();
        public int totalWashesCompleted;
        public double totalWashSupplyExpenses;
        public double totalStaffSalaryExpenses;
        public long lastProcessedUtcTicks;
        public int extraWorkerCapacityUpgrades;
        public int nextWorkerIdCounter = 500;
        public List<CarWashWorkerUnit> washWorkers = new List<CarWashWorkerUnit>();
    }
}
