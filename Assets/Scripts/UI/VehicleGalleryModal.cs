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

        private enum GalleryFilterMode { All = 0, Electric = 1, Gem = 2 }
        private enum GallerySortMode { Tier = 0, Speed = 1, Reward = 2 }
        private GalleryFilterMode _filterMode = GalleryFilterMode.All;
        private GallerySortMode _sortMode = GallerySortMode.Tier;
        private readonly List<int> _displaySlotOrder = new List<int>(16);
        private Button[] _filterButtons;
        private Image[] _filterBgs;
        private Text[] _filterLabels;
        private Text _txtSortLabel;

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

            // Ortak modern mavi baslik (diger ekranlarla ayni temizlik, ardindan referans gorunumune tam uyarlama)
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;
            ModernModalTheme.ApplyUniformShell(
                originalParent, "ARAÇ SATIN AL", "Yeni araç sınıfları ve şirket seçimi", "fast", closeSpr, CloseGallery);

            // Tam ekran ferah arka plan ve kenar-kenara yerlesim (referans gorsel ile birebir)
            RectTransform cardParentRt = originalParent.GetComponent<RectTransform>();
            if (cardParentRt != null)
                ResetRect(cardParentRt, Vector2.zero, Vector2.one);

            Image modalBgImg = originalParent.GetComponent<Image>();
            if (modalBgImg != null)
            {
                modalBgImg.sprite = null;
                modalBgImg.type = Image.Type.Simple;
                modalBgImg.color = new Color(0.922f, 0.941f, 0.961f, 1f); // #EBF0F5
            }

            // Ust lacivert basligi tam genislige ve daha derin lacivert tona cek
            Transform hdrTr = originalParent.Find("Uniform_ModalHeader");
            if (hdrTr != null)
            {
                ResetRect(hdrTr.GetComponent<RectTransform>(), new Vector2(0f, 0.890f), new Vector2(1f, 1f));
                Image hdrBg = hdrTr.GetComponent<Image>();
                if (hdrBg != null)
                {
                    hdrBg.sprite = null;
                    hdrBg.type = Image.Type.Simple;
                    hdrBg.color = new Color(0.110f, 0.239f, 0.408f, 1f); // #1C3D68
                }
                Shadow hdrSh = hdrTr.GetComponent<Shadow>();
                if (hdrSh != null)
                {
                    hdrSh.effectColor = new Color(0.05f, 0.11f, 0.20f, 0.28f);
                    hdrSh.effectDistance = new Vector2(0f, -4f);
                }

                Transform iconChip = hdrTr.Find("IconChip");
                if (iconChip != null)
                {
                    ResetRect(iconChip.GetComponent<RectTransform>(), new Vector2(0.025f, 0.18f), new Vector2(0.130f, 0.82f));
                    Image chipImg = iconChip.GetComponent<Image>();
                    if (chipImg != null) chipImg.color = new Color(0.149f, 0.294f, 0.478f, 1f); // #264B7A
                }

                Transform titleTr = hdrTr.Find("Title");
                if (titleTr != null)
                {
                    ResetRect(titleTr.GetComponent<RectTransform>(), new Vector2(0.155f, 0.45f), new Vector2(0.83f, 0.90f));
                    Text ht = titleTr.GetComponent<Text>();
                    if (ht != null)
                    {
                        ht.font = UITheme.FontBold;
                        ht.fontStyle = FontStyle.Bold;
                        ht.fontSize = 48;
                        ht.resizeTextForBestFit = true;
                        ht.resizeTextMinSize = 32;
                        ht.resizeTextMaxSize = 52;
                        ht.color = Color.white;
                    }
                }

                Transform subTr = hdrTr.Find("Sub");
                if (subTr != null)
                {
                    ResetRect(subTr.GetComponent<RectTransform>(), new Vector2(0.155f, 0.12f), new Vector2(0.83f, 0.44f));
                    Text st = subTr.GetComponent<Text>();
                    if (st != null)
                    {
                        st.font = UITheme.FontRegular;
                        st.fontSize = 27;
                        st.resizeTextForBestFit = true;
                        st.resizeTextMinSize = 18;
                        st.resizeTextMaxSize = 28;
                        st.color = new Color(0.765f, 0.835f, 0.910f, 1f); // #C3D5E8
                    }
                }

                Transform closeTr = hdrTr.Find("BtnClose");
                if (closeTr != null)
                {
                    ResetRect(closeTr.GetComponent<RectTransform>(), new Vector2(0.862f, 0.19f), new Vector2(0.972f, 0.81f));
                    Image cbImg = closeTr.GetComponent<Image>();
                    if (cbImg != null)
                    {
                        cbImg.color = new Color(0.871f, 0.259f, 0.259f, 1f); // #DE4242
                        cbImg.pixelsPerUnitMultiplier = 1.1f;
                    }
                }
            }

            // Ust ozet bandi + sagda "BINA Lv.X" butonu (referans ile birebir oran/renk)
            if (originalParent.Find("Gallery_SummaryUpgradeBar") == null)
            {
                Image sumBar = UIStyleHelper.CreatePanel(
                    originalParent, "Gallery_SummaryUpgradeBar",
                    new Color(0.169f, 0.286f, 0.431f, 1f), // #2B496E
                    UIKenneySkin.ButtonFlat,
                    new Vector2(0.008f, 0.790f), new Vector2(0.992f, 0.880f), false);
                sumBar.pixelsPerUnitMultiplier = 1.6f;
                ModernUIKit.AddSoftShadow(sumBar.gameObject, -3f);

                _txtHeaderSummary = UIStyleHelper.CreateLabel(
                    sumBar.transform, "SummaryTxt", "Bina Sv.1 • Filo: 1/1",
                    20, 32, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.030f, 0.10f), new Vector2(0.672f, 0.90f), UIFontWeight.SemiBold);
                _txtHeaderSummary.supportRichText = true;
                _txtHeaderSummary.lineSpacing = 1.28f;
                _txtHeaderSummary.resizeTextMaxSize = 36;
                _txtHeaderSummary.resizeTextMinSize = 22;

                _btnHeaderUpgrade = ModernUIKit.CreateModernButton(
                    sumBar.transform, "BtnHeaderGalleryUpgrade", "<b>BİNA Lv.2</b>\n(₺2.200)",
                    ModernButtonVariant.Secondary,
                    new Vector2(0.688f, 0.14f), new Vector2(0.974f, 0.86f),
                    out _txtHeaderUpgradeLabel, null, true, 18, 28);
                _imgHeaderUpgradeBg = _btnHeaderUpgrade.GetComponent<Image>();
                if (_imgHeaderUpgradeBg != null)
                {
                    _imgHeaderUpgradeBg.color = new Color(0.243f, 0.365f, 0.510f, 1f); // #3E5D82
                    _imgHeaderUpgradeBg.pixelsPerUnitMultiplier = 1.1f;
                }
                Outline upOut = _btnHeaderUpgrade.gameObject.AddComponent<Outline>();
                upOut.effectColor = new Color(0.45f, 0.58f, 0.73f, 0.75f);
                upOut.effectDistance = new Vector2(1.5f, -1.5f);
                if (_txtHeaderUpgradeLabel != null)
                {
                    _txtHeaderUpgradeLabel.color = Color.white;
                    _txtHeaderUpgradeLabel.supportRichText = true;
                    _txtHeaderUpgradeLabel.lineSpacing = 1.18f;
                    _txtHeaderUpgradeLabel.resizeTextMinSize = 20;
                    _txtHeaderUpgradeLabel.resizeTextMaxSize = 32;
                }
                _btnHeaderUpgrade.onClick.AddListener(HandleUpgradeGalleryClicked);
            }

            // Satin alinan aracin eklenecegi Lojistik Sirket secici satiri
            BuildGalleryCompanySelector(originalParent);

            // Filtre & Siralama satiri (Tumu | Elektrikli | Elmas | Sirala)
            BuildGalleryFilterSortBar(originalParent);

            // Mevcut kartlari kaydirilabilir temiz bir ScrollView icerisine al
            _galleryScrollContent = UIStyleHelper.CreateScrollView(
                originalParent, "Gallery_TierScroll",
                new Vector2(0f, 0f), new Vector2(1f, 0.668f),
                new Color(0.922f, 0.941f, 0.961f, 1f)); // #EBF0F5

            // Eski sahne sablon kartlarini tamamen gizle (sifir offset/scale artigi!)
            for (int old = 0; old < vehicleSlots.Count; old++)
            {
                if (vehicleSlots[old] != null && vehicleSlots[old].cardBackground != null)
                    vehicleSlots[old].cardBackground.gameObject.SetActive(false);
            }
            vehicleSlots.Clear();

            // Tum 15 karti sifirdan temiz kodla olustur (referanstaki gibi 4 buyuk, ferah kart ekranda!)
            Sprite flatSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : UIKenneySkin.CardSurface;
            int[] displayOrder = { 0, 1, 11, 2, 7, 5, 12, 8, 3, 9, 4, 13, 10, 14, 6 };

            for (int i = 0; i < targetCount; i++)
                vehicleSlots.Add(null);

            float y = -20f;
            float rowH = 294f;
            float gap = 22f;

            _displaySlotOrder.Clear();
            for (int ord = 0; ord < displayOrder.Length; ord++)
            {
                int slotIdx = displayOrder[ord];
                if (slotIdx < 0 || slotIdx >= targetCount) continue;
                _displaySlotOrder.Add(slotIdx);
                int capturedIdx = slotIdx;

                GameObject cardGo = new GameObject($"Vehicle_CleanCard_{slotIdx}", typeof(RectTransform), typeof(Image));
                cardGo.transform.SetParent(_galleryScrollContent, false);
                RectTransform rt = cardGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.020f, 1f);
                rt.anchorMax = new Vector2(0.980f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(0f, rowH);
                rt.localScale = Vector3.one;
                y -= (rowH + gap);

                Image cardImg = cardGo.GetComponent<Image>();
                if (flatSpr != null) { cardImg.sprite = flatSpr; cardImg.type = Image.Type.Sliced; }
                cardImg.pixelsPerUnitMultiplier = 0.90f;
                cardImg.color = new Color(0.953f, 0.965f, 0.980f, 1f); // #F3F6FA

                Outline cardOut = cardGo.AddComponent<Outline>();
                cardOut.effectColor = new Color(0.620f, 0.698f, 0.776f, 0.55f); // #9EB2C6
                cardOut.effectDistance = new Vector2(1.25f, -1.25f);

                Shadow cardSh = cardGo.AddComponent<Shadow>();
                cardSh.effectColor = new Color(0.06f, 0.11f, 0.18f, 0.09f);
                cardSh.effectDistance = new Vector2(0f, -4f);

                // Sol: Buyuk kare yuvarlatilmis PhotoFrame + ortali arac gorseli
                Image frameImg = UIStyleHelper.CreatePanel(
                    cardGo.transform, "PhotoFrame", new Color(0.969f, 0.969f, 0.949f, 1f), flatSpr,
                    new Vector2(0.022f, 0.10f), new Vector2(0.242f, 0.90f), false);
                frameImg.pixelsPerUnitMultiplier = 1.25f;
                Outline frameOut = frameImg.gameObject.AddComponent<Outline>();
                frameOut.effectColor = new Color(0.827f, 0.863f, 0.902f, 0.75f); // #D3DCE6
                frameOut.effectDistance = new Vector2(1f, -1f);

                GameObject photoGo = new GameObject("Photo", typeof(RectTransform), typeof(Image));
                photoGo.transform.SetParent(frameImg.transform, false);
                Image photoImg = photoGo.GetComponent<Image>();
                photoImg.preserveAspect = true;
                photoImg.raycastTarget = false;
                ResetRect(photoImg.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));

                // Orta: Buyuk Bold Baslik + Rich-text 2x2 Net Ozellikler
                GameObject titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
                titleGo.transform.SetParent(cardGo.transform, false);
                Text titleTxt = titleGo.GetComponent<Text>();
                titleTxt.font = UITheme.FontBold;
                titleTxt.fontStyle = FontStyle.Bold;
                titleTxt.fontSize = 40;
                titleTxt.resizeTextForBestFit = true;
                titleTxt.resizeTextMinSize = 24;
                titleTxt.resizeTextMaxSize = 42;
                titleTxt.alignment = TextAnchor.MiddleLeft;
                titleTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                titleTxt.verticalOverflow = VerticalWrapMode.Overflow;
                titleTxt.color = new Color(0.078f, 0.153f, 0.243f, 1f); // #14273E
                titleTxt.raycastTarget = false;
                ResetRect(titleTxt.rectTransform, new Vector2(0.268f, 0.56f), new Vector2(0.676f, 0.90f));

                GameObject statsGo = new GameObject("Stats", typeof(RectTransform), typeof(Text));
                statsGo.transform.SetParent(cardGo.transform, false);
                Text statsTxt = statsGo.GetComponent<Text>();
                statsTxt.font = UITheme.FontRegular;
                statsTxt.supportRichText = true;
                statsTxt.fontSize = 26;
                statsTxt.lineSpacing = 1.28f;
                statsTxt.resizeTextForBestFit = true;
                statsTxt.resizeTextMinSize = 18;
                statsTxt.resizeTextMaxSize = 27;
                statsTxt.alignment = TextAnchor.MiddleLeft;
                statsTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                statsTxt.verticalOverflow = VerticalWrapMode.Overflow;
                statsTxt.color = new Color(0.294f, 0.373f, 0.459f, 1f); // #4B5F75
                statsTxt.raycastTarget = false;
                ResetRect(statsTxt.rectTransform, new Vector2(0.268f, 0.12f), new Vector2(0.676f, 0.53f));

                // Sag: Buyuk "Garajda: X" + Canli Yuvarlatilmis Aksiyon Butonu
                GameObject ownedGo = new GameObject("OwnedCountLabel", typeof(RectTransform), typeof(Text));
                ownedGo.transform.SetParent(cardGo.transform, false);
                Text ownedTxt = ownedGo.GetComponent<Text>();
                ownedTxt.font = UITheme.FontSemiBold;
                ownedTxt.fontSize = 28;
                ownedTxt.resizeTextForBestFit = true;
                ownedTxt.resizeTextMinSize = 20;
                ownedTxt.resizeTextMaxSize = 30;
                ownedTxt.alignment = TextAnchor.MiddleCenter;
                ownedTxt.color = new Color(0.141f, 0.541f, 0.384f, 1f); // #248A62
                ownedTxt.raycastTarget = false;
                ResetRect(ownedTxt.rectTransform, new Vector2(0.695f, 0.58f), new Vector2(0.975f, 0.82f));

                GameObject btnGo = new GameObject("ActionButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(cardGo.transform, false);
                Image btnImg = btnGo.GetComponent<Image>();
                if (flatSpr != null) { btnImg.sprite = flatSpr; btnImg.type = Image.Type.Sliced; }
                btnImg.pixelsPerUnitMultiplier = 0.90f;
                btnImg.color = new Color(0.149f, 0.729f, 0.424f, 1f); // #26BA6C
                ResetRect(btnImg.rectTransform, new Vector2(0.695f, 0.21f), new Vector2(0.975f, 0.54f));

                Shadow btnSh = btnGo.AddComponent<Shadow>();
                btnSh.effectColor = new Color(0.094f, 0.522f, 0.294f, 1f); // #18854B
                btnSh.effectDistance = new Vector2(0f, -5f);

                GameObject btnLblGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
                btnLblGo.transform.SetParent(btnGo.transform, false);
                Text btnTxt = btnLblGo.GetComponent<Text>();
                btnTxt.font = UITheme.FontBold;
                btnTxt.fontStyle = FontStyle.Bold;
                btnTxt.fontSize = 28;
                btnTxt.resizeTextForBestFit = true;
                btnTxt.resizeTextMinSize = 18;
                btnTxt.resizeTextMaxSize = 30;
                btnTxt.alignment = TextAnchor.MiddleCenter;
                btnTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                btnTxt.color = Color.white;
                btnTxt.raycastTarget = false;
                ResetRect(btnTxt.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));

                Button actBtn = btnGo.GetComponent<Button>();
                actBtn.targetGraphic = btnImg;
                actBtn.onClick.AddListener(() => OnSlotClicked(capturedIdx));

                vehicleSlots[slotIdx] = new VehicleSlotUI
                {
                    cardBackground = cardImg,
                    vehiclePhoto = photoImg,
                    titleText = titleTxt,
                    statsText = statsTxt,
                    actionButton = actBtn,
                    actionButtonText = btnTxt
                };
            }

            _galleryScrollContent.sizeDelta = new Vector2(0f, Mathf.Abs(y) + 24f);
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

            bool unlocked = fleet.IsTierUnlocked(tierIndex);
            if (unlocked && fleet.TotalOwnedVehicles >= fleet.MaxVehicleSlots)
            {
                AudioManager.Instance?.PlayClick();
                CloseGallery();
                UIManager.Instance?.SwitchTab(GameTab.Warehouses);
                return;
            }

            ActionCheckResult check = ActionRequirementChecker.CheckBuyVehicle(tierIndex);
            if (!check.Allowed)
            {
                ActionFeedbackManager.ShowBlockedFeedback(check);
                return;
            }

            if (fleet.TrySelectOrUnlockTier(tierIndex))
            {
                AudioManager.Instance?.PlayPurchaseSuccess();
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
                    $"<b>Bina Sv.{fleet.GalleryLevel} • Filo: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots} (Müsait: {avail})</b>\n" +
                    $"<size=27><color=#CBD5E1>• Yükseltme ile yeni araç sınıflarının kilidi açılır</color></size>";
            }
            if (_btnHeaderUpgrade != null && _txtHeaderUpgradeLabel != null)
            {
                int maxGalLvl = fleet.VehicleTiers != null && fleet.VehicleTiers.Count > 0 ? fleet.VehicleTiers.Count : 5;
                bool isMaxGal = fleet.GalleryLevel >= maxGalLvl;
                double galCost = fleet.GetGalleryUpgradeCost();

                _btnHeaderUpgrade.interactable = !isMaxGal;
                _txtHeaderUpgradeLabel.text = isMaxGal
                    ? "<b>MAX</b>\n<size=24>SEVİYE</size>"
                    : $"<b>BİNA Lv.{fleet.GalleryLevel + 1}</b>\n<size=26><color=#E2E8F0>(₺{galCost:N0})</color></size>";
                _txtHeaderUpgradeLabel.color = isMaxGal ? new Color(0.85f, 0.88f, 0.92f, 1f) : Color.white;
                if (_imgHeaderUpgradeBg != null)
                {
                    _imgHeaderUpgradeBg.color = isMaxGal
                        ? new Color(0.392f, 0.455f, 0.545f, 1f)
                        : new Color(0.243f, 0.365f, 0.510f, 1f); // #3E5D82 referans ile birebir
                }
            }

            var tiers = fleet.VehicleTiers;

            // Mevcut en iyi sahip olunan aracin hiz/kazanc degeri (karsilastirma icin)
            float bestOwnedSpeed = 0f;
            float bestOwnedReward = 0f;
            if (fleet.OwnedVehicles != null && tiers != null)
            {
                for (int v = 0; v < fleet.OwnedVehicles.Count; v++)
                {
                    int tIdx = fleet.OwnedVehicles[v].tierIndex;
                    if (tIdx >= 0 && tIdx < tiers.Count && tiers[tIdx] != null)
                    {
                        if (tiers[tIdx].speedMultiplier > bestOwnedSpeed) bestOwnedSpeed = tiers[tIdx].speedMultiplier;
                        if (tiers[tIdx].rewardMultiplier > bestOwnedReward) bestOwnedReward = tiers[tIdx].rewardMultiplier;
                    }
                }
            }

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

                if (slot.vehiclePhoto != null)
                {
                    slot.vehiclePhoto.preserveAspect = true;
                    if (cfg.previewIcon != null) slot.vehiclePhoto.sprite = cfg.previewIcon;
                    slot.vehiclePhoto.color = unlocked ? Color.white : new Color(0.55f, 0.58f, 0.64f, 0.85f);

                    if (slot.cardBackground != null)
                    {
                        Transform frameTr = slot.cardBackground.transform.Find("PhotoFrame");
                        if (frameTr == null)
                        {
                            Image frame = UIStyleHelper.CreatePanel(
                                slot.cardBackground.transform, "PhotoFrame", new Color(0.969f, 0.969f, 0.949f, 1f), UIKenneySkin.ButtonFlat,
                                new Vector2(0.022f, 0.10f), new Vector2(0.242f, 0.90f), false);
                            frame.pixelsPerUnitMultiplier = 1.25f;
                            frame.transform.SetSiblingIndex(0);
                            frameTr = frame.transform;
                        }
                        else
                        {
                            Image existingFImg = frameTr.GetComponent<Image>();
                            if (existingFImg != null) existingFImg.color = new Color(0.969f, 0.969f, 0.949f, 1f);
                        }
                        ResetRect(frameTr.GetComponent<RectTransform>(), new Vector2(0.022f, 0.10f), new Vector2(0.242f, 0.90f));
                        if (slot.vehiclePhoto.transform.parent != frameTr)
                            slot.vehiclePhoto.transform.SetParent(frameTr, false);
                        ResetRect(slot.vehiclePhoto.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
                    }
                }

                if (slot.titleText != null)
                {
                    slot.titleText.text = unlocked
                        ? $"{cfg.tierName}"
                        : $"{cfg.tierName} (Sv.{reqPlayerLvl})";
                    slot.titleText.color = unlocked
                        ? new Color(0.078f, 0.153f, 0.243f, 1f) // #14273E
                        : new Color(0.325f, 0.400f, 0.490f, 1f);
                    slot.titleText.font = UITheme.FontBold;
                    slot.titleText.fontStyle = FontStyle.Bold;
                    slot.titleText.resizeTextForBestFit = true;
                    slot.titleText.resizeTextMinSize = 24;
                    slot.titleText.resizeTextMaxSize = 42;
                    slot.titleText.fontSize = 40;
                    slot.titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    slot.titleText.verticalOverflow = VerticalWrapMode.Overflow;
                    slot.titleText.alignment = TextAnchor.MiddleLeft;
                    ResetRect(slot.titleText.GetComponent<RectTransform>(),
                        new Vector2(0.268f, 0.56f), new Vector2(0.676f, 0.90f));
                }

                if (slot.statsText != null)
                {
                    string idealCargo = Delivery.DeliveryManager.GetIdealCargoLabelForTier(i);
                    string fuelInfo = cfg.fuelTankLitres <= 0.1f ? "Elektrikli" : $"{cfg.fuelTankLitres:0}L";
                    string valHex = unlocked ? "#14273E" : "#52657A";
                    string lblHex = unlocked ? "#4B5F75" : "#64748B";
                    string speedDelta = (bestOwnedSpeed > 0.01f && cfg.speedMultiplier > bestOwnedSpeed + 0.01f)
                        ? $" <color=#15803D>(+{Mathf.RoundToInt((cfg.speedMultiplier / bestOwnedSpeed - 1f) * 100f)}%)</color>" : "";
                    string rewardDelta = (bestOwnedReward > 0.01f && cfg.rewardMultiplier > bestOwnedReward + 0.01f)
                        ? $" <color=#15803D>(+{Mathf.RoundToInt((cfg.rewardMultiplier / bestOwnedReward - 1f) * 100f)}%)</color>" : "";
                    slot.statsText.supportRichText = true;
                    slot.statsText.text =
                        $"<color={lblHex}>İdeal:</color> <b><color={valHex}>{idealCargo}</color></b>  •  <color={lblHex}>Hız:</color> <b><color={valHex}>{cfg.speedMultiplier:0.00}x</color></b>{speedDelta}\n" +
                        $"<color={lblHex}>Kazanç:</color> <b><color={valHex}>{cfg.rewardMultiplier:0.00}x</color></b>{rewardDelta}  •  <color={lblHex}>Yakıt:</color> <b><color={valHex}>{fuelInfo}</color></b>";
                    slot.statsText.color = unlocked
                        ? new Color(0.294f, 0.373f, 0.459f, 1f)
                        : new Color(0.392f, 0.455f, 0.545f, 1f);
                    slot.statsText.font = UITheme.FontRegular;
                    slot.statsText.resizeTextForBestFit = true;
                    slot.statsText.resizeTextMinSize = 18;
                    slot.statsText.resizeTextMaxSize = 27;
                    slot.statsText.fontSize = 26;
                    slot.statsText.lineSpacing = 1.28f;
                    slot.statsText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    slot.statsText.verticalOverflow = VerticalWrapMode.Overflow;
                    slot.statsText.alignment = TextAnchor.MiddleLeft;
                    ResetRect(slot.statsText.GetComponent<RectTransform>(),
                        new Vector2(0.268f, 0.12f), new Vector2(0.676f, 0.53f));
                }

                bool isFleetFull = unlocked && fleet.TotalOwnedVehicles >= fleet.MaxVehicleSlots;
                bool isGemTier = cfg.gemCost > 0;

                // Sag sutun: buton ustunde buyuk "Garajda: X" etiketi
                if (slot.cardBackground != null)
                {
                    Transform gTr = slot.cardBackground.transform.Find("OwnedCountLabel");
                    Text ownedLbl;
                    if (gTr == null)
                    {
                        ownedLbl = UIStyleHelper.CreateLabel(
                            slot.cardBackground.transform, "OwnedCountLabel", $"Garajda: {ownedCount}",
                            18, 26, new Color(0.141f, 0.541f, 0.384f, 1f),
                            TextAnchor.MiddleCenter,
                            new Vector2(0.695f, 0.58f), new Vector2(0.975f, 0.82f), UIFontWeight.SemiBold);
                    }
                    else
                    {
                        ownedLbl = gTr.GetComponent<Text>();
                        ResetRect(ownedLbl.GetComponent<RectTransform>(),
                            new Vector2(0.695f, 0.58f), new Vector2(0.975f, 0.82f));
                    }
                    if (ownedLbl != null)
                    {
                        ownedLbl.text = $"Garajda: {ownedCount}";
                        ownedLbl.font = UITheme.FontSemiBold;
                        ownedLbl.fontSize = 28;
                        ownedLbl.resizeTextForBestFit = true;
                        ownedLbl.resizeTextMinSize = 20;
                        ownedLbl.resizeTextMaxSize = 30;
                        ownedLbl.color = (!unlocked || isFleetFull || ownedCount == 0)
                            ? new Color(0.722f, 0.478f, 0.118f, 1f) // #B87A1E amber
                            : new Color(0.141f, 0.541f, 0.384f, 1f); // #248A62 emerald teal
                    }
                }

                if (slot.actionButton != null)
                {
                    slot.actionButton.interactable = true;
                    ResetRect(slot.actionButton.GetComponent<RectTransform>(),
                        new Vector2(0.695f, 0.21f), new Vector2(0.975f, 0.54f));
                    Image btnImg = slot.actionButton.GetComponent<Image>();
                    Shadow btnSh = slot.actionButton.GetComponent<Shadow>();
                    Color btnColor;
                    Color shColor;
                    if (isFleetFull)
                    {
                        btnColor = new Color(0.902f, 0.608f, 0.118f, 1f); // #E69B1E amber
                        shColor = new Color(0.651f, 0.412f, 0.043f, 1f);  // #A6690B
                    }
                    else if (canBuy)
                    {
                        if (isGemTier)
                        {
                            btnColor = DesignSystem.ColorTokens.Brand.Primary;
                            shColor = DesignSystem.ColorTokens.Button.PrimaryPressed;
                        }
                        else if (unlocked)
                        {
                            btnColor = new Color(0.149f, 0.729f, 0.424f, 1f); // #26BA6C emerald green
                            shColor = new Color(0.094f, 0.522f, 0.294f, 1f);  // #18854B
                        }
                        else
                        {
                            btnColor = new Color(0.902f, 0.608f, 0.118f, 1f); // #E69B1E amber
                            shColor = new Color(0.651f, 0.412f, 0.043f, 1f);  // #A6690B
                        }
                    }
                    else
                    {
                        btnColor = new Color(0.761f, 0.804f, 0.855f, 1f); // #C2CDDA disabled
                        shColor = new Color(0.580f, 0.635f, 0.706f, 1f);
                    }

                    if (btnImg != null)
                    {
                        Sprite btnSpr = UIKenneySkin.ButtonFlat;
                        if (btnSpr != null)
                        {
                            btnImg.sprite = btnSpr;
                            btnImg.type = Image.Type.Sliced;
                            btnImg.pixelsPerUnitMultiplier = 0.90f;
                        }
                        btnImg.color = btnColor;
                    }
                    if (btnSh != null)
                    {
                        btnSh.effectColor = shColor;
                        btnSh.effectDistance = new Vector2(0f, -5f);
                    }
                }

                if (slot.actionButtonText != null)
                {
                    slot.actionButtonText.text = isFleetFull ? "FİLO YÜKSELT >" : statusLabel;
                    slot.actionButtonText.color = (canBuy || isFleetFull)
                        ? Color.white
                        : new Color(0.145f, 0.200f, 0.275f, 1f);
                    slot.actionButtonText.font = UITheme.FontBold;
                    slot.actionButtonText.fontStyle = FontStyle.Bold;
                    slot.actionButtonText.alignment = TextAnchor.MiddleCenter;
                    slot.actionButtonText.resizeTextForBestFit = true;
                    slot.actionButtonText.resizeTextMinSize = 18;
                    slot.actionButtonText.resizeTextMaxSize = 30;
                    ResetRect(slot.actionButtonText.GetComponent<RectTransform>(),
                        new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
                }

                if (slot.cardBackground != null)
                {
                    Sprite flatCardSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : UIKenneySkin.CardSurface;
                    if (flatCardSpr != null)
                    {
                        slot.cardBackground.sprite = flatCardSpr;
                        slot.cardBackground.type = Image.Type.Sliced;
                        slot.cardBackground.pixelsPerUnitMultiplier = 0.90f;
                    }
                    slot.cardBackground.color = unlocked
                        ? new Color(0.953f, 0.965f, 0.980f, 1f) // #F3F6FA temiz acik kart
                        : new Color(0.902f, 0.925f, 0.949f, 1f); // #E6ECF2 pasif kilitli kart
                }
            }

            ApplyFilterAndSort();
        }

        private void BuildGalleryFilterSortBar(Transform parent)
        {
            if (parent == null || parent.Find("Gallery_FilterSortBar") != null) return;
            GameObject bar = new GameObject("Gallery_FilterSortBar", typeof(RectTransform));
            bar.transform.SetParent(parent, false);
            ResetRect(bar.GetComponent<RectTransform>(), new Vector2(0.015f, 0.674f), new Vector2(0.985f, 0.720f));

            string[] labels = { "Tümü", "Elektrikli", "Elmas" };
            _filterButtons = new Button[labels.Length];
            _filterBgs = new Image[labels.Length];
            _filterLabels = new Text[labels.Length];
            Sprite flatSpr = UIKenneySkin.ButtonFlat;

            for (int i = 0; i < labels.Length; i++)
            {
                int captured = i;
                float xMin = i * 0.225f;
                float xMax = xMin + 0.215f;
                Image img = UIStyleHelper.CreatePanel(bar.transform, $"Filter_{i}", Color.white, flatSpr,
                    new Vector2(xMin, 0.08f), new Vector2(xMax, 0.92f), true);
                img.pixelsPerUnitMultiplier = 1.4f;
                Text lbl = UIStyleHelper.CreateLabel(img.transform, "Lbl", labels[i], 16, 22,
                    ModernModalTheme.UnifiedTitleInk, TextAnchor.MiddleCenter,
                    new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);
                Button btn = img.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _filterMode = (GalleryFilterMode)captured;
                    ApplyFilterAndSort();
                });
                _filterButtons[i] = btn;
                _filterBgs[i] = img;
                _filterLabels[i] = lbl;
            }

            Image sortImg = UIStyleHelper.CreatePanel(bar.transform, "BtnSort", ModernModalTheme.UnifiedSummaryBg, flatSpr,
                new Vector2(0.695f, 0.08f), new Vector2(1.0f, 0.92f), true);
            sortImg.pixelsPerUnitMultiplier = 1.4f;
            _txtSortLabel = UIStyleHelper.CreateLabel(sortImg.transform, "Lbl", "Sırala: Kademe", 15, 21,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);
            Button sortBtn = sortImg.gameObject.AddComponent<Button>();
            sortBtn.targetGraphic = sortImg;
            sortBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                _sortMode = (GallerySortMode)(((int)_sortMode + 1) % 3);
                ApplyFilterAndSort();
            });
        }

        private void ApplyFilterAndSort()
        {
            if (_galleryScrollContent == null || _displaySlotOrder.Count == 0) return;
            var fleet = FleetManager.Instance;
            var tiers = fleet != null ? fleet.VehicleTiers : null;

            if (_filterBgs != null)
            {
                for (int i = 0; i < _filterBgs.Length; i++)
                {
                    bool active = i == (int)_filterMode;
                    if (_filterBgs[i] != null)
                        _filterBgs[i].color = active ? ModernModalTheme.UnifiedHeaderBg : new Color(0.847f, 0.878f, 0.914f, 1f);
                    if (_filterLabels[i] != null)
                        _filterLabels[i].color = active ? Color.white : ModernModalTheme.UnifiedTitleInk;
                }
            }
            if (_txtSortLabel != null)
            {
                _txtSortLabel.text = _sortMode == GallerySortMode.Speed
                    ? "Sırala: Hız ↓"
                    : (_sortMode == GallerySortMode.Reward ? "Sırala: Kazanç ↓" : "Sırala: Kademe");
            }

            List<int> visible = new List<int>(_displaySlotOrder.Count);
            for (int k = 0; k < _displaySlotOrder.Count; k++)
            {
                int slotIdx = _displaySlotOrder[k];
                if (slotIdx < 0 || slotIdx >= vehicleSlots.Count || vehicleSlots[slotIdx]?.cardBackground == null) continue;
                bool keep = true;
                if (tiers != null && slotIdx < tiers.Count && tiers[slotIdx] != null)
                {
                    var cfg = tiers[slotIdx];
                    if (_filterMode == GalleryFilterMode.Electric) keep = cfg.fuelTankLitres <= 0.1f;
                    else if (_filterMode == GalleryFilterMode.Gem) keep = cfg.gemCost > 0;
                }
                vehicleSlots[slotIdx].cardBackground.gameObject.SetActive(keep);
                if (keep) visible.Add(slotIdx);
            }

            if (tiers != null && _sortMode != GallerySortMode.Tier)
            {
                visible.Sort((a, b) =>
                {
                    var ca = a < tiers.Count ? tiers[a] : null;
                    var cb = b < tiers.Count ? tiers[b] : null;
                    float va = ca == null ? 0f : (_sortMode == GallerySortMode.Speed ? ca.speedMultiplier : ca.rewardMultiplier);
                    float vb = cb == null ? 0f : (_sortMode == GallerySortMode.Speed ? cb.speedMultiplier : cb.rewardMultiplier);
                    return vb.CompareTo(va);
                });
            }

            float y = -20f;
            const float rowH = 294f;
            const float gap = 22f;
            for (int i = 0; i < visible.Count; i++)
            {
                RectTransform rt = vehicleSlots[visible[i]].cardBackground.rectTransform;
                rt.anchoredPosition = new Vector2(0f, y);
                y -= (rowH + gap);
            }
            _galleryScrollContent.sizeDelta = new Vector2(0f, Mathf.Max(320f, Mathf.Abs(y) + 24f));
        }

        private static void ResetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            if (rt == null) return;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        private Transform _companySelectorRow;
        private Text _txtCompanyDropdownLabel;
        private GameObject _companyDropdownPanel;
        private bool _isCompanyDropdownOpen;

        private void BuildGalleryCompanySelector(Transform parent)
        {
            if (parent == null || parent.Find("Gallery_CompanySelector") != null) return;

            Image toggleImg = UIStyleHelper.CreatePanel(
                parent, "Gallery_CompanySelector",
                ModernModalTheme.UnifiedBarBg, null,
                new Vector2(0f, 0.728f), new Vector2(1f, 0.778f), true);

            _txtCompanyDropdownLabel = UIStyleHelper.CreateLabel(
                toggleImg.transform, "Lbl", "Bölge Seç: Merkez Lojistik  ▾", 20, 28,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);
            _txtCompanyDropdownLabel.fontStyle = FontStyle.Bold;

            Button toggleBtn = toggleImg.gameObject.AddComponent<Button>();
            toggleBtn.targetGraphic = toggleImg;
            toggleBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                _isCompanyDropdownOpen = !_isCompanyDropdownOpen;
                if (_companyDropdownPanel != null)
                {
                    _companyDropdownPanel.SetActive(_isCompanyDropdownOpen);
                    _companyDropdownPanel.transform.SetAsLastSibling();
                }
                UpdateGalleryCompanyDropdownLabel();
            });

            // Asagi acilir bolge listesi (Filo ekrani ile birebir ayni yapi!)
            Sprite flatSpr = UIKenneySkin.ButtonFlat;
            GameObject ddGo = new GameObject("Gallery_CompanyDropdownList", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            ddGo.transform.SetParent(parent, false);
            RectTransform ddRt = ddGo.GetComponent<RectTransform>();
            ddRt.anchorMin = new Vector2(0.02f, 0.726f);
            ddRt.anchorMax = new Vector2(0.98f, 0.726f);
            ddRt.pivot = new Vector2(0.5f, 1f);
            ddRt.anchoredPosition = Vector2.zero;
            ddRt.sizeDelta = Vector2.zero;

            Image ddBg = ddGo.GetComponent<Image>();
            if (flatSpr != null) { ddBg.sprite = flatSpr; ddBg.type = Image.Type.Sliced; }
            ddBg.color = new Color(0.110f, 0.239f, 0.408f, 0.99f);
            Outline ddOut = ddGo.AddComponent<Outline>();
            ddOut.effectColor = new Color(0.620f, 0.698f, 0.776f, 0.85f);
            ddOut.effectDistance = new Vector2(1.5f, -1.5f);
            ModernUIKit.AddSoftShadow(ddGo, -5f);

            VerticalLayoutGroup vl = ddGo.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 8f;
            vl.padding = new RectOffset(12, 12, 12, 12);
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            ContentSizeFitter csf = ddGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _companySelectorRow = ddGo.transform;
            _companyDropdownPanel = ddGo;
            ddGo.SetActive(false);

            RefreshGalleryCompanySelector();
        }

        private void UpdateGalleryCompanyDropdownLabel()
        {
            if (_txtCompanyDropdownLabel == null) return;
            var fleet = FleetManager.Instance;
            var regMgr = Regions.RegionManager.Instance;
            string activeCompId = fleet != null && !string.IsNullOrEmpty(fleet.ActivePurchaseCompanyId)
                ? fleet.ActivePurchaseCompanyId
                : "reg_kucuk_mahalle";
            string name = "Merkez Lojistik";
            if (regMgr != null && regMgr.Regions != null)
            {
                for (int i = 0; i < regMgr.Regions.Count; i++)
                {
                    var r = regMgr.Regions[i];
                    if (r != null && (r.regionId == activeCompId || ((activeCompId == "reg_kucuk_mahalle" || activeCompId == "reg_center") && (r.regionId == "reg_center" || r.regionId == "reg_kucuk_mahalle"))))
                    {
                        name = string.IsNullOrEmpty(r.regionName) ? $"Şirket {i + 1}" : $"{r.regionName} Lojistik";
                        break;
                    }
                }
            }
            string arrow = _isCompanyDropdownOpen ? "▴" : "▾";
            _txtCompanyDropdownLabel.text = $"Bölge Seç: {name}  {arrow}";
        }

        private void RefreshGalleryCompanySelector()
        {
            if (_companySelectorRow == null) return;
            // SetParent(null) sart: Destroy() frame sonunda calistigi icin ayni frame'deki LayoutGroup bosluk birakmasin!
            for (int i = _companySelectorRow.childCount - 1; i >= 0; i--)
            {
                Transform child = _companySelectorRow.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }

            var fleet = FleetManager.Instance;
            var regMgr = Regions.RegionManager.Instance;
            if (fleet == null || regMgr == null || regMgr.Regions == null) return;

            string activeCompId = string.IsNullOrEmpty(fleet.ActivePurchaseCompanyId) ? "reg_kucuk_mahalle" : fleet.ActivePurchaseCompanyId;
            Sprite flatSpr = UIKenneySkin.ButtonFlat;
            for (int i = 0; i < regMgr.Regions.Count; i++)
            {
                var r = regMgr.Regions[i];
                if (r == null || !r.isUnlocked) continue;
                string compId = r.regionId;
                bool selected = compId == activeCompId || ((activeCompId == "reg_kucuk_mahalle" || activeCompId == "reg_center") && (compId == "reg_center" || compId == "reg_kucuk_mahalle"));
                string fullName = string.IsNullOrEmpty(r.regionName) ? $"Şirket {i + 1}" : $"{r.regionName} Lojistik";

                Color bg = selected ? ModernModalTheme.UnifiedBuyGreen : ModernModalTheme.UnifiedSummaryBg;
                Image chip = UIStyleHelper.CreatePanel(_companySelectorRow, $"Comp_{compId}", bg, flatSpr, Vector2.zero, Vector2.one, true);
                chip.pixelsPerUnitMultiplier = 1.15f;
                LayoutElement le = chip.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 76f;
                le.preferredHeight = 76f;
                Text lbl = UIStyleHelper.CreateLabel(chip.transform, "Lbl", fullName, 18, 25,
                    Color.white, TextAnchor.MiddleCenter,
                    new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.Bold);
                lbl.fontStyle = FontStyle.Bold;

                Button btn = chip.gameObject.AddComponent<Button>();
                btn.targetGraphic = chip;
                btn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (FleetManager.Instance != null)
                        FleetManager.Instance.ActivePurchaseCompanyId = compId;
                    _isCompanyDropdownOpen = false;
                    if (_companyDropdownPanel != null) _companyDropdownPanel.SetActive(false);
                    RefreshGalleryCompanySelector();
                });
            }

            UpdateGalleryCompanyDropdownLabel();
        }
    }
}
