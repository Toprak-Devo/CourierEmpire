using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;

namespace CourierEmpire.World.LivingWorld
{
    /// <summary>
    /// Izgara (grid) uzerine dekor yerlestirme ve arac/sirket kozmetik secimini yonetir (para sink'i).
    /// </summary>
    public class DecorAndCosmeticService : MonoBehaviour
    {
        public static DecorAndCosmeticService Instance { get; private set; }

        private readonly HashSet<Vector2Int> _occupiedCells = new HashSet<Vector2Int>();
        private Transform _decorRoot;

        public float TotalReputationBonus { get; private set; }
        public float TotalSatisfactionBonus { get; private set; }

        public event Action OnDecorOrCosmeticChanged;

        private LivingWorldConfigSO Config => LivingWorldEnvironmentService.Instance != null
            ? LivingWorldEnvironmentService.Instance.Config
            : null;

        private LivingWorldStatePOCO State => LivingWorldEnvironmentService.Instance != null
            ? LivingWorldEnvironmentService.Instance.State
            : null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            GameObject root = new GameObject("Placed_Decor_Root");
            root.transform.SetParent(transform, false);
            _decorRoot = root.transform;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public bool TryPlaceDecor(string decorId, Vector3 worldPos, out string locResultKey)
        {
            locResultKey = string.Empty;
            if (Config == null || State == null || EconomyManager.Instance == null) return false;

            DecorItemData item = FindDecor(decorId);
            if (item == null) return false;

            float cellSize = Mathf.Max(0.5f, Config.decorGridCellSize);
            Vector2Int cell = new Vector2Int(
                Mathf.RoundToInt(worldPos.x / cellSize),
                Mathf.RoundToInt(worldPos.z / cellSize));

            if (_occupiedCells.Contains(cell)) return false;
            if (!EconomyManager.Instance.SpendMoney(item.price)) return false;

            _occupiedCells.Add(cell);
            State.placedDecors.Add(new PlacedDecorEntry { decorId = decorId, gridCell = cell });
            TotalReputationBonus += item.reputationBonus;
            TotalSatisfactionBonus += item.satisfactionBonus;

            SpawnDecorPlaceholder(item, cell, cellSize);
            locResultKey = item.nameLocKey;
            OnDecorOrCosmeticChanged?.Invoke();
            return true;
        }

        public bool TryPurchaseOrEquipCosmetic(string cosmeticId)
        {
            if (Config == null || State == null) return false;
            CosmeticItemData item = FindCosmetic(cosmeticId);
            if (item == null) return false;

            bool owned = item.price <= 0 || State.ownedCosmeticIds.Contains(cosmeticId);
            if (!owned)
            {
                if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(item.price))
                    return false;
                State.ownedCosmeticIds.Add(cosmeticId);
            }

            switch (item.category)
            {
                case CosmeticCategory.VehicleSkin: State.activeVehicleSkinId = cosmeticId; break;
                case CosmeticCategory.CompanyColor: State.activeCompanyColorId = cosmeticId; break;
                case CosmeticCategory.CompanyLogo: State.activeLogoId = cosmeticId; break;
            }

            OnDecorOrCosmeticChanged?.Invoke();
            return true;
        }

        private void SpawnDecorPlaceholder(DecorItemData item, Vector2Int cell, float cellSize)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = $"Decor_{item.decorId}_{cell.x}_{cell.y}";
            go.transform.SetParent(_decorRoot, false);
            go.transform.position = new Vector3(cell.x * cellSize, 0.45f, cell.y * cellSize);
            go.transform.localScale = new Vector3(0.9f, 0.45f, 0.9f);
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.material.color = item.visualColor;
        }

        private DecorItemData FindDecor(string id)
        {
            for (int i = 0; i < Config.decorItems.Count; i++)
                if (Config.decorItems[i].decorId == id) return Config.decorItems[i];
            return null;
        }

        private CosmeticItemData FindCosmetic(string id)
        {
            for (int i = 0; i < Config.cosmeticItems.Count; i++)
                if (Config.cosmeticItems[i].cosmeticId == id) return Config.cosmeticItems[i];
            return null;
        }
    }
}
