using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Progression.Unlocks;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.UI
{
    public class CarWashPanelUI : MonoBehaviour
    {
        private enum SubView { Bays = 0, Queue = 1, Management = 2 }

        private sealed class PooledCard
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Background;
            public Image IconImage;
            public Text Title;
            public Text Subtitle;
            public GameObject ProgressBarRoot;
            public Image ProgressFill;
            public Text ProgressLabel;
            public GameObject TimeHeroRoot;
            public Image TimeHeroBg;
            public Image TimeHeroProgressFill;
            public Text TimeHeroHeader;
            public Text TimeHeroValue;
            public Button PrimaryButton;
            public Image PrimaryButtonBg;
            public Text PrimaryButtonLabel;
            public Button SecondaryButton;
            public Image SecondaryButtonBg;
            public Text SecondaryButtonLabel;
        }

        private Sprite _cardSprite;
        private Sprite _closeIconSprite;
        private Transform _modalRoot;

        private Text _txtSummaryLine;
        private Button _btnUpgradeBuilding;
        private Image _imgUpgradeBuildingBg;
        private Text _txtUpgradeBuilding;

        private Button _btnTabBays;
        private Image _imgTabBays;
        private Button _btnTabQueue;
        private Image _imgTabQueue;
        private Button _btnTabMgmt;
        private Image _imgTabMgmt;

        private RectTransform _scrollContent;
        private readonly List<PooledCard> _cardPool = new List<PooledCard>(12);
        private int _activeCardCount;
        private SubView _activeSubView = SubView.Bays;

        private GameObject _staffPickerOverlay;
        private Text _txtStaffPickerTitle;
        private RectTransform _staffPickerContent;
        private readonly List<PooledCard> _pickerPool = new List<PooledCard>(10);
        private int _pickerTargetBayId = -1;

        private GameObject _lockedOverlay;
        private Text _txtLockedTitle;
        private Text _txtLockedBody;

        private bool _built;
        private float _liveProgressTimer;

        private static readonly Color ColSubActive = UIPalette.Primary;
        private static readonly Color ColSubInactive = UIPalette.SlateInactive;
        private static readonly Color ColGreen = UIPalette.Success;
        private static readonly Color ColOrange = UIPalette.Secondary;
        private static readonly Color ColBlue = UIPalette.Info;
        private static readonly Color ColPurple = UIPalette.Gem;
        private static readonly Color ColRed = UIPalette.Danger;
        private static readonly Color ColDisabled = UIPalette.Disabled;

        public void Initialize(Sprite cardSprite, Transform modalParent, Sprite closeIcon = null)
        {
            _cardSprite = cardSprite;
            _modalRoot = modalParent;
            _closeIconSprite = closeIcon;
            if (!_built)
            {
                BuildLayout();
                BuildStaffPickerModal();
                _built = true;
            }
            RefreshAll();
        }

        private void OnEnable()
        {
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged += HandleCarWashChanged;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += HandleCarWashChanged;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;

            if (_built) RefreshAll();
        }

        private void OnDisable()
        {
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged -= HandleCarWashChanged;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= HandleCarWashChanged;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
        }

        private void Update()
        {
            if (!_built || !gameObject.activeInHierarchy || _activeSubView != SubView.Bays) return;

            _liveProgressTimer += Time.deltaTime;
            if (_liveProgressTimer >= 0.5f)
            {
                _liveProgressTimer = 0f;
                RefreshBaysLiveProgressOnly();
            }
        }

        private void HandleCarWashChanged()
        {
            if (_built && gameObject.activeInHierarchy)
            {
                RefreshAll();
                if (_staffPickerOverlay != null && _staffPickerOverlay.activeSelf)
                    RefreshStaffPicker();
            }
        }

        private void HandleMoneyChanged(double _)
        {
            if (_built && gameObject.activeInHierarchy) RefreshAll();
        }

        public void OpenWorkersTab()
        {
            _activeSubView = SubView.Management;
            RefreshAll();
        }

        private void BuildLayout()
        {
            // Panel uzerinde temiz #EBF0F5 arka plan yoksa ekle
            if (GetComponent<Image>() == null)
            {
                Image bg = gameObject.AddComponent<Image>();
                bg.color = ModernModalTheme.UnifiedSurfaceBg;
            }

            // Eski/kalinti baslik veya kapatma butonlari varsa temizle
            string[] legacyNames = { "Header", "CloseBtn", "Btn_Close", "Btn_CloseModal", "CloseButton", "TitleBar", "SubHeader" };
            for (int i = 0; i < legacyNames.Length; i++)
            {
                Transform old = transform.Find(legacyNames[i]);
                if (old != null) old.gameObject.SetActive(false);
            }

            // Diger tum isletmelerle birebir ayni #1C3D68 lacivert header & #EBF0F5 zemin
            ModernModalTheme.ApplyUniformShell(
                transform, "OTO YIKAMA", "Peronlar, Kuyruk ve İşçiler", "star", _closeIconSprite,
                () => { AudioManager.Instance?.PlayClick(); UIManager.Instance?.SwitchTab(GameTab.Home); });

            Image topBand = UIStyleHelper.CreatePanel(
                transform, "SummaryBand", ModernModalTheme.UnifiedSummaryBg, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.008f, 0.785f), new Vector2(0.992f, 0.878f), false);
            topBand.type = Image.Type.Sliced;
            topBand.pixelsPerUnitMultiplier = 1.0f;
            ModernUIKit.AddSoftShadow(topBand.gameObject, -3f);

            _txtSummaryLine = UIStyleHelper.CreateLabel(
                topBand.transform, "SummaryTxt", "Oto Yıkama Sv.1", 16, 22,
                Color.white, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(0.66f, 0.92f), UIFontWeight.SemiBold);

            _btnUpgradeBuilding = UIStyleHelper.CreateButton(
                topBand.transform, "Btn_UpgradeBuilding", "BİNA YÜKSELT", ModernModalTheme.UnifiedBuyGreen, UIKenneySkin.PillSprite,
                new Vector2(0.68f, 0.14f), new Vector2(0.974f, 0.86f), out _txtUpgradeBuilding, 15, 21);
            _imgUpgradeBuildingBg = _btnUpgradeBuilding.GetComponent<Image>();
            if (_imgUpgradeBuildingBg != null) { _imgUpgradeBuildingBg.type = Image.Type.Sliced; _imgUpgradeBuildingBg.pixelsPerUnitMultiplier = 1.0f; }
            if (_txtUpgradeBuilding != null) { _txtUpgradeBuilding.color = Color.white; _txtUpgradeBuilding.font = UITheme.FontBold; _txtUpgradeBuilding.fontStyle = FontStyle.Bold; }
            _btnUpgradeBuilding.onClick.AddListener(HandleUpgradeBuildingClicked);

            _btnTabBays = UIStyleHelper.CreateButton(
                transform, "Sub_Bays", "PERONLAR", ColSubActive, UIKenneySkin.PillSprite,
                new Vector2(0.025f, 0.706f), new Vector2(0.335f, 0.774f), out Text baysLbl, 16, 22);
            _imgTabBays = _btnTabBays.GetComponent<Image>();
            if (_imgTabBays != null) { _imgTabBays.type = Image.Type.Sliced; _imgTabBays.pixelsPerUnitMultiplier = 1.0f; }
            if (baysLbl != null) { baysLbl.color = Color.white; baysLbl.font = UITheme.FontBold; }
            _btnTabBays.onClick.AddListener(() => SwitchSubView(SubView.Bays));

            _btnTabQueue = UIStyleHelper.CreateButton(
                transform, "Sub_Queue", "KUYRUK", ColSubInactive, UIKenneySkin.PillSprite,
                new Vector2(0.348f, 0.706f), new Vector2(0.652f, 0.774f), out Text qLbl, 16, 22);
            _imgTabQueue = _btnTabQueue.GetComponent<Image>();
            if (_imgTabQueue != null) { _imgTabQueue.type = Image.Type.Sliced; _imgTabQueue.pixelsPerUnitMultiplier = 1.0f; }
            if (qLbl != null) { qLbl.color = Color.white; qLbl.font = UITheme.FontBold; }
            _btnTabQueue.onClick.AddListener(() => SwitchSubView(SubView.Queue));

            _btnTabMgmt = UIStyleHelper.CreateButton(
                transform, "Sub_Mgmt", "İŞÇİLER", ColSubInactive, UIKenneySkin.PillSprite,
                new Vector2(0.665f, 0.706f), new Vector2(0.975f, 0.774f), out Text mLbl, 16, 22);
            _imgTabMgmt = _btnTabMgmt.GetComponent<Image>();
            if (_imgTabMgmt != null) { _imgTabMgmt.type = Image.Type.Sliced; _imgTabMgmt.pixelsPerUnitMultiplier = 1.0f; }
            if (mLbl != null) { mLbl.color = Color.white; mLbl.font = UITheme.FontBold; }
            _btnTabMgmt.onClick.AddListener(() => SwitchSubView(SubView.Management));

            _scrollContent = UIStyleHelper.CreateScrollView(
                transform, "CarWash_ScrollView", new Vector2(0f, 0f), new Vector2(1f, 0.696f),
                ModernModalTheme.UnifiedSurfaceBg);

            BuildLockedGateOverlay();
        }

        private void BuildLockedGateOverlay()
        {
            Image lockCard = UIStyleHelper.CreatePanel(
                transform, "CarWash_Locked_Gate", new Color(0.96f, 0.96f, 0.98f, 0.98f), _cardSprite,
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.85f), true);

            Image lockRibbon = UIStyleHelper.CreatePanel(
                lockCard.transform, "Ribbon", UIPalette.SlateInactive, _cardSprite,
                new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.92f), false);

            _txtLockedTitle = UIStyleHelper.CreateLabel(
                lockRibbon.transform, "Title", "OTO YIKAMA MERKEZİ KİLİTLİ", 21, 30,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));

            _txtLockedBody = UIStyleHelper.CreateLabel(
                lockCard.transform, "Body", "", 17, 24,
                UIPalette.TextBody, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.68f));

            Button btnQuests = UIStyleHelper.CreateButton(
                lockCard.transform, "Btn_GoQuests", "GÖREVLER & HARİTA >",
                UIPalette.Primary, _cardSprite,
                new Vector2(0.14f, 0.08f), new Vector2(0.86f, 0.23f), out _, 18, 25);
            btnQuests.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                ActionNavigationManager.NavigateTo(ActionRedirectTarget.MapQuests);
            });

            _lockedOverlay = lockCard.gameObject;
            _lockedOverlay.SetActive(false);
        }

        private void BuildStaffPickerModal()
        {
            Transform parent = _modalRoot != null ? _modalRoot : transform.root;
            Image overlay = UIStyleHelper.CreatePanel(
                parent, "CarWash_StaffPicker_Modal", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);

            Canvas c = overlay.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 55;
            overlay.gameObject.AddComponent<GraphicRaycaster>();

            Image card = UIStyleHelper.CreatePanel(
                overlay.transform, "PickerCard", UIPalette.SurfaceCream, _cardSprite,
                new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.82f), true);

            _txtStaffPickerTitle = UIStyleHelper.CreateLabel(
                card.transform, "Title", "PERON PERSONELİ SEÇ", 20, 28,
                UIPalette.TextDark, TextAnchor.MiddleLeft, new Vector2(0.05f, 0.88f), new Vector2(0.82f, 0.97f));

            Button btnClose = UIStyleHelper.CreateIconButton(
                card.transform, "Btn_ClosePicker", ColRed, _cardSprite, _closeIconSprite,
                new Vector2(0.85f, 0.885f), new Vector2(0.96f, 0.965f), 0.26f);
            btnClose.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                UISmoothAnimator.Close(_staffPickerOverlay, 0.12f);
            });

            _staffPickerContent = UIStyleHelper.CreateScrollView(
                card.transform, "PickerScroll", new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.85f),
                UIPalette.ScrollSoftBg);

            _staffPickerOverlay = overlay.gameObject;
            _staffPickerOverlay.SetActive(false);
        }

        private void SwitchSubView(SubView view)
        {
            if (_activeSubView == view) return;
            AudioManager.Instance?.PlayClick();
            _activeSubView = view;
            RefreshAll();
        }

        private void HandleUpgradeBuildingClicked()
        {
            var cw = CarWashManager.Instance;
            if (cw == null) return;

            if (cw.TryUpgradeBuilding())
            {
                SaveManager.Instance?.SaveGame();
                UIManager.Instance?.SwitchTab(GameTab.Home);
                CourierEmpire.Progression.MapManager.FocusAndAnimateBusinessInWorld("biz_car_wash");
                return;
            }

            bool isMax = cw.BuildingLevel >= cw.Config.MaxBuildingLevel;
            CarWashBuildingLevelConfig nextCfg = cw.Config.GetBuildingLevelConfig(cw.BuildingLevel + 1);
            ActionFeedbackManager.ShowBlockedFeedback(
                ActionRequirementChecker.CheckGenericMoneyOrLevel(
                    "Oto Yıkama Binası Yükseltme",
                    isMax,
                    isMax ? 0 : nextCfg.requiredCompanyLevel,
                    isMax ? 0 : nextCfg.upgradeCost));
        }

        public void RefreshAll()
        {
            var cw = CarWashManager.Instance;
            if (!_built || cw == null) return;

            bool isUnlocked = cw.IsCarWashUnlocked(out int reqLvl, out int remainingLvl);
            if (_lockedOverlay != null)
            {
                _lockedOverlay.SetActive(!isUnlocked);
                if (!isUnlocked)
                {
                    _lockedOverlay.transform.SetAsLastSibling();
                    if (_txtLockedTitle != null)
                        _txtLockedTitle.text = UnlockLocalization.Get("ui.locked_unknown");

                    if (_txtLockedBody != null)
                    {
                        if (UnlockService.Instance != null && UnlockService.Instance.TryGetEntry("feat_car_wash", out var cwEntry) && cwEntry.Conditions.Length > 0)
                        {
                            string logicKey = cwEntry.Definition.logicOperator == UnlockLogicOperator.Any ? "ui.logic.any" : "ui.logic.all";
                            var sb = new System.Text.StringBuilder(128);
                            sb.AppendLine(UnlockLocalization.Get(logicKey));
                            sb.AppendLine();
                            for (int i = 0; i < cwEntry.Conditions.Length; i++)
                            {
                                sb.AppendLine("• " + UnlockLocalization.FormatProgress(cwEntry.Conditions[i].GetProgress()));
                            }
                            _txtLockedBody.text = sb.ToString();
                        }
                        else
                        {
                            int curLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
                            _txtLockedBody.text =
                                $"Araç Yıkama Merkezi Oyuncu Sv.{reqLvl} seviyesinde açılır.\n\n" +
                                $"Mevcut Seviyen: Sv.{curLvl}  •  Kalan: {remainingLvl} Seviye";
                        }
                    }
                    return;
                }
            }

            if (_txtSummaryLine != null)
            {
                int dailyCap = cw.GetEstimatedDailyWashCapacity();
                double salaryPerMin = cw.GetTotalWorkerSalaryPerMinute();
                _txtSummaryLine.text =
                    $"Bina Sv.{cw.BuildingLevel} • Peron: {cw.ActiveWashingBayCount}/{cw.TotalBayCount} • İşçi: {cw.TotalWorkerCount}/{cw.MaxWorkerCapacity} (Çal:{cw.WorkingWorkerCount}, Boş:{cw.IdleWorkerCount})\n" +
                    $"Günlük Kapasite: ~{dailyCap} Araç • Ekip Hızı: {cw.TeamSpeedMultiplier:0.00}x • Maaş: ₺{salaryPerMin:N0}/dk";
            }

            if (_btnUpgradeBuilding != null && _txtUpgradeBuilding != null)
            {
                bool canUp = cw.CanUpgradeBuilding(out string reason);
                _btnUpgradeBuilding.interactable = true;
                _txtUpgradeBuilding.text = reason;
                if (_imgUpgradeBuildingBg != null) _imgUpgradeBuildingBg.color = canUp ? ColGreen : ColDisabled;
            }

            if (_imgTabBays != null) _imgTabBays.color = _activeSubView == SubView.Bays ? ColSubActive : ColSubInactive;
            if (_imgTabQueue != null) _imgTabQueue.color = _activeSubView == SubView.Queue ? ColSubActive : ColSubInactive;
            if (_imgTabMgmt != null) _imgTabMgmt.color = _activeSubView == SubView.Management ? ColSubActive : ColSubInactive;

            _activeCardCount = 0;
            float rowH = _activeSubView == SubView.Bays ? 216f : 148f;
            float gap = 12f;

            switch (_activeSubView)
            {
                case SubView.Bays: PopulateBays(rowH, gap); break;
                case SubView.Queue: PopulateQueueAndDirt(rowH, gap); break;
                case SubView.Management: PopulateManagement(rowH, gap); break;
            }

            for (int i = _activeCardCount; i < _cardPool.Count; i++)
            {
                if (_cardPool[i].Root.activeSelf) _cardPool[i].Root.SetActive(false);
            }

            _scrollContent.sizeDelta = new Vector2(0f, Mathf.Max(260f, _activeCardCount * (rowH + gap) + 14f));
        }

        private void RefreshBaysLiveProgressOnly()
        {
            var cw = CarWashManager.Instance;
            if (cw == null) return;

            for (int i = 0; i < cw.Bays.Count && i < _activeCardCount; i++)
            {
                CarWashBayData bay = cw.Bays[i];
                PooledCard card = _cardPool[i];
                if (bay.state == CarWashBayState.Washing)
                {
                    if (card.TimeHeroProgressFill != null)
                        UIStyleHelper.SetAnchors(card.TimeHeroProgressFill.rectTransform, Vector2.zero, new Vector2(Mathf.Clamp(bay.NormalizedProgress, 0.03f, 1f), 0.16f));
                    if (card.TimeHeroHeader != null)
                        card.TimeHeroHeader.text = "KALAN SÜRE";
                    if (card.TimeHeroValue != null)
                        card.TimeHeroValue.text = FormatTime(bay.remainingSeconds);
                }
            }
        }

        private void PopulateBays(float rowH, float gap)
        {
            var cw = CarWashManager.Instance;
            var fleet = FleetManager.Instance;

            for (int i = 0; i < cw.Bays.Count; i++)
            {
                CarWashBayData bay = cw.Bays[i];
                int capturedBayId = bay.bayId;

                CarWashWorkerUnit worker = bay.assignedStaffId >= 0 ? cw.GetWorkerById(bay.assignedStaffId) : null;
                OwnedVehicleUnit veh = (!string.IsNullOrEmpty(bay.washingVehicleUnitId) && fleet != null) ? fleet.GetVehicleByUnitId(bay.washingVehicleUnitId) : null;

                string staffLabel = worker != null ? $"{worker.workerName} (Sv.{worker.level})" : "İşçi Yok!";
                string title = $"Peron #{bay.bayId} (Sv.{bay.level}) • {staffLabel}";
                string sub = veh != null ? $"Araç: {veh.displayName}" : GetBayStateLabel(bay, veh);

                bool canUpgrade = cw.CanUpgradeBay(bay.bayId, out string upText);
                Color bg = bay.state == CarWashBayState.Washing
                    ? new Color(0.84f, 0.95f, 0.99f, 0.97f)
                    : (worker == null ? new Color(0.99f, 0.91f, 0.88f, 0.97f) : new Color(0.95f, 0.97f, 0.99f, 0.97f));

                bool showProgVal = bay.state == CarWashBayState.Washing || (veh != null && bay.state == CarWashBayState.WaitingForStaff);
                float estSec = cw.GetEstimatedWashSecondsForBay(bay);
                string heroTitle = bay.state == CarWashBayState.Washing
                    ? "KALAN SÜRE"
                    : (veh != null ? "DURAKLATILDI" : "TAHMİNİ SÜRE");
                string heroValue = bay.state == CarWashBayState.Washing || veh != null
                    ? FormatTime(bay.remainingSeconds)
                    : FormatTime(estSec);
                Color heroBg = bay.state == CarWashBayState.Washing
                    ? UIPalette.PrimaryDark
                    : (veh != null ? UIPalette.SecondaryDark : UIPalette.SlateDark);

                Sprite vehIcon = (veh != null && fleet != null && fleet.GetTierConfig(veh.tierIndex) != null)
                    ? fleet.GetTierConfig(veh.tierIndex).previewIcon : null;

                BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap, bg, vehIcon, title, sub,
                    false, showProgVal ? bay.NormalizedProgress : 0f, "",
                    upText, canUpgrade ? ColGreen : ColDisabled, true,
                    () =>
                    {
                        if (CarWashManager.Instance.TryUpgradeBay(capturedBayId))
                        {
                            SaveManager.Instance?.SaveGame();
                            RefreshAll();
                            return;
                        }
                        double bayCost = cw.Config.GetBayUpgradeCost(bay.level);
                        ActionFeedbackManager.ShowBlockedFeedback(
                            ActionRequirementChecker.CheckGenericMoneyOrLevel($"Peron #{capturedBayId} Yükseltme", bay.level >= cw.Config.maxBayLevel, 0, bayCost));
                    },
                    worker != null ? "İŞÇİ\nDEĞİŞTİR" : "İŞÇİ\nATA", worker != null ? ColBlue : ColOrange, true,
                    () => OpenStaffPicker(capturedBayId),
                    useHeroTimeBox: true, heroTitle: heroTitle, heroValue: heroValue, heroBgColor: heroBg);
            }
        }

        private void PopulateQueueAndDirt(float rowH, float gap)
        {
            var cw = CarWashManager.Instance;
            var fleet = FleetManager.Instance;
            if (fleet == null) return;

            for (int i = 0; i < cw.WashQueue.Count; i++)
            {
                string unitId = cw.WashQueue[i];
                OwnedVehicleUnit veh = fleet.GetVehicleByUnitId(unitId);
                if (veh == null) continue;
                var tier = fleet.GetTierConfig(veh.tierIndex);

                BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                    new Color(0.99f, 0.96f, 0.86f, 0.97f), tier != null ? tier.previewIcon : null,
                    $"[Sıra #{i + 1}] {veh.displayName}", $"Kirlilik: %{Mathf.RoundToInt(veh.dirtiness)} • Peron Bekliyor",
                    true, veh.dirtiness / 100f, $"Kirlilik: %{Mathf.RoundToInt(veh.dirtiness)}",
                    i > 0 ? "ÜSTE AL" : "İLK SIRA", i > 0 ? ColPurple : ColDisabled, i > 0,
                    () => { if (CarWashManager.Instance.TryMoveQueueItemToTop(unitId)) { AudioManager.Instance?.PlayClick(); SaveManager.Instance?.SaveGame(); RefreshAll(); } },
                    "İPTAL", ColRed, true,
                    () => { if (CarWashManager.Instance.TryRemoveFromQueue(unitId)) { AudioManager.Instance?.PlayClick(); SaveManager.Instance?.SaveGame(); RefreshAll(); } });
            }

            for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
            {
                OwnedVehicleUnit veh = fleet.OwnedVehicles[i];
                if (veh.isInCarWash) continue;
                string capturedId = veh.unitId;
                var tier = fleet.GetTierConfig(veh.tierIndex);
                ActionCheckResult check = ActionRequirementChecker.CheckSendVehicleToWash(capturedId);
                bool canSend = check.Allowed;

                BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                    new Color(0.95f, 0.98f, 0.96f, 0.97f), tier != null ? tier.previewIcon : null,
                    veh.displayName, $"Kirlilik: %{Mathf.RoundToInt(veh.dirtiness)}",
                    true, veh.dirtiness / 100f, $"%{Mathf.RoundToInt(veh.dirtiness)} Kirli",
                    canSend ? "YIKAMAYA\nGÖNDER" : "TEMİZ", canSend ? ColBlue : ColDisabled, true,
                    () =>
                    {
                        ActionCheckResult res = ActionRequirementChecker.CheckSendVehicleToWash(capturedId);
                        if (!res.Allowed)
                        {
                            ActionFeedbackManager.ShowBlockedFeedback(res);
                            return;
                        }
                        if (CarWashManager.Instance.TryEnqueueVehicle(capturedId, true))
                        {
                            AudioManager.Instance?.PlayClick();
                            SaveManager.Instance?.SaveGame();
                            RefreshAll();
                        }
                    },
                    "", ColDisabled, false, null);
            }
        }

        private void PopulateManagement(float rowH, float gap)
        {
            var cw = CarWashManager.Instance;
            var eco = EconomyManager.Instance;

            // 1. Yikama Iscisi Kadrosu & Ise Alim + Kapasite Artisi
            double hireCost = cw.GetNextWorkerHireCost();
            double capCost = cw.GetWorkerCapacityUpgradeCost();
            ActionCheckResult hireCheck = ActionRequirementChecker.CheckHireWashWorker();
            bool canCapUp = cw.CanUpgradeWorkerCapacity && eco != null && eco.CanAfford(capCost);

            BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                new Color(0.88f, 0.97f, 0.95f, 0.98f), null,
                $"Yıkama İşçileri: {cw.TotalWorkerCount}/{cw.MaxWorkerCapacity} (Çalışan: {cw.WorkingWorkerCount} • Boşta: {cw.IdleWorkerCount})",
                $"Ekip Hızı: {cw.TeamSpeedMultiplier:0.00}x • Günlük Kapasite: ~{cw.GetEstimatedDailyWashCapacity()} araç • Maaş: ₺{cw.GetTotalWorkerSalaryPerMinute():N0}/dk",
                false, 0f, "",
                cw.TotalWorkerCount >= cw.MaxWorkerCapacity ? "KAPASİTE\nDOLU" : $"İŞÇİ AL\n₺{hireCost:N0}",
                hireCheck.Allowed ? ColGreen : ColDisabled, true,
                () =>
                {
                    ActionCheckResult hc = ActionRequirementChecker.CheckHireWashWorker();
                    if (!hc.Allowed)
                    {
                        ActionFeedbackManager.ShowBlockedFeedback(hc);
                        return;
                    }
                    if (CarWashManager.Instance.TryHireWashWorker(out string err))
                    {
                        SaveManager.Instance?.SaveGame();
                        UIManager.Instance?.ShowToast("Yeni yıkama işçisi işe alındı! İşlem süresi hızlandı.", isWarning: false);
                        RefreshAll();
                    }
                    else
                    {
                        UIManager.Instance?.ShowToast(err, isWarning: true);
                    }
                },
                cw.CanUpgradeWorkerCapacity ? $"KAPASİTE\n+1 (₺{capCost:N0})" : "KAP. MAX",
                canCapUp ? ColBlue : ColDisabled, true,
                () =>
                {
                    if (CarWashManager.Instance.TryUpgradeWorkerCapacity(out string err))
                    {
                        SaveManager.Instance?.SaveGame();
                        UIManager.Instance?.ShowToast($"Yıkama işçi kapasitesi {cw.MaxWorkerCapacity} oldu!", isWarning: false);
                        RefreshAll();
                    }
                    else
                    {
                        ActionFeedbackManager.ShowBlockedFeedback(
                            ActionRequirementChecker.CheckGenericMoneyOrLevel("İşçi Kapasitesi Artırma", !cw.CanUpgradeWorkerCapacity, 0, capCost));
                    }
                });

            // 2. Bireysel Yikama Iscileri (Soforlerden tamamen ayri)
            for (int i = 0; i < cw.Workers.Count; i++)
            {
                CarWashWorkerUnit w = cw.Workers[i];
                int capturedWorkerId = w.workerId;
                float eff = CarWashCalculator.GetStaffEfficiency(w.level, cw.Config) * w.baseSpeedBonus;
                bool canUp = cw.CanUpgradeWorker(w.workerId, out string upLabel);
                string workStateStr = w.IsWorking
                    ? $"Peron #{w.assignedBayId}'de Çalışıyor"
                    : (w.state == WashWorkerState.Resting ? "Dinleniyor" : "Boşta (Atanabilir)");

                BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                    w.IsWorking ? new Color(0.86f, 0.97f, 0.91f, 0.97f) : new Color(0.96f, 0.96f, 0.98f, 0.97f), null,
                    $"{w.workerName} • Sv.{w.level} (Hız: {eff:0.00}x)",
                    $"{workStateStr} • Verim: %{Mathf.RoundToInt(eff * 100f)} • Maaş: ₺{w.salaryPerMinute:N0}/dk",
                    false, 0f, "",
                    upLabel, canUp ? ColOrange : ColDisabled, true,
                    () =>
                    {
                        if (CarWashManager.Instance.TryUpgradeWorker(capturedWorkerId))
                        {
                            SaveManager.Instance?.SaveGame();
                            RefreshAll();
                            return;
                        }
                        double wCost = cw.Config.GetStaffUpgradeCost(w.level);
                        ActionFeedbackManager.ShowBlockedFeedback(
                            ActionRequirementChecker.CheckGenericMoneyOrLevel($"{w.workerName} Geliştirme", w.level >= cw.Config.maxStaffLevel, 0, wCost));
                    },
                    "İŞTEN\nÇIKAR", ColRed, cw.TotalWorkerCount > 1,
                    () =>
                    {
                        if (cw.TotalWorkerCount <= 1)
                        {
                            UIManager.Instance?.ShowToast("Yıkama merkezinde en az 1 işçi kalmalı.", isWarning: true);
                            return;
                        }
                        if (CarWashManager.Instance.TryFireWashWorker(capturedWorkerId, out _))
                        {
                            SaveManager.Instance?.SaveGame();
                            RefreshAll();
                        }
                    });
            }

            // 3. Otomatik Yikama & Gider Ayarlari
            BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                new Color(0.91f, 0.96f, 1f, 0.97f), null,
                $"Otomatik Yıkama: {(cw.AutoWashEnabled ? "AÇIK" : "KAPALI")} • Kural: >%75 Kirli & Boşta",
                "Kapatıldığında devam eden yıkamalar bozulmaz.",
                false, 0f, "",
                cw.AutoWashEnabled ? "OTO: AÇIK" : "OTO: KAPALI", cw.AutoWashEnabled ? ColGreen : ColRed, true,
                () => { AudioManager.Instance?.PlayClick(); cw.SetAutoWashEnabled(!cw.AutoWashEnabled); SaveManager.Instance?.SaveGame(); },
                "", ColDisabled, false, null);

            double totalSalaryPerMin = cw.GetTotalWorkerSalaryPerMinute();
            BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                new Color(0.98f, 0.96f, 0.90f, 0.97f), null,
                $"Operasyon | Toplam Yıkama: {cw.TotalWashesCompleted} • Sıra: FIFO",
                $"Sarf: ₺{cw.Config.washCostPerVehicle:N0}/araç • Maaş: ₺{totalSalaryPerMin:N0}/dk • Top Gider: ₺{cw.TotalOperatingExpenses:N0}",
                false, 0f, "",
                "", ColDisabled, false, null,
                "", ColDisabled, false, null);
        }

        private void OpenStaffPicker(int bayId)
        {
            AudioManager.Instance?.PlayClick();
            _pickerTargetBayId = bayId;
            if (_txtStaffPickerTitle != null) _txtStaffPickerTitle.text = $"PERON #{bayId} — YIKAMA İŞÇİSİ SEÇ";
            _staffPickerOverlay.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_staffPickerOverlay, 0.16f);
            RefreshStaffPicker();
        }

        private void RefreshStaffPicker()
        {
            var cw = CarWashManager.Instance;
            if (cw == null || _staffPickerContent == null) return;

            CarWashBayData targetBay = cw.GetBay(_pickerTargetBayId);
            if (targetBay == null) return;

            int count = 0;
            float rowH = 116f;
            float gap = 10f;

            if (targetBay.assignedStaffId >= 0)
            {
                CarWashWorkerUnit curr = cw.GetWorkerById(targetBay.assignedStaffId);
                BindCard(_pickerPool, _staffPickerContent, count++, rowH, gap,
                    new Color(0.99f, 0.90f, 0.90f, 0.97f), null,
                    $"Mevcut: {(curr != null ? curr.workerName : "İşçi")} (Sv.{(curr != null ? curr.level : 1)})",
                    "Görevden alınsa bile devam eden yıkama ilerlemesi korunur.", false, 0f, "",
                    "GÖREVDEN\nAL", ColRed, true,
                    () => { CarWashManager.Instance.UnassignWorkerFromBay(_pickerTargetBayId); AudioManager.Instance?.PlayClick(); SaveManager.Instance?.SaveGame(); _staffPickerOverlay.SetActive(false); },
                    "", ColDisabled, false, null);
            }

            // Yalnizca CarWashManager.Workers listelenir (Soforler asla gosterilmez!)
            for (int i = 0; i < cw.Workers.Count; i++)
            {
                CarWashWorkerUnit w = cw.Workers[i];
                int capturedWId = w.workerId;
                bool alreadyHere = w.assignedBayId == _pickerTargetBayId;
                bool workingElsewhere = w.IsWorking && !alreadyHere;
                int oldBayId = w.assignedBayId;
                string wName = w.workerName;

                BindCard(_pickerPool, _staffPickerContent, count++, rowH, gap,
                    alreadyHere ? new Color(0.84f, 0.96f, 0.89f, 0.97f) : (workingElsewhere ? new Color(1f, 0.97f, 0.90f, 0.98f) : new Color(0.96f, 0.97f, 0.99f, 0.97f)), null,
                    $"{w.workerName} • Sv.{w.level} (Hız {w.baseSpeedBonus:0.00}x)",
                    alreadyHere ? "Bu peronda çalışıyor" : (workingElsewhere ? $"Peron #{oldBayId}'de Çalışıyor (Onay Gerekir)" : "Boşta Yıkama İşçisi"),
                    false, 0f, "",
                    alreadyHere ? "SEÇİLİ" : (workingElsewhere ? "TAŞI\n(ONAY)" : "PERONA\nATA"),
                    alreadyHere ? ColGreen : (workingElsewhere ? ColOrange : ColBlue),
                    !alreadyHere,
                    () =>
                    {
                        if (workingElsewhere)
                        {
                            ShowReassignWorkerConfirm(capturedWId, wName, oldBayId, _pickerTargetBayId);
                            return;
                        }
                        if (CarWashManager.Instance.AssignWorkerToBay(capturedWId, _pickerTargetBayId, notify: true, allowReassign: false))
                        {
                            AudioManager.Instance?.PlayClick();
                            SaveManager.Instance?.SaveGame();
                            _staffPickerOverlay.SetActive(false);
                        }
                    },
                    "", ColDisabled, false, null);
            }

            for (int i = count; i < _pickerPool.Count; i++) _pickerPool[i].Root.SetActive(false);
            _staffPickerContent.sizeDelta = new Vector2(0f, Mathf.Max(220f, count * (rowH + gap) + 12f));
        }

        private GameObject _reassignConfirmOverlay;

        private void ShowReassignWorkerConfirm(int workerId, string workerName, int oldBayId, int targetBayId)
        {
            if (_reassignConfirmOverlay != null)
            {
                Destroy(_reassignConfirmOverlay);
                _reassignConfirmOverlay = null;
            }

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Reassign_Worker_Confirm", new Color(0f, 0f, 0f, 0.45f), null,
                Vector2.zero, Vector2.one, true);
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "ConfirmCard", DesignSystem.ColorTokens.Surface.Card, _cardSprite,
                new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.64f), true);

            UIStyleHelper.CreateLabel(
                card.transform, "Title", "İŞÇİ DEĞİŞİKLİĞİ ONAYI", 18, 24,
                DesignSystem.ColorTokens.Text.Primary, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.94f), UIFontWeight.SemiBold);

            UIStyleHelper.CreateLabel(
                card.transform, "Msg",
                $"{workerName} şu an Peron #{oldBayId}'de çalışıyor.\nPeron #{targetBayId}'ye taşımak istiyor musun?",
                14, 18, DesignSystem.ColorTokens.Text.Secondary, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.70f), UIFontWeight.Regular);

            Button btnCancel = UIStyleHelper.CreateButton(
                card.transform, "Btn_Cancel", "İPTAL",
                ColDisabled, _cardSprite,
                new Vector2(0.06f, 0.08f), new Vector2(0.47f, 0.28f), out _, 15, 19);
            btnCancel.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_reassignConfirmOverlay != null) Destroy(_reassignConfirmOverlay);
                _reassignConfirmOverlay = null;
            });

            Button btnOk = UIStyleHelper.CreateButton(
                card.transform, "Btn_ConfirmMove", "EVET, TAŞI",
                ColOrange, _cardSprite,
                new Vector2(0.53f, 0.08f), new Vector2(0.94f, 0.28f), out _, 15, 19);
            btnOk.onClick.AddListener(() =>
            {
                if (CarWashManager.Instance != null &&
                    CarWashManager.Instance.AssignWorkerToBay(workerId, targetBayId, notify: true, allowReassign: true))
                {
                    AudioManager.Instance?.PlayClick();
                    SaveManager.Instance?.SaveGame();
                    if (_staffPickerOverlay != null) _staffPickerOverlay.SetActive(false);
                }
                if (_reassignConfirmOverlay != null) Destroy(_reassignConfirmOverlay);
                _reassignConfirmOverlay = null;
            });

            _reassignConfirmOverlay = scrim.gameObject;
            _reassignConfirmOverlay.transform.SetAsLastSibling();
        }

        private void BindCard(
            List<PooledCard> pool, RectTransform parent, int index, float height, float spacing,
            Color bgColor, Sprite icon, string title, string subtitle,
            bool showProgress, float progressValue, string progressText,
            string primaryText, Color primaryColor, bool primaryInteractable, UnityAction onPrimary,
            string secondaryText, Color secondaryColor, bool secondaryInteractable, UnityAction onSecondary,
            bool useHeroTimeBox = false, string heroTitle = "", string heroValue = "", Color? heroBgColor = null)
        {
            PooledCard card = GetOrCreateCard(pool, parent, index);
            float yTop = -index * (height + spacing) - 6f;

            card.Root.SetActive(true);
            card.Rect.anchoredPosition = new Vector2(0f, yTop);
            card.Rect.sizeDelta = new Vector2(0f, height);
            card.Background.color = bgColor;

            bool hasIcon = icon != null;
            card.IconImage.gameObject.SetActive(hasIcon);
            if (hasIcon) card.IconImage.sprite = icon;

            bool hasSecondary = !string.IsNullOrEmpty(secondaryText);
            float leftX = hasIcon ? 0.14f : 0.03f;
            float textRightX = hasSecondary ? 0.575f : 0.72f;

            if (useHeroTimeBox)
            {
                UIStyleHelper.SetAnchors(card.Title.rectTransform, new Vector2(leftX, 0.74f), new Vector2(textRightX, 0.96f));
                UIStyleHelper.SetAnchors(card.Subtitle.rectTransform, new Vector2(leftX, 0.56f), new Vector2(textRightX, 0.74f));
            }
            else
            {
                UIStyleHelper.SetAnchors(card.Title.rectTransform, new Vector2(leftX, showProgress ? 0.62f : 0.52f), new Vector2(textRightX, 0.95f));
                UIStyleHelper.SetAnchors(card.Subtitle.rectTransform, new Vector2(leftX, showProgress ? 0.34f : 0.08f), new Vector2(textRightX, showProgress ? 0.62f : 0.50f));
            }
            card.Title.text = title;
            card.Subtitle.text = subtitle;

            card.ProgressBarRoot.SetActive(showProgress && !useHeroTimeBox);
            if (showProgress && !useHeroTimeBox)
            {
                UIStyleHelper.SetAnchors(card.ProgressBarRoot.GetComponent<RectTransform>(), new Vector2(leftX, 0.08f), new Vector2(textRightX, 0.31f));
                UIStyleHelper.SetAnchors(card.ProgressFill.rectTransform, Vector2.zero, new Vector2(Mathf.Clamp(progressValue, 0.02f, 1f), 1f));
                card.ProgressLabel.text = progressText;
            }

            if (card.TimeHeroRoot != null)
            {
                card.TimeHeroRoot.SetActive(useHeroTimeBox);
                if (useHeroTimeBox)
                {
                    UIStyleHelper.SetAnchors(card.TimeHeroRoot.GetComponent<RectTransform>(), new Vector2(leftX, 0.06f), new Vector2(textRightX, 0.54f));
                    if (card.TimeHeroBg != null) card.TimeHeroBg.color = heroBgColor ?? UIPalette.SlateDark;
                    if (card.TimeHeroHeader != null) card.TimeHeroHeader.text = heroTitle;
                    if (card.TimeHeroValue != null) card.TimeHeroValue.text = heroValue;
                    if (card.TimeHeroProgressFill != null)
                    {
                        float fillW = progressValue > 0.001f ? Mathf.Clamp(progressValue, 0.03f, 1f) : 1f;
                        card.TimeHeroProgressFill.color = progressValue > 0.001f
                            ? UIPalette.PrimaryLight
                            : new Color(0.051f, 0.580f, 0.533f, 0.55f);
                        UIStyleHelper.SetAnchors(card.TimeHeroProgressFill.rectTransform, Vector2.zero, new Vector2(fillW, 0.16f));
                    }
                }
            }

            if (hasSecondary)
            {
                UIStyleHelper.SetAnchors(card.PrimaryButton.GetComponent<RectTransform>(), new Vector2(0.59f, 0.10f), new Vector2(0.78f, 0.90f));
                UIStyleHelper.SetAnchors(card.SecondaryButton.GetComponent<RectTransform>(), new Vector2(0.80f, 0.10f), new Vector2(0.98f, 0.90f));
                card.SecondaryButton.gameObject.SetActive(true);
                card.SecondaryButtonBg.color = secondaryColor;
                card.SecondaryButton.interactable = secondaryInteractable;
                card.SecondaryButtonLabel.text = secondaryText;
                card.SecondaryButton.onClick.RemoveAllListeners();
                if (onSecondary != null) card.SecondaryButton.onClick.AddListener(onSecondary);
            }
            else
            {
                UIStyleHelper.SetAnchors(card.PrimaryButton.GetComponent<RectTransform>(), new Vector2(0.74f, 0.10f), new Vector2(0.98f, 0.90f));
                card.SecondaryButton.gameObject.SetActive(false);
            }

            card.PrimaryButtonBg.color = primaryColor;
            card.PrimaryButton.interactable = primaryInteractable;
            card.PrimaryButtonLabel.text = primaryText;
            card.PrimaryButton.onClick.RemoveAllListeners();
            if (onPrimary != null) card.PrimaryButton.onClick.AddListener(onPrimary);
        }

        private PooledCard GetOrCreateCard(List<PooledCard> pool, RectTransform parent, int index)
        {
            if (index < pool.Count) return pool[index];

            GameObject go = new GameObject($"CW_Card_{index}");
            go.transform.SetParent(parent, false);

            Image bg = go.AddComponent<Image>();
            if (_cardSprite != null) { bg.sprite = _cardSprite; bg.type = Image.Type.Sliced; }
            bg.raycastTarget = false;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.01f, 1f);
            rt.anchorMax = new Vector2(0.99f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);

            Image iconImg = UIStyleHelper.CreatePanel(go.transform, "Icon", Color.white, null, new Vector2(0.02f, 0.16f), new Vector2(0.12f, 0.84f), false);
            iconImg.preserveAspect = true;

            Text title = UIStyleHelper.CreateLabel(go.transform, "Title", "", UITypography.CardTitleMin, UITypography.CardTitleMax, UIPalette.TextDark, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.62f), new Vector2(0.57f, 0.95f));
            Text sub = UIStyleHelper.CreateLabel(go.transform, "Sub", "", UITypography.BodyMin, UITypography.BodyMax, UIPalette.TextBody, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.34f), new Vector2(0.57f, 0.62f));

            Image barBg = UIStyleHelper.CreatePanel(go.transform, "ProgBg", UIPalette.SlateDark, _cardSprite, new Vector2(0.03f, 0.08f), new Vector2(0.57f, 0.32f), false);
            Image barFill = UIStyleHelper.CreatePanel(barBg.transform, "ProgFill", UIPalette.PrimaryLight, _cardSprite, Vector2.zero, new Vector2(0.2f, 1f), false);
            Text barLbl = UIStyleHelper.CreateLabel(barBg.transform, "ProgLbl", "", UITypography.HelperMin, UITypography.HelperMax, Color.white, TextAnchor.MiddleCenter, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f));

            // Buyutulmus Tahmini / Kalan Sure Hero Alani (Peronlar icin belirgin gorsel hiyerarsi)
            Image heroBg = UIStyleHelper.CreatePanel(go.transform, "TimeHeroBg", UIPalette.SlateDark, _cardSprite, new Vector2(0.03f, 0.06f), new Vector2(0.575f, 0.54f), false);
            Image heroFill = UIStyleHelper.CreatePanel(heroBg.transform, "TimeHeroFill", UIPalette.PrimaryLight, null, Vector2.zero, new Vector2(1f, 0.16f), false);
            Text heroHeader = UIStyleHelper.CreateLabel(
                heroBg.transform, "TimeHeroHeader", "TAHMİNİ SÜRE", UITypography.HelperMin, UITypography.HelperMax,
                new Color(0.76f, 0.96f, 0.94f, 0.96f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.96f));
            Text heroVal = UIStyleHelper.CreateLabel(
                heroBg.transform, "TimeHeroValue", "05:00", UITypography.BigNumberMin, UITypography.BigNumberMax,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.15f), new Vector2(0.96f, 0.66f));
            heroBg.gameObject.SetActive(false);

            Button pBtn = UIStyleHelper.CreateButton(go.transform, "Btn_Primary", "", ColGreen, _cardSprite, new Vector2(0.59f, 0.10f), new Vector2(0.78f, 0.90f), out Text pLbl, UITypography.ButtonMin, UITypography.ButtonMax);
            Button sBtn = UIStyleHelper.CreateButton(go.transform, "Btn_Secondary", "", ColBlue, _cardSprite, new Vector2(0.80f, 0.10f), new Vector2(0.98f, 0.90f), out Text sLbl, UITypography.ButtonMin, UITypography.ButtonMax);

            var card = new PooledCard
            {
                Root = go, Rect = rt, Background = bg, IconImage = iconImg,
                Title = title, Subtitle = sub, ProgressBarRoot = barBg.gameObject,
                ProgressFill = barFill, ProgressLabel = barLbl,
                TimeHeroRoot = heroBg.gameObject, TimeHeroBg = heroBg,
                TimeHeroProgressFill = heroFill, TimeHeroHeader = heroHeader, TimeHeroValue = heroVal,
                PrimaryButton = pBtn, PrimaryButtonBg = pBtn.GetComponent<Image>(), PrimaryButtonLabel = pLbl,
                SecondaryButton = sBtn, SecondaryButtonBg = sBtn.GetComponent<Image>(), SecondaryButtonLabel = sLbl
            };
            pool.Add(card);
            return card;
        }

        private static string GetBayStateLabel(CarWashBayData bay, OwnedVehicleUnit veh)
        {
            switch (bay.state)
            {
                case CarWashBayState.Empty: return "Boş Peron";
                case CarWashBayState.WaitingForStaff: return veh != null ? "Personel Bekliyor (Duraklatıldı)" : "Personel Bekliyor";
                case CarWashBayState.WaitingForVehicle: return "Araç Bekliyor";
                case CarWashBayState.Washing: return "Yıkama Yapılıyor";
                case CarWashBayState.Completed: return "Tamamlandı";
                default: return "Boş";
            }
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }
    }
}
