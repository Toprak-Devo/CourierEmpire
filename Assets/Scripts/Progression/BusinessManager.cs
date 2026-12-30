using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Save;

namespace CourierEmpire.Progression
{
    /// <summary>
    /// 8 isletmeyi (Garaj, Arac Galerisi, Tamir Atolyesi, Arac Yikama, Personel Ofisi,
    /// Depo, Yakit Istasyonu, Lojistik Merkezi) yonetir.
    /// Kural: Level acilmasi ile parayla kurulum/satin alma ve gelistirme ayri islemlerdir.
    /// </summary>
    public class BusinessManager : MonoBehaviour
    {
        public static BusinessManager Instance { get; private set; }

        private readonly Dictionary<string, OwnedBusinessRecord> _records = new Dictionary<string, OwnedBusinessRecord>();
        private float _passiveIncomeTimer;

        public event Action OnBusinessesChanged;

        private ProgressionConfig Config => PlayerLevelSystem.Instance != null
            ? PlayerLevelSystem.Instance.Config
            : null;

        private int CurrentLevel => PlayerLevelSystem.Instance != null
            ? PlayerLevelSystem.Instance.CurrentLevel
            : 1;

        public IReadOnlyList<BusinessData> AllBusinesses => Config != null
            ? Config.businesses
            : (IReadOnlyList<BusinessData>)Array.Empty<BusinessData>();

