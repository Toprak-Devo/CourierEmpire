using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Company;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Employees;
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
        VehicleUnavailable = 6
    }

    [Serializable]
    public class OwnedVehicleUnit
    {
        public string unitId;
        public int tierIndex;
        public string displayName;
        public int assignedDriverId = -1;
        public float dirtiness;
        public bool isInCarWash;
        public bool isOutOfService;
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
        public bool isInCarWash;
        public bool isOutOfService;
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
        public int assignedCarWashBayId = -1;

        public bool IsAssignedToVehicle => assignedVehicleSlot >= 0;
        public bool IsAssignedToCarWash => assignedCarWashBayId >= 0;
        public bool IsIdle => assignedVehicleSlot < 0 && assignedCarWashBayId < 0;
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
                return bal != null ? Mathf.Max(1, bal.maxSpeedLevel) : 15;
            }
        }

        public bool IsSpeedMaxLevel => VehicleSpeedLevel >= MaxSpeedLevel;

        public int MaxVehicleSlots => Mathf.Min(
            FleetLevel * 2,
            WarehouseManager.Instance != null ? WarehouseManager.Instance.MaxCourierCapacity : 2);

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

        public bool IsVehicleOperational(OwnedVehicleUnit veh)
        {
            return veh != null && !veh.isOutOfService && !veh.isInCarWash && veh.worldController != null;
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
                veh.worldController.SetOutOfService(outOfService);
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
            EnsureInitialDriversAndPool();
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

        public HiredDriverUnit EnsureDefaultCarWashStaff()
        {
            for (int i = 0; i < _hiredDrivers.Count; i++)
            {
                if (_hiredDrivers[i].assignedCarWashBayId >= 0) return _hiredDrivers[i];
            }

            HiredDriverUnit existing = GetDriverById(2);
            if (existing != null && !existing.IsAssignedToVehicle) return existing;

            int assignedId = existing == null ? 2 : _nextDriverIdCounter++;
            var washStarter = new HiredDriverUnit
            {
                driverId = assignedId,
                driverName = "Mehmet Kaya",
                specialtyLabel = "Oto Yikama Uzmani",
                speedBonus = 1.00f,
                rewardBonus = 1.00f,
                hireCost = 0,
                assignedVehicleSlot = -1,
                staffLevel = 1,
                assignedCarWashBayId = -1
            };
            _hiredDrivers.Add(washStarter);
            return washStarter;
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
            starterCourier.SetDepotParkPosition(parkPos);
            starterCourier.SetMoveSpeed(CurrentCourierSpeed * tierSpeed);
            starterCourier.SetDriverAssigned(true, defaultDriver.speedBonus, defaultDriver.rewardBonus * tierReward);

            var starterUnit = new OwnedVehicleUnit
            {
                unitId = "VEH_01",
                tierIndex = 0,
                displayName = starterName,
                assignedDriverId = defaultDriver.driverId,
                dirtiness = 0f,
                isInCarWash = false,
                worldController = starterCourier
            };
            _ownedVehicles.Add(starterUnit);
            ApplyVehicleDirtinessPerformance(starterUnit);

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

        public void RefreshCandidatePool(bool notify = true)
        {
            _availableCandidates.Clear();
            _poolRefreshTimer = DRIVER_POOL_REFRESH_SECONDS;

            int candidateCount = UnityEngine.Random.Range(6, 10);
            int companyLvl = GetCompanyLevel();

            for (int i = 0; i < candidateCount; i++)
            {
                string fName = FirstNames[UnityEngine.Random.Range(0, FirstNames.Length)];
                string lName = LastNames[UnityEngine.Random.Range(0, LastNames.Length)];

                int traitRoll = UnityEngine.Random.Range(0, 5);
                float spdBonus = 1.0f;
                float rewBonus = 1.0f;
                string label = "+%3 Hiz";
                double basePrice = 950;

                switch (traitRoll)
                {
                    case 0: spdBonus = 1.03f; rewBonus = 1.00f; label = "+%3 Hiz"; basePrice = 950; break;
                    case 1: spdBonus = 1.00f; rewBonus = 1.03f; label = "+%3 Gelir"; basePrice = 1100; break;
                    case 2: spdBonus = 1.04f; rewBonus = 1.02f; label = "+%4 Hiz, +%2 Gelir"; basePrice = 1450; break;
                    case 3: spdBonus = 1.02f; rewBonus = 1.05f; label = "+%2 Hiz, +%5 Gelir"; basePrice = 1800; break;
                    case 4: spdBonus = 1.05f; rewBonus = 1.06f; label = "Deneyimli (+%5 Hiz, +%6 Gelir)"; basePrice = 2400; break;
                }

                double scaledCost = Math.Round(basePrice * (1.0 + (companyLvl - 1) * 0.15) / 50.0) * 50.0;

                _availableCandidates.Add(new HiredDriverUnit
                {
                    driverId = _nextDriverIdCounter++,
                    driverName = $"{fName} {lName}",
                    specialtyLabel = label,
                    speedBonus = spdBonus,
                    rewardBonus = rewBonus,
                    hireCost = scaledCost,
                    assignedVehicleSlot = -1,
                    staffLevel = 1,
                    assignedCarWashBayId = -1
                });
            }

            if (notify) OnFleetChanged?.Invoke();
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
            int deliveries = DeliveryManager.Instance != null ? DeliveryManager.Instance.CompletedDeliveriesCount : 0;
            return 1 + (deliveries / 12);
        }

        public float GetCompanyLevelProgress()
        {
            int deliveries = DeliveryManager.Instance != null ? DeliveryManager.Instance.CompletedDeliveriesCount : 0;
            return (deliveries % 12) / 12f;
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
                    isInCarWash = v.isInCarWash,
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
                        assignedCarWashBayId = -1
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
                        isInCarWash = false,
                        isOutOfService = rec.isOutOfService,
                        worldController = ctrl
                    };
                    ctrl.SetOutOfService(unit.isOutOfService);
                    _ownedVehicles.Add(unit);
                    ApplyVehicleDirtinessPerformance(unit);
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
                        AssignDriverToVehicle(drvId, i, false);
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

        public int GetRequiredCompanyLevelForGalleryUpgrade() => GalleryLevel * 2;
        public double GetGalleryUpgradeCost() => Math.Round(1800 * Math.Pow(2.1, GalleryLevel - 1));

        public bool CanUpgradeGallery(out string reason)
        {
            int maxGallery = vehicleTiers != null && vehicleTiers.Count > 0 ? vehicleTiers.Count : 5;
            if (GalleryLevel >= maxGallery)
            {
                reason = "GALERI MAX";
                return false;
            }

            int reqCompLvl = GetRequiredCompanyLevelForGalleryUpgrade();
            if (GetCompanyLevel() < reqCompLvl)
            {
                reason = $"Ana Sv.{reqCompLvl} Gerekli";
                return false;
            }

            double cost = GetGalleryUpgradeCost();
            reason = $"GALERI YUKSELT (₺{cost:N0})";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(cost);
        }

        public bool TryUpgradeGallery()
        {
            if (!CanUpgradeGallery(out _)) return false;
            double cost = GetGalleryUpgradeCost();
            if (!EconomyManager.Instance.SpendMoney(cost)) return false;

            GalleryLevel++;
            OnFleetChanged?.Invoke();
            return true;
        }

        public double GetFleetUpgradeCost() => Math.Round(2200 * Math.Pow(2.0, FleetLevel - 1));

        public bool CanUpgradeFleet(out string reason)
        {
            int whCap = WarehouseManager.Instance != null ? WarehouseManager.Instance.MaxCourierCapacity : 2;
            if (FleetLevel * 2 >= whCap)
            {
                reason = "Once Depo Yukselt";
                return false;
            }

            double cost = GetFleetUpgradeCost();
            reason = $"FILO YUKSELT (₺{cost:N0})";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(cost);
        }

        public bool TryUpgradeFleet()
        {
            if (!CanUpgradeFleet(out _)) return false;
            double cost = GetFleetUpgradeCost();
            if (!EconomyManager.Instance.SpendMoney(cost)) return false;

            FleetLevel++;
            OnFleetChanged?.Invoke();
            return true;
        }

        public bool IsTierUnlocked(int index) => index < GalleryLevel;

        public bool CanUnlockOrSelectTier(int index, out string statusReason)
        {
            statusReason = "";
            if (vehicleTiers == null || index < 0 || index >= vehicleTiers.Count) return false;

            VehicleTierConfig tier = vehicleTiers[index];
            if (!IsTierUnlocked(index))
            {
                statusReason = $"Galeri Lv.{index + 1} Gerekli";
                return false;
            }

            if (_ownedVehicles.Count >= MaxVehicleSlots)
            {
                statusReason = $"Filo Dolu ({_ownedVehicles.Count}/{MaxVehicleSlots})";
                return false;
            }

            double price = tier.unlockCost > 0 ? tier.unlockCost : 1200;
            statusReason = $"ARAC AL: ₺{price:N0}";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(price);
        }

        public bool TrySelectOrUnlockTier(int index)
        {
            if (!CanUnlockOrSelectTier(index, out _)) return false;

            VehicleTierConfig tier = vehicleTiers[index];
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

            if (!EconomyManager.Instance.SpendMoney(price))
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
                isInCarWash = false,
                worldController = ctrl
            };
            _ownedVehicles.Add(newUnit);

            // Sadece tamamen bosta olan (ne aracta ne oto yikamada) personel varsa otomatik ata
            HiredDriverUnit idleDriver = _hiredDrivers.Find(d => d.IsIdle);
            if (idleDriver != null)
            {
                AssignDriverToVehicle(idleDriver.driverId, newSlotIndex, false);
            }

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

        public bool TryHireCandidateById(int driverId)
        {
            int idx = _availableCandidates.FindIndex(c => c.driverId == driverId);
            if (idx < 0) return false;

            HiredDriverUnit candidate = _availableCandidates[idx];
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(candidate.hireCost))
                return false;

            _availableCandidates.RemoveAt(idx);
            candidate.assignedVehicleSlot = -1;
            candidate.assignedCarWashBayId = -1;
            candidate.staffLevel = 1;
            _hiredDrivers.Add(candidate);

            // Sadece musait ve calisir durumda (arizali/yikamada olmayan, sofor atanmamis) arac varsa otomatik ata
            for (int i = 0; i < _ownedVehicles.Count; i++)
            {
                if (IsVehicleAvailableForAssignment(_ownedVehicles[i]))
                {
                    AssignDriverToVehicle(candidate.driverId, i, false);
                    break;
                }
            }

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
            bool allowReassignFromCarWash = false)
        {
            HiredDriverUnit drv = GetDriverById(driverId);
            if (drv == null)
            {
                result = VehicleAssignmentResult.InvalidDriver;
                userMessage = "Şoför bulunamadı!";
                return false;
            }

            if (vehicleSlot < 0 || vehicleSlot >= _ownedVehicles.Count)
            {
                result = VehicleAssignmentResult.NoAvailableVehicle;
                userMessage = "Yeterli araç yok!";
                return false;
            }

            OwnedVehicleUnit veh = _ownedVehicles[vehicleSlot];
            if (!IsVehicleOperational(veh))
            {
                result = VehicleAssignmentResult.VehicleUnavailable;
                userMessage = "Yeterli araç yok!";
                return false;
            }

            // Ayni arac iki farkli sofore atanamaz
            if (veh.assignedDriverId >= 0 && veh.assignedDriverId != driverId)
            {
                result = VehicleAssignmentResult.VehicleAlreadyOccupied;
                userMessage = "Bu araçta zaten başka bir şoför var!";
                return false;
            }

            // Tekrarlanan / cakisan atamayi engelle
            if (drv.IsAssignedToVehicle && drv.assignedVehicleSlot != vehicleSlot)
            {
                result = VehicleAssignmentResult.DriverAlreadyAssignedToVehicle;
                userMessage = "Şoför zaten başka bir araçta görevli!";
                return false;
            }

            if (drv.IsAssignedToCarWash && !allowReassignFromCarWash)
            {
                result = VehicleAssignmentResult.DriverAssignedToCarWash;
                userMessage = "Personel oto yıkama görevinde!";
                return false;
            }

            if (drv.assignedCarWashBayId >= 0 && CarWashManager.Instance != null)
            {
                CarWashManager.Instance.UnassignStaffFromBay(drv.assignedCarWashBayId, notify: false);
            }

            veh.assignedDriverId = driverId;
            drv.assignedVehicleSlot = vehicleSlot;

            float tierReward = GetTierRewardMultiplier(veh.tierIndex);
            if (veh.worldController != null)
            {
                veh.worldController.SetOutOfService(veh.isOutOfService);
                veh.worldController.SetDriverAssigned(true, drv.speedBonus, drv.rewardBonus * tierReward);
                ApplyVehicleDirtinessPerformance(veh);
            }

            RefreshVisualRoadCap();
            if (notify) OnFleetChanged?.Invoke();

            result = VehicleAssignmentResult.Success;
            userMessage = $"{drv.driverName}, {veh.displayName} aracına atandı.";
            return true;
        }

        public void AssignDriverToVehicle(int driverId, int vehicleSlot, bool notify = true)
        {
            TryAssignDriverToVehicle(driverId, vehicleSlot, out _, out _, notify, allowReassignFromCarWash: true);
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
                    if (drv == null || drv.IsAssignedToCarWash || !seenDrivers.Add(drv.driverId))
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
                            veh.worldController.SetOutOfService(veh.isOutOfService);
                            if (!veh.worldController.HasAssignedDriver)
                            {
                                float tierReward = GetTierRewardMultiplier(veh.tierIndex);
                                veh.worldController.SetDriverAssigned(true, drv.speedBonus, drv.rewardBonus * tierReward);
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
