using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.RepairShop;
using CourierEmpire.UI;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.World
{
    /// <summary>
    /// 5 ana binanin (Depo, Galeri, Yikama, Atolye, Merkez) uzerinde modern UI baloncugu ve
    /// yuvarlak seviye rozeti gosterir. Yukseltilebilir oldugunda rozet yesile doner (event-driven).
    /// </summary>
    public class WorldBuildingMarker : MonoBehaviour
    {
        private WorldBuildingKind _kind;
        private string _labelText;
        private Color _accentColor;
        private GameTab _targetTab;

        private Transform _canvasTr;
        private Image _levelCircleImg;
        private Text _levelText;
        private Image _upgradeArrowImg;
        private Vector3 _baseLocalPos;
        private Camera _cam;
        private bool _canUpgrade;
        private bool _subscribed;
        private bool _wasUpgrading;
        private float _upgradeTimerTick;

        public static WorldBuildingMarker Create(
            Transform parent,
            string name,
            Vector3 worldPos,
            string label,
            Color accentColor,
            GameTab targetTab,
            WorldBuildingKind kind)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(4.8f, 2.4f, 4.8f);
            col.center = Vector3.zero;
            col.isTrigger = true;

            WorldBuildingMarker marker = go.AddComponent<WorldBuildingMarker>();
            marker.Setup(label, accentColor, targetTab, kind);
            return marker;
        }

        private void Setup(string label, Color accentColor, GameTab targetTab, WorldBuildingKind kind)
        {
            _labelText = label;
            _accentColor = accentColor;
            _targetTab = targetTab;
            _kind = kind;
            _baseLocalPos = transform.localPosition;
            _cam = Camera.main;

            BuildModernBubbleUI();
            SubscribeEvents();
            RefreshBadgeState();

            if (BuildingConstructionManager.EnsureInstance() != null
                && !BuildingConstructionManager.Instance.IsConstructed(_kind))
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private void BuildModernBubbleUI()
        {
            GameObject canvasGo = new GameObject("MarkerCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localScale = Vector3.one * 0.017f;

            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 18;

            RectTransform crt = canvasGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(310f, 82f);

            // Ana modern baloncuk karti (koyu lacivert + Kenney 9-slice + belirgin drop shadow + ince border)
            Sprite pillSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : UIKenneySkin.CardSurface;
            Image bg = canvasGo.AddComponent<Image>();
            bg.sprite = pillSpr;
            bg.type = pillSpr != null ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = new Color(0.068f, 0.118f, 0.196f, 0.96f);
            bg.raycastTarget = false;

            Outline cardOut = canvasGo.AddComponent<Outline>();
            cardOut.effectColor = new Color(1f, 1f, 1f, 0.26f);
            cardOut.effectDistance = new Vector2(1.5f, -1.5f);

            Shadow cardSh = canvasGo.AddComponent<Shadow>();
            cardSh.effectColor = new Color(0.01f, 0.02f, 0.05f, 0.48f);
            cardSh.effectDistance = new Vector2(0f, -6f);

            // Alt pin isaretci oku (binayi gosterir)
            GameObject tailGo = new GameObject("BubbleTail");
            tailGo.transform.SetParent(canvasGo.transform, false);
            Image tailImg = tailGo.AddComponent<Image>();
            tailImg.color = new Color(0.068f, 0.118f, 0.196f, 0.96f);
            tailImg.raycastTarget = false;
            Shadow tailSh = tailGo.AddComponent<Shadow>();
            tailSh.effectColor = new Color(0.01f, 0.02f, 0.05f, 0.42f);
            tailSh.effectDistance = new Vector2(0f, -4f);
            RectTransform tailRt = tailImg.rectTransform;
            tailRt.anchorMin = new Vector2(0.5f, 0f);
            tailRt.anchorMax = new Vector2(0.5f, 0f);
            tailRt.sizeDelta = new Vector2(22f, 22f);
            tailRt.anchoredPosition = new Vector2(0f, -5f);
            tailRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tailGo.transform.SetAsFirstSibling();

            // Ust ince vurgu seridi
            Image accentBar = UIStyleHelper.CreatePanel(
                canvasGo.transform, "AccentStrip", _accentColor, UIKenneySkin.ButtonFlat,
                new Vector2(0.06f, 0.91f), new Vector2(0.94f, 0.99f), false);
            accentBar.raycastTarget = false;

            // Sol yuvarlak seviye rozeti (belirgin halka cerceveli; yukseltilebilirken yesil)
            GameObject circleGo = new GameObject("LevelCircle");
            circleGo.transform.SetParent(canvasGo.transform, false);
            _levelCircleImg = circleGo.AddComponent<Image>();
            _levelCircleImg.sprite = WorldBuildingStatusProvider.GetCircleSprite();
            _levelCircleImg.color = Color.white;
            _levelCircleImg.raycastTarget = false;
            Outline ringOut = circleGo.AddComponent<Outline>();
            ringOut.effectColor = new Color(1f, 1f, 1f, 0.65f);
            ringOut.effectDistance = new Vector2(2f, -2f);
            RectTransform circleRt = _levelCircleImg.rectTransform;
            circleRt.anchorMin = new Vector2(0f, 0.5f);
            circleRt.anchorMax = new Vector2(0f, 0.5f);
            circleRt.sizeDelta = new Vector2(60f, 60f);
            circleRt.anchoredPosition = new Vector2(40f, -1f);
            ModernUIKit.AddSoftShadow(circleGo, -3f);

            GameObject lvlTxtGo = new GameObject("LvlTxt");
            lvlTxtGo.transform.SetParent(circleGo.transform, false);
            _levelText = lvlTxtGo.AddComponent<Text>();
            _levelText.font = UITheme.GetFont(UIFontWeight.Bold);
            _levelText.text = "1";
            _levelText.fontSize = 28;
            _levelText.fontStyle = FontStyle.Bold;
            _levelText.color = ModernPalette.HeaderNavy;
            _levelText.alignment = TextAnchor.MiddleCenter;
            _levelText.raycastTarget = false;
            UIStyleHelper.SetAnchors(_levelText.rectTransform, Vector2.zero, Vector2.one);

            // Bina ismi
            GameObject txtGo = new GameObject("NameLbl");
            txtGo.transform.SetParent(canvasGo.transform, false);
            Text nameTxt = txtGo.AddComponent<Text>();
            nameTxt.font = UITheme.GetFont(UIFontWeight.Bold);
            nameTxt.text = _labelText;
            nameTxt.fontSize = 30;
            nameTxt.fontStyle = FontStyle.Bold;
            nameTxt.color = Color.white;
            nameTxt.alignment = TextAnchor.MiddleCenter;
            nameTxt.raycastTarget = false;
            UIStyleHelper.SetAnchors(nameTxt.rectTransform, new Vector2(0.26f, 0.08f), new Vector2(0.84f, 0.88f));

            // Sag ustte yesil yukari ok rozeti (yalnizca yukseltilebilirken gorunur)
            _upgradeArrowImg = UIKenneyIcons.PlaceIcon(
                canvasGo.transform, "up", ModernPalette.RepairGreen,
                new Vector2(0.83f, 0.22f), new Vector2(0.96f, 0.78f), "UpgradeUpArrow");
            if (_upgradeArrowImg != null) _upgradeArrowImg.gameObject.SetActive(false);

            _canvasTr = canvasGo.transform;
        }

        private void SubscribeEvents()
        {
            if (_subscribed) return;
            _subscribed = true;

            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded += HandleWarehouseUpgraded;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += RefreshBadgeState;
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged += RefreshBadgeState;
            if (RepairShopManager.Instance != null)
                RepairShopManager.Instance.OnRepairShopStateChanged += RefreshBadgeState;
            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnLevelUp += HandleLevelUp;
            if (FuelStationManager.Instance != null)
                FuelStationManager.Instance.OnFuelStationStateChanged += RefreshBadgeState;
            if (BusinessManager.Instance != null)
                BusinessManager.Instance.OnBusinessesChanged += RefreshBadgeState;
        }

        private void UnsubscribeEvents()
        {
            if (!_subscribed) return;
            _subscribed = false;

            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded -= HandleWarehouseUpgraded;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= RefreshBadgeState;
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged -= RefreshBadgeState;
            if (RepairShopManager.Instance != null)
                RepairShopManager.Instance.OnRepairShopStateChanged -= RefreshBadgeState;
            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnLevelUp -= HandleLevelUp;
            if (FuelStationManager.Instance != null)
                FuelStationManager.Instance.OnFuelStationStateChanged -= RefreshBadgeState;
            if (BusinessManager.Instance != null)
                BusinessManager.Instance.OnBusinessesChanged -= RefreshBadgeState;
        }

        private void HandleMoneyChanged(double _) => RefreshBadgeState();
        private void HandleWarehouseUpgraded(int _) => RefreshBadgeState();
        private void HandleLevelUp(LevelUpEventArgs _) => RefreshBadgeState();

        public void RefreshBadgeState()
        {
            WorldBuildingStatusProvider.GetStatus(_kind, out int level, out bool canUpgrade);
            _canUpgrade = canUpgrade;

            if (_levelText != null)
            {
                _levelText.text = level.ToString();
                _levelText.color = canUpgrade ? Color.white : ModernPalette.HeaderNavy;
            }

            if (_levelCircleImg != null)
            {
                _levelCircleImg.color = canUpgrade ? ModernPalette.RepairGreen : Color.white;
                if (!canUpgrade) _levelCircleImg.rectTransform.localScale = Vector3.one;
            }

            if (_upgradeArrowImg != null)
            {
                _upgradeArrowImg.gameObject.SetActive(canUpgrade);
                if (!canUpgrade) _upgradeArrowImg.rectTransform.localScale = Vector3.one;
            }
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam != null && _canvasTr != null)
            {
                _canvasTr.forward = _cam.transform.forward;
                float bob = Mathf.Sin(Time.time * 2.2f + _baseLocalPos.x) * 0.14f;
                transform.localPosition = _baseLocalPos + new Vector3(0f, bob, 0f);

                if (_canUpgrade && (!_wasUpgrading || (BuildingConstructionManager.Instance != null && BuildingConstructionManager.Instance.IsReadyToComplete(_kind))))
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 5.2f) * 0.10f;
                    if (_levelCircleImg != null) _levelCircleImg.rectTransform.localScale = Vector3.one * pulse;
                    if (_upgradeArrowImg != null)
                    {
                        _upgradeArrowImg.rectTransform.localScale = Vector3.one * pulse;
                        float arrowBob = Mathf.Sin(Time.time * 6.0f) * 4.5f;
                        _upgradeArrowImg.rectTransform.anchoredPosition = new Vector2(0f, arrowBob);
                    }
                }

                // Insaat / yukseltme suresi devam ediyorsa geri sayim, sure dolduysa yesil ok + '✓' goster
                _upgradeTimerTick += Time.unscaledDeltaTime;
                if (_upgradeTimerTick >= 1f)
                {
                    _upgradeTimerTick = 0f;
                    var bcm = BuildingConstructionManager.Instance;
                    bool upgrading = bcm != null && bcm.IsUpgrading(_kind);
                    bool ready = bcm != null && bcm.IsReadyToComplete(_kind);
                    if (ready)
                    {
                        _wasUpgrading = true;
                        _canUpgrade = true;
                        if (_levelText != null)
                        {
                            _levelText.text = "✓";
                            _levelText.color = Color.white;
                        }
                        if (_levelCircleImg != null)
                            _levelCircleImg.color = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981
                        if (_upgradeArrowImg != null)
                            _upgradeArrowImg.gameObject.SetActive(true);
                    }
                    else if (upgrading)
                    {
                        _wasUpgrading = true;
                        float rem = bcm.GetRemainingUpgradeSeconds(_kind);
                        if (_levelText != null)
                        {
                            _levelText.text = BuildingConstructionManager.FormatCountdown(rem);
                            _levelText.color = Color.white;
                        }
                        if (_levelCircleImg != null)
                            _levelCircleImg.color = new Color(0.961f, 0.722f, 0.180f, 1f); // amber
                        if (_upgradeArrowImg != null)
                            _upgradeArrowImg.gameObject.SetActive(false);
                    }
                    else if (_wasUpgrading)
                    {
                        _wasUpgrading = false;
                        RefreshBadgeState();
                    }
                }
            }
        }

        private void OnMouseUpAsButton()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (BuildingConstructionManager.Instance != null
                && !BuildingConstructionManager.Instance.IsConstructed(_kind))
            {
                if (!BuildingConstructionManager.Instance.IsUnlockedForConstruction(_kind, out int reqLvl))
                    WarningPopupUI.ShowLockedBuilding(reqLvl);
                else
                    WarningPopupUI.ShowNotBuilt();
                return;
            }

            AudioManager.Instance?.PlayClick();
            if (_kind == WorldBuildingKind.AutoGallery && VehicleGalleryModal.Instance != null)
            {
                VehicleGalleryModal.Instance.OpenGallery();
                return;
            }
            if (_kind == WorldBuildingKind.Workshop)
            {
                UIManager.Instance?.OpenRepairShop();
                return;
            }
            if (_kind == WorldBuildingKind.FuelStation)
            {
                FuelStationPanelUI.EnsureInstance()?.OpenFuelStation();
                return;
            }
            UIManager.Instance?.SwitchTab(_targetTab);
        }
    }

    public class CityWorldEnhancer : MonoBehaviour
    {
        private void Start()
        {
            GameObject spRoot = GameObject.Find("SimplePoly_City_Root");
            if (spRoot == null) return;

            Transform markersRoot = spRoot.transform.Find("World_Building_Markers");
            if (markersRoot == null)
            {
                GameObject mGo = new GameObject("World_Building_Markers");
                mGo.transform.SetParent(spRoot.transform, false);
                markersRoot = mGo.transform;

                float depotY = ComputeRoofMarkerY(spRoot.transform, "City_Blocks_36/Block_1_2/AnaDepo_CustomModel", 5.4f);
                WorldBuildingMarker.Create(
                    markersRoot, "Marker_Depot", new Vector3(-18f, depotY, -6f),
                    "DEPO", ModernPalette.PrimaryTeal, GameTab.Warehouses, WorldBuildingKind.Depot);

                float carWashY = ComputeRoofMarkerY(spRoot.transform, "City_Blocks_36/Block_2_2/CarWash_CustomModel", 4.8f);
                WorldBuildingMarker.Create(
                    markersRoot, "Marker_CarWash", new Vector3(-6f, carWashY, -6f),
                    "YIKAMA", ModernPalette.UpgradeBlue, GameTab.CarWash, WorldBuildingKind.CarWash);

                float galleryY = ComputeRoofMarkerY(spRoot.transform, "City_Blocks_36/Block_1_3/AutoGallery_CustomModel", 5.0f);
                WorldBuildingMarker.Create(
                    markersRoot, "Marker_Gallery", new Vector3(-18f, galleryY, 6f),
                    "GALERİ", ModernPalette.WarningOrange, GameTab.Vehicles, WorldBuildingKind.AutoGallery);

                float workshopY = ComputeRoofMarkerY(spRoot.transform, "City_Blocks_36/Block_2_1/Workshop_CustomModel", 4.8f);
                WorldBuildingMarker.Create(
                    markersRoot, "Marker_Workshop", new Vector3(-6f, workshopY, -18f),
                    "ATÖLYE", ModernPalette.AmberGold, GameTab.Vehicles, WorldBuildingKind.Workshop);

                float hqY = ComputeRoofMarkerY(spRoot.transform, "City_Blocks_36/Block_2_3/CityHQ_CustomModel", 5.8f);
                WorldBuildingMarker.Create(
                    markersRoot, "Marker_CityHQ", new Vector3(-6f, hqY, 6f),
                    "MERKEZ", ModernPalette.HeaderNavyMid, GameTab.Profile, WorldBuildingKind.CityHQ);

                float fuelY = ComputeRoofMarkerY(spRoot.transform, "City_Blocks_36/Block_1_1/FuelStation_CustomModel", 5.0f);
                WorldBuildingMarker.Create(
                    markersRoot, "Marker_FuelStation", new Vector3(-18f, fuelY, -18f),
                    "BENZİNLİK", ModernPalette.DangerRed, GameTab.Home, WorldBuildingKind.FuelStation);

                float hrY = ComputeRoofMarkerY(spRoot.transform, "City_Blocks_36/Block_3_3/HROffice_CustomModel", 5.2f);
                WorldBuildingMarker.Create(
                    markersRoot, "Marker_HROffice", new Vector3(6f, hrY, 6f),
                    "İK OFİSİ", ModernPalette.PrimaryTeal, GameTab.Drivers, WorldBuildingKind.HROffice);
            }

            if (CityTrafficManager.Instance == null)
            {
                GameObject trafficGo = new GameObject("City_Traffic_Manager");
                trafficGo.transform.SetParent(spRoot.transform, false);
                trafficGo.AddComponent<CityTrafficManager>();
            }

            MapBonusManager.EnsureInstance();
            OfflineEarningsManager.EnsureInstance();
        }

        private static float ComputeRoofMarkerY(Transform cityRoot, string relativePath, float fallbackY)
        {
            Transform target = cityRoot.Find(relativePath);
            if (target == null) return fallbackY;
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(false);
            if (renderers == null || renderers.Length == 0)
                renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return fallbackY;

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return Mathf.Clamp(b.max.y + 1.35f, 3.2f, 12.5f);
        }
    }
}
