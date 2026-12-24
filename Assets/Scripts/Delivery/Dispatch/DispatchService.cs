using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Employees.Roster;
using CourierEmpire.RepairShop.Research;

namespace CourierEmpire.Delivery.Dispatch
{
    /// <summary>
    /// Harita uzerinde kisa sureli (15-20sn) acil siparisler uretir.
    /// Manuel dogru eslesme bonus verir; arastirmayla oto-atama acilir; kacirilirsa ceza yoktur (idle korunur).
    /// </summary>
    public class DispatchService : MonoBehaviour
    {
        public static DispatchService Instance { get; private set; }

        [SerializeField] private DispatchConfigSO config;
        private readonly DispatchStatePOCO _state = new DispatchStatePOCO();
        private readonly List<UrgentDispatchOrder> _activeOrders = new List<UrgentDispatchOrder>(4);
        private float _spawnTimer;

        public IReadOnlyList<UrgentDispatchOrder> ActiveOrders => _activeOrders;
        public DispatchStatePOCO State => _state;

        public event Action OnDispatchOrdersChanged;
        public event Action<string, double, bool> OnDispatchResolved;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (config == null)
                config = Resources.Load<DispatchConfigSO>("Configs/DefaultDispatchConfig")
                    ?? DispatchConfigSO.CreateDefaultRuntime();

            _spawnTimer = 12f;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _spawnTimer -= dt;
            if (_spawnTimer <= 0f)
            {
                _spawnTimer = config.spawnIntervalSeconds;
                SpawnOrderIfSpace();
            }

            bool changed = false;
            bool autoUnlocked = IsAutoDispatchUnlocked();

            for (int i = _activeOrders.Count - 1; i >= 0; i--)
            {
                var o = _activeOrders[i];
                o.remainingSeconds -= dt;
                if (o.remainingSeconds <= 0f)
                {
                    _activeOrders.RemoveAt(i);
                    changed = true;
                    if (autoUnlocked)
                    {
                        double autoPay = Math.Round(o.baseReward * config.autoDispatchEfficiency);
                        EconomyManager.Instance?.AddMoney(autoPay);
                        _state.totalAutoDispatches++;
                        OnDispatchResolved?.Invoke(o.orderId, autoPay, false);
                    }
                }
            }

            if (changed) OnDispatchOrdersChanged?.Invoke();
        }

        public bool IsAutoDispatchUnlocked()
        {
            return ResearchService.Instance != null
                && ResearchService.Instance.IsNodeCompleted(config.autoDispatchResearchNodeId);
        }

        public void SpawnOrderIfSpace()
        {
            if (_activeOrders.Count >= config.maxSimultaneousOrders || config.templates.Count == 0) return;
            var tpl = config.templates[UnityEngine.Random.Range(0, config.templates.Count)];
            _activeOrders.Add(new UrgentDispatchOrder
            {
                orderId = $"dsp_{Guid.NewGuid().ToString("N").Substring(0, 6)}",
                titleLocKey = tpl.titleLocKey,
                cargo = tpl.cargo,
                idealTrait = tpl.idealTrait,
                baseReward = tpl.baseReward,
                matchBonusMultiplier = tpl.matchBonusMultiplier,
                totalSeconds = tpl.lifetimeSeconds,
                remainingSeconds = tpl.lifetimeSeconds
            });
            OnDispatchOrdersChanged?.Invoke();
        }

        public bool TryManualAssign(string orderId, StaffTrait assignedTrait, out double rewardPaid)
        {
            rewardPaid = 0;
            int idx = -1;
            for (int i = 0; i < _activeOrders.Count; i++)
                if (_activeOrders[i].orderId == orderId) { idx = i; break; }
            if (idx < 0) return false;

            var o = _activeOrders[idx];
            _activeOrders.RemoveAt(idx);

            bool matched = (assignedTrait == o.idealTrait)
                || (StaffRosterService.Instance != null && StaffRosterService.Instance.HasTrait(o.idealTrait));

            rewardPaid = matched ? Math.Round(o.baseReward * o.matchBonusMultiplier) : o.baseReward;
            if (matched) _state.totalDispatchBonusEarned += (rewardPaid - o.baseReward);
            _state.totalManualMatches++;

            EconomyManager.Instance?.AddMoney(rewardPaid);
            OnDispatchResolved?.Invoke(o.orderId, rewardPaid, matched);
            OnDispatchOrdersChanged?.Invoke();
            return true;
        }
    }
}
