using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.RepairShop;

namespace CourierEmpire.World
{
    public struct BuildingBuildMeta
    {
        public WorldBuildingKind Kind;
        public int UnlockLevel;
        public double BuildCost;
        public string TitleTR;
        public string DescriptionTR;
        public string QuestBusinessKey;
    }

    /// <summary>
    /// Sehirdeki 4 insa edilebilir binanin (Depo, Galeri, Yikama, Atolye) kilit seviyesi,
    /// insaat maliyeti ve insa edilme durumunu merkezi olarak yonetir.
    /// </summary>
    public class BuildingConstructionManager : MonoBehaviour
    {
        public static BuildingConstructionManager Instance { get; private set; }

        private const string PREF_BUILT_KEY = "CE_BuiltWorldPlots_V1";
        private const string PREF_TIMERS_KEY = "CE_BuildingUpgradeTimers_V1";
        public const int MAX_AD_SPEEDUPS_PER_UPGRADE = 2;
        public const float FREE_FINISH_THRESHOLD_SECONDS = 10f;
        private readonly HashSet<WorldBuildingKind> _builtSet = new HashSet<WorldBuildingKind>();

        // Seviyeye gore zamanlanmis bina yukseltme sureleri (UTC Unix timestamp tabanli)
        [Serializable]
        private sealed class UpgradeTimerSaveEntry
        {
            public int kind;
            public bool isUpgrading;
            public bool isReadyToComplete;
            public int targetLevel;
            public long upgradeEndTimestamp;
            public float totalSeconds;
            public int adSpeedUpUsed;
        }

        [Serializable]
        private sealed class UpgradeTimerSaveData
        {
            public List<UpgradeTimerSaveEntry> entries = new List<UpgradeTimerSaveEntry>();
        }

        private sealed class ActiveUpgradeTimer
        {
            public WorldBuildingKind Kind;
            public bool isUpgrading;
            public bool isReadyToComplete;
            public int targetLevel;
            public long upgradeEndTimestamp;
            public float RemainingSeconds;
            public float TotalSeconds;
            public int adSpeedUpUsed;
            public Action OnCompleted;
        }

        private readonly Dictionary<WorldBuildingKind, ActiveUpgradeTimer> _activeUpgrades = new Dictionary<WorldBuildingKind, ActiveUpgradeTimer>();
        private float _tickAccum;
        private bool _pendingOfflineReconcile;

        public event Action<WorldBuildingKind> OnBuildingConstructed;
        public event Action<WorldBuildingKind, int, float> OnTimedUpgradeStarted;
        public event Action<WorldBuildingKind, int> OnTimedUpgradeReady;
        public event Action<WorldBuildingKind, int> OnTimedUpgradeCompleted;

        /// <summary>
        /// Hedef bina seviyesine gore yukseltme suresini (saniye) dondurur.
        /// Lv.1->2: 10sn, Lv.2->3: 55sn, Lv.3->4: 155sn, Lv.4->5: 255sn,
        /// Lv.5->6: 455sn, Lv.6->7: 855sn, Lv.7->8: 1200sn, Lv.8->9: 3600sn, Lv.9->10: 7200sn
        /// </summary>
        public static float GetUpgradeDurationSeconds(int targetLevel)
        {
            if (targetLevel <= 1) return 10f;
            return targetLevel switch
            {
                2 => 10f,
                3 => 55f,
                4 => 155f,
                5 => 255f,
                6 => 455f,
                7 => 855f,
                8 => 1200f,
                9 => 3600f,
                10 => 7200f,
                _ => 7200f + (targetLevel - 10) * 1800f
            };
        }

        public static string FormatCountdown(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            int h = total / 3600;
            int m = (total % 3600) / 60;
            int s = total % 60;
            return h > 0 ? $"{h:00}:{m:00}:{s:00}" : $"{m:00}:{s:00}";
        }

        public bool IsUpgrading(WorldBuildingKind kind)
        {
            return _activeUpgrades.TryGetValue(kind, out var timer) && timer.isUpgrading;
        }

        public bool IsReadyToComplete(WorldBuildingKind kind)
        {
            return _activeUpgrades.TryGetValue(kind, out var timer) && timer.isUpgrading && timer.isReadyToComplete;
        }

        public bool ClaimCompletedUpgrade(WorldBuildingKind kind)
        {
            if (!IsReadyToComplete(kind)) return false;
            CompleteUpgradeNow(kind, playUpgradeSfx: true);
            return true;
        }

