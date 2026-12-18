using UnityEngine;

namespace CourierEmpire.Warehouse
{
    /// <summary>
    /// Depo seviyesine gore Ana Depo 3D modelini (Lv.1 / Lv.10+) event-driven olarak degistirir.
    /// </summary>
    public class DepotVisualStageController : MonoBehaviour
    {
        [SerializeField] private GameObject level1Model;
        [SerializeField] private GameObject level10Model;
        [SerializeField] private int tier2UnlockLevel = 10;

        private bool _subscribed;

        public void Configure(GameObject lvl1, GameObject lvl10, int unlockLevel = 10)
        {
            level1Model = lvl1;
            level10Model = lvl10;
            tier2UnlockLevel = Mathf.Max(2, unlockLevel);
            ApplyStage(1);
        }

        private void Start()
        {
            var wm = WarehouseManager.Instance;
            if (wm != null)
            {
                wm.OnWarehouseUpgraded += HandleWarehouseUpgraded;
                _subscribed = true;
                ApplyStage(wm.WarehouseLevel);
            }
            else
            {
                ApplyStage(1);
            }
        }

        private void OnDestroy()
        {
            if (_subscribed && WarehouseManager.Instance != null)
            {
                WarehouseManager.Instance.OnWarehouseUpgraded -= HandleWarehouseUpgraded;
            }
            _subscribed = false;
        }

        private void HandleWarehouseUpgraded(int newLevel)
        {
            ApplyStage(newLevel);
        }

        public void ApplyStage(int warehouseLevel)
        {
            bool useTier2 = warehouseLevel >= tier2UnlockLevel && level10Model != null;

            if (level1Model != null) level1Model.SetActive(!useTier2);
            if (level10Model != null) level10Model.SetActive(useTier2);

            GameObject activeModel = useTier2 ? level10Model : level1Model;
            UpdateDepotMarkerHeight(activeModel);
        }

        private static void UpdateDepotMarkerHeight(GameObject activeModel)
        {
            if (activeModel == null) return;

            GameObject spRoot = GameObject.Find("SimplePoly_City_Root");
            if (spRoot == null) return;

            Transform marker = spRoot.transform.Find("World_Building_Markers/Marker_Depot");
            if (marker == null) return;

            Renderer[] renderers = activeModel.GetComponentsInChildren<Renderer>(false);
            if (renderers == null || renderers.Length == 0) return;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);

            Vector3 pos = marker.position;
            pos.y = Mathf.Clamp(b.max.y + 1.35f, 3.2f, 10.5f);
            marker.position = pos;
        }
    }
}
