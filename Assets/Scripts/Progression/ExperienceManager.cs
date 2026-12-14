using UnityEngine;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.Progression
{
    /// <summary>
    /// Oyun ici olaylari (teslimat, arac/sofor/depo/isletme gelistirmeleri, gorevler) dinleyip
    /// merkezi ProgressionConfig.xpSources degerlerine gore PlayerLevelSystem'e XP aktarir.
    /// </summary>
    public class ExperienceManager : MonoBehaviour
    {
        public static ExperienceManager Instance { get; private set; }

        private int _lastVehicleCount;
        private int _lastDriverCount;
        private int _lastFleetSum;
        private bool _initializedSnapshots;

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
            Subscribe();
            CaptureSnapshots();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (Instance == this) Instance = null;
        }

        private void Subscribe()
        {
            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted += HandleDeliveryCompleted;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += HandleFleetChanged;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded += HandleWarehouseUpgraded;
        }

        private void Unsubscribe()
        {
            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted -= HandleDeliveryCompleted;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= HandleFleetChanged;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded -= HandleWarehouseUpgraded;
        }

        public void CaptureSnapshots()
        {
            var fleet = FleetManager.Instance;
            if (fleet != null)
            {
                _lastVehicleCount = fleet.TotalOwnedVehicles;
                _lastDriverCount = fleet.HiredDrivers.Count;
                _lastFleetSum = fleet.GalleryLevel + fleet.FleetLevel + fleet.VehicleSpeedLevel;
                _initializedSnapshots = true;
            }
        }

        private void HandleDeliveryCompleted(DeliveryOrder _)
        {
            var lvl = PlayerLevelSystem.Instance;
            if (lvl == null) return;
            lvl.AddXp(lvl.Config.xpSources.xpPerDelivery, "delivery");
        }

        private void HandleWarehouseUpgraded(int _)
        {
            var lvl = PlayerLevelSystem.Instance;
            if (lvl == null) return;
            lvl.AddXp(lvl.Config.xpSources.xpPerWarehouseUpgrade, "warehouse_upgrade");
        }

        private void HandleFleetChanged()
        {
            var fleet = FleetManager.Instance;
            var lvl = PlayerLevelSystem.Instance;
            if (fleet == null || lvl == null) return;

            if (!_initializedSnapshots)
            {
                CaptureSnapshots();
                return;
            }

            int vCount = fleet.TotalOwnedVehicles;
            int dCount = fleet.HiredDrivers.Count;
            int fSum = fleet.GalleryLevel + fleet.FleetLevel + fleet.VehicleSpeedLevel;

            if (vCount > _lastVehicleCount)
                lvl.AddXp((vCount - _lastVehicleCount) * lvl.Config.xpSources.xpPerVehicleBought, "vehicle_bought");

            if (dCount > _lastDriverCount)
                lvl.AddXp((dCount - _lastDriverCount) * lvl.Config.xpSources.xpPerDriverHired, "driver_hired");

            if (fSum > _lastFleetSum)
                lvl.AddXp((fSum - _lastFleetSum) * lvl.Config.xpSources.xpPerVehicleOrFleetUpgrade, "fleet_upgrade");

            _lastVehicleCount = vCount;
            _lastDriverCount = dCount;
            _lastFleetSum = fSum;
        }

        public void AwardDailyGiftXp()
        {
            var lvl = PlayerLevelSystem.Instance;
            if (lvl != null) lvl.AddXp(lvl.Config.xpSources.xpPerDailyGift, "daily_gift");
        }

        public void AwardBusinessPurchaseXp()
        {
            var lvl = PlayerLevelSystem.Instance;
            if (lvl != null) lvl.AddXp(lvl.Config.xpSources.xpPerBusinessPurchased, "business_purchase");
        }

        public void AwardBusinessUpgradeXp()
        {
            var lvl = PlayerLevelSystem.Instance;
            if (lvl != null) lvl.AddXp(lvl.Config.xpSources.xpPerBusinessUpgraded, "business_upgrade");
        }

        public void AwardQuestXp(int xpAmount)
        {
            var lvl = PlayerLevelSystem.Instance;
            if (lvl != null && xpAmount > 0) lvl.AddXp(xpAmount, "quest");
        }
    }
}
