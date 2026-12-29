using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;
using CourierEmpire.World;

namespace CourierEmpire.Progression
{
    /// <summary>
    /// Her bolgenin kendine ozel gorev zincirini takip eder; tamamlanan gorevler
    /// para, XP ve elmas odulu verir.
    /// </summary>
    public class RegionQuestManager : MonoBehaviour
    {
        public static RegionQuestManager Instance { get; private set; }

        private readonly HashSet<string> _claimedQuestIds = new HashSet<string>();

        public event Action OnRegionQuestsChanged;

        private ProgressionConfig Config => PlayerLevelSystem.Instance != null
            ? PlayerLevelSystem.Instance.Config
            : null;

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

        public List<RegionQuestData> GetQuestsForRegion(string regionId)
        {
            var result = new List<RegionQuestData>();
            if (Config == null || Config.regionQuests == null) return result;
            for (int i = 0; i < Config.regionQuests.Count; i++)
            {
                var q = Config.regionQuests[i];
                if (q != null && q.regionId == regionId)
                    result.Add(q);
            }
            return result;
        }

        public int ClaimedCount => _claimedQuestIds.Count;
        public bool IsClaimed(string questId) => _claimedQuestIds.Contains(questId);

        public double GetCurrentProgressValue(RegionQuestData quest)
        {
            if (quest == null) return 0;

            switch (quest.goalType)
            {
                case RegionQuestGoalType.DeliveriesCount:
                    return DeliveryManager.Instance != null ? DeliveryManager.Instance.CompletedDeliveriesCount : 0;
                case RegionQuestGoalType.TotalMoneyEarned:
                    return EconomyManager.Instance != null ? EconomyManager.Instance.TotalEarned : 0;
                case RegionQuestGoalType.OwnedVehiclesCount:
                    return FleetManager.Instance != null ? FleetManager.Instance.TotalOwnedVehicles : 1;
                case RegionQuestGoalType.HiredDriversCount:
                    return FleetManager.Instance != null ? FleetManager.Instance.HiredDrivers.Count : 1;
                case RegionQuestGoalType.OwnSpecificBusiness:
                {
                    bool bizOwned = BusinessManager.Instance != null && BusinessManager.Instance.IsBusinessOwned(quest.targetKey);
                    bool plotBuilt = BuildingConstructionManager.Instance != null && BuildingConstructionManager.Instance.IsConstructedByQuestKey(quest.targetKey);
                    return (bizOwned || plotBuilt) ? 1 : 0;
                }
                case RegionQuestGoalType.UpgradeSpecificBusiness:
                    return BusinessManager.Instance != null ? BusinessManager.Instance.GetBusinessLevel(quest.targetKey) : 0;
                case RegionQuestGoalType.VehicleSpeedOrFleetLevel:
                    return FleetManager.Instance != null
                        ? Mathf.Max(FleetManager.Instance.VehicleSpeedLevel, FleetManager.Instance.FleetLevel)
                        : 1;
                case RegionQuestGoalType.ReachPlayerLevel:
                    return PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
                default:
                    return 0;
            }
        }

        public bool IsCompleted(RegionQuestData quest)
        {
            if (quest == null) return false;
            return GetCurrentProgressValue(quest) >= quest.targetValue;
        }

        public bool CanClaim(RegionQuestData quest)
        {
            if (quest == null || IsClaimed(quest.questId)) return false;
            if (UnlockManager.Instance != null && !UnlockManager.Instance.IsRegionUnlocked(quest.regionId))
                return false;
            return IsCompleted(quest);
        }

        public int GetClaimableQuestCount()
        {
            if (Config == null || Config.regionQuests == null) return 0;
            int count = 0;
            for (int i = 0; i < Config.regionQuests.Count; i++)
            {
                if (CanClaim(Config.regionQuests[i])) count++;
            }
            return count;
        }

        public int GetPendingQuestCount()
        {
            if (Config == null || Config.regionQuests == null) return 0;
            int count = 0;
            for (int i = 0; i < Config.regionQuests.Count; i++)
            {
                RegionQuestData q = Config.regionQuests[i];
                if (q == null || IsClaimed(q.questId)) continue;
                if (UnlockManager.Instance != null && !UnlockManager.Instance.IsRegionUnlocked(q.regionId))
                    continue;
                count++;
            }
            return count;
        }

        public bool TryClaimQuest(string questId)
        {
            if (Config == null || Config.regionQuests == null) return false;
            RegionQuestData target = Config.regionQuests.Find(q => q != null && q.questId == questId);
            if (!CanClaim(target)) return false;

            _claimedQuestIds.Add(target.questId);

            if (EconomyManager.Instance != null)
            {
                if (target.cashReward > 0) EconomyManager.Instance.AddMoney(target.cashReward);
                if (target.gemReward > 0) EconomyManager.Instance.AddGems(target.gemReward);
            }

            AudioManager.Instance?.PlayCoin();
            ExperienceManager.Instance?.AwardQuestXp(target.xpReward);
            OnRegionQuestsChanged?.Invoke();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        public List<string> ExportClaimedIds()
        {
            return new List<string>(_claimedQuestIds);
        }

        public void LoadClaimedIds(List<string> savedIds)
        {
            _claimedQuestIds.Clear();
            if (savedIds != null)
            {
                for (int i = 0; i < savedIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(savedIds[i]))
                        _claimedQuestIds.Add(savedIds[i]);
                }
            }
            OnRegionQuestsChanged?.Invoke();
        }

        public void ResetQuests()
        {
            _claimedQuestIds.Clear();
            OnRegionQuestsChanged?.Invoke();
        }
    }
}
