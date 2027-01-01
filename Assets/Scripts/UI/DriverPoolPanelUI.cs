using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Company;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.UI
{
    public class DriverPoolPanelUI : MonoBehaviour
    {
        private sealed class PooledRow
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Background;
            public Text Title;
            public Text Subtitle;
            public Text DetailLine;
            public Button ActionButton;
            public Image ButtonImage;
            public Text ButtonLabel;
            public Button SecondaryButton;
            public Image SecondaryButtonImage;
            public Text SecondaryButtonLabel;
            public double RequiredCost;
            public bool IsPurchaseRow;
            public string CandidateUniqueId;
        }

        private sealed class VehiclePickerCard
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Background;
            public Image Photo;
            public Text Title;
            public Text Stats;
            public Image BadgeBg;
            public Text BadgeLabel;
            public Button SelectButton;
        }

        [SerializeField] private Text timerHeaderText = null;
        [SerializeField] private RectTransform contentContainer = null;
        [SerializeField] private Sprite rowSprite = null;

        private readonly List<PooledRow> _rowPool = new List<PooledRow>(16);
        private readonly HashSet<string> _hiringInFlightKeys = new HashSet<string>();
        private int _activeRowCount;
        private int _lastDisplayedSecond = -1;
        private int _lastCandidateCount = -1;
        private int _lastAvailableVehicles = -1;
        private int _lastIdleDrivers = -1;
        private int _lastAssignmentSignature = int.MinValue;
        private bool _showingManagersTab;
        private bool _subChromeBuilt;
        private bool _eventsSubscribed;

        private Button _btnTabDrivers;
        private Image _imgTabDrivers;
        private Button _btnTabManagers;
        private Image _imgTabManagers;
        private Button _btnInstantRefresh;

        // Interaktif Arac Secim & Atama Onay Penceresi
        private GameObject _vehiclePickerRoot;
        private Text _pickerTitleText;
        private Text _pickerSubtitleText;
        private RectTransform _pickerScrollContent;
        private Button _btnConfirmAssign;
        private Image _imgConfirmAssignBg;
        private Text _txtConfirmAssignLabel;
        private readonly List<VehiclePickerCard> _pickerCards = new List<VehiclePickerCard>(12);
        private int _pickerDriverId = -1;
        private int _selectedVehicleSlot = -1;
        private bool _pickerIsSwapMode;

        // Atama Kaldirma Onay Penceresi
        private GameObject _unassignConfirmRoot;
        private Text _txtUnassignMessage;
        private int _unassignTargetDriverId = -1;

        // Arac karti icerisinden "Sofor Ata" ile gelindiginde direkt hedef araca atamak icin
        private static int _pendingTargetVehicleSlot = -1;

        public static void SetPendingTargetVehicle(int vehicleSlot)
        {
            _pendingTargetVehicleSlot = vehicleSlot;
        }

        public static void ClearPendingTargetVehicle()
        {
            _pendingTargetVehicleSlot = -1;
        }

        private static readonly Color ColTabActive = new Color(0.129f, 0.588f, 0.953f, 1f);    // #2196F3
        private static readonly Color ColTabInactive = new Color(0.106f, 0.212f, 0.365f, 0.95f); // #1B365D
        private static readonly Color ColBtnBuy = new Color(0.145f, 0.675f, 0.455f, 1f);       // #25AC74
        private static readonly Color ColBtnAssign = new Color(0.129f, 0.588f, 0.953f, 1f);    // #2196F3
        private static readonly Color ColBtnDone = new Color(0.145f, 0.675f, 0.455f, 1f);      // #25AC74
        private static readonly Color ColBtnDisabled = new Color(0.184f, 0.290f, 0.388f, 0.72f); // #2F4A63

        public void Bind(Text timerTxt, RectTransform contentRoot, Sprite pillSprite)
        {
            timerHeaderText = timerTxt;
            contentContainer = contentRoot;
            rowSprite = pillSprite;
        }

        private void Awake()
        {
            EnsureSubChrome();
            EnsureEventSubscriptions();
        }

        private void Start()
        {
            EnsureEventSubscriptions();
            RebuildList();
        }

        private void OnEnable()
        {
            EnsureSubChrome();
            EnsureEventSubscriptions();

            _lastDisplayedSecond = -1;
            _lastAssignmentSignature = int.MinValue;
            RebuildList();
            UpdateRefreshButtonState();

            if (_vehiclePickerRoot != null && _vehiclePickerRoot.activeInHierarchy)
                RefreshVehiclePicker();
        }

        private void OnDisable()
        {
            _pendingTargetVehicleSlot = -1;
            UnsubscribeEvents();
        }

        private void EnsureEventSubscriptions()
        {
            if (_eventsSubscribed) return;
            bool hookedAny = false;

            if (FleetManager.Instance != null)
            {
                FleetManager.Instance.OnFleetChanged -= RebuildList;
                FleetManager.Instance.OnFleetChanged += RebuildList;
                hookedAny = true;
            }
            if (OperationsManager.Instance != null)
            {
                OperationsManager.Instance.OnOperationsChanged -= RebuildList;
                OperationsManager.Instance.OnOperationsChanged += RebuildList;
            }
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
                EconomyManager.Instance.OnUpgradesChanged -= UpdateRefreshButtonState;
                EconomyManager.Instance.OnUpgradesChanged += UpdateRefreshButtonState;
            }

            if (hookedAny) _eventsSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= RebuildList;
            if (OperationsManager.Instance != null)
                OperationsManager.Instance.OnOperationsChanged -= RebuildList;
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
                EconomyManager.Instance.OnUpgradesChanged -= UpdateRefreshButtonState;
            }
            _eventsSubscribed = false;
        }

        private void EnsureSubChrome()
        {
            if (_subChromeBuilt) return;
            _subChromeBuilt = true;

            if (timerHeaderText != null)
            {
                UIStyleHelper.SetAnchors(timerHeaderText.GetComponent<RectTransform>(), new Vector2(0.03f, 0.748f), new Vector2(0.49f, 0.808f));
                timerHeaderText.alignment = TextAnchor.MiddleLeft;
                timerHeaderText.color = UITheme.Current.glassSubtitleText; // #9FB4C7 koyu zeminde net okunur
                timerHeaderText.fontStyle = FontStyle.Normal;
                timerHeaderText.resizeTextMinSize = 11;
                timerHeaderText.resizeTextMaxSize = 16;
                timerHeaderText.raycastTarget = false;
            }

            _btnInstantRefresh = UIStyleHelper.CreateButton(
                transform, "Btn_Gem_Refresh_Pool", $"YENİLE\n({FleetManager.INSTANT_REFRESH_GEM_COST} Elmas)",
                UIPalette.Gem, rowSprite,
                new Vector2(0.50f, 0.748f), new Vector2(0.735f, 0.808f), out _, 11, 15);
            _btnInstantRefresh.onClick.AddListener(HandleInstantRefreshClicked);

            Button btnAdRefresh = UIStyleHelper.CreateButton(
                transform, "Btn_Ad_Refresh_Pool", "REKLAM\nİZLE",
                new Color(0.145f, 0.675f, 0.455f, 1f), rowSprite,
                new Vector2(0.750f, 0.748f), new Vector2(0.97f, 0.808f), out _, 11, 15);
            btnAdRefresh.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (FleetManager.Instance != null)
                {
                    FleetManager.Instance.RefreshCandidatesWithRewardedAd();
                    UIManager.Instance?.ShowToast("Reklam tamamlandı! Şoför listesi yenilendi.", isWarning: false);
                    RebuildList();
                }
            });

            _btnTabDrivers = UIStyleHelper.CreateButton(
                transform, "SubTab_Drivers", "ŞOFÖRLER", ColTabActive, rowSprite,
                new Vector2(0.03f, 0.678f), new Vector2(0.49f, 0.736f), out _, 14, 20);
            _imgTabDrivers = _btnTabDrivers.GetComponent<Image>();
            _btnTabDrivers.onClick.AddListener(() => SetSubTab(false));

            _btnTabManagers = UIStyleHelper.CreateButton(
                transform, "SubTab_Managers", "YÖNETİCİLER", ColTabInactive, rowSprite,
                new Vector2(0.51f, 0.678f), new Vector2(0.97f, 0.736f), out _, 14, 20);
            _imgTabManagers = _btnTabManagers.GetComponent<Image>();
            _btnTabManagers.onClick.AddListener(() => SetSubTab(true));

            Transform scrollTr = transform.Find("Driver_ScrollView");
            if (scrollTr != null)
            {
                UIStyleHelper.SetAnchors(scrollTr.GetComponent<RectTransform>(), new Vector2(0.03f, 0.025f), new Vector2(0.97f, 0.665f));
            }

            UpdateSubTabVisuals();
        }

        private void SetSubTab(bool showManagers)
        {
            if (_showingManagersTab == showManagers) return;
            AudioManager.Instance?.PlayClick();
            _showingManagersTab = showManagers;
            UpdateSubTabVisuals();
            RebuildList();
        }

        private void UpdateSubTabVisuals()
        {
            if (_imgTabDrivers != null) _imgTabDrivers.color = _showingManagersTab ? ColTabInactive : ColTabActive;
            if (_imgTabManagers != null) _imgTabManagers.color = _showingManagersTab ? ColTabActive : ColTabInactive;
            if (_btnInstantRefresh != null) _btnInstantRefresh.gameObject.SetActive(!_showingManagersTab);
        }

        private void HandleInstantRefreshClicked()
        {
            if (FleetManager.Instance != null && FleetManager.Instance.TryInstantRefreshCandidatesWithGems())
            {
                SaveManager.Instance?.SaveGame();
                UpdateRefreshButtonState();
            }
        }

        private void UpdateRefreshButtonState()
        {
            if (_btnInstantRefresh == null || EconomyManager.Instance == null) return;
            _btnInstantRefresh.interactable = EconomyManager.Instance.CanAffordGems(FleetManager.INSTANT_REFRESH_GEM_COST);
        }

        private void HandleMoneyChanged(double _)
        {
            var eco = EconomyManager.Instance;
            if (eco == null) return;

            for (int i = 0; i < _activeRowCount; i++)
            {
                PooledRow row = _rowPool[i];
                if (!row.IsPurchaseRow) continue;

                bool canAfford = eco.CanAfford(row.RequiredCost) && (FleetManager.Instance == null || FleetManager.Instance.HasFreeDriverSlot);
                if (row.ButtonImage != null)
                {
                    row.ButtonImage.color = canAfford ? ColBtnBuy : ColBtnDisabled;
                }
                row.ActionButton.interactable = !row.IsPurchaseRow || string.IsNullOrEmpty(row.CandidateUniqueId) || !_hiringInFlightKeys.Contains(row.CandidateUniqueId);
            }
        }

        private int ComputeAssignmentSignature(FleetManager fleet)
        {
            if (fleet == null) return 0;
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + fleet.HiredDrivers.Count;
                hash = hash * 31 + fleet.OwnedVehicles.Count;
                for (int i = 0; i < fleet.HiredDrivers.Count; i++)
                {
                    var d = fleet.HiredDrivers[i];
                    if (d == null) continue;
                    int realSlot = fleet.GetAssignedVehicleSlotForDriver(d.driverId);
                    hash = hash * 31 + d.driverId;
                    hash = hash * 31 + realSlot;
                    hash = hash * 31 + d.staffLevel;
                }
                return hash;
            }
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;
            EnsureEventSubscriptions();
            var fleet = FleetManager.Instance;
            if (fleet == null || timerHeaderText == null) return;

            if (_showingManagersTab)
            {
                if (_lastDisplayedSecond != -2)
                {
                    _lastDisplayedSecond = -2;
                    timerHeaderText.text = "Yönetim Kadrosu (Kalıcı Bonuslar)";
                }
                return;
            }

            int sig = ComputeAssignmentSignature(fleet);
            if (sig != _lastAssignmentSignature)
            {
                _lastAssignmentSignature = sig;
                RebuildList();
            }

            int totalSecs = Mathf.CeilToInt(fleet.TimeUntilNextDriverRefresh);
            int candCount = fleet.AvailableCandidates.Count;
            int availVeh = fleet.GetAvailableVehicleCount();
            int idleDrv = fleet.GetIdleDriverCount();
            int drvCount = fleet.HiredDrivers.Count;
            int drvMax = fleet.MaxDriverSlots;
            if (totalSecs != _lastDisplayedSecond || candCount != _lastCandidateCount ||
                availVeh != _lastAvailableVehicles || idleDrv != _lastIdleDrivers)
            {
                _lastDisplayedSecond = totalSecs;
                _lastCandidateCount = candCount;
                _lastAvailableVehicles = availVeh;
                _lastIdleDrivers = idleDrv;
                timerHeaderText.text = $"Şoför: {drvCount}/{drvMax} • Müsait Araç: {availVeh} | Aday: {candCount} ({totalSecs / 60:00}:{totalSecs % 60:00})";
            }
        }

        public void RebuildList()
        {
            if (contentContainer == null) return;

            float spacing = 10f;
            _activeRowCount = 0;
            float yCursor = -6f;

            if (_showingManagersTab) yCursor = PopulateManagers(yCursor, spacing);
            else yCursor = PopulateDrivers(yCursor, spacing);

            for (int i = _activeRowCount; i < _rowPool.Count; i++)
            {
                if (_rowPool[i].Root.activeSelf)
                    _rowPool[i].Root.SetActive(false);
            }

            contentContainer.sizeDelta = new Vector2(0f, Mathf.Max(280f, Mathf.Abs(yCursor) + 16f));

            if (_vehiclePickerRoot != null && _vehiclePickerRoot.activeInHierarchy)
                RefreshVehiclePicker();
        }

        private float PopulateManagers(float yCursor, float spacing)
        {
            var ops = OperationsManager.Instance;
            var eco = EconomyManager.Instance;
            if (ops == null) return yCursor;

            float rowHeight = 128f;
            for (int i = 0; i < ops.Managers.Count; i++)
            {
                int capturedIndex = i;
                ManagerCardData mgr = ops.Managers[i];
                bool hired = mgr.isHired;
                bool canAfford = !hired && eco != null && eco.CanAfford(mgr.hireCost);

                BindPooledRow(
                    _activeRowCount++, yCursor, rowHeight,
                    mgr.titleTR, mgr.descTR, "",
                    hired ? "AKTİF" : $"İŞE AL\n₺{mgr.hireCost:N0}",
                    hired ? ColBtnDone : (canAfford ? ColBtnBuy : ColBtnDisabled),
                    canAfford,
                    hired ? new Color(0.86f, 0.96f, 0.91f, 0.97f) : new Color(0.98f, 0.97f, 0.93f, 0.97f),
                    !hired, mgr.hireCost,
                    () =>
                    {
                        if (OperationsManager.Instance != null && OperationsManager.Instance.TryHireManager(capturedIndex))
                        {
                            AudioManager.Instance?.PlayUpgrade();
                            SaveManager.Instance?.SaveGame();
                            RebuildList();
                        }
                    });
                yCursor -= (rowHeight + spacing);
            }
            return yCursor;
        }

        private float PopulateDrivers(float yCursor, float spacing)
        {
            var fleet = FleetManager.Instance;
            var eco = EconomyManager.Instance;
            if (fleet == null) return yCursor;

            fleet.ValidateFleetConsistency();

            int availableVehicleCount = fleet.GetAvailableVehicleCount();
            bool hasAvailableVehicle = availableVehicleCount > 0;
            float driverRowH = 152f;
            float candRowH = 126f;

            for (int i = 0; i < fleet.HiredDrivers.Count; i++)
            {
                HiredDriverUnit drv = fleet.HiredDrivers[i];
                int capturedDriverId = drv.driverId;

                int assignedSlot = fleet.GetAssignedVehicleSlotForDriver(capturedDriverId);
                bool onVehicle = assignedSlot >= 0 && assignedSlot < fleet.OwnedVehicles.Count;
                DriverWorkState drvState = fleet.GetDriverState(drv);
                string drvStateLabel = FleetManager.GetDriverStateLabel(drvState);

                // Sofor ismi + uzmanlik rozeti + arac sinerjisi gostergesi
                string drvSpec = FleetManager.GetDriverSpecialtyLabel(capturedDriverId);
                if (onVehicle)
                {
                    int tierIdx = fleet.OwnedVehicles[assignedSlot].tierIndex;
                    bool hasSynergy = FleetManager.HasDriverVehicleSynergy(capturedDriverId, tierIdx);
                    string specSub = hasSynergy
                        ? $"{drvSpec} • ★ Sinerji (+%10 kazanç)"
                        : $"{drvSpec} • {drvStateLabel}";
                    BindPooledRow(
                        _activeRowCount++, yCursor, driverRowH,
                        drv.driverName, specSub, "",
                        "ARAÇ\nDEĞİŞTİR", UIPalette.Info, true,
                        new Color(0.87f, 0.96f, 0.92f, 0.97f), false, 0,
                        () => OpenVehiclePicker(capturedDriverId, isSwap: true),
                        "KALDIR", UIPalette.Danger, true,
                        () => OpenUnassignConfirm(capturedDriverId));
                }
                else
                {
                    bool hasPreselectedVehicle = _pendingTargetVehicleSlot >= 0
                        && fleet.OwnedVehicles != null
                        && _pendingTargetVehicleSlot < fleet.OwnedVehicles.Count;
                    Color btnColor = hasPreselectedVehicle ? ColBtnBuy : (hasAvailableVehicle ? ColBtnAssign : UIPalette.Secondary);
                    string assignLabel = hasPreselectedVehicle ? "BU ARACA\nATA" : "ARAÇ ATA";
                    int capturedPreSlot = _pendingTargetVehicleSlot;
                    BindPooledRow(
                        _activeRowCount++, yCursor, driverRowH,
                        drv.driverName, $"{drvSpec} • {drvStateLabel}", "",
                        assignLabel, btnColor, true,
                        new Color(0.96f, 0.97f, 0.99f, 0.97f), false, 0,
                        () =>
                        {
                            if (hasPreselectedVehicle)
                            {
                                _pendingTargetVehicleSlot = -1;
                                if (fleet.TryAssignDriverToVehicle(capturedDriverId, capturedPreSlot, out _, out string msg, notify: true))
                                {
                                    AudioManager.Instance?.PlayPurchaseSuccess();
                                    SaveManager.Instance?.SaveGame();
                                    UIManager.Instance?.ShowToast(string.IsNullOrEmpty(msg) ? "Şoför araca doğrudan atandı!" : msg, isWarning: false);
                                    UIManager.Instance?.RefreshAllUI();
                                }
                                else
                                {
                                    AudioManager.Instance?.PlayCancelOrError();
                                    UIManager.Instance?.ShowToast(string.IsNullOrEmpty(msg) ? "Şoför atanamadı!" : msg, isWarning: true);
                                }
                                RebuildList();
                            }
                            else
                            {
                                OpenVehiclePicker(capturedDriverId, isSwap: false);
                            }
                        });
                }

                yCursor -= (driverRowH + spacing);
            }

            int curPlayerLvl = CourierEmpire.Progression.PlayerLevelSystem.Instance != null
                ? CourierEmpire.Progression.PlayerLevelSystem.Instance.CurrentLevel
                : 1;

            for (int i = 0; i < fleet.AvailableCandidates.Count; i++)
            {
                HiredDriverUnit cand = fleet.AvailableCandidates[i];
                int capturedCandId = cand.driverId;
                if (string.IsNullOrEmpty(cand.uniqueId))
                    cand.uniqueId = System.Guid.NewGuid().ToString("N");
                string capturedUniqueId = cand.uniqueId;
                bool levelLocked = curPlayerLvl < cand.requiredPlayerLevel;
                bool isGemHire = cand.hireGemCost > 0;
                bool canAffordAndSlot = !levelLocked && (isGemHire
                    ? (fleet.HasFreeDriverSlot && EconomyManager.Instance != null && EconomyManager.Instance.CanAffordGems(cand.hireGemCost))
                    : fleet.CanHireDriver(cand.hireCost, out _));
                string btnLabel = levelLocked
                    ? $"Sv.{cand.requiredPlayerLevel}\nGEREKLİ"
                    : (isGemHire ? $"İŞE AL\n{cand.hireGemCost} Elmas" : $"İŞE AL\n₺{cand.hireCost:N0}");
                string subLine = levelLocked
                    ? $"Oyuncu Sv.{cand.requiredPlayerLevel} gerekli (Hız {cand.speedBonus:0.00}x, Gelir {cand.rewardBonus:0.00}x)"
                    : (isGemHire
                        ? $"VIP Elmaslı Şoför (Hız {cand.speedBonus:0.00}x, Gelir {cand.rewardBonus:0.00}x)"
                        : $"İşe Alınabilir Şoför Adayı (Hız {cand.speedBonus:0.00}x, Gelir {cand.rewardBonus:0.00}x)");

                string candSpec = FleetManager.GetDriverSpecialtyLabel(capturedCandId);
                BindPooledRow(
                    _activeRowCount++, yCursor, candRowH,
                    cand.driverName,
                    levelLocked ? $"Uzmanlık: {candSpec} • Sv.{cand.requiredPlayerLevel} gerekli" : $"Uzmanlık: {candSpec}",
                    "",
                    btnLabel, isGemHire ? (canAffordAndSlot ? new Color(0.129f, 0.588f, 0.953f, 1f) : ColBtnDisabled) : (canAffordAndSlot ? ColBtnBuy : ColBtnDisabled),
                    true, isGemHire ? new Color(0.88f, 0.95f, 1f, 0.98f) : new Color(1f, 1f, 1f, 0.96f), true, cand.hireCost,
                    () =>
                    {
                        if (levelLocked)
                        {
                            WarningPopupUI.ShowWarning("Kilitli Şoför", $"Bu şoförü işe almak için Seviye {cand.requiredPlayerLevel} gerekli.");
                            return;
                        }
                        if (isGemHire)
                        {
                            if (!fleet.HasFreeDriverSlot)
                            {
                                WarningPopupUI.ShowWarning("Kadro Dolu", "Yeni şoför almak için önce Depo yükselt.");
                                return;
                            }
                            if (EconomyManager.Instance == null || !EconomyManager.Instance.CanAffordGems(cand.hireGemCost))
                            {
                                WarningPopupUI.ShowWarning("Yetersiz Elmas", $"Bu VIP şoför için {cand.hireGemCost} Elmas gerekli.");
                                return;
                            }
                        }
                        else
                        {
                            ActionCheckResult check = ActionRequirementChecker.CheckHireDriver(cand.hireCost);
                            if (!check.Allowed)
                            {
                                ActionFeedbackManager.ShowBlockedFeedback(check);
                                return;
                            }
                        }
                        if (_hiringInFlightKeys.Contains(capturedUniqueId))
                            return;
                        _hiringInFlightKeys.Add(capturedUniqueId);

                        bool hired = false;
                        try
                        {
                            if (FleetManager.Instance != null)
                                hired = FleetManager.Instance.TryHireCandidateByUniqueId(capturedUniqueId);
                            else
                                Debug.LogWarning("[DriverPoolPanelUI] FleetManager.Instance bulunamadi!");
                        }
                        finally
                        {
                            _hiringInFlightKeys.Remove(capturedUniqueId);
                        }

                        if (hired)
                        {
                            AudioManager.Instance?.PlayPurchaseSuccess();
                            SaveManager.Instance?.SaveGame();
                            UIManager.Instance?.ShowToast($"{cand.driverName} işe alındı! Araç Ata ile araç seçebilirsin.", isWarning: false);
                            RebuildList();
                        }
                        else
                        {
                            Debug.LogWarning($"[DriverPoolPanelUI] Aday işe alınamadı veya zaten alınmış (id={capturedUniqueId}, name={cand.driverName}).");
                            UIManager.Instance?.ShowToast("Bu aday işe alınamadı, liste yenileniyor.", isWarning: true);
                            RebuildList();
                        }
                    });
                yCursor -= (candRowH + spacing);
            }

            return yCursor;
        }

        private void BindPooledRow(
            int index, float yTop, float height,
            string title, string subtitle, string detailLine,
            string btnText, Color btnColor, bool canClick,
            Color rowBg, bool isPurchaseRow, double requiredCost, UnityAction onClick,
            string secondaryBtnText = "", Color? secondaryColor = null, bool secondaryCanClick = false, UnityAction onSecondaryClick = null)
        {
            PooledRow row = GetOrCreateRow(index);

            row.Root.SetActive(true);
            row.Rect.anchoredPosition = new Vector2(0f, yTop);
            row.Rect.sizeDelta = new Vector2(0f, height);
            row.Background.color = rowBg;
            row.Title.text = title;
            row.Subtitle.text = subtitle;

            // Ekran sade kalsin: alt detay satiri gizli, temiz 2 satirli yerlesim
            bool hasDetail = false;
            bool hasSecondary = !string.IsNullOrEmpty(secondaryBtnText);
            float textRightX = hasSecondary ? 0.635f : 0.675f;

            if (hasDetail)
            {
                UIStyleHelper.SetAnchors(row.Title.rectTransform, new Vector2(0.03f, 0.65f), new Vector2(textRightX, 0.95f));
                UIStyleHelper.SetAnchors(row.Subtitle.rectTransform, new Vector2(0.03f, 0.36f), new Vector2(textRightX, 0.64f));
                row.DetailLine.gameObject.SetActive(true);
                row.DetailLine.text = detailLine;
                UIStyleHelper.SetAnchors(row.DetailLine.rectTransform, new Vector2(0.03f, 0.06f), new Vector2(textRightX, 0.35f));
            }
            else
            {
                UIStyleHelper.SetAnchors(row.Title.rectTransform, new Vector2(0.03f, 0.52f), new Vector2(textRightX, 0.94f));
                UIStyleHelper.SetAnchors(row.Subtitle.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(textRightX, 0.50f));
                row.DetailLine.gameObject.SetActive(false);
            }

            if (hasSecondary)
            {
                UIStyleHelper.SetAnchors(row.ActionButton.GetComponent<RectTransform>(), new Vector2(0.65f, 0.12f), new Vector2(0.825f, 0.88f));
                UIStyleHelper.SetAnchors(row.SecondaryButton.GetComponent<RectTransform>(), new Vector2(0.84f, 0.12f), new Vector2(0.985f, 0.88f));
                row.SecondaryButton.gameObject.SetActive(true);
                row.SecondaryButtonLabel.text = secondaryBtnText;
                row.SecondaryButtonImage.color = secondaryColor ?? UIPalette.Danger;
                row.SecondaryButton.interactable = secondaryCanClick;
                row.SecondaryButton.onClick.RemoveAllListeners();
                if (onSecondaryClick != null) row.SecondaryButton.onClick.AddListener(onSecondaryClick);
            }
            else
            {
                UIStyleHelper.SetAnchors(row.ActionButton.GetComponent<RectTransform>(), new Vector2(0.69f, 0.12f), new Vector2(0.98f, 0.88f));
                row.SecondaryButton.onClick.RemoveAllListeners();
                row.SecondaryButton.gameObject.SetActive(false);
            }

            row.ButtonLabel.text = btnText;
            row.ButtonImage.color = btnColor;
            row.ActionButton.interactable = canClick;
            row.IsPurchaseRow = isPurchaseRow;
            row.RequiredCost = requiredCost;

            row.ActionButton.onClick.RemoveAllListeners();
            row.ActionButton.onClick.AddListener(onClick);
        }

        private PooledRow GetOrCreateRow(int index)
        {
            if (index < _rowPool.Count) return _rowPool[index];

            GameObject go = new GameObject($"Row_{index}");
            go.transform.SetParent(contentContainer, false);

            Image bg = go.AddComponent<Image>();
            if (rowSprite != null)
            {
                bg.sprite = rowSprite;
                bg.type = Image.Type.Sliced;
            }
            bg.raycastTarget = false;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.01f, 1f);
            rt.anchorMax = new Vector2(0.99f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);

            Text title = UIStyleHelper.CreateLabel(go.transform, "Title", "", UITypography.CardTitleMin, UITypography.CardTitleMax, UIPalette.TextDark, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.52f), new Vector2(0.65f, 0.94f));
            Text sub = UIStyleHelper.CreateLabel(go.transform, "Sub", "", UITypography.BodyMin, UITypography.BodyMax, UIPalette.TextBody, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(0.65f, 0.50f));
            Text detail = UIStyleHelper.CreateLabel(go.transform, "Detail", "", UITypography.HelperMin, UITypography.HelperMax, UIPalette.PrimaryDark, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.06f), new Vector2(0.65f, 0.34f));
            detail.gameObject.SetActive(false);

            Button btn = UIStyleHelper.CreateButton(go.transform, "Btn_Action", "", ColBtnBuy, rowSprite, new Vector2(0.69f, 0.12f), new Vector2(0.98f, 0.88f), out Text btnLbl, UITypography.ButtonMin, UITypography.ButtonMax);
            Button secBtn = UIStyleHelper.CreateButton(go.transform, "Btn_Secondary", "", UIPalette.Danger, rowSprite, new Vector2(0.84f, 0.12f), new Vector2(0.985f, 0.88f), out Text secLbl, UITypography.ButtonMin, UITypography.ButtonMax);
            secBtn.gameObject.SetActive(false);

            var pooled = new PooledRow
            {
                Root = go,
                Rect = rt,
                Background = bg,
                Title = title,
                Subtitle = sub,
                DetailLine = detail,
                ActionButton = btn,
                ButtonImage = btn.GetComponent<Image>(),
                ButtonLabel = btnLbl,
                SecondaryButton = secBtn,
                SecondaryButtonImage = secBtn.GetComponent<Image>(),
                SecondaryButtonLabel = secLbl
            };
            _rowPool.Add(pooled);
            return pooled;
        }

        #region Arac Secim ve Atama Onay Penceresi

        private void OpenVehiclePicker(int driverId, bool isSwap)
        {
            var fleet = FleetManager.Instance;
            if (fleet == null) return;

            fleet.ValidateFleetConsistency();
            bool actuallyAssigned = fleet.GetAssignedVehicleSlotForDriver(driverId) >= 0;

            ActionCheckResult check = ActionRequirementChecker.CheckAssignDriverToVehicle(driverId);
            if (!check.Allowed)
            {
                UIManager.Instance?.ShowToast("Müsait araç bulunmuyor.", isWarning: true);
                ActionFeedbackManager.ShowBlockedFeedback(check);
                return;
            }

            if (_vehiclePickerRoot == null) BuildVehiclePickerModal();
            if (_vehiclePickerRoot == null) return;

            AudioManager.Instance?.PlayClick();
            _pickerDriverId = driverId;
            _pickerIsSwapMode = isSwap || actuallyAssigned;
            _selectedVehicleSlot = -1;

            RefreshVehiclePicker();
            _vehiclePickerRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_vehiclePickerRoot, 0.16f);
        }

        private void CloseVehiclePicker()
        {
            AudioManager.Instance?.PlayClick();
            if (_vehiclePickerRoot != null)
                UISmoothAnimator.Close(_vehiclePickerRoot, 0.12f);
        }

        private void BuildVehiclePickerModal()
        {
            Transform parentCanvas = UIManager.Instance != null ? UIManager.Instance.transform : transform.root;
            Sprite closeIcon = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;

            Image root = UIStyleHelper.CreatePanel(
                parentCanvas, "Driver_VehiclePicker_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = root.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 72;
            root.gameObject.AddComponent<GraphicRaycaster>();

            Image scrimClose = UIStyleHelper.CreatePanel(
                root.transform, "PickerScrim", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrimClose.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(CloseVehiclePicker);

            Image card = UIStyleHelper.CreatePanel(
                root.transform, "PickerCard", UIPalette.SurfaceCream, rowSprite,
                new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.90f), true);

            Image headerBand = UIStyleHelper.CreatePanel(
                card.transform, "HeaderBand", UIPalette.PrimaryDark, rowSprite,
                new Vector2(0.025f, 0.820f), new Vector2(0.975f, 0.975f), false);

            _pickerTitleText = UIStyleHelper.CreateLabel(
                headerBand.transform, "Title", "ARAÇ SEÇ VE ATA", UITypography.SectionTitleMin, UITypography.SectionTitleMax,
                Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.035f, 0.52f), new Vector2(0.84f, 0.94f));

            _pickerSubtitleText = UIStyleHelper.CreateLabel(
                headerBand.transform, "Sub", "Şoför için müsait bir araç seç", 15, 20,
                new Color(0.88f, 0.99f, 0.97f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.035f, 0.06f), new Vector2(0.84f, 0.50f));

            Button btnClose = UIStyleHelper.CreateIconButton(
                headerBand.transform, "Btn_Close", UIPalette.Danger, rowSprite, closeIcon,
                new Vector2(0.86f, 0.14f), new Vector2(0.97f, 0.86f), 0.24f);
            btnClose.onClick.AddListener(CloseVehiclePicker);

            _pickerScrollContent = UIStyleHelper.CreateScrollView(
                card.transform, "PickerScroll",
                new Vector2(0.03f, 0.16f), new Vector2(0.97f, 0.805f),
                UIPalette.ScrollSoftBg);

            Button btnCancel = UIStyleHelper.CreateButton(
                card.transform, "Btn_Cancel", "VAZGEÇ",
                UIPalette.SlateInactive, rowSprite,
                new Vector2(0.03f, 0.035f), new Vector2(0.36f, 0.135f), out _, UITypography.ButtonMin, UITypography.ButtonMax);
            btnCancel.onClick.AddListener(CloseVehiclePicker);

            _btnConfirmAssign = UIStyleHelper.CreateButton(
                card.transform, "Btn_Confirm", "ATAMAYI ONAYLA",
                UIPalette.Disabled, rowSprite,
                new Vector2(0.39f, 0.035f), new Vector2(0.97f, 0.135f), out _txtConfirmAssignLabel, UITypography.ButtonMin, UITypography.ButtonMax);
            _imgConfirmAssignBg = _btnConfirmAssign.GetComponent<Image>();
            _btnConfirmAssign.onClick.AddListener(HandleConfirmVehicleAssign);

            _vehiclePickerRoot = root.gameObject;
            _vehiclePickerRoot.SetActive(false);
        }

        private void RefreshVehiclePicker()
        {
            var fleet = FleetManager.Instance;
            if (fleet == null || _pickerScrollContent == null) return;

            fleet.ValidateFleetConsistency();
            HiredDriverUnit drv = fleet.GetDriverById(_pickerDriverId);
            int currentSlot = fleet.GetAssignedVehicleSlotForDriver(_pickerDriverId);
            _pickerIsSwapMode = currentSlot >= 0;

            if (_pickerTitleText != null)
                _pickerTitleText.text = _pickerIsSwapMode ? "ARACI DEĞİŞTİR" : "ARAÇ SEÇ VE ATA";
            if (_pickerSubtitleText != null && drv != null)
            {
                string currentVehicleName = currentSlot >= 0 && currentSlot < fleet.OwnedVehicles.Count
                    ? fleet.OwnedVehicles[currentSlot].displayName
                    : "Yok (Boşta)";
                _pickerSubtitleText.text = $"{drv.driverName} (Hız {drv.EffectiveSpeedBonus:0.00}x)  •  Mevcut Araç: {currentVehicleName}";
            }

            // Musait araclari uste, mevcut araci ikinci, diger araclari alta sirala
            var orderedSlots = new List<int>(fleet.OwnedVehicles.Count);
            for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
            {
                if (fleet.IsVehicleAvailableForAssignment(fleet.OwnedVehicles[i]))
                    orderedSlots.Add(i);
            }
            if (currentSlot >= 0 && currentSlot < fleet.OwnedVehicles.Count && !orderedSlots.Contains(currentSlot))
                orderedSlots.Add(currentSlot);
            for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
            {
                if (!orderedSlots.Contains(i))
                    orderedSlots.Add(i);
            }

            if (_selectedVehicleSlot >= 0 && (_selectedVehicleSlot >= fleet.OwnedVehicles.Count || !fleet.IsVehicleAvailableForAssignment(fleet.OwnedVehicles[_selectedVehicleSlot])))
                _selectedVehicleSlot = -1;

            float rowH = 132f;
            float gap = 10f;
            int idx = 0;

            for (int k = 0; k < orderedSlots.Count; k++)
            {
                int slotIdx = orderedSlots[k];
                OwnedVehicleUnit veh = fleet.OwnedVehicles[slotIdx];
                VehicleTierConfig tier = fleet.GetTierConfig(veh.tierIndex);
                VehicleOperationalState vState = fleet.GetVehicleState(veh);
                bool isDriversCurrentVehicle = slotIdx == currentSlot;
                bool available = fleet.IsVehicleAvailableForAssignment(veh);
                bool selected = available && slotIdx == _selectedVehicleSlot;

                VehiclePickerCard card = GetOrCreatePickerCard(idx++);
                card.Root.SetActive(true);
                card.Rect.anchoredPosition = new Vector2(0f, -k * (rowH + gap) - 6f);
                card.Rect.sizeDelta = new Vector2(0f, rowH);

                card.Background.color = selected
                    ? UIPalette.CardMint
                    : (isDriversCurrentVehicle
                        ? new Color(0.89f, 0.95f, 1f, 0.98f)
                        : (available ? Color.white : new Color(0.91f, 0.93f, 0.96f, 0.92f)));

                if (tier != null && tier.previewIcon != null)
                {
                    card.Photo.gameObject.SetActive(true);
                    card.Photo.sprite = tier.previewIcon;
                    card.Photo.color = available || isDriversCurrentVehicle ? Color.white : new Color(0.65f, 0.68f, 0.72f, 0.85f);
                }
                else
                {
                    card.Photo.gameObject.SetActive(false);
                }

                card.Title.text = veh.displayName;
                float spdM = tier != null ? tier.speedMultiplier : 1f;
                float rewM = tier != null ? tier.rewardMultiplier : 1f;
                card.Stats.text = $"Hız: {spdM:0.00}x  •  Kazanç: {rewM:0.00}x  •  Yakıt: %{Mathf.RoundToInt(veh.fuelLevel)}";

                card.BadgeLabel.text = selected
                    ? "SEÇİLİ ✓"
                    : (isDriversCurrentVehicle ? "MEVCUT ARACI" : FleetManager.GetVehicleStateLabel(vState).ToUpperInvariant());
                card.BadgeBg.color = selected
                    ? UIPalette.Success
                    : (isDriversCurrentVehicle
                        ? UIPalette.Info
                        : (available
                            ? UIPalette.Primary
                            : (vState == VehicleOperationalState.Broken ? UIPalette.Danger : (vState == VehicleOperationalState.InMaintenance ? UIPalette.Secondary : UIPalette.SlateInactive))));

                int capturedSlot = slotIdx;
                card.SelectButton.onClick.RemoveAllListeners();
                card.SelectButton.onClick.AddListener(() =>
                {
                    if (available)
                    {
                        AudioManager.Instance?.PlayClick();
                        _selectedVehicleSlot = capturedSlot;
                        RefreshVehiclePicker();
                    }
                    else
                    {
                        AudioManager.Instance?.PlayPenalty();
                        string reason = isDriversCurrentVehicle
                            ? "Şoför şu an zaten bu araçta görevli."
                            : GetUnavailableVehicleReason(veh);
                        UIManager.Instance?.ShowToast(reason, isWarning: true);
                    }
                });
            }

            for (int i = idx; i < _pickerCards.Count; i++)
                _pickerCards[i].Root.SetActive(false);

            _pickerScrollContent.sizeDelta = new Vector2(0f, Mathf.Max(260f, idx * (rowH + gap) + 14f));
            UpdateConfirmAssignButton();
        }

        private static string GetUnavailableVehicleReason(OwnedVehicleUnit veh)
        {
            if (veh == null) return "Müsait araç bulunmuyor.";
            if (veh.isOutOfService) return "Araç arızalı olduğu için atanamıyor.";
            if (veh.isInMaintenance) return "Araç bakımda olduğu için atanamıyor.";
            if (veh.isInCarWash) return "Araç yıkamada olduğu için atanamıyor.";
            if (veh.assignedDriverId >= 0) return "Bu araç zaten başka bir şoföre atanmış.";
            return "Araç şu an kullanılamıyor.";
        }

        private void UpdateConfirmAssignButton()
        {
            if (_btnConfirmAssign == null || _txtConfirmAssignLabel == null) return;

            bool hasSelection = _selectedVehicleSlot >= 0;
            if (_imgConfirmAssignBg != null)
                _imgConfirmAssignBg.color = hasSelection ? UIPalette.Success : UIPalette.Disabled;

            if (hasSelection && FleetManager.Instance != null && _selectedVehicleSlot < FleetManager.Instance.OwnedVehicles.Count)
            {
                string vehName = FleetManager.Instance.OwnedVehicles[_selectedVehicleSlot].displayName;
                _txtConfirmAssignLabel.text = _pickerIsSwapMode ? $"DEĞİŞİMİ ONAYLA ({vehName})" : $"ATAMAYI ONAYLA";
            }
            else
            {
                _txtConfirmAssignLabel.text = "ÖNCE LİSTEDEN ARAÇ SEÇ";
            }
        }

        private void HandleConfirmVehicleAssign()
        {
            var fleet = FleetManager.Instance;
            if (fleet == null) return;

            if (_selectedVehicleSlot < 0)
            {
                AudioManager.Instance?.PlayPenalty();
                UIManager.Instance?.ShowToast("Lütfen listeden müsait bir araç seçin.", isWarning: true);
                return;
            }

            bool actuallyAssigned = fleet.GetAssignedVehicleSlotForDriver(_pickerDriverId) >= 0;
            VehicleAssignmentResult res;
            string msg;
            bool ok = (_pickerIsSwapMode || actuallyAssigned)
                ? fleet.TryChangeDriverVehicle(_pickerDriverId, _selectedVehicleSlot, out res, out msg)
                : fleet.TryAssignDriverToVehicle(_pickerDriverId, _selectedVehicleSlot, out res, out msg, notify: true, allowSwapVehicle: false);

            if (ok)
            {
                AudioManager.Instance?.PlayUpgrade();
                SaveManager.Instance?.SaveGame();
                UIManager.Instance?.ShowToast(msg, isWarning: false);
                if (_vehiclePickerRoot != null) _vehiclePickerRoot.SetActive(false);
                _lastAssignmentSignature = int.MinValue;
                RebuildList();
                Canvas.ForceUpdateCanvases();
                UIManager.Instance?.RefreshAllUI();
            }
            else
            {
                AudioManager.Instance?.PlayPenalty();
                UIManager.Instance?.ShowToast(!string.IsNullOrEmpty(msg) ? msg : "Atama gerçekleştirilemedi.", isWarning: true);
                RefreshVehiclePicker();
            }
        }

        private VehiclePickerCard GetOrCreatePickerCard(int index)
        {
            if (index < _pickerCards.Count) return _pickerCards[index];

            GameObject go = new GameObject($"PickVeh_{index}");
            go.transform.SetParent(_pickerScrollContent, false);

            Image bg = go.AddComponent<Image>();
            if (rowSprite != null) { bg.sprite = rowSprite; bg.type = Image.Type.Sliced; }

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.015f, 1f);
            rt.anchorMax = new Vector2(0.985f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);

            Button selBtn = go.AddComponent<Button>();
            selBtn.targetGraphic = bg;

            Image photo = UIStyleHelper.CreatePanel(go.transform, "Photo", Color.white, null, new Vector2(0.02f, 0.14f), new Vector2(0.16f, 0.86f), false);
            photo.preserveAspect = true;

            Text title = UIStyleHelper.CreateLabel(go.transform, "Title", "", UITypography.CardTitleMin, UITypography.CardTitleMax, UIPalette.TextDark, TextAnchor.MiddleLeft,
                new Vector2(0.18f, 0.50f), new Vector2(0.68f, 0.92f));
            Text stats = UIStyleHelper.CreateLabel(go.transform, "Stats", "", UITypography.HelperMin, UITypography.HelperMax, UIPalette.TextBody, TextAnchor.MiddleLeft,
                new Vector2(0.18f, 0.08f), new Vector2(0.68f, 0.48f));

            Image badgeBg = UIStyleHelper.CreatePanel(go.transform, "Badge", UIPalette.Primary, rowSprite, new Vector2(0.70f, 0.22f), new Vector2(0.97f, 0.78f), false);
            Text badgeLbl = UIStyleHelper.CreateLabel(badgeBg.transform, "Lbl", "MÜSAİT", UITypography.ButtonMin, UITypography.ButtonMax, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));

            var card = new VehiclePickerCard
            {
                Root = go,
                Rect = rt,
                Background = bg,
                Photo = photo,
                Title = title,
                Stats = stats,
                BadgeBg = badgeBg,
                BadgeLabel = badgeLbl,
                SelectButton = selBtn
            };
            _pickerCards.Add(card);
            return card;
        }

        private void OpenUnassignConfirm(int driverId)
        {
            var fleet = FleetManager.Instance;
            if (fleet == null) return;
            int slot = fleet.GetAssignedVehicleSlotForDriver(driverId);
            HiredDriverUnit drv = fleet.GetDriverById(driverId);
            if (drv == null || slot < 0 || slot >= fleet.OwnedVehicles.Count)
                return;

            if (_unassignConfirmRoot == null) BuildUnassignConfirmModal();
            if (_unassignConfirmRoot == null) return;

            AudioManager.Instance?.PlayClick();
            _unassignTargetDriverId = driverId;
            OwnedVehicleUnit veh = fleet.OwnedVehicles[slot];
            if (_txtUnassignMessage != null)
            {
                _txtUnassignMessage.text =
                    $"<b>{drv.driverName}</b> şoförünün <b>{veh.displayName}</b> aracındaki atamasını kaldırmak istiyor musun?\n\n" +
                    "Araç tekrar Müsait, şoför ise Boşta durumuna geçecektir.";
            }

            _unassignConfirmRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_unassignConfirmRoot, 0.14f);
        }

        private void BuildUnassignConfirmModal()
        {
            Transform parentCanvas = UIManager.Instance != null ? UIManager.Instance.transform : transform.root;

            Image root = UIStyleHelper.CreatePanel(
                parentCanvas, "Unassign_Confirm_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = root.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 74;
            root.gameObject.AddComponent<GraphicRaycaster>();

            Image scrimClose = UIStyleHelper.CreatePanel(
                root.transform, "UnassignScrim", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrimClose.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); UISmoothAnimator.Close(_unassignConfirmRoot, 0.11f); });

            Image card = UIStyleHelper.CreatePanel(
                root.transform, "ConfirmCard", UIPalette.SurfaceCream, rowSprite,
                new Vector2(0.08f, 0.33f), new Vector2(0.92f, 0.67f), true);

            Image ribbon = UIStyleHelper.CreatePanel(
                card.transform, "Ribbon", UIPalette.Danger, rowSprite,
                new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.95f), false);
            UIStyleHelper.CreateLabel(ribbon.transform, "Title", "ATAMAYI KALDIR?", UITypography.ScreenTitleMin, UITypography.ScreenTitleMax,
                Color.white, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));

            _txtUnassignMessage = UIStyleHelper.CreateLabel(
                card.transform, "Desc", "", UITypography.BodyMin, UITypography.BodyMax,
                UIPalette.TextDark, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.70f));

            Button btnCancel = UIStyleHelper.CreateButton(
                card.transform, "Btn_Cancel", "VAZGEÇ", UIPalette.SlateInactive, rowSprite,
                new Vector2(0.05f, 0.05f), new Vector2(0.46f, 0.22f), out _, UITypography.ButtonMin, UITypography.ButtonMax);
            btnCancel.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); UISmoothAnimator.Close(_unassignConfirmRoot, 0.11f); });

            Button btnConfirm = UIStyleHelper.CreateButton(
                card.transform, "Btn_Confirm", "EVET, KALDIR", UIPalette.Danger, rowSprite,
                new Vector2(0.54f, 0.05f), new Vector2(0.95f, 0.22f), out _, UITypography.ButtonMin, UITypography.ButtonMax);
            btnConfirm.onClick.AddListener(() =>
            {
                if (FleetManager.Instance != null && FleetManager.Instance.TryUnassignDriver(_unassignTargetDriverId, out string msg))
                {
                    AudioManager.Instance?.PlayClick();
                    SaveManager.Instance?.SaveGame();
                    UIManager.Instance?.ShowToast(msg, isWarning: false);
                    _lastAssignmentSignature = int.MinValue;
                    RebuildList();
                    Canvas.ForceUpdateCanvases();
                    UIManager.Instance?.RefreshAllUI();
                }
                UISmoothAnimator.Close(_unassignConfirmRoot, 0.11f);
            });

            _unassignConfirmRoot = root.gameObject;
            _unassignConfirmRoot.SetActive(false);
        }

        #endregion
    }
}
