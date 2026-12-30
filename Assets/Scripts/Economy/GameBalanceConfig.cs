using UnityEngine;

namespace CourierEmpire.Economy
{
    [CreateAssetMenu(fileName = "GameBalanceConfig", menuName = "Courier Empire/Game Balance Config")]
    public class GameBalanceConfig : ScriptableObject
    {
        [Header("Baslangic Degerleri")]
        public double startingMoney = 2500;
        public double baseDeliveryReward = 75;

        [Header("Ekonomi & Denge Carpanlari (Dengeli Uzun Soluklu Ilerleme)")]
        public float deliveryRewardScale = 0.26f;
        public float passiveBusinessIncomeScale = 0.14f;
        public float questRewardScale = 0.38f;
        public double driverSalaryPerMinute = 18;
        public double vehicleMaintenancePerMinute = 12;
        public float fleetOperatingCostIntervalSeconds = 60f;

        [Header("Kurye Ise Alma")]
        public double baseHireCourierCost = 2000;
        public float hireCostMultiplier = 1.45f;
        public int initialMaxCouriers = 2;

        [Header("Arac Hiz Yukseltmesi")]
        public double baseSpeedUpgradeCost = 1200;
        public float speedUpgradeCostMultiplier = 1.62f;
        public float baseCourierSpeed = 5.5f;
        public float speedIncreasePerLevel = 0.55f;
        public int maxSpeedLevel = 35;

        [Header("Teslimat Gelir Yukseltmesi")]
        public double baseIncomeUpgradeCost = 1500;
        public float incomeUpgradeCostMultiplier = 1.68f;
        public float incomeMultiplierPerLevel = 0.06f;
        public int maxIncomeLevel = 40;

        [Header("Depo Kapasite Yukseltmesi")]
        public double baseWarehouseUpgradeCost = 3500;
        public float warehouseUpgradeCostMultiplier = 1.92f;
        public int extraCouriersPerWarehouseLevel = 2;
        public int maxWarehouseLevel = 30;

        public double GetHireCost(int currentCourierCount)
        {
            int purchasedCount = Mathf.Max(0, currentCourierCount - 1);
            return System.Math.Round(baseHireCourierCost * Mathf.Pow(hireCostMultiplier, purchasedCount));
        }

        public double GetSpeedUpgradeCost(int currentLevel)
        {
            return System.Math.Round(baseSpeedUpgradeCost * Mathf.Pow(speedUpgradeCostMultiplier, currentLevel - 1));
        }

        public double GetIncomeUpgradeCost(int currentLevel)
        {
            return System.Math.Round(baseIncomeUpgradeCost * Mathf.Pow(incomeUpgradeCostMultiplier, currentLevel - 1));
        }

        public double GetWarehouseUpgradeCost(int currentLevel)
        {
            return System.Math.Round(baseWarehouseUpgradeCost * Mathf.Pow(warehouseUpgradeCostMultiplier, currentLevel - 1));
        }
    }
}