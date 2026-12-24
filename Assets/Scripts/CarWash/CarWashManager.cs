using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Vehicles;

namespace CourierEmpire.CarWash
{
    public class CarWashManager : MonoBehaviour
    {
        public static CarWashManager Instance { get; private set; }

        [Header("Merkezi Oto Yikama Yapilandirmasi")]
        [SerializeField] private CarWashConfig config = null;

        private readonly List<CarWashBayData> _bays = new List<CarWashBayData>(5);
        private readonly List<string> _washQueue = new List<string>(16);
        private readonly List<CarWashWorkerUnit> _workers = new List<CarWashWorkerUnit>(8);

        private int _extraWorkerCapacityUpgrades;
        private int _nextWorkerIdCounter = 500;

        private static readonly string[] WorkerFirstNames =
        {
            "Mehmet", "Hasan", "Ali", "Yusuf", "Kemal", "Hakan", "Serkan", "Okan", "Murat", "Tarik", "Fatih", "Cemil"
        };
        private static readonly string[] WorkerLastNames =
        {
            "Kaya", "Demir", "Sahin", "Yilmaz", "Ozturk", "Koc", "Aydin", "Celik", "Polat", "Karaca"
        };

        public CarWashConfig Config
        {
            get
            {
                if (config == null) config = CarWashConfig.CreateRuntimeFallback();
                return config;
            }
        }

        public int BuildingLevel { get; private set; } = 1;
        public bool AutoWashEnabled { get; private set; } = true;
        public float AutoWashThreshold { get; private set; } = 75f;
        public WashQueuePriority QueuePriorityMode { get; private set; } = WashQueuePriority.Fifo;

        public IReadOnlyList<CarWashBayData> Bays => _bays;
        public IReadOnlyList<string> WashQueue => _washQueue;
        public IReadOnlyList<CarWashWorkerUnit> Workers => _workers;

        public int TotalBayCount => _bays.Count;
        public int MaxBayCapacity => Config.GetBayCapacityForBuildingLevel(BuildingLevel);

        public int TotalWorkerCount => _workers.Count;
        public int MaxWorkerCapacity => Config.baseWorkerCapacity + Mathf.Max(0, BuildingLevel - 1) * Config.extraWorkerCapacityPerBuildingLevel + _extraWorkerCapacityUpgrades;
        public int ExtraWorkerCapacityUpgrades => _extraWorkerCapacityUpgrades;

