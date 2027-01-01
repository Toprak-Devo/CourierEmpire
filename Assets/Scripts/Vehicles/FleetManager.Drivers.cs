using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Company;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Employees;
using CourierEmpire.Progression;
using CourierEmpire.RepairShop;
using CourierEmpire.Simulation;
using CourierEmpire.Warehouse;

namespace CourierEmpire.Vehicles
{
    public partial class FleetManager : MonoBehaviour
    {
        // Sofor Uzmanlik & Sinerji Sistemi (driverId'ye gore deterministik, kayit formatini bozmaz!)
        public static string GetDriverSpecialtyLabel(int driverId)
        {
            int mod = Mathf.Abs(driverId) % 4;
            return mod switch
            {
                0 => "Acil Kurye",
                1 => "Soğuk Zincir Ustası",
                2 => "Ağır Yük Uzmanı",
                _ => "Ekonomik Sürücü"
            };
        }

        public static bool HasDriverVehicleSynergy(int driverId, int tierIndex)
        {
            string spec = GetDriverSpecialtyLabel(driverId);
            string ideal = Delivery.DeliveryManager.GetIdealCargoLabelForTier(tierIndex) ?? "";
            if (spec == "Acil Kurye" && ideal.Contains("Acil")) return true;
            if (spec == "Soğuk Zincir Ustası" && ideal.Contains("Soğuk")) return true;
            if (spec == "Ağır Yük Uzmanı" && ideal.Contains("Ağır")) return true;
            return spec == "Ekonomik Sürücü";
        }

        public static float GetDriverSynergyIncomeMultiplier(int driverId, int tierIndex)
        {
            return HasDriverVehicleSynergy(driverId, tierIndex) ? 1.10f : 1.0f;
        }

        public static float GetDriverSynergyWearMultiplier(int driverId, int tierIndex)
        {
            return HasDriverVehicleSynergy(driverId, tierIndex) ? 0.85f : 1.0f;
        }

        private bool _isHiringCandidate;

        public bool TryHireCandidateByUniqueId(string uniqueId)
        {
            if (string.IsNullOrEmpty(uniqueId)) return false;
            HiredDriverUnit cand = _availableCandidates.Find(c => c != null && c.uniqueId == uniqueId);
            if (cand == null) return false;
            return TryHireCandidateById(cand.driverId);
        }

        public bool TryHireCandidateById(int driverId)
        {
            // Re-entrancy ve cift tiklama korumasi
            if (_isHiringCandidate) return false;
            if (!HasFreeDriverSlot) return false;

            int idx = _availableCandidates.FindIndex(c => c != null && c.driverId == driverId);
            if (idx < 0) return false;

            HiredDriverUnit candidate = _availableCandidates[idx];
            if (candidate.isHired) return false;

            // Ayni benzersiz ID veya driverId zaten ise alinmissa engelle
            bool alreadyExists = _hiredDrivers.Exists(d => d != null &&
                (d.driverId == candidate.driverId ||
                 (!string.IsNullOrEmpty(candidate.uniqueId) && d.uniqueId == candidate.uniqueId)));
            if (alreadyExists)
            {
                _availableCandidates.RemoveAt(idx);
                OnFleetChanged?.Invoke();
                return false;
            }

            if (GetCompanyLevel() < candidate.requiredPlayerLevel)
                return false;

            _isHiringCandidate = true;
            try
            {
                // Odeme sirasinda OnMoneyChanged/event kaynakli cift alimi engellemek icin once aday isaretlenir ve listeden cikarilir
                candidate.isHired = true;
                _availableCandidates.RemoveAt(idx);

                bool paid;
                if (candidate.hireGemCost > 0)
                {
                    paid = EconomyManager.Instance != null && EconomyManager.Instance.SpendGems(candidate.hireGemCost);
                }
                else
                {
                    paid = EconomyManager.Instance != null && EconomyManager.Instance.SpendMoney(candidate.hireCost);
                }

                if (!paid)
                {
                    candidate.isHired = false;
                    _availableCandidates.Insert(Mathf.Clamp(idx, 0, _availableCandidates.Count), candidate);
                    return false;
                }

                if (string.IsNullOrEmpty(candidate.uniqueId))
                    candidate.uniqueId = Guid.NewGuid().ToString("N");

                candidate.assignedVehicleSlot = -1;
                candidate.assignedCarWashBayId = -1;
                candidate.isOnLeave = false;
                candidate.staffLevel = 1;
                _hiredDrivers.Add(candidate);

                // Ise alinan sofor otomatik araca atanmaz; "Bosta" olarak havuzda bekler.
                OnFleetChanged?.Invoke();
                return true;
            }
            finally
            {
                _isHiringCandidate = false;
            }
        }

