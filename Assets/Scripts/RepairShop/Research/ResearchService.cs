using System;
using UnityEngine;
using CourierEmpire.Economy;

namespace CourierEmpire.RepairShop.Research
{
    /// <summary>
    /// Atolye merkezli Ar-Ge servisi: dal-dislama, max dugum butcesi, sureli arastirma ve ucretli sifirlama.
    /// </summary>
    public class ResearchService : MonoBehaviour
    {
        public static ResearchService Instance { get; private set; }

        [SerializeField] private ResearchConfigSO config;
        private readonly ResearchStatePOCO _state = new ResearchStatePOCO();

        public ResearchConfigSO Config => config;
        public ResearchStatePOCO State => _state;
        public bool HasActiveResearch => _state.activeJob != null && !string.IsNullOrEmpty(_state.activeJob.nodeId);

        public event Action OnResearchChanged;
        public event Action<string> OnResearchCompleted;
        public event Action OnResearchReset;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (config == null)
                config = Resources.Load<ResearchConfigSO>("Configs/DefaultResearchConfig")
                    ?? ResearchConfigSO.CreateDefaultRuntime();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!HasActiveResearch) return;
            _state.activeJob.remainingSeconds -= Time.deltaTime;
            if (_state.activeJob.remainingSeconds <= 0f)
            {
                CompleteActiveResearch();
            }
        }

        public bool IsNodeCompleted(string nodeId) => _state.completedNodeIds.Contains(nodeId);

        public bool CanStartResearch(string nodeId, out string failReasonKey)
        {
            failReasonKey = string.Empty;
            if (HasActiveResearch) return false;
            var node = FindNode(nodeId);
            if (node == null || IsNodeCompleted(nodeId)) return false;

            if (_state.completedNodeIds.Count >= config.maxTotalNodes)
            {
                failReasonKey = "res.err.limit";
                return false;
            }
            if (RepairShopManager.Instance != null && RepairShopManager.Instance.ShopLevel < node.requiredWorkshopLevel)
                return false;
            if (!string.IsNullOrEmpty(node.prerequisiteNodeId) && !IsNodeCompleted(node.prerequisiteNodeId))
                return false;
            if (!string.IsNullOrEmpty(node.exclusiveGroupId) && IsExclusiveGroupUsed(node.exclusiveGroupId))
            {
                failReasonKey = "res.err.exclusive";
                return false;
            }
            if (EconomyManager.Instance == null || !EconomyManager.Instance.CanAfford(node.costCash))
                return false;

            return true;
        }

        public bool TryStartResearch(string nodeId, out string failReasonKey)
        {
            if (!CanStartResearch(nodeId, out failReasonKey)) return false;
            var node = FindNode(nodeId);
            if (!EconomyManager.Instance.SpendMoney(node.costCash)) return false;

            _state.activeJob = new ActiveResearchJob
            {
                nodeId = node.nodeId,
                totalSeconds = node.durationSeconds,
                remainingSeconds = node.durationSeconds
            };
            OnResearchChanged?.Invoke();
            return true;
        }

        public bool TryResetTree()
        {
            if (_state.completedNodeIds.Count == 0 && !HasActiveResearch) return false;
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(config.respecCost)) return false;

            _state.completedNodeIds.Clear();
            _state.activeJob = new ActiveResearchJob();
            OnResearchReset?.Invoke();
            OnResearchChanged?.Invoke();
            return true;
        }

        public float GetBranchTotalBonus(ResearchBranch branch)
        {
            float sum = 0f;
            for (int i = 0; i < _state.completedNodeIds.Count; i++)
            {
                var n = FindNode(_state.completedNodeIds[i]);
                if (n != null && n.branch == branch) sum += n.bonusValue;
            }
            return sum;
        }

        public void CompleteActiveResearch()
        {
            if (!HasActiveResearch) return;
            string doneId = _state.activeJob.nodeId;
            _state.activeJob = new ActiveResearchJob();
            if (!_state.completedNodeIds.Contains(doneId))
                _state.completedNodeIds.Add(doneId);

            OnResearchCompleted?.Invoke(doneId);
            OnResearchChanged?.Invoke();
        }

        private bool IsExclusiveGroupUsed(string groupId)
        {
            for (int i = 0; i < _state.completedNodeIds.Count; i++)
            {
                var n = FindNode(_state.completedNodeIds[i]);
                if (n != null && n.exclusiveGroupId == groupId) return true;
            }
            return false;
        }

        private ResearchNodeDef FindNode(string nodeId)
        {
            for (int i = 0; i < config.nodes.Count; i++)
                if (config.nodes[i].nodeId == nodeId) return config.nodes[i];
            return null;
        }
    }
}
