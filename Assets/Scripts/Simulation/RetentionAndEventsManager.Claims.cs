using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Save;
using CourierEmpire.UI;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Simulation
{
    public partial class RetentionAndEventsManager : MonoBehaviour
    {
        public bool TryClaimGoal(string goalId, out ClaimedRewardInfo rewardInfo)
        {
            rewardInfo = default;
            if (string.IsNullOrEmpty(goalId) || _claimedGoalHistoryIds.Contains(goalId)) return false;

            TimedGoalRecord g = _goals.Find(x => x.goalId == goalId);
            if (g == null || g.isClaimed || g.currentValue < g.targetValue) return false;

            g.isClaimed = true;
            _claimedGoalHistoryIds.Add(goalId);
            if (_claimedGoalHistoryIds.Count > 250)
                _claimedGoalHistoryIds.RemoveAt(0);

            if (EconomyManager.Instance != null)
            {
                if (g.cashReward > 0) EconomyManager.Instance.AddMoney(g.cashReward);
                if (g.gemReward > 0) EconomyManager.Instance.AddGems(g.gemReward);
            }
            if (g.xpReward > 0) PlayerLevelSystem.Instance?.AddXp(g.xpReward, "goal_reward");
            AudioManager.Instance?.PlayUpgrade();
            SaveManager.Instance?.SaveGame();

            rewardInfo = new ClaimedRewardInfo
            {
                Kind = RandomRewardKind.ComboCashAndGems,
                SourceTitle = g.period == (int)GoalPeriod.Daily ? "GÜNLÜK GÖREV TAMAM!" : "HAFTALIK GÖREV TAMAM!",
                HeadlineLabel = $"+₺{g.cashReward:N0}",
                DetailLabel = $"{g.titleTR} • +{g.gemReward} Elmas & +{g.xpReward} XP",
                CashAmount = g.cashReward,
                GemAmount = g.gemReward,
                XpAmount = g.xpReward,
                PrimaryNumericTarget = g.cashReward,
                PrimaryPrefix = "+₺",
                PrimarySuffix = ""
            };

            OnRetentionStateChanged?.Invoke();
            return true;
        }

        public int GetClaimableGoalsCount(GoalPeriod? periodFilter = null)
        {
            int count = 0;
            for (int i = 0; i < _goals.Count; i++)
            {
                var g = _goals[i];
                if (periodFilter.HasValue && g.period != (int)periodFilter.Value) continue;
                if (!g.isClaimed && !_claimedGoalHistoryIds.Contains(g.goalId) && g.currentValue >= g.targetValue)
                    count++;
            }
            return count;
        }

        public int GetPendingGoalsCount(GoalPeriod? periodFilter = null)
        {
            int count = 0;
            for (int i = 0; i < _goals.Count; i++)
            {
                var g = _goals[i];
                if (periodFilter.HasValue && g.period != (int)periodFilter.Value) continue;
                if (!g.isClaimed && !_claimedGoalHistoryIds.Contains(g.goalId))
                    count++;
            }
            return count;
        }

        public bool TryClaimAchievement(string achievementId, out ClaimedRewardInfo rewardInfo)
        {
            rewardInfo = default;
            AchievementRecord a = _achievements.Find(x => x.achievementId == achievementId);
            if (a == null || !a.isUnlocked || a.isClaimed) return false;

            a.isClaimed = true;
            if (EconomyManager.Instance != null)
            {
                if (a.cashReward > 0) EconomyManager.Instance.AddMoney(a.cashReward);
                if (a.gemReward > 0) EconomyManager.Instance.AddGems(a.gemReward);
            }
            if (a.xpReward > 0) PlayerLevelSystem.Instance?.AddXp(a.xpReward, "achievement_reward");
            AudioManager.Instance?.PlayUpgrade();

            rewardInfo = new ClaimedRewardInfo
            {
                Kind = RandomRewardKind.ComboCashAndGems,
                SourceTitle = "BAŞARIM KAZANILDI!",
                HeadlineLabel = $"+₺{a.cashReward:N0}",
                DetailLabel = $"{a.titleTR} • +{a.gemReward} Elmas & +{a.xpReward} XP",
                CashAmount = a.cashReward,
                GemAmount = a.gemReward,
                XpAmount = a.xpReward,
                PrimaryNumericTarget = a.cashReward,
                PrimaryPrefix = "+₺",
                PrimarySuffix = ""
            };

            OnRetentionStateChanged?.Invoke();
            return true;
        }

        public bool TryClaimSeasonalReward(out ClaimedRewardInfo rewardInfo)
        {
            rewardInfo = default;
            var s = _activeSeasonalEvent;
            if (s == null || s.isRewardClaimed || s.completedDeliveries < s.targetDeliveries) return false;

            s.isRewardClaimed = true;
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddMoney(s.rewardCash);
                EconomyManager.Instance.AddGems(s.rewardGems);
            }
            PlayerLevelSystem.Instance?.AddXp(220, "seasonal_event");
            AudioManager.Instance?.PlayUpgrade();

            rewardInfo = new ClaimedRewardInfo
            {
                Kind = RandomRewardKind.ComboCashAndGems,
                SourceTitle = "SEZON ETKİNLİĞİ ÖDÜLÜ!",
                HeadlineLabel = $"+₺{s.rewardCash:N0}",
                DetailLabel = $"{s.titleTR} • +{s.rewardGems} Elmas & +220 XP",
                CashAmount = s.rewardCash,
                GemAmount = s.rewardGems,
                XpAmount = 220,
                PrimaryNumericTarget = s.rewardCash,
                PrimaryPrefix = "+₺",
                PrimarySuffix = ""
            };

            OnRetentionStateChanged?.Invoke();
            return true;
        }

        public int GetReadyToClaimCount()
        {
            int count = 0;
            for (int i = 0; i < _goals.Count; i++)
            {
                if (!_goals[i].isClaimed && _goals[i].currentValue >= _goals[i].targetValue) count++;
            }
            for (int i = 0; i < _achievements.Count; i++)
            {
                if (_achievements[i].isUnlocked && !_achievements[i].isClaimed) count++;
            }
            if (_activeSeasonalEvent != null && !_activeSeasonalEvent.isRewardClaimed &&
                _activeSeasonalEvent.completedDeliveries >= _activeSeasonalEvent.targetDeliveries)
            {
                count++;
            }
            return count;
        }

        public int GetUnlockedAchievementCount()
        {
            int count = 0;
            for (int i = 0; i < _achievements.Count; i++)
            {
                if (_achievements[i].isUnlocked) count++;
            }
            return count;
        }

    }
}