        public bool TryAssignHiredDriverToEmptyVehicle(int driverId)
        {
            return TryAssignHiredDriverToEmptyVehicle(driverId, out _, out _);
        }

        /// <summary>
        /// Lojistik operasyon kurali:
        /// 1. Kullanilabilir (arizali/yikamada olmayan ve soforu bulunmayan) arac sayisini kontrol eder.
        /// 2. Uygun arac yoksa islem iptal edilir, sofor durumu korunur, hicbir kaynak harcanmaz ve "Yeterli araç yok!" doner.
        /// 3. Ayni araca iki sofor veya bir sofore iki arac atanmasini engeller.
        /// </summary>
        public bool TryAssignHiredDriverToEmptyVehicle(int driverId, out VehicleAssignmentResult result, out string userMessage)
        {
            ValidateFleetConsistency();

            HiredDriverUnit drv = GetDriverById(driverId);
            if (drv == null)
            {
                result = VehicleAssignmentResult.InvalidDriver;
                userMessage = "Şoför bulunamadı!";
                return false;
            }

            if (drv.IsAssignedToVehicle && drv.assignedVehicleSlot < _ownedVehicles.Count)
            {
                result = VehicleAssignmentResult.DriverAlreadyAssignedToVehicle;
                userMessage = "Şoför zaten bir araca atanmış!";
                return false;
            }

            if (drv.IsAssignedToCarWash)
            {
                result = VehicleAssignmentResult.DriverAssignedToCarWash;
                userMessage = "Personel oto yıkama görevinde!";
                return false;
            }

            if (GetAvailableVehicleCount() <= 0)
            {
                result = VehicleAssignmentResult.NoAvailableVehicle;
                userMessage = "Yeterli araç yok!";
                return false;
            }

            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                if (IsVehicleAvailableForAssignment(_ownedVehicles[i]))
                {
                    return TryAssignDriverToVehicle(driverId, i, out result, out userMessage, notify: true);
                }
            }

            result = VehicleAssignmentResult.NoAvailableVehicle;
            userMessage = "Yeterli araç yok!";
            return false;
        }

