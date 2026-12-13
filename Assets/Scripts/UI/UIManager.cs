using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Company;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Regions;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.UI
{
    public enum GameTab
    {
        Home = 0,
        Vehicles = 1,
        Drivers = 2,
        Warehouses = 3,
        Profile = 4
    }

    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Ust HUD Kapsulleri")]
        public Text txtCompanyLevel;
        public Text txtXpProgress;
        public Slider sliderCompanyXp;
        public Text txtMoney;
        public Text txtGems;
        public Button btnAddMoneyBonus;
        public Button btnAddGemsBonus;
        public Button btnDailyGift;
        public GameObject dailyGiftBadge;

        [Header("Sol Yuvarlak Ikonlu Ozet Butonu")]
        public Button btnToggleDashboard;
        public GameObject homeDashboardContainer;
        public Text txtDailyEarnings;
        public Text txtGrowthBadge;
        public Text txtHourlyIncome;
        public Text txtQuestTitle;
        public Text txtQuestProgress;
        public Slider sliderQuestProgress;
        public Button btnViewDeliveries;
        public Text txtViewDeliveriesBtn;
        public Image imgActiveVehicleCard;
        public Text txtActiveVehicleName;
        public Text txtActiveVehicleLevel;
        public Button btnCardUpgradeVehicle;
        public Text txtCardUpgradePrice;

        [Header("Alt Cekmece Panelleri")]
        public GameObject modalBackdrop;
        public Button btnCloseModal;
        public GameObject panelVehicles;
        public GameObject panelDrivers;
        public GameObject panelWarehouses;
        public GameObject panelProfile;
        public GameObject panelSettingsSub;

        [Header("5 Sekmeli Alt Navigasyon Dock")]
        public List<Button> navButtons = new List<Button>();
        public List<Image> navButtonBackgrounds = new List<Image>();
        public List<Image> navButtonIcons = new List<Image>();
        public List<Text> navButtonLabels = new List<Text>();

        [Header("Araclar, Galeri & Filo Seviyesi")]
        public Text txtFleetHeader;
        public Button btnOpenVehicleGallery;
        public Text txtOpenVehicleGallery;
        public Button btnUpgradeGallery;
        public Text txtUpgradeGallery;
        public Button btnUpgradeFleet;
        public Text txtUpgradeFleet;
        public Button btnUpgradeSpeed;
        public Text txtUpgradeSpeed;
        public Button btnUpgradeIncome;
        public Text txtUpgradeIncome;

        [Header("Depo & Bolgeler")]
        public Button btnUpgradeWarehouse;
        public Text txtUpgradeWarehouse;
        public List<Button> regionUnlockButtons = new List<Button>();
        public List<Text> regionButtonTexts = new List<Text>();

        [Header("Profil & Ayarlar Kontrolleri")]
        public Text txtProfileTitleName;
        public Text txtProfileStats;
        public Button btnOpenSettingsSub;
        public Button btnBackToProfile;
        public SlideToggleSwitch toggleSfxSwitch;
        public SlideToggleSwitch toggleMusicSwitch;
        public Button btnResetSave;

        [Header("Offline Kazanc Popup")]
        public GameObject offlinePopupOverlay;
        public Text txtOfflineDetail;
        public Button btnCollectOffline;

        private GameTab _activeTab = GameTab.Home;
        private bool _isDashboardExpanded;
        private Sprite _sharedCardSprite;

        // Sehir/Depolar icindeki alt sekmeler: Depo/Bolgeler <-> Oto Yikama
        private GameObject _warehouseSubContainer;
        private GameObject _carWashSubContainer;
        private CarWashPanelUI _carWashPanelUI;
        private Button _btnCitySubWarehouse;
        private Image _imgCitySubWarehouse;
        private Button _btnCitySubCarWash;
        private Image _imgCitySubCarWash;
        private Text _txtCitySubCarWash;
        private bool _showingCarWashSubTab;

        // Sehir Prestij Butonlari
        private readonly List<Button> _cityHubButtons = new List<Button>(3);
        private readonly List<Image> _cityHubBackgrounds = new List<Image>(3);
        private readonly List<Text> _cityHubLabels = new List<Text>(3);

        // Kayit Sifirlama Onay Modali
        private GameObject _confirmResetModal;

        private static readonly Color ColNavActive = new Color(0.08f, 0.78f, 0.80f, 1f);
        private static readonly Color ColNavInactiveBg = new Color(1f, 1f, 1f, 0f);
        private static readonly Color ColNavInactiveContent = new Color(0.24f, 0.29f, 0.38f, 1f);
        private static readonly Color ColSubInactive = new Color(0.18f, 0.24f, 0.34f, 1f);
        private static readonly Color ColGreen = new Color(0.16f, 0.74f, 0.36f, 1f);
        private static readonly Color ColAmber = new Color(0.95f, 0.56f, 0.06f, 1f);
        private static readonly Color ColDisabled = new Color(0.36f, 0.40f, 0.48f, 1f);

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
            InitializeNonDestructiveEnhancements();
            BindEvents();
            _isDashboardExpanded = false;
            SwitchTab(GameTab.Home);
            RefreshAllUI();

            if (OfflineManager.Instance != null && OfflineManager.Instance.HasPendingOfflinePopup)
            {
                ShowOfflinePopup(OfflineManager.Instance.PendingOfflineDuration, OfflineManager.Instance.PendingOfflineReward);
            }
        }

        private void OnDestroy()
        {
            UnbindManagerEvents();
            if (Instance == this) Instance = null;
        }

        private void InitializeNonDestructiveEnhancements()
        {
            // Sahnenin kendi orijinal test edilmis sprite'ini al (asla bozuk procedural 9-slice kullanma!)
            if (btnOpenVehicleGallery != null)
            {
                var img = btnOpenVehicleGallery.GetComponent<Image>();
                if (img != null) _sharedCardSprite = img.sprite;
            }

            // Eski 7 sekmeli cakisan Bottom_Nav_Bar'i kapat
            Transform legacyNav = transform.Find("Bottom_Nav_Bar");
            if (legacyNav != null) legacyNav.gameObject.SetActive(false);

#if !UNITY_EDITOR
            if (btnAddMoneyBonus != null) btnAddMoneyBonus.gameObject.SetActive(false);
            if (btnAddGemsBonus != null) btnAddGemsBonus.gameObject.SetActive(false);
#endif

            // Panel_Vehicles icine eksik Hiz & Gelir butonlarini duzgunce yerlestir
            EnhanceVehiclesPanel();

            // Panel_Warehouses icine [Depo & Bolgeler | Oto Yikama] ve Sehirler ekle
            EnhanceWarehousesPanel();

            // Kayit sifirlama 2 adimli onay modali
            BuildConfirmResetModal();
        }

        private void EnhanceVehiclesPanel()
        {
            if (panelVehicles == null) return;

            if (btnOpenVehicleGallery != null)
                UIStyleHelper.SetAnchors(btnOpenVehicleGallery.GetComponent<RectTransform>(), new Vector2(0.04f, 0.49f), new Vector2(0.96f, 0.66f));

            if (btnUpgradeGallery != null)
                UIStyleHelper.SetAnchors(btnUpgradeGallery.GetComponent<RectTransform>(), new Vector2(0.04f, 0.27f), new Vector2(0.49f, 0.45f));

            if (btnUpgradeFleet != null)
                UIStyleHelper.SetAnchors(btnUpgradeFleet.GetComponent<RectTransform>(), new Vector2(0.51f, 0.27f), new Vector2(0.96f, 0.45f));

            if (btnUpgradeSpeed == null)
            {
                btnUpgradeSpeed = UIStyleHelper.CreateButton(
                    panelVehicles.transform, "Btn_UpgradeSpeed", "HIZ YÜKSELT",
                    new Color(0.14f, 0.56f, 0.86f, 1f), _sharedCardSprite,
                    new Vector2(0.04f, 0.05f), new Vector2(0.49f, 0.23f),
                    out txtUpgradeSpeed, 15, 22);
            }

            if (btnUpgradeIncome == null)
            {
                btnUpgradeIncome = UIStyleHelper.CreateButton(
                    panelVehicles.transform, "Btn_UpgradeIncome", "GELİR YÜKSELT",
                    new Color(0.18f, 0.68f, 0.36f, 1f), _sharedCardSprite,
                    new Vector2(0.51f, 0.05f), new Vector2(0.96f, 0.23f),
                    out txtUpgradeIncome, 15, 22);
            }
        }

        private void EnhanceWarehousesPanel()
        {
            if (panelWarehouses == null) return;

            Transform headerTr = panelWarehouses.transform.Find("Header");
            if (headerTr != null)
            {
                Text hTxt = headerTr.GetComponent<Text>();
                if (hTxt != null) hTxt.text = "DEPO, BÖLGELER & OTO YIKAMA";
            }

            // Ust alt-sekme seridi: [DEPO & BOLGELER] | [OTO YIKAMA]
            _btnCitySubWarehouse = UIStyleHelper.CreateButton(
                panelWarehouses.transform, "SubTab_Warehouse", "DEPO & BÖLGELER",
                ColNavActive, _sharedCardSprite,
                new Vector2(0.04f, 0.70f), new Vector2(0.49f, 0.79f), out _, 14, 20);
            _imgCitySubWarehouse = _btnCitySubWarehouse.GetComponent<Image>();
            _btnCitySubWarehouse.onClick.AddListener(() => SetCitySubTab(false));

            _btnCitySubCarWash = UIStyleHelper.CreateButton(
                panelWarehouses.transform, "SubTab_CarWash", "OTO YIKAMA",
                ColSubInactive, _sharedCardSprite,
                new Vector2(0.51f, 0.70f), new Vector2(0.96f, 0.79f), out _txtCitySubCarWash, 14, 20);
            _imgCitySubCarWash = _btnCitySubCarWash.GetComponent<Image>();
            _btnCitySubCarWash.onClick.AddListener(() => SetCitySubTab(true));

            // 1. Depo, Bolgeler ve Sehirler kapsayicisi
            GameObject whContainer = new GameObject("Warehouse_SubContainer");
            whContainer.transform.SetParent(panelWarehouses.transform, false);
            UIStyleHelper.SetAnchors(whContainer.AddComponent<RectTransform>(), new Vector2(0f, 0.02f), new Vector2(1f, 0.68f));
            _warehouseSubContainer = whContainer;

            if (btnUpgradeWarehouse != null)
            {
                btnUpgradeWarehouse.transform.SetParent(whContainer.transform, false);
                UIStyleHelper.SetAnchors(btnUpgradeWarehouse.GetComponent<RectTransform>(), new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.96f));
            }

            Vector2[] regMins = { new Vector2(0.04f, 0.50f), new Vector2(0.51f, 0.50f), new Vector2(0.04f, 0.26f), new Vector2(0.51f, 0.26f) };
            Vector2[] regMaxs = { new Vector2(0.49f, 0.71f), new Vector2(0.96f, 0.71f), new Vector2(0.49f, 0.47f), new Vector2(0.96f, 0.47f) };

            for (int i = 0; i < regionUnlockButtons.Count && i < 4; i++)
            {
                if (regionUnlockButtons[i] != null)
                {
                    regionUnlockButtons[i].transform.SetParent(whContainer.transform, false);
                    UIStyleHelper.SetAnchors(regionUnlockButtons[i].GetComponent<RectTransform>(), regMins[i], regMaxs[i]);
                }
            }

            _cityHubButtons.Clear();
            _cityHubBackgrounds.Clear();
            _cityHubLabels.Clear();

            var cityMgr = CityPrestigeManager.Instance;
            int cityCount = cityMgr != null ? Mathf.Min(3, cityMgr.Cities.Count) : 3;
            float width = 0.293f;
            float gap = 0.02f;

            for (int i = 0; i < cityCount; i++)
            {
                int capturedIdx = i;
                float xMin = 0.04f + i * (width + gap);
                Button cBtn = UIStyleHelper.CreateButton(
                    whContainer.transform, $"Btn_City_{i}", $"Şehir {i + 1}",
                    new Color(0.22f, 0.28f, 0.40f, 1f), _sharedCardSprite,
                    new Vector2(xMin, 0.02f), new Vector2(xMin + width, 0.23f), out Text cLbl, 13, 19);

                cBtn.onClick.AddListener(() =>
                {
                    if (CityPrestigeManager.Instance != null && CityPrestigeManager.Instance.TryUnlockOrSwitchCity(capturedIdx))
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                    }
                });

                _cityHubButtons.Add(cBtn);
                _cityHubBackgrounds.Add(cBtn.GetComponent<Image>());
                _cityHubLabels.Add(cLbl);
            }

            // 2. Oto Yikama alt kapsayicisi
            GameObject cwContainer = new GameObject("CarWash_SubContainer");
            cwContainer.transform.SetParent(panelWarehouses.transform, false);
            UIStyleHelper.SetAnchors(cwContainer.AddComponent<RectTransform>(), new Vector2(0f, 0.02f), new Vector2(1f, 0.68f));
            _carWashSubContainer = cwContainer;
            _carWashPanelUI = cwContainer.AddComponent<CarWashPanelUI>();
            _carWashPanelUI.Initialize(_sharedCardSprite, transform);

            SetCitySubTab(false, playSound: false);
        }

        private void BuildConfirmResetModal()
        {
            Image overlay = UIStyleHelper.CreatePanel(
                transform, "Confirm_Reset_Modal", new Color(0f, 0f, 0f, 0.72f), null,
                Vector2.zero, Vector2.one, true);

            Canvas c = overlay.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 60;
            overlay.gameObject.AddComponent<GraphicRaycaster>();

            Image card = UIStyleHelper.CreatePanel(
                overlay.transform, "Card", new Color(0.13f, 0.17f, 0.24f, 0.98f), _sharedCardSprite,
                new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.64f), true);

            UIStyleHelper.CreateLabel(
                card.transform, "Title", "KAYDI SIFIRLA?", 22, 32,
                new Color(1f, 0.42f, 0.38f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.94f));

            UIStyleHelper.CreateLabel(
                card.transform, "Desc", "Tüm ilerleme, araçlar, şoförler ve para sıfırlanacak.\nEmin misin?", 16, 22,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.68f));

            Button btnCancel = UIStyleHelper.CreateButton(
                card.transform, "Btn_Cancel", "İPTAL",
                new Color(0.32f, 0.38f, 0.48f, 1f), _sharedCardSprite,
                new Vector2(0.06f, 0.08f), new Vector2(0.47f, 0.29f), out _, 18, 24);
            btnCancel.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _confirmResetModal.SetActive(false); });

            Button btnConfirm = UIStyleHelper.CreateButton(
                card.transform, "Btn_Confirm", "EVET, SIFIRLA",
                new Color(0.84f, 0.22f, 0.22f, 1f), _sharedCardSprite,
                new Vector2(0.53f, 0.08f), new Vector2(0.94f, 0.29f), out _, 18, 24);
            btnConfirm.onClick.AddListener(ExecuteConfirmedReset);

            _confirmResetModal = overlay.gameObject;
            _confirmResetModal.SetActive(false);
        }

        private void SetCitySubTab(bool showCarWash, bool playSound = true)
        {
            if (playSound) AudioManager.Instance?.PlayClick();
            _showingCarWashSubTab = showCarWash;

            if (_warehouseSubContainer != null) _warehouseSubContainer.SetActive(!showCarWash);
            if (_carWashSubContainer != null) _carWashSubContainer.SetActive(showCarWash);
            if (_imgCitySubWarehouse != null) _imgCitySubWarehouse.color = showCarWash ? ColSubInactive : ColNavActive;
            if (_imgCitySubCarWash != null) _imgCitySubCarWash.color = showCarWash ? ColNavActive : ColSubInactive;

            if (showCarWash) _carWashPanelUI?.RefreshAll();
            else RefreshWarehousesPanel();
        }

        public void OpenCarWashTab()
        {
            SwitchTab(GameTab.Warehouses);
            SetCitySubTab(true, playSound: false);
        }

        private void BindEvents()
        {
            if (btnToggleDashboard != null)
            {
                btnToggleDashboard.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _isDashboardExpanded = !_isDashboardExpanded;
                    if (_activeTab != GameTab.Home)
                    {
                        _isDashboardExpanded = true;
                        SwitchTab(GameTab.Home);
                    }
                    else
                    {
                        UpdateDashboardVisibility();
                    }
                });
            }

            for (int i = 0; i < navButtons.Count; i++)
            {
                int index = i;
                if (navButtons[i] != null)
                {
                    navButtons[i].onClick.AddListener(() =>
                    {
                        AudioManager.Instance?.PlayClick();
                        GameTab clicked = (GameTab)index;
                        if (_activeTab == clicked && clicked != GameTab.Home)
                            SwitchTab(GameTab.Home);
                        else
                            SwitchTab(clicked);
                    });
                }
            }

            if (btnCloseModal != null)
                btnCloseModal.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); SwitchTab(GameTab.Home); });

            if (btnDailyGift != null)
                btnDailyGift.onClick.AddListener(() =>
                {
                    if (EconomyManager.Instance != null && EconomyManager.Instance.TryClaimDailyGift())
                    {
                        AudioManager.Instance?.PlayCoin();
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                    }
                });

