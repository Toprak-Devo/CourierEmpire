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
                originalParent, "ARAÇ SATIN AL", "Yeni araç sınıfları ve şirket seçimi", "fast", closeSpr, CloseGallery);

            // Ust ozet bandi + sagda yesil "BINA Lv.X" butonu (Oto Yikama & Atolye ile ayni tasarim)
            if (originalParent.Find("Gallery_SummaryUpgradeBar") == null)
            {
                Image sumBar = UIStyleHelper.CreatePanel(
                    originalParent, "Gallery_SummaryUpgradeBar", ModernPalette.HeaderNavy, UIKenneySkin.ButtonFlat,
                    new Vector2(0.02f, 0.785f), new Vector2(0.98f, 0.870f), false);
                sumBar.pixelsPerUnitMultiplier = 2.0f;
                ModernUIKit.AddSoftShadow(sumBar.gameObject, -2.5f);

                _txtHeaderSummary = UIStyleHelper.CreateLabel(
                    sumBar.transform, "SummaryTxt", "Bina Sv.1 • Filo: 1/1",
                    14, 18, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.025f, 0.08f), new Vector2(0.665f, 0.92f), UIFontWeight.Regular);

                _btnHeaderUpgrade = ModernUIKit.CreateModernButton(
                    sumBar.transform, "BtnHeaderGalleryUpgrade", "BİNA Lv.2\n(₺2.200)",
                    ModernButtonVariant.Repair,
                    new Vector2(0.680f, 0.12f), new Vector2(0.980f, 0.88f),
                    out _txtHeaderUpgradeLabel, null, true, 13, 17);
                _imgHeaderUpgradeBg = _btnHeaderUpgrade.GetComponent<Image>();
                _btnHeaderUpgrade.onClick.AddListener(HandleUpgradeGalleryClicked);
            }

            // Satin alinan aracin eklenecegi Lojistik Sirket secici satiri
            BuildGalleryCompanySelector(originalParent);

            // Mevcut 5 karti kaydirilabilir bir ScrollView icerisine al ve ekstra kademeleri olustur
            _galleryScrollContent = UIStyleHelper.CreateScrollView(
                originalParent, "Gallery_TierScroll",
                new Vector2(0.02f, 0.020f), new Vector2(0.98f, 0.708f),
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

            // Tum 14 karti (10 normal + 4 elmas arac) seviye sirasinda modern yuvarlatilmis kartlarla diz
            int[] displayOrder = { 0, 1, 11, 2, 7, 5, 12, 8, 3, 9, 4, 13, 10, 6 };
            float y = -10f;
            float rowH = 236f;
            float gap = 14f;
            Sprite smoothSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : UIKenneySkin.CardSurface;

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

                // Yumusak kose yuvarlama + modern mavi kart
                if (smoothSpr != null) { s.cardBackground.sprite = smoothSpr; s.cardBackground.type = Image.Type.Sliced; }
                s.cardBackground.pixelsPerUnitMultiplier = 0.85f;
                s.cardBackground.color = ModernPalette.CardWhite;
                ModernUIKit.AddSoftShadow(s.cardBackground.gameObject, -2.5f);

                // Modern arac fotograf cercevesi (tum kartlarda tek tip sabit olcu)
                if (s.vehiclePhoto != null)
                {
                    s.vehiclePhoto.preserveAspect = true;
                    RectTransform prt = s.vehiclePhoto.rectTransform;
                    Transform existingFrame = s.cardBackground.transform.Find("PhotoFrame");
                    if (existingFrame == null)
                    {
                        Image frame = UIStyleHelper.CreatePanel(
                            s.cardBackground.transform, "PhotoFrame", ModernPalette.HeaderNavy, smoothSpr,
                            new Vector2(0.025f, 0.12f), new Vector2(0.245f, 0.88f), false);
                        frame.pixelsPerUnitMultiplier = 1.0f;
                        frame.transform.SetSiblingIndex(0);
                        existingFrame = frame.transform;
                    }
                    else
                    {
                        UIStyleHelper.SetAnchors(existingFrame.GetComponent<RectTransform>(),
                            new Vector2(0.025f, 0.12f), new Vector2(0.245f, 0.88f));
                    }
                    if (prt.parent != existingFrame) prt.SetParent(existingFrame, false);
                    UIStyleHelper.SetAnchors(prt, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
                }

                if (s.titleText != null)
                {
                    UIStyleHelper.SetAnchors(s.titleText.GetComponent<RectTransform>(),
                        new Vector2(0.275f, 0.54f), new Vector2(0.665f, 0.90f));
                    s.titleText.alignment = TextAnchor.MiddleLeft;
                    s.titleText.color = DesignSystem.ColorTokens.Text.Primary; // #1F2937
                    s.titleText.font = UITheme.FontSemiBold;
                    s.titleText.resizeTextForBestFit = true;
                    s.titleText.resizeTextMinSize = 16;
                    s.titleText.resizeTextMaxSize = 24;
                }

                if (s.statsText != null)
                {
                    UIStyleHelper.SetAnchors(s.statsText.GetComponent<RectTransform>(),
                        new Vector2(0.275f, 0.12f), new Vector2(0.665f, 0.52f));
                    s.statsText.alignment = TextAnchor.MiddleLeft;
                    s.statsText.color = DesignSystem.ColorTokens.Text.Secondary; // #64748B
                    s.statsText.font = UITheme.FontRegular; // Rakamlarda sade okunakli Regular
                    s.statsText.resizeTextForBestFit = true;
                    s.statsText.resizeTextMinSize = 13;
                    s.statsText.resizeTextMaxSize = 18;
                    s.statsText.horizontalOverflow = HorizontalWrapMode.Wrap;
                }

                if (s.actionButton != null)
                {
                    UIStyleHelper.SetAnchors(s.actionButton.GetComponent<RectTransform>(),
                        new Vector2(0.685f, 0.20f), new Vector2(0.970f, 0.80f));
                    Image bImg = s.actionButton.GetComponent<Image>();
                    if (bImg != null && smoothSpr != null)
                    {
                        bImg.sprite = smoothSpr;
                        bImg.type = Image.Type.Sliced;
                        bImg.pixelsPerUnitMultiplier = 0.95f;
                    }
                }
                if (s.actionButtonText != null)
                {
                    UIStyleHelper.SetAnchors(s.actionButtonText.GetComponent<RectTransform>(),
                        new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
                    s.actionButtonText.alignment = TextAnchor.MiddleCenter;
                    s.actionButtonText.font = UITheme.FontRegular;
                    s.actionButtonText.resizeTextForBestFit = true;
                    s.actionButtonText.resizeTextMinSize = 13;
                    s.actionButtonText.resizeTextMaxSize = 18;
                    s.actionButtonText.color = new Color(1f, 1f, 0.941f, 1f);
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
                CloseGallery();
                CourierEmpire.Progression.MapManager.FocusAndAnimateBusinessInWorld("biz_vehicle_gallery");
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
            RefreshGalleryCompanySelector();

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
                    string idealCargo = Delivery.DeliveryManager.GetIdealCargoLabelForTier(i);
                    string fuelInfo = cfg.fuelTankLitres <= 0.1f
                        ? "Elektrikli"
                        : $"{cfg.fuelTankLitres:0}L";
                    slot.statsText.text =
                        $"İdeal: {idealCargo}  •  Hız: {cfg.speedMultiplier:0.00}x  •  Kazanç: {cfg.rewardMultiplier:0.00}x\n" +
                        $"Yakıt: {fuelInfo}";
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

        private Transform _companySelectorRow;

        private void BuildGalleryCompanySelector(Transform parent)
        {
            if (parent == null || parent.Find("Gallery_CompanySelector") != null) return;
            GameObject row = new GameObject("Gallery_CompanySelector", typeof(RectTransform));
            row.transform.SetParent(parent, false);
            RectTransform rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 0.720f);
            rt.anchorMax = new Vector2(0.98f, 0.774f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            HorizontalLayoutGroup hl = row.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 6f;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = true;
            hl.childForceExpandHeight = true;
            _companySelectorRow = row.transform;
            RefreshGalleryCompanySelector();
        }

        private void RefreshGalleryCompanySelector()
        {
            if (_companySelectorRow == null) return;
            for (int i = _companySelectorRow.childCount - 1; i >= 0; i--)
                Destroy(_companySelectorRow.GetChild(i).gameObject);

            var fleet = FleetManager.Instance;
            var regMgr = Regions.RegionManager.Instance;
            if (fleet == null || regMgr == null || regMgr.Regions == null) return;

            string activeCompId = string.IsNullOrEmpty(fleet.ActivePurchaseCompanyId) ? "reg_kucuk_mahalle" : fleet.ActivePurchaseCompanyId;
            for (int i = 0; i < regMgr.Regions.Count; i++)
            {
                var r = regMgr.Regions[i];
                if (r == null || !r.isUnlocked) continue;
                string compId = r.regionId;
                bool selected = compId == activeCompId;
                string shortName = string.IsNullOrEmpty(r.regionName) ? $"Şirket {i + 1}" : r.regionName.Split(' ')[0];

                Color bg = selected ? new Color(0.129f, 0.588f, 0.953f, 1f) : new Color(0.106f, 0.212f, 0.365f, 0.95f);
                Image chip = UIStyleHelper.CreatePanel(_companySelectorRow, $"Comp_{compId}", bg, UIKenneySkin.ButtonFlat, Vector2.zero, Vector2.one, true);
                chip.pixelsPerUnitMultiplier = 1.2f;
                UIStyleHelper.CreateLabel(chip.transform, "Lbl", $"{shortName} Lojistik", 17, 22, new Color(1f, 1f, 0.941f, 1f),
                    TextAnchor.MiddleCenter, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), UIFontWeight.Regular);

                Button btn = chip.gameObject.AddComponent<Button>();
                btn.targetGraphic = chip;
                btn.onClick.AddListener(() =>
                {
                    Audio.AudioManager.Instance?.PlayClick();
                    if (FleetManager.Instance != null)
                        FleetManager.Instance.ActivePurchaseCompanyId = compId;
                    RefreshGalleryCompanySelector();
                });
            }
        }
    }
}