        public bool TryAssignDriverToVehicle(
            int driverId,
            int vehicleSlot,
            out VehicleAssignmentResult result,
            out string userMessage,
            bool notify = true,
            bool allowSwapVehicle = false)
        {
            ValidateFleetConsistency();

            HiredDriverUnit drv = GetDriverById(driverId);
            if (drv == null)
            {
                result = VehicleAssignmentResult.InvalidDriver;
                userMessage = "Şoför bulunamadı.";
                return false;
            }

            if (drv.isOnLeave)
            {
                result = VehicleAssignmentResult.DriverOnLeave;
                userMessage = "Şoför izinli olduğu için atanamıyor.";
                return false;
            }

            if (vehicleSlot < 0 || vehicleSlot >= _ownedVehicles.Count)
            {
                result = VehicleAssignmentResult.NoAvailableVehicle;
                userMessage = "Müsait araç bulunmuyor.";
                return false;
            }

            OwnedVehicleUnit veh = _ownedVehicles[vehicleSlot];
            if (veh == null)
            {
                result = VehicleAssignmentResult.NoAvailableVehicle;
                userMessage = "Müsait araç bulunmuyor.";
                return false;
            }

            if (veh.isOutOfService)
            {
                result = VehicleAssignmentResult.VehicleBroken;
                userMessage = "Araç arızalı olduğu için atanamıyor.";
                return false;
            }

            if (veh.isInMaintenance)
            {
                result = VehicleAssignmentResult.VehicleInMaintenance;
                userMessage = "Araç bakımda olduğu için atanamıyor.";
                return false;
            }

            if (veh.isInCarWash)
            {
                result = VehicleAssignmentResult.VehicleInCarWash;
                userMessage = "Araç yıkamada olduğu için atanamıyor.";
                return false;
            }

            if (veh.worldController == null)
            {
                result = VehicleAssignmentResult.VehicleUnavailable;
                userMessage = "Araç şu an kullanılamıyor.";
                return false;
            }

            // Ayni arac iki farkli sofore atanamaz
            if (veh.assignedDriverId >= 0 && veh.assignedDriverId != driverId)
            {
                result = VehicleAssignmentResult.VehicleAlreadyOccupied;
                userMessage = "Bu araç zaten başka bir şoföre atanmış.";
                return false;
            }

            if (drv.IsAssignedToVehicle && drv.assignedVehicleSlot != vehicleSlot)
            {
                if (!allowSwapVehicle)
                {
                    result = VehicleAssignmentResult.DriverAlreadyAssignedToVehicle;
                    userMessage = "Şoför zaten bir araca atanmış.";
                    return false;
                }
                UnassignDriverFromVehicle(drv.assignedVehicleSlot, notify: false);
            }

            veh.assignedDriverId = driverId;
            drv.assignedVehicleSlot = vehicleSlot;
            drv.isOnLeave = false;
            drv.assignedCarWashBayId = -1;

            float tierReward = GetTierRewardMultiplier(veh.tierIndex);
            veh.worldController.BindDriver(driverId);
            veh.worldController.SetOutOfService(veh.isOutOfService || veh.isInMaintenance);
            veh.worldController.SetOutOfFuel(IsVehicleOutOfFuel(veh));
            veh.worldController.SetDriverAssigned(true, drv.EffectiveSpeedBonus, drv.EffectiveRewardBonus * tierReward);
            ApplyVehicleDirtinessPerformance(veh);

            RefreshVisualRoadCap();
            if (notify) OnFleetChanged?.Invoke();

            result = VehicleAssignmentResult.Success;
            userMessage = $"{drv.driverName}, {veh.displayName} aracına atandı.";
            return true;
        }

        public bool TryChangeDriverVehicle(int driverId, int newVehicleSlot, out VehicleAssignmentResult result, out string userMessage)
        {
            HiredDriverUnit drv = GetDriverById(driverId);
            if (drv != null && drv.IsAssignedToVehicle && drv.assignedVehicleSlot == newVehicleSlot)
            {
                result = VehicleAssignmentResult.DriverAlreadyAssignedToVehicle;
                userMessage = "Şoför zaten bu araca atanmış.";
                return false;
            }
            return TryAssignDriverToVehicle(driverId, newVehicleSlot, out result, out userMessage, notify: true, allowSwapVehicle: true);
        }

        public bool TryUnassignDriver(int driverId, out string userMessage)
        {
            HiredDriverUnit drv = GetDriverById(driverId);
            if (drv == null || !drv.IsAssignedToVehicle || drv.assignedVehicleSlot >= _ownedVehicles.Count)
            {
                userMessage = "Şoförün atanmış bir aracı yok.";
                return false;
            }

            UnassignDriverFromVehicle(drv.assignedVehicleSlot, notify: true);
            userMessage = "Araç ataması kaldırıldı.";
            return true;
        }

        public void AssignDriverToVehicle(int driverId, int vehicleSlot, bool notify = true)
        {
            TryAssignDriverToVehicle(driverId, vehicleSlot, out _, out _, notify, allowSwapVehicle: false);
        }

