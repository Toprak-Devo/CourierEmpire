using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression.Unlocks;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.UI
{
    [Serializable]
    public class VehicleSlotUI
    {
        public Image cardBackground;
        public Image vehiclePhoto;
        public Text titleText;
        public Text statsText;
        public Button actionButton;
        public Text actionButtonText;
    }

    public class VehicleGalleryModal : MonoBehaviour
    {
        public static VehicleGalleryModal Instance { get; private set; }

        [Header("Modal ve Baslik")]
        public GameObject modalOverlay;
        public Button btnCloseGallery;
        public Text txtHeaderLevelInfo;

        [Header("5+ Arac Karti Slotu")]
        public List<VehicleSlotUI> vehicleSlots = new List<VehicleSlotUI>();

        private bool _slotsExpandedToSeven;
        private RectTransform _galleryScrollContent;

        // Ust koyu lacivert ozet bandi + Bina Yukseltme butonu (Oto Yikama & Atolye ile ayni duzen)
        private Text _txtHeaderSummary;
        private Button _btnHeaderUpgrade;
        private Image _imgHeaderUpgradeBg;
        private Text _txtHeaderUpgradeLabel;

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
            if (btnCloseGallery != null)
                btnCloseGallery.onClick.AddListener(HandleCloseClicked);

            EnsureAllTierSlotsExist();

            for (int i = 0; i < vehicleSlots.Count; i++)
            {
                int index = i;
                if (vehicleSlots[i].actionButton != null)
                {
                    vehicleSlots[i].actionButton.onClick.RemoveAllListeners();
                    vehicleSlots[i].actionButton.onClick.AddListener(() => OnSlotClicked(index));
                }
            }

            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += HandleFleetOrMoneyChanged;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;

            if (modalOverlay != null)
                modalOverlay.SetActive(false);
        }

        private void EnsureAllTierSlotsExist()
        {
            if (_slotsExpandedToSeven || vehicleSlots == null || vehicleSlots.Count == 0) return;
            var fleet = FleetManager.Instance;
            int targetCount = fleet != null && fleet.VehicleTiers != null ? fleet.VehicleTiers.Count : 7;
            if (vehicleSlots[0] == null || vehicleSlots[0].cardBackground == null) return;

            Transform firstCard = vehicleSlots[0].cardBackground.transform;
            Transform originalParent = firstCard.parent;
            if (originalParent == null) return;

            // Ortak modern mavi baslik (diger ekranlarla ayni)
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;
            ModernModalTheme.ApplyUniformShell(
                originalParent, "ARAÇ GALERİSİ & SATIN AL", "Yeni araç sınıfları ve yükseltme", "truck", closeSpr, CloseGallery);

            // Ust ozet bandi + sagda yesil "BINA Lv.X" butonu (Oto Yikama & Atolye ile ayni tasarim)
            if (originalParent.Find("Gallery_SummaryUpgradeBar") == null)
            {
                Image sumBar = UIStyleHelper.CreatePanel(
                    originalParent, "Gallery_SummaryUpgradeBar", ModernPalette.HeaderNavy, UIKenneySkin.ButtonFlat,
                    new Vector2(0.02f, 0.770f), new Vector2(0.98f, 0.862f), false);
                sumBar.pixelsPerUnitMultiplier = 2.0f;
                ModernUIKit.AddSoftShadow(sumBar.gameObject, -2.5f);

                _txtHeaderSummary = UIStyleHelper.CreateLabel(
                    sumBar.transform, "SummaryTxt", "Bina Sv.1 • Filo: 1/1",
                    14, 18, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.025f, 0.08f), new Vector2(0.665f, 0.92f), UIFontWeight.SemiBold);

                _btnHeaderUpgrade = ModernUIKit.CreateModernButton(
                    sumBar.transform, "BtnHeaderGalleryUpgrade", "BİNA Lv.2\n(₺2.200)",
                    ModernButtonVariant.Repair,
                    new Vector2(0.680f, 0.12f), new Vector2(0.980f, 0.88f),
                    out _txtHeaderUpgradeLabel, null, true, 13, 17);
                _imgHeaderUpgradeBg = _btnHeaderUpgrade.GetComponent<Image>();
                _btnHeaderUpgrade.onClick.AddListener(HandleUpgradeGalleryClicked);
            }

            // Mevcut 5 karti kaydirilabilir bir ScrollView icerisine al ve 6. ile 7. tasimacilik turlerini olustur
            _galleryScrollContent = UIStyleHelper.CreateScrollView(
                originalParent, "Gallery_TierScroll",
                new Vector2(0.02f, 0.025f), new Vector2(0.98f, 0.758f),
                new Color(0f, 0f, 0f, 0f));

            GameObject templateObj = firstCard.gameObject;
            while (vehicleSlots.Count < targetCount)
            {
                GameObject cloneObj = Instantiate(templateObj, _galleryScrollContent, false);
                cloneObj.name = $"Vehicle_Slot_Extra_{vehicleSlots.Count + 1}";

                // Sablon icindeki Image/Text/Button bilesenlerini eslestir
                Image cardImg = cloneObj.GetComponent<Image>();
                Image[] imgs = cloneObj.GetComponentsInChildren<Image>(true);
                Image photoImg = null;
                for (int j = 0; j < imgs.Length; j++)
                {
                    if (imgs[j] != cardImg && imgs[j].GetComponent<Button>() == null)
                    {
                        photoImg = imgs[j];
                        break;
                    }
                }

                Button actBtn = cloneObj.GetComponentInChildren<Button>(true);
                Text btnTxt = actBtn != null ? actBtn.GetComponentInChildren<Text>(true) : null;
                Text[] texts = cloneObj.GetComponentsInChildren<Text>(true);
                Text titleTxt = null;
                Text statsTxt = null;
                for (int j = 0; j < texts.Length; j++)
                {
                    if (texts[j] == btnTxt) continue;
                    if (titleTxt == null) titleTxt = texts[j];
                    else if (statsTxt == null) statsTxt = texts[j];
                }

                int clonedIndex = vehicleSlots.Count;
                if (actBtn != null)
                {
                    actBtn.onClick.RemoveAllListeners();
                    actBtn.onClick.AddListener(() => OnSlotClicked(clonedIndex));
                }

                vehicleSlots.Add(new VehicleSlotUI
                {
                    cardBackground = cardImg,
                    vehiclePhoto = photoImg,
                    titleText = titleTxt,
                    statsText = statsTxt,
                    actionButton = actBtn,
                    actionButtonText = btnTxt
                });
            }

            // Tum 11 karti (7 normal + 4 elmas arac) seviye sirasinda tek sutunda dikey diz
            int[] displayOrder = { 0, 1, 2, 7, 5, 8, 3, 9, 4, 10, 6 };
            float y = -8f;
            float rowH = 164f;
            float gap = 12f;

            for (int ord = 0; ord < displayOrder.Length; ord++)
            {
                int slotIdx = displayOrder[ord];
                if (slotIdx < 0 || slotIdx >= vehicleSlots.Count) continue;
                var s = vehicleSlots[slotIdx];
                if (s == null || s.cardBackground == null) continue;

                RectTransform rt = s.cardBackground.GetComponent<RectTransform>();
                rt.SetParent(_galleryScrollContent, false);
                rt.anchorMin = new Vector2(0.015f, 1f);
                rt.anchorMax = new Vector2(0.985f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(0f, rowH);
                y -= (rowH + gap);

                if (s.statsText != null)
                {
                    s.statsText.resizeTextForBestFit = true;
                    s.statsText.resizeTextMinSize = 14;
                    s.statsText.resizeTextMaxSize = 19;
                    s.statsText.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
            }

            _galleryScrollContent.sizeDelta = new Vector2(0f, Mathf.Abs(y) + 16f);
            _slotsExpandedToSeven = true;
        }

        private void OnDestroy()
        {
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= HandleFleetOrMoneyChanged;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
            if (Instance == this) Instance = null;
        }

        private void HandleCloseClicked()
        {
            AudioManager.Instance?.PlayClick();
            CloseGallery();
        }

        private void HandleUpgradeGalleryClicked()
        {
            ActionCheckResult check = ActionRequirementChecker.CheckUpgradeGallery();
            if (!check.Allowed)
            {
                ActionFeedbackManager.ShowBlockedFeedback(check);
                return;
            }
            var fleet = FleetManager.Instance;
            if (fleet != null && fleet.TryUpgradeGallery())
            {
                AudioManager.Instance?.PlayUpgrade();
                SaveManager.Instance?.SaveGame();
                UIManager.Instance?.ShowInfoToast($"Oto Galeri Sv.{fleet.GalleryLevel} oldu!");
                RefreshGallery();
            }
        }

        private void HandleMoneyChanged(double _)
        {
            if (modalOverlay != null && modalOverlay.activeInHierarchy)
                RefreshGallery();
        }

        private void HandleFleetOrMoneyChanged()
        {
            if (modalOverlay != null && modalOverlay.activeInHierarchy)
                RefreshGallery();
        }

        public void OpenGallery()
        {
            if (modalOverlay == null) return;

            if (UnlockService.Instance != null && !UnlockService.Instance.IsUnlocked("feat_vehicle_gallery"))
            {
                UnlockFeedbackUI.Instance?.ShowLockedDetail("feat_vehicle_gallery");
                return;
            }

            ActionCheckResult access = ActionRequirementChecker.CheckOpenGallery();
            if (!access.Allowed)
            {
                ActionFeedbackManager.ShowBlockedFeedback(access);
                return;
            }

            modalOverlay.transform.SetAsLastSibling();

            Canvas overrideCanvas = modalOverlay.GetComponent<Canvas>();
            if (overrideCanvas == null)
                overrideCanvas = modalOverlay.AddComponent<Canvas>();
            overrideCanvas.overrideSorting = true;
            overrideCanvas.sortingOrder = 50;

            if (modalOverlay.GetComponent<GraphicRaycaster>() == null)
                modalOverlay.AddComponent<GraphicRaycaster>();

            RefreshGallery();
            UISmoothAnimator.Open(modalOverlay, 0.18f);
        }

        public void CloseGallery()
        {
            if (modalOverlay != null)
                UISmoothAnimator.Close(modalOverlay, 0.12f);
        }

        private void OnSlotClicked(int tierIndex)
        {
            var fleet = FleetManager.Instance;
            if (fleet == null) return;

            ActionCheckResult check = ActionRequirementChecker.CheckBuyVehicle(tierIndex);
            if (!check.Allowed)
            {
                ActionFeedbackManager.ShowBlockedFeedback(check);
                return;
            }

            if (fleet.TrySelectOrUnlockTier(tierIndex))
            {
                AudioManager.Instance?.PlayUpgrade();
                SaveManager.Instance?.SaveGame();
                UIManager.Instance?.ShowToast("Araç satın alındı! Garajda müsait olarak bekliyor.", isWarning: false);
                RefreshGallery();
            }
        }

        public void RefreshGallery()
        {
            var fleet = FleetManager.Instance;
            if (fleet == null) return;

            if (txtHeaderLevelInfo != null)
            {
                int avail = fleet.GetAvailableVehicleCount();
                txtHeaderLevelInfo.text =
                    $"GALERİ Lv.{fleet.GalleryLevel}  |  FİLO: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots} (Müsait: {avail})";
            }

            if (_txtHeaderSummary != null)
            {
                int avail = fleet.GetAvailableVehicleCount();
                _txtHeaderSummary.text =
                    $"Bina Sv.{fleet.GalleryLevel} • Filo: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots} (Müsait: {avail})\n" +
                    $"• Yükseltme ile yeni araç sınıflarının kilidi açılır";
            }
            if (_btnHeaderUpgrade != null && _txtHeaderUpgradeLabel != null)
            {
                int maxGalLvl = fleet.VehicleTiers != null && fleet.VehicleTiers.Count > 0 ? fleet.VehicleTiers.Count : 5;
                bool isMaxGal = fleet.GalleryLevel >= maxGalLvl;
                bool canUpGal = fleet.CanUpgradeGallery(out _);
                double galCost = fleet.GetGalleryUpgradeCost();

                _btnHeaderUpgrade.interactable = !isMaxGal;
                _txtHeaderUpgradeLabel.text = isMaxGal
                    ? "MAX\nSEVİYE"
                    : $"BİNA Lv.{fleet.GalleryLevel + 1}\n(₺{galCost:N0})";
                _txtHeaderUpgradeLabel.color = isMaxGal ? ModernPalette.TextMuted : Color.white;
                if (_imgHeaderUpgradeBg != null)
                {
                    _imgHeaderUpgradeBg.color = isMaxGal
                        ? ModernPalette.DisabledGray
                        : (canUpGal ? ModernPalette.RepairGreen : UIPalette.SlateInactive);
                }
            }

            var tiers = fleet.VehicleTiers;
            for (int i = 0; i < vehicleSlots.Count; i++)
            {
                var slot = vehicleSlots[i];
                if (i >= tiers.Count) continue;

                VehicleTierConfig cfg = tiers[i];
                bool unlocked = fleet.IsTierUnlocked(i);
                bool canBuy = fleet.CanUnlockOrSelectTier(i, out string statusLabel);
                int reqPlayerLvl = fleet.GetRequiredPlayerLevelForTier(i);

                int ownedCount = 0;
                for (int v = 0; v < fleet.OwnedVehicles.Count; v++)
                {
                    if (fleet.OwnedVehicles[v].tierIndex == i) ownedCount++;
                }

                if (slot.vehiclePhoto != null && cfg.previewIcon != null)
                {
                    slot.vehiclePhoto.sprite = cfg.previewIcon;
                    slot.vehiclePhoto.preserveAspect = true;
                    slot.vehiclePhoto.color = unlocked ? Color.white : new Color(0.55f, 0.58f, 0.64f, 0.85f);
                }

                if (slot.titleText != null)
                {
                    int reqGalLvl = fleet.GetRequiredGalleryLevelForTier(i);
                    slot.titleText.text = unlocked
                        ? $"{cfg.tierName}  [Garajda: {ownedCount}]"
                        : $"{cfg.tierName}  (Sv.{reqPlayerLvl} / Galeri Lv.{reqGalLvl})";
                }

                if (slot.statsText != null)
                {
                    string fuelInfo = cfg.fuelTankLitres <= 0.1f
                        ? "Yakıt: Yok (Elektrikli/Pedal)"
                        : $"Depo: {cfg.fuelTankLitres:0}L ({cfg.fuelConsumptionPerKm:0.0}L/km)";
                    slot.statsText.text =
                        $"Hız: {cfg.speedMultiplier:0.00}x  •  Kazanç: {cfg.rewardMultiplier:0.00}x  •  Kapasite: {cfg.cargoCapacityKg:N0} kg\n" +
                        $"{fuelInfo}  •  Bakım: ₺{cfg.maintenanceCostPerMinute:N0}/dk  •  {cfg.usageAreaTR}";
                }

                bool isFleetFull = unlocked && fleet.TotalOwnedVehicles >= fleet.MaxVehicleSlots;
                bool isGemTier = cfg.gemCost > 0;

                if (slot.actionButton != null)
                {
                    slot.actionButton.interactable = true;
                    Image btnImg = slot.actionButton.GetComponent<Image>();
                    if (btnImg != null)
                    {
                        btnImg.color = isFleetFull
                            ? UIPalette.Secondary
                            : (canBuy
                                ? (isGemTier ? ModernPalette.UpgradeBlue : (unlocked ? UIPalette.Primary : UIPalette.Secondary))
                                : UIPalette.Disabled);
                    }
                }

                if (slot.actionButtonText != null)
                    slot.actionButtonText.text = isFleetFull ? "FİLO DOLU\nFİLO YÜKSELT >" : statusLabel;

                if (slot.cardBackground != null)
                {
                    slot.cardBackground.color = unlocked
                        ? UIPalette.SlateDark
                        : new Color(0.16f, 0.21f, 0.29f, 0.92f);
                }
            }
        }
    }
}
