using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.Simulation.League
{
    [Serializable]
    public class AiRivalDef
    {
        public string rivalId;
        public string nameLocKey;
        public int baseWeeklyScore = 100;
        public float difficultyWeight = 1.0f;
    }

    [Serializable]
    public class AchievementDef
    {
        public string achievementId;
        public string titleLocKey;
        public int targetDeliveries;
        public double rewardCash;
    }

    [Serializable]
    public class CollectionItemDef
    {
        public string itemId;
        public string titleLocKey;
        public bool isCargoType;
    }

    /// <summary>
    /// Sunucusuz AI rakip ligi, basarim ve koleksiyon albumu dengesi (Remote Config uyumlu).
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultLeagueConfig", menuName = "Courier Empire/League & Collection Config")]
    public class LeagueAndCollectionConfigSO : ScriptableObject
    {
        public float leagueDifficultyMultiplier = 1.0f;
        public double firstPlaceRewardCash = 18000;
        public double topThreeRewardCash = 7500;
        public List<AiRivalDef> rivals = new List<AiRivalDef>();
        public List<AchievementDef> achievements = new List<AchievementDef>();
        public List<CollectionItemDef> collectionItems = new List<CollectionItemDef>();

        public static LeagueAndCollectionConfigSO CreateDefaultRuntime()
        {
            var cfg = CreateInstance<LeagueAndCollectionConfigSO>();
            cfg.rivals = new List<AiRivalDef>
            {
                new AiRivalDef { rivalId = "ai_hizli",   nameLocKey = "rival.hizli",   baseWeeklyScore = 90,  difficultyWeight = 0.85f },
                new AiRivalDef { rivalId = "ai_express", nameLocKey = "rival.express", baseWeeklyScore = 140, difficultyWeight = 1.00f },
                new AiRivalDef { rivalId = "ai_atlas",   nameLocKey = "rival.atlas",   baseWeeklyScore = 190, difficultyWeight = 1.15f },
                new AiRivalDef { rivalId = "ai_titan",   nameLocKey = "rival.titan",   baseWeeklyScore = 240, difficultyWeight = 1.30f }
            };
            cfg.achievements = new List<AchievementDef>
            {
                new AchievementDef { achievementId = "ach_del_10",  titleLocKey = "ach.del10",  targetDeliveries = 10,  rewardCash = 1500 },
                new AchievementDef { achievementId = "ach_del_50",  titleLocKey = "ach.del50",  targetDeliveries = 50,  rewardCash = 6000 },
                new AchievementDef { achievementId = "ach_del_150", titleLocKey = "ach.del150", targetDeliveries = 150, rewardCash = 18000 }
            };
            cfg.collectionItems = new List<CollectionItemDef>
            {
                new CollectionItemDef { itemId = "col_moto",   titleLocKey = "veh.moto",     isCargoType = false },
                new CollectionItemDef { itemId = "col_van",    titleLocKey = "veh.van",      isCargoType = false },
                new CollectionItemDef { itemId = "col_cold",   titleLocKey = "cargo.cold",   isCargoType = true },
                new CollectionItemDef { itemId = "col_heavy",  titleLocKey = "cargo.heavy",  isCargoType = true }
            };
            return cfg;
        }
    }
}
