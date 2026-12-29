using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Vehicles;

namespace CourierEmpire.CarWash
{
    public partial class CarWashManager : MonoBehaviour
    {
        public CarWashWorkerUnit GetWorkerById(int workerId)
        {
            for (int i = 0; i < _workers.Count; i++)
            {
                if (_workers[i] != null && _workers[i].workerId == workerId)
                    return _workers[i];
            }
            return null;
        }

        public double GetNextWorkerHireCost() => Config.GetWorkerHireCost(TotalWorkerCount + 1);

        public double GetWorkerCapacityUpgradeCost() => Config.GetWorkerCapacityUpgradeCost(_extraWorkerCapacityUpgrades);

        public bool CanUpgradeWorkerCapacity => _extraWorkerCapacityUpgrades < Config.maxWorkerCapacityUpgrades;

        public double GetTotalWorkerSalaryPerMinute()
        {
            double sum = 0;
            for (int i = 0; i < _workers.Count; i++)
            {
                if (_workers[i] != null) sum += Math.Max(0, _workers[i].salaryPerMinute);
            }
            return Math.Round(sum);
        }

        public int GetEstimatedDailyWashCapacity()
        {
            double washesPerHour = 0;
            for (int i = 0; i < _bays.Count; i++)
            {
                CarWashBayData bay = _bays[i];
                if (bay.assignedStaffId < 0) continue;
                float sec = Mathf.Max(15f, GetEstimatedWashSecondsForBay(bay));
                washesPerHour += 3600.0 / sec;
            }
            if (washesPerHour <= 0 && TotalWorkerCount > 0 && _bays.Count > 0)
            {
                float sec = Mathf.Max(20f, GetEstimatedWashSecondsForBay(_bays[0]));
                washesPerHour = 3600.0 / sec;
            }
            return Mathf.RoundToInt((float)(washesPerHour * 8.0));
        }

        public bool TryHireWashWorker(out string failReason)
        {
            failReason = "";
            if (!IsCarWashUnlocked(out int reqLvl, out _))
            {
                failReason = $"Oto Yıkama Sv.{reqLvl} seviyesinde açılır.";
                return false;
            }

            if (TotalWorkerCount >= MaxWorkerCapacity)
            {
                failReason = $"İşçi kapasitesi dolu ({TotalWorkerCount}/{MaxWorkerCapacity}).";
                return false;
            }

            double cost = GetNextWorkerHireCost();
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(cost))
            {
                failReason = $"Yetersiz para (₺{cost:N0} gerekli).";
                return false;
            }

            string fName = WorkerFirstNames[UnityEngine.Random.Range(0, WorkerFirstNames.Length)];
            string lName = WorkerLastNames[UnityEngine.Random.Range(0, WorkerLastNames.Length)];
            float speedBonus = 1.0f + UnityEngine.Random.Range(0, 4) * 0.04f;

            var worker = new CarWashWorkerUnit
            {
                workerId = _nextWorkerIdCounter++,
                workerName = $"{fName} {lName}",
                level = 1,
                assignedBayId = -1,
                baseSpeedBonus = speedBonus,
                salaryPerMinute = Config.baseWorkerSalaryPerMinute,
                hireCost = cost,
                state = WashWorkerState.Idle
            };
            _workers.Add(worker);

            for (int i = 0; i < _bays.Count; i++)
            {
                if (_bays[i].assignedStaffId < 0)
                {
                    AssignWorkerToBay(worker.workerId, _bays[i].bayId, notify: false);
                    break;
                }
            }

            RecalculateAllActiveBayDurations();
            TryDispatchQueueToAvailableBays();
            RefreshBayStates();
            AudioManager.Instance?.PlayUpgrade();
            OnCarWashStateChanged?.Invoke();
            return true;
        }

        public bool TryFireWashWorker(int workerId, out string failReason)
        {
            failReason = "";
            CarWashWorkerUnit worker = GetWorkerById(workerId);
            if (worker == null)
            {
                failReason = "İşçi bulunamadı.";
                return false;
            }

            if (worker.assignedBayId >= 0)
            {
                UnassignWorkerFromBay(worker.assignedBayId, notify: false);
            }

            _workers.Remove(worker);
            RecalculateAllActiveBayDurations();
            RefreshBayStates();
            AudioManager.Instance?.PlayClick();
            OnCarWashStateChanged?.Invoke();
            return true;
        }

