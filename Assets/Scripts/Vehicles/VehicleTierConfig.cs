using UnityEngine;

namespace CourierEmpire.Vehicles
{
    public enum VehicleCategory
    {
        Motorcycle = 0,
        Bicycle = 1,
        PanelVan = 2,
        LightCommercial = 3,
        Truck = 4,
        SemiTruck = 5,
        AirCargo = 6,
        PassengerCar = 7
    }

    [CreateAssetMenu(fileName = "VehicleTierConfig", menuName = "Courier Empire/Vehicle Tier Config")]
    public class VehicleTierConfig : ScriptableObject
    {
        public string tierName = "Standart Motosiklet";
        [TextArea] public string description = "Sehir ici hizli baslangic araci.";
        public VehicleCategory category = VehicleCategory.Motorcycle;
        public int requiredCompanyLevel = 1;
        public double unlockCost = 0;
        public int gemCost = 0;
        public float speedMultiplier = 1.0f;
        public float rewardMultiplier = 1.0f;
        [Range(0.5f, 2.0f)] public float dirtAccumulationMultiplier = 1.0f;

        [Header("Lojistik Operasyon Ozellikleri")]
        public float fuelTankLitres = 14f;
        public float fuelConsumptionPerKm = 0.35f;
        public int cargoCapacityKg = 25;
        public double maintenanceCostPerMinute = 10;
        public string usageAreaTR = "Şehir içi hızlı paket teslimatı";

        public GameObject vehiclePrefab;
        public Sprite previewIcon;
    }
}
