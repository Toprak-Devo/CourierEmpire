using UnityEngine;

namespace CourierEmpire.Economy.Depth
{
    /// <summary>
    /// Yakit dalgalanmasi, vergi, bakim maliyeti ve parca tedarik zinciri ayarlari (Remote Config uyumlu).
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultEconomyDepthConfig", menuName = "Courier Empire/Economy Depth Config")]
    public class EconomyDepthConfigSO : ScriptableObject
    {
        [Header("Opsiyonel Maliyet Dengesi")]
        public bool enableFuelFluctuation = true;
        public float fuelMinMultiplier = 0.85f;
        public float fuelMaxMultiplier = 1.25f;
        public float fuelShiftIntervalSeconds = 180f;

        [Range(0f, 0.15f)] public float softIncomeTaxRate = 0.03f;
        public double maintenanceCostPerVehicleHour = 180;

        [Header("Atolye Parca Tedarik Zinciri")]
        public float partsPerMinuteBase = 0.8f;
        public float partsPerWorkshopLevel = 0.4f;
        public int partsRequiredPerVehicleUpgrade = 3;

        public static EconomyDepthConfigSO CreateDefaultRuntime()
        {
            return CreateInstance<EconomyDepthConfigSO>();
        }
    }
}
