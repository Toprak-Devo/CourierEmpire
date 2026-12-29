using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Save;

namespace CourierEmpire.Vehicles
{
    [Serializable]
    public class UsedVehicleListing
    {
        public string listingId;
        public int tierIndex;
        public string displayName;
        public float lifespanPercent;
        public float wearPercent;
        public int discountPercent;
        public double price;
        public bool isSold;
    }

    /// <summary>
    /// 2. El Arac Ticaret Pazari yoneticisi.
    /// Oyuncunun seviyesine ve acik arac kademelerine gore indirimli 2. el ilanlar uretir.
    /// </summary>
    public class UsedVehicleTradeManager : MonoBehaviour
    {
        public static UsedVehicleTradeManager Instance { get; private set; }
        public const int RefreshGemCost = 10;

        private readonly List<UsedVehicleListing> _listings = new List<UsedVehicleListing>(4);
        public IReadOnlyList<UsedVehicleListing> Listings => _listings;
        public event Action OnListingsChanged;

        public static UsedVehicleTradeManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("UsedVehicleTradeManager");
            Instance = go.AddComponent<UsedVehicleTradeManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (_listings.Count == 0) GenerateListings();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void EnsureListings()
        {
            if (_listings.Count == 0) GenerateListings();
        }

        public void GenerateListings()
        {
            _listings.Clear();
            var fleet = FleetManager.Instance;
            int playerLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;

            var eligible = new List<int>();
            if (fleet != null && fleet.VehicleTiers != null)
            {
                for (int i = 0; i < fleet.VehicleTiers.Count; i++)
                {
                    var t = fleet.VehicleTiers[i];
                    if (t == null || t.gemCost > 0) continue;
                    if (t.requiredCompanyLevel <= playerLvl)
                        eligible.Add(i);
                }
            }
            if (eligible.Count == 0) eligible.Add(0);

            for (int k = 0; k < 4; k++)
            {
                int tierIdx = eligible[UnityEngine.Random.Range(0, eligible.Count)];
                VehicleTierConfig cfg = fleet != null ? fleet.GetTierConfig(tierIdx) : null;
                double basePrice = cfg != null ? Math.Max(1200.0, cfg.unlockCost) : 1500.0;
                float lifespan = Mathf.Round(UnityEngine.Random.Range(45f, 88f));
                float wear = Mathf.Round(UnityEngine.Random.Range(10f, 42f));
                int discount = Mathf.Clamp(Mathf.RoundToInt((100f - lifespan) * 0.58f + wear * 0.30f), 18, 45);
                double usedPrice = Math.Max(400.0, Math.Round((basePrice * (1f - discount / 100f)) / 50.0) * 50.0);

                _listings.Add(new UsedVehicleListing
                {
                    listingId = Guid.NewGuid().ToString("N"),
                    tierIndex = tierIdx,
                    displayName = cfg != null ? $"{cfg.tierName} (2. El)" : $"Kurye Aracı #{k + 1} (2. El)",
                    lifespanPercent = lifespan,
                    wearPercent = wear,
                    discountPercent = discount,
                    price = usedPrice,
                    isSold = false
                });
            }
            OnListingsChanged?.Invoke();
        }

        public bool TryRefreshWithGems(out string err)
        {
            err = "";
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendGems(RefreshGemCost))
            {
                err = $"İlanları yenilemek için {RefreshGemCost} Elmas gerekli.";
                return false;
            }
            GenerateListings();
            return true;
        }

        public bool TryBuyListing(string listingId, out string err)
        {
            err = "";
            UsedVehicleListing item = _listings.Find(l => l.listingId == listingId);
            if (item == null || item.isSold)
            {
                err = "Bu ilan artık müsait değil.";
                return false;
            }
            if (FleetManager.Instance == null)
            {
                err = "Filo yöneticisi hazır değil.";
                return false;
            }
            if (!FleetManager.Instance.TryBuyUsedVehicleFromTrade(item.tierIndex, item.lifespanPercent, item.wearPercent, item.price, out err))
                return false;

            item.isSold = true;
            SaveManager.Instance?.SaveGame();
            OnListingsChanged?.Invoke();
            return true;
        }
    }
}