        public float TotalBusinessIncomeMultiplier
        {
            get
            {
                if (Config == null || Config.businesses == null) return 1f;
                float bonus = 0f;
                for (int i = 0; i < Config.businesses.Count; i++)
                {
                    BusinessData b = Config.businesses[i];
                    if (b == null) continue;
                    int lvl = GetBusinessLevel(b.businessId);
                    if (lvl > 0) bonus += lvl * b.incomeBonusPerLevel;
                }
                return 1f + bonus;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            // Kurulu isletmelerden 15 saniyede bir dengeli pasif isletme geliri
            _passiveIncomeTimer += Time.deltaTime;
            if (_passiveIncomeTimer < 15f) return;
            _passiveIncomeTimer = 0f;

            double payout = GetPassiveIncomePer15Seconds();
            if (payout > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddMoney(payout);
            }
        }

        public double GetPassiveIncomePer15Seconds()
        {
            if (Config == null || Config.businesses == null) return 0;
            double scale = (EconomyManager.Instance != null && EconomyManager.Instance.Balance != null)
                ? Mathf.Clamp(EconomyManager.Instance.Balance.passiveBusinessIncomeScale, 0.15f, 2f)
                : 0.42;

            double perMinute = 0;
            for (int i = 0; i < Config.businesses.Count; i++)
            {
                BusinessData b = Config.businesses[i];
                if (b == null) continue;
                int lvl = GetBusinessLevel(b.businessId);
                if (lvl > 0)
                {
                    perMinute += b.passiveCashPerMinuteBase * (1.0 + (lvl - 1) * 0.40);
                }
            }
            return Math.Round(perMinute * 0.25 * scale); // 15 saniye = 0.25 dk, merkezi denge carpanli
        }

        public bool IsBusinessLevelUnlocked(BusinessData data)
        {
            return data != null && CurrentLevel >= data.requiredLevel;
        }

        public bool IsBusinessOwned(string businessId)
        {
            if (businessId == "biz_repair_shop" && RepairShop.RepairShopManager.Instance != null)
                return RepairShop.RepairShopManager.Instance.IsOwned;

            if (World.BuildingConstructionManager.Instance != null
                && World.BuildingConstructionManager.Instance.IsConstructedByQuestKey(businessId))
                return true;
            return _records.TryGetValue(businessId, out var rec) && rec.isOwned && rec.level > 0;
        }

        public int GetBusinessLevel(string businessId)
        {
            int live = GetLiveWorldLevel(businessId);
            if (live > 0 && IsBusinessOwned(businessId))
            {
                if (_records.TryGetValue(businessId, out var existing) && existing != null)
                {
                    int synced = Mathf.Max(existing.level, live);
                    existing.level = synced;
                    return synced;
                }
                return live;
            }
            return _records.TryGetValue(businessId, out var rec) && rec.isOwned ? Mathf.Max(1, rec.level) : 0;
        }

        private static int GetLiveWorldLevel(string businessId)
        {
            switch (businessId)
            {
                case "biz_depot":
                    return Warehouse.WarehouseManager.Instance != null ? Warehouse.WarehouseManager.Instance.WarehouseLevel : 0;
                case "biz_vehicle_gallery":
                    return Vehicles.FleetManager.Instance != null ? Vehicles.FleetManager.Instance.GalleryLevel : 0;
                case "biz_car_wash":
                    return CarWash.CarWashManager.Instance != null ? CarWash.CarWashManager.Instance.BuildingLevel : 0;
                case "biz_repair_shop":
                    return RepairShop.RepairShopManager.Instance != null ? RepairShop.RepairShopManager.Instance.ShopLevel : 0;
                case "biz_fuel_station":
                    return World.FuelStationManager.Instance != null ? World.FuelStationManager.Instance.StationLevel : 0;
                case "biz_city_hq":
                    return PlayerLevelSystem.Instance != null ? Mathf.Clamp(PlayerLevelSystem.Instance.CurrentLevel, 1, 10) : 0;
                default:
                    return 0;
            }
        }

        public int GetOwnedBusinessCount()
        {
            int c = 0;
            foreach (var kv in _records)
                if (kv.Value != null && kv.Value.isOwned) c++;
            return c;
        }

        public double GetUpgradeCost(BusinessData data)
        {
            if (data == null) return 0;
            switch (data.businessId)
            {
                case "biz_fuel_station":
                    if (World.FuelStationManager.Instance != null)
                        return World.FuelStationManager.Instance.GetUpgradeCost();
                    break;
                case "biz_vehicle_gallery":
                    if (Vehicles.FleetManager.Instance != null)
                        return Vehicles.FleetManager.Instance.GetGalleryUpgradeCost();
                    break;
                case "biz_depot":
                    if (Warehouse.WarehouseManager.Instance != null)
                        return Warehouse.WarehouseManager.Instance.GetUpgradeCost();
                    break;
                case "biz_repair_shop":
                    if (RepairShop.RepairShopManager.Instance != null)
                    {
                        var nextCfg = RepairShop.RepairShopManager.GetLevelConfig(RepairShop.RepairShopManager.Instance.ShopLevel + 1);
                        return nextCfg.upgradeCost;
                    }
                    break;
                case "biz_car_wash":
                    if (CarWash.CarWashManager.Instance != null)
                    {
                        var cw = CarWash.CarWashManager.Instance;
                        var nextCw = cw.Config.GetBuildingLevelConfig(cw.BuildingLevel + 1);
                        return nextCw != null ? nextCw.upgradeCost : 0;
                    }
                    break;
            }
            int lvl = Mathf.Max(1, GetBusinessLevel(data.businessId));
            return Math.Round(data.baseUpgradeCost * Math.Pow(Mathf.Max(1.1f, data.upgradeCostGrowth), lvl - 1));
        }

        public bool CanPurchaseBusiness(BusinessData data, out string label)
        {
            label = "";
            if (data == null) return false;
            if (IsBusinessOwned(data.businessId))
            {
                label = "KURULU";
                return false;
            }
            if (!IsBusinessLevelUnlocked(data))
            {
                label = $"Sv.{data.requiredLevel} Gerekli";
                return false;
            }
            label = $"KUR (₺{data.purchaseCost:N0})";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(data.purchaseCost);
        }

        public bool CanUpgradeBusiness(BusinessData data, out string label)
        {
            label = "";
            if (data == null || !IsBusinessOwned(data.businessId)) return false;
            if (data.businessId == "biz_vehicle_gallery" && Vehicles.FleetManager.Instance != null)
            {
                var fm = Vehicles.FleetManager.Instance;
                bool ok = fm.CanUpgradeGallery(out string reason);
                double gCost = fm.GetGalleryUpgradeCost();
                label = ok ? $"YÜKSELT (₺{gCost:N0})" : (string.IsNullOrEmpty(reason) ? $"YÜKSELT (₺{gCost:N0})" : reason);
                return ok;
            }
            if (data.businessId == "biz_repair_shop" && RepairShop.RepairShopManager.Instance != null)
            {
                var rm = RepairShop.RepairShopManager.Instance;
                bool ok = rm.CanUpgradeShop(out string reason);
                double rCost = GetUpgradeCost(data);
                label = rm.ShopLevel >= rm.MaxShopLevel ? $"MAX (Sv.{rm.MaxShopLevel})" : (ok ? $"YÜKSELT (₺{rCost:N0})" : (string.IsNullOrEmpty(reason) ? $"YÜKSELT (₺{rCost:N0})" : reason));
                return ok;
            }
            if (data.businessId == "biz_car_wash" && CarWash.CarWashManager.Instance != null)
            {
                var cm = CarWash.CarWashManager.Instance;
                bool ok = cm.CanUpgradeBuilding(out string reason);
                double cCost = GetUpgradeCost(data);
                label = ok ? $"YÜKSELT (₺{cCost:N0})" : (string.IsNullOrEmpty(reason) ? $"YÜKSELT (₺{cCost:N0})" : reason);
                return ok;
            }
            if (data.businessId == "biz_depot" && Warehouse.WarehouseManager.Instance != null)
            {
                var wm = Warehouse.WarehouseManager.Instance;
                double wCost = wm.GetUpgradeCost();
                bool ok = EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(wCost);
                label = $"YÜKSELT (₺{wCost:N0})";
                return ok;
            }
            if (data.businessId == "biz_fuel_station")
            {
                var fm = World.FuelStationManager.EnsureInstance();
                if (fm.IsMaxLevel)
                {
                    label = $"MAX (Sv.{World.FuelStationManager.MaxStationLevel})";
                    return false;
                }
                double fmCost = fm.GetUpgradeCost();
                bool ok = fm.CanUpgradeStation(out string fmReason);
                label = ok || fmReason == "Yetersiz bakiye" ? $"YÜKSELT (₺{fmCost:N0})" : fmReason;
                return ok;
            }

            int lvl = GetBusinessLevel(data.businessId);
            if (lvl >= data.maxLevel)
            {
                label = $"MAX (Sv.{lvl})";
                return false;
            }

            double cost = GetUpgradeCost(data);
            label = $"YÜKSELT (₺{cost:N0})";
            return EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(cost);
        }

        public bool TryPurchaseBusiness(string businessId)
        {
            BusinessData data = GetBusinessData(businessId);
            if (!CanPurchaseBusiness(data, out _)) return false;
            if (!EconomyManager.Instance.SpendMoney(data.purchaseCost)) return false;

            _records[businessId] = new OwnedBusinessRecord
            {
                businessId = businessId,
                isOwned = true,
                level = 1
            };

            AudioManager.Instance?.PlayUpgrade();
            ExperienceManager.Instance?.AwardBusinessPurchaseXp();
            World.BuildingConstructionManager.Instance?.MarkConstructedFromBusiness(businessId);
            OnBusinessesChanged?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        public bool TryUpgradeBusiness(string businessId)
        {
            BusinessData data = GetBusinessData(businessId);
            if (!CanUpgradeBusiness(data, out _)) return false;

            // Gercek bina yoneticisi varsa yukseltmeyi dogrudan ona yonlendir (tek kaynak & cift ucret engeli)
            if (TryForwardUpgradeToLiveManager(businessId, out bool handled))
            {
                if (!handled) return false;
                int liveLvl = GetLiveWorldLevel(businessId);
                SyncFromWorldBuilding(businessId, liveLvl > 0 ? liveLvl : GetBusinessLevel(businessId) + 1);
                ExperienceManager.Instance?.AwardBusinessUpgradeXp();
                SaveManager.Instance?.SaveGame();
                return true;
            }

            double cost = GetUpgradeCost(data);
            if (!EconomyManager.Instance.SpendMoney(cost)) return false;

            int nextLvl = GetBusinessLevel(businessId) + 1;
            if (!_records.TryGetValue(businessId, out var rec) || rec == null)
                _records[businessId] = new OwnedBusinessRecord { businessId = businessId, isOwned = true, level = nextLvl };
            else
            {
                rec.isOwned = true;
                rec.level = nextLvl;
            }

            AudioManager.Instance?.PlayUpgrade();
            ExperienceManager.Instance?.AwardBusinessUpgradeXp();
            OnBusinessesChanged?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        private static bool TryForwardUpgradeToLiveManager(string businessId, out bool succeeded)
        {
            succeeded = false;
            switch (businessId)
            {
                case "biz_depot":
                    if (Warehouse.WarehouseManager.Instance == null) return false;
                    succeeded = Warehouse.WarehouseManager.Instance.TryUpgradeWarehouse();
                    return true;
                case "biz_vehicle_gallery":
                    if (Vehicles.FleetManager.Instance == null) return false;
                    succeeded = Vehicles.FleetManager.Instance.TryUpgradeGallery();
                    return true;
                case "biz_car_wash":
                    if (CarWash.CarWashManager.Instance == null) return false;
                    succeeded = CarWash.CarWashManager.Instance.TryUpgradeBuilding();
                    return true;
                case "biz_repair_shop":
                    if (RepairShop.RepairShopManager.Instance == null) return false;
                    succeeded = RepairShop.RepairShopManager.Instance.TryUpgradeShop(out _);
                    return true;
                case "biz_fuel_station":
                    if (World.FuelStationManager.Instance == null) return false;
                    succeeded = World.FuelStationManager.Instance.TryUpgradeStation();
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Ana ekran / 3D harita uzerindeki insaat ve yukseltmeleri Lojistik Yonetim Ekraniyla esler.
        /// </summary>
        public void SyncFromWorldBuilding(string businessId, int level)
        {
            if (string.IsNullOrEmpty(businessId) || level <= 0) return;
            if (!_records.TryGetValue(businessId, out var rec) || rec == null)
            {
                _records[businessId] = new OwnedBusinessRecord { businessId = businessId, isOwned = true, level = level };
            }
            else
            {
                rec.isOwned = true;
                if (level > rec.level) rec.level = level;
            }
            OnBusinessesChanged?.Invoke();
        }

        public BusinessData GetBusinessData(string businessId)
        {
            if (Config == null || Config.businesses == null) return null;
            for (int i = 0; i < Config.businesses.Count; i++)
            {
                if (Config.businesses[i] != null && Config.businesses[i].businessId == businessId)
                    return Config.businesses[i];
            }
            return null;
        }

        public List<OwnedBusinessRecord> ExportRecords()
        {
            var list = new List<OwnedBusinessRecord>(_records.Count);
            foreach (var kv in _records)
            {
                if (kv.Value != null)
                {
                    list.Add(new OwnedBusinessRecord
                    {
                        businessId = kv.Value.businessId,
                        isOwned = kv.Value.isOwned,
                        level = kv.Value.level
                    });
                }
            }
            return list;
        }

        public void LoadRecords(List<OwnedBusinessRecord> saved)
        {
            _records.Clear();
            if (saved != null)
            {
                for (int i = 0; i < saved.Count; i++)
                {
                    var r = saved[i];
                    if (r != null && !string.IsNullOrEmpty(r.businessId))
                    {
                        _records[r.businessId] = new OwnedBusinessRecord
                        {
                            businessId = r.businessId,
                            isOwned = r.isOwned,
                            level = Mathf.Max(0, r.level)
                        };
                    }
                }
            }
            OnBusinessesChanged?.Invoke();
        }

        public void ResetBusinesses()
        {
            _records.Clear();
            OnBusinessesChanged?.Invoke();
        }
    }
}
