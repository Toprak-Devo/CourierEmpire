using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Core;
using CourierEmpire.Progression;
using CourierEmpire.UI;

namespace CourierEmpire.World
{
    /// <summary>
    /// Insa edilmemis bina arsalarinda Construction_Site_Ruin gosterir, tiklama etkilesimini yonetir,
    /// kilitli (?) veya insaata hazir (yesil ok) dunya ustu ikonlarini event-driven olarak gunceller.
    /// </summary>
    public class ConstructionSitePlot : MonoBehaviour
    {
        [SerializeField] private WorldBuildingKind buildingKind;
        [SerializeField] private string worldMarkerName;
        [SerializeField] private Vector3 plotCenter;
        [SerializeField] private GameObject ruinModel;
        [SerializeField] private GameObject level1Model;

        private BoxCollider _clickCollider;
        private Transform _iconCanvasTr;
        private Image _iconCircleImg;
        private Image _arrowImg;
        private Text _lockedQText;
        private Vector3 _iconBaseLocalPos;
        private Camera _cam;

        private bool _isConstructed;
        private bool _isReadyToBuild;
        private bool _subscribed;

        public WorldBuildingKind BuildingKind => buildingKind;
        public Vector3 PlotCenter => plotCenter;

        public void Configure(
            WorldBuildingKind kind,
            string markerName,
            Vector3 center,
            GameObject ruinObj,
            GameObject lvl1Obj)
        {
            buildingKind = kind;
            worldMarkerName = markerName;
            plotCenter = center;
            ruinModel = ruinObj;
            level1Model = lvl1Obj;
        }

        private void Start()
        {
            _cam = Camera.main;
            var mgr = BuildingConstructionManager.EnsureInstance();

            EnsurePlotCollider();
            BuildWorldIcon();

            _isConstructed = mgr.IsConstructed(buildingKind);
            ApplyImmediateVisualState();
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            if (_subscribed)
            {
                if (PlayerLevelSystem.Instance != null)
                    PlayerLevelSystem.Instance.OnLevelUp -= HandleLevelUp;
                if (BuildingConstructionManager.Instance != null)
                    BuildingConstructionManager.Instance.OnBuildingConstructed -= HandleBuildingConstructed;
            }
            _subscribed = false;
        }

        private void SubscribeEvents()
        {
            if (_subscribed) return;
            _subscribed = true;
            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnLevelUp += HandleLevelUp;
            if (BuildingConstructionManager.Instance != null)
                BuildingConstructionManager.Instance.OnBuildingConstructed += HandleBuildingConstructed;
        }

        private void HandleLevelUp(LevelUpEventArgs _) => RefreshIconState();

        private void HandleBuildingConstructed(WorldBuildingKind builtKind)
        {
            if (builtKind != buildingKind || _isConstructed) return;
            _isConstructed = true;

            if (_clickCollider != null) _clickCollider.enabled = false;
            if (_iconCanvasTr != null) _iconCanvasTr.gameObject.SetActive(false);

            // Insaat alanina yumusakca odaklan ve yakinlastir
            IsometricCameraController.Instance?.FocusAndZoomOnWorldPoint(plotCenter, 12.5f, 5.2f);

            BuildingConstructionFX.PlayUpgradeTransition(
                ruinModel,
                level1Model,
                plotCenter,
                1.15f,
                () => SetWorldMarkerVisible(true));
        }

        private void ApplyImmediateVisualState()
        {
            if (_isConstructed)
            {
                if (ruinModel != null) ruinModel.SetActive(false);
                if (_clickCollider != null) _clickCollider.enabled = false;
                if (_iconCanvasTr != null) _iconCanvasTr.gameObject.SetActive(false);
                SetWorldMarkerVisible(true);
            }
            else
            {
                if (ruinModel != null) ruinModel.SetActive(true);
                HideAllBuildingStageModels();
                if (_clickCollider != null) _clickCollider.enabled = true;
                if (_iconCanvasTr != null) _iconCanvasTr.gameObject.SetActive(true);
                SetWorldMarkerVisible(false);
                RefreshIconState();
            }
        }

