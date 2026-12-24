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
    public enum VehicleAssignmentResult
    {
        Success = 0,
        InvalidDriver = 1,
        DriverAlreadyAssignedToVehicle = 2,
        DriverAssignedToCarWash = 3,
        NoAvailableVehicle = 4,
        VehicleAlreadyOccupied = 5,
        VehicleUnavailable = 6,
        VehicleBroken = 7,
        VehicleInMaintenance = 8,
        VehicleInCarWash = 9,
        DriverOnLeave = 10
    }

    public enum VehicleOperationalState
    {
        Available = 0,     // Musait
        Assigned = 1,      // Sofore Atanmis
        Delivering = 2,    // Teslimatta
        InCarWash = 3,     // Yikamada
        InMaintenance = 4, // Bakimda
        Broken = 5,        // Arizali
        OutOfFuel = 6,     // Yakit Bitti
        OnCorporateContract = 7 // Kurumsal Gorevde
    }

    [Serializable]
    public class OwnedVehicleUnit
    {
        public string unitId;
        public int tierIndex;
        public string displayName;
        public int assignedDriverId = -1;
        public float dirtiness;
        public float wearLevel;
        public bool wearInitialized = true;
        public float fuelLevel = 100f;
        public bool fuelInitialized = true;
        public int insuranceTier;
        public int deliveriesCompleted;
        public bool isInCarWash;
        public bool isInMaintenance;
        public bool isOutOfService;
        public bool isOnCorporateContract;
        public CourierController worldController;
    }

    [Serializable]
    public class SavedVehicleRecord
    {
        public string unitId;
        public int tierIndex;
        public string displayName;
        public int assignedDriverId = -1;
        public float dirtiness;
        public float wearLevel;
        public bool wearInitialized = true;
        public float fuelLevel = 100f;
        public bool fuelInitialized = true;
        public int insuranceTier;
        public int deliveriesCompleted;
        public bool isInCarWash;
        public bool isInMaintenance;
        public bool isOutOfService;
        public bool isOnCorporateContract;
    }

    public enum DriverWorkState
    {
        Idle = 0,               // Bosta
        Delivering = 1,         // Teslimatta
        OnLeave = 2,            // Izinli
        WaitingForVehicle = 3,  // Arac Bekliyor
        Working = 4             // Calisiyor
    }

    [Serializable]
    public class HiredDriverUnit
    {
        public int driverId;
        public string driverName;
        public string specialtyLabel;
        public float speedBonus = 1.0f;
        public float rewardBonus = 1.0f;
        public double hireCost;
        public int assignedVehicleSlot = -1;
        public int staffLevel = 1;
        public int driverXp = 0;
        public int deliveriesCompleted = 0;
        public int onTimeDeliveries = 0;
        public int specialization = 0;
        public int requiredPlayerLevel = 1;
        public bool isOnLeave;

        // Eski v4/v5 kayitlarinin guvenli migrasyonu icin korunur; artik soforlere yikama atanmaz
        public int assignedCarWashBayId = -1;

        public int XpToNextLevel => 80 + Mathf.Max(0, staffLevel - 1) * 55;
        public float EffectiveSpeedBonus => speedBonus * (1f + Mathf.Max(0, staffLevel - 1) * 0.025f) * (specialization == (int)DriverSpecialization.Speedster ? 1.10f : 1f);
        public float EffectiveRewardBonus => rewardBonus * (1f + Mathf.Max(0, staffLevel - 1) * 0.03f);
        public float FuelSavingsMultiplier => specialization == (int)DriverSpecialization.EcoDriver ? 0.75f : 1f;
        public float DamageRiskMultiplier => Mathf.Clamp(1f - Mathf.Max(0, staffLevel - 1) * 0.04f, 0.35f, 1f) * (specialization == (int)DriverSpecialization.CarefulHandler ? 0.40f : 1f);
        public float UrgentRewardMultiplier => specialization == (int)DriverSpecialization.ExpressSpecialist ? 1.20f : 1f;

        public bool IsAssignedToVehicle => assignedVehicleSlot >= 0;
        public bool IsAssignedToCarWash => false;
        public bool IsIdle => assignedVehicleSlot < 0 && !isOnLeave;
        public DriverWorkState WorkState => IsAssignedToVehicle
            ? DriverWorkState.Delivering
            : (isOnLeave ? DriverWorkState.OnLeave : DriverWorkState.Idle);
    }

    public class FleetManager : MonoBehaviour
    {
        public static FleetManager Instance { get; private set; }

        public const float DRIVER_POOL_REFRESH_SECONDS = 1200f;
        public const int INSTANT_REFRESH_GEM_COST = 5;
        public const int MAX_VISIBLE_ROAD_COURIERS = 6;

        [Header("Arac Siniflari (Galeri Lv.1 -> Lv.5)")]
        [SerializeField] private List<VehicleTierConfig> vehicleTiers = new List<VehicleTierConfig>();

        [Header("Filo Referanslari")]
        [SerializeField] private GameObject defaultCourierPrefab = null;
        [SerializeField] private Transform depotSpawnPoint;
        [SerializeField] private Transform couriersParent;

        private readonly List<OwnedVehicleUnit> _ownedVehicles = new List<OwnedVehicleUnit>();
        private readonly List<HiredDriverUnit> _hiredDrivers = new List<HiredDriverUnit>();
        private readonly List<HiredDriverUnit> _availableCandidates = new List<HiredDriverUnit>();

        private int _nextDriverIdCounter = 100;
        private float _poolRefreshTimer = DRIVER_POOL_REFRESH_SECONDS;
        private bool _hasLoadedFromSave;

        private static readonly string[] FirstNames =
        {
            "Ahmet", "Burak", "Selin", "Mert", "Canan", "Emre", "Zeynep", "Kaan",
            "Deniz", "Tolga", "Elif", "Onur", "Ece", "Sinan", "Melis", "Volkan", "Cem", "Irem"
        };

        private static readonly string[] LastNames =
        {
            "Yilmaz", "Kaya", "Demir", "Ozturk", "Aydin", "Sahin", "Yildiz", "Celik",
            "Arslan", "Dogan", "Kilic", "Aslan", "Cetin", "Kara", "Koc", "Kurt", "Ozkan"
        };

        public IReadOnlyList<VehicleTierConfig> VehicleTiers => vehicleTiers;
        public IReadOnlyList<OwnedVehicleUnit> OwnedVehicles => _ownedVehicles;
        public IReadOnlyList<HiredDriverUnit> HiredDrivers => _hiredDrivers;
        public IReadOnlyList<HiredDriverUnit> AvailableCandidates => _availableCandidates;
        public float TimeUntilNextDriverRefresh => Mathf.Max(0f, _poolRefreshTimer);
        public int NextDriverIdCounter => _nextDriverIdCounter;

        public int GalleryLevel { get; private set; } = 1;
        public int FleetLevel { get; private set; } = 1;
        public int VehicleSpeedLevel { get; private set; } = 1;

        public int MaxSpeedLevel
        {
            get
            {
                var bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : null;
                return bal != null ? Mathf.Max(1, bal.maxSpeedLevel) : 35;
            }
        }

        public bool IsSpeedMaxLevel => VehicleSpeedLevel >= MaxSpeedLevel;

        public int MaxVehicleSlots => Mathf.Min(
            FleetLevel * 2,
            WarehouseManager.Instance != null ? WarehouseManager.Instance.MaxCourierCapacity : 2);

        public int MaxDriverSlots => WarehouseManager.Instance != null ? WarehouseManager.Instance.MaxDriverCapacity : 3;
        public bool HasFreeDriverSlot => _hiredDrivers.Count < MaxDriverSlots;

        public int GalleryUnlockPlayerLevel => UnlockManager.Instance != null
            ? UnlockManager.Instance.GetRequiredLevelForFeature("feat_vehicle_gallery", 2)
            : 2;

        public int TotalOwnedVehicles => _ownedVehicles.Count;

        public int ActiveCourierCount
        {
            get
            {
                int active = 0;
                for (int i = 0; i < _ownedVehicles.Count; i++)
                {
                    var v = _ownedVehicles[i];
                    if (v.assignedDriverId >= 0 && IsVehicleOperational(v)) active++;
                }
                return active;
            }
        }

        public bool IsVehicleOutOfFuel(OwnedVehicleUnit veh)
        {
            if (veh == null) return false;
            float tank = GetTierFuelTankLitres(veh.tierIndex);
            return tank > 0.1f && veh.fuelLevel <= 0.1f;
        }

        public bool IsVehicleOperational(OwnedVehicleUnit veh)
        {
            return veh != null && !veh.isOnCorporateContract && !veh.isOutOfService && !veh.isInMaintenance && !veh.isInCarWash && !IsVehicleOutOfFuel(veh) && veh.worldController != null;
        }

        public VehicleOperationalState GetVehicleState(OwnedVehicleUnit veh)
        {
            if (veh == null) return VehicleOperationalState.Broken;
            if (veh.isOnCorporateContract) return VehicleOperationalState.OnCorporateContract;
            if (veh.isOutOfService) return VehicleOperationalState.Broken;
            if (veh.isInMaintenance) return VehicleOperationalState.InMaintenance;
            if (veh.isInCarWash) return VehicleOperationalState.InCarWash;
            if (IsVehicleOutOfFuel(veh)) return VehicleOperationalState.OutOfFuel;
            if (veh.assignedDriverId >= 0)
            {
                return (veh.worldController != null && veh.worldController.HasAssignedDriver)
                    ? VehicleOperationalState.Delivering
                    : VehicleOperationalState.Assigned;
            }
            return VehicleOperationalState.Available;
        }

        public static string GetVehicleStateLabel(VehicleOperationalState state)
        {
            switch (state)
            {
                case VehicleOperationalState.Available: return "Müsait";
                case VehicleOperationalState.Assigned: return "Şoföre Atanmış";
                case VehicleOperationalState.Delivering: return "Teslimatta";
                case VehicleOperationalState.InCarWash: return "Yıkamada";
                case VehicleOperationalState.InMaintenance: return "Bakımda";
                case VehicleOperationalState.Broken: return "Arızalı";
                case VehicleOperationalState.OutOfFuel: return "Yakıt Bitti";
                case VehicleOperationalState.OnCorporateContract: return "Kurumsal Görevde";
                default: return "Müsait";
            }
        }

        public DriverWorkState GetDriverState(HiredDriverUnit drv)
        {
            if (drv == null) return DriverWorkState.Idle;
            if (drv.isOnLeave) return DriverWorkState.OnLeave;

            if (drv.IsAssignedToVehicle && drv.assignedVehicleSlot < _ownedVehicles.Count)
            {
                VehicleOperationalState vState = GetVehicleState(_ownedVehicles[drv.assignedVehicleSlot]);
                if (vState == VehicleOperationalState.Delivering) return DriverWorkState.Delivering;
                if (vState == VehicleOperationalState.InCarWash ||
                    vState == VehicleOperationalState.InMaintenance ||
                    vState == VehicleOperationalState.Broken)
                {
                    return DriverWorkState.WaitingForVehicle;
                }
                return DriverWorkState.Working;
            }

            return DriverWorkState.Idle;
        }

        public static string GetDriverStateLabel(DriverWorkState state)
        {
            switch (state)
            {
                case DriverWorkState.Idle: return "Boşta";
                case DriverWorkState.WaitingForVehicle: return "Araç Bekliyor";
                case DriverWorkState.Working: return "Çalışıyor";
                case DriverWorkState.Delivering: return "Teslimatta";
                case DriverWorkState.OnLeave: return "İzinli";
                default: return "Boşta";
            }
        }

        public List<int> GetAvailableVehicleSlots()
        {
            var slots = new List<int>(_ownedVehicles.Count);
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                if (IsVehicleAvailableForAssignment(_ownedVehicles[i]))
                    slots.Add(i);
            }
            return slots;
        }

        public void SetVehicleInMaintenance(string unitId, bool inMaintenance)
        {
            OwnedVehicleUnit veh = GetVehicleByUnitId(unitId);
            if (veh == null) return;

            veh.isInMaintenance = inMaintenance;
            if (veh.worldController != null)
            {
                veh.worldController.SetOutOfService(veh.isOutOfService || veh.isInMaintenance);
            }
            RefreshVisualRoadCap();
            OnFleetChanged?.Invoke();
        }

        public bool IsVehicleAvailableForAssignment(OwnedVehicleUnit veh)
        {
            return IsVehicleOperational(veh) && veh.assignedDriverId < 0;
        }

        public int GetAvailableVehicleCount()
        {
            int count = 0;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                if (IsVehicleAvailableForAssignment(_ownedVehicles[i])) count++;
            }
            return count;
        }

        public int GetOperationalVehicleCount()
        {
            int count = 0;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                if (IsVehicleOperational(_ownedVehicles[i])) count++;
            }
            return count;
        }

        public int GetOutOfServiceVehicleCount()
        {
            int count = 0;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                if (_ownedVehicles[i] != null && _ownedVehicles[i].isOutOfService) count++;
            }
            return count;
        }

        public int GetIdleDriverCount()
        {
            int count = 0;
            for (int i = 0; i < _hiredDrivers.Count; i++)
            {
                if (_hiredDrivers[i] != null && _hiredDrivers[i].IsIdle) count++;
            }
            return count;
        }

        public void SetVehicleOutOfService(string unitId, bool outOfService)
        {
            OwnedVehicleUnit veh = GetVehicleByUnitId(unitId);
            if (veh == null) return;

            veh.isOutOfService = outOfService;
            if (veh.worldController != null)
            {
                veh.worldController.SetOutOfService(veh.isOutOfService || veh.isInMaintenance);
            }
            RefreshVisualRoadCap();
            OnFleetChanged?.Invoke();
        }

        public int CurrentVehicleTierIndex
        {
            get
            {
                int highestTier = 0;
                for (int i = 0; i < _ownedVehicles.Count; i++)
                {
                    if (_ownedVehicles[i].tierIndex > highestTier) highestTier = _ownedVehicles[i].tierIndex;
                }
                return highestTier;
            }
        }

        public VehicleTierConfig CurrentTier
        {
            get
            {
                if (vehicleTiers == null || vehicleTiers.Count == 0) return null;
                return vehicleTiers[Mathf.Clamp(CurrentVehicleTierIndex, 0, vehicleTiers.Count - 1)];
            }
        }

        public float CurrentVehicleRewardMultiplier => CurrentTier != null ? CurrentTier.rewardMultiplier : 1f;

        public float CurrentCourierSpeed
        {
            get
            {
                var bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : null;
                float baseSpd = bal != null ? bal.baseCourierSpeed : 5.0f;
                float inc = bal != null ? bal.speedIncreasePerLevel * 0.75f : 0.60f;
                float mgrMult = OperationsManager.Instance != null ? OperationsManager.Instance.ManagerSpeedMultiplier : 1f;
                return (baseSpd + (VehicleSpeedLevel - 1) * inc) * mgrMult;
            }
        }

        public event Action OnFleetChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureVehicleTierMetadata();
            EnsureInitialDriversAndPool();
        }

        private void EnsureVehicleTierMetadata()
        {
            if (vehicleTiers == null) vehicleTiers = new List<VehicleTierConfig>();

            // Mevcut 0..4 slotlarin kategorilerini ve gercekci operasyon verilerini guncelle (prefab ve ikonlari koru!)
            ApplyTierDefaults(0, VehicleCategory.Motorcycle, "Motosiklet", 1, 0, 1.0f, 1.0f, 14f, 0.35f, 25, 10, "Şehir içi hızlı paket");
            ApplyTierDefaults(1, VehicleCategory.Bicycle, "E-Bisiklet", 2, 950, 0.96f, 1.18f, 0f, 0f, 15, 4, "Yakıtsız mahalle dağıtımı");
            ApplyTierDefaults(2, VehicleCategory.PanelVan, "Panelvan", 4, 4500, 1.12f, 1.65f, 55f, 0.85f, 450, 18, "Esnaf & market teslimatı");
            ApplyTierDefaults(3, VehicleCategory.Truck, "Kamyon", 11, 16500, 1.24f, 2.35f, 140f, 1.45f, 3500, 34, "Ağır sanayi & kurumsal yük");
            ApplyTierDefaults(4, VehicleCategory.SemiTruck, "Tır", 16, 42000, 1.38f, 3.40f, 320f, 2.20f, 18000, 58, "Şehirlerarası mega lojistik");

            // Eksik 5 (Hafif Ticari) ve 6 (Hava Kargo) turlerini mevcut ikon/prefab referanslarini yeniden kullanarak ekle
            EnsureExtraTierSlot(5, VehicleCategory.LightCommercial, "Hafif Ticari Araç", "Çoklu paket ve ticari bölge taşıyıcısı.", 7, 9200, 1.18f, 1.95f, 75f, 1.05f, 1200, 24, "Ticari bölge & çoklu paket", 2);
            EnsureExtraTierSlot(6, VehicleCategory.AirCargo, "Hava Kargo", "Uluslararası ekspres hava kargo filosu.", 25, 125000, 1.65f, 5.20f, 600f, 3.60f, 45000, 110, "Uluslararası ekspres hava", 4);

            // Elmas ile alinabilen Binek Arac ve Kamyon siniflari (Sv.5 / 10 / 15 / 20)
            EnsureExtraTierSlot(7, VehicleCategory.PassengerCar, "Binek Araç (Elmas)", "Elmasla alınan hızlı şehir içi binek kurye aracı.", 5, 0, 1.32f, 2.05f, 48f, 0.70f, 220, 14, "Hızlı şehir içi binek teslimat", 2, gemCost: 25);
            EnsureExtraTierSlot(8, VehicleCategory.Truck, "Elmas Kamyon", "Elmasla alınan yüksek kapasiteli kamyon.", 10, 0, 1.36f, 2.95f, 150f, 1.35f, 4800, 30, "Ağır yük & yüksek gelir", 3, gemCost: 55);
            EnsureExtraTierSlot(9, VehicleCategory.PassengerCar, "Lüks Binek Araç (Elmas)", "Elmasla alınan VIP ekspres binek kurye aracı.", 15, 0, 1.54f, 3.85f, 55f, 0.78f, 350, 22, "VIP ekspres şehir içi teslimat", 2, gemCost: 95);
            EnsureExtraTierSlot(10, VehicleCategory.SemiTruck, "Elmas Ağır Kamyon", "Elmasla alınan elit uzun yol ağır kamyonu.", 20, 0, 1.58f, 4.95f, 340f, 2.05f, 24000, 52, "Elit uzun yol ağır lojistik", 4, gemCost: 150);
        }

        private void ApplyTierDefaults(
            int idx, VehicleCategory cat, string defaultName, int reqLvl, double cost,
            float spd, float rew, float tankL, float consPerKm, int capKg, double maintPerMin, string usageArea)
        {
            if (idx >= vehicleTiers.Count || vehicleTiers[idx] == null) return;
            var t = vehicleTiers[idx];
            t.category = cat;
            if (idx == 1) t.tierName = defaultName; // Scooter slotu E-Bisiklet yakitsiz kategori olarak islenir
            t.fuelTankLitres = tankL;
            t.fuelConsumptionPerKm = consPerKm;
            t.cargoCapacityKg = capKg;
            t.maintenanceCostPerMinute = maintPerMin;
            t.usageAreaTR = usageArea;
            if (t.requiredCompanyLevel <= 1 && reqLvl > 1) t.requiredCompanyLevel = reqLvl;
            if (t.unlockCost <= 0 && cost > 0) t.unlockCost = cost;
            if (t.speedMultiplier <= 0f) t.speedMultiplier = spd;
            if (t.rewardMultiplier <= 0f) t.rewardMultiplier = rew;
        }

        private void EnsureExtraTierSlot(
            int idx, VehicleCategory cat, string name, string desc, int reqLvl, double cost,
            float spd, float rew, float tankL, float consPerKm, int capKg, double maintPerMin, string usageArea, int fallbackVisualIdx, int gemCost = 0)
        {
            if (vehicleTiers.Count > idx && vehicleTiers[idx] != null)
            {
                ApplyTierDefaults(idx, cat, name, reqLvl, cost, spd, rew, tankL, consPerKm, capKg, maintPerMin, usageArea);
                if (gemCost > 0) vehicleTiers[idx].gemCost = gemCost;
                return;
            }

            VehicleTierConfig runtimeCfg = ScriptableObject.CreateInstance<VehicleTierConfig>();
            runtimeCfg.name = $"RuntimeTier_{idx}_{cat}";
            runtimeCfg.category = cat;
            runtimeCfg.tierName = name;
            runtimeCfg.description = desc;
            runtimeCfg.requiredCompanyLevel = reqLvl;
            runtimeCfg.unlockCost = cost;
            runtimeCfg.gemCost = gemCost;
            runtimeCfg.speedMultiplier = spd;
            runtimeCfg.rewardMultiplier = rew;
            runtimeCfg.dirtAccumulationMultiplier = cat == VehicleCategory.AirCargo ? 0.65f : 1.0f;
            runtimeCfg.fuelTankLitres = tankL;
            runtimeCfg.fuelConsumptionPerKm = consPerKm;
            runtimeCfg.cargoCapacityKg = capKg;
            runtimeCfg.maintenanceCostPerMinute = maintPerMin;
            runtimeCfg.usageAreaTR = usageArea;

            if (fallbackVisualIdx >= 0 && fallbackVisualIdx < vehicleTiers.Count && vehicleTiers[fallbackVisualIdx] != null)
            {
                runtimeCfg.vehiclePrefab = vehicleTiers[fallbackVisualIdx].vehiclePrefab;
                runtimeCfg.previewIcon = vehicleTiers[fallbackVisualIdx].previewIcon;
            }

            while (vehicleTiers.Count <= idx) vehicleTiers.Add(null);
            vehicleTiers[idx] = runtimeCfg;
        }

        public float GetTierFuelTankLitres(int tierIndex)
        {
            var t = GetTierConfig(tierIndex);
            return t != null ? Mathf.Max(0f, t.fuelTankLitres) : 14f;
        }

        public float GetTierFuelConsumptionPerKm(int tierIndex)
        {
            var t = GetTierConfig(tierIndex);
            return t != null ? Mathf.Max(0f, t.fuelConsumptionPerKm) : 0.35f;
        }

        public int GetTierCapacityKg(int tierIndex)
        {
            var t = GetTierConfig(tierIndex);
            return t != null ? Mathf.Max(10, t.cargoCapacityKg) : 25;
        }

        public void ConsumeVehicleFuel(string unitId, float distanceMeters)
        {
            if (distanceMeters <= 0.1f) return;
            OwnedVehicleUnit veh = GetVehicleByUnitId(unitId);
            if (veh == null) return;

            float tank = GetTierFuelTankLitres(veh.tierIndex);
            float perKm = GetTierFuelConsumptionPerKm(veh.tierIndex);
            if (tank <= 0.1f || perKm <= 0f) return; // Yakitsiz arac (E-Bisiklet)

            HiredDriverUnit drv = veh.assignedDriverId >= 0 ? GetDriverById(veh.assignedDriverId) : null;
            float drvFactor = drv != null ? drv.FuelSavingsMultiplier : 1f;

            // Oyun olcegi: 100 oyun metresi = ~0.35 km esdegeri yakit tuketimi
            float litresUsed = (distanceMeters / 285f) * perKm * drvFactor;
            if (litresUsed <= 0f) return;

            float percentUsed = (litresUsed / tank) * 100f;
            float prev = veh.fuelLevel;
            veh.fuelLevel = Mathf.Clamp(veh.fuelLevel - percentUsed, 0f, 100f);
            CompanySimulationManager.Instance?.RecordFuelConsumptionStats(litresUsed);

            if (prev > 0.1f && veh.fuelLevel <= 0.1f)
            {
                veh.fuelLevel = 0f;
                if (veh.worldController != null) veh.worldController.SetOutOfFuel(true);
                RefreshVisualRoadCap();
                OnFleetChanged?.Invoke();
            }
        }

        public double GetRefuelCostForVehicle(OwnedVehicleUnit veh)
        {
            if (veh == null) return 0;
            float tank = GetTierFuelTankLitres(veh.tierIndex);
            if (tank <= 0.1f || veh.fuelLevel >= 99.5f) return 0;
            float neededLitres = tank * ((100f - Mathf.Clamp(veh.fuelLevel, 0f, 100f)) / 100f);
            float pricePerL = CompanySimulationManager.Instance != null
                ? CompanySimulationManager.Instance.GetEffectiveFuelPricePerLitre(out _)
                : CompanySimulationManager.BASE_FUEL_PRICE;
            return Math.Max(5, Math.Round(neededLitres * pricePerL * 0.25));
        }

        public bool TryRefuelVehicle(string unitId, out double costPaid, out string message)
        {
            costPaid = 0;
            OwnedVehicleUnit veh = GetVehicleByUnitId(unitId);
            if (veh == null)
            {
                message = "Araç bulunamadı.";
                return false;
            }
            if (GetTierFuelTankLitres(veh.tierIndex) <= 0.1f)
            {
                message = "Bu araç yakıt gerektirmez.";
                return false;
            }
            if (veh.fuelLevel >= 99.5f)
            {
                message = "Depo zaten dolu.";
                return false;
            }

            double cost = GetRefuelCostForVehicle(veh);
            if (EconomyManager.Instance == null || !EconomyManager.Instance.CanAfford(cost))
            {
                message = $"Yetersiz bakiye (₺{cost:N0} gerekli).";
                return false;
            }

            costPaid = EconomyManager.Instance.ChargeFuelExpense(cost);
            veh.fuelLevel = 100f;
            if (veh.worldController != null) veh.worldController.SetOutOfFuel(false);
            RefreshVisualRoadCap();
            RetentionAndEventsManager.Instance?.NotifyVehicleRefueled();
            OnFleetChanged?.Invoke();
            message = $"{veh.displayName} deposu dolduruldu (-₺{costPaid:N0}).";
            return true;
        }

        public bool TryRefuelAllVehicles(out int refueledCount, out double totalCost)
        {
            refueledCount = 0;
            totalCost = 0;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                var v = _ownedVehicles[i];
                if (v != null && GetTierFuelTankLitres(v.tierIndex) > 0.1f && v.fuelLevel < 98f)
                {
                    if (TryRefuelVehicle(v.unitId, out double paid, out _))
                    {
                        refueledCount++;
                        totalCost += paid;
                    }
                    else
                    {
                        break;
                    }
                }
            }
            return refueledCount > 0;
        }

        public bool TrySetVehicleInsurance(string unitId, InsuranceTier tier, out string message)
        {
            OwnedVehicleUnit veh = GetVehicleByUnitId(unitId);
            if (veh == null)
            {
                message = "Araç bulunamadı.";
                return false;
            }
            if (veh.insuranceTier == (int)tier)
            {
                message = "Araç zaten bu sigorta paketinde.";
                return false;
            }

            double upfront = CompanySimulationManager.GetInsuranceUpfrontCost(tier);
            if (upfront > 0 && (EconomyManager.Instance == null || !EconomyManager.Instance.CanAfford(upfront)))
            {
                message = $"Sigorta için ₺{upfront:N0} gerekli.";
                return false;
            }

            if (upfront > 0) EconomyManager.Instance.ChargeInsuranceExpense(upfront);
            veh.insuranceTier = (int)tier;
            OnFleetChanged?.Invoke();
            message = tier == InsuranceTier.None
                ? $"{veh.displayName} sigortası iptal edildi."
                : $"{veh.displayName} -> {CompanySimulationManager.GetInsuranceLabel(tier)} aktif!";
            return true;
        }

        public void AwardDriverDeliveryXp(int driverId, bool onTime, bool urgentBonus)
        {
            HiredDriverUnit drv = GetDriverById(driverId);
            if (drv == null) return;

            drv.deliveriesCompleted++;
            if (onTime) drv.onTimeDeliveries++;

            int xpGain = 18 + (onTime ? 6 : 0) + (urgentBonus ? 12 : 0);
            drv.driverXp += xpGain;
            bool leveledUp = false;

            while (drv.staffLevel < 15 && drv.driverXp >= drv.XpToNextLevel)
            {
                drv.driverXp -= drv.XpToNextLevel;
                drv.staffLevel++;
                leveledUp = true;
                if (drv.staffLevel >= 3 && drv.specialization == (int)DriverSpecialization.None)
                {
                    drv.specialization = 1 + (drv.driverId % 4);
                }
            }

            if (leveledUp && drv.IsAssignedToVehicle && drv.assignedVehicleSlot < _ownedVehicles.Count)
            {
                var veh = _ownedVehicles[drv.assignedVehicleSlot];
                if (veh != null && veh.worldController != null)
                {
                    float tierReward = GetTierRewardMultiplier(veh.tierIndex);
                    veh.worldController.SetDriverAssigned(true, drv.EffectiveSpeedBonus, drv.EffectiveRewardBonus * tierReward);
                }
            }

            OnFleetChanged?.Invoke();
        }

        public static string GetDriverSpecializationLabel(int specialization)
        {
            switch ((DriverSpecialization)specialization)
            {
                case DriverSpecialization.Speedster: return "Hız Uzmanı (+%10 Hız)";
                case DriverSpecialization.EcoDriver: return "Eko Sürücü (-%25 Yakıt)";
                case DriverSpecialization.CarefulHandler: return "Titiz Taşıyıcı (-%60 Hasar)";
                case DriverSpecialization.ExpressSpecialist: return "Acil Uzmanı (+%20 Acil)";
                default: return "Standart (Sv.3'te Uzmanlık)";
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (!_hasLoadedFromSave)
            {
                EnsureDefaultStarterVehicleAndDriver();
            }
        }

        private void Update()
        {
            _poolRefreshTimer -= Time.deltaTime;
            if (_poolRefreshTimer <= 0f)
            {
                RefreshCandidatePool();
            }
        }

        public void NotifyFleetChangedExternal() => OnFleetChanged?.Invoke();

        public HiredDriverUnit GetDriverById(int driverId)
        {
            for (int i = 0; i < _hiredDrivers.Count; i++)
            {
                if (_hiredDrivers[i].driverId == driverId) return _hiredDrivers[i];
            }
            return null;
        }

        public int GetAssignedVehicleSlotForDriver(int driverId)
        {
            if (driverId < 0) return -1;
            int foundSlot = -1;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                if (_ownedVehicles[i] != null && _ownedVehicles[i].assignedDriverId == driverId)
                {
                    foundSlot = i;
                    break;
                }
            }

            HiredDriverUnit drv = GetDriverById(driverId);
            if (drv != null) drv.assignedVehicleSlot = foundSlot;
            return foundSlot;
        }

        public OwnedVehicleUnit GetVehicleByUnitId(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                if (_ownedVehicles[i].unitId == unitId) return _ownedVehicles[i];
            }
            return null;
        }

        public VehicleTierConfig GetTierConfig(int tierIndex)
        {
            if (vehicleTiers == null || tierIndex < 0 || tierIndex >= vehicleTiers.Count) return null;
            return vehicleTiers[tierIndex];
        }

        /// <summary>
        /// Eski kayitlarda HiredDrivers icinde bulunan oto yikama uzmanlarini guvenle ayiklar ve CarWashManager'a aktarir.
        /// Boylece soforler ve yikama iscileri tamamen ayrilir, mevcut kayitlar da kaybolmaz.
        /// </summary>
        public List<HiredDriverUnit> ExtractLegacyCarWashDriversForMigration()
        {
            var extracted = new List<HiredDriverUnit>();
            for (int i = _hiredDrivers.Count - 1; i >= 0; i--)
            {
                HiredDriverUnit d = _hiredDrivers[i];
                if (d == null)
                {
                    _hiredDrivers.RemoveAt(i);
                    continue;
                }

                bool isLegacyWashWorker = d.assignedCarWashBayId >= 0 ||
                    (!string.IsNullOrEmpty(d.specialtyLabel) && d.specialtyLabel.IndexOf("Yikama", StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (d.driverId == 2 && d.assignedVehicleSlot < 0 && d.hireCost <= 0);

                if (isLegacyWashWorker)
                {
                    if (d.assignedVehicleSlot >= 0 && d.assignedVehicleSlot < _ownedVehicles.Count)
                    {
                        UnassignDriverFromVehicle(d.assignedVehicleSlot, notify: false);
                    }
                    extracted.Add(d);
                    _hiredDrivers.RemoveAt(i);
                }
            }
            return extracted;
        }

        public void SetVehicleInCarWash(string unitId, bool inCarWash)
        {
            OwnedVehicleUnit veh = GetVehicleByUnitId(unitId);
            if (veh == null) return;

            veh.isInCarWash = inCarWash;
            if (veh.worldController != null)
            {
                veh.worldController.SetInCarWash(inCarWash);
            }
            RefreshVisualRoadCap();
            OnFleetChanged?.Invoke();
        }

        /// <summary>
        /// Sehirde gorsel kalabalik olusmamasi icin ayni anda yolda en fazla MAX_VISIBLE_ROAD_COURIERS (6)
        /// aktif kurye gosterilir; diger aktif araclar arka planda eksiksiz gelir uretmeye devam eder.
        /// </summary>
        public void RefreshVisualRoadCap()
        {
            int visibleAssigned = 0;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                var v = _ownedVehicles[i];
                if (v == null || v.worldController == null) continue;

                bool isActive = v.assignedDriverId >= 0 && IsVehicleOperational(v);
                bool allowShow = isActive && visibleAssigned < MAX_VISIBLE_ROAD_COURIERS;
                if (allowShow) visibleAssigned++;
                v.worldController.SetAllowedVisualOnRoad(allowShow);
            }
        }

        public void ApplyVehicleDirtinessPerformance(OwnedVehicleUnit veh)
        {
            if (veh == null || veh.worldController == null) return;
            var cfg = CarWashManager.Instance != null ? CarWashManager.Instance.Config : null;
            CarWashCalculator.GetDirtinessPerformanceMultipliers(veh.dirtiness, cfg, out float spdPenalty, out float rewPenalty);
            veh.worldController.SetDirtinessMultipliers(spdPenalty, rewPenalty);
        }

        private void ResolveWorldReferences()
        {
            if (depotSpawnPoint == null)
            {
                GameObject sp = GameObject.Find("WP_Depot_Exit");
                if (sp != null) depotSpawnPoint = sp.transform;
            }

            if (couriersParent == null)
            {
                GameObject city = GameObject.Find("--- CITY_WORLD ---");
                if (city != null) couriersParent = city.transform;
            }
        }

        private void EnsureInitialDriversAndPool()
        {
            if (_hiredDrivers.Count == 0)
            {
                _hiredDrivers.Add(new HiredDriverUnit
                {
                    driverId = 1,
                    driverName = "Ahmet Yilmaz",
                    specialtyLabel = "Baslangic Soforu",
                    speedBonus = 1.00f,
                    rewardBonus = 1.00f,
                    hireCost = 0,
                    assignedVehicleSlot = 0,
                    staffLevel = 1,
                    assignedCarWashBayId = -1
                });
            }

            if (_availableCandidates.Count == 0)
            {
                RefreshCandidatePool(false);
            }
        }

        public void EnsureDefaultStarterVehicleAndDriver()
        {
            EnsureInitialDriversAndPool();
            ResolveWorldReferences();

            if (_ownedVehicles.Count > 0)
            {
                if (_ownedVehicles[0].assignedDriverId < 0 && _hiredDrivers.Count > 0 && !_hiredDrivers[0].IsAssignedToCarWash)
                {
                    AssignDriverToVehicle(_hiredDrivers[0].driverId, 0);
                }
                return;
            }

            CourierController starterCourier = FindExistingStarterCourier();
            Vector3 parkPos = GetDepotParkPosition(0);

            if (starterCourier == null)
            {
                starterCourier = SpawnVehicleObject(0, 0, "Active_Courier_01", parkPos, "VEH_01");
            }

            if (starterCourier == null)
            {
                Debug.LogWarning("[FleetManager] Baslangic kurye prefab'i bulunamadi.");
                return;
            }

            string starterName = (vehicleTiers != null && vehicleTiers.Count > 0)
                ? $"{vehicleTiers[0].tierName} #1"
                : "Baslangic Motoru #1";

            HiredDriverUnit defaultDriver = _hiredDrivers[0];
            defaultDriver.assignedVehicleSlot = 0;

            float tierReward = GetTierRewardMultiplier(0);
            float tierSpeed = GetTierSpeedMultiplier(0);

            starterCourier.BindVehicleUnit("VEH_01");
            starterCourier.BindDriver(defaultDriver.driverId);
            starterCourier.SetDepotParkPosition(parkPos);
            starterCourier.SetMoveSpeed(CurrentCourierSpeed * tierSpeed);
            starterCourier.SetDriverAssigned(true, defaultDriver.EffectiveSpeedBonus, defaultDriver.EffectiveRewardBonus * tierReward);

            var starterUnit = new OwnedVehicleUnit
            {
                unitId = "VEH_01",
                tierIndex = 0,
                displayName = starterName,
                assignedDriverId = defaultDriver.driverId,
                dirtiness = 0f,
                fuelLevel = 100f,
                fuelInitialized = true,
                insuranceTier = 0,
                isInCarWash = false,
                worldController = starterCourier
            };
            _ownedVehicles.Add(starterUnit);
            ApplyVehicleDirtinessPerformance(starterUnit);
            ValidateFleetConsistency();

            OnFleetChanged?.Invoke();
        }

        private CourierController FindExistingStarterCourier()
        {
            GameObject existingStarterObj = GameObject.Find("Active_Courier_01");
            if (existingStarterObj != null)
            {
                var ctrl = existingStarterObj.GetComponent<CourierController>();
                if (ctrl != null) return ctrl;
            }
            return FindAnyObjectByType<CourierController>();
        }

        private CourierController SpawnVehicleObject(int tierIndex, int slotIndex, string objectName, Vector3 parkPos, string unitId)
        {
            ResolveWorldReferences();
            VehicleTierConfig tier = GetTierConfig(tierIndex);

            GameObject prefabToUse = (tier != null && tier.vehiclePrefab != null)
                ? tier.vehiclePrefab
                : defaultCourierPrefab;

            if (prefabToUse == null) return null;

            GameObject unitObj = Instantiate(prefabToUse, parkPos, Quaternion.identity, couriersParent);
            unitObj.name = objectName;
            CourierController ctrl = unitObj.GetComponent<CourierController>();
            if (ctrl != null)
            {
                ctrl.BindVehicleUnit(unitId);
                ctrl.SetDepotParkPosition(parkPos);
                ctrl.SetMoveSpeed(CurrentCourierSpeed * GetTierSpeedMultiplier(tierIndex));
                ctrl.SetDriverAssigned(false, 1f, GetTierRewardMultiplier(tierIndex));
            }
            return ctrl;
        }

        private float GetTierSpeedMultiplier(int tierIndex)
        {
            var tier = GetTierConfig(tierIndex);
            return tier != null ? Mathf.Max(0.5f, tier.speedMultiplier) : 1f;
        }

        private float GetTierRewardMultiplier(int tierIndex)
        {
            var tier = GetTierConfig(tierIndex);
            return tier != null ? Mathf.Max(0.5f, tier.rewardMultiplier) : 1f;
        }

        public float GetAverageActiveVehicleRewardMultiplier()
        {
            if (_ownedVehicles.Count == 0) return 1f;

            float sum = 0f;
            int activeCount = 0;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                var v = _ownedVehicles[i];
                if (v.assignedDriverId < 0 || !IsVehicleOperational(v)) continue;

                float tierMult = GetTierRewardMultiplier(v.tierIndex);
                HiredDriverUnit drv = GetDriverById(v.assignedDriverId);
                float drvMult = drv != null ? drv.rewardBonus : 1f;
                sum += tierMult * drvMult;
                activeCount++;
            }

            return activeCount > 0 ? (sum / activeCount) : CurrentVehicleRewardMultiplier;
        }

        public float GetAverageActiveEffectiveSpeedMultiplier()
        {
            if (_ownedVehicles.Count == 0) return 1f;
            float sum = 0f;
            int activeCount = 0;
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                var v = _ownedVehicles[i];
                if (v.assignedDriverId < 0 || !IsVehicleOperational(v)) continue;
                float tierSpd = GetTierSpeedMultiplier(v.tierIndex);
                HiredDriverUnit drv = GetDriverById(v.assignedDriverId);
                float drvSpd = drv != null ? drv.EffectiveSpeedBonus : 1f;
                sum += tierSpd * drvSpd;
                activeCount++;
            }
            return activeCount > 0 ? (sum / activeCount) : 1f;
        }

        public void RefreshCandidatePool(bool notify = true)
        {
            _availableCandidates.Clear();
            _poolRefreshTimer = DRIVER_POOL_REFRESH_SECONDS;

            int candidateCount = UnityEngine.Random.Range(6, 9);
            int companyLvl = GetCompanyLevel();

            for (int i = 0; i < candidateCount; i++)
            {
                int tierReq = companyLvl >= 20 ? 20 : (companyLvl >= 10 ? 10 : 1);
                _availableCandidates.Add(CreateDriverCandidateForTier(tierReq, companyLvl));
            }

            // Bir ust seviye bandindan 1 onizleme aday goster (Lv.10 veya Lv.20 hedefi)
            if (companyLvl < 10)
                _availableCandidates.Add(CreateDriverCandidateForTier(10, companyLvl));
            else if (companyLvl < 20)
                _availableCandidates.Add(CreateDriverCandidateForTier(20, companyLvl));

            if (notify) OnFleetChanged?.Invoke();
        }

        private HiredDriverUnit CreateDriverCandidateForTier(int tierReq, int companyLvl)
        {
            string fName = FirstNames[UnityEngine.Random.Range(0, FirstNames.Length)];
            string lName = LastNames[UnityEngine.Random.Range(0, LastNames.Length)];
            float spdBonus = 1.0f;
            float rewBonus = 1.0f;
            int spec = (int)DriverSpecialization.None;
            string label;
            double basePrice;

            if (tierReq >= 20)
            {
                int roll = UnityEngine.Random.Range(0, 4);
                switch (roll)
                {
                    case 0: spdBonus = 1.14f; rewBonus = 1.10f; spec = (int)DriverSpecialization.Speedster; label = "[Elit Sv.20+] Usta Hız Uzmanı"; basePrice = 8500; break;
                    case 1: spdBonus = 1.08f; rewBonus = 1.12f; spec = (int)DriverSpecialization.EcoDriver; label = "[Elit Sv.20+] Elit Eko Sürücü"; basePrice = 9200; break;
                    case 2: spdBonus = 1.09f; rewBonus = 1.14f; spec = (int)DriverSpecialization.CarefulHandler; label = "[Elit Sv.20+] VIP Titiz Taşıyıcı"; basePrice = 9800; break;
                    default: spdBonus = 1.11f; rewBonus = 1.15f; spec = (int)DriverSpecialization.ExpressSpecialist; label = "[Elit Sv.20+] Efsane Ekspres"; basePrice = 11000; break;
                }
            }
            else if (tierReq >= 10)
            {
                int roll = UnityEngine.Random.Range(0, 4);
                switch (roll)
                {
                    case 0: spdBonus = 1.08f; rewBonus = 1.04f; spec = (int)DriverSpecialization.Speedster; label = "[Sv.10+] Hız Uzmanı"; basePrice = 3400; break;
                    case 1: spdBonus = 1.04f; rewBonus = 1.05f; spec = (int)DriverSpecialization.EcoDriver; label = "[Sv.10+] Eko Sürücü (-%25 Yakıt)"; basePrice = 3800; break;
                    case 2: spdBonus = 1.05f; rewBonus = 1.06f; spec = (int)DriverSpecialization.CarefulHandler; label = "[Sv.10+] Titiz Taşıyıcı (-%60 Hasar)"; basePrice = 4200; break;
                    default: spdBonus = 1.06f; rewBonus = 1.07f; spec = (int)DriverSpecialization.ExpressSpecialist; label = "[Sv.10+] Acil Uzmanı (+%20 Acil)"; basePrice = 4600; break;
                }
            }
            else
            {
                int roll = UnityEngine.Random.Range(0, 4);
                switch (roll)
                {
                    case 0: spdBonus = 1.03f; rewBonus = 1.00f; label = "[Sv.1-9] Hızlı Kurye (+%3 Hız)"; basePrice = 950; break;
                    case 1: spdBonus = 1.00f; rewBonus = 1.03f; label = "[Sv.1-9] Kazanç Odaklı (+%3 Gelir)"; basePrice = 1100; break;
                    case 2: spdBonus = 1.04f; rewBonus = 1.02f; label = "[Sv.1-9] Dengeli (+%4 Hız, +%2 Gelir)"; basePrice = 1450; break;
                    default: spdBonus = 1.02f; rewBonus = 1.05f; label = "[Sv.1-9] Tecrübeli (+%2 Hız, +%5 Gelir)"; basePrice = 1800; break;
                }
            }

            double scaledCost = Math.Round(basePrice * (1.0 + Math.Max(0, companyLvl - 1) * 0.12) / 50.0) * 50.0;
            return new HiredDriverUnit
            {
                driverId = _nextDriverIdCounter++,
                driverName = $"{fName} {lName}",
                specialtyLabel = label,
                speedBonus = spdBonus,
                rewardBonus = rewBonus,
                hireCost = scaledCost,
                assignedVehicleSlot = -1,
                staffLevel = tierReq >= 20 ? 3 : (tierReq >= 10 ? 2 : 1),
                specialization = spec,
                requiredPlayerLevel = tierReq,
                assignedCarWashBayId = -1
            };
        }

        public bool TryInstantRefreshCandidatesWithGems(int gemCost = INSTANT_REFRESH_GEM_COST)
        {
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendGems(gemCost))
                return false;

            RefreshCandidatePool(true);
            AudioManager.Instance?.PlayUpgrade();
            return true;
        }

        public int GetCompanyLevel()
        {
            return PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
        }

        public float GetCompanyLevelProgress()
        {
            return PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.NormalizedXpProgress : 0f;
        }

        public List<SavedVehicleRecord> ExportVehicleRecords()
        {
            var list = new List<SavedVehicleRecord>(_ownedVehicles.Count);
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                var v = _ownedVehicles[i];
                list.Add(new SavedVehicleRecord
                {
                    unitId = v.unitId,
                    tierIndex = v.tierIndex,
                    displayName = v.displayName,
                    assignedDriverId = v.assignedDriverId,
                    dirtiness = v.dirtiness,
                    wearLevel = v.wearLevel,
                    wearInitialized = true,
                    fuelLevel = v.fuelLevel,
                    fuelInitialized = true,
                    insuranceTier = v.insuranceTier,
                    deliveriesCompleted = v.deliveriesCompleted,
                    isInCarWash = v.isInCarWash,
                    isInMaintenance = v.isInMaintenance,
                    isOutOfService = v.isOutOfService
                });
            }
            return list;
        }

        public List<HiredDriverUnit> ExportDriverRecords()
        {
            var list = new List<HiredDriverUnit>(_hiredDrivers.Count);
            for (int i = 0; i < _hiredDrivers.Count; i++)
            {
                var d = _hiredDrivers[i];
                list.Add(new HiredDriverUnit
                {
                    driverId = d.driverId,
                    driverName = d.driverName,
                    specialtyLabel = d.specialtyLabel,
                    speedBonus = d.speedBonus,
                    rewardBonus = d.rewardBonus,
                    hireCost = d.hireCost,
                    assignedVehicleSlot = d.assignedVehicleSlot,
                    staffLevel = Mathf.Max(1, d.staffLevel),
                    driverXp = Mathf.Max(0, d.driverXp),
                    deliveriesCompleted = Mathf.Max(0, d.deliveriesCompleted),
                    onTimeDeliveries = Mathf.Max(0, d.onTimeDeliveries),
                    specialization = d.specialization,
                    isOnLeave = d.isOnLeave,
                    assignedCarWashBayId = d.assignedCarWashBayId
                });
            }
            return list;
        }

        public void LoadFullState(
            int savedGalleryLevel,
            int savedFleetLevel,
            int savedSpeedLevel,
            int savedNextDriverId,
            List<SavedVehicleRecord> savedVehicles,
            List<HiredDriverUnit> savedDrivers)
        {
            _hasLoadedFromSave = true;

            int maxGallery = vehicleTiers != null && vehicleTiers.Count > 0 ? vehicleTiers.Count : 5;
            GalleryLevel = Mathf.Clamp(savedGalleryLevel, 1, maxGallery);
            FleetLevel = Mathf.Max(1, savedFleetLevel);
            VehicleSpeedLevel = Mathf.Clamp(savedSpeedLevel, 1, MaxSpeedLevel);
            _nextDriverIdCounter = Mathf.Max(100, savedNextDriverId);

            ClearSpawnedVehicles();

            _hiredDrivers.Clear();
            if (savedDrivers != null && savedDrivers.Count > 0)
            {
                for (int i = 0; i < savedDrivers.Count; i++)
                {
                    var d = savedDrivers[i];
                    if (d == null) continue;
                    _hiredDrivers.Add(new HiredDriverUnit
                    {
                        driverId = d.driverId,
                        driverName = string.IsNullOrEmpty(d.driverName) ? $"Personel #{d.driverId}" : d.driverName,
                        specialtyLabel = string.IsNullOrEmpty(d.specialtyLabel) ? "Kurye" : d.specialtyLabel,
                        speedBonus = Mathf.Clamp(d.speedBonus, 0.8f, 3f),
                        rewardBonus = Mathf.Clamp(d.rewardBonus, 0.8f, 3f),
                        hireCost = Math.Max(0, d.hireCost),
                        assignedVehicleSlot = -1,
                        staffLevel = Mathf.Max(1, d.staffLevel),
                        driverXp = Mathf.Max(0, d.driverXp),
                        deliveriesCompleted = Mathf.Max(0, d.deliveriesCompleted),
                        onTimeDeliveries = Mathf.Max(0, d.onTimeDeliveries),
                        specialization = d.specialization,
                        isOnLeave = d.isOnLeave,
                        assignedCarWashBayId = d.assignedCarWashBayId
                    });
                    if (d.driverId >= _nextDriverIdCounter) _nextDriverIdCounter = d.driverId + 1;
                }
            }
            EnsureInitialDriversAndPool();

            _ownedVehicles.Clear();
            CourierController sceneStarter = FindExistingStarterCourier();

            if (savedVehicles != null && savedVehicles.Count > 0)
            {
                for (int i = 0; i < savedVehicles.Count; i++)
                {
                    var rec = savedVehicles[i];
                    if (rec == null) continue;

                    int safeTier = (vehicleTiers != null && vehicleTiers.Count > 0)
                        ? Mathf.Clamp(rec.tierIndex, 0, vehicleTiers.Count - 1)
                        : 0;
                    string safeUnitId = string.IsNullOrEmpty(rec.unitId) ? $"VEH_{i + 1:00}" : rec.unitId;

                    Vector3 parkPos = GetDepotParkPosition(i);
                    CourierController ctrl;
                    if (i == 0 && safeTier == 0 && sceneStarter != null)
                    {
                        ctrl = sceneStarter;
                        sceneStarter = null;
                        ctrl.BindVehicleUnit(safeUnitId);
                        ctrl.SetDepotParkPosition(parkPos);
                        ctrl.SetMoveSpeed(CurrentCourierSpeed * GetTierSpeedMultiplier(safeTier));
                    }
                    else
                    {
                        string tierName = GetTierConfig(safeTier) != null ? GetTierConfig(safeTier).tierName : "Arac";
                        ctrl = SpawnVehicleObject(safeTier, i, $"Fleet_Vehicle_{i + 1:00}_{tierName}", parkPos, safeUnitId);
                    }

                    if (ctrl == null) continue;

                    var unit = new OwnedVehicleUnit
                    {
                        unitId = safeUnitId,
                        tierIndex = safeTier,
                        displayName = string.IsNullOrEmpty(rec.displayName) ? $"Arac #{i + 1}" : rec.displayName,
                        assignedDriverId = -1,
                        dirtiness = Mathf.Clamp(rec.dirtiness, 0f, 100f),
                        wearLevel = rec.wearInitialized ? Mathf.Clamp(rec.wearLevel, 0f, 100f) : 0f,
                        wearInitialized = true,
                        fuelLevel = rec.fuelInitialized ? Mathf.Clamp(rec.fuelLevel, 0f, 100f) : 100f,
                        fuelInitialized = true,
                        insuranceTier = Mathf.Clamp(rec.insuranceTier, 0, 3),
                        deliveriesCompleted = Mathf.Max(0, rec.deliveriesCompleted),
                        isInCarWash = false,
                        isInMaintenance = rec.isInMaintenance,
                        isOutOfService = rec.isOutOfService,
                        worldController = ctrl
                    };
                    ctrl.SetOutOfService(unit.isOutOfService || unit.isInMaintenance);
                    ctrl.SetOutOfFuel(IsVehicleOutOfFuel(unit));
                    _ownedVehicles.Add(unit);
                    ApplyVehicleDirtinessPerformance(unit);
                    RepairShopManager.ApplyVehicleWearPerformance(unit);
                }

                if (sceneStarter != null)
                {
                    Destroy(sceneStarter.gameObject);
                }

                for (int i = 0; i < savedVehicles.Count && i < _ownedVehicles.Count; i++)
                {
                    int drvId = savedVehicles[i].assignedDriverId;
                    if (drvId >= 0)
                    {
                        HiredDriverUnit drv = GetDriverById(drvId);
                        if (drv != null && !drv.IsAssignedToVehicle && !drv.isOnLeave)
                        {
                            _ownedVehicles[i].assignedDriverId = drvId;
                            drv.assignedVehicleSlot = i;
                            float tierReward = GetTierRewardMultiplier(_ownedVehicles[i].tierIndex);
                            if (_ownedVehicles[i].worldController != null)
                            {
                                _ownedVehicles[i].worldController.BindDriver(drvId);
                                _ownedVehicles[i].worldController.SetOutOfService(_ownedVehicles[i].isOutOfService || _ownedVehicles[i].isInMaintenance);
                                _ownedVehicles[i].worldController.SetOutOfFuel(IsVehicleOutOfFuel(_ownedVehicles[i]));
                                _ownedVehicles[i].worldController.SetDriverAssigned(true, drv.EffectiveSpeedBonus, drv.EffectiveRewardBonus * tierReward);
                            }
                        }
                    }
                }
            }

            if (_ownedVehicles.Count == 0)
            {
                EnsureDefaultStarterVehicleAndDriver();
            }

            ValidateFleetConsistency();
            RefreshAllCourierSpeeds();
            RefreshVisualRoadCap();
            OnFleetChanged?.Invoke();
        }

        public void LoadState(int savedCourierCount, int savedSpeedLevel, int savedTierIndex = 0)
        {
            int maxGallery = vehicleTiers != null && vehicleTiers.Count > 0 ? vehicleTiers.Count : 5;
            GalleryLevel = Mathf.Clamp(Mathf.Max(GalleryLevel, savedTierIndex + 1), 1, maxGallery);
            FleetLevel = Mathf.Max(FleetLevel, Mathf.CeilToInt(Mathf.Max(1, savedCourierCount) / 2f));
            VehicleSpeedLevel = Mathf.Clamp(savedSpeedLevel, 1, MaxSpeedLevel);
            EnsureDefaultStarterVehicleAndDriver();
            ValidateFleetConsistency();
            RefreshAllCourierSpeeds();
            RefreshVisualRoadCap();
            OnFleetChanged?.Invoke();
        }

        private void ClearSpawnedVehicles()
        {
            for (int i = _ownedVehicles.Count - 1; i >= 0; i--)
            {
                var ctrl = _ownedVehicles[i].worldController;
                if (ctrl != null && ctrl.gameObject.name != "Active_Courier_01")
                {
                    Destroy(ctrl.gameObject);
                }
            }
            _ownedVehicles.Clear();
        }

        public bool IsGalleryAccessible(out int requiredLevel, out int remainingLevels)
        {
            if (UnlockManager.Instance != null)
            {
                return UnlockManager.Instance.IsFeatureUnlocked("feat_vehicle_gallery", out requiredLevel, out remainingLevels);
            }
            requiredLevel = GalleryUnlockPlayerLevel;
            int curLvl = GetCompanyLevel();
            remainingLevels = Mathf.Max(0, requiredLevel - curLvl);
            return curLvl >= requiredLevel;
        }

        public int GetRequiredPlayerLevelForTier(int tierIndex)
        {
            var cfg = GetTierConfig(tierIndex);
            if (cfg != null && tierIndex >= 7)
                return Mathf.Max(1, cfg.requiredCompanyLevel);

            int[] table = PlayerLevelSystem.Instance != null &&
                          PlayerLevelSystem.Instance.Config != null &&
                          PlayerLevelSystem.Instance.Config.galleryTierRequiredLevels != null &&
                          PlayerLevelSystem.Instance.Config.galleryTierRequiredLevels.Length >= 7
                ? PlayerLevelSystem.Instance.Config.galleryTierRequiredLevels
                : new int[] { 1, 2, 4, 11, 16, 7, 25 };

            int idx = Mathf.Clamp(tierIndex, 0, table.Length - 1);
            int cfgReq = cfg != null ? Mathf.Max(1, cfg.requiredCompanyLevel) : 1;
            int minReq = Mathf.Max(table[idx], cfgReq);
            return tierIndex == 0 ? minReq : Mathf.Max(GalleryUnlockPlayerLevel, minReq);
        }

        public int GetRequiredGalleryLevelForTier(int tierIndex)
        {
            if (tierIndex >= 7) return 1; // Elmas araclar oyuncu seviyesine gore acilir (5/10/15/20)
            switch (tierIndex)
            {
                case 0: return 1;
                case 1: return 2;
                case 2: return 3;
                case 5: return 3; // Hafif Ticari Arac: Galeri Lv.3 (Oyuncu Lv.7)
                case 3: return 4;
                case 4: return 5;
                case 6: return 6; // Hava Kargo: Galeri Lv.6 (Oyuncu Lv.25)
                default: return Mathf.Max(1, tierIndex + 1);
            }
        }

        public int GetRequiredCompanyLevelForGalleryUpgrade()
        {
            if (GalleryLevel == 1) return GetRequiredPlayerLevelForTier(1);
            if (GalleryLevel == 2) return GetRequiredPlayerLevelForTier(2);
            if (GalleryLevel == 3) return GetRequiredPlayerLevelForTier(3);
            if (GalleryLevel == 4) return GetRequiredPlayerLevelForTier(4);
            if (GalleryLevel == 5) return GetRequiredPlayerLevelForTier(6);
            return GetRequiredPlayerLevelForTier(GalleryLevel);
        }

        public double GetGalleryUpgradeCost() => Math.Round(2200 * Math.Pow(2.15, GalleryLevel - 1));

        public bool CanUpgradeGallery(out string reason)
        {
            if (!IsGalleryAccessible(out int galReq, out _))
            {
                reason = $"Sv.{galReq} Gerekli";
                return false;
            }

            int maxGallery = 6; // 6 galeri seviyesi tum 7 tasimacilik turunu acar
            if (GalleryLevel >= maxGallery)
            {
                reason = "GALERİ MAX";
                return false;
            }

            int reqCompLvl = GetRequiredCompanyLevelForGalleryUpgrade();
            if (GetCompanyLevel() < reqCompLvl)
            {
                reason = $"Sv.{reqCompLvl} Gerekli";
                return false;
            }

            double cost = GetGalleryUpgradeCost();
            reason = $"GALERİ YÜKSELT (₺{cost:N0})";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(cost);
        }

        public bool TryUpgradeGallery()
        {
            if (!CanUpgradeGallery(out _)) return false;
            double cost = GetGalleryUpgradeCost();
            if (!EconomyManager.Instance.SpendMoney(cost)) return false;

            GalleryLevel++;
            RetentionAndEventsManager.Instance?.NotifyVehicleUpgraded();
            OnFleetChanged?.Invoke();
            return true;
        }

        public double GetFleetUpgradeCost() => Math.Round(2600 * Math.Pow(2.05, FleetLevel - 1));

        public bool CanUpgradeFleet(out string reason)
        {
            int whCap = WarehouseManager.Instance != null ? WarehouseManager.Instance.MaxCourierCapacity : 2;
            if (FleetLevel * 2 >= whCap)
            {
                reason = "Önce Depo Yükselt";
                return false;
            }

            double cost = GetFleetUpgradeCost();
            reason = $"FİLO YÜKSELT (₺{cost:N0})";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(cost);
        }

        public bool TryUpgradeFleet()
        {
            if (!CanUpgradeFleet(out _)) return false;
            double cost = GetFleetUpgradeCost();
            if (!EconomyManager.Instance.SpendMoney(cost)) return false;

            FleetLevel++;
            RetentionAndEventsManager.Instance?.NotifyVehicleUpgraded();
            OnFleetChanged?.Invoke();
            return true;
        }

        public bool IsTierUnlocked(int index)
        {
            if (!IsGalleryAccessible(out _, out _)) return false;
            return GalleryLevel >= GetRequiredGalleryLevelForTier(index) &&
                   GetCompanyLevel() >= GetRequiredPlayerLevelForTier(index);
        }

        public bool CanUnlockOrSelectTier(int index, out string statusReason)
        {
            statusReason = "";
            if (vehicleTiers == null || index < 0 || index >= vehicleTiers.Count) return false;

            if (!IsGalleryAccessible(out int galReq, out _))
            {
                statusReason = $"Galeri Sv.{galReq} Gerekli";
                return false;
            }

            VehicleTierConfig tier = vehicleTiers[index];
            int tierReqLvl = GetRequiredPlayerLevelForTier(index);
            if (GetCompanyLevel() < tierReqLvl)
            {
                statusReason = $"Oyuncu Sv.{tierReqLvl} Gerekli";
                return false;
            }

            int reqGalLvl = GetRequiredGalleryLevelForTier(index);
            if (GalleryLevel < reqGalLvl)
            {
                statusReason = $"Galeri Lv.{reqGalLvl} Gerekli";
                return false;
            }

            if (_ownedVehicles.Count >= MaxVehicleSlots)
            {
                statusReason = $"Filo Dolu ({_ownedVehicles.Count}/{MaxVehicleSlots})";
                return false;
            }

            if (tier.gemCost > 0)
            {
                statusReason = $"ELMASLA AL: {tier.gemCost} 💎";
                return EconomyManager.Instance != null && EconomyManager.Instance.CanAffordGems(tier.gemCost);
            }

            double price = tier.unlockCost > 0 ? tier.unlockCost : 1200;
            statusReason = $"ARAÇ AL: ₺{price:N0}";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(price);
        }

        public bool TrySelectOrUnlockTier(int index)
        {
            if (!CanUnlockOrSelectTier(index, out _)) return false;

            VehicleTierConfig tier = vehicleTiers[index];
            bool isGemPurchase = tier.gemCost > 0;
            double price = tier.unlockCost > 0 ? tier.unlockCost : 1200;

            int newSlotIndex = _ownedVehicles.Count;
            string newUnitId = $"VEH_{newSlotIndex + 1:00}";
            Vector3 parkPos = GetDepotParkPosition(newSlotIndex);
            CourierController ctrl = SpawnVehicleObject(index, newSlotIndex, $"Fleet_Vehicle_{newSlotIndex + 1:00}_{tier.tierName}", parkPos, newUnitId);
            if (ctrl == null)
            {
                Debug.LogError($"[FleetManager] Arac prefab olusturulamadi: tier {index}");
                return false;
            }

            bool paid = isGemPurchase
                ? EconomyManager.Instance.SpendGems(tier.gemCost)
                : EconomyManager.Instance.SpendMoney(price);
            if (!paid)
            {
                Destroy(ctrl.gameObject);
                return false;
            }

            var newUnit = new OwnedVehicleUnit
            {
                unitId = newUnitId,
                tierIndex = index,
                displayName = $"{tier.tierName} #{newSlotIndex + 1}",
                assignedDriverId = -1,
                dirtiness = 0f,
                fuelLevel = 100f,
                fuelInitialized = true,
                insuranceTier = 0,
                isInCarWash = false,
                isInMaintenance = false,
                isOutOfService = false,
                worldController = ctrl
            };
            _ownedVehicles.Add(newUnit);

            // Arac satin alindiginda hicbir sofor otomatik atanmaz; arac garajda "Musait" olarak bekler.
            RefreshVisualRoadCap();
            OnFleetChanged?.Invoke();
            return true;
        }

        private Vector3 GetDepotParkPosition(int slotIndex)
        {
            Vector3 basePos = depotSpawnPoint != null ? depotSpawnPoint.position : new Vector3(0f, 0.1f, -3.5f);
            int col = slotIndex % 5;
            int row = slotIndex / 5;
            float laneOffsetX = (col * 1.35f) - 2.7f;
            float laneOffsetZ = -row * 1.65f;
            return new Vector3(basePos.x + laneOffsetX, basePos.y, basePos.z + laneOffsetZ);
        }

        public bool CanHireDriver(double hireCost, out string reason)
        {
            if (!HasFreeDriverSlot)
            {
                reason = $"Kapasite Dolu ({_hiredDrivers.Count}/{MaxDriverSlots})";
                return false;
            }

            if (EconomyManager.Instance == null || !EconomyManager.Instance.CanAfford(hireCost))
            {
                reason = $"₺{hireCost:N0}";
                return false;
            }

            reason = $"İŞE AL\n₺{hireCost:N0}";
            return true;
        }

        public bool TryHireCandidateById(int driverId)
        {
            if (!HasFreeDriverSlot) return false;

            int idx = _availableCandidates.FindIndex(c => c.driverId == driverId);
            if (idx < 0) return false;

            HiredDriverUnit candidate = _availableCandidates[idx];
            if (GetCompanyLevel() < candidate.requiredPlayerLevel)
                return false;
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(candidate.hireCost))
                return false;

            _availableCandidates.RemoveAt(idx);
            candidate.assignedVehicleSlot = -1;
            candidate.assignedCarWashBayId = -1;
            candidate.isOnLeave = false;
            candidate.staffLevel = 1;
            _hiredDrivers.Add(candidate);

            // Ise alinan sofor otomatik araca atanmaz; "Bosta" olarak Soforler ekranindan atanir.
            OnFleetChanged?.Invoke();
            return true;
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
