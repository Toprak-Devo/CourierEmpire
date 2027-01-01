using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Save;
using CourierEmpire.Simulation;
using CourierEmpire.UI;
using CourierEmpire.Vehicles;

namespace CourierEmpire.RepairShop
{
    /// <summary>
    /// Bagimsiz Arac Tamir Atolyesi yonetim sistemi.
    /// Arac yipranmasini, tamir peronlarini, bakim indirimlerini, offline ilerlemeyi ve kayit durumunu yonetir.
    /// </summary>
    public class RepairShopManager : MonoBehaviour
    {
        public static RepairShopManager Instance { get; private set; }

        public const double SHOP_PURCHASE_COST = 25000;
        public const int SHOP_REQUIRED_PLAYER_LEVEL = 8;
        public const float WEAR_PER_DELIVERY = 4.2f;
        public const float WEAR_PER_100M = 0.85f;
        public const float MIN_WEAR_TO_REPAIR = 5f;
        public const float BASE_REPAIR_DURATION_SECONDS = 90f;

        private static readonly RepairShopLevelConfig[] LevelTable =
        {
            new RepairShopLevelConfig { level = 1,  bayCapacity = 1, requiredPlayerLevel = 8,  upgradeCost = 0,       repairSpeedMultiplier = 1.00f, maintenanceDiscountPercent = 10f },
            new RepairShopLevelConfig { level = 2,  bayCapacity = 2, requiredPlayerLevel = 9,  upgradeCost = 12000,   repairSpeedMultiplier = 1.18f, maintenanceDiscountPercent = 15f },
            new RepairShopLevelConfig { level = 3,  bayCapacity = 2, requiredPlayerLevel = 10, upgradeCost = 22000,   repairSpeedMultiplier = 1.38f, maintenanceDiscountPercent = 20f },
            new RepairShopLevelConfig { level = 4,  bayCapacity = 3, requiredPlayerLevel = 12, upgradeCost = 38000,   repairSpeedMultiplier = 1.60f, maintenanceDiscountPercent = 25f },
            new RepairShopLevelConfig { level = 5,  bayCapacity = 3, requiredPlayerLevel = 14, upgradeCost = 62000,   repairSpeedMultiplier = 1.85f, maintenanceDiscountPercent = 30f },
            new RepairShopLevelConfig { level = 6,  bayCapacity = 4, requiredPlayerLevel = 16, upgradeCost = 98000,   repairSpeedMultiplier = 2.10f, maintenanceDiscountPercent = 35f },
            new RepairShopLevelConfig { level = 7,  bayCapacity = 4, requiredPlayerLevel = 18, upgradeCost = 148000,  repairSpeedMultiplier = 2.38f, maintenanceDiscountPercent = 40f },
            new RepairShopLevelConfig { level = 8,  bayCapacity = 5, requiredPlayerLevel = 20, upgradeCost = 215000,  repairSpeedMultiplier = 2.66f, maintenanceDiscountPercent = 45f },
            new RepairShopLevelConfig { level = 9,  bayCapacity = 5, requiredPlayerLevel = 23, upgradeCost = 310000,  repairSpeedMultiplier = 2.95f, maintenanceDiscountPercent = 50f },
            new RepairShopLevelConfig { level = 10, bayCapacity = 6, requiredPlayerLevel = 26, upgradeCost = 440000,  repairSpeedMultiplier = 3.25f, maintenanceDiscountPercent = 55f }
        };

        private readonly List<RepairBayData> _bays = new List<RepairBayData>(6);
        private readonly List<string> _repairQueue = new List<string>(16);

        private float _tickAccumulator;
        private long _lastProcessedUtcTicks;
        private bool _initialized;

        public bool IsOwned { get; private set; }
        public bool IsActive { get; private set; } = true;
        public int ShopLevel { get; private set; } = 1;
        public int TotalRepairsCompleted { get; private set; }
        public double TotalRepairExpenses { get; private set; }
        public double TotalMaintenanceSaved { get; private set; }

