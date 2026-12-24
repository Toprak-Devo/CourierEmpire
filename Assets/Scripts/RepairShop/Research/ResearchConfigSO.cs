using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.RepairShop.Research
{
    [Serializable]
    public class ResearchNodeDef
    {
        public string nodeId;
        public string nameLocKey;
        public ResearchBranch branch;
        public int tier = 1;
        public string prerequisiteNodeId;
        public string exclusiveGroupId;
        public int requiredWorkshopLevel = 1;
        public double costCash = 2500;
        public float durationSeconds = 45f;
        public float bonusValue = 0.08f;
    }

    /// <summary>
    /// Hiz / Kalite / Hacim Ar-Ge agaci konfigurasyonu ve dal-dislama kurallari (Remote Config uyumlu).
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultResearchConfig", menuName = "Courier Empire/Research Config")]
    public class ResearchConfigSO : ScriptableObject
    {
        public int maxTotalNodes = 5;
        public double respecCost = 15000;
        public List<ResearchNodeDef> nodes = new List<ResearchNodeDef>();

        public static ResearchConfigSO CreateDefaultRuntime()
        {
            var cfg = CreateInstance<ResearchConfigSO>();
            cfg.nodes = new List<ResearchNodeDef>
            {
                new ResearchNodeDef { nodeId = "res_speed_1",       nameLocKey = "res.speed.1",       branch = ResearchBranch.Speed,   tier = 1, requiredWorkshopLevel = 1, costCash = 3000,  durationSeconds = 30f,  bonusValue = 0.08f },
                new ResearchNodeDef { nodeId = "res_auto_dispatch", nameLocKey = "res.speed.auto",    branch = ResearchBranch.Speed,   tier = 2, prerequisiteNodeId = "res_speed_1",   requiredWorkshopLevel = 2, costCash = 9500,  durationSeconds = 60f,  bonusValue = 0.10f },
                new ResearchNodeDef { nodeId = "res_speed_cap",     nameLocKey = "res.speed.cap",     branch = ResearchBranch.Speed,   tier = 3, prerequisiteNodeId = "res_auto_dispatch", exclusiveGroupId = "capstone_choice", requiredWorkshopLevel = 3, costCash = 24000, durationSeconds = 120f, bonusValue = 0.22f },

                new ResearchNodeDef { nodeId = "res_qual_1",        nameLocKey = "res.qual.1",        branch = ResearchBranch.Quality, tier = 1, requiredWorkshopLevel = 1, costCash = 3200,  durationSeconds = 30f,  bonusValue = 0.07f },
                new ResearchNodeDef { nodeId = "res_qual_cap",      nameLocKey = "res.qual.cap",      branch = ResearchBranch.Quality, tier = 3, prerequisiteNodeId = "res_qual_1",    exclusiveGroupId = "capstone_choice", requiredWorkshopLevel = 3, costCash = 24000, durationSeconds = 120f, bonusValue = 0.20f },

                new ResearchNodeDef { nodeId = "res_vol_1",         nameLocKey = "res.vol.1",         branch = ResearchBranch.Volume,  tier = 1, requiredWorkshopLevel = 1, costCash = 3500,  durationSeconds = 35f,  bonusValue = 0.10f },
                new ResearchNodeDef { nodeId = "res_vol_cap",       nameLocKey = "res.vol.cap",       branch = ResearchBranch.Volume,  tier = 3, prerequisiteNodeId = "res_vol_1",     exclusiveGroupId = "capstone_choice", requiredWorkshopLevel = 3, costCash = 24000, durationSeconds = 120f, bonusValue = 0.25f }
            };
            return cfg;
        }
    }
}
