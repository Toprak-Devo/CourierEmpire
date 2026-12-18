using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Progression.Unlocks;

namespace CourierEmpire.Progression
{
    /// <summary>
    /// 7 Bolge ve 18 Ozellik kilidini merkezi ProgressionConfig uzerinden yonetir.
    /// Level yeterliyse bolgeler otomatik acilir; Acik / Yakinda Acilacak / Kilitli gorsel durumunu uretir.
    /// </summary>
    public class UnlockManager : MonoBehaviour
    {
        public static UnlockManager Instance { get; private set; }

        private readonly HashSet<string> _unlockedRegionIds = new HashSet<string>();

        public string ActiveRegionId { get; private set; } = "reg_kucuk_mahalle";
        public event Action OnUnlocksChanged;

        private ProgressionConfig Config => PlayerLevelSystem.Instance != null
            ? PlayerLevelSystem.Instance.Config
            : null;

        private int CurrentLevel => PlayerLevelSystem.Instance != null
            ? PlayerLevelSystem.Instance.CurrentLevel
            : 1;

        public IReadOnlyList<RegionData> AllRegions => Config != null ? Config.regions : (IReadOnlyList<RegionData>)Array.Empty<RegionData>();
        public IReadOnlyList<FeatureUnlockData> AllFeatures => Config != null ? Config.featureUnlocks : (IReadOnlyList<FeatureUnlockData>)Array.Empty<FeatureUnlockData>();

        public float TotalRegionIncomeMultiplier
        {
            get
            {
                if (Config == null || Config.regions == null) return 1f;
                float mult = 1f;
                for (int i = 0; i < Config.regions.Count; i++)
                {
                    var r = Config.regions[i];
                    if (r != null && IsRegionUnlocked(r.regionId))
                    {
                        float m = r.incomeBonusMultiplier >= 1f ? r.incomeBonusMultiplier : 1f;
                        mult = Mathf.Max(mult, m);
                    }
                }
                return mult;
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
            _unlockedRegionIds.Add("reg_kucuk_mahalle");
            if (GetComponent<UnlockService>() == null && UnlockService.Instance == null)
            {
                gameObject.AddComponent<UnlockService>();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public int GetRequiredLevelForFeature(string featureId, int fallbackLevel = 1)
        {
            if (UnlockService.Instance != null && UnlockService.Instance.TryGetEntry(featureId, out _))
            {
                return UnlockService.Instance.GetRequiredPlayerLevelFallback(featureId, fallbackLevel);
            }
            if (Config == null || string.IsNullOrEmpty(featureId)) return fallbackLevel;
            for (int i = 0; i < Config.featureUnlocks.Count; i++)
            {
                var f = Config.featureUnlocks[i];
                if (f != null && f.featureId == featureId)
                    return Mathf.Max(1, f.requiredLevel);
            }
            return fallbackLevel;
        }

        public bool IsFeatureUnlocked(string featureId)
        {
            return IsFeatureUnlocked(featureId, out _, out _);
        }

        public bool IsFeatureUnlocked(string featureId, out int requiredLevel, out int remainingLevels)
        {
            requiredLevel = GetRequiredLevelForFeature(featureId, 1);
            remainingLevels = Mathf.Max(0, requiredLevel - CurrentLevel);
            if (UnlockService.Instance != null && UnlockService.Instance.TryGetEntry(featureId, out _))
            {
                return UnlockService.Instance.IsUnlocked(featureId);
            }
            return CurrentLevel >= requiredLevel;
        }

        public bool IsRegionUnlocked(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) return false;
            if (_unlockedRegionIds.Contains(regionId)) return true;

            RegionData data = GetRegionById(regionId);
            if (data != null && !data.requiresPurchase && CurrentLevel >= data.requiredLevel)
            {
                _unlockedRegionIds.Add(regionId);
                return true;
            }
            return false;
        }

        public RegionData GetRegionById(string regionId)
        {
            if (Config == null || Config.regions == null) return null;
            for (int i = 0; i < Config.regions.Count; i++)
            {
                if (Config.regions[i] != null && Config.regions[i].regionId == regionId)
                    return Config.regions[i];
            }
            return null;
        }

        public RegionLockVisualState GetRegionVisualState(RegionData region)
        {
            if (region == null) return RegionLockVisualState.Locked;
            if (IsRegionUnlocked(region.regionId)) return RegionLockVisualState.Open;

            int remainingLevels = region.requiredLevel - CurrentLevel;
            if (remainingLevels <= 5) return RegionLockVisualState.ComingSoon;
            return RegionLockVisualState.Locked;
        }

        public int GetUnlockedRegionCount()
        {
            int count = 0;
            if (Config == null || Config.regions == null) return 1;
            for (int i = 0; i < Config.regions.Count; i++)
            {
                if (Config.regions[i] != null && IsRegionUnlocked(Config.regions[i].regionId))
                    count++;
            }
            return Mathf.Max(1, count);
        }

        public List<RegionData> EvaluateAutoRegionUnlocks(int reachedLevel, bool grantRewards)
        {
            var newlyOpened = new List<RegionData>();
            if (Config == null || Config.regions == null) return newlyOpened;

            for (int i = 0; i < Config.regions.Count; i++)
            {
                RegionData r = Config.regions[i];
                if (r == null || r.requiresPurchase) continue;
                if (reachedLevel >= r.requiredLevel && !_unlockedRegionIds.Contains(r.regionId))
                {
                    _unlockedRegionIds.Add(r.regionId);
                    newlyOpened.Add(r);

                    if (grantRewards && EconomyManager.Instance != null)
                    {
                        if (r.unlockCashReward > 0) EconomyManager.Instance.AddMoney(r.unlockCashReward);
                        if (r.unlockGemReward > 0) EconomyManager.Instance.AddGems(r.unlockGemReward);
                    }
                }
            }

            if (newlyOpened.Count > 0)
                OnUnlocksChanged?.Invoke();

            return newlyOpened;
        }

        public List<string> ExportUnlockedRegionIds()
        {
            return new List<string>(_unlockedRegionIds);
        }

        public void LoadUnlockedRegions(List<string> savedIds)
        {
            _unlockedRegionIds.Clear();
            _unlockedRegionIds.Add("reg_kucuk_mahalle");
            if (savedIds != null)
            {
                for (int i = 0; i < savedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(savedIds[i]))
                        _unlockedRegionIds.Add(savedIds[i]);
                }
            }
            EvaluateAutoRegionUnlocks(CurrentLevel, grantRewards: false);
            OnUnlocksChanged?.Invoke();
        }

        public void ResetUnlocks()
        {
            _unlockedRegionIds.Clear();
            _unlockedRegionIds.Add("reg_kucuk_mahalle");
            ActiveRegionId = "reg_kucuk_mahalle";
            OnUnlocksChanged?.Invoke();
        }

        public bool TrySelectActiveRegion(string regionId)
        {
            if (string.IsNullOrEmpty(regionId) || !IsRegionUnlocked(regionId)) return false;
            if (ActiveRegionId == regionId) return false;
            ActiveRegionId = regionId;
            OnUnlocksChanged?.Invoke();
            return true;
        }

        public void LoadActiveRegion(string savedRegionId)
        {
            ActiveRegionId = (!string.IsNullOrEmpty(savedRegionId) && IsRegionUnlocked(savedRegionId))
                ? savedRegionId
                : "reg_kucuk_mahalle";
            OnUnlocksChanged?.Invoke();
        }
    }
}