        public IReadOnlyList<RepairBayData> Bays => _bays;
        public IReadOnlyList<string> RepairQueue => _repairQueue;

        public int MaxShopLevel => LevelTable.Length;

        public void MarkOwnedFromConstruction()
        {
            if (IsOwned) return;
            IsOwned = true;
            IsActive = true;
            if (ShopLevel < 1) ShopLevel = 1;
            EnsureBaysMatchShopLevel();
            OnRepairShopStateChanged?.Invoke();
        }
        public RepairShopLevelConfig CurrentLevelConfig => GetLevelConfig(ShopLevel);

        public int ActiveRepairCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < _bays.Count; i++)
                {
                    if (_bays[i] != null && _bays[i].BayState == RepairBayState.Repairing) c++;
                }
                return c;
            }
        }

        public int TotalBayCapacity => _bays.Count;

        public event Action OnRepairShopStateChanged;
        public event Action<string> OnVehicleRepairCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (!_initialized) InitializeDefaultState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!_initialized) return;

            _tickAccumulator += Time.deltaTime;
            if (_tickAccumulator >= 1.0f)
            {
                float step = _tickAccumulator;
                _tickAccumulator = 0f;
                ProcessElapsedTime(step, isOffline: false);
            }
        }

        public static RepairShopLevelConfig GetLevelConfig(int level)
        {
            int idx = Mathf.Clamp(level - 1, 0, LevelTable.Length - 1);
            return LevelTable[idx];
        }

        public void InitializeDefaultState()
        {
            _initialized = true;
            IsOwned = false;
            IsActive = true;
            ShopLevel = 1;
            TotalRepairsCompleted = 0;
            TotalRepairExpenses = 0;
            TotalMaintenanceSaved = 0;
            _lastProcessedUtcTicks = DateTime.UtcNow.Ticks;
            _bays.Clear();
            _repairQueue.Clear();
            OnRepairShopStateChanged?.Invoke();
        }

        public void ResetRepairShop()
        {
            InitializeDefaultState();
        }

        public bool CanPurchaseShop(out string reason)
        {
            if (IsOwned)
            {
                reason = "Atölye Zaten Açık";
                return false;
            }

            int reqLvl = Progression.Unlocks.UnlockService.Instance != null
                ? Progression.Unlocks.UnlockService.Instance.GetRequiredPlayerLevelFallback("feat_repair_shop", SHOP_REQUIRED_PLAYER_LEVEL)
                : SHOP_REQUIRED_PLAYER_LEVEL;
            int pLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (pLvl < reqLvl)
            {
                reason = $"Sv.{reqLvl} Gerekli";
                return false;
            }

            reason = $"ATÖLYE AÇ (₺{SHOP_PURCHASE_COST:N0})";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(SHOP_PURCHASE_COST);
        }

        public bool TryPurchaseShop(out string message)
        {
            if (IsOwned)
            {
                message = "Tamir atölyesi zaten satın alındı.";
                return false;
            }

            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(SHOP_PURCHASE_COST))
            {
                message = $"Tamir atölyesi için ₺{SHOP_PURCHASE_COST:N0} gerekli.";
                return false;
            }

            IsOwned = true;
            IsActive = true;
            ShopLevel = 1;
            EnsureBaysMatchShopLevel();
            AudioManager.Instance?.PlayUpgrade();
            SaveManager.Instance?.SaveGame();
            OnRepairShopStateChanged?.Invoke();
            message = "Araç Tamir Atölyesi hizmete açıldı!";
            return true;
        }

        public bool CanUpgradeShop(out string reason)
        {
            if (!IsOwned)
            {
                reason = "Önce Atölyeyi Al";
                return false;
            }
            if (ShopLevel >= MaxShopLevel)
            {
                reason = "ATÖLYE MAX";
                return false;
            }

            var nextCfg = GetLevelConfig(ShopLevel + 1);
            int pLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (pLvl < nextCfg.requiredPlayerLevel)
            {
                reason = $"Sv.{nextCfg.requiredPlayerLevel} Gerekli";
                return false;
            }

            reason = $"YÜKSELT Lv.{nextCfg.level} (₺{nextCfg.upgradeCost:N0})";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(nextCfg.upgradeCost);
        }

        public bool TryUpgradeShop(out string message)
        {
            if (!IsOwned)
            {
                message = "Önce tamir atölyesini satın almalısın.";
                return false;
            }
            if (ShopLevel >= MaxShopLevel)
            {
                message = "Tamir atölyesi zaten maksimum seviyede.";
                return false;
            }

            var nextCfg = GetLevelConfig(ShopLevel + 1);
            int pLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (pLvl < nextCfg.requiredPlayerLevel)
            {
                message = $"Lv.{nextCfg.level} için Oyuncu Sv.{nextCfg.requiredPlayerLevel} gerekli.";
                return false;
            }

            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(nextCfg.upgradeCost))
            {
                message = $"Yükseltme için ₺{nextCfg.upgradeCost:N0} gerekli.";
                return false;
            }

            ShopLevel = nextCfg.level;
            EnsureBaysMatchShopLevel();
            TryDispatchQueueToFreeBays();
            AudioManager.Instance?.PlayUpgrade();
            SaveManager.Instance?.SaveGame();
            OnRepairShopStateChanged?.Invoke();
            message = $"Tamir Atölyesi Lv.{ShopLevel} oldu! Peron: {TotalBayCapacity}, Bakım İndirimi: -%{nextCfg.maintenanceDiscountPercent:0}";
            return true;
        }

        public void ApplyTimedUpgradeLevel(int targetLevel)
        {
            int clamped = Mathf.Clamp(targetLevel, ShopLevel, MaxShopLevel);
            if (clamped <= ShopLevel) return;
            ShopLevel = clamped;
            EnsureBaysMatchShopLevel();
            TryDispatchQueueToFreeBays();
            SaveManager.Instance?.SaveGame();
            OnRepairShopStateChanged?.Invoke();
        }

        public void SetShopActive(bool active)
        {
            if (!IsOwned || IsActive == active) return;
            IsActive = active;
            if (IsActive) TryDispatchQueueToFreeBays();
            SaveManager.Instance?.SaveGame();
            OnRepairShopStateChanged?.Invoke();
        }

        public float GetOngoingMaintenanceCostMultiplier()
        {
            if (!IsOwned || !IsActive) return 1.0f;
            float discount = Mathf.Clamp(CurrentLevelConfig.maintenanceDiscountPercent / 100f, 0f, 0.70f);
            return 1.0f - discount;
        }

        public static VehicleWearTier GetWearTier(float wear)
        {
            if (wear >= 81f) return VehicleWearTier.CriticalRepair;
            if (wear >= 56f) return VehicleWearTier.NeedsMaintenance;
            if (wear >= 26f) return VehicleWearTier.LightWear;
            return VehicleWearTier.Good;
        }

        public static string GetWearTierLabel(float wear)
        {
            switch (GetWearTier(wear))
            {
                case VehicleWearTier.CriticalRepair: return "Acil Tamir";
                case VehicleWearTier.NeedsMaintenance: return "Bakım Gerekli";
                case VehicleWearTier.LightWear: return "Hafif Yıpranmış";
                default: return "Sağlam";
            }
        }

        public void AddVehicleWearFromDistance(string unitId, float meters)
        {
            if (string.IsNullOrEmpty(unitId) || meters <= 0.1f) return;
            var fleet = FleetManager.Instance;
            if (fleet == null) return;
            OwnedVehicleUnit veh = fleet.GetVehicleByUnitId(unitId);
            if (veh == null || veh.isInMaintenance) return;

            float tierDurability = 1f / (1f + Mathf.Max(0, veh.tierIndex) * 0.10f);
            float add = (meters / 100f) * WEAR_PER_100M * tierDurability;
            SetVehicleWear(veh, veh.wearLevel + add);
        }

        public void NotifyVehicleDeliveryCompleted(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return;
            var fleet = FleetManager.Instance;
            if (fleet == null) return;
            OwnedVehicleUnit veh = fleet.GetVehicleByUnitId(unitId);
            if (veh == null || veh.isInMaintenance) return;

            float tierDurability = 1f / (1f + Mathf.Max(0, veh.tierIndex) * 0.10f);
            // Yaslanmis arac (<%40 omur) biraz daha hizli yipranir
            float ageWearMult = veh.lifespanPercent < 40f ? 1.25f : 1.0f;
            SetVehicleWear(veh, veh.wearLevel + WEAR_PER_DELIVERY * tierDurability * ageWearMult);

            // Uzun vadeli arac omru teslimat basina dengeli sekilde azalir (taban %5)
            float lifeLoss = 0.80f * tierDurability;
            veh.lifespanPercent = Mathf.Clamp(veh.lifespanPercent - lifeLoss, 5f, 100f);
            veh.lifespanInitialized = true;
        }

        private void SetVehicleWear(OwnedVehicleUnit veh, float newWear)
        {
            if (veh == null) return;
            veh.wearLevel = Mathf.Clamp(newWear, 0f, 100f);
            veh.wearInitialized = true;
            ApplyVehicleWearPerformance(veh);
        }

        public static void ApplyVehicleWearPerformance(OwnedVehicleUnit veh)
        {
            if (veh == null || veh.worldController == null) return;
            float mult = veh.wearLevel >= 81f ? 0.85f : (veh.wearLevel >= 56f ? 0.94f : 1.0f);
            veh.worldController.SetWearSpeedMultiplier(mult);
        }

        public double GetRepairCostForVehicle(OwnedVehicleUnit veh, out double savedByShopDiscount)
        {
            savedByShopDiscount = 0;
            if (veh == null || veh.wearLevel < MIN_WEAR_TO_REPAIR) return 0;

            float tierScale = 1f + Mathf.Max(0, veh.tierIndex) * 0.35f;
            float eventMult = CompanySimulationManager.Instance != null
                ? CompanySimulationManager.Instance.ActiveMaintenanceCostMultiplier
                : 1f;

            double rawCost = Math.Round((65.0 + veh.wearLevel * 3.8) * tierScale * eventMult);
            float shopDiscountRatio = IsOwned ? Mathf.Clamp(CurrentLevelConfig.maintenanceDiscountPercent / 100f, 0f, 0.70f) : 0f;
            double finalCost = Math.Max(30.0, Math.Round(rawCost * (1.0 - shopDiscountRatio)));
            savedByShopDiscount = Math.Max(0.0, rawCost - finalCost);
            return finalCost;
        }

        public float GetEstimatedRepairDurationSeconds(float wearLevel)
        {
            float wearFactor = Mathf.Clamp(wearLevel / 100f, 0.25f, 1.0f);
            float speedMult = IsOwned ? Mathf.Max(1f, CurrentLevelConfig.repairSpeedMultiplier) : 1f;
            return Mathf.Max(15f, Mathf.Round((BASE_REPAIR_DURATION_SECONDS * wearFactor) / speedMult));
        }

        public bool IsVehicleInRepairOrQueue(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return false;
            for (int i = 0; i < _bays.Count; i++)
            {
                if (_bays[i] != null && _bays[i].BayState == RepairBayState.Repairing && _bays[i].repairingVehicleUnitId == unitId)
                    return true;
            }
            return _repairQueue.Contains(unitId);
        }

        public bool TryStartVehicleRepair(string unitId, out string message)
        {
            if (World.BuildingConstructionManager.Instance != null
                && !World.BuildingConstructionManager.Instance.IsConstructed(World.WorldBuildingKind.Workshop))
            {
                message = "Önce Tamir Atölyesini inşa etmelisin.";
                return false;
            }
            if (!IsOwned)
            {
                message = "Önce Tamir Atölyesini satın almalısın.";
                return false;
            }
            if (!IsActive)
            {
                message = "Tamir Atölyesi şu an pasif. Önce atölyeyi aktif et.";
                return false;
            }

            var fleet = FleetManager.Instance;
            OwnedVehicleUnit veh = fleet != null ? fleet.GetVehicleByUnitId(unitId) : null;
            if (veh == null)
            {
                message = "Araç bulunamadı.";
                return false;
            }
            if (veh.isInCarWash)
            {
                message = "Araç şu an yıkamada olduğu için tamire alınamıyor.";
                return false;
            }
            if (veh.isInMaintenance || IsVehicleInRepairOrQueue(unitId))
            {
                message = "Bu araç zaten tamir peronunda veya sırada.";
                return false;
            }
            if (veh.wearLevel < MIN_WEAR_TO_REPAIR && !veh.isOutOfService)
            {
                message = $"{veh.displayName} şu an iyi durumda, tamir gerekmiyor.";
                return false;
            }

            double cost = GetRepairCostForVehicle(veh, out double saved);
            if (veh.isOutOfService && cost <= 0) cost = 120;

            if (EconomyManager.Instance == null || !EconomyManager.Instance.TrySpendForMaintenance(cost))
            {
                message = $"Tamir için ₺{cost:N0} gerekli.";
                return false;
            }

            TotalRepairExpenses = Math.Round(TotalRepairExpenses + cost);
            TotalMaintenanceSaved = Math.Round(TotalMaintenanceSaved + saved);

            RepairBayData freeBay = FindFirstEmptyBay();
            if (freeBay != null)
            {
                BeginRepairInBay(freeBay, veh, cost);
                message = $"{veh.displayName} tamir peronuna alındı (-₺{cost:N0}).";
            }
            else
            {
                _repairQueue.Add(unitId);
                fleet.SetVehicleInMaintenance(unitId, true);
                message = $"Peronlar dolu. {veh.displayName} tamir sırasına eklendi (-₺{cost:N0}).";
            }

            AudioManager.Instance?.PlayClick();
            SaveManager.Instance?.SaveGame();
            OnRepairShopStateChanged?.Invoke();
            return true;
        }

        public int GetRepairableVehiclesCount(out double totalEstimatedCost)
        {
            totalEstimatedCost = 0;
            int count = 0;
            var fleet = FleetManager.Instance;
            if (!IsOwned || !IsActive || fleet == null || fleet.OwnedVehicles == null) return 0;

            for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
            {
                var veh = fleet.OwnedVehicles[i];
                if (veh == null || veh.isInCarWash || veh.isInMaintenance || IsVehicleInRepairOrQueue(veh.unitId)) continue;
                if (veh.wearLevel < MIN_WEAR_TO_REPAIR && !veh.isOutOfService) continue;

                double cost = GetRepairCostForVehicle(veh, out _);
                if (veh.isOutOfService && cost <= 0) cost = 120;
                totalEstimatedCost += cost;
                count++;
            }
            return count;
        }

        public bool TryRepairAllVehicles(out int repairedCount, out double totalCost, out string message)
        {
            repairedCount = 0;
            totalCost = 0;
            if (!IsOwned)
            {
                message = "Önce Tamir Atölyesini satın almalısın.";
                return false;
            }
            if (!IsActive)
            {
                message = "Tamir Atölyesi pasif durumda.";
                return false;
            }

            var fleet = FleetManager.Instance;
            if (fleet == null || fleet.OwnedVehicles == null)
            {
                message = "Tamir edilecek araç bulunamadı.";
                return false;
            }

            for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
            {
                var veh = fleet.OwnedVehicles[i];
                if (veh == null || veh.isInCarWash || veh.isInMaintenance || IsVehicleInRepairOrQueue(veh.unitId)) continue;
                if (veh.wearLevel < MIN_WEAR_TO_REPAIR && !veh.isOutOfService) continue;

                double estCost = GetRepairCostForVehicle(veh, out _);
                if (veh.isOutOfService && estCost <= 0) estCost = 120;
                if (TryStartVehicleRepair(veh.unitId, out _))
                {
                    repairedCount++;
                    totalCost += estCost;
                }
                else
                {
                    break;
                }
            }

            if (repairedCount > 0)
            {
                message = $"{repairedCount} araç bakıma alındı (-₺{totalCost:N0}).";
                return true;
            }

            message = "Bakım gerektiren uygun araç veya yeterli bakiye yok.";
            return false;
        }

        private void EnsureBaysMatchShopLevel()
        {
            int targetCount = CurrentLevelConfig.bayCapacity;
            while (_bays.Count < targetCount)
            {
                _bays.Add(new RepairBayData
                {
                    bayId = _bays.Count + 1,
                    state = (int)RepairBayState.Empty
                });
            }
        }

        private RepairBayData FindFirstEmptyBay()
        {
            for (int i = 0; i < _bays.Count; i++)
            {
                if (_bays[i] != null && _bays[i].BayState == RepairBayState.Empty)
                    return _bays[i];
            }
            return null;
        }

        private void BeginRepairInBay(RepairBayData bay, OwnedVehicleUnit veh, double costPaid)
        {
            if (bay == null || veh == null) return;
            float dur = GetEstimatedRepairDurationSeconds(Mathf.Max(20f, veh.wearLevel));
            bay.repairingVehicleUnitId = veh.unitId;
            bay.totalDurationSeconds = dur;
            bay.remainingSeconds = dur;
            bay.repairCostPaid = costPaid;
            bay.BayState = RepairBayState.Repairing;

            FleetManager.Instance?.SetVehicleInMaintenance(veh.unitId, true);
        }

        private void TryDispatchQueueToFreeBays()
        {
            if (!IsOwned || !IsActive) return;
            var fleet = FleetManager.Instance;
            if (fleet == null) return;

            while (_repairQueue.Count > 0)
            {
                RepairBayData freeBay = FindFirstEmptyBay();
                if (freeBay == null) break;

                string nextId = _repairQueue[0];
                _repairQueue.RemoveAt(0);
                OwnedVehicleUnit veh = fleet.GetVehicleByUnitId(nextId);
                if (veh != null && !veh.isInCarWash)
                {
                    BeginRepairInBay(freeBay, veh, 0);
                }
            }
        }

        private void ProcessElapsedTime(double elapsedSeconds, bool isOffline = false)
        {
            if (!IsOwned || elapsedSeconds <= 0.0) return;
            bool changed = false;

            for (int i = 0; i < _bays.Count; i++)
            {
                var bay = _bays[i];
                if (bay == null || bay.BayState != RepairBayState.Repairing) continue;

                bay.remainingSeconds = Mathf.Max(0f, bay.remainingSeconds - (float)elapsedSeconds);
                if (bay.remainingSeconds <= 0.01f)
                {
                    CompleteBayRepair(bay, notifyToast: !isOffline);
                }
                changed = true;
            }

            if (IsActive && _repairQueue.Count > 0)
            {
                TryDispatchQueueToFreeBays();
                changed = true;
            }

            _lastProcessedUtcTicks = DateTime.UtcNow.Ticks;
            if (changed) OnRepairShopStateChanged?.Invoke();
        }

        private void CompleteBayRepair(RepairBayData bay, bool notifyToast)
        {
            string unitId = bay.repairingVehicleUnitId;
            bay.repairingVehicleUnitId = "";
            bay.totalDurationSeconds = 0f;
            bay.remainingSeconds = 0f;
            bay.repairCostPaid = 0;
            bay.BayState = RepairBayState.Empty;
            TotalRepairsCompleted++;

            var fleet = FleetManager.Instance;
            OwnedVehicleUnit veh = fleet != null ? fleet.GetVehicleByUnitId(unitId) : null;
            if (veh != null)
            {
                veh.wearLevel = 0f;
                veh.wearInitialized = true;
                veh.isOutOfService = false;
                ApplyVehicleWearPerformance(veh);
                fleet.SetVehicleInMaintenance(unitId, false);
                if (notifyToast)
                {
                    AudioManager.Instance?.PlayUpgrade();
                    UIManager.Instance?.ShowToast($"{veh.displayName} tamiri tamamlandı! Sağlık: %100", isWarning: false);
                }
                OnVehicleRepairCompleted?.Invoke(veh.displayName);
            }

            TryDispatchQueueToFreeBays();
        }

        public void ProcessOfflineTime(double elapsedSeconds)
        {
            if (!_initialized || !IsOwned || elapsedSeconds <= 0.5) return;
            ProcessElapsedTime(elapsedSeconds, isOffline: true);
        }

        public RepairShopSaveData ExportSaveData()
        {
            var data = new RepairShopSaveData
            {
                initialized = true,
                isOwned = IsOwned,
                isActive = IsActive,
                shopLevel = ShopLevel,
                totalRepairsCompleted = TotalRepairsCompleted,
                totalRepairExpenses = TotalRepairExpenses,
                totalMaintenanceSaved = TotalMaintenanceSaved,
                lastProcessedUtcTicks = DateTime.UtcNow.Ticks,
                bays = new List<RepairBayData>(_bays.Count),
                repairQueue = new List<string>(_repairQueue)
            };

            for (int i = 0; i < _bays.Count; i++)
            {
                var b = _bays[i];
                if (b == null) continue;
                data.bays.Add(new RepairBayData
                {
                    bayId = b.bayId,
                    repairingVehicleUnitId = b.repairingVehicleUnitId,
                    totalDurationSeconds = b.totalDurationSeconds,
                    remainingSeconds = b.remainingSeconds,
                    repairCostPaid = b.repairCostPaid,
                    state = b.state
                });
            }
            return data;
        }

        public void LoadSaveData(RepairShopSaveData saved)
        {
            if (saved == null || !saved.initialized)
            {
                InitializeDefaultState();
                return;
            }

            _initialized = true;
            IsOwned = saved.isOwned;
            IsActive = saved.isActive;
            ShopLevel = Mathf.Clamp(saved.shopLevel, 1, MaxShopLevel);
            TotalRepairsCompleted = Math.Max(0, saved.totalRepairsCompleted);
            TotalRepairExpenses = Math.Max(0, saved.totalRepairExpenses);
            TotalMaintenanceSaved = Math.Max(0, saved.totalMaintenanceSaved);
            _lastProcessedUtcTicks = saved.lastProcessedUtcTicks > 0 ? saved.lastProcessedUtcTicks : DateTime.UtcNow.Ticks;

            _bays.Clear();
            if (saved.bays != null)
            {
                for (int i = 0; i < saved.bays.Count; i++)
                {
                    var b = saved.bays[i];
                    if (b == null) continue;
                    _bays.Add(new RepairBayData
                    {
                        bayId = b.bayId,
                        repairingVehicleUnitId = b.repairingVehicleUnitId ?? "",
                        totalDurationSeconds = Mathf.Max(0f, b.totalDurationSeconds),
                        remainingSeconds = Mathf.Max(0f, b.remainingSeconds),
                        repairCostPaid = Math.Max(0, b.repairCostPaid),
                        state = b.state
                    });
                }
            }

            _repairQueue.Clear();
            if (saved.repairQueue != null)
            {
                for (int i = 0; i < saved.repairQueue.Count; i++)
                {
                    if (!string.IsNullOrEmpty(saved.repairQueue[i]))
                        _repairQueue.Add(saved.repairQueue[i]);
                }
            }

            if (IsOwned) EnsureBaysMatchShopLevel();
            OnRepairShopStateChanged?.Invoke();
        }
    }
}