        public int WorkingWorkerCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _workers.Count; i++)
                {
                    if (_workers[i] != null && _workers[i].IsWorking) count++;
                }
                return count;
            }
        }

        public int IdleWorkerCount => Mathf.Max(0, TotalWorkerCount - WorkingWorkerCount);

        public float TeamSpeedMultiplier => CarWashCalculator.GetTeamWorkerSpeedMultiplier(TotalWorkerCount, WorkingWorkerCount, Config);

        public int RequiredUnlockLevel => UnlockManager.Instance != null
            ? UnlockManager.Instance.GetRequiredLevelForFeature("feat_car_wash", 12)
            : 12;

        public bool IsCarWashUnlocked(out int requiredLevel, out int remainingLevels)
        {
            if (UnlockManager.Instance != null)
            {
                return UnlockManager.Instance.IsFeatureUnlocked("feat_car_wash", out requiredLevel, out remainingLevels);
            }
            requiredLevel = RequiredUnlockLevel;
            int playerLevel = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            remainingLevels = Mathf.Max(0, requiredLevel - playerLevel);
            return playerLevel >= requiredLevel;
        }

        public int ActiveWashingBayCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _bays.Count; i++)
                {
                    if (_bays[i].state == CarWashBayState.Washing) count++;
                }
                return count;
            }
        }

        public int StaffedBayCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _bays.Count; i++)
                {
                    if (_bays[i].assignedStaffId >= 0) count++;
                }
                return count;
            }
        }

        public int TotalWashesCompleted { get; private set; }
        public double TotalWashSupplyExpenses { get; private set; }
        public double TotalStaffSalaryExpenses { get; private set; }
        public double TotalOperatingExpenses => TotalWashSupplyExpenses + TotalStaffSalaryExpenses;

        // 3D gorsel/animasyon ve UI icin saf olaylar (UI/Visual bagimliligi yok)
        public event Action OnCarWashStateChanged;
        public event Action<int, string> OnBayWashStarted;
        public event Action<int, string> OnBayWashCompleted;
        public event Action<string, float> OnVehicleDirtChanged;

        private float _tickAccumulator;
        private float _salaryAccumulator;
        private long _lastProcessedUtcTicks;
        private bool _initialized;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            AutoWashThreshold = Config.defaultAutoWashThreshold;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (!_initialized)
            {
                InitializeDefaultBusiness();
            }
        }

        private void Update()
        {
            if (!_initialized) return;

            _tickAccumulator += Time.deltaTime;
            if (_tickAccumulator >= 1.0f)
            {
                float step = _tickAccumulator;
                _tickAccumulator = 0f;
                ProcessElapsedTime(step, isOfflineSimulation: false);
                ProcessSalaryTick(step);
            }
        }

        public void InitializeDefaultBusiness()
        {
            _initialized = true;
            BuildingLevel = 1;
            AutoWashEnabled = true;
            AutoWashThreshold = Config.defaultAutoWashThreshold;
            QueuePriorityMode = WashQueuePriority.Fifo;
            TotalWashesCompleted = 0;
            TotalWashSupplyExpenses = 0;
            TotalStaffSalaryExpenses = 0;
            _lastProcessedUtcTicks = DateTime.UtcNow.Ticks;

            _washQueue.Clear();
            _bays.Clear();
            _workers.Clear();
            _extraWorkerCapacityUpgrades = 0;
            _nextWorkerIdCounter = 500;

            // Baslangic: Bina Lv.1, 1 Peron, 1 Baslangic Yikama Iscisi (Soforlerden tamamen bagimsiz)
            var firstBay = new CarWashBayData
            {
                bayId = 1,
                level = 1,
                assignedStaffId = -1,
                washingVehicleUnitId = "",
                state = CarWashBayState.Empty
            };
            _bays.Add(firstBay);

            CarWashWorkerUnit starterWorker = CreateDefaultStarterWorker();
            _workers.Add(starterWorker);
            AssignWorkerToBay(starterWorker.workerId, firstBay.bayId, notify: false);

            RefreshBayStates();
            OnCarWashStateChanged?.Invoke();
        }

        private CarWashWorkerUnit CreateDefaultStarterWorker()
        {
            return new CarWashWorkerUnit
            {
                workerId = _nextWorkerIdCounter++,
                workerName = "Mehmet Kaya",
                level = 1,
                assignedBayId = -1,
                baseSpeedBonus = 1.00f,
                salaryPerMinute = Config.baseWorkerSalaryPerMinute,
                hireCost = 0,
                state = WashWorkerState.Idle
            };
        }

        #region Bina ve Peron Gelistirme

        public bool CanUpgradeBuilding(out string reason)
        {
            if (!IsCarWashUnlocked(out int unlockReq, out _))
            {
                reason = $"Sv.{unlockReq} Gerekli";
                return false;
            }

            if (BuildingLevel >= Config.MaxBuildingLevel)
            {
                reason = "BİNA MAX";
                return false;
            }

            CarWashBuildingLevelConfig nextCfg = Config.GetBuildingLevelConfig(BuildingLevel + 1);
            int playerLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (playerLvl < nextCfg.requiredCompanyLevel)
            {
                reason = $"Sv.{nextCfg.requiredCompanyLevel} Gerekli";
                return false;
            }

            reason = $"BİNA Lv.{BuildingLevel + 1} (₺{nextCfg.upgradeCost:N0})";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(nextCfg.upgradeCost);
        }

        public bool TryUpgradeBuilding()
        {
            if (!CanUpgradeBuilding(out _)) return false;

            CarWashBuildingLevelConfig nextCfg = Config.GetBuildingLevelConfig(BuildingLevel + 1);
            if (!EconomyManager.Instance.SpendMoney(nextCfg.upgradeCost)) return false;

            BuildingLevel++;
            SyncBaysToBuildingCapacity();
            RefreshBayStates();
            AudioManager.Instance?.PlayUpgrade();
            OnCarWashStateChanged?.Invoke();
            return true;
        }

        private void SyncBaysToBuildingCapacity()
        {
            int targetCap = MaxBayCapacity;
            while (_bays.Count < targetCap)
            {
                // Yeni peron acilir ancak otomatik personel atanmaz
                _bays.Add(new CarWashBayData
                {
                    bayId = _bays.Count + 1,
                    level = 1,
                    assignedStaffId = -1,
                    washingVehicleUnitId = "",
                    state = CarWashBayState.Empty
                });
            }
        }

        public CarWashBayData GetBay(int bayId)
        {
            for (int i = 0; i < _bays.Count; i++)
            {
                if (_bays[i].bayId == bayId) return _bays[i];
            }
            return null;
        }

        public bool CanUpgradeBay(int bayId, out string reason)
        {
            if (!IsCarWashUnlocked(out int unlockReq, out _))
            {
                reason = $"Sv.{unlockReq}";
                return false;
            }

            CarWashBayData bay = GetBay(bayId);
            if (bay == null)
            {
                reason = "Peron Yok";
                return false;
            }

            if (bay.level >= Config.maxBayLevel)
            {
                reason = "MAX";
                return false;
            }

            double cost = Config.GetBayUpgradeCost(bay.level);
            reason = $"YÜKSELT\n₺{cost:N0}";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(cost);
        }

        public bool TryUpgradeBay(int bayId)
        {
            if (!CanUpgradeBay(bayId, out _)) return false;
            CarWashBayData bay = GetBay(bayId);
            double cost = Config.GetBayUpgradeCost(bay.level);
            if (!EconomyManager.Instance.SpendMoney(cost)) return false;

            bay.level++;
            RecalculateActiveWashDurationPreservingProgress(bay);
            AudioManager.Instance?.PlayUpgrade();
            OnCarWashStateChanged?.Invoke();
            return true;
        }

        #endregion

        #region Yikama Iscisi Yonetimi (Soforlerden Tamamen Bagimsiz)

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

        public bool AssignWorkerToBay(int workerId, int bayId, bool notify = true)
        {
            CarWashBayData targetBay = GetBay(bayId);
            CarWashWorkerUnit worker = GetWorkerById(workerId);
            if (targetBay == null || worker == null) return false;

            if (targetBay.assignedStaffId == workerId && worker.assignedBayId == bayId)
                return false;

            if (worker.assignedBayId >= 0 && worker.assignedBayId != bayId)
            {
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

        public float GetEstimatedWashSecondsForBay(CarWashBayData bay, VehicleTierConfig tier = null)
        {
            if (bay == null) return Config.baseWashDurationSeconds;
            int staffLvl = GetBayStaffLevel(bay);
            float teamMult = TeamSpeedMultiplier * GetBayWorkerSpeedBonus(bay);
            return CarWashCalculator.CalculateWashDurationSeconds(bay.level, staffLvl, Config, tier, teamMult);
        }

        private int GetBayStaffLevel(CarWashBayData bay)
        {
            if (bay == null || bay.assignedStaffId < 0) return 1;
            CarWashWorkerUnit worker = GetWorkerById(bay.assignedStaffId);
            return worker != null ? Mathf.Max(1, worker.level) : 1;
        }

        private float GetBayWorkerSpeedBonus(CarWashBayData bay)
        {
            if (bay == null || bay.assignedStaffId < 0) return 1f;
            CarWashWorkerUnit worker = GetWorkerById(bay.assignedStaffId);
            return worker != null ? Mathf.Max(0.8f, worker.baseSpeedBonus) : 1f;
        }

        private void RecalculateAllActiveBayDurations()
        {
            for (int i = 0; i < _bays.Count; i++)
            {
                if (!string.IsNullOrEmpty(_bays[i].washingVehicleUnitId))
                    RecalculateActiveWashDurationPreservingProgress(_bays[i]);
            }
        }

        private void RecalculateActiveWashDurationPreservingProgress(CarWashBayData bay)
        {
            if (bay == null || string.IsNullOrEmpty(bay.washingVehicleUnitId)) return;

            float progress = bay.totalDurationSeconds > 0.01f
                ? Mathf.Clamp01(1f - (bay.remainingSeconds / bay.totalDurationSeconds))
                : 0f;

            VehicleTierConfig tier = GetTierForUnitId(bay.washingVehicleUnitId);
            float newTotal = GetEstimatedWashSecondsForBay(bay, tier);
            bay.totalDurationSeconds = newTotal;
            bay.remainingSeconds = Mathf.Max(0.5f, newTotal * (1f - progress));
        }

        #endregion

        #region Kirlilik ve Kuyruk Yonetimi

        public void SetAutoWashEnabled(bool enabled)
        {
            if (AutoWashEnabled == enabled) return;
            AutoWashEnabled = enabled;
            // Kapatildiginda devam eden yikamalar DURMAZ; acildiginda kirli araclar kontrol edilir
            if (AutoWashEnabled)
            {
                CheckAllVehiclesForAutoWash();
            }
            OnCarWashStateChanged?.Invoke();
        }

        public void SetAutoWashThreshold(float threshold)
        {
            AutoWashThreshold = Mathf.Clamp(Mathf.Round(threshold), 40f, 95f);
            if (AutoWashEnabled)
            {
                CheckAllVehiclesForAutoWash();
            }
            OnCarWashStateChanged?.Invoke();
        }

        public void SetQueuePriorityMode(WashQueuePriority mode)
        {
            if (QueuePriorityMode == mode) return;
            QueuePriorityMode = mode;
            SortQueueByPriority();
            OnCarWashStateChanged?.Invoke();
        }

        public void AddVehicleDirt(string unitId, float deltaDirt, bool allowAutoEnqueue)
        {
            if (string.IsNullOrEmpty(unitId) || deltaDirt <= 0f || FleetManager.Instance == null) return;

            OwnedVehicleUnit veh = FleetManager.Instance.GetVehicleByUnitId(unitId);
            if (veh == null || veh.isInCarWash) return;

            float tierMult = 1f;
            VehicleTierConfig tierCfg = FleetManager.Instance.GetTierConfig(veh.tierIndex);
            if (tierCfg != null) tierMult = Mathf.Max(0.5f, tierCfg.dirtAccumulationMultiplier);

            float weatherDirtMult = World.LivingWorld.LivingWorldEnvironmentService.Instance != null
                ? World.LivingWorld.LivingWorldEnvironmentService.Instance.CurrentWashDirtMultiplier
                : 1f;
            float prev = veh.dirtiness;
            veh.dirtiness = Mathf.Clamp(veh.dirtiness + deltaDirt * tierMult * weatherDirtMult, 0f, 100f);

            // Cok kirli esigi gecildiyse performans cezasini guncelle
            if (CarWashCalculator.GetDirtinessTier(prev, Config) != CarWashCalculator.GetDirtinessTier(veh.dirtiness, Config))
            {
                FleetManager.Instance.ApplyVehicleDirtinessPerformance(veh);
            }

            OnVehicleDirtChanged?.Invoke(veh.unitId, veh.dirtiness);

            bool isWashBuilt = World.BuildingConstructionManager.Instance == null
                || World.BuildingConstructionManager.Instance.IsConstructed(World.WorldBuildingKind.CarWash);
            if (allowAutoEnqueue && isWashBuilt && AutoWashEnabled && IsCarWashUnlocked(out _, out _) && veh.dirtiness >= AutoWashThreshold)
            {
                TryEnqueueVehicle(veh.unitId, isManual: false);
            }
        }

        public void NotifyVehicleDeliveryCompleted(string unitId)
        {
            AddVehicleDirt(unitId, Config.dirtPerDelivery, allowAutoEnqueue: true);
        }

        public void NotifyVehicleTravelAndTime(string unitId, float metersTraveled, float activeSeconds)
        {
            float dirt = (metersTraveled / 100f) * Config.dirtPer100Meters + (activeSeconds / 60f) * Config.dirtPerActiveMinute;
            // Rota ortasinda araci kesmemek icin allowAutoEnqueue = false (teslimat bitince siraya alinir)
            AddVehicleDirt(unitId, dirt, allowAutoEnqueue: false);
        }

        public void CheckAllVehiclesForAutoWash()
        {
            if (!AutoWashEnabled || FleetManager.Instance == null || !IsCarWashUnlocked(out _, out _)) return;
            var vehicles = FleetManager.Instance.OwnedVehicles;
            for (int i = 0; i < vehicles.Count; i++)
            {
                var v = vehicles[i];
                if (!v.isInCarWash && !v.isOutOfService && v.dirtiness >= AutoWashThreshold)
                {
                    TryEnqueueVehicle(v.unitId, isManual: false);
                }
            }
        }

        public bool IsVehicleInWashOrQueue(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return false;
            if (_washQueue.Contains(unitId)) return true;
            for (int i = 0; i < _bays.Count; i++)
            {
                if (_bays[i].washingVehicleUnitId == unitId) return true;
            }
            return false;
        }

        public bool TryEnqueueVehicle(string unitId, bool isManual = true)
        {
            if (string.IsNullOrEmpty(unitId) || FleetManager.Instance == null) return false;
            if (World.BuildingConstructionManager.Instance != null
                && !World.BuildingConstructionManager.Instance.IsConstructed(World.WorldBuildingKind.CarWash))
                return false;
            if (!IsCarWashUnlocked(out _, out _)) return false;
            if (!isManual && !AutoWashEnabled) return false;

            OwnedVehicleUnit veh = FleetManager.Instance.GetVehicleByUnitId(unitId);
            if (veh == null || veh.isOutOfService) return false;
            if (veh.dirtiness <= 1f && !isManual) return false;
            if (IsVehicleInWashOrQueue(unitId)) return false; // Cift yikama / cift kuyruk engeli

            FleetManager.Instance.SetVehicleInCarWash(unitId, true);
            _washQueue.Add(unitId);
            SortQueueByPriority();

            TryDispatchQueueToAvailableBays();
            RefreshBayStates();
            OnCarWashStateChanged?.Invoke();
            return true;
        }

        public bool TryMoveQueueItemToTop(string unitId)
        {
            int idx = _washQueue.IndexOf(unitId);
            if (idx <= 0) return false;
            _washQueue.RemoveAt(idx);
            _washQueue.Insert(0, unitId);
            OnCarWashStateChanged?.Invoke();
            return true;
        }

        public bool TryRemoveFromQueue(string unitId)
        {
            int idx = _washQueue.IndexOf(unitId);
            if (idx < 0) return false;
            _washQueue.RemoveAt(idx);
            FleetManager.Instance?.SetVehicleInCarWash(unitId, false);
            RefreshBayStates();
            OnCarWashStateChanged?.Invoke();
            return true;
        }

        private void SortQueueByPriority()
        {
            if (QueuePriorityMode == WashQueuePriority.Fifo || _washQueue.Count <= 1 || FleetManager.Instance == null)
                return;

            _washQueue.Sort((aId, bId) =>
            {
                OwnedVehicleUnit a = FleetManager.Instance.GetVehicleByUnitId(aId);
                OwnedVehicleUnit b = FleetManager.Instance.GetVehicleByUnitId(bId);
                if (a == null || b == null) return 0;

                if (QueuePriorityMode == WashQueuePriority.HighestDirtFirst)
                    return b.dirtiness.CompareTo(a.dirtiness);

                return b.tierIndex.CompareTo(a.tierIndex);
            });
        }

        private void TryDispatchQueueToAvailableBays()
        {
            if (_washQueue.Count == 0) return;

            for (int i = 0; i < _bays.Count && _washQueue.Count > 0; i++)
            {
                CarWashBayData bay = _bays[i];
                // Personelsiz perona asla arac gonderilmez
                if (bay.assignedStaffId < 0) continue;
                if (!string.IsNullOrEmpty(bay.washingVehicleUnitId)) continue;

                string nextUnitId = PopNextValidQueuedVehicle();
                if (string.IsNullOrEmpty(nextUnitId)) break;

                StartWashInBay(bay, nextUnitId);
            }
        }

        private string PopNextValidQueuedVehicle()
        {
            while (_washQueue.Count > 0)
            {
                string id = _washQueue[0];
                _washQueue.RemoveAt(0);
                if (FleetManager.Instance == null || FleetManager.Instance.GetVehicleByUnitId(id) != null)
                    return id;
            }
            return null;
        }

        private void StartWashInBay(CarWashBayData bay, string unitId)
        {
            VehicleTierConfig tier = GetTierForUnitId(unitId);
            float duration = GetEstimatedWashSecondsForBay(bay, tier);

            bay.washingVehicleUnitId = unitId;
            bay.totalDurationSeconds = duration;
            bay.remainingSeconds = duration;
            bay.washFeeCharged = false;
            bay.state = CarWashBayState.Washing;

            // Arac basi yikama gideri yalnizca 1 kez kesilir (cift masraf onlenir)
            ChargeWashSupplyFeeOnce(bay);

            OnBayWashStarted?.Invoke(bay.bayId, unitId);
        }

        private void ChargeWashSupplyFeeOnce(CarWashBayData bay)
        {
            if (bay == null || bay.washFeeCharged) return;
            bay.washFeeCharged = true;

            double cost = Config.washCostPerVehicle;
            if (cost <= 0 || EconomyManager.Instance == null) return;

            double paid = EconomyManager.Instance.ChargeOperatingExpense(cost, isSalary: false);
            TotalWashSupplyExpenses += paid;
        }

        private void CompleteWashInBay(CarWashBayData bay, bool isOfflineSimulation)
        {
            string finishedUnitId = bay.washingVehicleUnitId;
            bay.state = CarWashBayState.Completed;
            bay.remainingSeconds = 0f;

            if (!string.IsNullOrEmpty(finishedUnitId) && FleetManager.Instance != null)
            {
                OwnedVehicleUnit veh = FleetManager.Instance.GetVehicleByUnitId(finishedUnitId);
                if (veh != null)
                {
                    veh.dirtiness = 0f;
                    FleetManager.Instance.SetVehicleInCarWash(finishedUnitId, false);
                    FleetManager.Instance.ApplyVehicleDirtinessPerformance(veh);
                    OnVehicleDirtChanged?.Invoke(veh.unitId, 0f);
                }
            }

            TotalWashesCompleted++;
            bay.washingVehicleUnitId = "";
            bay.totalDurationSeconds = 0f;
            bay.washFeeCharged = false;

            OnBayWashCompleted?.Invoke(bay.bayId, finishedUnitId);
            if (!isOfflineSimulation) AudioManager.Instance?.PlayCoin();
        }

        private void RefreshBayStates()
        {
            for (int i = 0; i < _bays.Count; i++)
            {
                CarWashBayData bay = _bays[i];
                bool hasStaff = bay.assignedStaffId >= 0;
                bool hasVehicle = !string.IsNullOrEmpty(bay.washingVehicleUnitId);

                if (hasVehicle)
                {
                    bay.state = hasStaff ? CarWashBayState.Washing : CarWashBayState.WaitingForStaff;
                }
                else if (hasStaff)
                {
                    bay.state = CarWashBayState.WaitingForVehicle;
                }
                else
                {
                    bay.state = _washQueue.Count > 0 ? CarWashBayState.WaitingForStaff : CarWashBayState.Empty;
                }
            }
        }

        #endregion

        #region Zamanlama, Maas ve Offline Simulasyon

        private void ProcessSalaryTick(float dt)
        {
            if (!IsCarWashUnlocked(out _, out _)) return;
            double perMin = GetTotalWorkerSalaryPerMinute();
            if (perMin <= 0 || EconomyManager.Instance == null)
                return;

            _salaryAccumulator += dt;
            float interval = Mathf.Max(10f, Config.salaryTickIntervalSeconds);
            if (_salaryAccumulator < interval) return;

            int ticks = Mathf.FloorToInt(_salaryAccumulator / interval);
            _salaryAccumulator -= ticks * interval;

            double perTickCost = perMin * (interval / 60.0) * ticks;
            double paid = EconomyManager.Instance.ChargeOperatingExpense(Math.Round(perTickCost), isSalary: true);
            TotalStaffSalaryExpenses += paid;
        }

        public void ProcessOfflineTime(double elapsedSeconds)
        {
            if (!_initialized || elapsedSeconds <= 0.5) return;

            long nowTicks = DateTime.UtcNow.Ticks;
            if (_lastProcessedUtcTicks > 0 && nowTicks <= _lastProcessedUtcTicks) return;

            ProcessElapsedTime(elapsedSeconds, isOfflineSimulation: true);
            _lastProcessedUtcTicks = nowTicks;
            OnCarWashStateChanged?.Invoke();
        }

        private void ProcessElapsedTime(double elapsedSeconds, bool isOfflineSimulation)
        {
            if (elapsedSeconds <= 0) return;

            bool anyStateChanged = false;
            // Her peronun kalan zamanini bagimsiz simule et (offline'da birden fazla arac arka arkaya yikanabilir)
            double[] bayBudget = new double[_bays.Count];
            for (int i = 0; i < _bays.Count; i++) bayBudget[i] = elapsedSeconds;

            int guard = 64;
            bool progressed = true;
            while (progressed && guard-- > 0)
            {
                progressed = false;
                TryDispatchQueueToAvailableBays();

                for (int i = 0; i < _bays.Count; i++)
                {
                    CarWashBayData bay = _bays[i];
                    if (bay.assignedStaffId < 0 || string.IsNullOrEmpty(bay.washingVehicleUnitId))
                        continue;

                    if (bayBudget[i] <= 0.001) continue;

                    bay.state = CarWashBayState.Washing;
                    double step = Math.Min(bayBudget[i], bay.remainingSeconds);
                    bay.remainingSeconds = Mathf.Max(0f, bay.remainingSeconds - (float)step);
                    bayBudget[i] -= step;
                    anyStateChanged = true;

                    if (bay.remainingSeconds <= 0.01f)
                    {
                        CompleteWashInBay(bay, isOfflineSimulation);
                        progressed = true;
                    }
                }
            }

            TryDispatchQueueToAvailableBays();
            RefreshBayStates();
            _lastProcessedUtcTicks = DateTime.UtcNow.Ticks;

            if (anyStateChanged)
            {
                OnCarWashStateChanged?.Invoke();
            }
        }

        #endregion

        #region Kayit ve Yukleme

        public CarWashSaveData ExportSaveData()
        {
            var data = new CarWashSaveData
            {
                initialized = _initialized,
                buildingLevel = BuildingLevel,
                autoWashEnabled = AutoWashEnabled,
                autoWashThreshold = AutoWashThreshold,
                queuePriorityMode = (int)QueuePriorityMode,
                totalWashesCompleted = TotalWashesCompleted,
                totalWashSupplyExpenses = TotalWashSupplyExpenses,
                totalStaffSalaryExpenses = TotalStaffSalaryExpenses,
                lastProcessedUtcTicks = DateTime.UtcNow.Ticks,
                extraWorkerCapacityUpgrades = _extraWorkerCapacityUpgrades,
                nextWorkerIdCounter = _nextWorkerIdCounter,
                bays = new List<CarWashBayData>(_bays.Count),
                queuedVehicleUnitIds = new List<string>(_washQueue),
                washWorkers = new List<CarWashWorkerUnit>(_workers.Count)
            };

            for (int i = 0; i < _bays.Count; i++)
            {
                var b = _bays[i];
                data.bays.Add(new CarWashBayData
                {
                    bayId = b.bayId,
                    level = b.level,
                    assignedStaffId = b.assignedStaffId,
                    washingVehicleUnitId = b.washingVehicleUnitId,
                    totalDurationSeconds = b.totalDurationSeconds,
                    remainingSeconds = b.remainingSeconds,
                    washFeeCharged = b.washFeeCharged,
                    state = b.state
                });
            }

            for (int i = 0; i < _workers.Count; i++)
            {
                var w = _workers[i];
                if (w == null) continue;
                data.washWorkers.Add(new CarWashWorkerUnit
                {
                    workerId = w.workerId,
                    workerName = w.workerName,
                    level = Mathf.Max(1, w.level),
                    assignedBayId = w.assignedBayId,
                    baseSpeedBonus = Mathf.Clamp(w.baseSpeedBonus, 0.8f, 2f),
                    salaryPerMinute = Math.Max(0, w.salaryPerMinute),
                    hireCost = Math.Max(0, w.hireCost),
                    state = w.IsWorking ? WashWorkerState.Working : WashWorkerState.Idle
                });
            }

            return data;
        }

        public void LoadSaveData(CarWashSaveData data, List<HiredDriverUnit> migratedLegacyWashDrivers = null)
        {
            if (data == null || !data.initialized || data.bays == null || data.bays.Count == 0)
            {
                InitializeDefaultBusiness();
                return;
            }

            _initialized = true;
            BuildingLevel = Mathf.Clamp(data.buildingLevel, 1, Config.MaxBuildingLevel);
            AutoWashEnabled = data.autoWashEnabled;
            AutoWashThreshold = Mathf.Clamp(data.autoWashThreshold, 40f, 95f);
            QueuePriorityMode = (WashQueuePriority)Mathf.Clamp(data.queuePriorityMode, 0, 2);
            TotalWashesCompleted = Mathf.Max(0, data.totalWashesCompleted);
            TotalWashSupplyExpenses = Math.Max(0, data.totalWashSupplyExpenses);
            TotalStaffSalaryExpenses = Math.Max(0, data.totalStaffSalaryExpenses);
            _lastProcessedUtcTicks = data.lastProcessedUtcTicks;
            _extraWorkerCapacityUpgrades = Mathf.Clamp(data.extraWorkerCapacityUpgrades, 0, Config.maxWorkerCapacityUpgrades);
            _nextWorkerIdCounter = Mathf.Max(500, data.nextWorkerIdCounter);

            _workers.Clear();
            if (data.washWorkers != null && data.washWorkers.Count > 0)
            {
                for (int i = 0; i < data.washWorkers.Count; i++)
                {
                    var w = data.washWorkers[i];
                    if (w == null) continue;
                    _workers.Add(new CarWashWorkerUnit
                    {
                        workerId = w.workerId,
                        workerName = string.IsNullOrEmpty(w.workerName) ? $"İşçi #{w.workerId}" : w.workerName,
                        level = Mathf.Clamp(w.level, 1, Config.maxStaffLevel),
                        assignedBayId = -1,
                        baseSpeedBonus = Mathf.Clamp(w.baseSpeedBonus <= 0 ? 1f : w.baseSpeedBonus, 0.8f, 2f),
                        salaryPerMinute = w.salaryPerMinute > 0 ? w.salaryPerMinute : Config.baseWorkerSalaryPerMinute,
                        hireCost = Math.Max(0, w.hireCost),
                        state = WashWorkerState.Idle
                    });
                    if (w.workerId >= _nextWorkerIdCounter) _nextWorkerIdCounter = w.workerId + 1;
                }
            }
            else if (migratedLegacyWashDrivers != null && migratedLegacyWashDrivers.Count > 0)
            {
                for (int i = 0; i < migratedLegacyWashDrivers.Count; i++)
                {
                    var old = migratedLegacyWashDrivers[i];
                    _workers.Add(new CarWashWorkerUnit
                    {
                        workerId = old.driverId,
                        workerName = string.IsNullOrEmpty(old.driverName) ? "Mehmet Kaya" : old.driverName,
                        level = Mathf.Clamp(old.staffLevel, 1, Config.maxStaffLevel),
                        assignedBayId = -1,
                        baseSpeedBonus = 1.0f,
                        salaryPerMinute = Config.baseWorkerSalaryPerMinute,
                        hireCost = Math.Max(0, old.hireCost),
                        state = WashWorkerState.Idle
                    });
                    if (old.driverId >= _nextWorkerIdCounter) _nextWorkerIdCounter = old.driverId + 1;
                }
            }

            if (_workers.Count == 0)
            {
                _workers.Add(CreateDefaultStarterWorker());
            }

            _bays.Clear();
            var usedWorkers = new HashSet<int>();
            var usedVehicles = new HashSet<string>();

            for (int i = 0; i < data.bays.Count; i++)
            {
                var src = data.bays[i];
                if (src == null) continue;

                int bayId = src.bayId > 0 ? src.bayId : (i + 1);
                int safeWorkerId = src.assignedStaffId;
                if (safeWorkerId >= 0)
                {
                    CarWashWorkerUnit w = GetWorkerById(safeWorkerId);
                    if (w == null || !usedWorkers.Add(safeWorkerId))
                    {
                        safeWorkerId = -1;
                    }
                    else
                    {
                        w.assignedBayId = bayId;
                        w.state = WashWorkerState.Working;
                    }
                }

                string safeUnitId = src.washingVehicleUnitId ?? "";
                if (!string.IsNullOrEmpty(safeUnitId))
                {
                    var veh = FleetManager.Instance != null ? FleetManager.Instance.GetVehicleByUnitId(safeUnitId) : null;
                    if (veh == null || !usedVehicles.Add(safeUnitId))
                    {
                        safeUnitId = "";
                    }
                    else
                    {
                        FleetManager.Instance.SetVehicleInCarWash(safeUnitId, true);
                    }
                }

                _bays.Add(new CarWashBayData
                {
                    bayId = bayId,
                    level = Mathf.Clamp(src.level, 1, Config.maxBayLevel),
                    assignedStaffId = safeWorkerId,
                    washingVehicleUnitId = safeUnitId,
                    totalDurationSeconds = Mathf.Max(0f, src.totalDurationSeconds),
                    remainingSeconds = Mathf.Max(0f, src.remainingSeconds),
                    washFeeCharged = src.washFeeCharged,
                    state = src.state
                });
            }

            SyncBaysToBuildingCapacity();

            _washQueue.Clear();
            if (data.queuedVehicleUnitIds != null)
            {
                for (int i = 0; i < data.queuedVehicleUnitIds.Count; i++)
                {
                    string qId = data.queuedVehicleUnitIds[i];
                    if (string.IsNullOrEmpty(qId) || usedVehicles.Contains(qId)) continue;
                    if (FleetManager.Instance != null && FleetManager.Instance.GetVehicleByUnitId(qId) != null)
                    {
                        usedVehicles.Add(qId);
                        _washQueue.Add(qId);
                        FleetManager.Instance.SetVehicleInCarWash(qId, true);
                    }
                }
            }

            RecalculateAllActiveBayDurations();
            RefreshBayStates();
            OnCarWashStateChanged?.Invoke();
        }

        public void ResetCarWash()
        {
            _initialized = false;
            _washQueue.Clear();
            _bays.Clear();
            _workers.Clear();
            _extraWorkerCapacityUpgrades = 0;
            _nextWorkerIdCounter = 500;
            _salaryAccumulator = 0f;
            _tickAccumulator = 0f;
            TotalWashesCompleted = 0;
            TotalWashSupplyExpenses = 0;
            TotalStaffSalaryExpenses = 0;
            _lastProcessedUtcTicks = 0;
        }

        private VehicleTierConfig GetTierForUnitId(string unitId)
        {
            if (string.IsNullOrEmpty(unitId) || FleetManager.Instance == null) return null;
            OwnedVehicleUnit v = FleetManager.Instance.GetVehicleByUnitId(unitId);
            return v != null ? FleetManager.Instance.GetTierConfig(v.tierIndex) : null;
        }

        #endregion
    }
}
