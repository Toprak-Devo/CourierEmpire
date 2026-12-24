using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.Regions.Franchise
{
    [Serializable]
    public class FranchiseCityDef
    {
        public string cityId;
        public string nameLocKey;
        public CitySpecialRule specialRule;
        public float ruleMultiplier = 1.15f;
        public int requiredBrandPoints = 0;
        public Color themeTint = Color.white;
        public List<CityStoryLine> storyDialogues = new List<CityStoryLine>();
    }

    /// <summary>
    /// Prestige / Franchise esigi, marka puani formulu, sehir kurallari ve hikaye diyaloglari (Remote Config uyumlu).
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultFranchiseConfig", menuName = "Courier Empire/Franchise Config")]
    public class FranchiseConfigSO : ScriptableObject
    {
        public int minPlayerLevelForPrestige = 15;
        public double cashDivisorPerBrandPoint = 25000;
        public float permanentIncomeBonusPerLevel = 0.12f;
        public int brandPointCostPerBonusLevel = 3;
        public List<FranchiseCityDef> cities = new List<FranchiseCityDef>();

        public static FranchiseConfigSO CreateDefaultRuntime()
        {
            var cfg = CreateInstance<FranchiseConfigSO>();
            cfg.cities = new List<FranchiseCityDef>
            {
                new FranchiseCityDef
                {
                    cityId = "city_starter",
                    nameLocKey = "city.starter.name",
                    specialRule = CitySpecialRule.Balanced,
                    ruleMultiplier = 1.0f,
                    requiredBrandPoints = 0,
                    themeTint = new Color(0.95f, 0.96f, 0.98f, 1f),
                    storyDialogues = new List<CityStoryLine>
                    {
                        new CityStoryLine { npcNameLocKey = "npc.kemal", lineLocKey = "story.starter.1" }
                    }
                },
                new FranchiseCityDef
                {
                    cityId = "city_port",
                    nameLocKey = "city.port.name",
                    specialRule = CitySpecialRule.PortBulkDelivery,
                    ruleMultiplier = 1.25f,
                    requiredBrandPoints = 4,
                    themeTint = new Color(0.82f, 0.93f, 0.98f, 1f),
                    storyDialogues = new List<CityStoryLine>
                    {
                        new CityStoryLine { npcNameLocKey = "npc.deniz", lineLocKey = "story.port.1" }
                    }
                },
                new FranchiseCityDef
                {
                    cityId = "city_mountain",
                    nameLocKey = "city.mountain.name",
                    specialRule = CitySpecialRule.MountainExtraWear,
                    ruleMultiplier = 1.35f,
                    requiredBrandPoints = 10,
                    themeTint = new Color(0.88f, 0.92f, 0.96f, 1f),
                    storyDialogues = new List<CityStoryLine>
                    {
                        new CityStoryLine { npcNameLocKey = "npc.demir", lineLocKey = "story.mountain.1" }
                    }
                }
            };
            return cfg;
        }
    }
}
