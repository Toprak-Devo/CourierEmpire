using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.Simulation
{
    public enum InsuranceTier
    {
        None = 0,          // Sigortasiz: %0 kapsam
        Basic = 1,         // Temel: %50 kapsam
        Standard = 2,      // Standart: %75 kapsam
        Comprehensive = 3  // Kasko (Full): %95 kapsam
    }

    public enum DriverSpecialization
    {
        None = 0,
        Speedster = 1,          // Hiz +%10
        EcoDriver = 2,          // Yakit Tuketimi -%25
        CarefulHandler = 3,     // Hasar Riski -%60, Memnuniyet +
        ExpressSpecialist = 4   // Acil Teslimat Kazanci +%20
    }

    public enum ContractDurationType
    {
        Daily = 0,
        Weekly = 1,
        Monthly = 2
    }

    public enum ContractTier
    {
        LocalShop = 0,
        MarketChain = 1,
        CorporateEnterprise = 2
    }

    public enum GoalPeriod
    {
        Daily = 0,
        Weekly = 1
    }

    public enum GoalType
    {
        Deliveries = 0,
        UrgentDeliveries = 1,
        Revenue = 2,
        RegionMarketShare = 3,
        ContractsCompleted = 4,
        HighSatisfactionDeliveries = 5,
        DistinctRegionsDelivered = 6,
        VehicleRefuels = 7,
        VehicleUpgrades = 8,
        DistinctVehicleDeliveries = 9,
        CompanyReputationLevel = 10
    }

    public enum MarketEventType
    {
        None = 0,
        FuelPriceSpike = 1,      // Yakit fiyatlarinda artis
        HighOrderDemand = 2,     // Yogun siparis donemi
        MaintenanceDiscount = 3, // Arac bakim indirimi
        ShoppingCampaign = 5,    // Ozel alisveris kampanyasi
        RegionalSurge = 6,       // Bolgesel siparis yogunlugu
        CompetitorPromo = 7      // Rakip sirketin kampanya baslatmasi
    }

    [Serializable]
    public class RegionReputationRecord
    {
        public string regionId;
        public string regionNameTR;
        public float reputationScore = 55f;     // 0..100
        public float marketSharePercent = 2f;   // 0..100
        public int deliveriesCompleted;
        public int lateDeliveries;
        public double totalRevenue;
    }

    [Serializable]
    public class DeliveryContractRecord
    {
        public string contractId;
        public string clientName;
        public string regionId;
        public int tier;          // (int)ContractTier
        public int durationType;  // (int)ContractDurationType
        public int requiredDeliveries;
        public int completedDeliveries;
        public float minSatisfactionRequired = 65f;
        public double fixedPayout;
        public double perDeliveryBonus;
        public double penaltyAmount;
        public float remainingSeconds;
        public float totalDurationSeconds;
        public bool isActive;
        public bool isCorporate;
        public bool isSeasonal;
        public int requiredMinTierIndex;
    }

    [Serializable]
    public class UrgentDeliveryOffer
    {
        public string offerId;
        public string clientName;
        public string regionId;
        public double reward;
        public float timeLimitSeconds = 45f;
        public float remainingSeconds = 45f;
        public float satisfactionBonus = 2.5f;
        public float penaltyOnExpire = 5.5f;
        public bool isAccepted;
    }

    [Serializable]
    public class CompetitorRegionShare
    {
        public string regionId;
        public float sharePercent;
    }

    [Serializable]
    public class CompetitorCompanyRecord
    {
        public string competitorId;
        public string companyName;
        public int fleetSize = 3;
        public float serviceQuality = 70f;     // 0..100
        public float pricingIndex = 1.0f;      // 0.85..1.25
        public float deliverySpeedScore = 68f; // 0..100
        public double cashReserve = 12000;
        public float activeCampaignTimer = 0f;
        public List<CompetitorRegionShare> regionShares = new List<CompetitorRegionShare>();
    }

    [Serializable]
    public class TimedGoalRecord
    {
        public string goalId;
        public string titleTR;
        public string descriptionTR;
        public int period;     // (int)GoalPeriod
        public int goalType;   // (int)GoalType
        public double targetValue;
        public double currentValue;
        public double cashReward;
        public int xpReward;
        public int gemReward;
        public bool isClaimed;
    }

    [Serializable]
    public class AchievementRecord
    {
        public string achievementId;
        public string titleTR;
        public string descriptionTR;
        public double targetValue;
        public double currentValue;
        public double cashReward;
        public int gemReward;
        public int xpReward;
        public bool isUnlocked;
        public bool isClaimed;
    }

    [Serializable]
    public class ActiveMarketEvent
    {
        public int eventType; // (int)MarketEventType
        public string titleTR = "Normal Piyasa";
        public string descriptionTR = "Piyasa koşulları dengeli seyrediyor.";
        public float remainingSeconds;
        public string targetRegionId = "";
        public float fuelPriceMultiplier = 1f;
        public float orderRewardMultiplier = 1f;
        public float maintenanceCostMultiplier = 1f;
        public float competitorAggressionMultiplier = 1f;
    }

    [Serializable]
    public class SeasonalEventRecord
    {
        public string eventId;
        public string titleTR;
        public string descriptionTR;
        public float remainingSeconds;
        public float orderDemandMultiplier = 1.25f;
        public float bonusXpMultiplier = 1.25f;
        public int targetDeliveries = 30;
        public int completedDeliveries = 0;
        public double rewardCash = 3500;
        public int rewardGems = 15;
        public bool isRewardClaimed;
    }

    [Serializable]
    public class RegionStatCounter
    {
        public string regionId;
        public int deliveries;
        public double revenue;
    }

    [Serializable]
    public class VehicleCategoryStatCounter
    {
        public string categoryName;
        public int deliveries;
    }

    [Serializable]
    public class CompanyHistoryStats
    {
        public int totalDeliveries;
        public int urgentDeliveriesCompleted;
        public int onTimeDeliveries;
        public int lateDeliveries;
        public int damagedDeliveries;
        public float totalFuelLitresUsed;
        public double totalFuelExpenses;
        public double totalInsuranceExpenses;
        public double totalInsuranceSaved;
        public double totalContractIncome;
        public double totalContractPenalties;
        public double totalPlaySeconds;
        public int managedDaysCount = 1;
        public string bestDriverName = "-";
        public int bestDriverDeliveries;
        public List<RegionStatCounter> regionCounters = new List<RegionStatCounter>();
        public List<VehicleCategoryStatCounter> vehicleCategoryCounters = new List<VehicleCategoryStatCounter>();
        public List<float> satisfactionHistory = new List<float>(); // Son 12 kayit
        public List<double> profitHistory = new List<double>();     // Son 7 kayit
    }

    [Serializable]
    public class OfflineReportData
    {
        public double elapsedSeconds;
        public int completedDeliveries;
        public int cancelledOrders;
        public double grossRevenue;
        public double fuelExpense;
        public double salaryExpense;
        public double maintenanceExpense;
        public double insuranceExpense;
        public double netProfit;
        public float averageSatisfaction;
        public string summaryNote;
    }

    [Serializable]
    public class SimulationSaveData
    {
        public bool initialized;
        public float customerSatisfaction = 82f;
        public float currentFuelPricePerLitre = 38f;
        public long lastDailyGoalsUtcDay = 0;
        public long lastWeeklyGoalsUtcWeek = 0;
        public int completedContractsCount = 0;
        public int completedCorporateContractsCount = 0;
        public float weeklyBaselineMaxShare = 0f;

        public List<RegionReputationRecord> regionReputations = new List<RegionReputationRecord>();
        public List<DeliveryContractRecord> availableContracts = new List<DeliveryContractRecord>();
        public List<DeliveryContractRecord> activeContracts = new List<DeliveryContractRecord>();
        public List<UrgentDeliveryOffer> urgentOffers = new List<UrgentDeliveryOffer>();
        public List<CompetitorCompanyRecord> competitors = new List<CompetitorCompanyRecord>();
        public List<TimedGoalRecord> goals = new List<TimedGoalRecord>();
        public List<string> dailyDeliveredRegionIds = new List<string>();
        public List<string> weeklyDeliveredVehicleIds = new List<string>();
        public List<string> claimedGoalHistoryIds = new List<string>();
        public List<AchievementRecord> achievements = new List<AchievementRecord>();
        public ActiveMarketEvent activeMarketEvent = new ActiveMarketEvent();
        public SeasonalEventRecord activeSeasonalEvent = new SeasonalEventRecord();
        public int seasonalIndex = 0;
        public CompanyHistoryStats history = new CompanyHistoryStats();
    }
}
