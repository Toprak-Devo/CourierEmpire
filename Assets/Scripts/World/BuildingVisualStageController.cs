using System;
using UnityEngine;
using CourierEmpire.CarWash;
using CourierEmpire.Progression;
using CourierEmpire.RepairShop;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.World
{
    public enum BuildingStageSource
    {
        AutoGallery = 0,
        CarWash = 1,
        Workshop = 2,
        CityHQ = 3,
        Depot = 4,
        FuelStation = 5,
        HROffice = 6
    }

    [Serializable]
    public struct BuildingStageEntry
    {
        public int minLevel;
        public GameObject modelRoot;
    }

    /// <summary>
    /// 4 ozel bina (Galeri, Yikama, Atolye, Merkez) icin seviye bazli (1/3/5/7/10)
    /// 3D model gecisini tamamen event-driven olarak yonetir (Update yoklamasi yok).
    /// </summary>
    public class BuildingVisualStageController : MonoBehaviour
    {
        [SerializeField] private BuildingStageSource sourceType;
        [SerializeField] private string worldMarkerName;
        [SerializeField] private Vector3 groundCenter;
        [SerializeField] private BuildingStageEntry[] stages;

        public BuildingStageSource SourceType => sourceType;
        public Vector3 GroundCenter => groundCenter == Vector3.zero ? transform.position : groundCenter;

        private int _currentStageIndex = -1;
        private bool _subscribed;

        public void Configure(BuildingStageSource source, string markerName, Vector3 center, BuildingStageEntry[] stageEntries)
        {
            sourceType = source;
            worldMarkerName = markerName;
            groundCenter = center;
            stages = stageEntries;
            ApplyStageForLevel(1, animate: false);
        }

        private void Start()
        {
            Subscribe();
            ApplyStageForLevel(ReadCurrentLevel(), animate: false);
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;

            switch (sourceType)
            {
                case BuildingStageSource.AutoGallery:
                    if (FleetManager.Instance != null)
                        FleetManager.Instance.OnFleetChanged += HandleStateChanged;
                    break;
                case BuildingStageSource.CarWash:
                    if (CarWashManager.Instance != null)
                        CarWashManager.Instance.OnCarWashStateChanged += HandleStateChanged;
                    break;
                case BuildingStageSource.Workshop:
                    if (RepairShopManager.Instance != null)
                        RepairShopManager.Instance.OnRepairShopStateChanged += HandleStateChanged;
                    break;
                case BuildingStageSource.CityHQ:
                case BuildingStageSource.HROffice:
                    if (PlayerLevelSystem.Instance != null)
                        PlayerLevelSystem.Instance.OnLevelUp += HandleLevelUp;
                    break;
                case BuildingStageSource.Depot:
                    if (WarehouseManager.Instance != null)
                        WarehouseManager.Instance.OnWarehouseUpgraded += HandleWarehouseUpgraded;
                    break;
                case BuildingStageSource.FuelStation:
                    FuelStationManager.EnsureInstance().OnFuelStationStateChanged += HandleStateChanged;
                    break;
            }
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;

            switch (sourceType)
            {
                case BuildingStageSource.AutoGallery:
                    if (FleetManager.Instance != null)
                        FleetManager.Instance.OnFleetChanged -= HandleStateChanged;
                    break;
                case BuildingStageSource.CarWash:
                    if (CarWashManager.Instance != null)
                        CarWashManager.Instance.OnCarWashStateChanged -= HandleStateChanged;
                    break;
                case BuildingStageSource.Workshop:
                    if (RepairShopManager.Instance != null)
                        RepairShopManager.Instance.OnRepairShopStateChanged -= HandleStateChanged;
                    break;
                case BuildingStageSource.CityHQ:
                case BuildingStageSource.HROffice:
                    if (PlayerLevelSystem.Instance != null)
                        PlayerLevelSystem.Instance.OnLevelUp -= HandleLevelUp;
                    break;
                case BuildingStageSource.Depot:
                    if (WarehouseManager.Instance != null)
                        WarehouseManager.Instance.OnWarehouseUpgraded -= HandleWarehouseUpgraded;
                    break;
                case BuildingStageSource.FuelStation:
                    if (FuelStationManager.Instance != null)
                        FuelStationManager.Instance.OnFuelStationStateChanged -= HandleStateChanged;
                    break;
            }
        }

        private void HandleStateChanged() => ApplyStageForLevel(ReadCurrentLevel(), animate: true);
        private void HandleLevelUp(LevelUpEventArgs _) => ApplyStageForLevel(ReadCurrentLevel(), animate: true);
        private void HandleWarehouseUpgraded(int _) => ApplyStageForLevel(ReadCurrentLevel(), animate: true);

        private int ReadCurrentLevel()
        {
            switch (sourceType)
            {
                case BuildingStageSource.AutoGallery:
                    return FleetManager.Instance != null ? FleetManager.Instance.GalleryLevel : 1;
                case BuildingStageSource.CarWash:
                    return CarWashManager.Instance != null ? CarWashManager.Instance.BuildingLevel : 1;
                case BuildingStageSource.Workshop:
                    return RepairShopManager.Instance != null ? RepairShopManager.Instance.ShopLevel : 1;
                case BuildingStageSource.CityHQ:
                case BuildingStageSource.HROffice:
                    return PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
                case BuildingStageSource.Depot:
                    return WarehouseManager.Instance != null ? WarehouseManager.Instance.WarehouseLevel : 1;
                case BuildingStageSource.FuelStation:
                    return FuelStationManager.EnsureInstance().StationLevel;
                default:
                    return 1;
            }
        }

        public void ApplyStageForLevel(int level, bool animate = false)
        {
            if (stages == null || stages.Length == 0) return;

            if (Application.isPlaying)
            {
                var buildMgr = BuildingConstructionManager.Instance;
                if (buildMgr != null && !buildMgr.IsConstructed(ToBuildingKind(sourceType)))
                    return;
            }

            int activeIndex = 0;
            int bestMin = int.MinValue;
            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i].modelRoot == null) continue;
                if (stages[i].minLevel <= level && stages[i].minLevel >= bestMin)
                {
                    bestMin = stages[i].minLevel;
                    activeIndex = i;
                }
            }

            if (animate && Application.isPlaying && _currentStageIndex >= 0 && _currentStageIndex != activeIndex)
            {
                GameObject prevObj = stages[_currentStageIndex].modelRoot;
                GameObject nextObj = stages[activeIndex].modelRoot;
                _currentStageIndex = activeIndex;
                float fxScale = 1.0f + activeIndex * 0.22f;
                BuildingConstructionFX.PlayUpgradeTransition(prevObj, nextObj, groundCenter, fxScale, () => UpdateMarkerHeight(nextObj));
                return;
            }

            _currentStageIndex = activeIndex;
            GameObject activeObj = null;
            for (int i = 0; i < stages.Length; i++)
            {
                GameObject m = stages[i].modelRoot;
                if (m == null) continue;
                bool on = (i == activeIndex);
                if (m.activeSelf != on) m.SetActive(on);
                if (on) activeObj = m;
            }

            UpdateMarkerHeight(activeObj);
        }

        private static WorldBuildingKind ToBuildingKind(BuildingStageSource src)
        {
            switch (src)
            {
                case BuildingStageSource.Depot: return WorldBuildingKind.Depot;
                case BuildingStageSource.AutoGallery: return WorldBuildingKind.AutoGallery;
                case BuildingStageSource.CarWash: return WorldBuildingKind.CarWash;
                case BuildingStageSource.Workshop: return WorldBuildingKind.Workshop;
                case BuildingStageSource.FuelStation: return WorldBuildingKind.FuelStation;
                case BuildingStageSource.HROffice: return WorldBuildingKind.HROffice;
                default: return WorldBuildingKind.CityHQ;
            }
        }

        private void UpdateMarkerHeight(GameObject activeObj)
        {
            if (activeObj == null || string.IsNullOrEmpty(worldMarkerName)) return;
            GameObject spRoot = GameObject.Find("SimplePoly_City_Root");
            if (spRoot == null) return;

            Transform marker = spRoot.transform.Find("World_Building_Markers/" + worldMarkerName);
            if (marker == null) return;

            Renderer[] rends = activeObj.GetComponentsInChildren<Renderer>(false);
            if (rends == null || rends.Length == 0) return;

            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);

            Vector3 p = marker.position;
            p.y = Mathf.Clamp(b.max.y + 1.35f, 3.2f, 12.5f);
            marker.position = p;
        }
    }
}
