using UnityEngine;

namespace CourierEmpire.Economy
{
    [CreateAssetMenu(fileName = "GameBalanceConfig", menuName = "Courier Empire/Game Balance Config")]
    public class GameBalanceConfig : ScriptableObject
    {
        [Header("Baslangic Degerleri")]
        public double startingMoney = 5000;
        public double baseDeliveryReward = 250;

        [Header("Kurye Ise Alma")]
        public double baseHireCourierCost = 2000;
        public float hireCostMultiplier = 1.45f;
        public int initialMaxCouriers = 2;

        [Header("Arac Hiz Yukseltmesi")]
        public double baseSpeedUpgradeCost = 1200;
        public float speedUpgradeCostMultiplier = 1.5f;
        public float baseCourierSpeed = 5.5f;
        public float speedIncreasePerLevel = 0.85f;
        public int maxSpeedLevel = 15;

        [Header("Teslimat Gelir Yukseltmesi")]
        public double baseIncomeUpgradeCost = 1500;
        public float incomeUpgradeCostMultiplier = 1.55f;
        public float incomeMultiplierPerLevel = 0.25f;
        public int maxIncomeLevel = 20;

        [Header("Depo Kapasite Yukseltmesi")]
        public double baseWarehouseUpgradeCost = 3500;
        public float warehouseUpgradeCostMultiplier = 1.8f;
        public int extraCouriersPerWarehouseLevel = 2;
        public int maxWarehouseLevel = 10;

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