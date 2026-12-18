using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Save;

namespace CourierEmpire.Progression
{
    public sealed class LevelUpEventArgs
    {
        public int OldLevel;
        public int NewLevel;
        public double CashReward;
        public int GemReward;
        public CareerRankData OldRank;
        public CareerRankData NewRank;
        public bool RankPromoted;
        public List<FeatureUnlockData> NewlyUnlockedFeatures = new List<FeatureUnlockData>();
        public List<RegionData> NewlyUnlockedRegions = new List<RegionData>();
    }

    public static class CareerRankManager
    {
        public static CareerRankData GetRankForLevel(int level, ProgressionConfig config)
        {
            if (config == null || config.careerRanks == null || config.careerRanks.Count == 0)
            {
                return new CareerRankData { minLevel = 1, titleTR = "Yeni Kurulmuş Şirket", badgeCode = "I" };
            }

            CareerRankData best = config.careerRanks[0];
            for (int i = 0; i < config.careerRanks.Count; i++)
            {
                CareerRankData r = config.careerRanks[i];
                if (r != null && level >= r.minLevel && r.minLevel >= best.minLevel)
                {
                    best = r;
                }
            }
            return best;
        }
    }

    /// <summary>
    /// Oyuncunun para sisteminden bagimsiz Level, XP ve Kariyer Unvani sistemi.
    /// </summary>
    public class PlayerLevelSystem : MonoBehaviour
    {
        public static PlayerLevelSystem Instance { get; private set; }

        [Header("Merkezi Ilerleme Yapilandirmasi")]
        [SerializeField] private ProgressionConfig config;

        public ProgressionConfig Config
        {
            get
            {
                if (config == null)
                    config = ProgressionConfig.CreateDefaultRuntimeInstance();
                return config;
            }
        }

        public int CurrentLevel { get; private set; } = 1;
        public int CurrentXp { get; private set; }
        public long TotalXp { get; private set; }
        public int XpToNextLevel => Config.GetXpRequiredForLevel(CurrentLevel);
        public float NormalizedXpProgress => CurrentLevel >= Config.maxPlayerLevel
            ? 1f
            : Mathf.Clamp01((float)CurrentXp / Mathf.Max(1, XpToNextLevel));

        public CareerRankData CurrentRank => CareerRankManager.GetRankForLevel(CurrentLevel, Config);

        public event Action<int, int, int> OnXpChanged;         // (currentXp, xpToNext, level)
        public event Action<LevelUpEventArgs> OnLevelUp;

        public void SetConfig(ProgressionConfig newConfig)
        {
            if (newConfig != null) config = newConfig;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (config == null)
            {
                config = ProgressionConfig.CreateDefaultRuntimeInstance();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void AddXp(int amount, string sourceTag = "")
        {
            if (amount <= 0) return;

            TotalXp += amount;
            if (CurrentLevel >= Config.maxPlayerLevel)
            {
                CurrentXp = XpToNextLevel;
                OnXpChanged?.Invoke(CurrentXp, XpToNextLevel, CurrentLevel);
                return;
            }

            CurrentXp += amount;
            int oldLevel = CurrentLevel;
            CareerRankData oldRank = CareerRankManager.GetRankForLevel(oldLevel, Config);

            double totalCashReward = 0;
            int totalGemReward = 0;
            bool leveledUp = false;

            while (CurrentLevel < Config.maxPlayerLevel && CurrentXp >= XpToNextLevel)
            {
                CurrentXp -= XpToNextLevel;
                CurrentLevel++;
                leveledUp = true;

                totalCashReward += Config.GetLevelUpCashReward(CurrentLevel);
                totalGemReward += Config.GetLevelUpGemReward(CurrentLevel);
            }

            if (leveledUp)
            {
                var args = new LevelUpEventArgs
                {
                    OldLevel = oldLevel,
                    NewLevel = CurrentLevel,
                    CashReward = totalCashReward,
                    GemReward = totalGemReward,
                    OldRank = oldRank,
                    NewRank = CareerRankManager.GetRankForLevel(CurrentLevel, Config)
                };
                args.RankPromoted = args.OldRank == null || args.NewRank == null || args.OldRank.titleTR != args.NewRank.titleTR;

                // Yeni acilan ozellikleri topla
                for (int i = 0; i < Config.featureUnlocks.Count; i++)
                {
                    var f = Config.featureUnlocks[i];
                    if (f != null && f.requiredLevel > oldLevel && f.requiredLevel <= CurrentLevel)
                        args.NewlyUnlockedFeatures.Add(f);
                }

                // Yeni acilan bolgeleri ac ve odullerini ekle
                if (UnlockManager.Instance != null)
                {
                    var newlyOpened = UnlockManager.Instance.EvaluateAutoRegionUnlocks(CurrentLevel, grantRewards: true);
                    args.NewlyUnlockedRegions.AddRange(newlyOpened);
                }

                // Seviye atlama odulu
                if (EconomyManager.Instance != null)
                {
                    if (totalCashReward > 0) EconomyManager.Instance.AddMoney(totalCashReward);
                    if (totalGemReward > 0) EconomyManager.Instance.AddGems(totalGemReward);
                }

                AudioManager.Instance?.PlayUpgrade();
                OnLevelUp?.Invoke(args);
                SaveManager.Instance?.SaveGame();
            }

            OnXpChanged?.Invoke(CurrentXp, XpToNextLevel, CurrentLevel);
        }

        public void LoadState(int savedLevel, int savedXp, long savedTotalXp)
        {
            CurrentLevel = Mathf.Clamp(savedLevel, 1, Config.maxPlayerLevel);
            CurrentXp = Mathf.Clamp(savedXp, 0, Mathf.Max(0, XpToNextLevel - 1));
            TotalXp = Math.Max(0, savedTotalXp);
            OnXpChanged?.Invoke(CurrentXp, XpToNextLevel, CurrentLevel);
        }

        public void ResetProgress()
        {
            CurrentLevel = 1;
            CurrentXp = 0;
            TotalXp = 0;
            OnXpChanged?.Invoke(CurrentXp, XpToNextLevel, CurrentLevel);
        }
    }
}
