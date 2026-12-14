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
            public Button ActionButton;
            public Image ButtonImage;
            public Text ButtonLabel;
            public double RequiredCost;
            public bool IsPurchaseRow;
        }

        [SerializeField] private Text timerHeaderText = null;
        [SerializeField] private RectTransform contentContainer = null;
        [SerializeField] private Sprite rowSprite = null;

        private readonly List<PooledRow> _rowPool = new List<PooledRow>(16);
        private int _activeRowCount;
        private int _lastDisplayedSecond = -1;
        private int _lastCandidateCount = -1;
        private int _lastAvailableVehicles = -1;
        private int _lastIdleDrivers = -1;
        private bool _showingManagersTab;
        private bool _subChromeBuilt;

        private Button _btnTabDrivers;
        private Image _imgTabDrivers;
        private Button _btnTabManagers;
        private Image _imgTabManagers;
        private Button _btnInstantRefresh;

        private static readonly Color ColTabActive = UIPalette.Primary;
        private static readonly Color ColTabInactive = UIPalette.SlateInactive;
        private static readonly Color ColBtnBuy = UIPalette.Secondary;
        private static readonly Color ColBtnAssign = UIPalette.Primary;
        private static readonly Color ColBtnDone = UIPalette.Success;
        private static readonly Color ColBtnDisabled = UIPalette.Disabled;

        public void Bind(Text timerTxt, RectTransform contentRoot, Sprite pillSprite)
        {
            timerHeaderText = timerTxt;
            contentContainer = contentRoot;
            rowSprite = pillSprite;
        }

        private void Awake()
        {
            EnsureSubChrome();
        }

        private void OnEnable()
        {
            EnsureSubChrome();

            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += RebuildList;
            if (OperationsManager.Instance != null)
                OperationsManager.Instance.OnOperationsChanged += RebuildList;
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
                EconomyManager.Instance.OnUpgradesChanged += UpdateRefreshButtonState;
            }

            _lastDisplayedSecond = -1;
            RebuildList();
            UpdateRefreshButtonState();
        }

        private void OnDisable()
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
        }

        private void EnsureSubChrome()
        {
            if (_subChromeBuilt) return;
            _subChromeBuilt = true;

            if (timerHeaderText != null)
            {
                UIStyleHelper.SetAnchors(timerHeaderText.GetComponent<RectTransform>(), new Vector2(0.03f, 0.69f), new Vector2(0.64f, 0.79f));
                timerHeaderText.alignment = TextAnchor.MiddleLeft;
                timerHeaderText.raycastTarget = false;
            }

            _btnInstantRefresh = UIStyleHelper.CreateButton(
                transform, "Btn_Gem_Refresh_Pool", $"YENİLE ({FleetManager.INSTANT_REFRESH_GEM_COST} Elmas)",
                UIPalette.Gem, rowSprite,
                new Vector2(0.66f, 0.69f), new Vector2(0.97f, 0.79f), out _, 14, 20);
            _btnInstantRefresh.onClick.AddListener(HandleInstantRefreshClicked);

            _btnTabDrivers = UIStyleHelper.CreateButton(
                transform, "SubTab_Drivers", "ŞOFÖRLER", ColTabActive, rowSprite,
                new Vector2(0.03f, 0.58f), new Vector2(0.49f, 0.67f), out _, 15, 22);
            _imgTabDrivers = _btnTabDrivers.GetComponent<Image>();
            _btnTabDrivers.onClick.AddListener(() => SetSubTab(false));

            _btnTabManagers = UIStyleHelper.CreateButton(
                transform, "SubTab_Managers", "YÖNETİCİLER", ColTabInactive, rowSprite,
                new Vector2(0.51f, 0.58f), new Vector2(0.97f, 0.67f), out _, 15, 22);
            _imgTabManagers = _btnTabManagers.GetComponent<Image>();
            _btnTabManagers.onClick.AddListener(() => SetSubTab(true));

            Transform scrollTr = transform.Find("Driver_ScrollView");
            if (scrollTr != null)
            {
                UIStyleHelper.SetAnchors(scrollTr.GetComponent<RectTransform>(), new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.56f));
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

                bool canAfford = eco.CanAfford(row.RequiredCost);
                if (row.ActionButton.interactable != canAfford)
                {
                    row.ActionButton.interactable = canAfford;
                    row.ButtonImage.color = canAfford ? ColBtnBuy : ColBtnDisabled;
                }
            }
        }

        private void Update()
        {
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

            int totalSecs = Mathf.CeilToInt(fleet.TimeUntilNextDriverRefresh);
            int candCount = fleet.AvailableCandidates.Count;
            int availVeh = fleet.GetAvailableVehicleCount();
            int idleDrv = fleet.GetIdleDriverCount();
            if (totalSecs != _lastDisplayedSecond || candCount != _lastCandidateCount ||
                availVeh != _lastAvailableVehicles || idleDrv != _lastIdleDrivers)
            {
                _lastDisplayedSecond = totalSecs;
                _lastCandidateCount = candCount;
                _lastAvailableVehicles = availVeh;
                _lastIdleDrivers = idleDrv;
                timerHeaderText.text = $"Müsait Araç: {availVeh} • Boşta: {idleDrv}  |  Aday: {candCount} ({totalSecs / 60:00}:{totalSecs % 60:00})";
            }
        }

        public void RebuildList()
        {
            if (contentContainer == null) return;

            float rowHeight = 116f;
            float spacing = 10f;
            _activeRowCount = 0;

            if (_showingManagersTab) PopulateManagers(rowHeight, spacing);
            else PopulateDrivers(rowHeight, spacing);

            for (int i = _activeRowCount; i < _rowPool.Count; i++)
            {
                if (_rowPool[i].Root.activeSelf)
                    _rowPool[i].Root.SetActive(false);
            }

            contentContainer.sizeDelta = new Vector2(0f, Mathf.Max(260f, _activeRowCount * (rowHeight + spacing) + 14f));
        }

        private void PopulateManagers(float rowHeight, float spacing)
        {
            var ops = OperationsManager.Instance;
            var eco = EconomyManager.Instance;
            if (ops == null) return;

            for (int i = 0; i < ops.Managers.Count; i++)
            {
                int capturedIndex = i;
                ManagerCardData mgr = ops.Managers[i];
                bool hired = mgr.isHired;
                bool canAfford = !hired && eco != null && eco.CanAfford(mgr.hireCost);

                BindPooledRow(
                    _activeRowCount++, rowHeight, spacing,
                    mgr.titleTR, mgr.descTR,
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
            }
        }

        private void PopulateDrivers(float rowHeight, float spacing)
        {
            var fleet = FleetManager.Instance;
            var eco = EconomyManager.Instance;
            if (fleet == null) return;

            int availableVehicleCount = fleet.GetAvailableVehicleCount();
            bool hasAvailableVehicle = availableVehicleCount > 0;

            for (int i = 0; i < fleet.HiredDrivers.Count; i++)
            {
                HiredDriverUnit drv = fleet.HiredDrivers[i];
                int capturedDriverId = drv.driverId;

                bool onVehicle = drv.assignedVehicleSlot >= 0 && drv.assignedVehicleSlot < fleet.OwnedVehicles.Count;
                bool inCarWash = drv.IsAssignedToCarWash;

                string status;
                if (onVehicle)
                {
                    var assignedVeh = fleet.OwnedVehicles[drv.assignedVehicleSlot];
                    string vehStateTag = assignedVeh.isOutOfService
                        ? " (Arızalı)"
                        : (assignedVeh.isInCarWash ? " (Yıkamada)" : "");
                    status = $"Araçta: {assignedVeh.displayName}{vehStateTag}";
                }
                else if (inCarWash)
                {
                    status = $"Oto Yıkamada (Peron #{drv.assignedCarWashBayId} • Sv.{drv.staffLevel})";
                }
                else
                {
                    status = hasAvailableVehicle
                        ? $"Boşta • {availableVehicleCount} Müsait Araç Hazır"
                        : "Boşta • Uygun Araç Bekliyor";
                }

                bool canTapAssign = !onVehicle && !inCarWash;
                string btnLabel = onVehicle ? "ARAÇTA" : (inCarWash ? "YIKAMADA" : "ARAÇ ATA");
                Color btnColor = onVehicle
                    ? ColBtnDone
                    : (inCarWash
                        ? new Color(0.14f, 0.56f, 0.86f, 1f)
                        : (hasAvailableVehicle ? ColBtnAssign : new Color(0.84f, 0.48f, 0.14f, 1f)));

                BindPooledRow(
                    _activeRowCount++, rowHeight, spacing,
                    $"{drv.driverName} ({drv.specialtyLabel})", status, btnLabel, btnColor,
                    canTapAssign,
                    new Color(0.86f, 0.96f, 0.91f, 0.97f), false, 0,
                    () =>
                    {
                        if (FleetManager.Instance == null) return;

                        if (FleetManager.Instance.TryAssignHiredDriverToEmptyVehicle(
                            capturedDriverId, out VehicleAssignmentResult assignResult, out string msg))
                        {
                            AudioManager.Instance?.PlayClick();
                            SaveManager.Instance?.SaveGame();
                            RebuildList();
                        }
                        else
                        {
                            AudioManager.Instance?.PlayPenalty();
                            string toastMsg = assignResult == VehicleAssignmentResult.NoAvailableVehicle
                                ? "Yeterli araç yok!"
                                : (!string.IsNullOrEmpty(msg) ? msg : "Yeterli araç yok!");
                            UIManager.Instance?.ShowToast(toastMsg, isWarning: true);
                        }
                    });
            }

            for (int i = 0; i < fleet.AvailableCandidates.Count; i++)
            {
                HiredDriverUnit cand = fleet.AvailableCandidates[i];
                int capturedCandId = cand.driverId;
                bool canAfford = eco != null && eco.CanAfford(cand.hireCost);

                BindPooledRow(
                    _activeRowCount++, rowHeight, spacing,
                    $"{cand.driverName} ({cand.specialtyLabel})", "İşe Alınabilir Aday",
                    $"İŞE AL\n₺{cand.hireCost:N0}", canAfford ? ColBtnBuy : ColBtnDisabled,
                    canAfford, new Color(1f, 1f, 1f, 0.96f), true, cand.hireCost,
                    () =>
                    {
                        if (FleetManager.Instance != null && FleetManager.Instance.TryHireCandidateById(capturedCandId))
                        {
                            AudioManager.Instance?.PlayUpgrade();
                            SaveManager.Instance?.SaveGame();
                            RebuildList();
                        }
                    });
            }
        }

        private void BindPooledRow(
            int index, float height, float spacing,
            string title, string subtitle, string btnText, Color btnColor,
            bool canClick, Color rowBg, bool isPurchaseRow, double requiredCost, UnityAction onClick)
        {
            PooledRow row = GetOrCreateRow(index);
            float yTop = -index * (height + spacing) - 6f;

            row.Root.SetActive(true);
            row.Rect.anchoredPosition = new Vector2(0f, yTop);
            row.Rect.sizeDelta = new Vector2(0f, height);
            row.Background.color = rowBg;
            row.Title.text = title;
            row.Subtitle.text = subtitle;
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

            Text title = UIStyleHelper.CreateLabel(go.transform, "Title", "", 20, 27, UIPalette.TextDark, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.50f), new Vector2(0.65f, 0.94f));
            Text sub = UIStyleHelper.CreateLabel(go.transform, "Sub", "", 16, 22, UIPalette.TextBody, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(0.65f, 0.48f));
            Button btn = UIStyleHelper.CreateButton(go.transform, "Btn_Action", "", ColBtnBuy, rowSprite, new Vector2(0.67f, 0.10f), new Vector2(0.98f, 0.90f), out Text btnLbl, 17, 24);

            var pooled = new PooledRow
            {
                Root = go,
                Rect = rt,
                Background = bg,
                Title = title,
                Subtitle = sub,
                ActionButton = btn,
                ButtonImage = btn.GetComponent<Image>(),
                ButtonLabel = btnLbl
            };
            _rowPool.Add(pooled);
            return pooled;
        }
    }
}