        public int GetTargetLevel(WorldBuildingKind kind)
        {
            return _activeUpgrades.TryGetValue(kind, out var timer) ? timer.targetLevel : 0;
        }

        public long GetUpgradeEndTimestamp(WorldBuildingKind kind)
        {
            return _activeUpgrades.TryGetValue(kind, out var timer) ? timer.upgradeEndTimestamp : 0L;
        }

        public float GetRemainingUpgradeSeconds(WorldBuildingKind kind)
        {
            if (!_activeUpgrades.TryGetValue(kind, out var timer) || !timer.isUpgrading) return 0f;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            float rem = timer.upgradeEndTimestamp - now;
            timer.RemainingSeconds = Mathf.Max(0f, rem);
            return timer.RemainingSeconds;
        }

        public float GetUpgradeProgress(WorldBuildingKind kind)
        {
            if (!_activeUpgrades.TryGetValue(kind, out var timer) || timer.TotalSeconds <= 0.01f) return 0f;
            float rem = GetRemainingUpgradeSeconds(kind);
            return Mathf.Clamp01(1f - (rem / timer.TotalSeconds));
        }

        /// <summary>
        /// Kalan sureye gore elmas hizlandirma maliyetini dondurur.
        /// Son 10 saniye ucretsizdir (0 elmas).
        /// </summary>
        public static int GetSpeedUpDiamondCost(float remainingSeconds)
        {
            if (remainingSeconds <= FREE_FINISH_THRESHOLD_SECONDS) return 0;
            return Mathf.Max(1, Mathf.CeilToInt(remainingSeconds / 120f));
        }

        public int GetInstantFinishGemCost(WorldBuildingKind kind)
        {
            if (!IsUpgrading(kind)) return 0;
            return GetSpeedUpDiamondCost(GetRemainingUpgradeSeconds(kind));
        }

        public int GetRemainingAdSpeedUps(WorldBuildingKind kind)
        {
            if (!_activeUpgrades.TryGetValue(kind, out var timer) || !timer.isUpgrading) return 0;
            return Mathf.Max(0, MAX_AD_SPEEDUPS_PER_UPGRADE - timer.adSpeedUpUsed);
        }

        public bool CanUseAdSpeedUp(WorldBuildingKind kind)
        {
            return IsUpgrading(kind) && GetRemainingAdSpeedUps(kind) > 0;
        }

        public bool StartTimedUpgrade(WorldBuildingKind kind, int targetLevel, Action onCompleted = null)
        {
            if (IsUpgrading(kind)) return false;

            float dur = GetUpgradeDurationSeconds(targetLevel);
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long endTs = now + Mathf.CeilToInt(dur);

            _activeUpgrades[kind] = new ActiveUpgradeTimer
            {
                Kind = kind,
                isUpgrading = true,
                isReadyToComplete = false,
                targetLevel = targetLevel,
                upgradeEndTimestamp = endTs,
                RemainingSeconds = dur,
                TotalSeconds = dur,
                adSpeedUpUsed = 0,
                OnCompleted = onCompleted
            };

            SaveTimersState();
            Audio.AudioManager.Instance?.PlayConstructionStart();
            OnTimedUpgradeStarted?.Invoke(kind, targetLevel, dur);
            return true;
        }

        public bool TryInstantFinishWithGems(WorldBuildingKind kind)
        {
            if (!IsUpgrading(kind)) return false;
            float rem = GetRemainingUpgradeSeconds(kind);
            int cost = GetSpeedUpDiamondCost(rem);
            if (cost > 0 && (EconomyManager.Instance == null || !EconomyManager.Instance.SpendGems(cost)))
            {
                Audio.AudioManager.Instance?.PlayError();
                UI.UIManager.Instance?.ShowToast($"Hemen bitirmek için {cost} Elmas gerekli.", isWarning: true);
                return false;
            }
            CompleteUpgradeNow(kind, playUpgradeSfx: true);
            return true;
        }

