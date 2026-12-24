using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.RepairShop;
using CourierEmpire.Vehicles;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Modern mobil tycoon tasarim dilinde Arac Tamir Atolyesi ekrani.
    /// Sirket Yonetimi ile ayni ortak ModernUIKit tasarim sistemini kullanir;
    /// Oto Yikama sisteminden veri ve islev olarak tamamen bagimsizdir.
    /// </summary>
    public class RepairShopPanelUI : MonoBehaviour
    {
        public static RepairShopPanelUI Instance { get; private set; }

        private Transform _canvasRoot;
        private Sprite _cardSprite;
        private Sprite _closeSprite;
        private bool _built;

        private GameObject _modalRoot;
        private GameObject _purchaseContainer;
        private GameObject _managementContainer;

        // Satin alma ekrani elemanlari
        private ModernStatCardHandle _statBuyCost;
        private ModernStatCardHandle _statBuyBalance;
        private Button _btnPurchaseShop;
        private Image _imgPurchaseBg;
        private Text _txtPurchaseBtnLabel;

        // Ust koyu lacivert ozet bandi + Bina Yukseltme butonu (Oto Yikama ile ayni duzen)
        private Text _txtHeaderSummary;
        private Button _btnHeaderUpgrade;
        private Image _imgHeaderUpgradeBg;
        private Text _txtHeaderUpgradeLabel;

        // Yonetim ekrani ust KPI StatCard'lari
        private ModernStatCardHandle _statLevel;
        private ModernStatCardHandle _statCapacity;
        private ModernStatCardHandle _statEfficiency;

        // Durum & hizli aksiyon seridi
        private Image _imgStatusBadge;
        private Text _txtStatusBadge;
        private Button _btnToggleActive;
        private Image _imgToggleBg;
        private Text _txtToggleLabel;
        private Button _btnRepairAll;
        private Image _imgRepairAllBg;
        private Text _txtRepairAllLabel;

        private RectTransform _scrollContent;
        private readonly List<GameObject> _dynamicObjects = new List<GameObject>(36);
        private float _liveTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        public void Initialize(Transform canvasRoot, Sprite cardSprite, Sprite closeSprite)
        {
            _canvasRoot = canvasRoot;
            _cardSprite = cardSprite;
            _closeSprite = closeSprite;
            SubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (RepairShopManager.Instance != null)
                RepairShopManager.Instance.OnRepairShopStateChanged += RefreshIfOpen;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += RefreshIfOpen;
        }

        private void UnsubscribeEvents()
        {
            if (RepairShopManager.Instance != null)
                RepairShopManager.Instance.OnRepairShopStateChanged -= RefreshIfOpen;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= RefreshIfOpen;
        }

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;

        public void OpenRepairShop()
        {
            if (!_built) BuildModal();
            if (_modalRoot == null) return;

            SubscribeEvents();
            RefreshAll();
            _modalRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_modalRoot, 0.16f);
        }

        public void CloseRepairShop()
        {
            if (_modalRoot != null && _modalRoot.activeSelf)
                UISmoothAnimator.Close(_modalRoot, 0.12f);
        }

        private void RefreshIfOpen()
        {
            if (_modalRoot != null && _modalRoot.activeInHierarchy)
                RefreshAll();
        }

        private void Update()
        {
            if (_modalRoot != null && _modalRoot.activeInHierarchy)
            {
                _liveTimer += Time.unscaledDeltaTime;
                if (_liveTimer >= 1.0f)
                {
                    _liveTimer = 0f;
                    RefreshAll();
                }
            }
        }

        private void BuildModal()
        {
            if (_built || _canvasRoot == null) return;
            _built = true;

            Image root = UIStyleHelper.CreatePanel(
                _canvasRoot, "Repair_Shop_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = root.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 72;
            c.pixelPerfect = true;
            root.gameObject.AddComponent<GraphicRaycaster>();

            Image scrim = UIStyleHelper.CreatePanel(
                root.transform, "RepairScrim", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                CloseRepairShop();
            });

            Sprite sheetSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : _cardSprite;
            Image card = UIStyleHelper.CreatePanel(
                root.transform, "RepairCard", ModernPalette.SurfaceBg, sheetSpr,
                new Vector2(0.025f, 0.045f), new Vector2(0.975f, 0.955f), true);
            UIKenneySkin.AddModalBorderOverlay(card.transform, ModernPalette.BorderSubtle);

            // 1. Modern Koyu Lacivert Baslik
            ModernUIKit.CreateModernHeader(
                card.transform,
                "ARAÇ TAMİR ATÖLYESİ",
                "Bakım, Onarım ve Kapasite Merkezi",
                "repair",
                _closeSprite,
                () => { AudioManager.Instance?.PlayClick(); CloseRepairShop(); },
                new Vector2(0.02f, 0.895f), new Vector2(0.98f, 0.985f));

            BuildPurchaseView(card.transform);
            BuildManagementView(card.transform);

            _modalRoot = root.gameObject;
            _modalRoot.SetActive(false);
        }

        private void BuildPurchaseView(Transform cardParent)
        {
            GameObject box = new GameObject("PurchaseContainer");
            box.transform.SetParent(cardParent, false);
            RectTransform rt = box.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 0.025f);
            rt.anchorMax = new Vector2(0.98f, 0.880f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image heroCard = UIStyleHelper.CreatePanel(
                box.transform, "HeroPurchaseCard", ModernPalette.CardWhite, UIKenneySkin.CardOutline,
                new Vector2(0.01f, 0.06f), new Vector2(0.99f, 0.96f), false);
            ModernUIKit.AddSoftShadow(heroCard.gameObject, -3f);

            Image banner = UIStyleHelper.CreatePanel(
                heroCard.transform, "Banner", ModernPalette.HeaderNavyMid, UIKenneySkin.ButtonFlat,
                new Vector2(0.04f, 0.78f), new Vector2(0.96f, 0.94f), false);
            UIKenneyIcons.PlaceIcon(banner.transform, "repair", ModernPalette.AmberGold, new Vector2(0.04f, 0.20f), new Vector2(0.14f, 0.80f), "BanIco");
            UIStyleHelper.CreateLabel(
                banner.transform, "Txt", "ÖZEL BAKIM & ONARIM ATÖLYESİ",
                19, 25, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.16f, 0.08f), new Vector2(0.96f, 0.92f));

            Image featBox = UIStyleHelper.CreatePanel(
                heroCard.transform, "FeatBox", ModernPalette.CardSoft, UIKenneySkin.CardOutline,
                new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.74f), false);
            Text featTxt = UIStyleHelper.CreateLabel(
                featBox.transform, "FeatTxt",
                "• Araçların teslimat ve kilometre yaptıkça oluşan yıpranmasını onarır.\n" +
                "• Seviye yükseldikçe eş zamanlı tamir kapasitesi (1 → 5 araç) ve hız artar.\n" +
                "• Tüm filo bakım giderlerinde %10 ile %42 arası kalıcı indirim sağlar.\n" +
                "• Çevrimdışı sürede de devam eden tamir işlemleri tamamlanır.",
                16, 20, ModernPalette.TextInk, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f));
            featTxt.lineSpacing = 1.24f;

            _statBuyCost = ModernUIKit.CreateStatCard(
                heroCard.transform, "StatBuyCost", "AÇILIŞ BEDELİ", $"₺{RepairShopManager.SHOP_PURCHASE_COST:N0}",
                "cart", ModernPalette.WarningOrange,
                new Vector2(0.04f, 0.20f), new Vector2(0.485f, 0.33f));

            _statBuyBalance = ModernUIKit.CreateStatCard(
                heroCard.transform, "StatBuyBal", "MEVCUT BAKİYE", "₺0",
                "star", ModernPalette.PrimaryTeal,
                new Vector2(0.515f, 0.20f), new Vector2(0.96f, 0.33f));

            _btnPurchaseShop = ModernUIKit.CreateModernButton(
                heroCard.transform, "BtnPurchase", "ATÖLYEYİ SATIN AL",
                ModernButtonVariant.Repair,
                new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.16f),
                out _txtPurchaseBtnLabel, "cart", true, 18, 23);
            _imgPurchaseBg = _btnPurchaseShop.GetComponent<Image>();
            _btnPurchaseShop.onClick.AddListener(HandlePurchaseClicked);

            _purchaseContainer = box;
        }

        private void BuildManagementView(Transform cardParent)
        {
            GameObject box = new GameObject("ManagementContainer");
            box.transform.SetParent(cardParent, false);
            RectTransform rt = box.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 0.02f);
            rt.anchorMax = new Vector2(0.98f, 0.884f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            // 1.5. Koyu Lacivert Ozet Seridi + Sagda Yesil "BINA Lv.X" Butonu (Oto Yikama tasarimi)
            Image sumBar = UIStyleHelper.CreatePanel(
                box.transform, "SummaryUpgradeBar", ModernPalette.HeaderNavy, UIKenneySkin.ButtonFlat,
                new Vector2(0f, 0.906f), new Vector2(1f, 0.996f), false);
            ModernUIKit.AddSoftShadow(sumBar.gameObject, -2.5f);

            _txtHeaderSummary = UIStyleHelper.CreateLabel(
                sumBar.transform, "SummaryTxt", "Bina Sv.1 • Peron: 0/1",
                14, 18, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.08f), new Vector2(0.665f, 0.92f), UIFontWeight.SemiBold);

            _btnHeaderUpgrade = ModernUIKit.CreateModernButton(
                sumBar.transform, "BtnHeaderUpgrade", "BİNA Lv.2\n(₺12.000)",
                ModernButtonVariant.Repair,
                new Vector2(0.680f, 0.12f), new Vector2(0.980f, 0.88f),
                out _txtHeaderUpgradeLabel, null, true, 13, 17);
            _imgHeaderUpgradeBg = _btnHeaderUpgrade.GetComponent<Image>();
            _btnHeaderUpgrade.onClick.AddListener(HandleUpgradeClicked);

            // 2. 3 KPI StatCard (Seviye, Kapasite, Verimlilik)
            _statLevel = ModernUIKit.CreateStatCard(
                box.transform, "Stat_Lvl", "ATÖLYE", "Sv.1/10", "up",
                ModernPalette.UpgradeBlue,
                new Vector2(0f, 0.816f), new Vector2(0.323f, 0.896f));

            _statCapacity = ModernUIKit.CreateStatCard(
                box.transform, "Stat_Cap", "KAPASİTE", "0/1 Peron", "repair",
                ModernPalette.PrimaryTeal,
                new Vector2(0.338f, 0.816f), new Vector2(0.662f, 0.896f));

            _statEfficiency = ModernUIKit.CreateStatCard(
                box.transform, "Stat_Eff", "VERİMLİLİK", "1.0x • -%10", "fast",
                ModernPalette.RepairGreen,
                new Vector2(0.677f, 0.816f), new Vector2(1f, 0.896f));

            // 3. Durum Rozeti + Aktif/Pasif + Tumunu Tamir Et Aksiyon Seridi
            _imgStatusBadge = ModernUIKit.CreateStatusBadge(
                box.transform, "StatusBadge", "AKTİF",
                ModernPalette.RepairGreen, Color.white,
                new Vector2(0f, 0.742f), new Vector2(0.22f, 0.806f),
                out _txtStatusBadge, 13, 17);

            _btnToggleActive = ModernUIKit.CreateModernButton(
                box.transform, "BtnToggleActive", "PASİFE AL",
                ModernButtonVariant.Secondary,
                new Vector2(0.24f, 0.742f), new Vector2(0.51f, 0.806f),
                out _txtToggleLabel, "power", true, 13, 17);
            _imgToggleBg = _btnToggleActive.GetComponent<Image>();
            _btnToggleActive.onClick.AddListener(HandleToggleActiveClicked);

            _btnRepairAll = ModernUIKit.CreateModernButton(
                box.transform, "BtnRepairAll", "TÜMÜNÜ TAMİR ET",
                ModernButtonVariant.Repair,
                new Vector2(0.53f, 0.742f), new Vector2(1f, 0.806f),
                out _txtRepairAllLabel, "repair", true, 13, 17);
            _imgRepairAllBg = _btnRepairAll.GetComponent<Image>();
            _btnRepairAll.onClick.AddListener(HandleRepairAllClicked);

            // 4. Kaydirilabilir Alan
            _scrollContent = UIStyleHelper.CreateScrollView(
                box.transform, "RepairScroll",
                new Vector2(0f, 0f), new Vector2(1f, 0.730f),
                new Color(0f, 0f, 0f, 0f));

            _managementContainer = box;
        }

        private void ClearDynamicItems()
        {
            for (int i = 0; i < _dynamicObjects.Count; i++)
            {
                if (_dynamicObjects[i] != null) Destroy(_dynamicObjects[i]);
            }
            _dynamicObjects.Clear();
        }

        public void RefreshAll()
        {
            if (!_built) return;
            var mgr = RepairShopManager.Instance;
            if (mgr == null) return;

            if (_purchaseContainer != null) _purchaseContainer.SetActive(!mgr.IsOwned);
            if (_managementContainer != null) _managementContainer.SetActive(mgr.IsOwned);

            if (!mgr.IsOwned)
            {
                double money = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentMoney : 0;
                bool canBuy = mgr.CanPurchaseShop(out _);
                if (_statBuyBalance.ValueLabel != null) _statBuyBalance.ValueLabel.text = $"₺{money:N0}";
                if (_txtPurchaseBtnLabel != null)
                    _txtPurchaseBtnLabel.text = canBuy
                        ? $"ATÖLYEYİ SATIN AL (₺{RepairShopManager.SHOP_PURCHASE_COST:N0})"
                        : $"YETERSİZ BAKİYE (₺{RepairShopManager.SHOP_PURCHASE_COST:N0})";
                if (_imgPurchaseBg != null)
                    _imgPurchaseBg.color = canBuy ? ModernPalette.RepairGreen : ModernPalette.WarningOrange;
                return;
            }

            var cfg = mgr.CurrentLevelConfig;
            bool hdrMax = mgr.ShopLevel >= mgr.MaxShopLevel;
            var hdrNextCfg = RepairShopManager.GetLevelConfig(mgr.ShopLevel + 1);
            bool hdrCanUp = mgr.CanUpgradeShop(out _);

            if (_txtHeaderSummary != null)
            {
                _txtHeaderSummary.text =
                    $"Bina Sv.{mgr.ShopLevel} • Peron: {mgr.ActiveRepairCount}/{mgr.TotalBayCapacity} • Sırada: {mgr.RepairQueue.Count}\n" +
                    $"Tamir Hızı: {cfg.repairSpeedMultiplier:0.0}x • Bakım İndirimi: -%{cfg.maintenanceDiscountPercent:0}\n" +
                    $"• Toplam Tamir: {mgr.TotalRepairsCompleted}";
            }
            if (_btnHeaderUpgrade != null && _txtHeaderUpgradeLabel != null)
            {
                _btnHeaderUpgrade.interactable = !hdrMax;
                _txtHeaderUpgradeLabel.text = hdrMax
                    ? "MAX\nSEVİYE"
                    : $"BİNA Lv.{hdrNextCfg.level}\n(₺{hdrNextCfg.upgradeCost:N0})";
                _txtHeaderUpgradeLabel.color = hdrMax ? ModernPalette.TextMuted : Color.white;
                if (_imgHeaderUpgradeBg != null)
                    _imgHeaderUpgradeBg.color = hdrMax
                        ? ModernPalette.DisabledGray
                        : (hdrCanUp ? ModernPalette.RepairGreen : UIPalette.SlateInactive);
            }

            if (_statLevel.ValueLabel != null) _statLevel.ValueLabel.text = $"Sv.{mgr.ShopLevel}/{mgr.MaxShopLevel}";
            if (_statCapacity.ValueLabel != null) _statCapacity.ValueLabel.text = $"{mgr.ActiveRepairCount}/{mgr.TotalBayCapacity} Peron";
            if (_statEfficiency.ValueLabel != null) _statEfficiency.ValueLabel.text = $"{cfg.repairSpeedMultiplier:0.0}x • -%{cfg.maintenanceDiscountPercent:0}";

            if (_imgStatusBadge != null) _imgStatusBadge.color = mgr.IsActive ? ModernPalette.RepairGreen : ModernPalette.DangerRed;
            if (_txtStatusBadge != null) _txtStatusBadge.text = mgr.IsActive ? "AKTİF" : "PASİF";

            if (_txtToggleLabel != null) _txtToggleLabel.text = mgr.IsActive ? "PASİFE AL" : "AKTİF ET";
            if (_imgToggleBg != null) _imgToggleBg.color = mgr.IsActive ? ModernPalette.SecondaryGray : ModernPalette.PrimaryTeal;
            if (_txtToggleLabel != null) _txtToggleLabel.color = mgr.IsActive ? ModernPalette.TextInk : Color.white;

            int repairableCnt = mgr.GetRepairableVehiclesCount(out double totalAllCost);
            if (_btnRepairAll != null) _btnRepairAll.interactable = repairableCnt > 0;
            if (_txtRepairAllLabel != null)
            {
                _txtRepairAllLabel.text = repairableCnt > 0
                    ? $"TÜMÜNÜ TAMİR ET ({repairableCnt} • ₺{totalAllCost:N0})"
                    : "TÜM ARAÇLAR SAĞLAM";
                _txtRepairAllLabel.color = repairableCnt > 0 ? Color.white : ModernPalette.TextMuted;
            }
            if (_imgRepairAllBg != null)
                _imgRepairAllBg.color = repairableCnt > 0 ? ModernPalette.RepairGreen : ModernPalette.DisabledGray;

            RebuildScrollItems(mgr);
        }

        private float AddSectionHeader(string title, float yTop)
        {
            GameObject go = new GameObject($"RepSec_{_dynamicObjects.Count}");
            go.transform.SetParent(_scrollContent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.015f, 1f);
            rt.anchorMax = new Vector2(0.985f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yTop);
            rt.sizeDelta = new Vector2(0f, 44f);

            UIStyleHelper.CreatePanel(
                go.transform, "Accent", ModernPalette.UpgradeBlue, UIKenneySkin.ButtonFlat,
                new Vector2(0f, 0.18f), new Vector2(0.014f, 0.82f), false);
            UIStyleHelper.CreateLabel(
                go.transform, "Txt", title,
                18, 22, ModernPalette.HeaderNavy, TextAnchor.MiddleLeft,
                new Vector2(0.032f, 0.04f), new Vector2(0.98f, 0.96f));

            _dynamicObjects.Add(go);
            return yTop - 50f;
        }

        private GameObject AddScrollCard(float yTop, float height, Color bgColor)
        {
            GameObject card = ModernUIKit.CreateModernCard(_scrollContent, $"RepCard_{_dynamicObjects.Count}", yTop, height, bgColor);
            _dynamicObjects.Add(card);
            return card;
        }

        private void RebuildScrollItems(RepairShopManager mgr)
        {
            ClearDynamicItems();
            var fleet = FleetManager.Instance;
            float y = -8f;

            // 1. ATOLYE YUKSELTME & KAPASITE KARTI
            y = AddSectionHeader("ATÖLYE YÜKSELTME & KAPASİTE", y);
            bool isMax = mgr.ShopLevel >= mgr.MaxShopLevel;
            var curCfg = mgr.CurrentLevelConfig;
            var nextCfg = RepairShopManager.GetLevelConfig(mgr.ShopLevel + 1);
            bool canUpgrade = mgr.CanUpgradeShop(out string upReason);

            GameObject upCard = AddScrollCard(y, 204f, ModernPalette.CardWhite);
            UIStyleHelper.CreateLabel(
                upCard.transform, "Title",
                isMax ? $"Tamir Atölyesi Maksimum Seviye (Sv.{mgr.ShopLevel})" : $"Seviye {mgr.ShopLevel}  →  Seviye {nextCfg.level}",
                19, 25, ModernPalette.TextInk, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.72f), new Vector2(0.64f, 0.94f));

            ModernUIKit.CreateStatusBadge(
                upCard.transform, "TotalStat", $"Toplam Tamir: {mgr.TotalRepairsCompleted}",
                ModernPalette.CardMint, ModernPalette.PrimaryTeal,
                new Vector2(0.65f, 0.74f), new Vector2(0.97f, 0.92f), out _, 13, 16);

            string advLine = isMax
                ? $"Tüm peronlar açık ({mgr.TotalBayCapacity} peron) • Hız: {curCfg.repairSpeedMultiplier:0.0}x • Bakım İndirimi: -%{curCfg.maintenanceDiscountPercent:0}"
                : $"Sonraki Seviye: Peron {curCfg.bayCapacity}→{nextCfg.bayCapacity}  •  Hız {curCfg.repairSpeedMultiplier:0.0}x→{nextCfg.repairSpeedMultiplier:0.0}x  •  İndirim -%{curCfg.maintenanceDiscountPercent:0}→-%{nextCfg.maintenanceDiscountPercent:0}";
            UIStyleHelper.CreateLabel(
                upCard.transform, "Adv", advLine,
                14, 18, ModernPalette.TextMuted, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.48f), new Vector2(0.97f, 0.70f));

            // Kapasite doluluk Progress Bar
            float capRatio = mgr.TotalBayCapacity > 0 ? Mathf.Clamp01((float)mgr.ActiveRepairCount / mgr.TotalBayCapacity) : 0f;
            ModernUIKit.CreateModernProgressBar(
                upCard.transform, "CapBar", capRatio, ModernPalette.UpgradeBlue,
                new Vector2(0.03f, 0.34f), new Vector2(0.60f, 0.45f));
            UIStyleHelper.CreateLabel(
                upCard.transform, "CapTxt", $"Peron Doluluğu: {mgr.ActiveRepairCount}/{mgr.TotalBayCapacity}",
                13, 17, ModernPalette.TextMuted, TextAnchor.MiddleRight,
                new Vector2(0.61f, 0.32f), new Vector2(0.97f, 0.47f));

            UIStyleHelper.CreateLabel(
                upCard.transform, "CostInfo",
                isMax ? $"Tasarruf Edilen Bakım: ₺{mgr.TotalMaintenanceSaved:N0}" : $"Yükseltme Maliyeti: ₺{nextCfg.upgradeCost:N0} (Oyuncu Sv.{nextCfg.requiredPlayerLevel}+)",
                15, 19, ModernPalette.TextInk, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.08f), new Vector2(0.56f, 0.28f));

            ModernButtonVariant upVar = isMax ? ModernButtonVariant.Disabled : (canUpgrade ? ModernButtonVariant.Repair : ModernButtonVariant.Secondary);
            string upLabel = isMax
                ? "MAX SEVİYE"
                : (canUpgrade ? $"YÜKSELT (₺{nextCfg.upgradeCost:N0})" : (string.IsNullOrEmpty(upReason) ? "YÜKSELT" : upReason));
            Button upBtn = ModernUIKit.CreateModernButton(
                upCard.transform, "BtnUpgrade", upLabel,
                upVar,
                new Vector2(0.58f, 0.07f), new Vector2(0.97f, 0.29f),
                out _, isMax ? "check" : "up", !isMax, 14, 18);
            upBtn.onClick.AddListener(HandleUpgradeClicked);

            y -= 218f;

            // 2. AKTIF TAMIR PERONLARI
            string queueSuffix = mgr.RepairQueue.Count > 0 ? $"  •  Sırada: {mgr.RepairQueue.Count}" : "";
            y = AddSectionHeader($"TAMİR PERONLARI ({mgr.ActiveRepairCount}/{mgr.TotalBayCapacity}){queueSuffix}", y);

            for (int i = 0; i < mgr.Bays.Count; i++)
            {
                var bay = mgr.Bays[i];
                if (bay == null) continue;
                bool repairing = bay.BayState == RepairBayState.Repairing;

                if (repairing)
                {
                    OwnedVehicleUnit veh = fleet != null ? fleet.GetVehicleByUnitId(bay.repairingVehicleUnitId) : null;
                    string vName = veh != null ? veh.displayName : bay.repairingVehicleUnitId;
                    float rem = Mathf.Max(0f, bay.remainingSeconds);

                    GameObject card = AddScrollCard(y, 146f, ModernPalette.CardWarm);
                    UIStyleHelper.CreateLabel(
                        card.transform, "Title", $"Peron #{bay.bayId} • {vName}",
                        19, 24, ModernPalette.TextInk, TextAnchor.MiddleLeft,
                        new Vector2(0.03f, 0.62f), new Vector2(0.68f, 0.92f));

                    ModernUIKit.CreateCountdownBadge(
                        card.transform, "BayTimer", rem,
                        new Vector2(0.70f, 0.64f), new Vector2(0.97f, 0.90f));

                    ModernUIKit.CreateModernProgressBar(
                        card.transform, "BayBar", bay.NormalizedProgress, ModernPalette.RepairGreen,
                        new Vector2(0.03f, 0.30f), new Vector2(0.80f, 0.50f));

                    UIStyleHelper.CreateLabel(
                        card.transform, "Pct", $"%{bay.NormalizedProgress * 100f:0}",
                        16, 20, ModernPalette.RepairGreen, TextAnchor.MiddleRight,
                        new Vector2(0.82f, 0.28f), new Vector2(0.97f, 0.52f));

                    UIStyleHelper.CreateLabel(
                        card.transform, "Sub", "Onarım sürüyor — tamamlandığında araç otomatik filoya döner.",
                        14, 17, ModernPalette.TextMuted, TextAnchor.MiddleLeft,
                        new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.27f));

                    y -= 158f;
                }
                else
                {
                    GameObject card = AddScrollCard(y, 92f, ModernPalette.CardWhite);
                    UIStyleHelper.CreateLabel(
                        card.transform, "Title", $"Peron #{bay.bayId} • Araç Bekliyor",
                        18, 22, ModernPalette.TextInk, TextAnchor.MiddleLeft,
                        new Vector2(0.03f, 0.14f), new Vector2(0.70f, 0.86f));
                    ModernUIKit.CreateStatusBadge(
                        card.transform, "ReadyBadge", "MÜSAİT",
                        ModernPalette.CardMint, ModernPalette.PrimaryTeal,
                        new Vector2(0.72f, 0.22f), new Vector2(0.97f, 0.78f), out _, 13, 17);
                    y -= 104f;
                }
            }

            // 3. ARAC BAKIM & SAGLIK KARTLARI
            y = AddSectionHeader("ARAÇ BAKIM & SAĞLIK DURUMU", y);

            if (fleet != null && fleet.OwnedVehicles != null && fleet.OwnedVehicles.Count > 0)
            {
                for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
                {
                    var veh = fleet.OwnedVehicles[i];
                    if (veh == null) continue;
                    string uId = veh.unitId;
                    float wear = Mathf.Clamp(veh.wearLevel, 0f, 100f);
                    float health = Mathf.Clamp(100f - wear, 0f, 100f);
                    VehicleWearTier tier = RepairShopManager.GetWearTier(wear);
                    bool inRepair = mgr.IsVehicleInRepairOrQueue(uId);
                    bool canRepair = mgr.IsActive && !veh.isInCarWash && !inRepair &&
                                     (wear >= RepairShopManager.MIN_WEAR_TO_REPAIR || veh.isOutOfService);

                    double cost = mgr.GetRepairCostForVehicle(veh, out _);
                    if (veh.isOutOfService && cost <= 0) cost = 120;

                    var tierCfg = fleet.GetTierConfig(veh.tierIndex);
                    Sprite preview = tierCfg != null ? tierCfg.previewIcon : null;

                    Color tierCol = inRepair ? ModernPalette.UpgradeBlue
                        : (tier == VehicleWearTier.CriticalRepair ? ModernPalette.DangerRed
                        : (tier == VehicleWearTier.NeedsMaintenance ? ModernPalette.WarningOrange
                        : (tier == VehicleWearTier.LightWear ? ModernPalette.AmberGold : ModernPalette.RepairGreen)));
                    string badgeTxt = inRepair ? "TAMİRDE" : RepairShopManager.GetWearTierLabel(wear);

                    Color cardBg = tier == VehicleWearTier.CriticalRepair ? ModernPalette.CardWarm : ModernPalette.CardWhite;
                    GameObject card = AddScrollCard(y, 214f, cardBg);

                    ModernUIKit.PopulateVehicleCardHeader(
                        card.transform, veh.displayName, preview, badgeTxt, tierCol, 0.67f, 0.94f);

                    // Arac Sagligi Progress Bar
                    UIStyleHelper.CreateLabel(
                        card.transform, "HealthLbl", $"Araç Sağlığı: %{health:0}",
                        15, 19, ModernPalette.TextInk, TextAnchor.MiddleLeft,
                        new Vector2(0.03f, 0.46f), new Vector2(0.55f, 0.64f));

                    string estNote = canRepair
                        ? $"Süre: ~{mgr.GetEstimatedRepairDurationSeconds(wear):0} sn"
                        : FleetManager.GetVehicleStateLabel(fleet.GetVehicleState(veh));
                    UIStyleHelper.CreateLabel(
                        card.transform, "EstTxt", estNote,
                        14, 18, ModernPalette.TextMuted, TextAnchor.MiddleRight,
                        new Vector2(0.55f, 0.46f), new Vector2(0.97f, 0.64f));

                    ModernUIKit.CreateModernProgressBar(
                        card.transform, "HealthBar", health / 100f, tierCol,
                        new Vector2(0.03f, 0.33f), new Vector2(0.97f, 0.44f));

                    // Alt Satir: Tamir Maliyeti + Yesil Tamir Butonu
                    string costStr = canRepair ? $"Tamir Maliyeti: ₺{cost:N0}" : (inRepair ? "Tamir peronunda işlem görüyor" : "Bakım gerektirmiyor");
                    UIStyleHelper.CreateLabel(
                        card.transform, "CostLbl", costStr,
                        15, 19, ModernPalette.TextMuted, TextAnchor.MiddleLeft,
                        new Vector2(0.03f, 0.07f), new Vector2(0.55f, 0.28f));

                    string btnText;
                    if (veh.isInCarWash) btnText = "YIKAMADA";
                    else if (inRepair) btnText = "BAKIMDA";
                    else if (!mgr.IsActive) btnText = "ATÖLYE PASİF";
                    else if (!canRepair) btnText = "SAĞLAM";
                    else btnText = $"TAMİR ET (₺{cost:N0})";

                    ModernButtonVariant repVar = canRepair ? ModernButtonVariant.Repair : ModernButtonVariant.Disabled;
                    Button repBtn = ModernUIKit.CreateModernButton(
                        card.transform, "BtnRepair", btnText,
                        repVar,
                        new Vector2(0.57f, 0.06f), new Vector2(0.97f, 0.29f),
                        out _, canRepair ? "repair" : null, canRepair, 15, 19);
                    repBtn.onClick.AddListener(() =>
                    {
                        string msg = "Tamir başlatılamadı.";
                        if (RepairShopManager.Instance != null && RepairShopManager.Instance.TryStartVehicleRepair(uId, out msg))
                        {
                            UIManager.Instance?.ShowToast(msg, isWarning: false);
                            UIManager.Instance?.RefreshAllUI();
                            RefreshAll();
                        }
                        else
                        {
                            UIManager.Instance?.ShowToast(msg, isWarning: true);
                        }
                    });

                    y -= 228f;
                }
            }
            else
            {
                GameObject empty = ModernUIKit.CreateEmptyState(_scrollContent, $"EmptyVeh_{_dynamicObjects.Count}", y, "Garajda kayıtlı araç bulunmuyor.", "info");
                _dynamicObjects.Add(empty);
                y -= 128f;
            }

            if (_scrollContent != null)
                _scrollContent.sizeDelta = new Vector2(0f, Mathf.Max(300f, Mathf.Abs(y) + 22f));
        }

        private void HandlePurchaseClicked()
        {
            if (RepairShopManager.Instance != null && RepairShopManager.Instance.TryPurchaseShop(out string msg))
            {
                UIManager.Instance?.ShowToast(msg, isWarning: false);
                UIManager.Instance?.RefreshAllUI();
                RefreshAll();
            }
            else
            {
                ActionFeedbackManager.ShowBlockedFeedback(
                    ActionRequirementChecker.CheckGenericMoneyOrLevel(
                        "Araç Tamir Atölyesi",
                        false,
                        RepairShopManager.SHOP_REQUIRED_PLAYER_LEVEL,
                        RepairShopManager.SHOP_PURCHASE_COST));
            }
        }

        private void HandleUpgradeClicked()
        {
            var mgr = RepairShopManager.Instance;
            if (mgr == null) return;

            if (mgr.TryUpgradeShop(out string msg))
            {
                UIManager.Instance?.ShowToast(msg, isWarning: false);
                UIManager.Instance?.RefreshAllUI();
                RefreshAll();
                return;
            }

            bool isMax = mgr.ShopLevel >= mgr.MaxShopLevel;
            var nextCfg = RepairShopManager.GetLevelConfig(mgr.ShopLevel + 1);
            ActionFeedbackManager.ShowBlockedFeedback(
                ActionRequirementChecker.CheckGenericMoneyOrLevel(
                    "Tamir Atölyesi Yükseltme",
                    isMax,
                    isMax ? 0 : nextCfg.requiredPlayerLevel,
                    isMax ? 0 : nextCfg.upgradeCost));
        }

        private void HandleToggleActiveClicked()
        {
            var mgr = RepairShopManager.Instance;
            if (mgr == null) return;
            AudioManager.Instance?.PlayClick();
            mgr.SetShopActive(!mgr.IsActive);
            UIManager.Instance?.ShowToast(
                mgr.IsActive ? "Tamir Atölyesi aktif edildi." : "Tamir Atölyesi pasife alındı (devam eden işler tamamlanır).",
                isWarning: false);
            UIManager.Instance?.RefreshAllUI();
            RefreshAll();
        }

        private void HandleRepairAllClicked()
        {
            var mgr = RepairShopManager.Instance;
            if (mgr == null) return;
            AudioManager.Instance?.PlayClick();
            if (mgr.TryRepairAllVehicles(out _, out _, out string msg))
            {
                UIManager.Instance?.ShowToast(msg, isWarning: false);
                UIManager.Instance?.RefreshAllUI();
                RefreshAll();
            }
            else
            {
                UIManager.Instance?.ShowToast(msg, isWarning: true);
            }
        }
    }
}
