using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Economy;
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

        private void BuildLayout()
        {
            // Panel basligi (diger tum alt panellerle birebir ayni hizada)
            UIStyleHelper.CreateLabel(
                transform, "Header", "OTO YIKAMA İŞLETMESİ", 24, 34,
                UIPalette.TextDark, TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.86f), new Vector2(0.86f, 0.97f));

            Image topBand = UIStyleHelper.CreatePanel(
                transform, "SummaryBand", UIPalette.SlateDark, _cardSprite,
                new Vector2(0.03f, 0.72f), new Vector2(0.97f, 0.85f), false);

            _txtSummaryLine = UIStyleHelper.CreateLabel(
                topBand.transform, "SummaryTxt", "Oto Yıkama Sv.1", 17, 24,
                Color.white, TextAnchor.MiddleLeft, new Vector2(0.04f, 0.06f), new Vector2(0.62f, 0.94f));

            _btnUpgradeBuilding = UIStyleHelper.CreateButton(
                topBand.transform, "Btn_UpgradeBuilding", "BİNA YÜKSELT", ColGreen, _cardSprite,
                new Vector2(0.64f, 0.12f), new Vector2(0.97f, 0.88f), out _txtUpgradeBuilding, 17, 23);
            _imgUpgradeBuildingBg = _btnUpgradeBuilding.GetComponent<Image>();
            _btnUpgradeBuilding.onClick.AddListener(HandleUpgradeBuildingClicked);

            _btnTabBays = UIStyleHelper.CreateButton(
                transform, "Sub_Bays", "PERONLAR", ColSubActive, _cardSprite,
                new Vector2(0.03f, 0.60f), new Vector2(0.335f, 0.70f), out _, 18, 24);
            _imgTabBays = _btnTabBays.GetComponent<Image>();
            _btnTabBays.onClick.AddListener(() => SwitchSubView(SubView.Bays));

            _btnTabQueue = UIStyleHelper.CreateButton(
                transform, "Sub_Queue", "KUYRUK", ColSubInactive, _cardSprite,
                new Vector2(0.348f, 0.60f), new Vector2(0.652f, 0.70f), out _, 18, 24);
            _imgTabQueue = _btnTabQueue.GetComponent<Image>();
            _btnTabQueue.onClick.AddListener(() => SwitchSubView(SubView.Queue));

            _btnTabMgmt = UIStyleHelper.CreateButton(
                transform, "Sub_Mgmt", "YÖNETİM", ColSubInactive, _cardSprite,
                new Vector2(0.665f, 0.60f), new Vector2(0.97f, 0.70f), out _, 18, 24);
            _imgTabMgmt = _btnTabMgmt.GetComponent<Image>();
            _btnTabMgmt.onClick.AddListener(() => SwitchSubView(SubView.Management));

            _scrollContent = UIStyleHelper.CreateScrollView(
                transform, "CarWash_ScrollView", new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.58f),
                UIPalette.ScrollSoftBg);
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
            if (CarWashManager.Instance != null && CarWashManager.Instance.TryUpgradeBuilding())
            {
                SaveManager.Instance?.SaveGame();
                RefreshAll();
            }
        }

        public void RefreshAll()
        {
            var cw = CarWashManager.Instance;
            if (!_built || cw == null) return;

            if (_txtSummaryLine != null)
            {
                _txtSummaryLine.text =
                    $"Bina Sv.{cw.BuildingLevel} • Peron: {cw.ActiveWashingBayCount}/{cw.TotalBayCount} (Kap: {cw.MaxBayCapacity})\n" +
                    $"Personel: {cw.StaffedBayCount}/{cw.TotalBayCount} • Kuyruk: {cw.WashQueue.Count}";
            }

            if (_btnUpgradeBuilding != null && _txtUpgradeBuilding != null)
            {
                bool canUp = cw.CanUpgradeBuilding(out string reason);
                _btnUpgradeBuilding.interactable = canUp;
                _txtUpgradeBuilding.text = reason;
                if (_imgUpgradeBuildingBg != null) _imgUpgradeBuildingBg.color = canUp ? ColGreen : ColDisabled;
            }

            if (_imgTabBays != null) _imgTabBays.color = _activeSubView == SubView.Bays ? ColSubActive : ColSubInactive;
            if (_imgTabQueue != null) _imgTabQueue.color = _activeSubView == SubView.Queue ? ColSubActive : ColSubInactive;
            if (_imgTabMgmt != null) _imgTabMgmt.color = _activeSubView == SubView.Management ? ColSubActive : ColSubInactive;

            _activeCardCount = 0;
            float rowH = _activeSubView == SubView.Bays ? 216f : 144f;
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

                HiredDriverUnit staff = (bay.assignedStaffId >= 0 && fleet != null) ? fleet.GetDriverById(bay.assignedStaffId) : null;
                OwnedVehicleUnit veh = (!string.IsNullOrEmpty(bay.washingVehicleUnitId) && fleet != null) ? fleet.GetVehicleByUnitId(bay.washingVehicleUnitId) : null;

                string staffLabel = staff != null ? $"{staff.driverName} (Sv.{staff.staffLevel})" : "Personel Yok!";
                string title = $"Peron #{bay.bayId} (Sv.{bay.level}) • {staffLabel}";
                string sub = veh != null ? $"Araç: {veh.displayName}" : GetBayStateLabel(bay, veh);

                bool canUpgrade = cw.CanUpgradeBay(bay.bayId, out string upText);
                Color bg = bay.state == CarWashBayState.Washing
                    ? new Color(0.84f, 0.95f, 0.99f, 0.97f)
                    : (staff == null ? new Color(0.99f, 0.91f, 0.88f, 0.97f) : new Color(0.95f, 0.97f, 0.99f, 0.97f));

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
                    upText, canUpgrade ? ColGreen : ColDisabled, canUpgrade,
                    () => { if (CarWashManager.Instance.TryUpgradeBay(capturedBayId)) { SaveManager.Instance?.SaveGame(); RefreshAll(); } },
                    staff != null ? "PERSONEL\nDEĞİŞTİR" : "PERSONEL\nATA", staff != null ? ColBlue : ColOrange, true,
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
                bool canSend = veh.dirtiness >= 5f;

                BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                    new Color(0.95f, 0.98f, 0.96f, 0.97f), tier != null ? tier.previewIcon : null,
                    veh.displayName, $"Kirlilik: %{Mathf.RoundToInt(veh.dirtiness)}",
                    true, veh.dirtiness / 100f, $"%{Mathf.RoundToInt(veh.dirtiness)} Kirli",
                    canSend ? "YIKAMAYA\nGÖNDER" : "TEMİZ", canSend ? ColBlue : ColDisabled, canSend,
                    () => { if (CarWashManager.Instance.TryEnqueueVehicle(capturedId, true)) { AudioManager.Instance?.PlayClick(); SaveManager.Instance?.SaveGame(); RefreshAll(); } },
                    "", ColDisabled, false, null);
            }
        }

        private void PopulateManagement(float rowH, float gap)
        {
            var cw = CarWashManager.Instance;
            var fleet = FleetManager.Instance;
            string prioLabel = cw.QueuePriorityMode == WashQueuePriority.Fifo ? "FIFO" : (cw.QueuePriorityMode == WashQueuePriority.HighestDirtFirst ? "En Kirli" : "Üst Sınıf");

            BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                new Color(0.91f, 0.96f, 1f, 0.97f), null,
                $"Otomatik Yıkama: {(cw.AutoWashEnabled ? "AÇIK" : "KAPALI")} • Eşik: %{Mathf.RoundToInt(cw.AutoWashThreshold)}",
                "Kapatıldığında devam eden yıkamalar bozulmaz.",
                false, 0f, "",
                cw.AutoWashEnabled ? "OTO: AÇIK" : "OTO: KAPALI", cw.AutoWashEnabled ? ColGreen : ColRed, true,
                () => { AudioManager.Instance?.PlayClick(); cw.SetAutoWashEnabled(!cw.AutoWashEnabled); SaveManager.Instance?.SaveGame(); },
                $"EŞİK\n%{Mathf.RoundToInt(cw.AutoWashThreshold)}", ColBlue, true,
                () => { AudioManager.Instance?.PlayClick(); float n = cw.AutoWashThreshold >= 85f ? 50f : (cw.AutoWashThreshold < 65f ? 65f : (cw.AutoWashThreshold < 75f ? 75f : 85f)); cw.SetAutoWashThreshold(n); SaveManager.Instance?.SaveGame(); });

            double salaryPerMin = cw.StaffedBayCount * cw.Config.staffSalaryPerMinute;
            BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                new Color(0.98f, 0.96f, 0.90f, 0.97f), null,
                $"Giderler | Yıkama: {cw.TotalWashesCompleted} • Öncelik: {prioLabel}",
                $"Sarf: ₺{cw.Config.washCostPerVehicle:N0}/araç • Maaş: ₺{salaryPerMin:N0}/dk • Top: ₺{cw.TotalOperatingExpenses:N0}",
                false, 0f, "",
                $"ÖNCELİK\n{prioLabel}", ColPurple, true,
                () => { AudioManager.Instance?.PlayClick(); cw.SetQueuePriorityMode((WashQueuePriority)(((int)cw.QueuePriorityMode + 1) % 3)); SaveManager.Instance?.SaveGame(); },
                "", ColDisabled, false, null);

            if (fleet == null) return;
            for (int i = 0; i < fleet.HiredDrivers.Count; i++)
            {
                HiredDriverUnit staff = fleet.HiredDrivers[i];
                int capturedStaffId = staff.driverId;
                float eff = CarWashCalculator.GetStaffEfficiency(staff.staffLevel, cw.Config);
                bool canUp = cw.CanUpgradeStaff(staff.driverId, out string upLabel);

                BindCard(_cardPool, _scrollContent, _activeCardCount++, rowH, gap,
                    staff.IsAssignedToCarWash ? new Color(0.86f, 0.97f, 0.91f, 0.97f) : new Color(0.96f, 0.96f, 0.98f, 0.97f), null,
                    $"{staff.driverName} • Sv.{staff.staffLevel} ({eff:0.00}x)",
                    staff.IsAssignedToCarWash ? $"Peron #{staff.assignedCarWashBayId} Personeli" : (staff.IsAssignedToVehicle ? "Araçta Şoför" : "Boşta"),
                    false, 0f, "",
                    upLabel, canUp ? ColOrange : ColDisabled, canUp,
                    () => { if (CarWashManager.Instance.TryUpgradeStaff(capturedStaffId)) { SaveManager.Instance?.SaveGame(); RefreshAll(); } },
                    "", ColDisabled, false, null);
            }
        }

        private void OpenStaffPicker(int bayId)
        {
            AudioManager.Instance?.PlayClick();
            _pickerTargetBayId = bayId;
            if (_txtStaffPickerTitle != null) _txtStaffPickerTitle.text = $"PERON #{bayId} — PERSONEL SEÇ";
            _staffPickerOverlay.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_staffPickerOverlay, 0.16f);
            RefreshStaffPicker();
        }

        private void RefreshStaffPicker()
        {
            var cw = CarWashManager.Instance;
            var fleet = FleetManager.Instance;
            if (cw == null || fleet == null || _staffPickerContent == null) return;

            CarWashBayData targetBay = cw.GetBay(_pickerTargetBayId);
            if (targetBay == null) return;

            int count = 0;
            float rowH = 112f;
            float gap = 10f;

            if (targetBay.assignedStaffId >= 0)
            {
                HiredDriverUnit curr = fleet.GetDriverById(targetBay.assignedStaffId);
                BindCard(_pickerPool, _staffPickerContent, count++, rowH, gap,
                    new Color(0.99f, 0.90f, 0.90f, 0.97f), null,
                    $"Mevcut: {(curr != null ? curr.driverName : "Personel")} (Sv.{(curr != null ? curr.staffLevel : 1)})",
                    "Aktif yıkama ilerlemesi korunur.", false, 0f, "",
                    "GÖREVDEN\nAL", ColRed, true,
                    () => { CarWashManager.Instance.UnassignStaffFromBay(_pickerTargetBayId); AudioManager.Instance?.PlayClick(); SaveManager.Instance?.SaveGame(); _staffPickerOverlay.SetActive(false); },
                    "", ColDisabled, false, null);
            }

            for (int i = 0; i < fleet.HiredDrivers.Count; i++)
            {
                HiredDriverUnit drv = fleet.HiredDrivers[i];
                int capturedDrvId = drv.driverId;
                bool alreadyHere = drv.assignedCarWashBayId == _pickerTargetBayId;

                BindCard(_pickerPool, _staffPickerContent, count++, rowH, gap,
                    alreadyHere ? new Color(0.84f, 0.96f, 0.89f, 0.97f) : new Color(0.96f, 0.97f, 0.99f, 0.97f), null,
                    $"{drv.driverName} • Sv.{drv.staffLevel}",
                    alreadyHere ? "Bu peronda" : (drv.IsAssignedToCarWash ? $"Peron #{drv.assignedCarWashBayId}'de" : (drv.IsAssignedToVehicle ? "Araçta Şoför" : "Boşta")),
                    false, 0f, "",
                    alreadyHere ? "SEÇİLİ" : "PERONA\nATA", alreadyHere ? ColGreen : ColBlue, !alreadyHere,
                    () => { if (CarWashManager.Instance.AssignStaffToBay(capturedDrvId, _pickerTargetBayId)) { AudioManager.Instance?.PlayClick(); SaveManager.Instance?.SaveGame(); _staffPickerOverlay.SetActive(false); } },
                    "", ColDisabled, false, null);
            }

            for (int i = count; i < _pickerPool.Count; i++) _pickerPool[i].Root.SetActive(false);
            _staffPickerContent.sizeDelta = new Vector2(0f, Mathf.Max(220f, count * (rowH + gap) + 12f));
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

            Text title = UIStyleHelper.CreateLabel(go.transform, "Title", "", 19, 26, UIPalette.TextDark, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.62f), new Vector2(0.57f, 0.95f));
            Text sub = UIStyleHelper.CreateLabel(go.transform, "Sub", "", 15, 21, UIPalette.TextBody, TextAnchor.MiddleLeft, new Vector2(0.03f, 0.34f), new Vector2(0.57f, 0.62f));

            Image barBg = UIStyleHelper.CreatePanel(go.transform, "ProgBg", UIPalette.SlateDark, _cardSprite, new Vector2(0.03f, 0.08f), new Vector2(0.57f, 0.32f), false);
            Image barFill = UIStyleHelper.CreatePanel(barBg.transform, "ProgFill", UIPalette.PrimaryLight, _cardSprite, Vector2.zero, new Vector2(0.2f, 1f), false);
            Text barLbl = UIStyleHelper.CreateLabel(barBg.transform, "ProgLbl", "", 14, 19, Color.white, TextAnchor.MiddleCenter, new Vector2(0.02f, 0f), new Vector2(0.98f, 1f));

            // Buyutulmus Tahmini / Kalan Sure Hero Alani (Peronlar icin belirgin gorsel hiyerarsi)
            Image heroBg = UIStyleHelper.CreatePanel(go.transform, "TimeHeroBg", UIPalette.SlateDark, _cardSprite, new Vector2(0.03f, 0.06f), new Vector2(0.575f, 0.54f), false);
            Image heroFill = UIStyleHelper.CreatePanel(heroBg.transform, "TimeHeroFill", UIPalette.PrimaryLight, null, Vector2.zero, new Vector2(1f, 0.16f), false);
            Text heroHeader = UIStyleHelper.CreateLabel(
                heroBg.transform, "TimeHeroHeader", "TAHMİNİ SÜRE", 13, 17,
                new Color(0.76f, 0.96f, 0.94f, 0.96f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.96f));
            Text heroVal = UIStyleHelper.CreateLabel(
                heroBg.transform, "TimeHeroValue", "05:00", 26, 36,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.15f), new Vector2(0.96f, 0.66f));
            heroBg.gameObject.SetActive(false);

            Button pBtn = UIStyleHelper.CreateButton(go.transform, "Btn_Primary", "", ColGreen, _cardSprite, new Vector2(0.59f, 0.10f), new Vector2(0.78f, 0.90f), out Text pLbl, 16, 22);
            Button sBtn = UIStyleHelper.CreateButton(go.transform, "Btn_Secondary", "", ColBlue, _cardSprite, new Vector2(0.80f, 0.10f), new Vector2(0.98f, 0.90f), out Text sLbl, 16, 22);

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
