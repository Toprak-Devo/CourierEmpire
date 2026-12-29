using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Warehouse;

namespace CourierEmpire.Regions
{
    [Serializable]
    public class DeliveryRegionData
    {
        public string regionId;
        public string regionName;
        public int requiredWarehouseLevel = 1;
        public double unlockCost;
        public float incomeBonusMultiplier = 1.10f;
        public bool isUnlocked;
    }

    public class RegionManager : MonoBehaviour
    {
        public static RegionManager Instance { get; private set; }

        [SerializeField] private List<DeliveryRegionData> regions = new List<DeliveryRegionData>()
        {
            new DeliveryRegionData { regionId = "reg_center", regionName = "Merkez Mahallesi", requiredWarehouseLevel = 1, unlockCost = 0, incomeBonusMultiplier = 1.00f, isUnlocked = true },
            new DeliveryRegionData { regionId = "reg_sanayi", regionName = "Sanayi Bolgesi", requiredWarehouseLevel = 2, unlockCost = 75000, incomeBonusMultiplier = 1.25f, isUnlocked = false },
            new DeliveryRegionData { regionId = "reg_liman", regionName = "Liman Terminali", requiredWarehouseLevel = 3, unlockCost = 220000, incomeBonusMultiplier = 1.40f, isUnlocked = false },
            new DeliveryRegionData { regionId = "reg_havalimani", regionName = "Kargo Havalimani", requiredWarehouseLevel = 4, unlockCost = 550000, incomeBonusMultiplier = 1.65f, isUnlocked = false }
        };

        public IReadOnlyList<DeliveryRegionData> Regions => regions;

        public static float GetEffectiveMultiplier(DeliveryRegionData region)
        {
            if (region == null) return 1f;
            float raw = region.incomeBonusMultiplier;
            if (float.IsNaN(raw) || float.IsInfinity(raw) || raw <= 0f) return 1f;
            // Legacy scene values like 0.35 / 0.65 were authored as additive bonuses (+35%, +65%)
            return raw < 1f ? 1f + raw : raw;
        }

        public static int GetBonusPercent(DeliveryRegionData region)
        {
            return Mathf.RoundToInt((GetEffectiveMultiplier(region) - 1f) * 100f);
        }

        public float TotalRegionBonusMultiplier
        {
            get
            {
                float mult = 1.0f;
                if (regions == null) return mult;
                for (int i = 0; i < regions.Count; i++)
                {
                    var r = regions[i];
                    if (r != null && r.isUnlocked)
                        mult *= GetEffectiveMultiplier(r);
                }
                return Mathf.Max(1.0f, mult);
            }
        }

        public event Action OnRegionsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            NormalizeLegacyMultipliers();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void NormalizeLegacyMultipliers()
        {
            if (regions == null) return;
            for (int i = 0; i < regions.Count; i++)
            {
                var r = regions[i];
                if (r == null) continue;
                r.incomeBonusMultiplier = GetEffectiveMultiplier(r);
                if (r.unlockCost <= 0)
                {
                    r.isUnlocked = true;
                    r.requiredWarehouseLevel = 1;
                }
            }
        }

        public void LoadUnlockedRegions(List<string> unlockedIds)
        {
            if (regions == null) return;
            for (int i = 0; i < regions.Count; i++)
            {
                var r = regions[i];
                if (r == null) continue;
                bool isFreeStarter = r.unlockCost <= 0;
                r.isUnlocked = isFreeStarter || (unlockedIds != null && unlockedIds.Contains(r.regionId));
            }
            OnRegionsChanged?.Invoke();
        }

        public List<string> GetUnlockedRegionIds()
        {
            List<string> ids = new List<string>();
            if (regions == null) return ids;
            for (int i = 0; i < regions.Count; i++)
            {
                var r = regions[i];
                if (r != null && r.isUnlocked) ids.Add(r.regionId);
            }
            return ids;
        }

        public DeliveryRegionData EnsureRegionEntry(string regionId, string regionName, int reqWarehouseLevel, double unlockCost, float incomeMult, bool starterUnlocked)
        {
            if (regions == null) regions = new List<DeliveryRegionData>();
            for (int i = 0; i < regions.Count; i++)
            {
                if (regions[i] != null && regions[i].regionId == regionId)
                {
                    if (!starterUnlocked && regions[i].unlockCost < unlockCost)
                        regions[i].unlockCost = unlockCost;
                    return regions[i];
                }
            }
            var created = new DeliveryRegionData
            {
                regionId = regionId,
                regionName = regionName,
                requiredWarehouseLevel = Mathf.Max(1, reqWarehouseLevel),
                unlockCost = starterUnlocked ? 0 : System.Math.Max(5000, unlockCost),
                incomeBonusMultiplier = Mathf.Max(1f, incomeMult),
                isUnlocked = starterUnlocked
            };
            regions.Add(created);
            return created;
        }

        public bool CanUnlockRegion(DeliveryRegionData target, out string lockReason)
        {
            lockReason = "";
            if (target == null || target.isUnlocked) return false;

            int whLvl = WarehouseManager.Instance != null ? WarehouseManager.Instance.WarehouseLevel : 1;
            if (whLvl < target.requiredWarehouseLevel)
            {
                lockReason = $"Depo Lv.{target.requiredWarehouseLevel} Gerekli";
                return false;
            }

            if (EconomyManager.Instance == null || !EconomyManager.Instance.CanAfford(target.unlockCost))
            {
                lockReason = $"₺{target.unlockCost:N0}";
                return false;
            }

            lockReason = $"AC (₺{target.unlockCost:N0})";
            return true;
        }

        public bool TryUnlockRegion(string regionId)
        {
            if (regions == null) return false;
            DeliveryRegionData target = regions.Find(r => r != null && r.regionId == regionId);
            if (!CanUnlockRegion(target, out _)) return false;

            if (!EconomyManager.Instance.SpendMoney(target.unlockCost)) return false;

            target.isUnlocked = true;
            OnRegionsChanged?.Invoke();
            return true;
        }

        public void ResetRegions()
        {
            if (regions == null) return;
            for (int i = 0; i < regions.Count; i++)
            {
                var r = regions[i];
                if (r != null) r.isUnlocked = r.unlockCost <= 0;
            }
            OnRegionsChanged?.Invoke();
        }
    }
}
