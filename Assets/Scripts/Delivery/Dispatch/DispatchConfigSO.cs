using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Company.Contracts;
using CourierEmpire.Employees.Roster;

namespace CourierEmpire.Delivery.Dispatch
{
    [Serializable]
    public class DispatchTemplateDef
    {
        public string titleLocKey;
        public CargoCategory cargo;
        public StaffTrait idealTrait;
        public double baseReward = 1400;
        public float matchBonusMultiplier = 1.45f;
        public float lifetimeSeconds = 20f;
    }

    /// <summary>
    /// Hafif aktif sevkiyat (Dispatch) denge ayarlari (Remote Config uyumlu).
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultDispatchConfig", menuName = "Courier Empire/Dispatch Config")]
    public class DispatchConfigSO : ScriptableObject
    {
        public float spawnIntervalSeconds = 55f;
        public int maxSimultaneousOrders = 2;
        public string autoDispatchResearchNodeId = "res_auto_dispatch";
        public float autoDispatchEfficiency = 1.0f;
        public List<DispatchTemplateDef> templates = new List<DispatchTemplateDef>();

        public static DispatchConfigSO CreateDefaultRuntime()
        {
            var cfg = CreateInstance<DispatchConfigSO>();
            cfg.templates = new List<DispatchTemplateDef>
            {
                new DispatchTemplateDef { titleLocKey = "dispatch.express", cargo = CargoCategory.Standard,  idealTrait = StaffTrait.Speedster, baseReward = 1200, matchBonusMultiplier = 1.45f, lifetimeSeconds = 20f },
                new DispatchTemplateDef { titleLocKey = "dispatch.fragile", cargo = CargoCategory.Fragile,   idealTrait = StaffTrait.Careful,   baseReward = 1650, matchBonusMultiplier = 1.50f, lifetimeSeconds = 18f },
                new DispatchTemplateDef { titleLocKey = "dispatch.cold",    cargo = CargoCategory.ColdChain, idealTrait = StaffTrait.Speedster, baseReward = 2100, matchBonusMultiplier = 1.55f, lifetimeSeconds = 16f }
            };
            return cfg;
        }
    }
}
