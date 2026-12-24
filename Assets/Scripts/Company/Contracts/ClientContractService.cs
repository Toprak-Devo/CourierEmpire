using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Employees.Roster;
using CourierEmpire.RepairShop;
using CourierEmpire.Simulation;

namespace CourierEmpire.Company.Contracts
{
    /// <summary>
    /// Veri odakli musteri sirket iliskilerini ve 3 kademeli uzun vadeli sozlesmeleri yonetir.
    /// Teslimat tamamlandiginda ilerler; sonuc memnuniyet/itibar ve musteri seviyesini etkiler.
    /// </summary>
    public class ClientContractService : MonoBehaviour
    {
        public static ClientContractService Instance { get; private set; }

        [SerializeField] private ClientContractConfigSO config;
        private readonly ClientContractStatePOCO _state = new ClientContractStatePOCO();
        private bool _subscribed;

        public ClientContractConfigSO Config => config;
        public ClientContractStatePOCO State => _state;

        public event Action OnContractsChanged;
        public event Action<string, bool> OnContractResolved;
        public event Action<string, int> OnClientRelationshipLevelUp;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (config == null)
                config = Resources.Load<ClientContractConfigSO>("Configs/DefaultClientContractConfig")
                    ?? ClientContractConfigSO.CreateDefaultRuntime();
        }

        private void Start()
        {
            if (!_subscribed && DeliveryManager.Instance != null)
            {
                DeliveryManager.Instance.OnOrderCompleted += HandleOrderCompleted;
                _subscribed = true;
            }
        }

        private void OnDestroy()
        {
            if (_subscribed && DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted -= HandleOrderCompleted;
            _subscribed = false;
            if (Instance == this) Instance = null;
        }

        public bool CanAcceptTemplate(ContractTemplateDef tpl, out string failReasonKey)
        {
            failReasonKey = string.Empty;
            if (tpl == null) return false;

            if (CompanySimulationManager.Instance != null && CompanySimulationManager.Instance.CustomerSatisfaction < tpl.minSatisfaction)
            {
                failReasonKey = "contract.req.satisfaction";
                return false;
            }
            if (RepairShopManager.Instance != null && RepairShopManager.Instance.ShopLevel < tpl.minWorkshopLevel)
            {
                failReasonKey = "contract.req.workshop";
                return false;
            }
            if (tpl.requiresStaffTrait && StaffRosterService.Instance != null && !StaffRosterService.Instance.HasTrait(tpl.requiredTrait))
            {
                failReasonKey = "contract.req.trait";
                return false;
            }
            return true;
        }

        public bool TryAcceptContract(string clientId, string templateId, out string failReasonKey)
        {
            failReasonKey = string.Empty;
            ClientCompanyDef client = FindClient(clientId);
            ContractTemplateDef tpl = FindTemplate(templateId);
            if (client == null || tpl == null) return false;
            if (!CanAcceptTemplate(tpl, out failReasonKey)) return false;

            var rel = GetOrCreateRel(clientId);
            bool isSpecial = rel.relationshipLevel >= client.specialOrderUnlockLevel;
            double bonusMult = 1.0 + (rel.relationshipLevel - 1) * 0.12 + (isSpecial ? 0.25 : 0.0);

            _state.activeContracts.Add(new ActiveClientContractState
            {
                contractId = $"{clientId}_{templateId}_{Guid.NewGuid().ToString("N").Substring(0, 6)}",
                clientId = clientId,
                riskTier = tpl.riskTier,
                deliveriesDone = 0,
                deliveriesRequired = tpl.requiredDeliveries,
                rewardCash = Math.Round(tpl.baseRewardCash * bonusMult),
                penaltyCash = tpl.penaltyCash,
                reputationDeltaOnSuccess = tpl.repGain,
                reputationDeltaOnFail = tpl.repLoss,
                remainingSeconds = tpl.durationSeconds,
                isSpecialOrder = isSpecial
            });

            OnContractsChanged?.Invoke();
            return true;
        }

        public void RegisterContractDeliveryProgress(int count = 1)
        {
            if (_state.activeContracts.Count == 0) return;
            for (int i = _state.activeContracts.Count - 1; i >= 0; i--)
            {
                var c = _state.activeContracts[i];
                c.deliveriesDone += count;
                if (c.deliveriesDone >= c.deliveriesRequired)
                    ResolveContract(i, success: true);
            }
            OnContractsChanged?.Invoke();
        }

        private void HandleOrderCompleted(DeliveryOrder _) => RegisterContractDeliveryProgress(1);

        private void ResolveContract(int index, bool success)
        {
            var c = _state.activeContracts[index];
            _state.activeContracts.RemoveAt(index);

            if (success)
            {
                EconomyManager.Instance?.AddMoney(c.rewardCash);
                GrantClientXp(c.clientId, c.isSpecialOrder ? 75 : 45);
            }
            else if (c.penaltyCash > 0)
            {
                EconomyManager.Instance?.SpendMoney(c.penaltyCash);
            }

            OnContractResolved?.Invoke(c.contractId, success);
        }

        private void GrantClientXp(string clientId, int xp)
        {
            var def = FindClient(clientId);
            var rel = GetOrCreateRel(clientId);
            rel.completedContracts++;
            rel.relationshipXp += xp;
            int req = def != null ? Mathf.Max(20, def.xpPerLevel) : 100;
            while (rel.relationshipXp >= req)
            {
                rel.relationshipXp -= req;
                rel.relationshipLevel++;
                OnClientRelationshipLevelUp?.Invoke(clientId, rel.relationshipLevel);
            }
        }

        private ClientRelationshipState GetOrCreateRel(string clientId)
        {
            for (int i = 0; i < _state.relationships.Count; i++)
                if (_state.relationships[i].clientId == clientId) return _state.relationships[i];
            var nr = new ClientRelationshipState { clientId = clientId, relationshipLevel = 1 };
            _state.relationships.Add(nr);
            return nr;
        }

        private ClientCompanyDef FindClient(string id)
        {
            for (int i = 0; i < config.clients.Count; i++)
                if (config.clients[i].clientId == id) return config.clients[i];
            return null;
        }

        private ContractTemplateDef FindTemplate(string id)
        {
            for (int i = 0; i < config.templates.Count; i++)
                if (config.templates[i].templateId == id) return config.templates[i];
            return null;
        }
    }
}