        /// <summary>
        /// String buildingId (QuestBusinessKey veya enum adi) ile reklam hizlandirma.
        /// </summary>
        public bool SpeedUpWithAd(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return false;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].QuestBusinessKey == buildingId || Catalog[i].Kind.ToString().Equals(buildingId, StringComparison.OrdinalIgnoreCase))
                    return SpeedUpWithAd(Catalog[i].Kind);
            }
            return false;
        }

        /// <summary>
        /// Odullu reklam ile insaat suresini %50 veya en az 2 dakika kisaltir (yukseltme basina max 2 hak).
        /// Simdilik mock callback ile dogrudan calisir ve konsola log duser.
        /// </summary>
        public bool SpeedUpWithAd(WorldBuildingKind kind)
        {
            if (!_activeUpgrades.TryGetValue(kind, out var timer) || !timer.isUpgrading) return false;
            if (timer.adSpeedUpUsed >= MAX_AD_SPEEDUPS_PER_UPGRADE)
            {
                Debug.Log($"[ConstructionTimer] {kind} için reklam hızlandırma hakkı doldu ({MAX_AD_SPEEDUPS_PER_UPGRADE}/{MAX_AD_SPEEDUPS_PER_UPGRADE}).");
                return false;
            }

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            float rem = Mathf.Max(0f, timer.upgradeEndTimestamp - now);
            float cut = Mathf.Max(120f, rem * 0.5f);
            long newEnd = timer.upgradeEndTimestamp - Mathf.CeilToInt(cut);

            timer.adSpeedUpUsed++;
            timer.upgradeEndTimestamp = newEnd;
            timer.RemainingSeconds = Mathf.Max(0f, newEnd - now);
            SaveTimersState();

            int leftAds = Mathf.Max(0, MAX_AD_SPEEDUPS_PER_UPGRADE - timer.adSpeedUpUsed);
            Debug.Log($"[ConstructionTimer][MockAd] {kind} reklam ile {Mathf.RoundToInt(cut)} sn hızlandırıldı. Kalan süre: {FormatCountdown(timer.RemainingSeconds)}, Kalan reklam hakkı: {leftAds}/{MAX_AD_SPEEDUPS_PER_UPGRADE}");

            if (timer.RemainingSeconds <= 0f)
            {
                CompleteUpgradeNow(kind, playUpgradeSfx: true);
            }
            else
            {
                Audio.AudioManager.Instance?.PlayClick();
                UI.UIManager.Instance?.ShowToast($"Reklam hızlandırması uygulandı! Kalan: {FormatCountdown(timer.RemainingSeconds)}", isWarning: false);
                UI.UIManager.Instance?.RefreshAllUI();
            }
            return true;
        }

        private void CompleteUpgradeNow(WorldBuildingKind kind, bool playUpgradeSfx = false)
        {
            if (!_activeUpgrades.TryGetValue(kind, out var done)) return;
            _activeUpgrades.Remove(kind);
            SaveTimersState();

            if (done.OnCompleted != null)
            {
                done.OnCompleted.Invoke();
            }
            else
            {
                ApplyFallbackCompletion(kind, done.targetLevel);
            }

            Save.SaveManager.Instance?.SaveGame();

            if (playUpgradeSfx)
                Audio.AudioManager.Instance?.PlayUpgrade();
            else
                Audio.AudioManager.Instance?.PlayConstructionComplete();

            string title = TryGetMeta(kind, out var meta) ? meta.TitleTR : kind.ToString();
            UI.UIManager.Instance?.ShowToast($"{title} Sv.{done.targetLevel} Tamamlandı!", isWarning: false);
            UI.UIManager.Instance?.RefreshAllUI();

            if (TryGetMeta(kind, out var bMeta) && !string.IsNullOrEmpty(bMeta.QuestBusinessKey))
                MapManager.FocusAndAnimateBusinessInWorld(bMeta.QuestBusinessKey);

            OnTimedUpgradeCompleted?.Invoke(kind, done.targetLevel);
        }

        private static void ApplyFallbackCompletion(WorldBuildingKind kind, int targetLevel)
        {
            if (kind == WorldBuildingKind.Depot && Warehouse.WarehouseManager.Instance != null)
            {
                Warehouse.WarehouseManager.Instance.ApplyTimedUpgradeLevel(targetLevel);
                Save.SaveManager.Instance?.SaveGame();
            }
            else if (kind == WorldBuildingKind.CarWash && CarWash.CarWashManager.Instance != null)
            {
                CarWash.CarWashManager.Instance.ApplyTimedUpgradeLevel(targetLevel);
                Save.SaveManager.Instance?.SaveGame();
            }
            else if (kind == WorldBuildingKind.Workshop && RepairShopManager.Instance != null)
            {
                RepairShopManager.Instance.ApplyTimedUpgradeLevel(targetLevel);
                Save.SaveManager.Instance?.SaveGame();
            }
            else if (kind == WorldBuildingKind.FuelStation && FuelStationManager.Instance != null)
            {
                FuelStationManager.Instance.ApplyTimedUpgradeLevel(targetLevel);
                Save.SaveManager.Instance?.SaveGame();
            }
            else if (TryFindBusinessKey(kind, out string key))
            {
                BusinessManager.Instance?.SyncFromWorldBuilding(key, targetLevel);
            }
        }

        private static bool TryFindBusinessKey(WorldBuildingKind kind, out string key)
        {
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].Kind == kind)
                {
                    key = Catalog[i].QuestBusinessKey;
                    return true;
                }
            }
            key = string.Empty;
            return false;
        }

        private void Update()
        {
            if (_activeUpgrades.Count == 0) return;

            _tickAccum += Time.unscaledDeltaTime;
            if (_tickAccum < 1f) return;
            _tickAccum = 0f;

            ReconcileActiveTimers();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus && _activeUpgrades.Count > 0)
                ReconcileActiveTimers();
        }

        private void ReconcileActiveTimers()
        {
            if (_activeUpgrades.Count == 0) return;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool anyNewlyReady = false;
            List<WorldBuildingKind> newlyReady = null;

            foreach (var kv in _activeUpgrades)
            {
                if (kv.Value.isReadyToComplete)
                {
                    kv.Value.RemainingSeconds = 0f;
                    continue;
                }
                float rem = kv.Value.upgradeEndTimestamp - now;
                kv.Value.RemainingSeconds = Mathf.Max(0f, rem);
                if (rem <= 0f)
                {
                    // Otomatik bitirme yapma; oyuncu isletme ekranina girip 'YUKSELTMEYI BITIR'e bassin.
                    kv.Value.isReadyToComplete = true;
                    kv.Value.RemainingSeconds = 0f;
                    anyNewlyReady = true;
                    if (newlyReady == null) newlyReady = new List<WorldBuildingKind>();
                    newlyReady.Add(kv.Key);
                }
            }

            if (anyNewlyReady)
            {
                SaveTimersState();
                Audio.AudioManager.Instance?.PlayNotificationPing();
                if (newlyReady != null)
                {
                    for (int i = 0; i < newlyReady.Count; i++)
                    {
                        WorldBuildingKind k = newlyReady[i];
                        int tLvl = _activeUpgrades[k].targetLevel;
                        string title = TryGetMeta(k, out var m) ? m.TitleTR : k.ToString();
                        UI.UIManager.Instance?.ShowToast($"{title} Sv.{tLvl} tamamlanmaya hazır! İşletmeye girip bitir.", isWarning: false);
                        OnTimedUpgradeReady?.Invoke(k, tLvl);
                    }
                }
                UI.UIManager.Instance?.RefreshAllUI();
            }
        }

        private void LoadTimersState()
        {
            _activeUpgrades.Clear();
            string json = PlayerPrefs.GetString(PREF_TIMERS_KEY, string.Empty);
            if (string.IsNullOrEmpty(json)) return;

            UpgradeTimerSaveData data = JsonUtility.FromJson<UpgradeTimerSaveData>(json);
            if (data == null || data.entries == null) return;

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            for (int i = 0; i < data.entries.Count; i++)
            {
                var e = data.entries[i];
                if (e == null || !e.isUpgrading || e.upgradeEndTimestamp <= 0) continue;
                WorldBuildingKind k = (WorldBuildingKind)e.kind;
                float rem = Mathf.Max(0f, e.upgradeEndTimestamp - now);
                bool ready = e.isReadyToComplete || rem <= 0f;
                _activeUpgrades[k] = new ActiveUpgradeTimer
                {
                    Kind = k,
                    isUpgrading = true,
                    isReadyToComplete = ready,
                    targetLevel = e.targetLevel,
                    upgradeEndTimestamp = e.upgradeEndTimestamp,
                    TotalSeconds = e.totalSeconds > 0f ? e.totalSeconds : GetUpgradeDurationSeconds(e.targetLevel),
                    RemainingSeconds = ready ? 0f : rem,
                    adSpeedUpUsed = Mathf.Clamp(e.adSpeedUpUsed, 0, MAX_AD_SPEEDUPS_PER_UPGRADE)
                };
            }
            _pendingOfflineReconcile = _activeUpgrades.Count > 0;
        }

        private void SaveTimersState()
        {
            if (_activeUpgrades.Count == 0)
            {
                PlayerPrefs.DeleteKey(PREF_TIMERS_KEY);
                PlayerPrefs.Save();
                return;
            }

            var data = new UpgradeTimerSaveData();
            foreach (var kv in _activeUpgrades)
            {
                if (!kv.Value.isUpgrading) continue;
                data.entries.Add(new UpgradeTimerSaveEntry
                {
                    kind = (int)kv.Key,
                    isUpgrading = true,
                    isReadyToComplete = kv.Value.isReadyToComplete,
                    targetLevel = kv.Value.targetLevel,
                    upgradeEndTimestamp = kv.Value.upgradeEndTimestamp,
                    totalSeconds = kv.Value.TotalSeconds,
                    adSpeedUpUsed = kv.Value.adSpeedUpUsed
                });
            }

            PlayerPrefs.SetString(PREF_TIMERS_KEY, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private static readonly BuildingBuildMeta[] Catalog =
        {
            new BuildingBuildMeta
            {
                Kind = WorldBuildingKind.Depot,
                UnlockLevel = 1,
                BuildCost = 500,
                TitleTR = "Ana Depo",
                DescriptionTR = "Paket tasnif ve şoför sevkiyat merkezini inşa et.",
                QuestBusinessKey = "biz_depot"
            },
            new BuildingBuildMeta
            {
                Kind = WorldBuildingKind.AutoGallery,
                UnlockLevel = 1,
                BuildCost = 1200,
                TitleTR = "Araç Galerisi",
                DescriptionTR = "Yeni kurye araçları satın al ve filonu hızla büyüt.",
                QuestBusinessKey = "biz_vehicle_gallery"
            },
            new BuildingBuildMeta
            {
                Kind = WorldBuildingKind.CarWash,
                UnlockLevel = 5,
                BuildCost = 15000,
                TitleTR = "Yıkama İstasyonu",
                DescriptionTR = "Kirlenen araçları temizleyerek filo hızını ve itibarını koru.",
                QuestBusinessKey = "biz_car_wash"
            },
            new BuildingBuildMeta
            {
                Kind = WorldBuildingKind.Workshop,
                UnlockLevel = 8,
                BuildCost = 25000,
                TitleTR = "Tamir Atölyesi",
                DescriptionTR = "Araç arızalarını gider ve düzenli bakım kapasitesi kazan.",
                QuestBusinessKey = "biz_repair_shop"
            },
            new BuildingBuildMeta
            {
                Kind = WorldBuildingKind.FuelStation,
                UnlockLevel = 3,
                BuildCost = 6500,
                TitleTR = "Benzin İstasyonu",
                DescriptionTR = "Filo yakıt giderlerini düşür ve hızlı ikmal merkezi kur.",
                QuestBusinessKey = "biz_fuel_station"
            },
            new BuildingBuildMeta
            {
                Kind = WorldBuildingKind.CityHQ,
                UnlockLevel = 1,
                BuildCost = 0,
                TitleTR = "Şehir Merkezi",
                DescriptionTR = "Genel yönetim ve kurumsal gelir merkezini inşa et.",
                QuestBusinessKey = "biz_city_hq"
            },
            new BuildingBuildMeta
            {
                Kind = WorldBuildingKind.HROffice,
                UnlockLevel = 1,
                BuildCost = 0,
                TitleTR = "İnsan Kaynakları",
                DescriptionTR = "Seviyene göre şoför adaylarını incele ve işe al.",
                QuestBusinessKey = "biz_hr_office"
            }
        };

        public static BuildingConstructionManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("BuildingConstructionManager");
            Instance = go.AddComponent<BuildingConstructionManager>();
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
            LoadBuiltState();
            LoadTimersState();
        }

        private void Start()
        {
            // Save/Load sonrasi BusinessManager ile insa edilmis binalari tek seferlik esle
            if (BusinessManager.Instance != null)
            {
                bool changed = false;
                for (int i = 0; i < Catalog.Length; i++)
                {
                    if (BusinessManager.Instance.IsBusinessOwned(Catalog[i].QuestBusinessKey) && _builtSet.Add(Catalog[i].Kind))
                        changed = true;
                }
                if (changed) SaveBuiltState();
            }

            if (_pendingOfflineReconcile)
            {
                _pendingOfflineReconcile = false;
                ReconcileActiveTimers();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool TryGetMeta(WorldBuildingKind kind, out BuildingBuildMeta meta)
        {
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].Kind == kind)
                {
                    meta = Catalog[i];
                    return true;
                }
            }
            meta = default;
            return false;
        }

        public bool IsConstructed(WorldBuildingKind kind)
        {
            if (kind == WorldBuildingKind.Depot || kind == WorldBuildingKind.AutoGallery)
                return true;
            return _builtSet.Contains(kind);
        }

        public bool IsConstructedByQuestKey(string businessKey)
        {
            if (string.IsNullOrEmpty(businessKey)) return false;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].QuestBusinessKey == businessKey)
                    return IsConstructed(Catalog[i].Kind);
            }
            return false;
        }

        public bool IsUnlockedForConstruction(WorldBuildingKind kind, out int requiredLevel)
        {
            requiredLevel = 1;
            if (!TryGetMeta(kind, out var meta)) return true;
            requiredLevel = meta.UnlockLevel;
            int playerLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            return playerLvl >= requiredLevel;
        }

        public bool TryConstruct(WorldBuildingKind kind, out string errorMsg)
        {
            errorMsg = string.Empty;
            if (IsConstructed(kind)) return true;

            if (!TryGetMeta(kind, out var meta))
            {
                errorMsg = "Bina tanımı bulunamadı.";
                return false;
            }

            if (!IsUnlockedForConstruction(kind, out int reqLvl))
            {
                errorMsg = $"Seviye {reqLvl}'te Açılır";
                return false;
            }

            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(meta.BuildCost))
            {
                errorMsg = "Yetersiz bakiye";
                return false;
            }

            _builtSet.Add(kind);
            SaveBuiltState();

            if (kind == WorldBuildingKind.Workshop)
                RepairShopManager.Instance?.MarkOwnedFromConstruction();

            BusinessManager.Instance?.SyncFromWorldBuilding(meta.QuestBusinessKey, 1);

            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.AddXp(60, $"{meta.TitleTR} İnşası");

            OnBuildingConstructed?.Invoke(kind);
            return true;
        }

        public void MarkConstructedFromBusiness(string businessKey)
        {
            if (string.IsNullOrEmpty(businessKey)) return;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (Catalog[i].QuestBusinessKey == businessKey)
                {
                    WorldBuildingKind kind = Catalog[i].Kind;
                    if (_builtSet.Add(kind))
                    {
                        SaveBuiltState();
                        if (kind == WorldBuildingKind.Workshop)
                            RepairShopManager.Instance?.MarkOwnedFromConstruction();
                        OnBuildingConstructed?.Invoke(kind);
                    }
                    return;
                }
            }
        }

        public void ResetAllConstructions()
        {
            _builtSet.Clear();
            _builtSet.Add(WorldBuildingKind.Depot);
            _builtSet.Add(WorldBuildingKind.AutoGallery);
            _builtSet.Add(WorldBuildingKind.CityHQ);
            _builtSet.Add(WorldBuildingKind.HROffice);
            _activeUpgrades.Clear();
            PlayerPrefs.DeleteKey(PREF_BUILT_KEY);
            PlayerPrefs.DeleteKey(PREF_TIMERS_KEY);
            PlayerPrefs.Save();
        }

        private void LoadBuiltState()
        {
            _builtSet.Clear();
            // Galeri, Depo, Sehir Merkezi ve Insan Kaynaklari Lv.1 baslangicta acik/insa edilmis durumda
            _builtSet.Add(WorldBuildingKind.Depot);
            _builtSet.Add(WorldBuildingKind.AutoGallery);
            _builtSet.Add(WorldBuildingKind.CityHQ);
            _builtSet.Add(WorldBuildingKind.HROffice);

            string raw = PlayerPrefs.GetString(PREF_BUILT_KEY, string.Empty);
            if (string.IsNullOrEmpty(raw)) return;

            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i], out int val))
                    _builtSet.Add((WorldBuildingKind)val);
            }
        }

        private void SaveBuiltState()
        {
            var sb = new System.Text.StringBuilder(32);
            foreach (var k in _builtSet)
            {
                if (sb.Length > 0) sb.Append(',');
                sb.Append((int)k);
            }
            PlayerPrefs.SetString(PREF_BUILT_KEY, sb.ToString());
            PlayerPrefs.Save();
        }
    }
}
