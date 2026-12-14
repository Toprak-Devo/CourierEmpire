using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CourierEmpire.CarWash;
using CourierEmpire.Company;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Regions;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.Save
{
    [Serializable]
    public class GameSaveData
    {
        public int saveVersion = 5;

        // Ekonomi & Finans
        public double currentMoney = 5000;
        public int currentGems = 35;
        public double totalEarned = 0;
        public double totalSpent = 0;
        public double totalWashExpenses = 0;
        public double totalSalaryExpenses = 0;
        public int incomeLevel = 1;
        public long lastDailyGiftTicks = 0;
        public int nextDailyGiftType = 0;
        public int nextDailyGiftAmount = 750;

        // Teslimat & Depo
        public int completedDeliveries = 0;
        public int warehouseLevel = 1;

        // Filo & Personel
        public int courierCount = 1;
        public int vehicleSpeedLevel = 1;
        public int vehicleTierIndex = 0;
        public int galleryLevel = 1;
        public int fleetLevel = 1;
        public int nextDriverIdCounter = 100;
        public List<SavedVehicleRecord> ownedVehicles = new List<SavedVehicleRecord>();
        public List<HiredDriverUnit> hiredDrivers = new List<HiredDriverUnit>();

        // Bolgeler, Sehirler, Yoneticiler, Gorevler
        public List<string> unlockedRegionIds = new List<string>();
        public List<int> unlockedCityIndices = new List<int>();
        public int activeCityIndex = 0;
        public List<string> hiredManagerIds = new List<string>();
        public int currentQuestIndex = 0;

        // Oto Yikama Isletmesi (v4)
        public CarWashSaveData carWashData = new CarWashSaveData();

        // Level, XP, Bolge Kilidi, Isletme ve Bolge Gorevleri (v5)
        public ProgressionSaveData progressionData = new ProgressionSaveData();

        // Zaman Damgasi
        public long lastSaveUtcTicks = 0;
    }

    public class SaveManager : MonoBehaviour
    {
        public static SaveManager Instance { get; private set; }

        [Header("Otomatik Kayit Ayarlari")]
        [SerializeField] private float autoSaveIntervalSeconds = 15f;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, "courier_empire_save.json");
        private string TempFilePath => Path.Combine(Application.persistentDataPath, "courier_empire_save.tmp");
        private string BackupFilePath => Path.Combine(Application.persistentDataPath, "courier_empire_save.bak");

        public GameSaveData LoadedData { get; private set; }
        public bool HasSavedData { get; private set; }

        private float _autoSaveTimer;
        private bool _isResetting;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // Sahne yeniden yuklenmeden Play'e basilsa bile CarWash ve Progression yoneticileri hazir olsun
            if (CarWashManager.Instance == null && GetComponent<CarWashManager>() == null)
            {
                gameObject.AddComponent<CarWashManager>();
            }
            EnsureProgressionManagers();
        }

        private void EnsureProgressionManagers()
        {
            if (PlayerLevelSystem.Instance == null && FindAnyObjectByType<PlayerLevelSystem>() == null)
                gameObject.AddComponent<PlayerLevelSystem>();
            if (ExperienceManager.Instance == null && FindAnyObjectByType<ExperienceManager>() == null)
                gameObject.AddComponent<ExperienceManager>();
            if (UnlockManager.Instance == null && FindAnyObjectByType<UnlockManager>() == null)
                gameObject.AddComponent<UnlockManager>();
            if (BusinessManager.Instance == null && FindAnyObjectByType<BusinessManager>() == null)
                gameObject.AddComponent<BusinessManager>();
            if (RegionQuestManager.Instance == null && FindAnyObjectByType<RegionQuestManager>() == null)
                gameObject.AddComponent<RegionQuestManager>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            LoadGame();
            OfflineManager.Instance?.CheckOfflineEarningsOnStartup();
        }

        private void Update()
        {
            if (_isResetting) return;

            _autoSaveTimer += Time.deltaTime;
            if (_autoSaveTimer >= autoSaveIntervalSeconds)
            {
                _autoSaveTimer = 0f;
                SaveGame();
            }
        }

        public void SaveGame()
        {
            if (_isResetting) return;
            if (EconomyManager.Instance == null || FleetManager.Instance == null || WarehouseManager.Instance == null)
                return;

            GameSaveData data = new GameSaveData
            {
                saveVersion = 5,
                currentMoney = EconomyManager.Instance.CurrentMoney,
                currentGems = EconomyManager.Instance.CurrentGems,
                totalEarned = EconomyManager.Instance.TotalEarned,
                totalSpent = EconomyManager.Instance.TotalSpent,
                totalWashExpenses = EconomyManager.Instance.TotalWashExpenses,
                totalSalaryExpenses = EconomyManager.Instance.TotalSalaryExpenses,
                incomeLevel = EconomyManager.Instance.IncomeLevel,
                lastDailyGiftTicks = EconomyManager.Instance.LastDailyGiftClaimTicks,
                nextDailyGiftType = EconomyManager.Instance.NextDailyGiftType,
                nextDailyGiftAmount = EconomyManager.Instance.NextDailyGiftAmount,

                completedDeliveries = DeliveryManager.Instance != null ? DeliveryManager.Instance.CompletedDeliveriesCount : 0,
                warehouseLevel = WarehouseManager.Instance.WarehouseLevel,

                courierCount = FleetManager.Instance.ActiveCourierCount,
                vehicleSpeedLevel = FleetManager.Instance.VehicleSpeedLevel,
                vehicleTierIndex = FleetManager.Instance.CurrentVehicleTierIndex,
                galleryLevel = FleetManager.Instance.GalleryLevel,
                fleetLevel = FleetManager.Instance.FleetLevel,
                nextDriverIdCounter = FleetManager.Instance.NextDriverIdCounter,
                ownedVehicles = FleetManager.Instance.ExportVehicleRecords(),
                hiredDrivers = FleetManager.Instance.ExportDriverRecords(),

                unlockedRegionIds = RegionManager.Instance != null ? RegionManager.Instance.GetUnlockedRegionIds() : new List<string>(),
                unlockedCityIndices = CityPrestigeManager.Instance != null ? CityPrestigeManager.Instance.GetUnlockedCityIndices() : new List<int> { 0 },
                activeCityIndex = CityPrestigeManager.Instance != null ? CityPrestigeManager.Instance.ActiveCityIndex : 0,
                hiredManagerIds = OperationsManager.Instance != null ? OperationsManager.Instance.GetHiredManagerIds() : new List<string>(),
                currentQuestIndex = OperationsManager.Instance != null ? OperationsManager.Instance.CurrentQuestIndex : 0,

                carWashData = CarWashManager.Instance != null ? CarWashManager.Instance.ExportSaveData() : new CarWashSaveData(),

                progressionData = new ProgressionSaveData
                {
                    playerLevel = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1,
                    currentXp = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentXp : 0,
                    totalXp = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.TotalXp : 0,
                    unlockedRegionIds = UnlockManager.Instance != null ? UnlockManager.Instance.ExportUnlockedRegionIds() : new List<string>(),
                    businesses = BusinessManager.Instance != null ? BusinessManager.Instance.ExportRecords() : new List<OwnedBusinessRecord>(),
                    claimedRegionQuestIds = RegionQuestManager.Instance != null ? RegionQuestManager.Instance.ExportClaimedIds() : new List<string>()
                },

                lastSaveUtcTicks = DateTime.UtcNow.Ticks
            };

            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(TempFilePath, json);

                if (File.Exists(SaveFilePath))
                {
                    File.Copy(SaveFilePath, BackupFilePath, true);
                    File.Delete(SaveFilePath);
                }

                File.Move(TempFilePath, SaveFilePath);
                LoadedData = data;
                HasSavedData = true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Kayit hatasi: {ex.Message}");
            }
        }

        public void LoadGame()
        {
            GameSaveData data = TryReadFile(SaveFilePath);
            if (data == null && File.Exists(BackupFilePath))
            {
                Debug.LogWarning("[SaveManager] Ana kayit okunamadi, yedek dosyadan yukleniyor.");
                data = TryReadFile(BackupFilePath);
            }

            if (data == null)
            {
                HasSavedData = false;
                LoadedData = new GameSaveData();
                FleetManager.Instance?.EnsureDefaultStarterVehicleAndDriver();
                CarWashManager.Instance?.InitializeDefaultBusiness();
                PlayerLevelSystem.Instance?.ResetProgress();
                UnlockManager.Instance?.ResetUnlocks();
                BusinessManager.Instance?.ResetBusinesses();
                RegionQuestManager.Instance?.ResetQuests();
                ExperienceManager.Instance?.CaptureSnapshots();
                return;
            }

            HasSavedData = true;
            LoadedData = data;

            // Belirlenmis yukleme sirasi: Depo -> Ekonomi -> Bolge/Sehir -> Operasyon -> Teslimat -> Filo -> Oto Yikama
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.LoadState(data.warehouseLevel);

            if (EconomyManager.Instance != null)
            {
                if (data.saveVersion >= 3)
                {
                    EconomyManager.Instance.LoadState(
                        data.currentMoney,
                        data.totalEarned,
                        data.totalSpent,
                        data.incomeLevel,
                        data.currentGems,
                        data.lastDailyGiftTicks,
                        data.nextDailyGiftType,
                        data.nextDailyGiftAmount,
                        data.totalWashExpenses,
                        data.totalSalaryExpenses);
                }
                else
                {
                    EconomyManager.Instance.LoadState(data.currentMoney, data.totalEarned, data.totalSpent, data.incomeLevel);
                }
            }

            if (data.saveVersion >= 3)
            {
                RegionManager.Instance?.LoadUnlockedRegions(data.unlockedRegionIds);
                CityPrestigeManager.Instance?.LoadState(data.unlockedCityIndices, data.activeCityIndex);
                OperationsManager.Instance?.LoadState(data.hiredManagerIds, data.currentQuestIndex);
            }

            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.LoadState(data.completedDeliveries);

            if (FleetManager.Instance != null)
            {
                if (data.saveVersion >= 3 && data.ownedVehicles != null && data.ownedVehicles.Count > 0)
                {
                    FleetManager.Instance.LoadFullState(
                        data.galleryLevel,
                        data.fleetLevel,
                        data.vehicleSpeedLevel,
                        data.nextDriverIdCounter,
                        data.ownedVehicles,
                        data.hiredDrivers);
                }
                else
                {
                    FleetManager.Instance.LoadState(data.courierCount, data.vehicleSpeedLevel, data.vehicleTierIndex);
                }
            }

            if (CarWashManager.Instance != null)
            {
                if (data.saveVersion >= 4 && data.carWashData != null && data.carWashData.initialized)
                    CarWashManager.Instance.LoadSaveData(data.carWashData);
                else
                    CarWashManager.Instance.InitializeDefaultBusiness();
            }

            if (data.saveVersion >= 5 && data.progressionData != null)
            {
                PlayerLevelSystem.Instance?.LoadState(
                    data.progressionData.playerLevel,
                    data.progressionData.currentXp,
                    data.progressionData.totalXp);
                UnlockManager.Instance?.LoadUnlockedRegions(data.progressionData.unlockedRegionIds);
                BusinessManager.Instance?.LoadRecords(data.progressionData.businesses);
                RegionQuestManager.Instance?.LoadClaimedIds(data.progressionData.claimedRegionQuestIds);
            }
            else
            {
                PlayerLevelSystem.Instance?.ResetProgress();
                UnlockManager.Instance?.ResetUnlocks();
                BusinessManager.Instance?.ResetBusinesses();
                RegionQuestManager.Instance?.ResetQuests();
            }

            ExperienceManager.Instance?.CaptureSnapshots();
        }

        private GameSaveData TryReadFile(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<GameSaveData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Kayit okuma hatasi ({path}): {ex.Message}");
                return null;
            }
        }

        public void ResetSaveData()
        {
            _isResetting = true;
            try
            {
                if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath);
                if (File.Exists(BackupFilePath)) File.Delete(BackupFilePath);
                if (File.Exists(TempFilePath)) File.Delete(TempFilePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Kayit silme hatasi: {ex.Message}");
            }

            EconomyManager.Instance?.ResetEconomy();
            RegionManager.Instance?.ResetRegions();
            CityPrestigeManager.Instance?.ResetCities();
            OperationsManager.Instance?.ResetOperations();
            CarWashManager.Instance?.ResetCarWash();
            PlayerLevelSystem.Instance?.ResetProgress();
            UnlockManager.Instance?.ResetUnlocks();
            BusinessManager.Instance?.ResetBusinesses();
            RegionQuestManager.Instance?.ResetQuests();
            HasSavedData = false;
            LoadedData = new GameSaveData();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && !_isResetting) SaveGame();
        }

        private void OnApplicationQuit()
        {
            if (!_isResetting) SaveGame();
        }
    }
}
