using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Regions;
using CourierEmpire.Simulation;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.Progression
{
    [Serializable]
    public class AchievementEntry
    {
        public string id;
        public string title;
        public string description;
        public int gemReward;
        public int progress;
        public int target;
        public bool isCompleted;
        public bool isClaimed;
    }

    [Serializable]
    internal class AchievementSaveEntry
    {
        public string id;
        public int progress;
        public bool isCompleted;
        public bool isClaimed;
    }

    [Serializable]
    internal class AchievementSaveData
    {
        public List<AchievementSaveEntry> entries = new List<AchievementSaveEntry>();
    }

    /// <summary>
    /// Uzun vadeli basarim / koleksiyon rozetleri yoneticisi.
    /// Update() icinde tarama yapmaz; mevcut oyun olaylarina (event) baglidir.
    /// </summary>
    public class AchievementManager : MonoBehaviour
    {
        public static AchievementManager Instance { get; private set; }

        private const string PREF_KEY = "CE_Achievements_V1";

        private readonly List<AchievementEntry> _achievements = new List<AchievementEntry>(8);
        private bool _subscribed;

        public event Action OnAchievementsChanged;

        public bool HasClaimableAchievement
        {
            get
            {
                for (int i = 0; i < _achievements.Count; i++)
                {
                    if (_achievements[i].isCompleted && !_achievements[i].isClaimed)
                        return true;
                }
                return false;
            }
        }

        public static AchievementManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("AchievementManager");
            Instance = go.AddComponent<AchievementManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            InitializeCatalog();
            LoadState();
        }

        private void Start()
        {
            SubscribeEvents();
            RefreshProgress();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        private void InitializeCatalog()
        {
            _achievements.Clear();
            _achievements.Add(new AchievementEntry
            {
                id = "ach_deliveries_100",
                title = "İlk 100 Teslimat",
                description = "Toplam 100 teslimat tamamla.",
                gemReward = 15,
                target = 100
            });
            _achievements.Add(new AchievementEntry
            {
                id = "ach_deliveries_500",
                title = "500 Teslimat Ustası",
                description = "Toplam 500 teslimat tamamla.",
                gemReward = 35,
                target = 500
            });
            _achievements.Add(new AchievementEntry
            {
                id = "ach_fleet_10",
                title = "10 Araçlık Filo",
                description = "Filonda aynı anda 10 araç bulundur.",
                gemReward = 20,
                target = 10
            });
            _achievements.Add(new AchievementEntry
            {
                id = "ach_all_regions",
                title = "Tüm Bölgeler Açıldı",
                description = "Haritadaki tüm bölgelerin kilidini aç.",
                gemReward = 50,
                target = 4
            });
            _achievements.Add(new AchievementEntry
            {
                id = "ach_b2b_1",
                title = "İlk Kurumsal B2B İlanı",
                description = "İlk kurumsal B2B sözleşmeni tamamla.",
                gemReward = 25,
                target = 1
            });
            _achievements.Add(new AchievementEntry
            {
                id = "ach_depot_10",
                title = "Depo Sv.10",
                description = "Ana Depo binasını Seviye 10'a yükselt.",
                gemReward = 30,
                target = 10
            });
        }

        private void SubscribeEvents()
        {
            if (_subscribed) return;
            _subscribed = true;

            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnDeliveryCountChanged += HandleIntEvent;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += HandleVoidEvent;
            if (RegionManager.Instance != null)
                RegionManager.Instance.OnRegionsChanged += HandleVoidEvent;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded += HandleIntEvent;
            if (CommercialSystemsManager.Instance != null)
                CommercialSystemsManager.Instance.OnCommercialStateChanged += HandleVoidEvent;
        }

        private void UnsubscribeEvents()
        {
            if (!_subscribed) return;
            _subscribed = false;

            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnDeliveryCountChanged -= HandleIntEvent;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= HandleVoidEvent;
            if (RegionManager.Instance != null)
                RegionManager.Instance.OnRegionsChanged -= HandleVoidEvent;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded -= HandleIntEvent;
            if (CommercialSystemsManager.Instance != null)
                CommercialSystemsManager.Instance.OnCommercialStateChanged -= HandleVoidEvent;
        }

        private void HandleIntEvent(int _) => RefreshProgress();
        private void HandleVoidEvent() => RefreshProgress();

        public IReadOnlyList<AchievementEntry> GetAll() => _achievements;

        public void RefreshProgress()
        {
            int deliveries = DeliveryManager.Instance != null ? DeliveryManager.Instance.CompletedDeliveriesCount : 0;
            int vehicles = FleetManager.Instance != null ? FleetManager.Instance.TotalOwnedVehicles : 0;
            int warehouseLvl = WarehouseManager.Instance != null ? WarehouseManager.Instance.WarehouseLevel : 1;
            int b2bCompleted = CommercialSystemsManager.Instance != null ? CommercialSystemsManager.Instance.CompletedCorporateContractsCount : 0;

            int unlockedRegions = 0;
            int totalRegions = 4;
            if (RegionManager.Instance != null && RegionManager.Instance.Regions != null && RegionManager.Instance.Regions.Count > 0)
            {
                totalRegions = RegionManager.Instance.Regions.Count;
                for (int i = 0; i < totalRegions; i++)
                {
                    if (RegionManager.Instance.Regions[i] != null && RegionManager.Instance.Regions[i].isUnlocked)
                        unlockedRegions++;
                }
            }

            bool dirty = false;
            dirty |= UpdateEntry("ach_deliveries_100", deliveries, 100);
            dirty |= UpdateEntry("ach_deliveries_500", deliveries, 500);
            dirty |= UpdateEntry("ach_fleet_10", vehicles, 10);
            dirty |= UpdateEntry("ach_all_regions", unlockedRegions, Mathf.Max(1, totalRegions));
            dirty |= UpdateEntry("ach_b2b_1", b2bCompleted, 1);
            dirty |= UpdateEntry("ach_depot_10", warehouseLvl, 10);

            if (dirty)
            {
                SaveState();
                OnAchievementsChanged?.Invoke();
            }
        }

        private bool UpdateEntry(string id, int rawProgress, int target)
        {
            AchievementEntry e = FindById(id);
            if (e == null) return false;

            bool changed = false;
            if (e.target != target)
            {
                e.target = target;
                changed = true;
            }

            int clamped = Mathf.Clamp(rawProgress, 0, e.target);
            if (clamped > e.progress)
            {
                e.progress = clamped;
                changed = true;
            }

            if (!e.isCompleted && e.progress >= e.target)
            {
                e.isCompleted = true;
                changed = true;
                AudioManager.Instance?.PlayNotificationPing();
            }
            return changed;
        }

        public bool ClaimAchievement(string id)
        {
            AchievementEntry e = FindById(id);
            if (e == null || !e.isCompleted || e.isClaimed) return false;

            e.isClaimed = true;
            EconomyManager.Instance?.AddGems(e.gemReward);
            SaveState();
            AudioManager.Instance?.PlayQuestComplete();
            UI.UIManager.Instance?.ShowToast($"Başarım: {e.title} (+{e.gemReward} Elmas)", isWarning: false);
            OnAchievementsChanged?.Invoke();
            return true;
        }

        private AchievementEntry FindById(string id)
        {
            for (int i = 0; i < _achievements.Count; i++)
            {
                if (_achievements[i].id == id) return _achievements[i];
            }
            return null;
        }

        public void ResetAll()
        {
            PlayerPrefs.DeleteKey(PREF_KEY);
            PlayerPrefs.Save();
            InitializeCatalog();
            RefreshProgress();
            OnAchievementsChanged?.Invoke();
        }

        private void LoadState()
        {
            string json = PlayerPrefs.GetString(PREF_KEY, string.Empty);
            if (string.IsNullOrEmpty(json)) return;

            AchievementSaveData data = JsonUtility.FromJson<AchievementSaveData>(json);
            if (data == null || data.entries == null) return;

            for (int i = 0; i < data.entries.Count; i++)
            {
                var s = data.entries[i];
                if (s == null || string.IsNullOrEmpty(s.id)) continue;
                var e = FindById(s.id);
                if (e == null) continue;
                e.progress = Mathf.Max(0, s.progress);
                e.isCompleted = s.isCompleted;
                e.isClaimed = s.isClaimed;
            }
        }

        private void SaveState()
        {
            var data = new AchievementSaveData();
            for (int i = 0; i < _achievements.Count; i++)
            {
                var e = _achievements[i];
                data.entries.Add(new AchievementSaveEntry
                {
                    id = e.id,
                    progress = e.progress,
                    isCompleted = e.isCompleted,
                    isClaimed = e.isClaimed
                });
            }
            PlayerPrefs.SetString(PREF_KEY, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }
}
