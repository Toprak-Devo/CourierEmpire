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
        private readonly HashSet<WorldBuildingKind> _builtSet = new HashSet<WorldBuildingKind>();

        // Seviyeye gore zamanlanmis bina yukseltme sureleri
        private sealed class ActiveUpgradeTimer
        {
            public WorldBuildingKind Kind;
            public int TargetLevel;
            public float RemainingSeconds;
            public float TotalSeconds;
            public Action OnCompleted;
        }

        private readonly Dictionary<WorldBuildingKind, ActiveUpgradeTimer> _activeUpgrades = new Dictionary<WorldBuildingKind, ActiveUpgradeTimer>();

        public event Action<WorldBuildingKind> OnBuildingConstructed;
        public event Action<WorldBuildingKind, int, float> OnTimedUpgradeStarted;
        public event Action<WorldBuildingKind, int> OnTimedUpgradeCompleted;

        /// <summary>
        /// Hedef bina seviyesine gore yukseltme suresini (saniye) dondurur.
        /// Lv.2 = 8sn, Lv.3 = 15sn, Lv.4 = 25sn, Lv.5 = 40sn, ... (maks. 300sn)
        /// </summary>
        public static float GetUpgradeDurationSeconds(int targetLevel)
        {
            if (targetLevel <= 1) return 5f;
            float secs = targetLevel switch
            {
                2 => 8f,
                3 => 15f,
                4 => 25f,
                5 => 40f,
                6 => 60f,
                7 => 85f,
                8 => 115f,
                9 => 150f,
                10 => 190f,
                _ => 190f + (targetLevel - 10) * 30f
            };
            return Mathf.Min(secs, 300f);
        }

        public bool IsUpgrading(WorldBuildingKind kind) => _activeUpgrades.ContainsKey(kind);

        public float GetRemainingUpgradeSeconds(WorldBuildingKind kind)
        {
            return _activeUpgrades.TryGetValue(kind, out var timer) ? Mathf.Max(0f, timer.RemainingSeconds) : 0f;
        }

        public bool StartTimedUpgrade(WorldBuildingKind kind, int targetLevel, Action onCompleted = null)
        {
            if (_activeUpgrades.ContainsKey(kind)) return false;
            float dur = GetUpgradeDurationSeconds(targetLevel);
            _activeUpgrades[kind] = new ActiveUpgradeTimer
            {
                Kind = kind,
                TargetLevel = targetLevel,
                RemainingSeconds = dur,
                TotalSeconds = dur,
                OnCompleted = onCompleted
            };
            Audio.AudioManager.Instance?.PlayConstructionStart();
            OnTimedUpgradeStarted?.Invoke(kind, targetLevel, dur);
            return true;
        }

        private void Update()
        {
            if (_activeUpgrades.Count == 0) return;
            float dt = Time.unscaledDeltaTime;
            List<WorldBuildingKind> finished = null;

            foreach (var kv in _activeUpgrades)
            {
                kv.Value.RemainingSeconds -= dt;
                if (kv.Value.RemainingSeconds <= 0f)
                {
                    if (finished == null) finished = new List<WorldBuildingKind>();
                    finished.Add(kv.Key);
                }
            }

            if (finished != null)
            {
                for (int i = 0; i < finished.Count; i++)
                {
                    WorldBuildingKind k = finished[i];
                    var done = _activeUpgrades[k];
                    _activeUpgrades.Remove(k);
                    Audio.AudioManager.Instance?.PlayConstructionComplete();
                    done.OnCompleted?.Invoke();
                    OnTimedUpgradeCompleted?.Invoke(k, done.TargetLevel);
                }
            }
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
        }

        private void Start()
        {
            // Save/Load sonrasi BusinessManager ile insa edilmis binalari tek seferlik esle
            if (BusinessManager.Instance == null) return;
            bool changed = false;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (BusinessManager.Instance.IsBusinessOwned(Catalog[i].QuestBusinessKey) && _builtSet.Add(Catalog[i].Kind))
                    changed = true;
            }
            if (changed) SaveBuiltState();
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
            PlayerPrefs.DeleteKey(PREF_BUILT_KEY);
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