        private void HideAllBuildingStageModels()
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                GameObject ch = transform.GetChild(i).gameObject;
                if (ch == ruinModel || ch.name == "PlotStatusCanvas") continue;
                ch.SetActive(false);
            }
        }

        private void RefreshIconState()
        {
            if (_isConstructed || BuildingConstructionManager.Instance == null) return;
            _isReadyToBuild = BuildingConstructionManager.Instance.IsUnlockedForConstruction(buildingKind, out _);

            if (_iconCircleImg != null)
            {
                _iconCircleImg.color = _isReadyToBuild
                    ? ModernPalette.RepairGreen
                    : new Color(0.58f, 0.63f, 0.70f, 0.76f);
            }
            if (_arrowImg != null) _arrowImg.gameObject.SetActive(_isReadyToBuild);
            if (_lockedQText != null) _lockedQText.gameObject.SetActive(!_isReadyToBuild);
        }

        private void LateUpdate()
        {
            if (_isConstructed || _iconCanvasTr == null) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            _iconCanvasTr.forward = _cam.transform.forward;
            float bob = _isReadyToBuild ? Mathf.Sin(Time.time * 3.6f + plotCenter.x) * 0.28f : 0f;
            _iconCanvasTr.localPosition = _iconBaseLocalPos + new Vector3(0f, bob, 0f);
        }

        private void OnMouseUpAsButton()
        {
            if (_isConstructed) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            AudioManager.Instance?.PlayClick();
            var mgr = BuildingConstructionManager.EnsureInstance();
            if (!mgr.IsUnlockedForConstruction(buildingKind, out int reqLvl))
            {
                WarningPopupUI.ShowLockedBuilding(reqLvl);
                return;
            }

            ConstructionPopupUI.EnsureInstance().OpenForPlot(this);
        }

        private void EnsurePlotCollider()
        {
            _clickCollider = GetComponent<BoxCollider>();
            if (_clickCollider == null) _clickCollider = gameObject.AddComponent<BoxCollider>();
            _clickCollider.center = transform.InverseTransformPoint(plotCenter + new Vector3(0f, 1.4f, 0f));
            _clickCollider.size = new Vector3(8.2f, 3.0f, 8.2f);
            _clickCollider.isTrigger = true;
        }

        private void BuildWorldIcon()
        {
            GameObject cGo = new GameObject("PlotStatusCanvas");
            cGo.transform.SetParent(transform, false);
            cGo.transform.position = plotCenter + new Vector3(0f, 3.4f, 0f);
            cGo.transform.localScale = Vector3.one * 0.022f;
            _iconBaseLocalPos = cGo.transform.localPosition;

            Canvas c = cGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 20;

            RectTransform crt = cGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(88f, 88f);

            _iconCircleImg = cGo.AddComponent<Image>();
            _iconCircleImg.sprite = WorldBuildingStatusProvider.GetCircleSprite();
            _iconCircleImg.raycastTarget = false;
            ModernUIKit.AddSoftShadow(cGo, -4f);

            // Hazir durumu: modern dolgulu yesil yukari ok ikonu
            _arrowImg = UIKenneyIcons.PlaceIcon(
                cGo.transform, "up", Color.white,
                new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f), "ReadyUpArrow");

            // Kilitli durumu: soluk "?" ikonu
            GameObject qGo = new GameObject("LockedQ");
            qGo.transform.SetParent(cGo.transform, false);
            _lockedQText = qGo.AddComponent<Text>();
            _lockedQText.font = UITheme.GetFont(UIFontWeight.Bold);
            _lockedQText.text = "?";
            _lockedQText.fontSize = 44;
            _lockedQText.color = new Color(0.95f, 0.96f, 0.98f, 0.88f);
            _lockedQText.alignment = TextAnchor.MiddleCenter;
            _lockedQText.raycastTarget = false;
            UIStyleHelper.SetAnchors(_lockedQText.rectTransform, Vector2.zero, Vector2.one);

            _iconCanvasTr = cGo.transform;
        }

        private void SetWorldMarkerVisible(bool visible)
        {
            if (string.IsNullOrEmpty(worldMarkerName)) return;
            GameObject spRoot = GameObject.Find("SimplePoly_City_Root");
            if (spRoot == null) return;
            Transform marker = spRoot.transform.Find("World_Building_Markers/" + worldMarkerName);
            if (marker != null) marker.gameObject.SetActive(visible);
        }
    }
}
