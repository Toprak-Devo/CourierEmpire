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
        CarWash = 4,
        Profile = 5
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

        [Header("Ust Profil & Yikama Paneli")]
        public Button btnTopProfile;
        public GameObject panelCarWash;
        public Sprite closeIconSprite;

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

        // Bagimsiz Oto Yikama Paneli
        private CarWashPanelUI _carWashPanelUI;

        // Sehir Prestij Butonlari
        private readonly List<Button> _cityHubButtons = new List<Button>(3);
        private readonly List<Image> _cityHubBackgrounds = new List<Image>(3);
        private readonly List<Text> _cityHubLabels = new List<Text>(3);

        // Kayit Sifirlama Onay Modali
        private GameObject _confirmResetModal;

        private static readonly Color ColNavActive = UIPalette.Primary;
        private static readonly Color ColNavInactiveBg = new Color(1f, 1f, 1f, 0f);
        private static readonly Color ColNavInactiveContent = UIPalette.NavInactiveTxt;
        private static readonly Color ColSubInactive = UIPalette.SlateInactive;
        private static readonly Color ColGreen = UIPalette.Success;
        private static readonly Color ColAmber = UIPalette.Secondary;
        private static readonly Color ColDisabled = UIPalette.Disabled;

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

            // Ust-Sol Profil Fotografi butonu (Inspector'dan atanmamissa sahneden bul)
            if (btnTopProfile == null)
            {
                Transform topProfTr = transform.Find("Top_HUD/Btn_TopProfile");
                if (topProfTr != null) btnTopProfile = topProfTr.GetComponent<Button>();
            }

            // Panel_Vehicles: net yazi boyutlari + Hiz & Gelir butonlari
            EnhanceVehiclesPanel();

            // Panel_Warehouses: sadece Depo, 4 Bolge ve 3 Sehir (ferah yerlesim)
            EnhanceWarehousesPanel();

            // Panel_CarWash: bagimsiz Oto Yikama sekmesi
            EnsureCarWashPanel();

            // Kayit sifirlama 2 adimli onay modali
            BuildConfirmResetModal();
        }

        private void EnhanceVehiclesPanel()
        {
            if (panelVehicles == null) return;

            Transform headerTr = panelVehicles.transform.Find("Header");
            if (headerTr != null) UIStyleHelper.SetAnchors(headerTr.GetComponent<RectTransform>(), new Vector2(0.10f, 0.86f), new Vector2(0.86f, 0.97f));

            Transform subTr = panelVehicles.transform.Find("Sub");
            if (subTr != null) UIStyleHelper.SetAnchors(subTr.GetComponent<RectTransform>(), new Vector2(0.04f, 0.75f), new Vector2(0.96f, 0.85f));

            if (btnOpenVehicleGallery != null)
            {
                UIStyleHelper.SetAnchors(btnOpenVehicleGallery.GetComponent<RectTransform>(), new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.72f));
                BoostButtonLabel(txtOpenVehicleGallery, 22, 32);
            }

            if (btnUpgradeGallery != null)
            {
                UIStyleHelper.SetAnchors(btnUpgradeGallery.GetComponent<RectTransform>(), new Vector2(0.04f, 0.30f), new Vector2(0.49f, 0.50f));
                BoostButtonLabel(txtUpgradeGallery, 20, 28);
            }

            if (btnUpgradeFleet != null)
            {
                UIStyleHelper.SetAnchors(btnUpgradeFleet.GetComponent<RectTransform>(), new Vector2(0.51f, 0.30f), new Vector2(0.96f, 0.50f));
                BoostButtonLabel(txtUpgradeFleet, 20, 28);
            }

            if (btnUpgradeSpeed == null)
            {
                btnUpgradeSpeed = UIStyleHelper.CreateButton(
                    panelVehicles.transform, "Btn_UpgradeSpeed", "HIZ YÜKSELT",
                    UIPalette.Info, _sharedCardSprite,
                    new Vector2(0.04f, 0.06f), new Vector2(0.49f, 0.26f),
                    out txtUpgradeSpeed, 20, 28);
            }

            if (btnUpgradeIncome == null)
            {
                btnUpgradeIncome = UIStyleHelper.CreateButton(
                    panelVehicles.transform, "Btn_UpgradeIncome", "GELİR YÜKSELT",
                    UIPalette.Success, _sharedCardSprite,
                    new Vector2(0.51f, 0.06f), new Vector2(0.96f, 0.26f),
                    out txtUpgradeIncome, 20, 28);
            }
        }

        private void EnhanceWarehousesPanel()
        {
            if (panelWarehouses == null) return;

            Transform headerTr = panelWarehouses.transform.Find("Header");
            if (headerTr != null)
            {
                UIStyleHelper.SetAnchors(headerTr.GetComponent<RectTransform>(), new Vector2(0.10f, 0.86f), new Vector2(0.86f, 0.97f));
                Text hTxt = headerTr.GetComponent<Text>();
                if (hTxt != null) hTxt.text = "DEPOLAR & BÖLGELER";
            }

            // Tek sutunlu, asagi kaydirilabilir dikey liste (Depo + 4 Bolge + 3 Sehir)
            RectTransform scrollContent = UIStyleHelper.CreateScrollView(
                panelWarehouses.transform, "Warehouse_ScrollView",
                new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.84f),
                UIPalette.ScrollSoftBg);

            float y = -8f;
            float rowH = 104f;
            float gap = 10f;
            float secH = 42f;

            // 1. Depo Yukseltme (Tek satir tam genislik)
            if (btnUpgradeWarehouse != null)
            {
                PlaceInVerticalScroll(btnUpgradeWarehouse.GetComponent<RectTransform>(), scrollContent, y, 114f);
                BoostButtonLabel(txtUpgradeWarehouse, 20, 26);
                y -= (114f + gap + 4f);
            }

            // 2. Bolgeler Basligi + 4 Bolge (her biri tek satir)
            CreateSectionTitleInScroll(scrollContent, "Sec_Regions", "TESLİMAT BÖLGELERİ", y, secH);
            y -= (secH + 4f);

            for (int i = 0; i < regionUnlockButtons.Count && i < 4; i++)
            {
                if (regionUnlockButtons[i] != null)
                {
                    PlaceInVerticalScroll(regionUnlockButtons[i].GetComponent<RectTransform>(), scrollContent, y, rowH);
                    if (i < regionButtonTexts.Count) BoostButtonLabel(regionButtonTexts[i], 19, 25);
                    y -= (rowH + gap);
                }
            }

            // 3. Sehirler Basligi + 3 Sehir (her biri tek satir)
            y -= 4f;
            CreateSectionTitleInScroll(scrollContent, "Sec_Cities", "ŞEHİRLER (PRESTİJ)", y, secH);
            y -= (secH + 4f);

            _cityHubButtons.Clear();
            _cityHubBackgrounds.Clear();
            _cityHubLabels.Clear();

            var cityMgr = CityPrestigeManager.Instance;
            int cityCount = cityMgr != null ? Mathf.Min(3, cityMgr.Cities.Count) : 3;

            for (int i = 0; i < cityCount; i++)
            {
                int capturedIdx = i;
                Button cBtn = UIStyleHelper.CreateButton(
                    scrollContent, $"Btn_City_{i}", $"Şehir {i + 1}",
                    UIPalette.SlateInactive, _sharedCardSprite,
                    Vector2.zero, Vector2.one, out Text cLbl, 19, 25);

                PlaceInVerticalScroll(cBtn.GetComponent<RectTransform>(), scrollContent, y, rowH);
                y -= (rowH + gap);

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

            scrollContent.sizeDelta = new Vector2(0f, Mathf.Abs(y) + 16f);
        }

        private static void PlaceInVerticalScroll(RectTransform rt, RectTransform content, float yTop, float height)
        {
            if (rt == null || content == null) return;
            rt.SetParent(content, false);
            rt.anchorMin = new Vector2(0.015f, 1f);
            rt.anchorMax = new Vector2(0.985f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yTop);
            rt.sizeDelta = new Vector2(0f, height);
        }

        private static void CreateSectionTitleInScroll(RectTransform content, string name, string title, float yTop, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(content, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            PlaceInVerticalScroll(rt, content, yTop, height);

            Text txt = go.AddComponent<Text>();
            txt.font = UIStyleHelper.DefaultFont;
            txt.text = title;
            txt.fontStyle = FontStyle.Bold;
            txt.color = UIPalette.NavInactiveTxt;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.raycastTarget = false;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 15 + UIStyleHelper.GlobalFontBoostPx;
            txt.resizeTextMaxSize = 21 + UIStyleHelper.GlobalFontBoostPx;
            txt.fontSize = 21 + UIStyleHelper.GlobalFontBoostPx;
        }

        private void EnsureCarWashPanel()
        {
            if (modalBackdrop == null) return;

            if (panelCarWash == null)
            {
                Transform existing = modalBackdrop.transform.Find("Panel_CarWash");
                if (existing != null)
                {
                    panelCarWash = existing.gameObject;
                }
                else
                {
                    panelCarWash = new GameObject("Panel_CarWash");
                    panelCarWash.transform.SetParent(modalBackdrop.transform, false);
                    UIStyleHelper.SetAnchors(panelCarWash.AddComponent<RectTransform>(), Vector2.zero, Vector2.one);
                }
            }

            // Kapatma butonu daima en ustte kalsin
            if (btnCloseModal != null) btnCloseModal.transform.SetAsLastSibling();

            _carWashPanelUI = UIStyleHelper.GetOrAddComponent<CarWashPanelUI>(panelCarWash);
            _carWashPanelUI.Initialize(_sharedCardSprite, transform, closeIconSprite);
            panelCarWash.SetActive(false);
        }

        private static void BoostButtonLabel(Text lbl, int minSize, int maxSize)
        {
            if (lbl == null) return;
            int adjMin = Mathf.Max(10, minSize + UIStyleHelper.GlobalFontBoostPx);
            int adjMax = Mathf.Max(adjMin, maxSize + UIStyleHelper.GlobalFontBoostPx);
            lbl.resizeTextForBestFit = true;
            lbl.resizeTextMinSize = adjMin;
            lbl.resizeTextMaxSize = adjMax;
            lbl.fontSize = adjMax;
            lbl.fontStyle = FontStyle.Bold;
        }

        private void BuildConfirmResetModal()
        {
            Image overlay = UIStyleHelper.CreatePanel(
                transform, "Confirm_Reset_Modal", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);

            Canvas c = overlay.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 60;
            overlay.gameObject.AddComponent<GraphicRaycaster>();

            Image card = UIStyleHelper.CreatePanel(
                overlay.transform, "Card", UIPalette.SurfaceCream, _sharedCardSprite,
                new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.64f), true);

            UIStyleHelper.CreateLabel(
                card.transform, "Title", "KAYDI SIFIRLA?", 22, 32,
                UIPalette.Danger, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.94f));

            UIStyleHelper.CreateLabel(
                card.transform, "Desc", "Tüm ilerleme, araçlar, şoförler ve para sıfırlanacak.\nEmin misin?", 16, 22,
                UIPalette.TextBody, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.68f));

            Button btnCancel = UIStyleHelper.CreateButton(
                card.transform, "Btn_Cancel", "İPTAL",
                UIPalette.SlateInactive, _sharedCardSprite,
                new Vector2(0.06f, 0.08f), new Vector2(0.47f, 0.29f), out _, 18, 24);
            btnCancel.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _confirmResetModal.SetActive(false); });

            Button btnConfirm = UIStyleHelper.CreateButton(
                card.transform, "Btn_Confirm", "EVET, SIFIRLA",
                UIPalette.Danger, _sharedCardSprite,
                new Vector2(0.53f, 0.08f), new Vector2(0.94f, 0.29f), out _, 18, 24);
            btnConfirm.onClick.AddListener(ExecuteConfirmedReset);

            _confirmResetModal = overlay.gameObject;
            _confirmResetModal.SetActive(false);
        }

        public void OpenCarWashTab()
        {
            SwitchTab(GameTab.CarWash);
        }

        private void BindEvents()
        {
            if (btnTopProfile != null)
            {
                btnTopProfile.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    SwitchTab(_activeTab == GameTab.Profile ? GameTab.Home : GameTab.Profile);
                });
            }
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
            if (panelCarWash != null) panelCarWash.SetActive(tab == GameTab.CarWash);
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

            // Alt bar Yikama sekmesi canli sayaci
            if (navButtonLabels != null && navButtonLabels.Count > 4 && navButtonLabels[4] != null)
            {
                var cwMgr = CarWashManager.Instance;
                int washPending = cwMgr != null ? (cwMgr.ActiveWashingBayCount + cwMgr.WashQueue.Count) : 0;
                navButtonLabels[4].text = washPending > 0 ? $"Yıkama ({washPending})" : "Yıkama";
            }

            // 3. Aktif Cekmece Paneli
            if (_activeTab == GameTab.Vehicles) RefreshVehiclesPanel();
            else if (_activeTab == GameTab.Warehouses) RefreshWarehousesPanel();
            else if (_activeTab == GameTab.CarWash) _carWashPanelUI?.RefreshAll();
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
                    txtUpgradeSpeed.text = $"HIZ MAX\nSv.{fleet.VehicleSpeedLevel}";
                }
                else
                {
                    double spdCost = fleet.GetSpeedUpgradeCost();
                    btnUpgradeSpeed.interactable = eco.CanAfford(spdCost);
                    txtUpgradeSpeed.text = $"HIZ Sv.{fleet.VehicleSpeedLevel}\n₺{spdCost:N0}";
                }
            }

            if (btnUpgradeIncome != null && txtUpgradeIncome != null)
            {
                if (eco.IsIncomeMaxLevel)
                {
                    btnUpgradeIncome.interactable = false;
                    txtUpgradeIncome.text = $"GELİR MAX\nSv.{eco.IncomeLevel}";
                }
                else
                {
                    double incCost = eco.GetIncomeUpgradeCost();
                    btnUpgradeIncome.interactable = eco.CanAfford(incCost);
                    txtUpgradeIncome.text = $"GELİR Sv.{eco.IncomeLevel}\n₺{incCost:N0}";
                }
            }
        }

        private void RefreshWarehousesPanel()
        {
            var eco = EconomyManager.Instance;
            var wh = WarehouseManager.Instance;
            var reg = RegionManager.Instance;
            var cityMgr = CityPrestigeManager.Instance;
            var fleet = FleetManager.Instance;
            if (eco == null || wh == null) return;

            if (btnUpgradeWarehouse != null && txtUpgradeWarehouse != null)
            {
                Image whBg = btnUpgradeWarehouse.GetComponent<Image>();
                if (wh.IsMaxLevel)
                {
                    btnUpgradeWarehouse.interactable = false;
                    if (whBg != null) whBg.color = ColGreen;
                    txtUpgradeWarehouse.text = $"DEPO MAX (Sv.{wh.WarehouseLevel})  •  {wh.MaxCourierCapacity} Araç Kapasitesi";
                }
                else
                {
                    double cost = wh.GetUpgradeCost();
                    bool canUp = eco.CanAfford(cost);
                    btnUpgradeWarehouse.interactable = canUp;
                    if (whBg != null) whBg.color = canUp ? ColNavActive : ColDisabled;
                    txtUpgradeWarehouse.text = $"DEPO Sv.{wh.WarehouseLevel} ({wh.MaxCourierCapacity} Park)  •  Yükselt: ₺{cost:N0}";
                }
            }

            if (reg != null)
            {
                var list = reg.Regions;
                for (int i = 0; i < regionUnlockButtons.Count && i < list.Count; i++)
                {
                    var r = list[i];
                    float effMult = RegionManager.GetEffectiveMultiplier(r);
                    Image rBg = regionUnlockButtons[i].GetComponent<Image>();
                    if (r.isUnlocked)
                    {
                        regionUnlockButtons[i].interactable = false;
                        if (rBg != null) rBg.color = ColGreen;
                        regionButtonTexts[i].text = $"{r.regionName}  •  {effMult:0.00}x  •  AÇIK";
                    }
                    else
                    {
                        bool canOpen = reg.CanUnlockRegion(r, out string lockReason);
                        regionUnlockButtons[i].interactable = canOpen;
                        if (rBg != null) rBg.color = canOpen ? ColAmber : ColSubInactive;
                        regionButtonTexts[i].text = $"{r.regionName} ({effMult:0.00}x)  •  {lockReason}";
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
                        _cityHubLabels[i].text = $"Şehir {i + 1} ({c.incomeMultiplier:0.0}x)  •  AKTİF";
                    }
                    else if (c.isUnlocked)
                    {
                        _cityHubButtons[i].interactable = true;
                        _cityHubBackgrounds[i].color = ColNavActive;
                        _cityHubLabels[i].text = $"Şehir {i + 1} ({c.incomeMultiplier:0.0}x)  •  GEÇİŞ YAP";
                    }
                    else
                    {
                        bool canUnlock = compLvl >= c.requiredLevel && eco.CanAfford(c.unlockCost);
                        _cityHubButtons[i].interactable = canUnlock;
                        _cityHubBackgrounds[i].color = canUnlock ? ColAmber : ColSubInactive;
                        string req = compLvl < c.requiredLevel ? $"Seviye {c.requiredLevel} Gerekli" : $"Aç: ₺{c.unlockCost:N0}";
                        _cityHubLabels[i].text = $"Şehir {i + 1} ({c.incomeMultiplier:0.0}x)  •  {req}";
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
                txtProfileTitleName.text = $"COURIER EMPIRE LOJİSTİK\nŞirket Seviyesi: {companyLevel}";

            if (txtProfileStats != null)
            {
                double netProfit = eco.TotalEarned - eco.TotalSpent;
                double cwExpense = eco.TotalWashExpenses + eco.TotalSalaryExpenses;
                txtProfileStats.text =
                    $"• Toplam Teslimat: {deliveries}    • Saatlik: ₺{estHourly:N0}/sa\n" +
                    $"• Filo: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots} Araç ({fleet.ActiveCourierCount} Yolda)\n" +
                    $"• Galeri: Sv.{fleet.GalleryLevel}    • Filo: Sv.{fleet.FleetLevel}\n" +
                    $"• Oto Yıkama Gideri: ₺{cwExpense:N0}\n" +
                    $"• Net Kâr: ₺{netProfit:N0}";
            }
        }
    }
}
