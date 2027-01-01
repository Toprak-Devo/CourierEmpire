using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Company;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Progression.Unlocks;
using CourierEmpire.Regions;
using CourierEmpire.RepairShop;
using CourierEmpire.Save;
using CourierEmpire.Simulation;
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

    public partial class UIManager : MonoBehaviour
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

        // Bagimsiz Oto Yikama, Depo Yukseltme, Sirket Merkezi ve Akilli Yonlendirme Panelleri
        private CarWashPanelUI _carWashPanelUI;
        private WarehouseUpgradeModalUI _warehouseUpgradeModal;
        private ActionFeedbackManager _actionFeedbackManager;
        private CompanyHubModalUI _companyHubModal;
        private QuestsModalUI _questsModal;
        private RepairShopPanelUI _repairShopPanel;
        private Button _btnOpenCompanyHub;
        private Text _txtOpenCompanyHub;
        private Button _btnOpenQuests;
        private Text _txtOpenQuests;
        // Kullanilmayan eski yan menu alanlari kaldirildi

        // Ust Bar Itibar & Musteri Memnuniyeti Gostergeleri + Birlesik 2 Satirli Top HUD
        private TopHudHandles _topHud;
        private GameObject _topCompanyKpiBar;
        private Text _txtTopReputation;
        private Text _txtTopSatisfaction;

        // Sehir Prestij Butonlari
        private readonly List<Button> _cityHubButtons = new List<Button>(3);
        private readonly List<Image> _cityHubBackgrounds = new List<Image>(3);
        private readonly List<Text> _cityHubLabels = new List<Text>(3);

        // Kayit Sifirlama Onay Modali + Disariya Tiklama Kapaticilari + Ilk Acilis Rehberi + Harita Butonu
        private GameObject _confirmResetModal;
        private GameObject _dashboardOutsideCloser;
        private GameObject _modalOutsideCloser;
        private GameObject _onboardingBanner;
        private Text _txtOnboarding;
        // Harita artik alt barda (5. sekme)
        private UnlockFeedbackUI _unlockFeedbackUI;
        private GameObject _toastBannerRoot;
        private Image _toastBannerBg;
        private Text _toastBannerText;
        private CanvasGroup _toastCanvasGroup;
        private Coroutine _toastCoroutine;

        // Animasyonlu Rastgele Odul Kutlama Modali
        private GameObject _rewardModalRoot;
        private RectTransform _rewardModalCardRt;
        private CanvasGroup _rewardModalCg;
        private Image _rewardHeaderRibbon;
        private Text _rewardTitleText;
        private Image _rewardBadgeCircle;
        private Text _rewardBadgeIconText;
        private Text _rewardMainValueText;
        private Text _rewardDetailText;
        private readonly List<RectTransform> _confettiPieces = new List<RectTransform>(14);
        private readonly List<Image> _confettiImages = new List<Image>(14);
        private Coroutine _rewardAnimCoroutine;

        private int _onboardingStep;
        private bool _wasModalOpen;
        private bool _capturedModalBase;
        private Vector2 _modalBaseAnchorMin;
        private Vector2 _modalBaseAnchorMax;
        // Sol alt acilir menu kaldirildi
        private const string PREF_ONBOARDING_DONE = "CE_OnboardingDone_V1";
        private const string PREF_COMPANY_NAME = "CE_CompanyName_V1";
        private const string PREF_COMPANY_NAME_CHANGED_ONCE = "CE_CompanyNameChangedOnce_V1";
        private InputField _inputCompanyName;

        private static readonly Color ColNavActive = new Color(0.027f, 0.231f, 0.298f, 1f);       // #073B4C
        private static readonly Color ColNavInactiveBg = new Color(1f, 1f, 1f, 0f);
        private static readonly Color ColNavInactiveContent = new Color(0.92f, 0.95f, 0.98f, 0.56f); // pasif sekmeler hafif soluk
        private static readonly Color ColSubInactive = ModernPalette.SecondaryGray;
        private static readonly Color ColGreen = ModernPalette.RepairGreen;
        private static readonly Color ColAmber = ModernPalette.WarningOrange;         // #F2765E Warm CTA
        private static readonly Color ColDisabled = ModernPalette.DisabledGray;

        private GameObject _badgeMapSide;
        private Text _txtBadgeMapSide;
        private GameObject _badgeCompanySide;
        private Text _txtBadgeCompanySide;
        private GameObject _badgeQuestsSide;
        private Text _txtBadgeQuestsSide;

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
                if (OfflineManager.Instance.PendingOfflineReport != null && _companyHubModal != null)
                {
                    _companyHubModal.ShowOfflineReportModal(OfflineManager.Instance.PendingOfflineReport);
                }
                else
                {
                    ShowOfflinePopup(OfflineManager.Instance.PendingOfflineDuration, OfflineManager.Instance.PendingOfflineReward);
                }
            }
        }

        private void OnDestroy()
        {
            UnbindManagerEvents();
            if (Instance == this) Instance = null;
        }

        private void InitializeNonDestructiveEnhancements()
        {
            // Modern 9-slice Kenney UI Pack kart sprite'ini merkezi olarak ata (yoksa sahnedeki sprite yedek)
            _sharedCardSprite = UIKenneySkin.CardOutline;
            if (_sharedCardSprite == null && btnOpenVehicleGallery != null)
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

            // Panel_Drivers: ortak modern modal cercevesi
            EnhanceDriversPanel();

            // Panel_Profile: ortak modern mavi modal cercevesi
            EnhanceProfilePanel();
            EnhanceSettingsPanel();

            // Panel_CarWash: bagimsiz Oto Yikama sekmesi
            EnsureCarWashPanel();

            // Ayri Depo Yukseltme Modali & Akilli Buton Yonlendirme Modali
            _warehouseUpgradeModal = UIStyleHelper.GetOrAddComponent<WarehouseUpgradeModalUI>(gameObject);
            _warehouseUpgradeModal.Initialize(transform, _sharedCardSprite, closeIconSprite);

            _actionFeedbackManager = UIStyleHelper.GetOrAddComponent<ActionFeedbackManager>(gameObject);
            _actionFeedbackManager.Initialize(transform, _sharedCardSprite, closeIconSprite);

            _companyHubModal = UIStyleHelper.GetOrAddComponent<CompanyHubModalUI>(gameObject);
            _companyHubModal.Initialize(transform, _sharedCardSprite, closeIconSprite);

            _questsModal = UIStyleHelper.GetOrAddComponent<QuestsModalUI>(gameObject);
            _questsModal.Initialize(transform, _sharedCardSprite, closeIconSprite);

            _repairShopPanel = UIStyleHelper.GetOrAddComponent<RepairShopPanelUI>(gameObject);
            _repairShopPanel.Initialize(transform, _sharedCardSprite, closeIconSprite);

            // Ust Bar Alt Serit: Canli Sirket Itibari & Musteri Memnuniyeti
            BuildTopCompanyKpiBar();

            // Harita Yoneticisi sahnede yoksa garanti et
            if (MapManager.Instance == null && FindAnyObjectByType<MapManager>() == null)
            {
                gameObject.AddComponent<MapManager>();
            }

            // Kayit sifirlama 2 adimli onay modali + Admin Test + Profil kisayol butonlari
            BuildConfirmResetModal();
            AdminTestPanelUI.AttachToSettings(panelSettingsSub);
            ProfileShortcutsUI.AttachToProfile(panelProfile, txtProfileStats, btnOpenSettingsSub);

            // Gorevler & Alt Menuler acikken ekrandaki bos yere tiklayinca kapatan gorunmez katmanlar
            BuildOutsideClickClosers();

            // Ilk acilis 3 adimli mini rehber (tamamlaninca bir daha cikmaz)
            BuildOnboardingBannerIfNeeded();

            // Sag alt hizli Harita / Isletme / Bolge Gorevleri butonu (UI Toolkit ProgressionOverlay acici)
            BuildProgressionMapButton();

            // Merkezi Toy City bildirim seridi (uyari / bilgi toast)
            BuildToastNotificationBanner();

            // Animasyonlu rastgele odul kutlama penceresi
            BuildRewardCelebrationModal();

            // Tum sahne UI metinlerine tek ve tutarli Inter (400/600/700) tipografi sistemini uygula
            UITheme.ApplySceneFontConsistency(transform);
        }

        private IEnumerator PulseRewardValueRoutine(RectTransform targetRt)
        {
            if (targetRt == null) yield break;
            float t = 0f;
            while (_rewardModalRoot != null && _rewardModalRoot.activeSelf && targetRt != null)
            {
                t += Time.unscaledDeltaTime * 4.2f;
                float s = 1f + 0.14f * (0.5f + 0.5f * Mathf.Sin(t));
                targetRt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (targetRt != null) targetRt.localScale = Vector3.one;
        }

        private void BuildRewardCelebrationModal()
        {
            if (_rewardModalRoot != null) return;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Reward_Celebration_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 80;
            scrim.gameObject.AddComponent<GraphicRaycaster>();
            _rewardModalCg = scrim.gameObject.AddComponent<CanvasGroup>();

            // Ayri arka plan kapatma katmani (kartin arkasinda; karta tiklaninca bubble yapmaz)
            Image scrimCloseBg = UIStyleHelper.CreatePanel(
                scrim.transform, "RewardScrimClose", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrimCloseBg.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(CloseRewardCelebration);

            // Havuzlanmis 14 renkli konfeti parcacigi (kartin arkasindan etrafa sacilir)
            Color[] confettiColors =
            {
                UIPalette.Secondary, UIPalette.PrimaryLight, UIPalette.Success,
                UIPalette.Gem, new Color(0.98f, 0.80f, 0.08f, 1f), new Color(0.96f, 0.35f, 0.56f, 1f)
            };
            _confettiPieces.Clear();
            _confettiImages.Clear();
            for (int i = 0; i < 14; i++)
            {
                GameObject pGo = new GameObject($"Confetti_{i}");
                pGo.transform.SetParent(scrim.transform, false);
                Image pImg = pGo.AddComponent<Image>();
                pImg.color = confettiColors[i % confettiColors.Length];
                pImg.raycastTarget = false;
                RectTransform pRt = pGo.GetComponent<RectTransform>();
                pRt.anchorMin = new Vector2(0.5f, 0.5f);
                pRt.anchorMax = new Vector2(0.5f, 0.5f);
                pRt.pivot = new Vector2(0.5f, 0.5f);
                pRt.sizeDelta = new Vector2(i % 2 == 0 ? 22f : 16f, i % 3 == 0 ? 22f : 14f);
                pGo.SetActive(false);
                _confettiPieces.Add(pRt);
                _confettiImages.Add(pImg);
            }

            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "RewardCard", Color.white, UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite,
                new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.72f), true);
            card.pixelsPerUnitMultiplier = 0.85f;
            Outline rewardOut = card.gameObject.AddComponent<Outline>();
            rewardOut.effectColor = new Color(0.620f, 0.698f, 0.776f, 0.85f);
            rewardOut.effectDistance = new Vector2(2f, -2f);
            ModernUIKit.AddSoftShadow(card.gameObject, -6f);
            _rewardModalCardRt = card.GetComponent<RectTransform>();

            // Ust renkli kutlama seridi (koyu yuksek kontrastli zemin + saf beyaz kalin baslik)
            _rewardHeaderRibbon = UIStyleHelper.CreatePanel(
                card.transform, "HeaderRibbon", new Color(0.110f, 0.239f, 0.408f, 1f), UIKenneySkin.ButtonFlat,
                new Vector2(0.04f, 0.79f), new Vector2(0.96f, 0.95f), false);

            _rewardTitleText = UIStyleHelper.CreateLabel(
                _rewardHeaderRibbon.transform, "Title", "TEBRİKLER! ÖDÜLÜN HAZIR", 22, 30,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.Bold);
            _rewardTitleText.fontStyle = FontStyle.Bold;

            // Ortadaki kompakt odul rozeti
            Sprite badgeSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
            _rewardBadgeCircle = UIStyleHelper.CreatePanel(
                card.transform, "RewardBadge", new Color(0.706f, 0.325f, 0.035f, 1f), badgeSpr,
                new Vector2(0.42f, 0.56f), new Vector2(0.58f, 0.72f), false);
            _rewardBadgeCircle.pixelsPerUnitMultiplier = 2.0f;

            _rewardBadgeIconText = UIStyleHelper.CreateLabel(
                _rewardBadgeCircle.transform, "BadgeSymbol", "₺", 22, 30,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), UIFontWeight.Bold);

            // Sayarak buyuyen ana odul degeri (beyaz kart ustunde koyu yuksek kontrastli!)
            _rewardMainValueText = UIStyleHelper.CreateLabel(
                card.transform, "RewardValue", "+₺0", 36, 50,
                new Color(0.020f, 0.588f, 0.412f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.58f), UIFontWeight.Bold);
            _rewardMainValueText.fontStyle = FontStyle.Bold;

            // Alt aciklama (koyu slate #334155 — beyaz kartta %100 okunakli!)
            _rewardDetailText = UIStyleHelper.CreateLabel(
                card.transform, "RewardDetail", "Sürpriz Ödül!", 18, 24,
                new Color(0.200f, 0.255f, 0.333f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.22f), new Vector2(0.94f, 0.36f), UIFontWeight.SemiBold);

            // Kapatma / onay butonu
            Button btnClaim = ModernUIKit.CreateModernButton(
                card.transform, "Btn_Reward_Ok", "HARİKA, TOPLA!",
                ModernButtonVariant.Repair,
                new Vector2(0.12f, 0.05f), new Vector2(0.88f, 0.19f), out _, "gift", true, 18, 24);
            btnClaim.onClick.AddListener(CloseRewardCelebration);

            _rewardModalRoot = scrim.gameObject;
            _rewardModalRoot.SetActive(false);
        }

        public void ShowRewardCelebration(ClaimedRewardInfo reward)
        {
            if (_rewardModalRoot == null) BuildRewardCelebrationModal();
            if (_rewardModalRoot == null) return;

            Color accent;
            Color valueColor;
            string symbol;
            switch (reward.Kind)
            {
                case RandomRewardKind.Gems:
                    accent = new Color(0.427f, 0.157f, 0.851f, 1f);     // #6D28D9 derin mor
                    valueColor = accent;
                    symbol = "◆";
                    break;
                case RandomRewardKind.Xp:
                    accent = new Color(0.114f, 0.306f, 0.847f, 1f);     // #1D4ED8 kraliyet mavisi
                    valueColor = accent;
                    symbol = "XP";
                    break;
                case RandomRewardKind.ComboCashAndGems:
                    accent = new Color(0.706f, 0.325f, 0.035f, 1f);     // #B45309 derin amber
                    valueColor = accent;
                    symbol = "★";
                    break;
                default:
                    accent = new Color(0.020f, 0.588f, 0.412f, 1f);     // #059669 zumrut yesil
                    valueColor = accent;
                    symbol = "₺";
                    break;
            }

            // Odul turune gore ust HUD'a ucan kucuk ikonlar + temiz zil sesi
            AudioManager.Instance?.PlayApplause();
            string fxIcon = reward.Kind == RandomRewardKind.Gems ? "gem" : (reward.Kind == RandomRewardKind.Xp ? "star" : "coin");
            Vector2 fxTarget = reward.Kind == RandomRewardKind.Gems ? new Vector2(0.74f, 0.90f) : (reward.Kind == RandomRewardKind.Xp ? new Vector2(0.38f, 0.95f) : new Vector2(0.25f, 0.90f));
            UIFlyToHudFX.SpawnBurst(this, transform, fxIcon, accent, fxTarget, 5);

            // Ortadaki yildiz/rozet gizli; odul degeri buyuyup kuculsun
            if (_rewardBadgeCircle != null) _rewardBadgeCircle.gameObject.SetActive(false);
            if (_rewardMainValueText != null)
                StartCoroutine(PulseRewardValueRoutine(_rewardMainValueText.rectTransform));

            if (_rewardHeaderRibbon != null) _rewardHeaderRibbon.color = accent;
            if (_rewardBadgeCircle != null) _rewardBadgeCircle.color = accent;
            if (_rewardBadgeIconText != null) _rewardBadgeIconText.text = symbol;
            if (_rewardTitleText != null)
            {
                _rewardTitleText.color = Color.white;
                _rewardTitleText.text = string.IsNullOrEmpty(reward.SourceTitle) ? "SÜRPRİZ ÖDÜL!" : reward.SourceTitle;
            }
            if (_rewardDetailText != null)
            {
                _rewardDetailText.color = new Color(0.200f, 0.255f, 0.333f, 1f);
                _rewardDetailText.text = reward.DetailLabel ?? "";
            }
            if (_rewardMainValueText != null)
            {
                _rewardMainValueText.color = valueColor;
                _rewardMainValueText.text = reward.PrimaryNumericTarget > 0
                    ? $"{reward.PrimaryPrefix}0{reward.PrimarySuffix}"
                    : reward.HeadlineLabel;
            }

            _rewardModalRoot.transform.SetAsLastSibling();
            _rewardModalRoot.SetActive(true);

            if (_rewardAnimCoroutine != null) StopCoroutine(_rewardAnimCoroutine);
            _rewardAnimCoroutine = StartCoroutine(RewardCelebrationRoutine(reward));
        }

        private void CloseRewardCelebration()
        {
            AudioManager.Instance?.PlayClick();
            if (_rewardAnimCoroutine != null)
            {
                StopCoroutine(_rewardAnimCoroutine);
                _rewardAnimCoroutine = null;
            }
            if (_rewardModalRoot != null) _rewardModalRoot.SetActive(false);
        }

        private IEnumerator RewardCelebrationRoutine(ClaimedRewardInfo reward)
        {
            // 1. Konfeti baslangic hizlari
            int pCount = _confettiPieces.Count;
            Vector2[] velocities = new Vector2[pCount];
            float[] spins = new float[pCount];
            for (int i = 0; i < pCount; i++)
            {
                float angle = (i / (float)pCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.22f, 0.22f);
                float speed = UnityEngine.Random.Range(320f, 640f);
                velocities[i] = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 220f);
                spins[i] = UnityEngine.Random.Range(-420f, 420f);

                _confettiPieces[i].anchoredPosition = Vector2.zero;
                _confettiPieces[i].localRotation = Quaternion.identity;
                Color col = _confettiImages[i].color;
                col.a = 1f;
                _confettiImages[i].color = col;
                _confettiPieces[i].gameObject.SetActive(true);
            }

            RectTransform badgeRt = _rewardBadgeCircle != null ? _rewardBadgeCircle.rectTransform : null;
            RectTransform valueRt = _rewardMainValueText != null ? _rewardMainValueText.rectTransform : null;

            float elapsed = 0f;
            const float popDur = 0.28f;
            const float countDur = 0.62f;
            const float confettiDur = 1.35f;

            while (elapsed < confettiDur)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;

                // Elastik kart giris animasyonu
                if (elapsed <= popDur)
                {
                    float t = Mathf.Clamp01(elapsed / popDur);
                    float overshoot = 1f + 0.10f * Mathf.Sin(t * Mathf.PI) - (1f - t) * (1f - t) * 0.55f;
                    if (_rewardModalCardRt != null) _rewardModalCardRt.localScale = Vector3.one * Mathf.Max(0.45f, overshoot);
                    if (_rewardModalCg != null) _rewardModalCg.alpha = Mathf.Clamp01(t * 2.2f);
                }
                else
                {
                    if (_rewardModalCardRt != null) _rewardModalCardRt.localScale = Vector3.one;
                    if (_rewardModalCg != null) _rewardModalCg.alpha = 1f;
                }

                // Odul rozeti yumusak nabiz efekti
                if (badgeRt != null)
                {
                    float pulse = 1f + Mathf.Sin(elapsed * 7.5f) * 0.06f;
                    badgeRt.localScale = Vector3.one * pulse;
                }

                // Odul rakamini 0'dan hedefe dogru animasyonlu saydirma
                if (_rewardMainValueText != null && reward.PrimaryNumericTarget > 0)
                {
                    float ct = Mathf.Clamp01(elapsed / countDur);
                    float eased = 1f - Mathf.Pow(1f - ct, 3f);
                    double shown = Math.Round(reward.PrimaryNumericTarget * eased);
                    _rewardMainValueText.text = $"{reward.PrimaryPrefix}{shown:N0}{reward.PrimarySuffix}";

                    if (valueRt != null)
                    {
                        float vScale = ct < 1f ? Mathf.Lerp(0.92f, 1.12f, eased) : 1f + Mathf.Max(0f, 1f - (elapsed - countDur) * 4f) * 0.12f;
                        valueRt.localScale = Vector3.one * vScale;
                    }
                }

                // Konfeti fizigi (yercekimi + donme + solma)
                float fade = 1f - Mathf.Clamp01((elapsed - 0.55f) / (confettiDur - 0.55f));
                for (int i = 0; i < pCount; i++)
                {
                    velocities[i].y -= 780f * dt;
                    _confettiPieces[i].anchoredPosition += velocities[i] * dt;
                    _confettiPieces[i].Rotate(0f, 0f, spins[i] * dt);
                    Color col = _confettiImages[i].color;
                    col.a = fade;
                    _confettiImages[i].color = col;
                }

                yield return null;
            }

            if (_rewardMainValueText != null && !string.IsNullOrEmpty(reward.HeadlineLabel))
                _rewardMainValueText.text = reward.HeadlineLabel;
            if (valueRt != null) valueRt.localScale = Vector3.one;
            if (badgeRt != null) badgeRt.localScale = Vector3.one;
            for (int i = 0; i < pCount; i++) _confettiPieces[i].gameObject.SetActive(false);

            _rewardAnimCoroutine = null;
        }

        private void BuildToastNotificationBanner()
        {
            if (_toastBannerRoot != null) return;

            Sprite pillSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : _sharedCardSprite;
            Image card = UIStyleHelper.CreatePanel(
                transform, "Toast_Notification_Banner", UIPalette.Danger, pillSpr,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), false);
            card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchoredPosition = Vector2.zero;
            card.rectTransform.sizeDelta = new Vector2(420f, 84f);
            card.type = Image.Type.Sliced;
            card.pixelsPerUnitMultiplier = 1f;

            Outline toastOut = card.gameObject.AddComponent<Outline>();
            toastOut.effectColor = new Color(1f, 1f, 1f, 0.45f);
            toastOut.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            Canvas c = card.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 120;

            _toastCanvasGroup = card.gameObject.AddComponent<CanvasGroup>();
            _toastCanvasGroup.blocksRaycasts = false;
            _toastCanvasGroup.interactable = false;

            _toastBannerBg = card;
            _toastBannerText = UIStyleHelper.CreateLabel(
                card.transform, "ToastText", "", UITypography.CardTitleMin, UITypography.CardTitleMax,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 1f), UIFontWeight.Bold);
            _toastBannerText.rectTransform.offsetMin = new Vector2(36f, 10f);
            _toastBannerText.rectTransform.offsetMax = new Vector2(-36f, -10f);
            _toastBannerText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _toastBannerText.verticalOverflow = VerticalWrapMode.Overflow;

            _toastBannerRoot = card.gameObject;
            _toastBannerRoot.SetActive(false);
        }

        /// <summary>
        /// Courier Empire tasarim diline uygun, dokunmalari engellemeyen ust bildirim gosterir.
        /// </summary>
        public void ShowInfoToast(string message, float durationSeconds = 2.4f)
        {
            ShowToastInternal(message, ModernPalette.UpgradeBlue, durationSeconds);
        }

        public void ShowToast(string message, bool isWarning = true, float durationSeconds = 2.2f)
        {
            Color bg = isWarning ? UIPalette.Danger : ModernPalette.UpgradeBlue;
            ShowToastInternal(message, bg, durationSeconds);
        }

        private void ShowToastInternal(string message, Color bgColor, float durationSeconds)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (_toastBannerRoot == null) BuildToastNotificationBanner();
            if (_toastBannerRoot == null) return;

            if (_toastBannerBg != null)
                _toastBannerBg.color = bgColor;
            if (_toastBannerText != null)
            {
                _toastBannerText.text = message;
                // Genisligi uyari metnine gore siki ve dengeli ayarla
                RectTransform cardRt = _toastBannerRoot.GetComponent<RectTransform>();
                if (cardRt != null)
                {
                    float prefW = _toastBannerText.preferredWidth;
                    float targetW = Mathf.Clamp(prefW + 84f, 240f, 940f);
                    float maxTextW = targetW - 72f;
                    float prefH = prefW > maxTextW ? 116f : 82f;
                    cardRt.sizeDelta = new Vector2(targetW, prefH);
                }
            }

            _toastBannerRoot.transform.SetAsLastSibling();
            _toastBannerRoot.SetActive(true);

            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(ToastRoutine(Mathf.Max(0.8f, durationSeconds)));
        }

        private IEnumerator ToastRoutine(float holdSeconds)
        {
            RectTransform rt = _toastBannerRoot.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = new Vector2(0f, -24f);

            float t = 0f;
            const float inDur = 0.18f;
            while (t < inDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / inDur);
                float ease = 1f - Mathf.Pow(1f - k, 3f);
                if (_toastCanvasGroup != null) _toastCanvasGroup.alpha = ease;
                if (rt != null)
                {
                    rt.localScale = Vector3.one * Mathf.Lerp(0.90f, 1f, ease);
                    rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-24f, 0f, ease));
                }
                yield return null;
            }
            if (_toastCanvasGroup != null) _toastCanvasGroup.alpha = 1f;
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.anchoredPosition = Vector2.zero;
            }

            yield return new WaitForSecondsRealtime(holdSeconds);

            // Yukariya dogru kayarak solma efekti
            t = 0f;
            const float outDur = 0.38f;
            while (t < outDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / outDur);
                float easeIn = k * k;
                if (_toastCanvasGroup != null) _toastCanvasGroup.alpha = 1f - k;
                if (rt != null)
                {
                    rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.96f, k);
                    rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, 120f, easeIn));
                }
                yield return null;
            }

            if (rt != null) rt.anchoredPosition = Vector2.zero;
            if (_toastBannerRoot != null) _toastBannerRoot.SetActive(false);
            _toastCoroutine = null;
        }

        private void BuildProgressionMapButton()
        {
            // Yuzen (Floating) Koyu Mavi Alt Navigasyon Bari
            ApplyFloatingBottomDockStyle();

            // Harita artik alt menude 5. sekmede; sag tarafta sadece Sirket & Gorevler durur
            if (_btnOpenCompanyHub == null)
            {
                _btnOpenCompanyHub = CreateCompactSideIconButton(
                    "Btn_Company_Hub", "company", ModernPalette.PrimaryTeal,
                    new Vector2(0.878f, 0.110f), new Vector2(0.976f, 0.161f),
                    out _badgeCompanySide, out _txtBadgeCompanySide);
                _txtOpenCompanyHub = null;

                _btnOpenCompanyHub.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (_isDashboardExpanded)
                    {
                        _isDashboardExpanded = false;
                        UpdateDashboardVisibility();
                    }
                    _companyHubModal?.OpenHub(0);
                });
            }

            if (_btnOpenQuests == null)
            {
                _btnOpenQuests = CreateCompactSideIconButton(
                    "Btn_Quests_Screen", "quests", ModernPalette.WarningOrange,
                    new Vector2(0.878f, 0.172f), new Vector2(0.976f, 0.223f),
                    out _badgeQuestsSide, out _txtBadgeQuestsSide);
                _txtOpenQuests = null;

                _btnOpenQuests.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (UnlockService.Instance != null && !UnlockService.Instance.IsUnlocked("feat_daily_quests"))
                    {
                        _unlockFeedbackUI?.ShowLockedDetail("feat_daily_quests");
                        return;
                    }
                    if (_isDashboardExpanded)
                    {
                        _isDashboardExpanded = false;
                        UpdateDashboardVisibility();
                    }
                    _questsModal?.OpenQuests(0);
                });
            }

            // Tamir atolyesi artik 3D binadan ve arac hizli yonetiminden acilir

            if (_unlockFeedbackUI == null)
            {
                _unlockFeedbackUI = gameObject.GetComponent<UnlockFeedbackUI>();
                if (_unlockFeedbackUI == null)
                    _unlockFeedbackUI = gameObject.AddComponent<UnlockFeedbackUI>();
                _unlockFeedbackUI.Initialize(closeIconSprite);
                if (btnOpenVehicleGallery != null)
                    _unlockFeedbackUI.RegisterTarget("feat_vehicle_gallery", btnOpenVehicleGallery.GetComponent<RectTransform>());
                if (btnCardUpgradeVehicle != null)
                    _unlockFeedbackUI.RegisterTarget("feat_vehicle_gallery", btnCardUpgradeVehicle.GetComponent<RectTransform>());
                if (navButtons != null && navButtons.Count > 3 && navButtons[3] != null)
                    _unlockFeedbackUI.RegisterTarget("feat_first_depot", navButtons[3].GetComponent<RectTransform>());
                // Alt menu 4. sekme artik 2. El Ticaret (kilitli degil); Yikama binadan acilir
                if (_btnOpenQuests != null)
                    _unlockFeedbackUI.RegisterTarget("feat_daily_quests", _btnOpenQuests.GetComponent<RectTransform>());
            }
        }

        private static void PlaceDirectlyBehind(Transform behind, Transform target)
        {
            if (behind == null || target == null || behind.parent != target.parent) return;
            int targetIdx = target.GetSiblingIndex();
            int behindIdx = behind.GetSiblingIndex();
            if (behindIdx < targetIdx)
                behind.SetSiblingIndex(Mathf.Max(0, targetIdx - 1));
            else
                behind.SetSiblingIndex(targetIdx);
        }

        private static void EnsureRaycastBlocker(GameObject go)
        {
            if (go == null) return;
            Graphic g = go.GetComponent<Graphic>();
            if (g != null)
            {
                g.raycastTarget = true;
            }
            else
            {
                Image blocker = go.AddComponent<Image>();
                blocker.color = new Color(0f, 0f, 0f, 0f);
                blocker.raycastTarget = true;
            }
        }

        private void BuildOutsideClickClosers()
        {
            if (homeDashboardContainer != null && _dashboardOutsideCloser == null)
            {
                EnsureRaycastBlocker(homeDashboardContainer);
                Image bg = UIStyleHelper.CreatePanel(
                    transform, "Dashboard_Outside_Closer", new Color(0f, 0f, 0f, 0.001f), null,
                    Vector2.zero, Vector2.one, true);
                Button btn = bg.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    if (_isDashboardExpanded)
                    {
                        AudioManager.Instance?.PlayClick();
                        _isDashboardExpanded = false;
                        UpdateDashboardVisibility();
                    }
                });
                PlaceDirectlyBehind(bg.transform, homeDashboardContainer.transform);
                _dashboardOutsideCloser = bg.gameObject;
                _dashboardOutsideCloser.SetActive(false);
            }

            if (modalBackdrop != null && _modalOutsideCloser == null)
            {
                EnsureRaycastBlocker(modalBackdrop);
                Image bg = UIStyleHelper.CreatePanel(
                    transform, "Modal_Outside_Closer", new Color(0.04f, 0.07f, 0.14f, 0.22f), null,
                    Vector2.zero, Vector2.one, true);
                Button btn = bg.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() =>
                {
                    if (_activeTab != GameTab.Home)
                    {
                        AudioManager.Instance?.PlayClick();
                        SwitchTab(GameTab.Home);
                    }
                });
                PlaceDirectlyBehind(bg.transform, modalBackdrop.transform);
                _modalOutsideCloser = bg.gameObject;
                _modalOutsideCloser.SetActive(false);
            }
        }

        private void BuildTopCompanyKpiBar()
        {
            if (_topHud != null) return;

            Transform legacyTopHud = transform.Find("Top_HUD");
            _topHud = TopBarModernizer.BuildUnifiedTopHud(
                transform,
                legacyTopHud,
                _sharedCardSprite,
                onProfileClick: () =>
                {
                    AudioManager.Instance?.PlayClick();
                    SwitchTab(GameTab.Profile);
                },
                onEditNameClick: () =>
                {
                    AudioManager.Instance?.PlayClick();
                    SwitchTab(GameTab.Profile);
                },
                onAddMoneyClick: () =>
                {
#if UNITY_EDITOR
                    EconomyManager.Instance?.AddMoney(500);
                    AudioManager.Instance?.PlayCoin();
#else
                    AudioManager.Instance?.PlayClick();
                    _companyHubModal?.OpenHub(1);
#endif
                },
                onAddGemsClick: () =>
                {
                    AudioManager.Instance?.PlayClick();
                    MarketModalUI.EnsureInstance()?.OpenMarket();
                },
                onReputationClick: () =>
                {
                    AudioManager.Instance?.PlayClick();
                    _companyHubModal?.OpenHub(2);
                },
                onSatisfactionClick: () =>
                {
                    AudioManager.Instance?.PlayClick();
                    _companyHubModal?.OpenHub(0);
                },
                onNextRewardClick: () =>
                {
                    if (EconomyManager.Instance != null && EconomyManager.Instance.TryClaimDailyGift(out ClaimedRewardInfo reward))
                    {
                        AudioManager.Instance?.PlayCoin();
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                        ShowRewardCelebration(reward);
                    }
                    else
                    {
                        AudioManager.Instance?.PlayClick();
                        _questsModal?.OpenQuests(0);
                    }
                },
                onContractsClick: () =>
                {
                    AudioManager.Instance?.PlayClick();
                    MarketModalUI.EnsureInstance()?.OpenMarket();
                },
                onNotificationsClick: () =>
                {
                    AudioManager.Instance?.PlayClick();
                    _questsModal?.OpenQuests(0);
                },
                onSettingsClick: () =>
                {
                    AudioManager.Instance?.PlayClick();
                    SwitchTab(GameTab.Profile);
                    if (panelSettingsSub != null) panelSettingsSub.SetActive(true);
                });

            if (_topHud != null)
            {
                txtCompanyLevel = _topHud.LevelText;
                txtXpProgress = _topHud.XpText;
                sliderCompanyXp = _topHud.XpSlider;
                txtMoney = _topHud.MoneyText;
                txtGems = _topHud.GemsText;
                _txtTopReputation = _topHud.ReputationText;
                _txtTopSatisfaction = _topHud.SatisfactionText;
                _topCompanyKpiBar = _topHud.Root;
            }
        }

        public void SetGems(int gems)
        {
            if (_topHud != null && _topHud.GemsText != null)
                _topHud.GemsText.text = $"{gems:N0}";
            else if (txtGems != null)
                txtGems.text = $"{gems:N0}";
        }

        public void SetReputation(float reputationScore)
        {
            int points = Mathf.Max(0, Mathf.RoundToInt(reputationScore * 10f));
            if (_topHud != null && _topHud.ReputationText != null)
                _topHud.ReputationText.text = $"{points:N0}";
            else if (_txtTopReputation != null)
                _txtTopReputation.text = $"İtibar  {points:N0}";
        }

        public void SetSatisfaction(float satisfactionPercent)
        {
            float clamped = Mathf.Clamp(satisfactionPercent, 0f, 100f);
            if (_topHud != null && _topHud.SatisfactionText != null)
                _topHud.SatisfactionText.text = $"{clamped:0.0}%";
            else if (_txtTopSatisfaction != null)
                _txtTopSatisfaction.text = $"Memnuniyet  %{clamped:0}";
        }

        public void SetPlayerDisplayName(string playerName)
        {
            if (_topHud != null && _topHud.PlayerNameText != null && !string.IsNullOrEmpty(playerName))
                _topHud.PlayerNameText.text = playerName;
        }

        public void SetNextRewardCountdown(TimeSpan remaining, bool isReady)
        {
            if (_topHud == null || _topHud.NextRewardText == null) return;
            if (isReady)
            {
                _topHud.NextRewardText.text = "HAZIR!";
                _topHud.NextRewardText.color = ModernPalette.RepairGreen;
            }
            else
            {
                int totalHours = Mathf.Max(0, (int)remaining.TotalHours);
                _topHud.NextRewardText.text = $"{totalHours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}";
                _topHud.NextRewardText.color = ModernPalette.AmberGold;
            }
        }

        public void SetTopBadges(int contractsCount, int notificationsCount)
        {
            if (_topHud == null) return;
            if (_topHud.ContractsBadge != null)
            {
                bool showC = contractsCount > 0;
                _topHud.ContractsBadge.SetActive(showC);
                if (showC && _topHud.ContractsBadgeText != null)
                    _topHud.ContractsBadgeText.text = contractsCount > 99 ? "99+" : contractsCount.ToString();
            }
            if (_topHud.NotificationsBadge != null)
            {
                bool showN = notificationsCount > 0;
                _topHud.NotificationsBadge.SetActive(showN);
                if (showN && _topHud.NotificationsBadgeText != null)
                    _topHud.NotificationsBadgeText.text = notificationsCount > 99 ? "99+" : notificationsCount.ToString();
            }
        }

        private void BuildEdgeVignetteOverlays()
        {
            if (transform.Find("Home_Edge_Vignette_Top") != null) return;

            // En arka UI katmanina ust ve alt yumusak koyu gradient overlay (raycastTarget = false)
            Sprite topGrad = CreateVerticalGradientSprite(isTopDown: true);
            Image topVig = new GameObject("Home_Edge_Vignette_Top", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            topVig.transform.SetParent(transform, false);
            UIStyleHelper.SetAnchors(topVig.rectTransform, new Vector2(0f, 0.72f), new Vector2(1f, 1f));
            topVig.sprite = topGrad;
            topVig.color = Color.white;
            topVig.raycastTarget = false;
            topVig.transform.SetAsFirstSibling();

            Sprite botGrad = CreateVerticalGradientSprite(isTopDown: false);
            Image botVig = new GameObject("Home_Edge_Vignette_Bottom", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            botVig.transform.SetParent(transform, false);
            UIStyleHelper.SetAnchors(botVig.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.22f));
            botVig.sprite = botGrad;
            botVig.color = Color.white;
            botVig.raycastTarget = false;
            botVig.transform.SetAsFirstSibling();
        }

        private static Sprite CreateVerticalGradientSprite(bool isTopDown)
        {
            const int h = 64;
            Texture2D tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float maxAlpha = isTopDown ? 0.42f : 0.46f;
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1); // 0 = bottom, 1 = top
                float a = isTopDown ? Mathf.Pow(t, 1.6f) * maxAlpha : Mathf.Pow(1f - t, 1.6f) * maxAlpha;
                tex.SetPixel(0, y, new Color(0.02f, 0.05f, 0.10f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, 1f, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private Button CreateCompactSideIconButton(
            string name, string iconKey, Color bgColor, Vector2 anchorMin, Vector2 anchorMax,
            out GameObject badgeGo, out Text badgeTxt)
        {
            Sprite btnSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : (UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : _sharedCardSprite);
            Image bg = UIStyleHelper.CreatePanel(transform, name, bgColor, btnSpr, anchorMin, anchorMax, true);
            bg.pixelsPerUnitMultiplier = 0.92f; // Daha yumusak kose radius'u

            // Ince acik cerceve ve belirgin alt golge
            Outline outl = bg.gameObject.AddComponent<Outline>();
            outl.effectColor = new Color(1f, 1f, 1f, 0.46f);
            outl.effectDistance = new Vector2(1.5f, -1.5f);
            Shadow sh = bg.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.02f, 0.05f, 0.10f, 0.48f);
            sh.effectDistance = new Vector2(0f, -5f);

            UIKenneyIcons.PlaceIcon(bg.transform, iconKey, new Color(1f, 1f, 0.941f, 1f),
                new Vector2(0.24f, 0.24f), new Vector2(0.76f, 0.76f), "SideIco");

            // Yuvarlatilmis temiz kirmizi bildirim rozeti
            Sprite circleSpr = CourierEmpire.World.WorldBuildingStatusProvider.GetCircleSprite();
            Image badge = UIStyleHelper.CreatePanel(
                bg.transform, "Badge", new Color(0.90f, 0.20f, 0.22f, 1f), circleSpr != null ? circleSpr : btnSpr,
                new Vector2(0.58f, 0.60f), new Vector2(1.06f, 1.08f), false);
            badge.type = Image.Type.Simple;
            Outline bOut = badge.gameObject.AddComponent<Outline>();
            bOut.effectColor = new Color(1f, 1f, 1f, 0.80f);
            bOut.effectDistance = new Vector2(1.25f, -1.25f);
            badgeTxt = UIStyleHelper.CreateLabel(
                badge.transform, "Count", "0", 9, 13, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, UIFontWeight.Bold);
            badge.gameObject.SetActive(false);
            badgeGo = badge.gameObject;

            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            bg.gameObject.AddComponent<UIButtonFeedback>();
            return btn;
        }

        private void ApplyFloatingBottomDockStyle()
        {
            BuildEdgeVignetteOverlays();
            Transform dock = transform.Find("Bottom_Nav");
            if (dock == null)
                dock = transform.Find("BottomNav");
            if (dock == null && navButtons != null && navButtons.Count > 0 && navButtons[0] != null)
                dock = navButtons[0].transform.parent;
            if (dock == null) return;

            // Alt menuyu en alta sabitle ve kenarlari ekrana sifirla
            RectTransform rt = dock.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0.088f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            Image bg = dock.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.type = Image.Type.Simple;
                bg.color = new Color(0.000f, 0.090f, 0.122f, 0.99f); // #00171F Koyu Mavi
            }

            Transform oldBorder = dock.Find("DockBorder");
            if (oldBorder != null) oldBorder.gameObject.SetActive(false);

            // Ince ust ayirici cizgi (#073B4C)
            if (dock.Find("TopHairline") == null)
            {
                Image line = UIStyleHelper.CreatePanel(
                    dock, "TopHairline", new Color(0.027f, 0.231f, 0.298f, 1f), null,
                    new Vector2(0f, 0.96f), new Vector2(1f, 1f), false);
                line.transform.SetAsFirstSibling();
            }

            Color iconWhite = new Color(1.000f, 1.000f, 0.941f, 1f); // #FFFFF0
            for (int i = 0; i < navButtonIcons.Count; i++)
                if (navButtonIcons[i] != null) navButtonIcons[i].color = iconWhite;
            for (int i = 0; i < navButtonLabels.Count; i++)
                if (navButtonLabels[i] != null) navButtonLabels[i].color = iconWhite;

            // Alt menu 5. buton: Harita (sagdaki bosluk kapandi, tek duzende 5 buton)
            if (navButtons != null && navButtons.Count > 4 && navButtons[4] != null)
            {
                navButtons[4].gameObject.SetActive(true);
            }
            if (navButtonIcons.Count > 4 && navButtonIcons[4] != null)
            {
                Sprite mapSpr = UIKenneyIcons.Get("map");
                if (mapSpr != null)
                {
                    navButtonIcons[4].sprite = mapSpr;
                    navButtonIcons[4].color = iconWhite;
                    navButtonIcons[4].preserveAspect = true;
                }
            }
            if (navButtonLabels.Count > 4 && navButtonLabels[4] != null)
            {
                navButtonLabels[4].text = "Haritalar";
                navButtonLabels[4].color = iconWhite;
            }
        }

        private static void SetSideBadge(GameObject badgeGo, Text badgeTxt, int claimableCount, bool hasPending = false)
        {
            if (badgeGo == null) return;
            bool showCount = claimableCount > 0;
            bool showDot = !showCount && hasPending;
            bool show = showCount || showDot;
            badgeGo.SetActive(show);
            if (!show) return;

            RectTransform rt = badgeGo.GetComponent<RectTransform>();
            if (rt != null)
            {
                if (showDot)
                {
                    rt.anchorMin = new Vector2(0.72f, 0.72f);
                    rt.anchorMax = new Vector2(1.04f, 1.04f);
                }
                else
                {
                    rt.anchorMin = new Vector2(0.58f, 0.60f);
                    rt.anchorMax = new Vector2(1.06f, 1.06f);
                }
            }

            if (badgeTxt != null)
            {
                badgeTxt.gameObject.SetActive(showCount);
                if (showCount)
                    badgeTxt.text = claimableCount > 99 ? "99+" : claimableCount.ToString();
            }
        }

        private void BuildOnboardingBannerIfNeeded()
        {
            if (PlayerPrefs.GetInt(PREF_ONBOARDING_DONE, 0) == 1) return;

            Image pill = UIStyleHelper.CreatePanel(
                transform, "Onboarding_Guide_Pill", UIPalette.SlateDark, _sharedCardSprite,
                new Vector2(0.05f, 0.778f), new Vector2(0.95f, 0.848f), true);

            _txtOnboarding = UIStyleHelper.CreateLabel(
                pill.transform, "GuideTxt", "", UITypography.BodyMin, UITypography.BodyMax,
                Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.08f), new Vector2(0.76f, 0.92f));

            Button btnSkip = UIStyleHelper.CreateButton(
                pill.transform, "Btn_NextGuide", "ANLADIM",
                UIPalette.Primary, _sharedCardSprite,
                new Vector2(0.78f, 0.14f), new Vector2(0.97f, 0.86f), out _, UITypography.ButtonMin, UITypography.ButtonMax);
            btnSkip.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                AdvanceOnboarding();
            });

            _onboardingBanner = pill.gameObject;
            _onboardingStep = 0;
            UpdateOnboardingText();
        }

        private void UpdateOnboardingText()
        {
            if (_txtOnboarding == null || _onboardingBanner == null) return;
            switch (_onboardingStep)
            {
                case 0:
                    _txtOnboarding.text = "1/3 • İlk kuryen yola çıktı! Alt menüden Araçlar'ı açıp filonu büyüt.";
                    break;
                case 1:
                    _txtOnboarding.text = "2/3 • Şoförler sekmesinden yeni şoför al ve boş araçlara ata.";
                    break;
                case 2:
                    _txtOnboarding.text = "3/3 • Araçlar kirlendikçe Yıkama sekmesinden oto yıkamanı yönet!";
                    break;
                default:
                    CompleteOnboarding();
                    break;
            }
        }

        private void AdvanceOnboarding()
        {
            _onboardingStep++;
            if (_onboardingStep >= 3) CompleteOnboarding();
            else UpdateOnboardingText();
        }

        private void CompleteOnboarding()
        {
            PlayerPrefs.SetInt(PREF_ONBOARDING_DONE, 1);
            PlayerPrefs.Save();
            if (_onboardingBanner != null) UISmoothAnimator.Close(_onboardingBanner, 0.14f);
        }

        public void OpenFleetUpgradeFromGallery()
        {
            SwitchTab(GameTab.Vehicles);
            if (btnUpgradeFleet != null)
            {
                UISmoothAnimator.Pulse(btnUpgradeFleet.gameObject, 0.55f);
            }
        }

        private void EnhanceVehiclesPanel()
        {
            if (panelVehicles == null) return;

            Transform root = panelVehicles.transform;
            ModernModalTheme.ApplyUniformShell(
                root, "ARAÇLAR", "Filo & Yükseltme", "fast", closeIconSprite,
                () => { AudioManager.Instance?.PlayClick(); SwitchTab(GameTab.Home); });

            ApplyCommonGlassChrome(root, "Vehicles_Summary_Pills", "Toplam Araç", "fast", "Günlük Bakım", "repair");
            RefreshCommonSummaryPills(GameTab.Vehicles);

            Transform hdrTr = root.Find("Uniform_ModalHeader");
            if (hdrTr != null)
            {
                UIStyleHelper.SetAnchors(hdrTr.GetComponent<RectTransform>(), new Vector2(0f, 0.890f), new Vector2(1f, 1f));
                Transform titleTr = hdrTr.Find("Title");
                if (titleTr != null)
                {
                    UIStyleHelper.SetAnchors(titleTr.GetComponent<RectTransform>(), new Vector2(0.155f, 0.45f), new Vector2(0.83f, 0.90f));
                    Text ht = titleTr.GetComponent<Text>();
                    if (ht != null)
                    {
                        ht.font = UITheme.FontBold;
                        ht.fontStyle = FontStyle.Bold;
                        ht.fontSize = 44;
                        ht.resizeTextForBestFit = true;
                        ht.resizeTextMinSize = 28;
                        ht.resizeTextMaxSize = 48;
                    }
                }
                Transform subHdrTr = hdrTr.Find("Sub");
                if (subHdrTr != null)
                {
                    UIStyleHelper.SetAnchors(subHdrTr.GetComponent<RectTransform>(), new Vector2(0.155f, 0.12f), new Vector2(0.83f, 0.44f));
                    Text st = subHdrTr.GetComponent<Text>();
                    if (st != null)
                    {
                        st.font = UITheme.FontRegular;
                        st.fontSize = 24;
                        st.resizeTextForBestFit = true;
                        st.resizeTextMinSize = 16;
                        st.resizeTextMaxSize = 26;
                    }
                }
                Transform closeTr = hdrTr.Find("BtnClose");
                if (closeTr != null)
                    UIStyleHelper.SetAnchors(closeTr.GetComponent<RectTransform>(), new Vector2(0.862f, 0.19f), new Vector2(0.972f, 0.81f));
            }

            // Ustteki ortak ApplyCommonGlassChrome renklerini koru
            ApplyCommonGlassChrome(root, "Vehicles_Summary_Pills", "Toplam Araç", "fast", "Günlük Bakım", "repair");

            // Tekrara dusen Sub metnini gizle (bilgi zaten ust ozet kapsullerinde var)
            Transform subTr = root.Find("Sub");
            if (subTr != null) subTr.gameObject.SetActive(false);
            if (txtFleetHeader != null)
            {
                txtFleetHeader.color = Color.white;
                txtFleetHeader.font = UITheme.FontBold;
                txtFleetHeader.fontStyle = FontStyle.Bold;
            }

            if (btnOpenVehicleGallery != null)
            {
                // Bolge filtresiyle yan yana sag (%43) genislikte zumrut yesili yuvarlatilmis pill buton
                UIStyleHelper.SetAnchors(btnOpenVehicleGallery.GetComponent<RectTransform>(), new Vector2(0.56f, 0.742f), new Vector2(0.97f, 0.806f));
                btnOpenVehicleGallery.transform.SetAsLastSibling();
                Image galBtnImg = btnOpenVehicleGallery.GetComponent<Image>();
                if (galBtnImg != null)
                {
                    galBtnImg.sprite = UIKenneySkin.PillSprite;
                    galBtnImg.type = Image.Type.Sliced;
                    galBtnImg.pixelsPerUnitMultiplier = 1f;
                    galBtnImg.color = UITheme.Current.primaryGreen;
                }
                Outline gOut = btnOpenVehicleGallery.GetComponent<Outline>();
                if (gOut == null) gOut = btnOpenVehicleGallery.gameObject.AddComponent<Outline>();
                gOut.effectColor = new Color(0.75f, 1f, 0.88f, 0.45f);
                gOut.effectDistance = new Vector2(1f, -1f);
                Shadow sh = btnOpenVehicleGallery.GetComponent<Shadow>();
                if (sh == null) sh = btnOpenVehicleGallery.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.06f, 0.38f, 0.22f, 0.85f);
                sh.effectDistance = new Vector2(0f, -3f);
                BoostButtonLabel(txtOpenVehicleGallery, 14, 20);
                if (txtOpenVehicleGallery != null)
                {
                    txtOpenVehicleGallery.color = Color.white;
                    txtOpenVehicleGallery.font = UITheme.FontBold;
                    txtOpenVehicleGallery.fontStyle = FontStyle.Bold;
                }
            }

            // Dengeli 2x2 yukseltme izgarasi (dis kenar ve orta bosluklar simetrik)
            if (btnUpgradeGallery != null)
            {
                UIStyleHelper.SetAnchors(btnUpgradeGallery.GetComponent<RectTransform>(), new Vector2(0.04f, 0.315f), new Vector2(0.485f, 0.515f));
                ModernUIKit.AddSoftShadow(btnUpgradeGallery.gameObject, -2.5f);
                BoostButtonLabel(txtUpgradeGallery, 16, 23);
            }

            if (btnUpgradeFleet != null)
            {
                UIStyleHelper.SetAnchors(btnUpgradeFleet.GetComponent<RectTransform>(), new Vector2(0.515f, 0.315f), new Vector2(0.96f, 0.515f));
                ModernUIKit.AddSoftShadow(btnUpgradeFleet.gameObject, -2.5f);
                BoostButtonLabel(txtUpgradeFleet, 16, 23);
            }

            if (btnUpgradeSpeed == null)
            {
                btnUpgradeSpeed = ModernUIKit.CreateModernButton(
                    root, "Btn_UpgradeSpeed", "HIZ YÜKSELT",
                    ModernButtonVariant.Upgrade,
                    new Vector2(0.04f, 0.080f), new Vector2(0.485f, 0.280f),
                    out txtUpgradeSpeed, null, true, 16, 24);
            }
            else
            {
                UIStyleHelper.SetAnchors(btnUpgradeSpeed.GetComponent<RectTransform>(), new Vector2(0.04f, 0.080f), new Vector2(0.485f, 0.280f));
            }

            if (btnUpgradeIncome == null)
            {
                btnUpgradeIncome = ModernUIKit.CreateModernButton(
                    root, "Btn_UpgradeIncome", "GELİR YÜKSELT",
                    ModernButtonVariant.Repair,
                    new Vector2(0.515f, 0.080f), new Vector2(0.96f, 0.280f),
                    out txtUpgradeIncome, null, true, 16, 24);
            }
            else
            {
                UIStyleHelper.SetAnchors(btnUpgradeIncome.GetComponent<RectTransform>(), new Vector2(0.515f, 0.080f), new Vector2(0.96f, 0.280f));
            }
        }

        private void EnhanceDriversPanel()
        {
            if (panelDrivers == null) return;
            Transform root = panelDrivers.transform;
            ModernModalTheme.ApplyUniformShell(
                root, "ŞOFÖRLER", "Ekip & Atama", "users", closeIconSprite,
                () => { AudioManager.Instance?.PlayClick(); SwitchTab(GameTab.Home); });

            ApplyCommonGlassChrome(root, "Drivers_Summary_Pills", "Aktif Şoför", "users", "Maaş Gideri", "coin");
            RefreshCommonSummaryPills(GameTab.Drivers);
        }

        /// <summary>
        /// Ortak UIThemeConfig + UIThemedElement katmanini bir yönetim paneline uygular.
        /// Mevcut buton event'lerine ve dinamik liste kodlarina dokunmaz.
        /// </summary>
        private static void ApplyCommonGlassChrome(
            Transform root, string summaryRowName,
            string leftLabel, string leftIcon,
            string rightLabel, string rightIcon)
        {
            if (root == null) return;
            UIThemeConfig theme = UITheme.Current;

            // Alt Canvas izolasyonu: yonetim paneli ici rebuild/scroll islemleri ana HUD Canvas'i kirletmez
            if (root.GetComponent<Canvas>() == null)
            {
                root.gameObject.AddComponent<Canvas>();
                root.gameObject.AddComponent<GraphicRaycaster>();
            }

            Image bg = root.GetComponent<Image>();
            if (bg == null) bg = root.gameObject.AddComponent<Image>();
            bg.sprite = null;
            bg.type = Image.Type.Simple;
            bg.color = theme.backdropColor;
            UIThemedElement bgThemed = root.GetComponent<UIThemedElement>();
            if (bgThemed == null) bgThemed = root.gameObject.AddComponent<UIThemedElement>();
            bgThemed.Configure(UIElementThemeRole.BackdropBg, theme, false);

            Transform hdrTr = root.Find("Uniform_ModalHeader");
            if (hdrTr != null)
            {
                Image hdrBg = hdrTr.GetComponent<Image>();
                if (hdrBg != null)
                {
                    hdrBg.sprite = null;
                    hdrBg.type = Image.Type.Simple;
                    hdrBg.color = new Color(0.078f, 0.157f, 0.231f, 1f); // #14283B modern koyu petrol header
                }
                Outline hdrOl = hdrTr.GetComponent<Outline>();
                if (hdrOl != null) hdrOl.enabled = false;

                // Alt kenarda ince parlak ayirici cizgi (#4A7491, alfa %35)
                if (hdrTr.Find("HeaderBottomDivider") == null)
                {
                    Image div = UIStyleHelper.CreatePanel(
                        hdrTr, "HeaderBottomDivider", new Color(0.290f, 0.455f, 0.569f, 0.35f), null,
                        new Vector2(0f, 0f), new Vector2(1f, 0.03f), false);
                    div.raycastTarget = false;
                }

                Transform iconChip = hdrTr.Find("IconChip");
                if (iconChip != null)
                {
                    Image icImg = iconChip.GetComponent<Image>();
                    if (icImg != null)
                    {
                        icImg.sprite = UIKenneySkin.RoundedRectSprite;
                        icImg.type = Image.Type.Sliced;
                        icImg.pixelsPerUnitMultiplier = 1f;
                        icImg.raycastTarget = true;
                    }
                    UIThemedElement icThemed = iconChip.GetComponent<UIThemedElement>();
                    if (icThemed == null) icThemed = iconChip.gameObject.AddComponent<UIThemedElement>();
                    icThemed.Configure(UIElementThemeRole.SecondaryBtn, theme, false);
                    if (iconChip.Find("TopSheen") == null)
                    {
                        UIStyleHelper.CreatePanel(
                            iconChip, "TopSheen", new Color(1f, 1f, 1f, 0.22f), UIKenneySkin.RoundedRectSprite,
                            new Vector2(0.08f, 0.55f), new Vector2(0.92f, 0.92f), false);
                    }

                    // Sol ok/ikon rozetine geri butonu ozelligi bagla (ok ikonunu sola cevir)
                    Transform innerIco = iconChip.Find("HeaderIco");
                    if (innerIco == null) innerIco = iconChip.Find("Icon");
                    if (innerIco == null && iconChip.childCount > 0)
                    {
                        for (int ci = 0; ci < iconChip.childCount; ci++)
                        {
                            if (iconChip.GetChild(ci).name != "TopSheen") { innerIco = iconChip.GetChild(ci); break; }
                        }
                    }
                    if (innerIco != null && hdrTr.parent != null && hdrTr.parent.name.ToLowerInvariant().Contains("veh"))
                    {
                        innerIco.localScale = new Vector3(-1f, 1f, 1f);
                    }

                    Button backBtn = iconChip.GetComponent<Button>();
                    if (backBtn == null)
                    {
                        backBtn = iconChip.gameObject.AddComponent<Button>();
                        backBtn.targetGraphic = icImg;
                        iconChip.gameObject.AddComponent<UIButtonFeedback>();
                    }
                    backBtn.onClick.RemoveAllListeners();
                    Transform closeRef = hdrTr.Find("BtnClose");
                    if (closeRef == null) closeRef = hdrTr.Find("Btn_Close");
                    Button closeBtnRef = closeRef != null ? closeRef.GetComponent<Button>() : null;
                    backBtn.onClick.AddListener(() =>
                    {
                        AudioManager.Instance?.PlayClick();
                        if (closeBtnRef != null && closeBtnRef.onClick != null)
                            closeBtnRef.onClick.Invoke();
                        else if (UIManager.Instance != null)
                            UIManager.Instance.SwitchTab(GameTab.Home);
                    });
                }

                Transform titleTr = hdrTr.Find("Title");
                if (titleTr != null)
                {
                    UIThemedElement tThemed = titleTr.GetComponent<UIThemedElement>();
                    if (tThemed == null) tThemed = titleTr.gameObject.AddComponent<UIThemedElement>();
                    tThemed.Configure(UIElementThemeRole.TitleText, theme, false);
                }

                Transform subTr = hdrTr.Find("Sub");
                if (subTr == null) subTr = hdrTr.Find("Subtitle");
                if (subTr != null)
                {
                    // UIThemedElement rengi ezmesin; alt baslik buyuk ve net acik mavi-beyaz (#D8E8F5)
                    UIThemedElement oldSubTheme = subTr.GetComponent<UIThemedElement>();
                    if (oldSubTheme != null) Destroy(oldSubTheme);
                    Text sTxt = subTr.GetComponent<Text>();
                    if (sTxt != null)
                    {
                        sTxt.font = UITheme.FontSemiBold;
                        sTxt.fontStyle = FontStyle.Normal;
                        sTxt.fontSize = 26;
                        sTxt.resizeTextForBestFit = true;
                        sTxt.resizeTextMinSize = 20;
                        sTxt.resizeTextMaxSize = 28;
                        sTxt.color = new Color(0.847f, 0.910f, 0.961f, 1f); // #D8E8F5
                    }
                }

                Transform closeTr = hdrTr.Find("BtnClose");
                if (closeTr == null) closeTr = hdrTr.Find("Btn_Close");
                if (closeTr != null)
                {
                    Image cImg = closeTr.GetComponent<Image>();
                    if (cImg != null)
                    {
                        cImg.sprite = UIKenneySkin.RoundedRectSprite;
                        cImg.type = Image.Type.Sliced;
                        cImg.pixelsPerUnitMultiplier = 1f;
                    }
                    ModernUIKit.AddSoftShadow(closeTr.gameObject, -2.5f);
                    if (closeTr.Find("TopSheen") == null)
                    {
                        UIStyleHelper.CreatePanel(
                            closeTr, "TopSheen", new Color(1f, 1f, 1f, 0.20f), UIKenneySkin.RoundedRectSprite,
                            new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.92f), false);
                    }
                    UIThemedElement cThemed = closeTr.GetComponent<UIThemedElement>();
                    if (cThemed == null) cThemed = closeTr.gameObject.AddComponent<UIThemedElement>();
                    cThemed.Configure(UIElementThemeRole.CloseBtn, theme, false);
                }
            }

            if (root.Find(summaryRowName) == null)
            {
                GameObject row = new GameObject(summaryRowName, typeof(RectTransform));
                row.transform.SetParent(root, false);
                UIStyleHelper.SetAnchors(row.GetComponent<RectTransform>(), new Vector2(0.03f, 0.822f), new Vector2(0.97f, 0.880f));

                CreateThemedSummaryPill(row.transform, "Pill_Left", leftLabel, leftIcon, new Vector2(0f, 0f), new Vector2(0.488f, 1f), theme);
                CreateThemedSummaryPill(row.transform, "Pill_Right", rightLabel, rightIcon, new Vector2(0.512f, 0f), new Vector2(1f, 1f), theme);
            }
        }

        private static void CreateThemedSummaryPill(
            Transform parent, string name, string label, string iconKey,
            Vector2 aMin, Vector2 aMax, UIThemeConfig theme)
        {
            Image pill = UIStyleHelper.CreatePanel(
                parent, name, theme.pillBg, UIKenneySkin.PillSprite, aMin, aMax, false);
            pill.type = Image.Type.Sliced;
            pill.pixelsPerUnitMultiplier = 1f;
            Outline ol = pill.gameObject.AddComponent<Outline>();
            ol.effectColor = theme.glassBorder;
            ol.effectDistance = new Vector2(1f, -1f);
            pill.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.PillBg, theme, true);

            UIKenneyIcons.PlaceIcon(pill.transform, iconKey, theme.goldBadge,
                new Vector2(0.04f, 0.22f), new Vector2(0.14f, 0.78f), "Ico");

            Text lbl = UIStyleHelper.CreateLabel(
                pill.transform, "Lbl", label,
                16, 22, new Color(0.847f, 0.902f, 0.949f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.16f, 0.10f), new Vector2(0.64f, 0.90f), UIFontWeight.SemiBold);

            Text val = UIStyleHelper.CreateLabel(
                pill.transform, "Val", "-",
                18, 24, theme.glassValueText, TextAnchor.MiddleRight,
                new Vector2(0.62f, 0.10f), new Vector2(0.95f, 0.90f), UIFontWeight.Bold);
            val.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.ValueText, theme, false);
        }

        private void RefreshCommonSummaryPills(GameTab tab)
        {
            if (FleetManager.Instance == null) return;
            if (tab == GameTab.Vehicles && panelVehicles != null)
            {
                Transform row = panelVehicles.transform.Find("Vehicles_Summary_Pills");
                if (row != null)
                {
                    int owned = FleetManager.Instance.OwnedVehicles.Count;
                    int cap = FleetManager.Instance.MaxVehicleSlots;
                    double upkeep = owned * 120;
                    SetSummaryVal(row, "Pill_Left/Val", $"{owned}/{cap}");
                    SetSummaryVal(row, "Pill_Right/Val", $"₺{upkeep:N0}");
                }
            }
            else if (tab == GameTab.Drivers && panelDrivers != null)
            {
                Transform row = panelDrivers.transform.Find("Drivers_Summary_Pills");
                if (row != null)
                {
                    int hired = FleetManager.Instance.HiredDrivers.Count;
                    int cap = FleetManager.Instance.MaxDriverSlots;
                    double salary = hired * 90;
                    SetSummaryVal(row, "Pill_Left/Val", $"{hired}/{cap}");
                    SetSummaryVal(row, "Pill_Right/Val", $"₺{salary:N0}");
                }
            }
            else if (tab == GameTab.Warehouses && panelWarehouses != null)
            {
                Transform row = panelWarehouses.transform.Find("Warehouses_Summary_Pills");
                if (row != null)
                {
                    int whLevel = WarehouseManager.Instance != null ? WarehouseManager.Instance.WarehouseLevel : 1;
                    int cap = FleetManager.Instance.MaxVehicleSlots;
                    int used = FleetManager.Instance.OwnedVehicles.Count;
                    SetSummaryVal(row, "Pill_Left/Val", $"Sv.{whLevel}");
                    SetSummaryVal(row, "Pill_Right/Val", $"{used} / {cap}");
                }
            }
        }

        private static void SetSummaryVal(Transform row, string path, string value)
        {
            Transform tr = row.Find(path);
            if (tr == null) return;
            Text txt = tr.GetComponent<Text>();
            if (txt != null) txt.text = value;
        }

        private void EnhanceProfilePanel()
        {
            if (panelProfile == null) return;
            Transform root = panelProfile.transform;
            RectTransform rootRt = root as RectTransform;
            if (rootRt != null)
            {
                rootRt.anchorMin = new Vector2(0f, 0f);
                rootRt.anchorMax = new Vector2(1f, 1f);
                rootRt.offsetMin = Vector2.zero;
                rootRt.offsetMax = Vector2.zero;
            }

            ModernModalTheme.ApplyUniformShell(
                root, "PROFİL", "Şirket & Hesap", "users", closeIconSprite,
                () => { AudioManager.Instance?.PlayClick(); SwitchTab(GameTab.Home); });

            // Duz gri arka plani kaldir -> koyu lacivert-petrol (#0E1F2F -> #19364F) yumusak gradient
            Image rootImg = panelProfile.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.sprite = CreateProfileBackdropGradient();
                rootImg.type = Image.Type.Simple;
                rootImg.color = Color.white;
            }

            // Mobil klavye acilinca Sirket Adi giris kutusunun kapanmamasi icin hafif yukari kaydirma
            KeyboardShiftHelper kbShift = root.GetComponent<KeyboardShiftHelper>();
            if (kbShift == null) kbShift = root.gameObject.AddComponent<KeyboardShiftHelper>();
            kbShift.Configure(rootRt, 0.10f);

            // Bilinen yeni ogeler haric panelProfile icindeki TUM eski goruntuleri/ikonlari/yazilari gizle
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform ch = root.GetChild(i);
                if (ch == null) continue;
                bool keep = ch.name == "Uniform_ModalHeader"
                         || ch.name == "Profile_HeroCard"
                         || ch.name == "CompanyName_Row"
                         || ch.name == "Profile_StatsCard"
                         || ch.name == "Profile_Shortcuts_Row"
                         || (txtProfileTitleName != null && ch == txtProfileTitleName.transform)
                         || (txtProfileStats != null && ch == txtProfileStats.transform)
                         || (btnOpenSettingsSub != null && ch == btnOpenSettingsSub.transform)
                         || (panelSettingsSub != null && ch == panelSettingsSub.transform);
                if (!keep) ch.gameObject.SetActive(false);
            }

            // Header ince, yuvarlatilmis kart gorunumunde & parlak kapatma butonu
            Transform profileHdr = root.Find("Uniform_ModalHeader");
            if (profileHdr != null)
            {
                RectTransform hdrRt = profileHdr.GetComponent<RectTransform>();
                if (hdrRt != null)
                {
                    hdrRt.anchorMin = new Vector2(0.03f, 0.875f);
                    hdrRt.anchorMax = new Vector2(0.97f, 0.978f);
                    hdrRt.offsetMin = Vector2.zero;
                    hdrRt.offsetMax = Vector2.zero;
                }
                Image hdrImg = profileHdr.GetComponent<Image>();
                if (hdrImg != null)
                {
                    hdrImg.sprite = UIKenneySkin.RoundedRectSprite;
                    hdrImg.type = Image.Type.Sliced;
                    hdrImg.pixelsPerUnitMultiplier = 1f;
                    hdrImg.color = new Color(0.086f, 0.173f, 0.298f, 0.98f);
                }
                Outline hOut = profileHdr.GetComponent<Outline>();
                if (hOut == null) hOut = profileHdr.gameObject.AddComponent<Outline>();
                hOut.effectColor = new Color(0.55f, 0.78f, 0.94f, 0.36f);
                hOut.effectDistance = new Vector2(1.2f, -1.2f);
                ModernUIKit.AddSoftShadow(profileHdr.gameObject, -4f);

                // Sag ustteki kirmizi kapatma ('X') butonunu parlak, yumusak koseli ve derinlikli yap
                Button closeB = profileHdr.GetComponentInChildren<Button>(true);
                if (closeB != null)
                {
                    Image cImg = closeB.GetComponent<Image>();
                    if (cImg != null)
                    {
                        cImg.sprite = UIKenneySkin.RoundedRectSprite;
                        cImg.type = Image.Type.Sliced;
                        cImg.pixelsPerUnitMultiplier = 1f;
                        cImg.color = new Color(0.90f, 0.22f, 0.26f, 1f);
                    }
                    Outline cOut = closeB.GetComponent<Outline>();
                    if (cOut == null) cOut = closeB.gameObject.AddComponent<Outline>();
                    cOut.effectColor = new Color(1f, 0.78f, 0.78f, 0.45f);
                    cOut.effectDistance = new Vector2(1f, -1f);
                    ModernUIKit.AddSoftShadow(closeB.gameObject, -2.5f);
                    if (closeB.transform.Find("TopSheen") == null)
                    {
                        UIStyleHelper.CreatePanel(
                            closeB.transform, "TopSheen", new Color(1f, 1f, 1f, 0.22f), UIKenneySkin.RoundedRectSprite,
                            new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.92f), false);
                    }
                }
                profileHdr.SetAsLastSibling();
            }

            Color whiteText = new Color(1f, 1f, 0.941f, 1f);
            string savedName = PlayerPrefs.GetString(PREF_COMPANY_NAME, "CourierBoss");

            // 1. Ferah Ortalanmis Profil Karti (Sol: Avatar | Yaninda: Sirket Adi + ID + Copy Icon)
            if (root.Find("Profile_HeroCard") == null)
            {
                Image hero = UIStyleHelper.CreatePanel(
                    root, "Profile_HeroCard", ModernPalette.HeaderNavy, UIKenneySkin.RoundedRectSprite,
                    new Vector2(0.04f, 0.695f), new Vector2(0.96f, 0.855f), false);
                hero.type = Image.Type.Sliced;
                hero.pixelsPerUnitMultiplier = 1f;
                ModernUIKit.AddSoftShadow(hero.gameObject, -4f);

                Sprite avatarSpr = null;
                Transform legProf = transform.Find("Top_HUD/Btn_TopProfile");
                if (legProf != null)
                {
                    Image legImg = legProf.GetComponent<Image>();
                    if (legImg != null) avatarSpr = legImg.sprite;
                }

                Image avFrame = UIStyleHelper.CreatePanel(
                    hero.transform, "AvatarFrame", new Color(0.12f, 0.56f, 0.92f, 1f), UIKenneySkin.RoundedRectSprite,
                    new Vector2(0.035f, 0.12f), new Vector2(0.225f, 0.88f), false);
                avFrame.type = Image.Type.Sliced;
                avFrame.pixelsPerUnitMultiplier = 1f;
                Outline avOut = avFrame.gameObject.AddComponent<Outline>();
                avOut.effectColor = new Color(0.55f, 0.86f, 1f, 0.65f);
                avOut.effectDistance = new Vector2(1.4f, -1.4f);
                ModernUIKit.AddSoftShadow(avFrame.gameObject, -3f);
                Image avImg = UIStyleHelper.CreatePanel(
                    avFrame.transform, "AvatarImg", Color.white, avatarSpr != null ? avatarSpr : UIKenneySkin.RoundedRectSprite,
                    new Vector2(0.07f, 0.07f), new Vector2(0.93f, 0.93f), false);
                avImg.preserveAspect = true;
                if (avatarSpr == null)
                {
                    avImg.color = ModernPalette.SurfaceBg;
                    UIKenneyIcons.PlaceIcon(avImg.transform, "users", whiteText,
                        new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f), "AvatarIco");
                }

                // Oyuncu ID satiri (koyu ic bukey kapsul) + sadece ikonlu yesil kopyala butonu
                string playerId = GetOrCreateShortPlayerId();
                Image idPill = UIStyleHelper.CreatePanel(
                    hero.transform, "PlayerId_Pill", new Color(0.042f, 0.086f, 0.145f, 0.96f), UIKenneySkin.PillSprite,
                    new Vector2(0.255f, 0.15f), new Vector2(0.830f, 0.44f), false);
                idPill.type = Image.Type.Sliced;
                idPill.pixelsPerUnitMultiplier = 1f;
                Outline idOut = idPill.gameObject.AddComponent<Outline>();
                idOut.effectColor = new Color(0.35f, 0.52f, 0.72f, 0.35f);
                idOut.effectDistance = new Vector2(1f, -1f);
                UIStyleHelper.CreateLabel(
                    idPill.transform, "Txt_PlayerId", "ID: " + playerId,
                    15, 22, new Color(0.86f, 0.94f, 1f, 1f), TextAnchor.MiddleCenter,
                    new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.96f), UIFontWeight.Bold);

                Image copyBg = UIStyleHelper.CreatePanel(
                    hero.transform, "Btn_CopyPlayerId", new Color(0.086f, 0.639f, 0.290f, 1f), UIKenneySkin.PillSprite,
                    new Vector2(0.848f, 0.15f), new Vector2(0.965f, 0.44f), true);
                copyBg.type = Image.Type.Sliced;
                copyBg.pixelsPerUnitMultiplier = 1f;
                UIStyleHelper.CreatePanel(
                    copyBg.transform, "TopSheen", new Color(1f, 1f, 1f, 0.20f), UIKenneySkin.PillSprite,
                    new Vector2(0.08f, 0.55f), new Vector2(0.92f, 0.90f), false);
                Outline copyOut = copyBg.gameObject.AddComponent<Outline>();
                copyOut.effectColor = new Color(0.65f, 1f, 0.78f, 0.45f);
                copyOut.effectDistance = new Vector2(1f, -1f);
                ModernUIKit.AddSoftShadow(copyBg.gameObject, -2f);
                Image copyIco = UIKenneyIcons.PlaceIcon(copyBg.transform, "quests", Color.white,
                    new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), "CopyIco");
                if (copyIco != null)
                {
                    copyIco.rectTransform.offsetMin = new Vector2(-1f, -1f);
                    copyIco.rectTransform.offsetMax = new Vector2(1f, 1f);
                }
                Button copyBtn = copyBg.gameObject.AddComponent<Button>();
                copyBtn.targetGraphic = copyBg;
                copyBg.gameObject.AddComponent<UIButtonFeedback>();
                copyBtn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    GUIUtility.systemCopyBuffer = playerId;
                    ShowToast("ID kopyalandı: " + playerId, isWarning: false);
                });
            }

            if (txtProfileTitleName != null)
            {
                txtProfileTitleName.color = whiteText;
                txtProfileTitleName.fontStyle = FontStyle.Bold;
                txtProfileTitleName.alignment = TextAnchor.MiddleLeft;
                txtProfileTitleName.text = savedName;
                UIStyleHelper.SetAnchors(txtProfileTitleName.rectTransform, new Vector2(0.28f, 0.778f), new Vector2(0.92f, 0.840f));
                txtProfileTitleName.transform.SetAsLastSibling();
            }

            // 2. Sirket Adi Duzenleme Kutusu (Yumusak yuvarlatilmis pill + yuksek kontrastli okunakli yazi)
            if (root.Find("CompanyName_Row") == null)
            {
                Image nameRow = UIStyleHelper.CreatePanel(
                    root, "CompanyName_Row", ModernModalTheme.UnifiedSummaryBg, UIKenneySkin.RoundedRectSprite,
                    new Vector2(0.04f, 0.585f), new Vector2(0.96f, 0.672f), false);
                nameRow.type = Image.Type.Sliced;
                nameRow.pixelsPerUnitMultiplier = 1.0f;

                Image inputBg = UIStyleHelper.CreatePanel(
                    nameRow.transform, "Input_CompanyName", Color.white, UIKenneySkin.PillSprite,
                    new Vector2(0.025f, 0.14f), new Vector2(0.700f, 0.86f), true);
                inputBg.type = Image.Type.Sliced;
                inputBg.pixelsPerUnitMultiplier = 1.0f;
                Outline inpOut = inputBg.gameObject.AddComponent<Outline>();
                inpOut.effectColor = new Color(0.561f, 0.651f, 0.749f, 0.85f);
                inpOut.effectDistance = new Vector2(1.25f, -1.25f);
                ModernUIKit.AddSoftShadow(inputBg.gameObject, -2f);

                Text inputText = UIStyleHelper.CreateLabel(
                    inputBg.transform, "Text", savedName, 16, 22, ModernModalTheme.UnifiedTitleInk, TextAnchor.MiddleLeft,
                    new Vector2(0.06f, 0.06f), new Vector2(0.84f, 0.94f), UIFontWeight.Bold);
                inputText.fontStyle = FontStyle.Bold;
                inputText.supportRichText = false;
                Text placeholder = UIStyleHelper.CreateLabel(
                    inputBg.transform, "Placeholder", "Şirket adını yaz...", 15, 20, new Color(0.392f, 0.455f, 0.545f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.06f, 0.06f), new Vector2(0.84f, 0.94f), UIFontWeight.Regular);

                // Sag kenarda kucuk duzenleme ikonu
                UIKenneyIcons.PlaceIcon(
                    inputBg.transform, "repair", new Color(0.39f, 0.46f, 0.55f, 0.75f),
                    new Vector2(0.875f, 0.24f), new Vector2(0.955f, 0.76f), "EditIco");

                _inputCompanyName = inputBg.gameObject.AddComponent<InputField>();
                _inputCompanyName.targetGraphic = inputBg;
                _inputCompanyName.textComponent = inputText;
                _inputCompanyName.placeholder = placeholder;
                _inputCompanyName.characterLimit = 22;
                _inputCompanyName.text = savedName;

                bool hasChangedOnce = PlayerPrefs.GetInt(PREF_COMPANY_NAME_CHANGED_ONCE, 0) == 1;
                Text saveBtnLabel;
                Button btnSaveName = ModernUIKit.CreateModernButton(
                    nameRow.transform, "Btn_SaveCompanyName", hasChangedOnce ? "100 ELMAS" : "KAYDET",
                    hasChangedOnce ? ModernButtonVariant.Upgrade : ModernButtonVariant.Repair,
                    new Vector2(0.718f, 0.14f), new Vector2(0.975f, 0.86f),
                    out saveBtnLabel, hasChangedOnce ? "gem" : null, true, 13, 17);
                Image saveImg = btnSaveName.GetComponent<Image>();
                if (saveImg != null)
                {
                    saveImg.sprite = UIKenneySkin.PillSprite;
                    saveImg.type = Image.Type.Sliced;
                    saveImg.pixelsPerUnitMultiplier = 1f;
                    if (hasChangedOnce) saveImg.color = new Color(0.114f, 0.455f, 0.910f, 1f);
                }
                if (saveImg != null)
                {
                    UIStyleHelper.CreatePanel(
                        btnSaveName.transform, "TopSheen", new Color(1f, 1f, 1f, 0.20f), UIKenneySkin.PillSprite,
                        new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.92f), false);
                    ModernUIKit.AddSoftShadow(btnSaveName.gameObject, -2.5f);
                }
                if (saveBtnLabel != null) saveBtnLabel.color = Color.white;
                btnSaveName.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    string newName = _inputCompanyName != null ? _inputCompanyName.text.Trim() : "";
                    if (string.IsNullOrEmpty(newName))
                    {
                        ShowToast("Lütfen geçerli bir şirket adı gir.", isWarning: true);
                        return;
                    }
                    bool alreadyUsedFree = PlayerPrefs.GetInt(PREF_COMPANY_NAME_CHANGED_ONCE, 0) == 1;
                    if (alreadyUsedFree)
                    {
                        if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendGems(100))
                        {
                            ShowToast("Şirket adını tekrar değiştirmek için 100 Elmas gerekli!", isWarning: true);
                            return;
                        }
                    }
                    else
                    {
                        PlayerPrefs.SetInt(PREF_COMPANY_NAME_CHANGED_ONCE, 1);
                        if (saveBtnLabel != null) saveBtnLabel.text = "100 ELMAS";
                        Image btnBg = btnSaveName.GetComponent<Image>();
                        if (btnBg != null) btnBg.color = ModernPalette.UpgradeBlue;
                    }
                    PlayerPrefs.SetString(PREF_COMPANY_NAME, newName);
                    PlayerPrefs.Save();
                    _cachedCompanyName = newName;
                    if (txtProfileTitleName != null) txtProfileTitleName.text = newName;
                    SetPlayerDisplayName(newName);
                    ShowToast(alreadyUsedFree
                        ? $"Şirket adı güncellendi (-100 Elmas): {newName}"
                        : $"Şirket adı kaydedildi: {newName} (Sonraki: 100 Elmas)", isWarning: false);
                });
            }

            // 3. Orta Kisim: 2x2 Ortalanmis Genel Bilgiler (Bolge, Arac, Sofor, Seviye)
            if (txtProfileStats != null) txtProfileStats.gameObject.SetActive(false);
            Transform statsCardTr = root.Find("Profile_StatsCard");
            if (statsCardTr == null)
            {
                GameObject gridGo = new GameObject("Profile_StatsCard", typeof(RectTransform));
                gridGo.transform.SetParent(root, false);
                UIStyleHelper.SetAnchors(gridGo.GetComponent<RectTransform>(), new Vector2(0.04f, 0.315f), new Vector2(0.96f, 0.555f));
                CreateProfileStatTile(gridGo.transform, "Stat_Regions", "BÖLGELER", "map", new Color(0.129f, 0.588f, 0.953f, 1f), new Vector2(0f, 0.525f), new Vector2(0.485f, 1f));
                CreateProfileStatTile(gridGo.transform, "Stat_Vehicles", "ARAÇLAR", "fast", new Color(0.145f, 0.675f, 0.455f, 1f), new Vector2(0.515f, 0.525f), new Vector2(1f, 1f));
                CreateProfileStatTile(gridGo.transform, "Stat_Drivers", "ŞOFÖRLER", "users", new Color(0.949f, 0.463f, 0.369f, 1f), new Vector2(0f, 0f), new Vector2(0.485f, 0.475f));
                CreateProfileStatTile(gridGo.transform, "Stat_Level", "SEVİYE", "star", new Color(0.961f, 0.722f, 0.180f, 1f), new Vector2(0.515f, 0f), new Vector2(1f, 0.475f));
                statsCardTr = gridGo.transform;
            }
            statsCardTr.gameObject.SetActive(true);
            RefreshProfileStatsGrid(statsCardTr);

            // Alt kisim: 4 yuvarlatilmis aksiyon butonu yan yana (SIRALAMA / GUNLUK / HESAP / AYARLAR)
            Transform shortcutsRow = root.Find("Profile_Shortcuts_Row");
            if (shortcutsRow != null)
                UIStyleHelper.SetAnchors(shortcutsRow.GetComponent<RectTransform>(), new Vector2(0.020f, 0.145f), new Vector2(0.980f, 0.205f));

            if (btnOpenSettingsSub != null)
                btnOpenSettingsSub.gameObject.SetActive(false);
        }

        private static Sprite _profileBackdropSprite;
        private static Sprite CreateProfileBackdropGradient()
        {
            if (_profileBackdropSprite != null) return _profileBackdropSprite;
            const int h = 64;
            Texture2D tex = new Texture2D(1, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color bottom = new Color(0.055f, 0.122f, 0.184f, 1f); // #0E1F2F
            Color top = new Color(0.098f, 0.212f, 0.310f, 1f);    // #19364F
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                tex.SetPixel(0, y, Color.Lerp(bottom, top, t));
            }
            tex.Apply();
            _profileBackdropSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, h), new Vector2(0.5f, 0.5f), 100f);
            return _profileBackdropSprite;
        }

        private static string GetOrCreateShortPlayerId()
        {
            const string key = "CE_SHORT_PLAYER_ID";
            string id = PlayerPrefs.GetString(key, "");
            if (string.IsNullOrEmpty(id))
            {
                id = "CE-" + UnityEngine.Random.Range(100000, 999999);
                PlayerPrefs.SetString(key, id);
                PlayerPrefs.Save();
            }
            return id;
        }

        private static void CreateProfileStatTile(
            Transform parent, string name, string title, string iconKey,
            Color accentColor, Vector2 aMin, Vector2 aMax)
        {
            Image tile = UIStyleHelper.CreatePanel(
                parent, name, new Color(0.118f, 0.184f, 0.259f, 0.98f), UIKenneySkin.RoundedRectSprite, // #1E2F42
                aMin, aMax, false);
            tile.type = Image.Type.Sliced;
            tile.pixelsPerUnitMultiplier = 1f;
            Outline ol = tile.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.58f, 0.76f, 0.92f, 0.32f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(tile.gameObject, -3.5f);

            Image chip = UIStyleHelper.CreatePanel(
                tile.transform, "IconChip", accentColor, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.075f, 0.20f), new Vector2(0.325f, 0.80f), false);
            chip.type = Image.Type.Sliced;
            chip.pixelsPerUnitMultiplier = 1f;
            UIStyleHelper.CreatePanel(
                chip.transform, "TopSheen", new Color(1f, 1f, 1f, 0.22f), UIKenneySkin.RoundedRectSprite,
                new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.92f), false);
            Outline chipOut = chip.gameObject.AddComponent<Outline>();
            chipOut.effectColor = new Color(1f, 1f, 1f, 0.40f);
            chipOut.effectDistance = new Vector2(1f, -1f);
            UIKenneyIcons.PlaceIcon(chip.transform, iconKey, Color.white,
                new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f), "Ico");

            UIStyleHelper.CreateLabel(
                tile.transform, "Lbl", title,
                10, 13, new Color(0.76f, 0.86f, 0.96f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.35f, 0.56f), new Vector2(0.94f, 0.86f), UIFontWeight.SemiBold);
            UIStyleHelper.CreateLabel(
                tile.transform, "Val", "-",
                16, 24, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.35f, 0.14f), new Vector2(0.94f, 0.58f), UIFontWeight.Bold);
        }

        private void RefreshProfileStatsGrid(Transform gridTr)
        {
            if (gridTr == null) return;
            int totalRegions = 0;
            int unlockedRegions = 0;
            if (RegionManager.Instance != null && RegionManager.Instance.Regions != null)
            {
                totalRegions = RegionManager.Instance.Regions.Count;
                for (int i = 0; i < totalRegions; i++)
                {
                    if (RegionManager.Instance.Regions[i].isUnlocked)
                        unlockedRegions++;
                }
            }
            int vehicles = FleetManager.Instance != null ? FleetManager.Instance.OwnedVehicles.Count : 0;
            int drivers = FleetManager.Instance != null ? FleetManager.Instance.HiredDrivers.Count : 0;
            int level = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;

            SetTileValue(gridTr, "Stat_Regions", totalRegions > 0 ? $"{unlockedRegions}/{totalRegions}" : $"{unlockedRegions}");
            SetTileValue(gridTr, "Stat_Vehicles", vehicles.ToString());
            SetTileValue(gridTr, "Stat_Drivers", drivers.ToString());
            SetTileValue(gridTr, "Stat_Level", $"Lv.{level}");
        }

        private static void SetTileValue(Transform gridTr, string tileName, string value)
        {
            Transform valTr = gridTr.Find(tileName + "/Val");
            if (valTr == null) return;
            Text txt = valTr.GetComponent<Text>();
            if (txt != null) txt.text = value;
        }

        /// <summary>
        /// Oyun Ayarlari ekranini sayfa ortasinda kompakt, ikonlari kucultulmus modern bir modal olarak duzenler.
        /// </summary>
        private void EnhanceSettingsPanel()
        {
            if (panelSettingsSub == null) return;
            Transform root = panelSettingsSub.transform;
            UIStyleHelper.SetAnchors(root as RectTransform, Vector2.zero, Vector2.one);

            Image scrim = panelSettingsSub.GetComponent<Image>();
            if (scrim == null) scrim = panelSettingsSub.AddComponent<Image>();
            scrim.color = new Color(0.02f, 0.05f, 0.12f, 0.78f);
            scrim.raycastTarget = true;

            if (root.Find("Settings_ModalCard") != null) return;

            // Telefon ekran oranlarina (16:9 / 19.5:9 / 20:9) tam uyumlu ortali modal
            Image card = UIStyleHelper.CreatePanel(
                root, "Settings_ModalCard", UITheme.Current.glassCardBg, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.78f), true);
            card.type = Image.Type.Sliced;
            card.pixelsPerUnitMultiplier = 1f;
            Outline cardOut = card.gameObject.AddComponent<Outline>();
            cardOut.effectColor = UITheme.Current.glassBorder;
            cardOut.effectDistance = new Vector2(1.5f, -1.5f);
            card.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.CardBg, UITheme.Current, true);
            ModernUIKit.AddSoftShadow(card.gameObject, -6f);

            // Header
            Image hdr = UIStyleHelper.CreatePanel(
                card.transform, "Settings_Header", ModernPalette.HeaderNavy, UIKenneySkin.RoundedRectSprite,
                new Vector2(0f, 0.82f), new Vector2(1f, 1f), false);
            hdr.type = Image.Type.Sliced;
            UIKenneyIcons.PlaceIcon(hdr.transform, "gear", Color.white,
                new Vector2(0.045f, 0.24f), new Vector2(0.145f, 0.76f), "GearIco");
            UIStyleHelper.CreateLabel(
                hdr.transform, "Title", "OYUN AYARLARI",
                16, 22, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.88f), UIFontWeight.Bold);

            Image closeBg = UIStyleHelper.CreatePanel(
                hdr.transform, "Btn_CloseSettings", new Color(0.86f, 0.22f, 0.26f, 1f), UIKenneySkin.PillSprite,
                new Vector2(0.86f, 0.18f), new Vector2(0.965f, 0.82f), true);
            closeBg.type = Image.Type.Sliced;
            UIKenneyIcons.PlaceIcon(closeBg.transform, "close", Color.white,
                new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.72f), "X");
            Button closeBtn = closeBg.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeBg;
            closeBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                panelSettingsSub.SetActive(false);
                if (panelProfile != null) panelProfile.SetActive(true);
            });

            // Mevcut cocuklari (Row_SFX, Row_Music, Btn_BackProf, Btn_Rst) kompakt modal icine tasi
            Transform rowSfx = root.Find("Row_SFX");
            Transform rowMusic = root.Find("Row_Music");
            Transform btnBack = root.Find("Btn_BackProf");
            Transform btnRst = root.Find("Btn_Rst");
            Transform oldHdr = root.Find("Header");
            if (oldHdr != null) oldHdr.gameObject.SetActive(false);

            CompactSettingsRow(rowSfx, card.transform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.74f));
            CompactSettingsRow(rowMusic, card.transform, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.52f));

            if (btnBack != null)
            {
                btnBack.SetParent(card.transform, false);
                UIStyleHelper.SetAnchors(btnBack.GetComponent<RectTransform>(), new Vector2(0.06f, 0.08f), new Vector2(0.48f, 0.22f));
                Image bImg = btnBack.GetComponent<Image>();
                if (bImg != null) { bImg.sprite = UIKenneySkin.PillSprite; bImg.type = Image.Type.Sliced; bImg.color = new Color(0.145f, 0.675f, 0.455f, 1f); }
            }
            if (btnRst != null)
            {
                btnRst.gameObject.SetActive(true);
                btnRst.SetParent(card.transform, false);
                UIStyleHelper.SetAnchors(btnRst.GetComponent<RectTransform>(), new Vector2(0.52f, 0.08f), new Vector2(0.94f, 0.22f));
                Image rImg = btnRst.GetComponent<Image>();
                if (rImg != null) { rImg.sprite = UIKenneySkin.PillSprite; rImg.type = Image.Type.Sliced; rImg.color = new Color(0.863f, 0.149f, 0.149f, 1f); }
                Text rTxt = btnRst.GetComponentInChildren<Text>(true);
                if (rTxt != null) { rTxt.text = "KAYDI SIFIRLA"; rTxt.color = Color.white; rTxt.fontStyle = FontStyle.Bold; }
            }
            else
            {
                Button newRst = ModernUIKit.CreateModernButton(
                    card.transform, "Btn_Rst", "KAYDI SIFIRLA",
                    ModernButtonVariant.Danger,
                    new Vector2(0.52f, 0.08f), new Vector2(0.94f, 0.22f),
                    out _, "warning", true, 13, 18);
                Image nrImg = newRst.GetComponent<Image>();
                if (nrImg != null) { nrImg.sprite = UIKenneySkin.PillSprite; nrImg.type = Image.Type.Sliced; }
                newRst.onClick.AddListener(() =>
                {
                    if (_confirmResetModal != null)
                    {
                        _confirmResetModal.SetActive(true);
                        _confirmResetModal.transform.SetAsLastSibling();
                    }
                    else
                    {
                        ExecuteConfirmedReset();
                    }
                });
            }

            // Admin_Test_Box varsa Settings_ModalCard uzerine binmemesi icin altina al
            Transform adminBox = root.Find("Admin_Test_Box");
            if (adminBox != null)
            {
                UIStyleHelper.SetAnchors(adminBox.GetComponent<RectTransform>(), new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.20f));
                Image aImg = adminBox.GetComponent<Image>();
                if (aImg != null)
                {
                    aImg.sprite = UIKenneySkin.RoundedRectSprite;
                    aImg.type = Image.Type.Sliced;
                    aImg.color = UITheme.Current.pillBg;
                }
            }
        }

        private static void CompactSettingsRow(Transform row, Transform cardParent, Vector2 aMin, Vector2 aMax)
        {
            if (row == null) return;
            row.SetParent(cardParent, false);
            UIStyleHelper.SetAnchors(row.GetComponent<RectTransform>(), aMin, aMax);
            Image rowImg = row.GetComponent<Image>();
            if (rowImg != null)
            {
                rowImg.sprite = UIKenneySkin.RoundedRectSprite;
                rowImg.type = Image.Type.Sliced;
                rowImg.color = UITheme.Current.pillBg;
                UIThemedElement rThemed = row.GetComponent<UIThemedElement>();
                if (rThemed == null) rThemed = row.gameObject.AddComponent<UIThemedElement>();
                rThemed.Configure(UIElementThemeRole.PillBg, UITheme.Current, true);
            }
            Outline rOut = row.GetComponent<Outline>();
            if (rOut == null) rOut = row.gameObject.AddComponent<Outline>();
            rOut.effectColor = UITheme.Current.glassBorder;
            rOut.effectDistance = new Vector2(1f, -1f);

            // Satir ici yazilari koyu zeminde net beyaz yap
            Text[] rowTexts = row.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < rowTexts.Length; i++)
                rowTexts[i].color = UITheme.Current.glassTitleText;

            // Ikonlari kucult ve kompakt hizala
            Image[] imgs = row.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                if (imgs[i].transform == row) continue;
                string n = imgs[i].gameObject.name.ToLowerInvariant();
                if (n.Contains("icon") || n.Contains("ico"))
                {
                    RectTransform irt = imgs[i].rectTransform;
                    irt.sizeDelta = new Vector2(30f, 30f);
                }
            }
        }

        private void EnhanceWarehousesPanel()
        {
            if (panelWarehouses == null) return;
            Transform root = panelWarehouses.transform;
            ModernModalTheme.ApplyUniformShell(
                root, "DEPOLAR", "Kapasite & Lojistik", "company", closeIconSprite,
                () => { AudioManager.Instance?.PlayClick(); SwitchTab(GameTab.Home); });

            ApplyCommonGlassChrome(root, "Warehouses_Summary_Pills", "Toplam Depo", "company", "Kargo Kapasitesi", "fast");
            RefreshCommonSummaryPills(GameTab.Warehouses);

            Transform headerTr = root.Find("Header");
            if (headerTr != null) headerTr.gameObject.SetActive(false);

            // Tek sutunlu, asagi kaydirilabilir dikey liste (ozet kapsullerin hemen altinda)
            RectTransform scrollContent = UIStyleHelper.CreateScrollView(
                root, "Warehouse_ScrollView",
                new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.806f),
                UITheme.Current.glassCardBg);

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
                    if (CityPrestigeManager.Instance == null) return;
                    if (CityPrestigeManager.Instance.TryUnlockOrSwitchCity(capturedIdx))
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                        return;
                    }

                    if (capturedIdx < CityPrestigeManager.Instance.Cities.Count)
                    {
                        CityHubData city = CityPrestigeManager.Instance.Cities[capturedIdx];
                        if (!city.isUnlocked)
                        {
                            ActionFeedbackManager.ShowBlockedFeedback(
                                ActionRequirementChecker.CheckGenericMoneyOrLevel(
                                    city.cityName, false, city.requiredLevel, city.unlockCost));
                        }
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

        public void OpenCarWashWorkersTab()
        {
            SwitchTab(GameTab.CarWash);
            _carWashPanelUI?.OpenWorkersTab();
        }

        public void OpenWarehouseUpgradeScreen()
        {
            if (_warehouseUpgradeModal == null)
            {
                _warehouseUpgradeModal = UIStyleHelper.GetOrAddComponent<WarehouseUpgradeModalUI>(gameObject);
                _warehouseUpgradeModal.Initialize(transform, _sharedCardSprite, closeIconSprite);
            }
            _warehouseUpgradeModal.Open();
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
                        if (index == 4)
                        {
                            if (_isDashboardExpanded)
                            {
                                _isDashboardExpanded = false;
                                UpdateDashboardVisibility();
                            }
                            if (MapManager.Instance != null)
                                MapManager.Instance.OpenMap(0);
                            else
                                ProgressionUIController.Instance?.OpenHub(0);
                            return;
                        }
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
                    if (EconomyManager.Instance != null && EconomyManager.Instance.TryClaimDailyGift(out ClaimedRewardInfo reward))
                    {
                        AudioManager.Instance?.PlayCoin();
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                        ShowRewardCelebration(reward);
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
                        if (OperationsManager.Instance.TryClaimQuestReward(out ClaimedRewardInfo reward))
                        {
                            AudioManager.Instance?.PlayCoin();
                            SaveManager.Instance?.SaveGame();
                            RefreshAllUI();
                            ShowRewardCelebration(reward);
                        }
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
                    ActionCheckResult check = ActionRequirementChecker.CheckUpgradeGallery();
                    if (!check.Allowed)
                    {
                        ActionFeedbackManager.ShowBlockedFeedback(check);
                        return;
                    }
                    if (FleetManager.Instance != null && FleetManager.Instance.TryUpgradeGallery())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                    }
                });

            if (btnUpgradeFleet != null)
                btnUpgradeFleet.onClick.AddListener(() =>
                {
                    ActionCheckResult check = ActionRequirementChecker.CheckUpgradeFleet();
                    if (!check.Allowed)
                    {
                        ActionFeedbackManager.ShowBlockedFeedback(check);
                        return;
                    }
                    if (FleetManager.Instance != null && FleetManager.Instance.TryUpgradeFleet())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                    }
                });

            if (btnUpgradeSpeed != null)
                btnUpgradeSpeed.onClick.AddListener(() =>
                {
                    if (FleetManager.Instance == null) return;
                    if (FleetManager.Instance.TryUpgradeSpeed())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                        return;
                    }
                    ActionFeedbackManager.ShowBlockedFeedback(
                        ActionRequirementChecker.CheckGenericMoneyOrLevel(
                            "Araç Hız Yükseltme", FleetManager.Instance.IsSpeedMaxLevel, 0, FleetManager.Instance.GetSpeedUpgradeCost()));
                });

            if (btnUpgradeIncome != null)
                btnUpgradeIncome.onClick.AddListener(() =>
                {
                    if (EconomyManager.Instance == null) return;
                    if (EconomyManager.Instance.TryUpgradeIncome())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                        return;
                    }
                    ActionFeedbackManager.ShowBlockedFeedback(
                        ActionRequirementChecker.CheckGenericMoneyOrLevel(
                            "Teslimat Gelir Yükseltme", EconomyManager.Instance.IsIncomeMaxLevel, 0, EconomyManager.Instance.GetIncomeUpgradeCost()));
                });

            if (btnUpgradeWarehouse != null)
                btnUpgradeWarehouse.onClick.AddListener(() =>
                {
                    var wh = WarehouseManager.Instance;
                    var eco = EconomyManager.Instance;
                    if (wh == null || wh.IsMaxLevel) return;
                    double cost = wh.GetUpgradeCost();
                    if (eco == null || !eco.CanAfford(cost))
                    {
                        ShowToast($"Depo yükseltme için ₺{cost:N0} gerekli.", isWarning: true);
                        return;
                    }
                    if (wh.TryUpgradeWarehouse())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                        ShowToast($"Depo Sv.{wh.WarehouseLevel} oldu! Kapasite: {wh.MaxCourierCapacity} Araç, {wh.MaxDriverCapacity} Şoför", isWarning: false);
                        SwitchTab(GameTab.Home);
                        MapManager.FocusAndAnimateBusinessInWorld("biz_depot");
                    }
                });

            if (RegionManager.Instance != null)
            {
                var regList = RegionManager.Instance.Regions;
                for (int i = 0; i < regionUnlockButtons.Count && i < regList.Count; i++)
                {
                    DeliveryRegionData capturedRegion = regList[i];
                    regionUnlockButtons[i].onClick.AddListener(() =>
                    {
                        if (RegionManager.Instance == null) return;
                        if (RegionManager.Instance.TryUnlockRegion(capturedRegion.regionId))
                        {
                            AudioManager.Instance?.PlayUpgrade();
                            SaveManager.Instance?.SaveGame();
                            return;
                        }
                        if (!capturedRegion.isUnlocked)
                        {
                            ActionFeedbackManager.ShowBlockedFeedback(
                                ActionRequirementChecker.CheckGenericMoneyOrLevel(
                                    capturedRegion.regionName, false, 0, capturedRegion.unlockCost, capturedRegion.requiredWarehouseLevel));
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
                        UISmoothAnimator.Open(_confirmResetModal, 0.16f);
                    }
                });

            if (btnCollectOffline != null && offlinePopupOverlay != null)
                btnCollectOffline.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayCoin();
                    OfflineManager.Instance?.AcknowledgeOfflinePopup();
                    UISmoothAnimator.Close(offlinePopupOverlay, 0.13f);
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
            {
                OfflineManager.Instance.OnOfflineReportCalculated += HandleDetailedOfflineReport;
                OfflineManager.Instance.OnOfflineEarningsCalculated += ShowOfflinePopup;
            }
            if (CompanySimulationManager.Instance != null)
                CompanySimulationManager.Instance.OnSimulationChanged += HandleStateChanged;
            if (CommercialSystemsManager.Instance != null)
                CommercialSystemsManager.Instance.OnCommercialStateChanged += HandleStateChanged;
            if (RetentionAndEventsManager.Instance != null)
                RetentionAndEventsManager.Instance.OnRetentionStateChanged += HandleStateChanged;
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged += HandleStateChanged;
            if (RepairShopManager.Instance != null)
                RepairShopManager.Instance.OnRepairShopStateChanged += HandleStateChanged;
            if (PlayerLevelSystem.Instance != null)
            {
                PlayerLevelSystem.Instance.OnXpChanged += HandleProgressionXpChanged;
                PlayerLevelSystem.Instance.OnLevelUp += HandleProgressionLevelUp;
            }
            if (UnlockManager.Instance != null)
                UnlockManager.Instance.OnUnlocksChanged += HandleStateChanged;
            if (BusinessManager.Instance != null)
                BusinessManager.Instance.OnBusinessesChanged += HandleStateChanged;
            if (RegionQuestManager.Instance != null)
                RegionQuestManager.Instance.OnRegionQuestsChanged += HandleStateChanged;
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
            {
                OfflineManager.Instance.OnOfflineReportCalculated -= HandleDetailedOfflineReport;
                OfflineManager.Instance.OnOfflineEarningsCalculated -= ShowOfflinePopup;
            }
            if (CompanySimulationManager.Instance != null)
                CompanySimulationManager.Instance.OnSimulationChanged -= HandleStateChanged;
            if (CommercialSystemsManager.Instance != null)
                CommercialSystemsManager.Instance.OnCommercialStateChanged -= HandleStateChanged;
            if (RetentionAndEventsManager.Instance != null)
                RetentionAndEventsManager.Instance.OnRetentionStateChanged -= HandleStateChanged;
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged -= HandleStateChanged;
            if (RepairShopManager.Instance != null)
                RepairShopManager.Instance.OnRepairShopStateChanged -= HandleStateChanged;
            if (PlayerLevelSystem.Instance != null)
            {
                PlayerLevelSystem.Instance.OnXpChanged -= HandleProgressionXpChanged;
                PlayerLevelSystem.Instance.OnLevelUp -= HandleProgressionLevelUp;
            }
            if (UnlockManager.Instance != null)
                UnlockManager.Instance.OnUnlocksChanged -= HandleStateChanged;
            if (BusinessManager.Instance != null)
                BusinessManager.Instance.OnBusinessesChanged -= HandleStateChanged;
            if (RegionQuestManager.Instance != null)
                RegionQuestManager.Instance.OnRegionQuestsChanged -= HandleStateChanged;
        }

        private void HandleProgressionXpChanged(int _, int __, int ___) => RefreshAllUI();
        private void HandleProgressionLevelUp(LevelUpEventArgs _) { AudioManager.Instance?.PlayLevelUp(); RefreshAllUI(); }

        private void HandleMoneyChanged(double _) => RefreshAllUI();
        private void HandleStateChanged() => RefreshAllUI();
        private void HandleWarehouseUpgraded(int _) => RefreshAllUI();
        private void HandleVipCrateCollected(Vector3 _, double __) => RefreshAllUI();
        private void HandleOrderCompleted(DeliveryOrder _) { RefreshAllUI(); }

        private void ExecuteConfirmedReset()
        {
            AudioManager.Instance?.PlayClick();
            if (_confirmResetModal != null) _confirmResetModal.SetActive(false);
            SaveManager.Instance?.ResetSaveData();
            World.BuildingConstructionManager.Instance?.ResetAllConstructions();
            World.FuelStationManager.Instance?.ResetStation();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void HandleDetailedOfflineReport(OfflineReportData report)
        {
            if (report != null && _companyHubModal != null)
            {
                _companyHubModal.ShowOfflineReportModal(report);
                RefreshAllUI();
            }
        }

        private void ShowOfflinePopup(TimeSpan elapsed, double reward)
        {
            if (_companyHubModal != null && OfflineManager.Instance != null && OfflineManager.Instance.PendingOfflineReport != null)
                return;
            if (offlinePopupOverlay == null) return;
            if (txtOfflineDetail != null)
            {
                string timeLabel = elapsed.TotalHours >= 1.0
                    ? $"{(int)elapsed.TotalHours} sa {elapsed.Minutes} dk"
                    : $"{Mathf.Max(1, elapsed.Minutes)} dk {elapsed.Seconds} sn";
                txtOfflineDetail.text = $"Yokken ({timeLabel}) kuryelerin çalıştı!\nKazanılan: +₺{reward:N0}";
            }
            offlinePopupOverlay.transform.SetAsLastSibling();
            UISmoothAnimator.Open(offlinePopupOverlay, 0.18f);
            RefreshAllUI();
        }

        private void UpdateDashboardVisibility()
        {
            // Ekranin sol altindaki kucuk acilir menu kaldirildi
            _isDashboardExpanded = false;
            if (_dashboardOutsideCloser != null) _dashboardOutsideCloser.SetActive(false);
            if (homeDashboardContainer != null) homeDashboardContainer.SetActive(false);
            if (btnToggleDashboard != null) btnToggleDashboard.gameObject.SetActive(false);
            bool showHomeQuickButtons = (_activeTab == GameTab.Home);

            if (_btnOpenCompanyHub != null)
                _btnOpenCompanyHub.gameObject.SetActive(showHomeQuickButtons);

            if (_btnOpenQuests != null)
                _btnOpenQuests.gameObject.SetActive(showHomeQuickButtons);

            _unlockFeedbackUI?.SetHomeVisible(showHomeQuickButtons);
        }

        public void OpenRepairShop()
        {
            AudioManager.Instance?.PlayClick();
            if (_isDashboardExpanded)
            {
                _isDashboardExpanded = false;
                UpdateDashboardVisibility();
            }
            _repairShopPanel?.OpenRepairShop();
        }

        public void SwitchTab(GameTab tab)
        {
            AudioManager.Instance?.PlayTabSwitch();
            if (tab == GameTab.Warehouses && UnlockService.Instance != null && !UnlockService.Instance.IsUnlocked("feat_first_depot"))
            {
                _unlockFeedbackUI?.ShowLockedDetail("feat_first_depot");
                return;
            }
            _activeTab = tab;
            bool isHome = (tab == GameTab.Home);

            // Mini rehber ilerlemesi
            if (_onboardingBanner != null && _onboardingBanner.activeSelf)
            {
                if (_onboardingStep == 0 && tab == GameTab.Vehicles) AdvanceOnboarding();
                else if (_onboardingStep == 1 && tab == GameTab.Drivers) AdvanceOnboarding();
                else if (_onboardingStep == 2 && tab == GameTab.CarWash) AdvanceOnboarding();
            }

            if (!isHome) _isDashboardExpanded = false;
            UpdateDashboardVisibility();

            if (_modalOutsideCloser != null)
            {
                if (!isHome && modalBackdrop != null)
                {
                    PlaceDirectlyBehind(_modalOutsideCloser.transform, modalBackdrop.transform);
                }
                _modalOutsideCloser.SetActive(!isHome);
            }

            if (modalBackdrop != null)
            {
                RectTransform mbRt = modalBackdrop.GetComponent<RectTransform>();
                if (mbRt != null)
                {
                    if (!_capturedModalBase)
                    {
                        _modalBaseAnchorMin = mbRt.anchorMin;
                        _modalBaseAnchorMax = mbRt.anchorMax;
                        _capturedModalBase = true;
                    }
                    // Tum alt menu ekranlari ust menunun onune gecerek tam boy/tam genislik acilir (baskilanmaz!)
                    mbRt.anchorMin = new Vector2(0f, 0.088f);
                    mbRt.anchorMax = new Vector2(1f, 1f);
                    mbRt.offsetMin = Vector2.zero;
                    mbRt.offsetMax = Vector2.zero;
                    modalBackdrop.transform.SetAsLastSibling();
                    Transform bNav = transform.Find("Bottom_Nav");
                    if (bNav != null) bNav.SetAsLastSibling();
                    Image mbImg = modalBackdrop.GetComponent<Image>();
                    if (mbImg != null) mbImg.color = ModernModalTheme.SurfaceBg;
                }

                if (!isHome)
                {
                    if (!_wasModalOpen || !modalBackdrop.activeSelf)
                        UISmoothAnimator.Open(modalBackdrop, 0.18f);
                }
                else
                {
                    if (_wasModalOpen && modalBackdrop.activeSelf)
                        UISmoothAnimator.Close(modalBackdrop, 0.12f);
                    else if (modalBackdrop.activeSelf)
                        modalBackdrop.SetActive(false);
                }
            }
            _wasModalOpen = !isHome;

            if (panelVehicles != null)
            {
                panelVehicles.SetActive(tab == GameTab.Vehicles);
                if (tab == GameTab.Vehicles) RefreshCommonSummaryPills(GameTab.Vehicles);
            }
            if (panelDrivers != null)
            {
                panelDrivers.SetActive(tab == GameTab.Drivers);
                if (tab == GameTab.Drivers) RefreshCommonSummaryPills(GameTab.Drivers);
            }
            if (panelWarehouses != null)
            {
                panelWarehouses.SetActive(tab == GameTab.Warehouses);
                if (tab == GameTab.Warehouses) RefreshCommonSummaryPills(GameTab.Warehouses);
            }
            if (panelCarWash != null) panelCarWash.SetActive(tab == GameTab.CarWash);
            if (panelProfile != null)
            {
                panelProfile.SetActive(tab == GameTab.Profile);
                if (tab == GameTab.Profile)
                    RefreshProfileStatsGrid(panelProfile.transform.Find("Profile_StatsCard"));
            }
            if (panelSettingsSub != null) panelSettingsSub.SetActive(false);

            if (btnCloseModal != null)
            {
                bool hasUniformHeader = tab == GameTab.Vehicles || tab == GameTab.Warehouses || tab == GameTab.Drivers || tab == GameTab.CarWash || tab == GameTab.Profile;
                btnCloseModal.gameObject.SetActive(!isHome && !hasUniformHeader);
            }

            // Sekme ici icerik degisiminde hafif yumusak acilis
            GameObject activeSubPanel = tab == GameTab.Vehicles ? panelVehicles :
                                        tab == GameTab.Drivers ? panelDrivers :
                                        tab == GameTab.Warehouses ? panelWarehouses :
                                        tab == GameTab.CarWash ? panelCarWash :
                                        tab == GameTab.Profile ? panelProfile : null;
            if (!isHome && activeSubPanel != null)
                UISmoothAnimator.Open(activeSubPanel, 0.14f);

            Color activeWhite = new Color(1.000f, 1.000f, 0.941f, 1f); // #FFFFF0
            bool mapOpen = MapManager.Instance != null && MapManager.Instance.IsMapOpen;
            for (int i = 0; i < navButtonBackgrounds.Count; i++)
            {
                bool active = mapOpen ? (i == 4) : (i == (int)tab);
                ApplyNavTabHighlight(i, active, activeWhite);
            }

            RefreshAllUI();
        }

        public void SetMapNavActive(bool active)
        {
            Color activeWhite = new Color(1.000f, 1.000f, 0.941f, 1f);
            for (int i = 0; i < navButtonBackgrounds.Count; i++)
            {
                bool isActive = active ? (i == 4) : (i == (int)_activeTab);
                ApplyNavTabHighlight(i, isActive, activeWhite);
            }
        }

        private void ApplyNavTabHighlight(int index, bool active, Color activeWhite)
        {
            if (index < navButtonBackgrounds.Count && navButtonBackgrounds[index] != null)
            {
                Image tabBg = navButtonBackgrounds[index];
                tabBg.color = active ? ColNavActive : ColNavInactiveBg;
                Transform hlTr = tabBg.transform.Find("NavActiveHighlight");
                if (hlTr == null && active)
                {
                    Image hl = UIStyleHelper.CreatePanel(
                        tabBg.transform, "NavActiveHighlight", new Color(0.376f, 0.757f, 0.898f, 1f), null,
                        new Vector2(0.14f, 0.92f), new Vector2(0.86f, 1.0f), false);
                    hl.raycastTarget = false;
                    hlTr = hl.transform;
                }
                if (hlTr != null) hlTr.gameObject.SetActive(active);
            }

            if (index < navButtons.Count && navButtons[index] != null)
            {
                navButtons[index].transform.localScale = active ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
            }

            if (index < navButtonIcons.Count && navButtonIcons[index] != null)
                navButtonIcons[index].color = active ? activeWhite : ColNavInactiveContent;
            if (index < navButtonLabels.Count && navButtonLabels[index] != null)
                navButtonLabels[index].color = active ? activeWhite : ColNavInactiveContent;
        }

    }
}