#if UNITY_EDITOR
            if (btnAddMoneyBonus != null)
                btnAddMoneyBonus.onClick.AddListener(() => { EconomyManager.Instance?.AddMoney(500); AudioManager.Instance?.PlayCoin(); });

            if (btnAddGemsBonus != null)
                btnAddGemsBonus.onClick.AddListener(() => { EconomyManager.Instance?.AddGems(5); AudioManager.Instance?.PlayCoin(); });
#endif

            if (btnViewDeliveries != null)
                btnViewDeliveries.onClick.AddListener(() =>
                {
                    if (OperationsManager.Instance != null && OperationsManager.Instance.IsCurrentQuestCompleted())
                    {
                        OperationsManager.Instance.TryClaimQuestReward();
                        AudioManager.Instance?.PlayCoin();
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                    }
                    else
                    {
                        AudioManager.Instance?.PlayClick();
                        _isDashboardExpanded = false;
                        SwitchTab(GameTab.Drivers);
                    }
                });

            if (btnCardUpgradeVehicle != null)
                btnCardUpgradeVehicle.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); VehicleGalleryModal.Instance?.OpenGallery(); });

            if (btnOpenVehicleGallery != null)
                btnOpenVehicleGallery.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); VehicleGalleryModal.Instance?.OpenGallery(); });

            if (btnUpgradeGallery != null)
                btnUpgradeGallery.onClick.AddListener(() =>
                {
                    if (FleetManager.Instance != null && FleetManager.Instance.TryUpgradeGallery())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                    }
                });

            if (btnUpgradeFleet != null)
                btnUpgradeFleet.onClick.AddListener(() =>
                {
                    if (FleetManager.Instance != null && FleetManager.Instance.TryUpgradeFleet())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                    }
                });

            if (btnUpgradeSpeed != null)
                btnUpgradeSpeed.onClick.AddListener(() =>
                {
                    if (FleetManager.Instance != null && FleetManager.Instance.TryUpgradeSpeed())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                    }
                });

            if (btnUpgradeIncome != null)
                btnUpgradeIncome.onClick.AddListener(() =>
                {
                    if (EconomyManager.Instance != null && EconomyManager.Instance.TryUpgradeIncome())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                    }
                });

            if (btnUpgradeWarehouse != null)
                btnUpgradeWarehouse.onClick.AddListener(() =>
                {
                    if (WarehouseManager.Instance != null && WarehouseManager.Instance.TryUpgradeWarehouse())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                    }
                });

            if (RegionManager.Instance != null)
            {
                var regList = RegionManager.Instance.Regions;
                for (int i = 0; i < regionUnlockButtons.Count && i < regList.Count; i++)
                {
                    string regId = regList[i].regionId;
                    regionUnlockButtons[i].onClick.AddListener(() =>
                    {
                        if (RegionManager.Instance != null && RegionManager.Instance.TryUnlockRegion(regId))
                        {
                            AudioManager.Instance?.PlayUpgrade();
                            SaveManager.Instance?.SaveGame();
                        }
                    });
                }
            }

            if (btnOpenSettingsSub != null)
                btnOpenSettingsSub.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (panelProfile != null) panelProfile.SetActive(false);
                    if (panelSettingsSub != null) panelSettingsSub.SetActive(true);
                });

            if (btnBackToProfile != null)
                btnBackToProfile.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (panelSettingsSub != null) panelSettingsSub.SetActive(false);
                    if (panelProfile != null) panelProfile.SetActive(true);
                });

            if (toggleSfxSwitch != null)
            {
                bool sfxOn = AudioManager.Instance == null || AudioManager.Instance.IsSfxEnabled;
                toggleSfxSwitch.Bind(
                    toggleSfxSwitch.GetComponent<Button>(),
                    toggleSfxSwitch.GetComponent<Image>(),
                    toggleSfxSwitch.transform.Find("Knob")?.GetComponent<RectTransform>(),
                    sfxOn,
                    val => AudioManager.Instance?.SetSfxEnabled(val));
            }

            if (toggleMusicSwitch != null)
            {
                bool musOn = AudioManager.Instance == null || AudioManager.Instance.IsMusicEnabled;
                toggleMusicSwitch.Bind(
                    toggleMusicSwitch.GetComponent<Button>(),
                    toggleMusicSwitch.GetComponent<Image>(),
                    toggleMusicSwitch.transform.Find("Knob")?.GetComponent<RectTransform>(),
                    musOn,
                    val => AudioManager.Instance?.SetMusicEnabled(val));
            }

            if (btnResetSave != null)
                btnResetSave.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (_confirmResetModal != null)
                    {
                        _confirmResetModal.transform.SetAsLastSibling();
                        _confirmResetModal.SetActive(true);
                    }
                });

            if (btnCollectOffline != null && offlinePopupOverlay != null)
                btnCollectOffline.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayCoin();
                    OfflineManager.Instance?.AcknowledgeOfflinePopup();
                    offlinePopupOverlay.SetActive(false);
                });

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
                EconomyManager.Instance.OnUpgradesChanged += HandleStateChanged;
            }
            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted += HandleOrderCompleted;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += HandleStateChanged;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded += HandleWarehouseUpgraded;
            if (RegionManager.Instance != null)
                RegionManager.Instance.OnRegionsChanged += HandleStateChanged;
            if (CityPrestigeManager.Instance != null)
                CityPrestigeManager.Instance.OnCitiesChanged += HandleStateChanged;
            if (OperationsManager.Instance != null)
                OperationsManager.Instance.OnOperationsChanged += HandleStateChanged;
            if (WorldEventsManager.Instance != null)
                WorldEventsManager.Instance.OnVipCrateCollected += HandleVipCrateCollected;
            if (OfflineManager.Instance != null)
                OfflineManager.Instance.OnOfflineEarningsCalculated += ShowOfflinePopup;
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged += HandleStateChanged;
        }

        private void UnbindManagerEvents()
        {
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
                EconomyManager.Instance.OnUpgradesChanged -= HandleStateChanged;
            }
            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted -= HandleOrderCompleted;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= HandleStateChanged;
            if (WarehouseManager.Instance != null)
                WarehouseManager.Instance.OnWarehouseUpgraded -= HandleWarehouseUpgraded;
            if (RegionManager.Instance != null)
                RegionManager.Instance.OnRegionsChanged -= HandleStateChanged;
            if (CityPrestigeManager.Instance != null)
                CityPrestigeManager.Instance.OnCitiesChanged -= HandleStateChanged;
            if (OperationsManager.Instance != null)
                OperationsManager.Instance.OnOperationsChanged -= HandleStateChanged;
            if (WorldEventsManager.Instance != null)
                WorldEventsManager.Instance.OnVipCrateCollected -= HandleVipCrateCollected;
            if (OfflineManager.Instance != null)
                OfflineManager.Instance.OnOfflineEarningsCalculated -= ShowOfflinePopup;
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged -= HandleStateChanged;
        }

        private void HandleMoneyChanged(double _) => RefreshAllUI();
        private void HandleStateChanged() => RefreshAllUI();
        private void HandleWarehouseUpgraded(int _) => RefreshAllUI();
        private void HandleVipCrateCollected(Vector3 _, double __) => RefreshAllUI();
        private void HandleOrderCompleted(DeliveryOrder _) { AudioManager.Instance?.PlayCoin(); RefreshAllUI(); }

        private void ExecuteConfirmedReset()
        {
            AudioManager.Instance?.PlayClick();
            if (_confirmResetModal != null) _confirmResetModal.SetActive(false);
            SaveManager.Instance?.ResetSaveData();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void ShowOfflinePopup(TimeSpan elapsed, double reward)
        {
            if (offlinePopupOverlay == null) return;
            if (txtOfflineDetail != null)
            {
                string timeLabel = elapsed.TotalHours >= 1.0
                    ? $"{(int)elapsed.TotalHours} sa {elapsed.Minutes} dk"
                    : $"{Mathf.Max(1, elapsed.Minutes)} dk {elapsed.Seconds} sn";
                txtOfflineDetail.text = $"Yokken ({timeLabel}) kuryelerin çalıştı!\nKazanılan: +₺{reward:N0}";
            }
            offlinePopupOverlay.transform.SetAsLastSibling();
            offlinePopupOverlay.SetActive(true);
            RefreshAllUI();
        }

        private void UpdateDashboardVisibility()
        {
            bool showDash = (_activeTab == GameTab.Home) && _isDashboardExpanded;
            if (homeDashboardContainer != null)
                homeDashboardContainer.SetActive(showDash);
            if (btnToggleDashboard != null)
                btnToggleDashboard.gameObject.SetActive(_activeTab == GameTab.Home);
        }

        public void SwitchTab(GameTab tab)
        {
            _activeTab = tab;
            bool isHome = (tab == GameTab.Home);

            if (!isHome) _isDashboardExpanded = false;
            UpdateDashboardVisibility();

            if (modalBackdrop != null) modalBackdrop.SetActive(!isHome);
            if (panelVehicles != null) panelVehicles.SetActive(tab == GameTab.Vehicles);
            if (panelDrivers != null) panelDrivers.SetActive(tab == GameTab.Drivers);
            if (panelWarehouses != null) panelWarehouses.SetActive(tab == GameTab.Warehouses);
            if (panelProfile != null) panelProfile.SetActive(tab == GameTab.Profile);
            if (panelSettingsSub != null) panelSettingsSub.SetActive(false);

            for (int i = 0; i < navButtonBackgrounds.Count; i++)
            {
                bool active = (i == (int)tab);
                if (navButtonBackgrounds[i] != null)
                    navButtonBackgrounds[i].color = active ? ColNavActive : ColNavInactiveBg;
                if (i < navButtonIcons.Count && navButtonIcons[i] != null)
                    navButtonIcons[i].color = active ? Color.white : ColNavInactiveContent;
                if (i < navButtonLabels.Count && navButtonLabels[i] != null)
                    navButtonLabels[i].color = active ? Color.white : ColNavInactiveContent;
            }

            RefreshAllUI();
        }

        public void RefreshAllUI()
        {
            var eco = EconomyManager.Instance;
            var fleet = FleetManager.Instance;
            var wh = WarehouseManager.Instance;
            var del = DeliveryManager.Instance;
            if (eco == null || fleet == null || wh == null) return;

            int deliveries = del != null ? del.CompletedDeliveriesCount : 0;
            int companyLevel = fleet.GetCompanyLevel();
            int xpInLevel = (deliveries % 12) * 100;

            double estHourly = OfflineManager.Instance != null
                ? OfflineManager.Instance.CalculateEarningsForDuration(3600)
                : Math.Round(fleet.ActiveCourierCount * 3600.0 * eco.GetGlobalIncomeMultiplier());

            // 1. Ust HUD
            if (txtCompanyLevel != null) txtCompanyLevel.text = $"SV.{companyLevel}";
            if (txtXpProgress != null) txtXpProgress.text = $"{xpInLevel}/1200";
            if (sliderCompanyXp != null) sliderCompanyXp.value = fleet.GetCompanyLevelProgress();
            if (txtMoney != null) txtMoney.text = $"₺{eco.CurrentMoney:N0}";
            if (txtGems != null) txtGems.text = $"{eco.CurrentGems}";
            if (btnDailyGift != null) btnDailyGift.gameObject.SetActive(eco.IsDailyGiftAvailable);
            if (dailyGiftBadge != null) dailyGiftBadge.SetActive(eco.IsDailyGiftAvailable);

            // 2. Dashboard Kartlari (yalnizca aciksa)
            if (homeDashboardContainer != null && homeDashboardContainer.activeSelf)
            {
                if (txtDailyEarnings != null) txtDailyEarnings.text = $"₺{eco.TotalEarned:N0}";
                if (txtGrowthBadge != null) txtGrowthBadge.text = $"{eco.GetGlobalIncomeMultiplier():0.00}x";
                if (txtHourlyIncome != null) txtHourlyIncome.text = $"₺{estHourly:N0}/sa";

                var ops = OperationsManager.Instance;
                var quest = ops != null ? ops.GetCurrentQuest() : null;
                if (quest != null)
                {
                    float prog = ops.GetCurrentQuestProgress(out string progLabel);
                    bool questDone = ops.IsCurrentQuestCompleted();
                    if (txtQuestTitle != null) txtQuestTitle.text = quest.titleTR;
                    if (txtQuestProgress != null) txtQuestProgress.text = progLabel;
                    if (sliderQuestProgress != null) sliderQuestProgress.value = prog;
                    if (txtViewDeliveriesBtn != null) txtViewDeliveriesBtn.text = questDone ? $"AL +₺{quest.cashReward:N0}" : "GÖREVLER >";
                }
                else
                {
                    if (txtQuestTitle != null) txtQuestTitle.text = "Tüm Görevler Tamamlandı!";
                    if (txtQuestProgress != null) txtQuestProgress.text = "TAMAM";
                    if (sliderQuestProgress != null) sliderQuestProgress.value = 1f;
                    if (txtViewDeliveriesBtn != null) txtViewDeliveriesBtn.text = "TAMAM";
                }

                if (imgActiveVehicleCard != null && fleet.CurrentTier != null && fleet.CurrentTier.previewIcon != null)
                    imgActiveVehicleCard.sprite = fleet.CurrentTier.previewIcon;
                if (txtActiveVehicleName != null) txtActiveVehicleName.text = $"{fleet.TotalOwnedVehicles} Araç ({fleet.ActiveCourierCount} Yolda)";
                if (txtActiveVehicleLevel != null) txtActiveVehicleLevel.text = $"Filo Sv.{fleet.FleetLevel}";
                if (txtCardUpgradePrice != null) txtCardUpgradePrice.text = "ARAÇ AL >";
            }

            // 3. Aktif Cekmece Paneli
            if (_activeTab == GameTab.Vehicles) RefreshVehiclesPanel();
            else if (_activeTab == GameTab.Warehouses) RefreshWarehousesPanel();
            else if (_activeTab == GameTab.Profile) RefreshProfilePanel(deliveries, companyLevel, estHourly);
        }

        private void RefreshVehiclesPanel()
        {
            var eco = EconomyManager.Instance;
            var fleet = FleetManager.Instance;
            if (eco == null || fleet == null) return;

            if (txtFleetHeader != null)
            {
                int washCount = CarWashManager.Instance != null ? (CarWashManager.Instance.ActiveWashingBayCount + CarWashManager.Instance.WashQueue.Count) : 0;
                string washNote = washCount > 0 ? $"  |  Yıkamada: {washCount}" : "";
                txtFleetHeader.text = $"Araç: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots} (Yolda: {fleet.ActiveCourierCount}){washNote}  |  Galeri Sv.{fleet.GalleryLevel}  |  Filo Sv.{fleet.FleetLevel}";
            }

            if (btnOpenVehicleGallery != null && txtOpenVehicleGallery != null)
                txtOpenVehicleGallery.text = $"ARAÇ GALERİSİ & SATIN AL ({fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots})";

            if (btnUpgradeGallery != null && txtUpgradeGallery != null)
            {
                btnUpgradeGallery.interactable = fleet.CanUpgradeGallery(out string galReason);
                txtUpgradeGallery.text = galReason;
            }

            if (btnUpgradeFleet != null && txtUpgradeFleet != null)
            {
                btnUpgradeFleet.interactable = fleet.CanUpgradeFleet(out string fltReason);
                txtUpgradeFleet.text = fltReason;
            }

            if (btnUpgradeSpeed != null && txtUpgradeSpeed != null)
            {
                if (fleet.IsSpeedMaxLevel)
                {
                    btnUpgradeSpeed.interactable = false;
                    txtUpgradeSpeed.text = $"HIZ MAX (Sv.{fleet.VehicleSpeedLevel})";
                }
                else
                {
                    double spdCost = fleet.GetSpeedUpgradeCost();
                    btnUpgradeSpeed.interactable = eco.CanAfford(spdCost);
                    txtUpgradeSpeed.text = $"HIZ Sv.{fleet.VehicleSpeedLevel} (₺{spdCost:N0})";
                }
            }

            if (btnUpgradeIncome != null && txtUpgradeIncome != null)
            {
                if (eco.IsIncomeMaxLevel)
                {
                    btnUpgradeIncome.interactable = false;
                    txtUpgradeIncome.text = $"GELİR MAX (Sv.{eco.IncomeLevel})";
                }
                else
                {
                    double incCost = eco.GetIncomeUpgradeCost();
                    btnUpgradeIncome.interactable = eco.CanAfford(incCost);
                    txtUpgradeIncome.text = $"GELİR Sv.{eco.IncomeLevel} (₺{incCost:N0})";
                }
            }
        }

        private void RefreshWarehousesPanel()
        {
            var cw = CarWashManager.Instance;
            if (_txtCitySubCarWash != null && cw != null)
            {
                int pending = cw.ActiveWashingBayCount + cw.WashQueue.Count;
                _txtCitySubCarWash.text = pending > 0 ? $"OTO YIKAMA ({pending})" : "OTO YIKAMA";
            }

            if (_showingCarWashSubTab)
            {
                _carWashPanelUI?.RefreshAll();
                return;
            }

            var eco = EconomyManager.Instance;
            var wh = WarehouseManager.Instance;
            var reg = RegionManager.Instance;
            var cityMgr = CityPrestigeManager.Instance;
            var fleet = FleetManager.Instance;
            if (eco == null || wh == null) return;

            if (btnUpgradeWarehouse != null && txtUpgradeWarehouse != null)
            {
                if (wh.IsMaxLevel)
                {
                    btnUpgradeWarehouse.interactable = false;
                    txtUpgradeWarehouse.text = $"DEPO MAX Sv.{wh.WarehouseLevel} (Kap: {wh.MaxCourierCapacity})";
                }
                else
                {
                    double cost = wh.GetUpgradeCost();
                    btnUpgradeWarehouse.interactable = eco.CanAfford(cost);
                    txtUpgradeWarehouse.text = $"DEPO Sv.{wh.WarehouseLevel} (Park: {wh.MaxCourierCapacity}) - ₺{cost:N0}";
                }
            }

            if (reg != null)
            {
                var list = reg.Regions;
                for (int i = 0; i < regionUnlockButtons.Count && i < list.Count; i++)
                {
                    var r = list[i];
                    float effMult = RegionManager.GetEffectiveMultiplier(r);
                    if (r.isUnlocked)
                    {
                        regionUnlockButtons[i].interactable = false;
                        regionButtonTexts[i].text = $"{r.regionName} [{effMult:0.00}x]";
                    }
                    else
                    {
                        regionUnlockButtons[i].interactable = reg.CanUnlockRegion(r, out string lockReason);
                        regionButtonTexts[i].text = $"{r.regionName} ({effMult:0.00}x)\n{lockReason}";
                    }
                }
            }

            if (cityMgr != null)
            {
                int compLvl = fleet != null ? fleet.GetCompanyLevel() : 1;
                for (int i = 0; i < _cityHubButtons.Count && i < cityMgr.Cities.Count; i++)
                {
                    CityHubData c = cityMgr.Cities[i];
                    bool isActive = (cityMgr.ActiveCityIndex == i);

                    if (isActive)
                    {
                        _cityHubButtons[i].interactable = false;
                        _cityHubBackgrounds[i].color = ColGreen;
                        _cityHubLabels[i].text = $"Şehir {i + 1} [{c.incomeMultiplier:0.0}x]\nAKTİF";
                    }
                    else if (c.isUnlocked)
                    {
                        _cityHubButtons[i].interactable = true;
                        _cityHubBackgrounds[i].color = ColNavActive;
                        _cityHubLabels[i].text = $"Şehir {i + 1} [{c.incomeMultiplier:0.0}x]\nGEÇ";
                    }
                    else
                    {
                        bool canUnlock = compLvl >= c.requiredLevel && eco.CanAfford(c.unlockCost);
                        _cityHubButtons[i].interactable = canUnlock;
                        _cityHubBackgrounds[i].color = canUnlock ? ColAmber : ColDisabled;
                        string req = compLvl < c.requiredLevel ? $"Sv.{c.requiredLevel}" : $"₺{c.unlockCost:N0}";
                        _cityHubLabels[i].text = $"Şehir {i + 1} ({c.incomeMultiplier:0.0}x)\n{req}";
                    }
                }
            }
        }

        private void RefreshProfilePanel(int deliveries, int companyLevel, double estHourly)
        {
            var eco = EconomyManager.Instance;
            var fleet = FleetManager.Instance;
            if (eco == null || fleet == null) return;

            if (txtProfileTitleName != null)
                txtProfileTitleName.text = $"COURIER EMPIRE LOJİSTİK (Sv.{companyLevel})";

            if (txtProfileStats != null)
            {
                double netProfit = eco.TotalEarned - eco.TotalSpent;
                double cwExpense = eco.TotalWashExpenses + eco.TotalSalaryExpenses;
                txtProfileStats.text =
                    $"• Toplam Teslimat: {deliveries}  |  Galeri Sv.{fleet.GalleryLevel} / Filo Sv.{fleet.FleetLevel}\n" +
                    $"• Araçlar: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots} (Yolda: {fleet.ActiveCourierCount})  |  Oto Yıkama Gider: ₺{cwExpense:N0}\n" +
                    $"• Saatlik Gelir: ₺{estHourly:N0}/sa  |  Net Kâr: ₺{netProfit:N0}";
            }
        }
    }
}
