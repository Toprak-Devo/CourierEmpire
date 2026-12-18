using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.CarWash;
using CourierEmpire.Company;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.RepairShop;
using CourierEmpire.Simulation;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.Progression.Unlocks
{
    public sealed class CompiledUnlockEntry
    {
        public readonly UnlockDefinitionSO Definition;
        public readonly IUnlockCondition[] Conditions;

        public CompiledUnlockEntry(UnlockDefinitionSO def)
        {
            Definition = def;
            int count = def.conditions != null ? def.conditions.Count : 0;
            Conditions = new IUnlockCondition[count];
            for (int i = 0; i < count; i++)
            {
                Conditions[i] = UnlockConditionFactory.Create(def.conditions[i]);
            }
        }

        public bool AreConditionsMet()
        {
            int len = Conditions.Length;
            if (len == 0) return true;

            if (Definition.logicOperator == UnlockLogicOperator.Any)
            {
                for (int i = 0; i < len; i++)
                {
                    if (Conditions[i].IsMet()) return true;
                }
                return false;
            }

            for (int i = 0; i < len; i++)
            {
                if (!Conditions[i].IsMet()) return false;
            }
            return true;
        }

        public float GetOverallNormalizedProgress()
        {
            int len = Conditions.Length;
            if (len == 0) return 1f;

            if (Definition.logicOperator == UnlockLogicOperator.Any)
            {
                float best = 0f;
                for (int i = 0; i < len; i++)
                {
                    float n = Conditions[i].GetProgress().Normalized;
                    if (n > best) best = n;
                }
                return best;
            }

            float sum = 0f;
            for (int i = 0; i < len; i++)
            {
                sum += Conditions[i].GetProgress().Normalized;
            }
            return sum / len;
        }
    }

    /// <summary>
    /// Veri odakli, event-driven merkezi kilit acma servisi (Update icinde yoklama yapmaz).
    /// </summary>
    public class UnlockService : MonoBehaviour
    {
        public static UnlockService Instance { get; private set; }

        private const string RESOURCES_PATH = "Unlocks";

        private readonly UnlockStatePOCO _state = new UnlockStatePOCO();
        private readonly List<CompiledUnlockEntry> _entries = new List<CompiledUnlockEntry>(8);
        private readonly Dictionary<string, CompiledUnlockEntry> _lookup = new Dictionary<string, CompiledUnlockEntry>(8, StringComparer.Ordinal);

        private bool _catalogLoaded;
        private bool _subscribed;
        private bool _initialSyncDone;

        public UnlockStatePOCO State => _state;
        public IReadOnlyList<CompiledUnlockEntry> Entries => _entries;

        public event Action<UnlockDefinitionSO> OnFeatureUnlocked;
        public event Action OnUnlockProgressChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureCatalogLoaded();
        }

        private void Start()
        {
            EnsureCatalogLoaded();
            SubscribeEvents();
            EvaluateAll(silent: true);
            _initialSyncDone = true;
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        public void EnsureCatalogLoaded()
        {
            if (_catalogLoaded) return;
            _catalogLoaded = true;

            _entries.Clear();
            _lookup.Clear();

            UnlockDefinitionSO[] loaded = Resources.LoadAll<UnlockDefinitionSO>(RESOURCES_PATH);
            if (loaded != null)
            {
                for (int i = 0; i < loaded.Length; i++)
                {
                    var def = loaded[i];
                    if (def == null || string.IsNullOrEmpty(def.unlockId) || _lookup.ContainsKey(def.unlockId))
                        continue;

                    var compiled = new CompiledUnlockEntry(def);
                    _entries.Add(compiled);
                    _lookup.Add(def.unlockId, compiled);
                }
            }

            _entries.Sort((a, b) => a.Definition.sortOrder.CompareTo(b.Definition.sortOrder));
        }

        public bool IsUnlocked(string unlockId)
        {
            EnsureCatalogLoaded();
            if (string.IsNullOrEmpty(unlockId)) return true;
            if (_state.Contains(unlockId)) return true;

            if (_lookup.TryGetValue(unlockId, out CompiledUnlockEntry entry))
            {
                if (entry.AreConditionsMet())
                {
                    _state.MarkUnlocked(unlockId);
                    if (_initialSyncDone) OnFeatureUnlocked?.Invoke(entry.Definition);
                    return true;
                }
                return false;
            }

            return true;
        }

        public bool TryGetEntry(string unlockId, out CompiledUnlockEntry entry)
        {
            EnsureCatalogLoaded();
            if (string.IsNullOrEmpty(unlockId))
            {
                entry = null;
                return false;
            }
            return _lookup.TryGetValue(unlockId, out entry);
        }

        public int GetRequiredPlayerLevelFallback(string unlockId, int fallback = 1)
        {
            if (TryGetEntry(unlockId, out var entry) && entry.Definition.conditions != null)
            {
                for (int i = 0; i < entry.Definition.conditions.Count; i++)
                {
                    var c = entry.Definition.conditions[i];
                    if (c.type == UnlockConditionType.PlayerLevel)
                        return Mathf.Max(1, (int)Math.Round(c.targetValue));
                }
            }
            return fallback;
        }

        /// <summary>
        /// Kilitli hedefler arasinda tamamlanmaya oransal olarak en yakin olani dondurur (GC-free).
        /// </summary>
        public CompiledUnlockEntry GetClosestLockedEntry()
        {
            EnsureCatalogLoaded();
            CompiledUnlockEntry best = null;
            float bestRatio = -1f;

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (_state.Contains(entry.Definition.unlockId) || entry.AreConditionsMet())
                    continue;

                float r = entry.GetOverallNormalizedProgress();
                if (r > bestRatio)
                {
                    bestRatio = r;
                    best = entry;
                }
            }
            return best;
        }

        public void EvaluateAll(bool silent = false)
        {
            EnsureCatalogLoaded();
            bool anyUnlocked = false;

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                string id = entry.Definition.unlockId;
                if (_state.Contains(id)) continue;

                if (entry.AreConditionsMet())
                {
                    _state.MarkUnlocked(id);
                    anyUnlocked = true;
                    if (!silent)
                    {
                        OnFeatureUnlocked?.Invoke(entry.Definition);
                    }
                }
            }

            if (!silent || anyUnlocked)
            {
                OnUnlockProgressChanged?.Invoke();
            }
        }

        public void SubscribeEvents()
        {
            if (_subscribed) return;
            _subscribed = true;

            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnLevelUp += HandleLevelUp;
            if (CompanySimulationManager.Instance != null)
                CompanySimulationManager.Instance.OnSimulationChanged += HandleGenericSignal;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += HandleGenericSignal;
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged += HandleGenericSignal;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded += HandleWarehouseUpgraded;
            if (RepairShopManager.Instance != null)
                RepairShopManager.Instance.OnRepairShopStateChanged += HandleGenericSignal;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted += HandleOrderCompleted;
            if (RetentionAndEventsManager.Instance != null)
                RetentionAndEventsManager.Instance.OnRetentionStateChanged += HandleGenericSignal;
            if (RegionQuestManager.Instance != null)
                RegionQuestManager.Instance.OnRegionQuestsChanged += HandleGenericSignal;
            if (OperationsManager.Instance != null)
                OperationsManager.Instance.OnOperationsChanged += HandleGenericSignal;
        }

        private void UnsubscribeEvents()
        {
            if (!_subscribed) return;
            _subscribed = false;

            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnLevelUp -= HandleLevelUp;
            if (CompanySimulationManager.Instance != null)
                CompanySimulationManager.Instance.OnSimulationChanged -= HandleGenericSignal;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= HandleGenericSignal;
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged -= HandleGenericSignal;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded -= HandleWarehouseUpgraded;
            if (RepairShopManager.Instance != null)
                RepairShopManager.Instance.OnRepairShopStateChanged -= HandleGenericSignal;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted -= HandleOrderCompleted;
            if (RetentionAndEventsManager.Instance != null)
                RetentionAndEventsManager.Instance.OnRetentionStateChanged -= HandleGenericSignal;
            if (RegionQuestManager.Instance != null)
                RegionQuestManager.Instance.OnRegionQuestsChanged -= HandleGenericSignal;
            if (OperationsManager.Instance != null)
                OperationsManager.Instance.OnOperationsChanged -= HandleGenericSignal;
        }

        private void HandleLevelUp(LevelUpEventArgs _) => EvaluateAll(silent: false);
        private void HandleWarehouseUpgraded(int _) => EvaluateAll(silent: false);
        private void HandleMoneyChanged(double _) => EvaluateAll(silent: false);
        private void HandleOrderCompleted(DeliveryOrder _) => EvaluateAll(silent: false);
        private void HandleGenericSignal() => EvaluateAll(silent: false);
    }
}
