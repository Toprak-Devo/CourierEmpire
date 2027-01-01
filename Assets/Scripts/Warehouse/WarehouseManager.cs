using System;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Employees;

namespace CourierEmpire.Warehouse
{
    public class WarehouseManager : MonoBehaviour
    {
        public static WarehouseManager Instance { get; private set; }

        [Header("Depo Gorsel Referansi")]
        [SerializeField] private Transform warehouseBuildingRoot;

        public int WarehouseLevel { get; private set; } = 1;

        public int MaxWarehouseLevel
        {
            get
            {
                var bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : null;
                return bal != null ? Mathf.Max(1, bal.maxWarehouseLevel) : 30;
            }
        }

        public bool IsMaxLevel => WarehouseLevel >= MaxWarehouseLevel;

        public int MaxCourierCapacity => GetCourierCapacityForLevel(WarehouseLevel);

        /// <summary>
        /// Depo seviyesine bagli gercek lojistik sofor istihdam kapasitesi.
        /// </summary>
        public int MaxDriverCapacity => GetDriverCapacityForLevel(WarehouseLevel);

        /// <summary>
        /// Depo tasnif ve sevkiyat verimliligi carpanı (seviye basina +%5).
        /// </summary>
        public float DispatchEfficiencyMultiplier => GetDispatchEfficiencyForLevel(WarehouseLevel);

        public int GetCourierCapacityForLevel(int level)
        {
            var bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : null;
            int baseCap = bal != null ? bal.initialMaxCouriers : 2;
            int perLevel = bal != null ? bal.extraCouriersPerWarehouseLevel : 2;
            return baseCap + Mathf.Max(0, level - 1) * perLevel;
        }

        public int GetDriverCapacityForLevel(int level)
        {
            return GetCourierCapacityForLevel(level) + 1;
        }

        public float GetDispatchEfficiencyForLevel(int level)
        {
            return 1f + Mathf.Max(0, level - 1) * 0.015f;
        }

        public event Action<int> OnWarehouseUpgraded;

        private Vector3 _initialLocalScale = Vector3.one;
        private bool _hasCachedInitialScale;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            CacheInitialScale();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void CacheInitialScale()
        {
            if (warehouseBuildingRoot != null && !_hasCachedInitialScale)
            {
                _initialLocalScale = warehouseBuildingRoot.localScale;
                _hasCachedInitialScale = true;
            }
        }

        public void SetWarehouseTransform(Transform target)
        {
            warehouseBuildingRoot = target;
            _hasCachedInitialScale = false;
            CacheInitialScale();
        }

        public void LoadState(int level)
        {
            WarehouseLevel = Mathf.Clamp(level, 1, MaxWarehouseLevel);
            UpdateVisualScale(false);
            OnWarehouseUpgraded?.Invoke(WarehouseLevel);
        }

        public double GetUpgradeCost()
        {
            var bal = EconomyManager.Instance != null ? EconomyManager.Instance.Balance : null;
            return bal != null ? bal.GetWarehouseUpgradeCost(WarehouseLevel) : Math.Round(3500 * Math.Pow(1.8, WarehouseLevel - 1));
        }

        public bool TryUpgradeWarehouse()
        {
            if (EconomyManager.Instance == null || IsMaxLevel) return false;

            double cost = GetUpgradeCost();
            if (!EconomyManager.Instance.SpendMoney(cost)) return false;

            WarehouseLevel++;
            UpdateVisualScale(true);
            OnWarehouseUpgraded?.Invoke(WarehouseLevel);
            return true;
        }

        public void ApplyTimedUpgradeLevel(int targetLevel)
        {
            int clamped = Mathf.Clamp(targetLevel, WarehouseLevel, MaxWarehouseLevel);
            if (clamped <= WarehouseLevel) return;
            WarehouseLevel = clamped;
            UpdateVisualScale(true);
            OnWarehouseUpgraded?.Invoke(WarehouseLevel);
        }

        private void UpdateVisualScale(bool rebuildNavGrid)
        {
            if (warehouseBuildingRoot == null) return;
            CacheInitialScale();

            int visualSteps = Mathf.Min(WarehouseLevel - 1, 6);
            float xzBoost = 1f + visualSteps * 0.06f;
            float yBoost = 1f + visualSteps * 0.04f;
            warehouseBuildingRoot.localScale = new Vector3(
                _initialLocalScale.x * xzBoost,
                _initialLocalScale.y * yBoost,
                _initialLocalScale.z * xzBoost);

            if (rebuildNavGrid)
            {
                CourierController.RebuildNavigationGrid();
            }
        }
    }
}
