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
        private Button _btnOpenRepairShop;
        private Text _txtOpenRepairShop;

        // Ust Bar Itibar & Musteri Memnuniyeti Gostergeleri
        private GameObject _topCompanyKpiBar;
        private Text _txtTopReputation;
        private Text _txtTopSatisfaction;
        private Image _imgTopReputationBadge;
        private Image _imgTopSatisfactionBadge;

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
        private Button _btnOpenProgressionMap;
        private Text _txtOpenProgressionMap;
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
        private bool _wasDashboardOpen;
        private const string PREF_ONBOARDING_DONE = "CE_OnboardingDone_V1";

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
                scrim.transform, "RewardCard", UIPalette.SurfaceCream, _sharedCardSprite,
                new Vector2(0.09f, 0.29f), new Vector2(0.91f, 0.71f), true);
            _rewardModalCardRt = card.GetComponent<RectTransform>();

            // Ust renkli kutlama seridi
            _rewardHeaderRibbon = UIStyleHelper.CreatePanel(
                card.transform, "HeaderRibbon", UIPalette.Secondary, _sharedCardSprite,
                new Vector2(0.04f, 0.79f), new Vector2(0.96f, 0.95f), false);

            _rewardTitleText = UIStyleHelper.CreateLabel(
                _rewardHeaderRibbon.transform, "Title", "GÜNLÜK ÖDÜL KAZANDIN!", 20, 28,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));

            // Ortadaki kompakt odul rozeti
            Sprite badgeSpr = UIKenneySkin.ButtonSquare != null ? UIKenneySkin.ButtonSquare : _sharedCardSprite;
            _rewardBadgeCircle = UIStyleHelper.CreatePanel(
                card.transform, "RewardBadge", UIPalette.Primary, badgeSpr,
                new Vector2(0.43f, 0.56f), new Vector2(0.57f, 0.71f), false);

            _rewardBadgeIconText = UIStyleHelper.CreateLabel(
                _rewardBadgeCircle.transform, "BadgeSymbol", "₺", 20, 28,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f));

            // Sayarak buyuyen ana odul degeri
            _rewardMainValueText = UIStyleHelper.CreateLabel(
                card.transform, "RewardValue", "+₺0", 30, 42,
                UIPalette.TextDark, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.52f));

            // Alt aciklama (ek bonuslar)
            _rewardDetailText = UIStyleHelper.CreateLabel(
                card.transform, "RewardDetail", "Sürpriz Ödül!", 16, 22,
                UIPalette.TextBody, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.21f), new Vector2(0.94f, 0.32f));

            // Kapatma / onay butonu
            Button btnClaim = UIStyleHelper.CreateButton(
                card.transform, "Btn_Reward_Ok", "HARİKA!",
                UIPalette.Success, _sharedCardSprite,
                new Vector2(0.16f, 0.05f), new Vector2(0.84f, 0.19f), out _, 20, 28);
            btnClaim.onClick.AddListener(CloseRewardCelebration);

            _rewardModalRoot = scrim.gameObject;
            _rewardModalRoot.SetActive(false);
        }

        public void ShowRewardCelebration(ClaimedRewardInfo reward)
        {
            if (_rewardModalRoot == null) BuildRewardCelebrationModal();
            if (_rewardModalRoot == null) return;

            Color accent;
            string symbol;
            switch (reward.Kind)
            {
                case RandomRewardKind.Gems:
                    accent = UIPalette.Gem;
                    symbol = "◆";
                    break;
                case RandomRewardKind.Xp:
                    accent = UIPalette.Primary;
                    symbol = "XP";
                    break;
                case RandomRewardKind.ComboCashAndGems:
                    accent = UIPalette.Secondary;
                    symbol = "★";
                    break;
                default:
                    accent = UIPalette.Success;
                    symbol = "₺";
                    break;
            }

            if (_rewardHeaderRibbon != null) _rewardHeaderRibbon.color = accent;
            if (_rewardBadgeCircle != null) _rewardBadgeCircle.color = accent;
            if (_rewardBadgeIconText != null) _rewardBadgeIconText.text = symbol;
            if (_rewardTitleText != null) _rewardTitleText.text = string.IsNullOrEmpty(reward.SourceTitle) ? "SÜRPRİZ ÖDÜL!" : reward.SourceTitle;
            if (_rewardDetailText != null) _rewardDetailText.text = reward.DetailLabel ?? "";
            if (_rewardMainValueText != null)
            {
                _rewardMainValueText.color = accent;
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

            Image card = UIStyleHelper.CreatePanel(
                transform, "Toast_Notification_Banner", UIPalette.Danger, _sharedCardSprite,
                new Vector2(0.10f, 0.785f), new Vector2(0.90f, 0.855f), false);

            Canvas c = card.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 75;

            _toastCanvasGroup = card.gameObject.AddComponent<CanvasGroup>();
            _toastCanvasGroup.blocksRaycasts = false;
            _toastCanvasGroup.interactable = false;

            _toastBannerBg = card;
            _toastBannerText = UIStyleHelper.CreateLabel(
                card.transform, "ToastText", "", UITypography.CardTitleMin, UITypography.CardTitleMax,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));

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
                _toastBannerText.text = message;

            _toastBannerRoot.transform.SetAsLastSibling();
            _toastBannerRoot.SetActive(true);

            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(ToastRoutine(Mathf.Max(0.8f, durationSeconds)));
        }

        private IEnumerator ToastRoutine(float holdSeconds)
        {
            RectTransform rt = _toastBannerRoot.GetComponent<RectTransform>();
            float t = 0f;
            const float inDur = 0.16f;
            while (t < inDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / inDur);
                float ease = 1f - Mathf.Pow(1f - k, 3f);
                if (_toastCanvasGroup != null) _toastCanvasGroup.alpha = ease;
                if (rt != null) rt.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, ease);
                yield return null;
            }
            if (_toastCanvasGroup != null) _toastCanvasGroup.alpha = 1f;
            if (rt != null) rt.localScale = Vector3.one;

            yield return new WaitForSecondsRealtime(holdSeconds);

            t = 0f;
            const float outDur = 0.22f;
            while (t < outDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / outDur);
                if (_toastCanvasGroup != null) _toastCanvasGroup.alpha = 1f - k;
                if (rt != null) rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.94f, k);
                yield return null;
            }

            if (_toastBannerRoot != null) _toastBannerRoot.SetActive(false);
            _toastCoroutine = null;
        }

        private void BuildProgressionMapButton()
        {
            if (_btnOpenProgressionMap != null) return;

            _btnOpenProgressionMap = UIStyleHelper.CreateButton(
                transform, "Btn_Progression_Map", "HARİTA",
                UIPalette.Primary, _sharedCardSprite,
                new Vector2(0.720f, 0.120f), new Vector2(0.975f, 0.174f),
                out _txtOpenProgressionMap, 15, 21);
            UIKenneyIcons.AttachLeftIconToButton(_btnOpenProgressionMap, _txtOpenProgressionMap, "map", Color.white, 0.25f, 0.18f);

            _btnOpenProgressionMap.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_isDashboardExpanded)
                {
                    _isDashboardExpanded = false;
                    UpdateDashboardVisibility();
                }
                if (MapManager.Instance != null)
                {
                    MapManager.Instance.OpenMap(0);
                }
                else
                {
                    ProgressionUIController.Instance?.OpenHub(0);
                }
            });

            if (_btnOpenCompanyHub == null)
            {
                _btnOpenCompanyHub = UIStyleHelper.CreateButton(
                    transform, "Btn_Company_Hub", "ŞİRKET",
                    UIPalette.Secondary, _sharedCardSprite,
                    new Vector2(0.720f, 0.182f), new Vector2(0.975f, 0.236f),
                    out _txtOpenCompanyHub, 15, 21);
                UIKenneyIcons.AttachLeftIconToButton(_btnOpenCompanyHub, _txtOpenCompanyHub, "company", Color.white, 0.25f, 0.18f);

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
                _btnOpenQuests = UIStyleHelper.CreateButton(
                    transform, "Btn_Quests_Screen", "GÖREVLER",
                    UIPalette.Info, _sharedCardSprite,
                    new Vector2(0.720f, 0.244f), new Vector2(0.975f, 0.298f),
                    out _txtOpenQuests, 15, 21);
                UIKenneyIcons.AttachLeftIconToButton(_btnOpenQuests, _txtOpenQuests, "quests", Color.white, 0.25f, 0.18f);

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

            if (_btnOpenRepairShop == null)
            {
                _btnOpenRepairShop = UIStyleHelper.CreateButton(
                    transform, "Btn_Repair_Shop", "ATÖLYE",
                    UIPalette.SecondaryDark, _sharedCardSprite,
                    new Vector2(0.720f, 0.306f), new Vector2(0.975f, 0.360f),
                    out _txtOpenRepairShop, 15, 21);
                UIKenneyIcons.AttachLeftIconToButton(_btnOpenRepairShop, _txtOpenRepairShop, "repair", Color.white, 0.25f, 0.18f);

                _btnOpenRepairShop.onClick.AddListener(OpenRepairShop);
            }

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
                if (navButtons != null && navButtons.Count > 4 && navButtons[4] != null)
                    _unlockFeedbackUI.RegisterTarget("feat_car_wash", navButtons[4].GetComponent<RectTransform>());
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
            TopBarModernizer.ApplyModernStyle(transform);
            if (_topCompanyKpiBar != null) return;

            GameObject barGo = new GameObject("Top_Company_KPI_Bar");
            barGo.transform.SetParent(transform, false);
            RectTransform barRt = barGo.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.02f, 0.854f);
            barRt.anchorMax = new Vector2(0.98f, 0.899f);
            barRt.offsetMin = Vector2.zero;
            barRt.offsetMax = Vector2.zero;

            Sprite pillSpr = UIKenneySkin.CardOutline != null ? UIKenneySkin.CardOutline : _sharedCardSprite;
            Sprite badgeSpr = UIKenneySkin.ButtonSquare != null ? UIKenneySkin.ButtonSquare : _sharedCardSprite;
            Color crispPillBg = new Color(0.992f, 0.995f, 1.000f, 0.96f);

            // Sol Kapsul: Sirket Itibari
            Image repPill = UIStyleHelper.CreatePanel(
                barGo.transform, "Pill_Reputation", crispPillBg, pillSpr,
                new Vector2(0f, 0f), new Vector2(0.490f, 1f), true);
            ModernUIKit.AddSoftShadow(repPill.gameObject, -2.5f);
            _imgTopReputationBadge = UIStyleHelper.CreatePanel(
                repPill.transform, "Badge", ModernPalette.AmberGold, badgeSpr,
                new Vector2(0.03f, 0.14f), new Vector2(0.17f, 0.86f), false);
            UIKenneyIcons.PlaceIcon(
                _imgTopReputationBadge.transform, "star", Color.white,
                new Vector2(0.16f, 0.16f), new Vector2(0.84f, 0.84f), "RepIcon");
            _txtTopReputation = UIStyleHelper.CreateLabel(
                repPill.transform, "Txt", "İtibar  %60",
                16, 21, ModernPalette.TextInk, TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.SemiBold);

            Button repBtn = repPill.gameObject.AddComponent<Button>();
            repBtn.targetGraphic = repPill;
            repPill.gameObject.AddComponent<UIButtonFeedback>();
            repBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                _companyHubModal?.OpenHub(2);
            });

            // Sag Kapsul: Musteri Memnuniyeti
            Image satPill = UIStyleHelper.CreatePanel(
                barGo.transform, "Pill_Satisfaction", crispPillBg, pillSpr,
                new Vector2(0.510f, 0f), new Vector2(1f, 1f), true);
            ModernUIKit.AddSoftShadow(satPill.gameObject, -2.5f);
            _imgTopSatisfactionBadge = UIStyleHelper.CreatePanel(
                satPill.transform, "Badge", ModernPalette.RepairGreen, badgeSpr,
                new Vector2(0.03f, 0.14f), new Vector2(0.17f, 0.86f), false);
            UIKenneyIcons.PlaceIcon(
                _imgTopSatisfactionBadge.transform, "medal2", Color.white,
                new Vector2(0.16f, 0.16f), new Vector2(0.84f, 0.84f), "SatIcon");
            _txtTopSatisfaction = UIStyleHelper.CreateLabel(
                satPill.transform, "Txt", "Memnuniyet  %68",
                16, 21, ModernPalette.TextInk, TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.SemiBold);

            Button satBtn = satPill.gameObject.AddComponent<Button>();
            satBtn.targetGraphic = satPill;
            satPill.gameObject.AddComponent<UIButtonFeedback>();
            satBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                _companyHubModal?.OpenHub(0);
            });

            _topCompanyKpiBar = barGo;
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
                    OpenWarehouseUpgradeScreen();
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
        private void HandleProgressionLevelUp(LevelUpEventArgs _) => RefreshAllUI();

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
            bool showDash = (_activeTab == GameTab.Home) && _isDashboardExpanded;

            if (_dashboardOutsideCloser != null)
            {
                if (showDash && homeDashboardContainer != null)
                {
                    PlaceDirectlyBehind(_dashboardOutsideCloser.transform, homeDashboardContainer.transform);
                }
                _dashboardOutsideCloser.SetActive(showDash);
            }

            if (homeDashboardContainer != null)
            {
                if (showDash && !_wasDashboardOpen) UISmoothAnimator.Open(homeDashboardContainer, 0.18f);
                else if (!showDash && _wasDashboardOpen) UISmoothAnimator.Close(homeDashboardContainer, 0.12f);
                else if (!showDash && homeDashboardContainer.activeSelf) homeDashboardContainer.SetActive(false);
            }
            _wasDashboardOpen = showDash;

            bool showHomeQuickButtons = (_activeTab == GameTab.Home) && !_isDashboardExpanded;

            if (btnToggleDashboard != null)
                btnToggleDashboard.gameObject.SetActive(_activeTab == GameTab.Home);

            if (_btnOpenProgressionMap != null)
                _btnOpenProgressionMap.gameObject.SetActive(showHomeQuickButtons);

            if (_btnOpenCompanyHub != null)
                _btnOpenCompanyHub.gameObject.SetActive(showHomeQuickButtons);

            if (_btnOpenQuests != null)
                _btnOpenQuests.gameObject.SetActive(showHomeQuickButtons);

            if (_btnOpenRepairShop != null)
                _btnOpenRepairShop.gameObject.SetActive(showHomeQuickButtons);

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

            if (panelVehicles != null) panelVehicles.SetActive(tab == GameTab.Vehicles);
            if (panelDrivers != null) panelDrivers.SetActive(tab == GameTab.Drivers);
            if (panelWarehouses != null) panelWarehouses.SetActive(tab == GameTab.Warehouses);
            if (panelCarWash != null) panelCarWash.SetActive(tab == GameTab.CarWash);
            if (panelProfile != null) panelProfile.SetActive(tab == GameTab.Profile);
            if (panelSettingsSub != null) panelSettingsSub.SetActive(false);

            // Sekme ici icerik degisiminde hafif yumusak acilis
            GameObject activeSubPanel = tab == GameTab.Vehicles ? panelVehicles :
                                        tab == GameTab.Drivers ? panelDrivers :
                                        tab == GameTab.Warehouses ? panelWarehouses :
                                        tab == GameTab.CarWash ? panelCarWash :
                                        tab == GameTab.Profile ? panelProfile : null;
            if (!isHome && activeSubPanel != null)
                UISmoothAnimator.Open(activeSubPanel, 0.14f);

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
            var lvlSys = PlayerLevelSystem.Instance;
            int companyLevel = lvlSys != null ? lvlSys.CurrentLevel : fleet.GetCompanyLevel();
            int xpInLevel = lvlSys != null ? lvlSys.CurrentXp : (deliveries % 12) * 100;
            int xpToNext = lvlSys != null ? lvlSys.XpToNextLevel : 1200;
            float xpProgress = lvlSys != null ? lvlSys.NormalizedXpProgress : fleet.GetCompanyLevelProgress();

            double estHourly = OfflineManager.Instance != null
                ? OfflineManager.Instance.CalculateEarningsForDuration(3600)
                : Math.Round(fleet.ActiveCourierCount * 3600.0 * eco.GetGlobalIncomeMultiplier());

            // 1. Ust HUD
            if (txtCompanyLevel != null) txtCompanyLevel.text = $"SV.{companyLevel}";
            if (txtXpProgress != null) txtXpProgress.text = $"{xpInLevel}/{xpToNext}";
            if (sliderCompanyXp != null) sliderCompanyXp.value = xpProgress;
            if (txtMoney != null) txtMoney.text = $"₺{eco.CurrentMoney:N0}";
            if (txtGems != null) txtGems.text = $"{eco.CurrentGems}";
            if (btnDailyGift != null) btnDailyGift.gameObject.SetActive(eco.IsDailyGiftAvailable);
            if (dailyGiftBadge != null) dailyGiftBadge.SetActive(eco.IsDailyGiftAvailable);

            var simMgr = CompanySimulationManager.Instance;
            if (simMgr != null)
            {
                float repScore = simMgr.GetCompanyOverallReputation();
                float satScore = simMgr.CustomerSatisfaction;
                if (_txtTopReputation != null) _txtTopReputation.text = $"İtibar  %{repScore:0}";
                if (_imgTopReputationBadge != null)
                {
                    _imgTopReputationBadge.color = repScore >= 70f
                        ? new Color(0.95f, 0.62f, 0.12f, 1f)
                        : (repScore >= 45f ? UIPalette.Secondary : UIPalette.Danger);
                }

                if (_txtTopSatisfaction != null) _txtTopSatisfaction.text = $"Memnuniyet  %{satScore:0}";
                if (_imgTopSatisfactionBadge != null)
                {
                    _imgTopSatisfactionBadge.color = satScore >= 75f
                        ? UIPalette.Success
                        : (satScore >= 45f ? UIPalette.Secondary : UIPalette.Danger);
                }
            }

            if (_txtOpenProgressionMap != null)
            {
                int claimable = RegionQuestManager.Instance != null ? RegionQuestManager.Instance.GetClaimableQuestCount() : 0;
                _txtOpenProgressionMap.text = claimable > 0 ? $"HARİTA ({claimable})" : "HARİTA";
            }

            if (_txtOpenQuests != null)
            {
                int readyGoals = RetentionAndEventsManager.Instance != null ? RetentionAndEventsManager.Instance.GetClaimableGoalsCount() : 0;
                _txtOpenQuests.text = readyGoals > 0 ? $"GÖREVLER ({readyGoals})" : "GÖREVLER";
            }

            if (_txtOpenCompanyHub != null)
            {
                int readyNonGoals = RetentionAndEventsManager.Instance != null
                    ? Mathf.Max(0, RetentionAndEventsManager.Instance.GetReadyToClaimCount() - RetentionAndEventsManager.Instance.GetClaimableGoalsCount())
                    : 0;
                int urgentCnt = CommercialSystemsManager.Instance != null ? CommercialSystemsManager.Instance.UrgentOffers.Count : 0;
                int badgeCnt = readyNonGoals + urgentCnt;
                _txtOpenCompanyHub.text = badgeCnt > 0 ? $"ŞİRKET ({badgeCnt})" : "ŞİRKET";
            }

            if (_txtOpenRepairShop != null)
            {
                var repMgr = RepairShopManager.Instance;
                if (repMgr != null && repMgr.IsOwned)
                {
                    int activeOrQueue = repMgr.ActiveRepairCount + repMgr.RepairQueue.Count;
                    int wornCount = 0;
                    if (fleet.OwnedVehicles != null)
                    {
                        for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
                        {
                            if (fleet.OwnedVehicles[i] != null && fleet.OwnedVehicles[i].wearLevel >= 56f) wornCount++;
                        }
                    }
                    int countBadge = activeOrQueue > 0 ? activeOrQueue : wornCount;
                    _txtOpenRepairShop.text = countBadge > 0 ? $"TAMİR ({countBadge})" : "TAMİR";
                }
                else
                {
                    _txtOpenRepairShop.text = "TAMİR";
                }
            }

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
                    if (txtViewDeliveriesBtn != null) txtViewDeliveriesBtn.text = questDone ? "SÜRPRİZ ÖDÜLÜ AL!" : "GÖREVLER >";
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
            {
                bool galOpen = fleet.IsGalleryAccessible(out int reqGalLvl, out _);
                txtOpenVehicleGallery.text = galOpen
                    ? $"ARAÇ GALERİSİ & SATIN AL ({fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots})"
                    : $"🔒 ARAÇ GALERİSİ (Oyuncu Sv.{reqGalLvl} Gerekli)";
                Image galOpenBg = btnOpenVehicleGallery.GetComponent<Image>();
                if (galOpenBg != null) galOpenBg.color = galOpen ? ColNavActive : ColSubInactive;
                btnOpenVehicleGallery.interactable = true;
            }

            if (btnUpgradeGallery != null && txtUpgradeGallery != null)
            {
                bool canGal = fleet.CanUpgradeGallery(out string galReason);
                btnUpgradeGallery.interactable = true;
                Image gBg = btnUpgradeGallery.GetComponent<Image>();
                if (gBg != null) gBg.color = canGal ? ColAmber : ColDisabled;
                txtUpgradeGallery.text = galReason;
            }

            if (btnUpgradeFleet != null && txtUpgradeFleet != null)
            {
                bool canFlt = fleet.CanUpgradeFleet(out string fltReason);
                btnUpgradeFleet.interactable = true;
                Image fBg = btnUpgradeFleet.GetComponent<Image>();
                if (fBg != null) fBg.color = canFlt ? ColGreen : ColDisabled;
                txtUpgradeFleet.text = fltReason;
            }

            if (btnUpgradeSpeed != null && txtUpgradeSpeed != null)
            {
                Image sBg = btnUpgradeSpeed.GetComponent<Image>();
                if (fleet.IsSpeedMaxLevel)
                {
                    btnUpgradeSpeed.interactable = true;
                    if (sBg != null) sBg.color = ColGreen;
                    txtUpgradeSpeed.text = $"HIZ MAX\nSv.{fleet.VehicleSpeedLevel}";
                }
                else
                {
                    double spdCost = fleet.GetSpeedUpgradeCost();
                    bool canSpd = eco.CanAfford(spdCost);
                    btnUpgradeSpeed.interactable = true;
                    if (sBg != null) sBg.color = canSpd ? UIPalette.Info : ColDisabled;
                    txtUpgradeSpeed.text = $"HIZ Sv.{fleet.VehicleSpeedLevel}\n₺{spdCost:N0}";
                }
            }

            if (btnUpgradeIncome != null && txtUpgradeIncome != null)
            {
                Image iBg = btnUpgradeIncome.GetComponent<Image>();
                if (eco.IsIncomeMaxLevel)
                {
                    btnUpgradeIncome.interactable = true;
                    if (iBg != null) iBg.color = ColGreen;
                    txtUpgradeIncome.text = $"GELİR MAX\nSv.{eco.IncomeLevel}";
                }
                else
                {
                    double incCost = eco.GetIncomeUpgradeCost();
                    bool canInc = eco.CanAfford(incCost);
                    btnUpgradeIncome.interactable = true;
                    if (iBg != null) iBg.color = canInc ? ColGreen : ColDisabled;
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
                btnUpgradeWarehouse.interactable = true;
                if (wh.IsMaxLevel)
                {
                    if (whBg != null) whBg.color = ColGreen;
                    txtUpgradeWarehouse.text = $"DEPO MAX (Sv.{wh.WarehouseLevel})  •  {wh.MaxCourierCapacity} Araç, {wh.MaxDriverCapacity} Şoför";
                }
                else
                {
                    double cost = wh.GetUpgradeCost();
                    bool canUp = eco.CanAfford(cost);
                    if (whBg != null) whBg.color = canUp ? ColNavActive : ColAmber;
                    txtUpgradeWarehouse.text = $"DEPO YÜKSELT (Sv.{wh.WarehouseLevel})  •  {wh.MaxCourierCapacity} Araç, {wh.MaxDriverCapacity} Şoför >";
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
                        regionUnlockButtons[i].interactable = true;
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
                        _cityHubButtons[i].interactable = true;
                        _cityHubBackgrounds[i].color = canUnlock ? ColAmber : ColSubInactive;
                        string req = compLvl < c.requiredLevel ? $"Seviye {c.requiredLevel} Gerekli" : $"Aç: ₺{c.unlockCost:N0}";
                        _cityHubLabels[i].text = $"Şehir {i + 1} ({c.incomeMultiplier:0.0}x)  •  {req}";
                    }
                }
            }

            _warehouseUpgradeModal?.Refresh();
        }

        private void RefreshProfilePanel(int deliveries, int companyLevel, double estHourly)
        {
            var eco = EconomyManager.Instance;
            var fleet = FleetManager.Instance;
            if (eco == null || fleet == null) return;

            var lvlSys = PlayerLevelSystem.Instance;
            string rankTitle = (lvlSys != null && lvlSys.CurrentRank != null) ? lvlSys.CurrentRank.titleTR : "Yeni Kurulmuş Şirket";
            long totalXp = lvlSys != null ? lvlSys.TotalXp : 0;
            int openRegions = UnlockManager.Instance != null ? UnlockManager.Instance.GetUnlockedRegionCount() : 1;
            int ownedBiz = BusinessManager.Instance != null ? BusinessManager.Instance.GetOwnedBusinessCount() : 0;
            int totalBiz = BusinessManager.Instance != null ? BusinessManager.Instance.AllBusinesses.Count : 7;

            if (txtProfileTitleName != null)
                txtProfileTitleName.text = $"{rankTitle.ToUpperInvariant()}\nŞirket Seviyesi: Sv.{companyLevel}  •  {totalXp:N0} XP";

            if (txtProfileStats != null)
            {
                double netProfit = eco.TotalEarned - eco.TotalSpent;
                double opExpense = eco.TotalWashExpenses + eco.TotalSalaryExpenses + eco.TotalMaintenanceExpenses + eco.TotalFuelExpenses + eco.TotalInsuranceExpenses;
                int washWorkers = CarWashManager.Instance != null ? CarWashManager.Instance.TotalWorkerCount : 0;
                float sat = CompanySimulationManager.Instance != null ? CompanySimulationManager.Instance.CustomerSatisfaction : 82f;
                int achDone = RetentionAndEventsManager.Instance != null ? RetentionAndEventsManager.Instance.GetUnlockedAchievementCount() : 0;
                string lateLine = eco.LateDeliveriesCount > 0
                    ? $"\n• Gecikme Tazminatı: ₺{eco.TotalPenaltyExpenses:N0} ({eco.LateDeliveriesCount} adet)"
                    : "";
                txtProfileStats.text =
                    $"• Bölge: {openRegions}/7 Açık  •  İşletme: {ownedBiz}/{totalBiz}  •  Başarım: {achDone}/8\n" +
                    $"• Memnuniyet: %{sat:0}  •  Teslimat: {deliveries}  •  Saatlik: ₺{estHourly:N0}/sa\n" +
                    $"• Filo: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots} Araç ({fleet.ActiveCourierCount} Yolda) • Şoför: {fleet.HiredDrivers.Count}/{fleet.MaxDriverSlots}\n" +
                    $"• Yıkama İşçisi: {washWorkers} • Galeri: Sv.{fleet.GalleryLevel} • Filo: Sv.{fleet.FleetLevel}\n" +
                    $"• İşletme Gideri (Maaş+Bakım+Yıkama+Yakıt+Sigorta): ₺{opExpense:N0}{lateLine}\n" +
                    $"• Net Kâr: ₺{netProfit:N0}";
            }
        }
    }
}
