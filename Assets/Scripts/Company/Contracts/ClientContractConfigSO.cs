using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Employees.Roster;

namespace CourierEmpire.Company.Contracts
{
    [Serializable]
    public class ClientCompanyDef
    {
        public string clientId;
        public string nameLocKey;
        public string typeLocKey;
        public CargoCategory preferredCargo;
        public int specialOrderUnlockLevel = 3;
        public int xpPerLevel = 100;
    }

    [Serializable]
    public class ContractTemplateDef
    {
        public string templateId;
        public ContractRiskTier riskTier;
        public int requiredDeliveries = 6;
        public float durationSeconds = 900f;
        public double baseRewardCash = 4500;
        public double penaltyCash = 0;
        public float minSatisfaction = 50f;
        public int minWorkshopLevel = 1;
        public bool requiresStaffTrait = false;
        public StaffTrait requiredTrait = StaffTrait.Careful;
        public float repGain = 2.5f;
        public float repLoss = 3.0f;
        public int relationshipXpReward = 45;
    }

    /// <summary>
    /// Musteri sirketleri ve sozlesme seceneklerinin veri odakli konfigurasyonu (Remote Config uyumlu).
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultClientContractConfig", menuName = "Courier Empire/Client Contract Config")]
    public class ClientContractConfigSO : ScriptableObject
    {
        public List<ClientCompanyDef> clients = new List<ClientCompanyDef>();
        public List<ContractTemplateDef> templates = new List<ContractTemplateDef>();

        public static ClientContractConfigSO CreateDefaultRuntime()
        {
            var cfg = CreateInstance<ClientContractConfigSO>();
            cfg.clients = new List<ClientCompanyDef>
            {
                new ClientCompanyDef { clientId = "cl_market",   nameLocKey = "client.market.name",   typeLocKey = "client.type.retail",     preferredCargo = CargoCategory.Standard,  specialOrderUnlockLevel = 2 },
                new ClientCompanyDef { clientId = "cl_medical",  nameLocKey = "client.medical.name",  typeLocKey = "client.type.healthcare", preferredCargo = CargoCategory.ColdChain, specialOrderUnlockLevel = 3 },
                new ClientCompanyDef { clientId = "cl_industry", nameLocKey = "client.industry.name", typeLocKey = "client.type.industrial", preferredCargo = CargoCategory.Heavy,     specialOrderUnlockLevel = 3 }
            };
            cfg.templates = new List<ContractTemplateDef>
            {
                new ContractTemplateDef { templateId = "tpl_low",      riskTier = ContractRiskTier.LowRisk,  requiredDeliveries = 4,  durationSeconds = 1200f, baseRewardCash = 2600,  penaltyCash = 0,    minSatisfaction = 40f, minWorkshopLevel = 1, requiresStaffTrait = false, repGain = 1.5f, repLoss = 0.5f, relationshipXpReward = 35 },
                new ContractTemplateDef { templateId = "tpl_balanced", riskTier = ContractRiskTier.Balanced, requiredDeliveries = 7,  durationSeconds = 900f,  baseRewardCash = 5800,  penaltyCash = 900,  minSatisfaction = 55f, minWorkshopLevel = 1, requiresStaffTrait = false, repGain = 3.0f, repLoss = 2.0f, relationshipXpReward = 55 },
                new ContractTemplateDef { templateId = "tpl_high",     riskTier = ContractRiskTier.HighRisk, requiredDeliveries = 11, durationSeconds = 720f,  baseRewardCash = 12500, penaltyCash = 3200, minSatisfaction = 65f, minWorkshopLevel = 2, requiresStaffTrait = true,  requiredTrait = StaffTrait.Careful, repGain = 5.5f, repLoss = 4.5f, relationshipXpReward = 90 }
            };
            return cfg;
        }
    }
}
