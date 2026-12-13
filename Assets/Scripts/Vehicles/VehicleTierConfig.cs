using UnityEngine;

namespace CourierEmpire.Vehicles
{
    [CreateAssetMenu(fileName = "VehicleTierConfig", menuName = "Courier Empire/Vehicle Tier Config")]
    public class VehicleTierConfig : ScriptableObject
    {
        public string tierName = "Standart Motosiklet";
        [TextArea] public string description = "Sehir ici hizli baslangic araci.";
        public int requiredCompanyLevel = 1;
        public double unlockCost = 0;
        public float speedMultiplier = 1.0f;
        public float rewardMultiplier = 1.0f;
        [Range(0.5f, 2.0f)] public float dirtAccumulationMultiplier = 1.0f;
        public GameObject vehiclePrefab;
        public Sprite previewIcon;
    }
}
