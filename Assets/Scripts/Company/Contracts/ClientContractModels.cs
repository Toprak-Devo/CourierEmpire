using System;
using System.Collections.Generic;

namespace CourierEmpire.Company.Contracts
{
    public enum ContractRiskTier
    {
        LowRisk = 0,
        Balanced = 1,
        HighRisk = 2
    }

    public enum CargoCategory
    {
        Standard = 0,
        Fragile = 1,
        ColdChain = 2,
        Heavy = 3
    }

    [Serializable]
    public class ClientRelationshipState
    {
        public string clientId;
        public int relationshipLevel = 1;
        public int relationshipXp = 0;
        public int completedContracts = 0;
    }

    [Serializable]
    public class ActiveClientContractState
    {
        public string contractId;
        public string clientId;
        public ContractRiskTier riskTier;
        public int deliveriesDone;
        public int deliveriesRequired;
        public double rewardCash;
        public double penaltyCash;
        public float reputationDeltaOnSuccess;
        public float reputationDeltaOnFail;
        public float remainingSeconds;
        public bool isSpecialOrder;
    }

    /// <summary>
    /// Musteri iliskileri ve uzun vadeli sozlesme durumunu mevcut kayittan ayri tutan POCO sinifi.
    /// </summary>
    [Serializable]
    public class ClientContractStatePOCO
    {
        // TODO(SAVE): Persist ClientContractStatePOCO via SaveManager when save migration is approved.
        public List<ClientRelationshipState> relationships = new List<ClientRelationshipState>();
        public List<ActiveClientContractState> activeContracts = new List<ActiveClientContractState>();
    }
}
