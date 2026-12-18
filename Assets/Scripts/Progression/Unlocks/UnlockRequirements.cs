using System;
using UnityEngine;
using CourierEmpire.CarWash;
using CourierEmpire.Company;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.RepairShop;
using CourierEmpire.Simulation;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.Progression.Unlocks
{
    public enum UnlockLogicOperator
    {
        All = 0, // VE
        Any = 1  // VEYA
    }

    public enum UnlockConditionType
    {
        PlayerLevel = 0,
        Reputation = 1,
        Satisfaction = 2,
        SubsystemLevel = 3,
        QuestCompleted = 4,
        TotalInvestment = 5,
        DeliveryCount = 6
    }

    public enum UnlockSubsystemKind
    {
        Fleet = 0,
        CarWash = 1,
        Warehouse = 2,
        RepairShop = 3
    }

    public readonly struct UnlockConditionProgress
    {
        public readonly double Current;
        public readonly double Target;
        public readonly float Normalized;
        public readonly string LocKey;
        public readonly string TargetId;
        public readonly bool IsMet;

        public UnlockConditionProgress(double current, double target, string locKey, string targetId = "")
        {
            Current = current < 0 ? 0 : current;
            Target = target <= 0 ? 1 : target;
            Normalized = Mathf.Clamp01((float)(Current / Target));
            LocKey = locKey;
            TargetId = targetId;
            IsMet = Current >= Target;
        }
    }

    public interface IUnlockCondition
    {
        bool IsMet();
        UnlockConditionProgress GetProgress();
    }

    [Serializable]
    public struct UnlockConditionSpec
    {
        public UnlockConditionType type;
        public UnlockSubsystemKind subsystem;
        public double targetValue;
        public string targetId;
    }

    public static class UnlockConditionFactory
    {
        public static IUnlockCondition Create(in UnlockConditionSpec spec)
        {
            switch (spec.type)
            {
                case UnlockConditionType.PlayerLevel:
                    return new PlayerLevelCondition(Math.Max(1, Math.Round(spec.targetValue)));
                case UnlockConditionType.Reputation:
                    return new ReputationCondition(Math.Max(1, spec.targetValue));
                case UnlockConditionType.Satisfaction:
                    return new SatisfactionCondition(Math.Max(1, spec.targetValue));
                case UnlockConditionType.SubsystemLevel:
                    return new SubsystemLevelCondition(spec.subsystem, Math.Max(1, Math.Round(spec.targetValue)));
                case UnlockConditionType.QuestCompleted:
                    return new QuestCompletedCondition(spec.targetId, Math.Max(1, Math.Round(spec.targetValue)));
                case UnlockConditionType.TotalInvestment:
                    return new TotalInvestmentCondition(Math.Max(1, Math.Round(spec.targetValue)));
                case UnlockConditionType.DeliveryCount:
                    return new DeliveryCountCondition(Math.Max(1, Math.Round(spec.targetValue)));
                default:
                    return new PlayerLevelCondition(1);
            }
        }
    }

    public sealed class PlayerLevelCondition : IUnlockCondition
    {
        private readonly double _target;
        public PlayerLevelCondition(double target) => _target = target;
        private static double Current => PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
        public bool IsMet() => Current >= _target;
        public UnlockConditionProgress GetProgress() => new UnlockConditionProgress(Current, _target, "cond.player_level");
    }

    public sealed class ReputationCondition : IUnlockCondition
    {
        private readonly double _target;
        public ReputationCondition(double target) => _target = target;
        private static double Current => CompanySimulationManager.Instance != null
            ? Math.Round(CompanySimulationManager.Instance.GetCompanyOverallReputation())
            : 0;
        public bool IsMet() => Current >= _target;
        public UnlockConditionProgress GetProgress() => new UnlockConditionProgress(Current, _target, "cond.reputation");
    }

    public sealed class SatisfactionCondition : IUnlockCondition
    {
        private readonly double _target;
        public SatisfactionCondition(double target) => _target = target;
        private static double Current => CompanySimulationManager.Instance != null
            ? Math.Round(CompanySimulationManager.Instance.CustomerSatisfaction)
            : 0;
        public bool IsMet() => Current >= _target;
        public UnlockConditionProgress GetProgress() => new UnlockConditionProgress(Current, _target, "cond.satisfaction");
    }

    public sealed class SubsystemLevelCondition : IUnlockCondition
    {
        private readonly UnlockSubsystemKind _kind;
        private readonly double _target;
        private readonly string _locKey;

        public SubsystemLevelCondition(UnlockSubsystemKind kind, double target)
        {
            _kind = kind;
            _target = target;
            switch (kind)
            {
                case UnlockSubsystemKind.CarWash: _locKey = "cond.subsystem.carwash"; break;
                case UnlockSubsystemKind.Warehouse: _locKey = "cond.subsystem.warehouse"; break;
                case UnlockSubsystemKind.RepairShop: _locKey = "cond.subsystem.repairshop"; break;
                default: _locKey = "cond.subsystem.fleet"; break;
            }
        }

        private double GetCurrentLevel()
        {
            switch (_kind)
            {
                case UnlockSubsystemKind.Fleet:
                    return FleetManager.Instance != null ? FleetManager.Instance.FleetLevel : 1;
                case UnlockSubsystemKind.CarWash:
                    return CarWashManager.Instance != null ? CarWashManager.Instance.BuildingLevel : 0;
                case UnlockSubsystemKind.Warehouse:
                    return WarehouseManager.Instance != null ? WarehouseManager.Instance.WarehouseLevel : 1;
                case UnlockSubsystemKind.RepairShop:
                    return RepairShopManager.Instance != null && RepairShopManager.Instance.IsOwned
                        ? RepairShopManager.Instance.ShopLevel
                        : 0;
                default:
                    return 0;
            }
        }

        public bool IsMet() => GetCurrentLevel() >= _target;
        public UnlockConditionProgress GetProgress() => new UnlockConditionProgress(GetCurrentLevel(), _target, _locKey);
    }

    public sealed class QuestCompletedCondition : IUnlockCondition
    {
        private readonly string _questId;
        private readonly double _target;

        public QuestCompletedCondition(string questId, double target)
        {
            _questId = questId ?? string.Empty;
            _target = string.IsNullOrEmpty(_questId) ? target : 1;
        }

        private double GetCurrent()
        {
            if (!string.IsNullOrEmpty(_questId))
            {
                if (RegionQuestManager.Instance != null && RegionQuestManager.Instance.IsClaimed(_questId))
                    return 1;
                if (RetentionAndEventsManager.Instance != null)
                {
                    var goals = RetentionAndEventsManager.Instance.Goals;
                    for (int i = 0; i < goals.Count; i++)
                    {
                        if (goals[i] != null && goals[i].goalId == _questId && goals[i].isClaimed)
                            return 1;
                    }
                }
                return 0;
            }

            int total = 0;
            if (OperationsManager.Instance != null)
                total += Math.Max(0, OperationsManager.Instance.CurrentQuestIndex);
            if (RegionQuestManager.Instance != null)
                total += RegionQuestManager.Instance.ClaimedCount;
            if (RetentionAndEventsManager.Instance != null)
            {
                var goals = RetentionAndEventsManager.Instance.Goals;
                for (int i = 0; i < goals.Count; i++)
                {
                    if (goals[i] != null && goals[i].isClaimed) total++;
                }
            }
            return total;
        }

        public bool IsMet() => GetCurrent() >= _target;

        public UnlockConditionProgress GetProgress()
        {
            string key = string.IsNullOrEmpty(_questId) ? "cond.quest_count" : "cond.quest_id";
            return new UnlockConditionProgress(GetCurrent(), _target, key, _questId);
        }
    }

    public sealed class TotalInvestmentCondition : IUnlockCondition
    {
        private readonly double _target;
        public TotalInvestmentCondition(double target) => _target = target;
        private static double Current => EconomyManager.Instance != null ? Math.Round(EconomyManager.Instance.TotalSpent) : 0;
        public bool IsMet() => Current >= _target;
        public UnlockConditionProgress GetProgress() => new UnlockConditionProgress(Current, _target, "cond.total_investment");
    }

    public sealed class DeliveryCountCondition : IUnlockCondition
    {
        private readonly double _target;
        public DeliveryCountCondition(double target) => _target = target;
        private static double Current => DeliveryManager.Instance != null ? DeliveryManager.Instance.CompletedDeliveriesCount : 0;
        public bool IsMet() => Current >= _target;
        public UnlockConditionProgress GetProgress() => new UnlockConditionProgress(Current, _target, "cond.deliveries");
    }
}