        /// <summary>
        /// Arac ve sofor eslesmelerinin cift yonlu tutarliligini dogrular:
        /// - Ayni araca iki sofor baglanamaz.
        /// - Ayni sofor iki araca veya hem araca hem oto yikamaya baglanamaz.
        /// - Soforsuz veya arizali araclar yola cikamaz.
        /// </summary>
        public void ValidateFleetConsistency()
        {
            var seenDrivers = new HashSet<int>();

            for (int i = 0; i < _hiredDrivers.Count; i++)
            {
                if (_hiredDrivers[i] != null)
                    _hiredDrivers[i].assignedVehicleSlot = -1;
            }

            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                var veh = _ownedVehicles[i];
                if (veh == null) continue;

                if (veh.assignedDriverId >= 0)
                {
                    HiredDriverUnit drv = GetDriverById(veh.assignedDriverId);
                    if (drv == null || !seenDrivers.Add(drv.driverId))
                    {
                        veh.assignedDriverId = -1;
                        if (veh.worldController != null)
                            veh.worldController.SetDriverAssigned(false);
                    }
                    else
                    {
                        drv.assignedVehicleSlot = i;
                        if (veh.worldController != null)
                        {
                            veh.worldController.SetOutOfService(veh.isOutOfService || veh.isInMaintenance);
                            if (!veh.worldController.HasAssignedDriver)
                            {
                                float tierReward = GetTierRewardMultiplier(veh.tierIndex);
                                veh.worldController.BindDriver(drv.driverId);
                                veh.worldController.SetOutOfFuel(IsVehicleOutOfFuel(veh));
                                veh.worldController.SetDriverAssigned(true, drv.EffectiveSpeedBonus, drv.EffectiveRewardBonus * tierReward);
                            }
                        }
                    }
                }
                else if (veh.worldController != null && veh.worldController.HasAssignedDriver)
                {
                    veh.worldController.SetDriverAssigned(false);
                }
            }
        }

        public void UnassignDriverFromVehicle(int vehicleSlot, bool notify = true)
        {
            if (vehicleSlot < 0 || vehicleSlot >= _ownedVehicles.Count) return;
            OwnedVehicleUnit veh = _ownedVehicles[vehicleSlot];

            if (veh.assignedDriverId >= 0)
            {
                HiredDriverUnit oldDrv = GetDriverById(veh.assignedDriverId);
                if (oldDrv != null) oldDrv.assignedVehicleSlot = -1;
            }

            veh.assignedDriverId = -1;
            if (veh.worldController != null)
            {
                veh.worldController.BindDriver(-1);
                veh.worldController.SetDriverAssigned(false);
            }

            RefreshVisualRoadCap();
            if (notify) OnFleetChanged?.Invoke();
        }

        public double GetSpeedUpgradeCost()
        {
            var bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : null;
            if (bal != null) return bal.GetSpeedUpgradeCost(VehicleSpeedLevel);
            return Math.Round(1400 * Math.Pow(1.55, VehicleSpeedLevel - 1));
        }

        public bool TryUpgradeSpeed()
        {
            if (EconomyManager.Instance == null || IsSpeedMaxLevel) return false;
            double cost = GetSpeedUpgradeCost();
            if (!EconomyManager.Instance.SpendMoney(cost)) return false;

            VehicleSpeedLevel++;
            RefreshAllCourierSpeeds();
            RetentionAndEventsManager.Instance?.NotifyVehicleUpgraded();
            OnFleetChanged?.Invoke();
            return true;
        }

        public void RefreshAllCourierSpeeds()
        {
            float baseSpd = CurrentCourierSpeed;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                var v = _ownedVehicles[i];
                if (v.worldController != null)
                {
                    v.worldController.SetMoveSpeed(baseSpd * GetTierSpeedMultiplier(v.tierIndex));
                }
            }
        }
    }
}