        public bool TryUpgradeWorkerCapacity(out string failReason)
        {
            failReason = "";
            if (!IsCarWashUnlocked(out int reqLvl, out _))
            {
                failReason = $"Oto Yıkama Sv.{reqLvl} seviyesinde açılır.";
                return false;
            }

            if (!CanUpgradeWorkerCapacity)
            {
                failReason = "İşçi kapasitesi maksimum seviyede.";
                return false;
            }

            double cost = GetWorkerCapacityUpgradeCost();
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(cost))
            {
                failReason = $"Yetersiz para (₺{cost:N0} gerekli).";
                return false;
            }

            _extraWorkerCapacityUpgrades++;
            AudioManager.Instance?.PlayUpgrade();
            OnCarWashStateChanged?.Invoke();
            return true;
        }

        public bool AssignWorkerToBay(int workerId, int bayId, bool notify = true, bool allowReassign = false)
        {
            CarWashBayData targetBay = GetBay(bayId);
            CarWashWorkerUnit worker = GetWorkerById(workerId);
            if (targetBay == null || worker == null) return false;

            if (targetBay.assignedStaffId == workerId && worker.assignedBayId == bayId)
                return false;

            if (worker.assignedBayId >= 0 && worker.assignedBayId != bayId)
            {
                if (!allowReassign)
                    return false;
                UnassignWorkerFromBay(worker.assignedBayId, notify: false);
            }

            if (targetBay.assignedStaffId >= 0 && targetBay.assignedStaffId != workerId)
            {
                CarWashWorkerUnit prevWorker = GetWorkerById(targetBay.assignedStaffId);
                if (prevWorker != null)
                {
                    prevWorker.assignedBayId = -1;
                    prevWorker.state = WashWorkerState.Idle;
                }
            }

            targetBay.assignedStaffId = workerId;
            worker.assignedBayId = bayId;
            worker.state = WashWorkerState.Working;

            if (!string.IsNullOrEmpty(targetBay.washingVehicleUnitId))
            {
                targetBay.state = CarWashBayState.Washing;
            }

            RecalculateAllActiveBayDurations();
            TryDispatchQueueToAvailableBays();
            RefreshBayStates();

            if (notify)
                OnCarWashStateChanged?.Invoke();
            return true;
        }

        public bool UnassignWorkerFromBay(int bayId, bool notify = true)
        {
            CarWashBayData bay = GetBay(bayId);
            if (bay == null || bay.assignedStaffId < 0) return false;

            CarWashWorkerUnit worker = GetWorkerById(bay.assignedStaffId);
            if (worker != null)
            {
                worker.assignedBayId = -1;
                worker.state = WashWorkerState.Idle;
            }

            bay.assignedStaffId = -1;
            RecalculateAllActiveBayDurations();
            RefreshBayStates();

            if (notify)
                OnCarWashStateChanged?.Invoke();
            return true;
        }

        public bool CanUpgradeWorker(int workerId, out string reason)
        {
            if (!IsCarWashUnlocked(out int reqLvl, out _))
            {
                reason = $"Sv.{reqLvl}";
                return false;
            }

            CarWashWorkerUnit worker = GetWorkerById(workerId);
            if (worker == null)
            {
                reason = "İşçi Yok";
                return false;
            }

            if (worker.level >= Config.maxStaffLevel)
            {
                reason = "MAX";
                return false;
            }

            double cost = Config.GetStaffUpgradeCost(worker.level);
            reason = $"GELİŞTİR\n₺{cost:N0}";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(cost);
        }

        public bool TryUpgradeWorker(int workerId)
        {
            if (!CanUpgradeWorker(workerId, out _)) return false;
            CarWashWorkerUnit worker = GetWorkerById(workerId);
            double cost = Config.GetStaffUpgradeCost(worker.level);
            if (!EconomyManager.Instance.SpendMoney(cost)) return false;

            worker.level++;
            worker.salaryPerMinute += 4;
            RecalculateAllActiveBayDurations();

            AudioManager.Instance?.PlayUpgrade();
            OnCarWashStateChanged?.Invoke();
            return true;
        }

        public bool AssignStaffToBay(int workerId, int bayId, bool notify = true) => AssignWorkerToBay(workerId, bayId, notify);
        public bool UnassignStaffFromBay(int bayId, bool notify = true) => UnassignWorkerFromBay(bayId, notify);
        public bool CanUpgradeStaff(int workerId, out string reason) => CanUpgradeWorker(workerId, out reason);
        public bool TryUpgradeStaff(int workerId) => TryUpgradeWorker(workerId);
    }
}
