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
    public partial class UIManager : MonoBehaviour
    {
        private UIRollingNumber _cachedXpRoll;
        private UIRollingNumber _cachedMoneyRoll;
        private string _cachedCompanyName;
        private int _lastRefreshFrame = -1;

        public void RefreshAllUI()
        {
            // Ayni kare icinde birden fazla event (OnMoneyChanged + OnStateChanged + OnOrderCompleted)
            // tetiklendiginde UI'nin 3-4 kez ust uste rebuild olmasini engelle
            int frame = Time.frameCount;
            if (_lastRefreshFrame == frame) return;
            _lastRefreshFrame = frame;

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

            // 1. Ust HUD (Birlesik 2 Satirli — cache'lenmis UIRollingNumber ile sifir GetComponent)
            if (txtCompanyLevel != null) txtCompanyLevel.text = $"Lv.{companyLevel}";
            if (txtXpProgress != null)
            {
                if (_cachedXpRoll == null)
                {
                    _cachedXpRoll = txtXpProgress.GetComponent<UIRollingNumber>();
                    if (_cachedXpRoll == null) _cachedXpRoll = txtXpProgress.gameObject.AddComponent<UIRollingNumber>();
                }
                _cachedXpRoll.Configure("", $" / {xpToNext:N0}", 0.32f);
                _cachedXpRoll.SetValue(xpInLevel);
            }
            if (sliderCompanyXp != null) sliderCompanyXp.value = xpProgress;
            if (txtMoney != null)
            {
                if (_cachedMoneyRoll == null)
                {
                    _cachedMoneyRoll = txtMoney.GetComponent<UIRollingNumber>();
                    if (_cachedMoneyRoll == null)
                    {
                        _cachedMoneyRoll = txtMoney.gameObject.AddComponent<UIRollingNumber>();
                        _cachedMoneyRoll.Configure("₺", "", 0.35f);
                    }
                }
                _cachedMoneyRoll.SetValue(eco.CurrentMoney);
            }
            SetGems(eco.CurrentGems);
            if (btnDailyGift != null) btnDailyGift.gameObject.SetActive(false);
            if (dailyGiftBadge != null) dailyGiftBadge.SetActive(eco.IsDailyGiftAvailable);

            if (_topHud != null)
            {
                if (_topHud.TotalDeliveriesText != null) _topHud.TotalDeliveriesText.text = NumberFormatter.FormatCompact(deliveries);
                if (_topHud.DailyIncomeText != null) _topHud.DailyIncomeText.text = NumberFormatter.FormatMoneyCompact(eco.TotalEarned);
                SetNextRewardCountdown(eco.GetTimeUntilNextDailyGift(), eco.IsDailyGiftAvailable);

                if (string.IsNullOrEmpty(_cachedCompanyName))
                    _cachedCompanyName = PlayerPrefs.GetString(PREF_COMPANY_NAME, "CourierBoss");
                SetPlayerDisplayName(_cachedCompanyName);
            }

            var simMgr = CompanySimulationManager.Instance;
            if (simMgr != null)
            {
                float repScore = simMgr.GetCompanyOverallReputation();
                float satScore = simMgr.CustomerSatisfaction;
                SetReputation(repScore);
                SetSatisfaction(satScore);
            }

            int readyGoalsBadge = RetentionAndEventsManager.Instance != null ? RetentionAndEventsManager.Instance.GetClaimableGoalsCount() : 0;
            int pendingGoalsCount = RetentionAndEventsManager.Instance != null ? RetentionAndEventsManager.Instance.GetPendingGoalsCount() : 0;
            int urgentOffersBadge = CommercialSystemsManager.Instance != null ? CommercialSystemsManager.Instance.UrgentOffers.Count : 0;
            SetTopBadges(urgentOffersBadge, readyGoalsBadge);

            int claimableMapCount = RegionQuestManager.Instance != null ? RegionQuestManager.Instance.GetClaimableQuestCount() : 0;
            int pendingMapCount = RegionQuestManager.Instance != null ? RegionQuestManager.Instance.GetPendingQuestCount() : 0;
            if (navButtons != null && navButtons.Count > 4 && navButtons[4] != null)
            {
                ProfileShortcutsUI.SetMiniRedDot(navButtons[4].transform, "MapTab_MiniRedDot", claimableMapCount > 0 || pendingMapCount > 0);
            }

            SetSideBadge(_badgeQuestsSide, _txtBadgeQuestsSide, readyGoalsBadge, pendingGoalsCount > 0);
            if (_txtOpenQuests != null)
                _txtOpenQuests.text = readyGoalsBadge > 0 ? $"GÖREVLER ({readyGoalsBadge})" : "GÖREVLER";

            int readyNonGoals = RetentionAndEventsManager.Instance != null
                ? Mathf.Max(0, RetentionAndEventsManager.Instance.GetReadyToClaimCount() - readyGoalsBadge)
                : 0;
            int companyBadgeCnt = readyNonGoals + urgentOffersBadge;
            SetSideBadge(_badgeCompanySide, _txtBadgeCompanySide, companyBadgeCnt, pendingGoalsCount > 0 || urgentOffersBadge > 0);
            if (_txtOpenCompanyHub != null)
                _txtOpenCompanyHub.text = companyBadgeCnt > 0 ? $"ŞİRKET ({companyBadgeCnt})" : "ŞİRKET";

            // Profil avatar sag ust kosesi: giris serisi bildirimi
            bool streakReady = LoginStreakManager.Instance != null && LoginStreakManager.Instance.CanClaimToday;
            if (_topHud != null && _topHud.ProfileButton != null)
            {
                ProfileShortcutsUI.SetMiniRedDot(_topHud.ProfileButton.transform, "Profile_MiniRedDot", streakReady);
            }
            ProfileShortcutsUI.RefreshBadges(panelProfile);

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

            // Alt bar 5. sekme: Haritalar
            if (navButtonLabels != null && navButtonLabels.Count > 4 && navButtonLabels[4] != null)
            {
                navButtonLabels[4].text = "Haritalar";
            }

            // 3. Aktif Cekmece Paneli
            if (_activeTab == GameTab.Vehicles) RefreshVehiclesPanel();
            else if (_activeTab == GameTab.Warehouses) RefreshWarehousesPanel();
            else if (_activeTab == GameTab.CarWash) _carWashPanelUI?.RefreshAll();
            else if (_activeTab == GameTab.Profile) RefreshProfilePanel(deliveries, companyLevel, estHourly);
        }

        private string _selectedVehicleFilterCompanyId = ""; // "" = Tumu
        private bool _isVehicleFilterDropdownOpen;
        private GameObject _ownedVehicleListRoot;
        private Button _btnVehicleFilterToggle;
        private Text _txtVehicleFilterToggle;
        private GameObject _vehicleFilterDropdownPanel;
        private Transform _ownedVehicleFilterRow;
        private Transform _ownedVehicleScrollContent;

        private void RefreshVehiclesPanel()
        {
            var eco = EconomyManager.Instance;
            var fleet = FleetManager.Instance;
            if (eco == null || fleet == null) return;

            if (txtFleetHeader != null)
            {
                int washCount = CarWashManager.Instance != null ? (CarWashManager.Instance.ActiveWashingBayCount + CarWashManager.Instance.WashQueue.Count) : 0;
                int lowFuelCnt = 0;
                int brokenCnt = 0;
                int idleDrvCnt = 0;
                if (fleet.OwnedVehicles != null)
                {
                    for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
                    {
                        var v = fleet.OwnedVehicles[i];
                        if (v == null) continue;
                        if (v.isOutOfService) brokenCnt++;
                        else if (v.assignedDriverId >= 0 && v.fuelLevel < 25f && fleet.GetTierFuelTankLitres(v.tierIndex) > 0.1f) lowFuelCnt++;
                    }
                }
                if (fleet.HiredDrivers != null)
                {
                    for (int i = 0; i < fleet.HiredDrivers.Count; i++)
                    {
                        var d = fleet.HiredDrivers[i];
                        if (d != null && !d.IsAssignedToVehicle && !d.IsAssignedToCarWash && !d.isOnLeave) idleDrvCnt++;
                    }
                }

                string washNote = washCount > 0 ? $"  •  Yıkamada: {washCount}" : "";
                string tipNote = "";
                if (brokenCnt > 0) tipNote = $"\n<size=20><color=#FCD34D>⚠ {brokenCnt} araç arızalı — Tamir Atölyesi'ne gönder!</color></size>";
                else if (lowFuelCnt > 0) tipNote = $"\n<size=20><color=#FCD34D>⛽ {lowFuelCnt} araç yakıtsız — ikmal yap!</color></size>";
                else if (idleDrvCnt > 0 && fleet.GetAvailableVehicleCount() > 0) tipNote = $"\n<size=20><color=#93C5FD>💡 {idleDrvCnt} şoför boşta — araca ata!</color></size>";
                else if (fleet.TotalOwnedVehicles >= fleet.MaxVehicleSlots) tipNote = "\n<size=20><color=#86EFAC>★ Filo tam kapasitede! Depo yükselterek büyüt.</color></size>";

                txtFleetHeader.supportRichText = true;
                txtFleetHeader.text = $"Araç: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots}  •  Yolda: {fleet.ActiveCourierCount}{washNote}{tipNote}";
            }

            if (btnOpenVehicleGallery != null && txtOpenVehicleGallery != null)
            {
                bool galOpen = fleet.IsGalleryAccessible(out int reqGalLvl, out _);
                txtOpenVehicleGallery.text = galOpen
                    ? $"ARAÇ SATIN AL ({fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots})"
                    : $"🔒 ARAÇ SATIN AL (Oyuncu Sv.{reqGalLvl} Gerekli)";
                Image galOpenBg = btnOpenVehicleGallery.GetComponent<Image>();
                if (galOpenBg != null) galOpenBg.color = galOpen ? new Color(0.149f, 0.729f, 0.424f, 1f) : new Color(0.243f, 0.365f, 0.510f, 1f);
                btnOpenVehicleGallery.interactable = true;
            }

            // Hiz ve Gelir seviye yukseltme butonlari artik kaldirildi (degisimler arac/yonetici/bolgeden gelir)
            if (btnUpgradeSpeed != null) btnUpgradeSpeed.gameObject.SetActive(false);
            if (btnUpgradeIncome != null) btnUpgradeIncome.gameObject.SetActive(false);
            if (btnUpgradeGallery != null) btnUpgradeGallery.gameObject.SetActive(false);
            if (btnUpgradeFleet != null) btnUpgradeFleet.gameObject.SetActive(false);

            RefreshOwnedVehiclesSection(fleet);
        }

        private void EnsureOwnedVehiclesSection()
        {
            if (_ownedVehicleListRoot != null || panelVehicles == null) return;

            GameObject root = new GameObject("Owned_Vehicles_Section", typeof(RectTransform));
            root.transform.SetParent(panelVehicles.transform, false);
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0f, 0f);
            rootRt.anchorMax = new Vector2(1f, 0.806f);
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Acilir-kapanir bolge filtre dropdown butonu (sol %53, "+ Arac Satin Al" ile yan yana)
            Sprite pillSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : _sharedCardSprite;
            Sprite spr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
            Image toggleImg = UIStyleHelper.CreatePanel(
                root.transform, "Btn_Company_Filter_Dropdown",
                UITheme.Current.pillBg, pillSpr,
                new Vector2(0.03f, 0.920f), new Vector2(0.54f, 1f), true);
            toggleImg.type = Image.Type.Sliced;
            toggleImg.pixelsPerUnitMultiplier = 1f;
            Outline filtOl = toggleImg.gameObject.AddComponent<Outline>();
            filtOl.effectColor = UITheme.Current.glassBorder;
            filtOl.effectDistance = new Vector2(1f, -1f);
            _txtVehicleFilterToggle = UIStyleHelper.CreateLabel(
                toggleImg.transform, "Lbl", "Bölge: Tümü  ▾", 14, 20,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.Bold);
            _txtVehicleFilterToggle.fontStyle = FontStyle.Bold;
            _btnVehicleFilterToggle = toggleImg.gameObject.AddComponent<Button>();
            _btnVehicleFilterToggle.targetGraphic = toggleImg;
            _btnVehicleFilterToggle.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                _isVehicleFilterDropdownOpen = !_isVehicleFilterDropdownOpen;
                if (_vehicleFilterDropdownPanel != null)
                {
                    _vehicleFilterDropdownPanel.SetActive(_isVehicleFilterDropdownOpen);
                    _vehicleFilterDropdownPanel.transform.SetAsLastSibling();
                }
                UpdateVehicleFilterToggleLabel();
            });

            // ScrollView (alinan araclarin listesi — temiz #EBF0F5 arka plan)
            GameObject scrollGo = new GameObject("Owned_Vehicles_Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            scrollGo.transform.SetParent(root.transform, false);
            RectTransform sRt = scrollGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0.908f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            // Dropdown acilir liste katmani (tam ustte acilir, dinamik yukseklik)
            GameObject ddGo = new GameObject("Company_Filter_DropdownList", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            ddGo.transform.SetParent(root.transform, false);
            RectTransform ddRt = ddGo.GetComponent<RectTransform>();
            ddRt.anchorMin = new Vector2(0.02f, 0.912f);
            ddRt.anchorMax = new Vector2(0.98f, 0.912f);
            ddRt.pivot = new Vector2(0.5f, 1f);
            ddRt.anchoredPosition = Vector2.zero;
            ddRt.sizeDelta = Vector2.zero;
            Image ddBg = ddGo.GetComponent<Image>();
            ddBg.sprite = spr;
            ddBg.type = Image.Type.Sliced;
            ddBg.color = new Color(0.110f, 0.239f, 0.408f, 0.99f);
            Outline ddOut = ddGo.AddComponent<Outline>();
            ddOut.effectColor = new Color(0.620f, 0.698f, 0.776f, 0.85f);
            ddOut.effectDistance = new Vector2(1.5f, -1.5f);
            ModernUIKit.AddSoftShadow(ddGo, -5f);
            VerticalLayoutGroup ddVl = ddGo.GetComponent<VerticalLayoutGroup>();
            ddVl.spacing = 8f;
            ddVl.padding = new RectOffset(12, 12, 12, 12);
            ddVl.childControlWidth = true;
            ddVl.childControlHeight = true;
            ddVl.childForceExpandWidth = true;
            ddVl.childForceExpandHeight = false;
            ContentSizeFitter ddCsf = ddGo.GetComponent<ContentSizeFitter>();
            ddCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _ownedVehicleFilterRow = ddGo.transform;
            _vehicleFilterDropdownPanel = ddGo;
            ddGo.SetActive(false);

            Image sBg = scrollGo.GetComponent<Image>();
            sBg.color = new Color(0.922f, 0.941f, 0.961f, 1f); // #EBF0F5
            scrollGo.GetComponent<Mask>().showMaskGraphic = true;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform cRt = contentGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vl = contentGo.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 20f;
            vl.padding = new RectOffset(18, 18, 18, 22);
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = cRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;

            _ownedVehicleScrollContent = contentGo.transform;
            _ownedVehicleListRoot = root;
        }

        private void RefreshOwnedVehiclesSection(FleetManager fleet)
        {
            EnsureOwnedVehiclesSection();
            if (_ownedVehicleFilterRow == null || _ownedVehicleScrollContent == null) return;

            // SetParent(null) sart: Destroy() frame sonunda calistigi icin ayni frame'deki LayoutGroup'ta hayalet bosluk kalmasin!
            for (int i = _ownedVehicleFilterRow.childCount - 1; i >= 0; i--)
            {
                Transform ch = _ownedVehicleFilterRow.GetChild(i);
                ch.SetParent(null, false);
                Destroy(ch.gameObject);
            }

            var regMgr = RegionManager.Instance;
            AddVehicleFilterChip("TÜMÜ", "");
            if (regMgr != null && regMgr.Regions != null)
            {
                for (int i = 0; i < regMgr.Regions.Count; i++)
                {
                    var r = regMgr.Regions[i];
                    if (r == null || !r.isUnlocked) continue;
                    string labelName = string.IsNullOrEmpty(r.regionName) ? $"Bölge {i + 1}" : $"{r.regionName} Lojistik";
                    AddVehicleFilterChip(labelName, r.regionId);
                }
            }

            for (int i = _ownedVehicleScrollContent.childCount - 1; i >= 0; i--)
            {
                Transform ch = _ownedVehicleScrollContent.GetChild(i);
                ch.SetParent(null, false);
                Destroy(ch.gameObject);
            }

            var list = fleet.OwnedVehicles;
            if (list == null) return;

            int shown = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var unit = list[i];
                if (unit == null) continue;
                string compId = string.IsNullOrEmpty(unit.regionCompanyId) ? "reg_center" : unit.regionCompanyId;
                if (!string.IsNullOrEmpty(_selectedVehicleFilterCompanyId) && !IsSameStarterRegion(compId, _selectedVehicleFilterCompanyId))
                    continue;

                VehicleTierConfig tier = (fleet.VehicleTiers != null && unit.tierIndex >= 0 && unit.tierIndex < fleet.VehicleTiers.Count)
                    ? fleet.VehicleTiers[unit.tierIndex]
                    : null;

                CreateOwnedVehicleCard(unit, tier, compId, regMgr);
                shown++;
            }

            if (shown == 0)
            {
                GameObject emptyGo = new GameObject("Empty", typeof(RectTransform), typeof(LayoutElement));
                emptyGo.transform.SetParent(_ownedVehicleScrollContent, false);
                emptyGo.GetComponent<LayoutElement>().preferredHeight = 76f;
                UIStyleHelper.CreateLabel(emptyGo.transform, "Txt", "Bu şirkete ait araç yok.", 14, 18,
                    DesignSystem.ColorTokens.Text.Secondary, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, UIFontWeight.Regular);
            }
        }

        private static bool IsSameStarterRegion(string a, string b)
        {
            if (a == b) return true;
            bool aStarter = a == "reg_center" || a == "reg_kucuk_mahalle" || string.IsNullOrEmpty(a);
            bool bStarter = b == "reg_center" || b == "reg_kucuk_mahalle" || string.IsNullOrEmpty(b);
            return aStarter && bStarter;
        }

        private void AddVehicleFilterChip(string label, string companyId)
        {
            bool active = _selectedVehicleFilterCompanyId == companyId;
            Color bg = active ? new Color(0.149f, 0.729f, 0.424f, 1f) : new Color(0.169f, 0.286f, 0.431f, 1f);
            Sprite spr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
            Image img = UIStyleHelper.CreatePanel(_ownedVehicleFilterRow, $"Chip_{label}", bg, spr, Vector2.zero, Vector2.one, true);
            img.pixelsPerUnitMultiplier = 1.15f;
            LayoutElement le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 76f;
            le.preferredHeight = 76f;
            Text lbl = UIStyleHelper.CreateLabel(img.transform, "Lbl", label, 18, 24, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), UIFontWeight.Bold);
            lbl.fontStyle = FontStyle.Bold;
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                _selectedVehicleFilterCompanyId = companyId;
                _isVehicleFilterDropdownOpen = false;
                if (_vehicleFilterDropdownPanel != null) _vehicleFilterDropdownPanel.SetActive(false);
                if (FleetManager.Instance != null)
                {
                    FleetManager.Instance.ActivePurchaseCompanyId = string.IsNullOrEmpty(companyId) ? "reg_kucuk_mahalle" : companyId;
                    UpdateVehicleFilterToggleLabel();
                    RefreshOwnedVehiclesSection(FleetManager.Instance);
                }
            });
        }

        private void UpdateVehicleFilterToggleLabel()
        {
            if (_txtVehicleFilterToggle == null) return;
            string name = "Tümü";
            if (!string.IsNullOrEmpty(_selectedVehicleFilterCompanyId) && RegionManager.Instance != null && RegionManager.Instance.Regions != null)
            {
                for (int i = 0; i < RegionManager.Instance.Regions.Count; i++)
                {
                    var r = RegionManager.Instance.Regions[i];
                    if (r != null && r.regionId == _selectedVehicleFilterCompanyId)
                    {
                        name = string.IsNullOrEmpty(r.regionName) ? "Şirket" : $"{r.regionName} Lojistik";
                        break;
                    }
                }
            }
            string arrow = _isVehicleFilterDropdownOpen ? "▴" : "▾";
            _txtVehicleFilterToggle.text = $"Bölge: {name}  {arrow}";
        }

        private void CreateOwnedVehicleCard(OwnedVehicleUnit unit, VehicleTierConfig tier, string compId, RegionManager regMgr)
        {
            Sprite cardSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
            GameObject card = new GameObject($"VehCard_{unit.unitId}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            card.transform.SetParent(_ownedVehicleScrollContent, false);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 268f);
            LayoutElement le = card.GetComponent<LayoutElement>();
            le.minHeight = 268f;
            le.preferredHeight = 268f;
            le.flexibleHeight = 0f;

            Image cardImg = card.GetComponent<Image>();
            cardImg.sprite = cardSpr;
            cardImg.type = Image.Type.Sliced;
            cardImg.pixelsPerUnitMultiplier = 0.90f;
            cardImg.color = new Color(0.953f, 0.965f, 0.980f, 1f); // #F3F6FA

            Outline cardOut = card.AddComponent<Outline>();
            cardOut.effectColor = new Color(0.620f, 0.698f, 0.776f, 0.55f); // #9EB2C6
            cardOut.effectDistance = new Vector2(1.25f, -1.25f);

            Shadow cardSh = card.AddComponent<Shadow>();
            cardSh.effectColor = new Color(0.06f, 0.11f, 0.18f, 0.09f);
            cardSh.effectDistance = new Vector2(0f, -4f);

            // Sol: buyuk kare yuvarlatilmis arac fotografi cercevesi (#F7F7F2)
            Image photoBg = UIStyleHelper.CreatePanel(card.transform, "PhotoFrame", new Color(0.969f, 0.969f, 0.949f, 1f), cardSpr,
                new Vector2(0.022f, 0.10f), new Vector2(0.242f, 0.90f), false);
            photoBg.pixelsPerUnitMultiplier = 1.25f;
            Outline frameOut = photoBg.gameObject.AddComponent<Outline>();
            frameOut.effectColor = new Color(0.827f, 0.863f, 0.902f, 0.75f);
            frameOut.effectDistance = new Vector2(1f, -1f);
            if (tier != null && tier.previewIcon != null)
            {
                Image photo = new GameObject("Photo", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                photo.transform.SetParent(photoBg.transform, false);
                RectTransform pRt = photo.rectTransform;
                pRt.anchorMin = new Vector2(0.04f, 0.04f);
                pRt.anchorMax = new Vector2(0.96f, 0.96f);
                pRt.offsetMin = Vector2.zero;
                pRt.offsetMax = Vector2.zero;
                photo.sprite = tier.previewIcon;
                photo.preserveAspect = true;
                photo.raycastTarget = false;
            }

            string companyLabel = "Merkez Lojistik";
            if (regMgr != null && regMgr.Regions != null)
            {
                for (int r = 0; r < regMgr.Regions.Count; r++)
                {
                    if (regMgr.Regions[r] != null && regMgr.Regions[r].regionId == compId)
                    {
                        companyLabel = regMgr.Regions[r].regionName;
                        break;
                    }
                }
            }

            string idealCargo = Delivery.DeliveryManager.GetIdealCargoLabelForTier(unit.tierIndex);
            string title = string.IsNullOrEmpty(unit.displayName) ? (tier != null ? tier.tierName : unit.unitId) : unit.displayName;
            string speedVal = tier != null ? $"{tier.speedMultiplier:0.00}x" : "1.00x";

            // Orta: buyuk bold isim ve rich-text okunakli satirlar
            Text tLbl = UIStyleHelper.CreateLabel(card.transform, "Title", title, 26, 38, new Color(0.078f, 0.153f, 0.243f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.268f, 0.56f), new Vector2(0.678f, 0.90f), UIFontWeight.Bold);
            tLbl.fontStyle = FontStyle.Bold;

            Text statsLbl = UIStyleHelper.CreateLabel(card.transform, "Stats",
                $"<color=#4B5F75>Sv.</color><b><color=#14273E>{unit.tierIndex + 1}</color></b>  •  <color=#4B5F75>İdeal:</color> <b><color=#14273E>{idealCargo}</color></b>\n" +
                $"<color=#4B5F75>Hız:</color> <b><color=#14273E>{speedVal}</color></b>  •  <color=#4B5F75>{companyLabel}</color>",
                19, 26, new Color(0.294f, 0.373f, 0.459f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.268f, 0.12f), new Vector2(0.678f, 0.53f), UIFontWeight.Regular);
            statsLbl.supportRichText = true;
            statsLbl.lineSpacing = 1.28f;

            // Sag: durum rozeti (Arac Satin Al butonlariyla ayni yuvarlatilmis 3D alt golgeli stil)
            string statusText;
            Color statusBg;
            Color statusSh;
            if (unit.isOutOfService)
            {
                statusText = "ARIZALI";
                statusBg = new Color(0.871f, 0.259f, 0.259f, 1f);
                statusSh = new Color(0.631f, 0.157f, 0.157f, 1f);
            }
            else if (unit.isInMaintenance)
            {
                statusText = "TAMİRDE";
                statusBg = new Color(0.902f, 0.608f, 0.118f, 1f);
                statusSh = new Color(0.651f, 0.412f, 0.043f, 1f);
            }
            else if (unit.isInCarWash)
            {
                statusText = "YIKAMADA";
                statusBg = new Color(0.196f, 0.510f, 0.965f, 1f);
                statusSh = new Color(0.114f, 0.306f, 0.847f, 1f);
            }
            else if (unit.assignedDriverId >= 0)
            {
                statusText = "YOLDA";
                statusBg = new Color(0.149f, 0.729f, 0.424f, 1f); // #26BA6C
                statusSh = new Color(0.094f, 0.522f, 0.294f, 1f); // #18854B
            }
            else
            {
                statusText = "GARAJDA";
                statusBg = new Color(0.243f, 0.365f, 0.510f, 1f); // #3E5D82
                statusSh = new Color(0.149f, 0.239f, 0.345f, 1f);
            }

            Image badge = UIStyleHelper.CreatePanel(card.transform, "StatusBadge", statusBg, cardSpr,
                new Vector2(0.700f, 0.31f), new Vector2(0.974f, 0.69f), false);
            badge.pixelsPerUnitMultiplier = 0.90f;
            Shadow bSh = badge.gameObject.AddComponent<Shadow>();
            bSh.effectColor = statusSh;
            bSh.effectDistance = new Vector2(0f, -4f);

            Text bLbl = UIStyleHelper.CreateLabel(badge.transform, "Lbl", statusText, 18, 25, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.Bold);
            bLbl.fontStyle = FontStyle.Bold;

            // Arac kartina tiklayinca Hizli Yonetim penceresi acilir
            Button cardBtn = card.AddComponent<Button>();
            cardBtn.targetGraphic = cardImg;
            OwnedVehicleUnit capturedUnit = unit;
            VehicleTierConfig capturedTier = tier;
            cardBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                OpenVehicleQuickManageModal(capturedUnit, capturedTier);
            });
        }

        private GameObject _quickManageOverlay;

        private void OpenVehicleQuickManageModal(OwnedVehicleUnit unit, VehicleTierConfig tier)
        {
            if (unit == null) return;
            if (_quickManageOverlay != null)
            {
                Destroy(_quickManageOverlay);
                _quickManageOverlay = null;
            }

            Sprite spr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Vehicle_QuickManage_Overlay", DesignSystem.ColorTokens.Background.Overlay, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_quickManageOverlay != null) Destroy(_quickManageOverlay);
                _quickManageOverlay = null;
            });

            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "QuickCard", DesignSystem.ColorTokens.Background.Main, spr,
                new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.75f), true);
            card.pixelsPerUnitMultiplier = 0.85f;

            string title = string.IsNullOrEmpty(unit.displayName) ? (tier != null ? tier.tierName : unit.unitId) : unit.displayName;
            string compName = GetCompanyDisplayName(unit.regionCompanyId);
            string drvName = "Atanmadı";
            if (unit.assignedDriverId >= 0 && FleetManager.Instance != null)
            {
                var d = FleetManager.Instance.GetDriverById(unit.assignedDriverId);
                if (d != null && !string.IsNullOrEmpty(d.driverName)) drvName = d.driverName;
            }

            ModernModalTheme.ApplyUniformShell(
                card.transform, title, $"Sv.{unit.tierIndex + 1} • {compName}", "fast", closeIconSprite,
                () =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (_quickManageOverlay != null) Destroy(_quickManageOverlay);
                    _quickManageOverlay = null;
                });

            // Header'i 1px yukselt & koyu temaya uyarla
            Image cardBg = card.GetComponent<Image>();
            if (cardBg != null)
            {
                cardBg.sprite = UIKenneySkin.RoundedRectSprite;
                cardBg.type = Image.Type.Sliced;
                cardBg.pixelsPerUnitMultiplier = 1f;
                cardBg.color = UITheme.Current.backdropColor;
            }
            Transform qHdr = card.transform.Find("Uniform_ModalHeader");
            if (qHdr != null)
            {
                RectTransform hRt = qHdr.GetComponent<RectTransform>();
                if (hRt != null) hRt.offsetMax = new Vector2(0f, 1f);
            }

            // Madde madde, yuksek kontrastli arac bilgi karti
            Image infoBox = UIStyleHelper.CreatePanel(
                card.transform, "InfoBox", UITheme.Current.glassCardBg, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.05f, 0.43f), new Vector2(0.95f, 0.85f), false);
            infoBox.type = Image.Type.Sliced;
            infoBox.pixelsPerUnitMultiplier = 1f;
            Outline infoOl = infoBox.gameObject.AddComponent<Outline>();
            infoOl.effectColor = UITheme.Current.glassBorder;
            infoOl.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(infoBox.gameObject, -2.5f);

            string ideal = Delivery.DeliveryManager.GetIdealCargoLabelForTier(unit.tierIndex);
            string spd = tier != null ? $"{tier.speedMultiplier:0.0}x" : "1.0x";
            Color valGold = new Color(1.000f, 0.880f, 0.400f, 1f);
            Color lblCol = UITheme.Current.glassSubtitleText;
            CreateVehicleInfoRow(infoBox.transform, "Row_Driver", "•  Şoför", drvName, lblCol, Color.white, 0.80f, 0.94f);
            CreateVehicleInfoRow(infoBox.transform, "Row_Speed", "•  Hız", spd, lblCol, Color.white, 0.65f, 0.79f);
            CreateVehicleInfoRow(infoBox.transform, "Row_Ideal", "•  İdeal Kargo", ideal, lblCol, new Color(0.40f, 0.91f, 1f, 1f), 0.50f, 0.64f);
            CreateVehicleInfoRow(infoBox.transform, "Row_Deliveries", "•  Teslimat", $"{unit.deliveriesCompleted:N0}", lblCol, Color.white, 0.35f, 0.49f);
            CreateVehicleInfoRow(infoBox.transform, "Row_Earned", "•  Toplam Gelir", NumberFormatter.FormatMoneyCompact(unit.totalEarned), lblCol, valGold, 0.20f, 0.34f);
            CreateVehicleInfoRow(infoBox.transform, "Row_Company", "•  Bağlı Şirket", compName, lblCol, Color.white, 0.05f, 0.19f);

            // 4 Hizli Aksiyon Butonu (2x2 duzen)
            Button btnSwitchComp = ModernUIKit.CreateModernButton(
                card.transform, "Btn_SwitchCompany", "ŞİRKET\nDEĞİŞTİR",
                ModernButtonVariant.Primary,
                new Vector2(0.05f, 0.25f), new Vector2(0.48f, 0.39f),
                out Text lblSwitchComp, "company", true, 12, 16);
            StyleQuickManagePill(btnSwitchComp, lblSwitchComp, null);
            btnSwitchComp.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                CycleVehicleCompany(unit);
                SaveManager.Instance?.SaveGame();
                RefreshVehiclesPanel();
                OpenVehicleQuickManageModal(unit, tier);
            });

            Button btnAssignDriver = ModernUIKit.CreateModernButton(
                card.transform, "Btn_AssignDriver", "ŞOFÖR ATA",
                ModernButtonVariant.Upgrade,
                new Vector2(0.52f, 0.25f), new Vector2(0.95f, 0.39f),
                out Text lblAssignDrv, "users", true, 12, 16);
            StyleQuickManagePill(btnAssignDriver, lblAssignDrv, null);
            btnAssignDriver.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                int targetSlot = -1;
                if (FleetManager.Instance != null && FleetManager.Instance.OwnedVehicles != null)
                {
                    var owned = FleetManager.Instance.OwnedVehicles;
                    for (int idx = 0; idx < owned.Count; idx++)
                    {
                        if (owned[idx] == unit) { targetSlot = idx; break; }
                    }
                }
                DriverPoolPanelUI.SetPendingTargetVehicle(targetSlot);
                if (_quickManageOverlay != null) Destroy(_quickManageOverlay);
                _quickManageOverlay = null;
                SwitchTab(GameTab.Drivers);
            });

            Button btnRepair = ModernUIKit.CreateModernButton(
                card.transform, "Btn_QuickRepair", "TAMİR ATÖLYESİ",
                ModernButtonVariant.Secondary,
                new Vector2(0.05f, 0.08f), new Vector2(0.48f, 0.22f),
                out Text lblRepair, "repair", true, 11, 15);
            StyleQuickManagePill(btnRepair, lblRepair, new Color(0.243f, 0.365f, 0.510f, 1f));
            btnRepair.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_quickManageOverlay != null) Destroy(_quickManageOverlay);
                _quickManageOverlay = null;
                OpenRepairShop();
            });

            bool isIdleInGarage = unit.assignedDriverId < 0 && !unit.isInMaintenance && !unit.isInCarWash && !unit.isOutOfService && !unit.isOnCorporateContract;
            bool canSellInGarage = isIdleInGarage && !unit.isOnCorporateContract && !unit.isInCarWash && !unit.isInMaintenance;
            if (canSellInGarage)
            {
                double resale = FleetManager.Instance != null ? FleetManager.Instance.GetVehicleResaleValue(unit) : 0;
                Button btnSell = ModernUIKit.CreateModernButton(
                    card.transform, "Btn_SellVehicle", $"SAT ({NumberFormatter.FormatMoneyCompact(resale)})",
                    ModernButtonVariant.Danger,
                    new Vector2(0.52f, 0.08f), new Vector2(0.95f, 0.22f),
                    out Text lblSell, "coin", true, 12, 16);
                StyleQuickManagePill(btnSell, lblSell, null);
                btnSell.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (FleetManager.Instance == null) return;
                    if (FleetManager.Instance.OwnedVehicles.Count <= 1)
                    {
                        ShowToast("Filoda en az 1 araç kalmalı.", isWarning: true);
                        return;
                    }
                    ShowSellVehicleConfirmModal(unit, tier);
                });
            }
            else
            {
                Button btnGarage = ModernUIKit.CreateModernButton(
                    card.transform, "Btn_SendGarage",
                    isIdleInGarage ? "GARAJDA" : "GARAJA ÇEK",
                    isIdleInGarage ? ModernButtonVariant.Disabled : ModernButtonVariant.Repair,
                    new Vector2(0.52f, 0.08f), new Vector2(0.95f, 0.22f),
                    out Text lblGarage, "home", true, 12, 16);
                StyleQuickManagePill(btnGarage, lblGarage, null);
                btnGarage.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (unit.isOnCorporateContract)
                    {
                        ShowToast("Bu araç şu an Kurumsal İlanda görevde.", isWarning: true);
                        return;
                    }
                    if (unit.assignedDriverId < 0)
                    {
                        ShowToast("Bu araç zaten garajda müsait (Kurumsal İlan alabilir).", isWarning: false);
                        return;
                    }
                    if (FleetManager.Instance == null) return;
                    ShowSendToGarageConfirmModal(unit, tier);
                });
            }

            _quickManageOverlay = scrim.gameObject;
            _quickManageOverlay.transform.SetAsLastSibling();
        }

        private static void CreateVehicleInfoRow(
            Transform parent, string name, string label, string value,
            Color labelCol, Color valueCol, float yMin, float yMax)
        {
            UIStyleHelper.CreateLabel(
                parent, name + "_Lbl", label,
                13, 17, labelCol, TextAnchor.MiddleLeft,
                new Vector2(0.05f, yMin), new Vector2(0.48f, yMax), UIFontWeight.SemiBold);
            UIStyleHelper.CreateLabel(
                parent, name + "_Val", value,
                13, 18, valueCol, TextAnchor.MiddleRight,
                new Vector2(0.48f, yMin), new Vector2(0.95f, yMax), UIFontWeight.Bold);
        }

        private static void StyleQuickManagePill(Button btn, Text lbl, Color? bgOverride)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = UIKenneySkin.PillSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                if (bgOverride.HasValue) img.color = bgOverride.Value;
            }
            Outline ol = btn.GetComponent<Outline>();
            if (ol != null) ol.effectColor = new Color(1f, 1f, 1f, 0.28f);
            ModernUIKit.AddSoftShadow(btn.gameObject, -2f);
            if (lbl != null)
            {
                lbl.color = Color.white;
                lbl.fontStyle = FontStyle.Bold;
                lbl.resizeTextForBestFit = true;
            }
            Transform ico = btn.transform.Find("BtnIcon");
            if (ico != null)
            {
                Image icoImg = ico.GetComponent<Image>();
                if (icoImg != null) icoImg.color = Color.white;
            }
        }

        private GameObject _garageConfirmOverlay;

        private void ShowSendToGarageConfirmModal(OwnedVehicleUnit unit, VehicleTierConfig tier)
        {
            if (unit == null) return;
            if (_garageConfirmOverlay != null)
            {
                Destroy(_garageConfirmOverlay);
                _garageConfirmOverlay = null;
            }

            Sprite spr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Garage_Confirm_Overlay", DesignSystem.ColorTokens.Background.Overlay, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_garageConfirmOverlay != null) Destroy(_garageConfirmOverlay);
                _garageConfirmOverlay = null;
            });

            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "ConfirmCard", Color.white, spr,
                new Vector2(0.08f, 0.34f), new Vector2(0.92f, 0.66f), true);
            card.pixelsPerUnitMultiplier = 0.85f;
            Outline cOut = card.gameObject.AddComponent<Outline>();
            cOut.effectColor = ModernModalTheme.UnifiedCardBorder;
            cOut.effectDistance = new Vector2(2f, -2f);
            ModernUIKit.AddSoftShadow(card.gameObject, -6f);

            Image hdr = UIStyleHelper.CreatePanel(
                card.transform, "Hdr", ModernModalTheme.UnifiedCloseRed, spr,
                new Vector2(0.04f, 0.76f), new Vector2(0.96f, 0.94f), false);
            Text hdrTxt = UIStyleHelper.CreateLabel(
                hdr.transform, "Title", "ARACI GARAJA ÇEK?",
                20, 28, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.Bold);
            hdrTxt.fontStyle = FontStyle.Bold;

            string vehName = string.IsNullOrEmpty(unit.displayName) ? (tier != null ? tier.tierName : unit.unitId) : unit.displayName;
            UIStyleHelper.CreateLabel(
                card.transform, "Body",
                $"<b>{vehName}</b> garaja çekilirse <b>mevcut teslimat işi iptal olacak</b> ve şoför boşa çıkacak.\n\nDevam etmek istiyor musun?",
                16, 22, ModernModalTheme.UnifiedTitleInk, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.72f), UIFontWeight.Regular).supportRichText = true;

            Button btnCancel = ModernUIKit.CreateModernButton(
                card.transform, "Btn_CancelGarage", "VAZGEÇ",
                ModernButtonVariant.Secondary,
                new Vector2(0.05f, 0.08f), new Vector2(0.47f, 0.25f),
                out Text cancelLbl, null, true, 16, 22);
            if (cancelLbl != null) cancelLbl.color = Color.white;
            btnCancel.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_garageConfirmOverlay != null) Destroy(_garageConfirmOverlay);
                _garageConfirmOverlay = null;
            });

            Button btnConfirm = ModernUIKit.CreateModernButton(
                card.transform, "Btn_ConfirmGarage", "GARAJA ÇEK",
                ModernButtonVariant.Danger,
                new Vector2(0.53f, 0.08f), new Vector2(0.95f, 0.25f),
                out Text confirmLbl, null, true, 16, 22);
            if (confirmLbl != null) confirmLbl.color = Color.white;
            btnConfirm.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_garageConfirmOverlay != null) Destroy(_garageConfirmOverlay);
                _garageConfirmOverlay = null;

                if (FleetManager.Instance != null && FleetManager.Instance.TryUnassignDriver(unit.assignedDriverId, out _))
                {
                    SaveManager.Instance?.SaveGame();
                    RefreshVehiclesPanel();
                    ShowToast("Araç garaja çekildi! Mevcut iş iptal edildi ve şoför boşa çıktı.", isWarning: true);
                    OpenVehicleQuickManageModal(unit, tier);
                }
            });

            _garageConfirmOverlay = scrim.gameObject;
            _garageConfirmOverlay.transform.SetAsLastSibling();
        }

        private GameObject _sellConfirmOverlay;

        private void ShowSellVehicleConfirmModal(OwnedVehicleUnit unit, VehicleTierConfig tier)
        {
            if (unit == null) return;
            if (_sellConfirmOverlay != null)
            {
                Destroy(_sellConfirmOverlay);
                _sellConfirmOverlay = null;
            }

            double payoutPreview = FleetManager.Instance != null ? FleetManager.Instance.GetVehicleResaleValue(unit) : 0;
            string vehName = !string.IsNullOrEmpty(unit.displayName) ? unit.displayName : (tier != null ? tier.tierName : "Araç");

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Sell_Vehicle_Confirm_Overlay", new Color(0.02f, 0.05f, 0.12f, 0.78f), null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() =>
            {
                if (_sellConfirmOverlay != null) Destroy(_sellConfirmOverlay);
                _sellConfirmOverlay = null;
            });

            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "ConfirmCard", UITheme.Current.glassCardBg, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.66f), true);
            card.type = Image.Type.Sliced;
            card.pixelsPerUnitMultiplier = 1f;
            Outline cOut = card.gameObject.AddComponent<Outline>();
            cOut.effectColor = UITheme.Current.glassBorder;
            cOut.effectDistance = new Vector2(1.5f, -1.5f);
            ModernUIKit.AddSoftShadow(card.gameObject, -6f);

            Image hdr = UIStyleHelper.CreatePanel(
                card.transform, "Hdr", UITheme.Current.closeRed, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.04f, 0.75f), new Vector2(0.96f, 0.94f), false);
            hdr.type = Image.Type.Sliced;
            UIStyleHelper.CreateLabel(
                hdr.transform, "Title", "ARACI SAT?", 16, 22, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, UIFontWeight.Bold);

            Text msg = UIStyleHelper.CreateLabel(
                card.transform, "Msg",
                $"<b>{vehName}</b> aracını <b>₺{payoutPreview:N0}</b> karşılığında satmak istediğine emin misin?\nBu işlem geri alınamaz.",
                14, 19, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.28f), new Vector2(0.94f, 0.71f), UIFontWeight.Regular);
            msg.supportRichText = true;

            Button btnCancel = ModernUIKit.CreateModernButton(
                card.transform, "Btn_CancelSell", "VAZGEÇ",
                ModernButtonVariant.Secondary,
                new Vector2(0.05f, 0.07f), new Vector2(0.47f, 0.23f),
                out _, null, true, 14, 18);
            btnCancel.onClick.AddListener(() =>
            {
                if (_sellConfirmOverlay != null) Destroy(_sellConfirmOverlay);
                _sellConfirmOverlay = null;
            });

            Button btnConfirm = ModernUIKit.CreateModernButton(
                card.transform, "Btn_ConfirmSell", "EVET, SAT",
                ModernButtonVariant.Danger,
                new Vector2(0.53f, 0.07f), new Vector2(0.95f, 0.23f),
                out _, "coin", true, 14, 18);
            btnConfirm.onClick.AddListener(() =>
            {
                if (_sellConfirmOverlay != null) Destroy(_sellConfirmOverlay);
                _sellConfirmOverlay = null;

                string err = "";
                double paid = 0;
                if (FleetManager.Instance != null && FleetManager.Instance.TrySellVehicleForTrade(unit.unitId, out paid, out err))
                {
                    if (_quickManageOverlay != null)
                    {
                        Destroy(_quickManageOverlay);
                        _quickManageOverlay = null;
                    }
                    AudioManager.Instance?.PlayCoin();
                    SaveManager.Instance?.SaveGame();
                    RefreshAllUI();
                    ShowToast($"Araç satıldı! (+₺{paid:N0})", isWarning: false);
                }
                else
                {
                    ShowToast(string.IsNullOrEmpty(err) ? "Araç satılamadı." : err, isWarning: true);
                }
            });

            _sellConfirmOverlay = scrim.gameObject;
            _sellConfirmOverlay.transform.SetAsLastSibling();
        }

        private void CycleVehicleCompany(OwnedVehicleUnit unit)
        {
            var regMgr = RegionManager.Instance;
            if (unit == null || regMgr == null || regMgr.Regions == null) return;
            var unlocked = new List<string>();
            for (int i = 0; i < regMgr.Regions.Count; i++)
            {
                var r = regMgr.Regions[i];
                if (r != null && r.isUnlocked) unlocked.Add(r.regionId);
            }
            if (unlocked.Count <= 1)
            {
                ShowToast("Önce Haritalar'dan yeni bir Lojistik Şirket kur.", isWarning: true);
                return;
            }
            string cur = string.IsNullOrEmpty(unit.regionCompanyId) ? unlocked[0] : unit.regionCompanyId;
            int idx = unlocked.IndexOf(cur);
            string next = unlocked[(idx + 1) % unlocked.Count];
            unit.regionCompanyId = next;
            ShowToast($"Araç taşındı: {GetCompanyDisplayName(next)}", isWarning: false);
        }

        private static string GetCompanyDisplayName(string companyId)
        {
            string cid = string.IsNullOrEmpty(companyId) ? "reg_kucuk_mahalle" : companyId;
            var regMgr = RegionManager.Instance;
            if (regMgr != null && regMgr.Regions != null)
            {
                for (int i = 0; i < regMgr.Regions.Count; i++)
                {
                    if (regMgr.Regions[i] != null && regMgr.Regions[i].regionId == cid)
                        return $"{regMgr.Regions[i].regionName} Lojistik";
                }
            }
            return "Merkez Lojistik";
        }

        private Button _btnDepotFleetUpgrade;
        private Image _imgDepotFleetUpgrade;
        private Text _txtDepotFleetUpgrade;
        private GameObject _depotInsightsRoot;
        private Slider _depotVehSlider;
        private Text _txtDepotVehCap;
        private Slider _depotDrvSlider;
        private Text _txtDepotDrvCap;
        private Text _txtDepotLoadingSpeed;
        private Transform _depotCompaniesContent;

        private void EnsureDepotFleetUpgradeButton()
        {
            if (_btnDepotFleetUpgrade != null || panelWarehouses == null) return;
            _btnDepotFleetUpgrade = ModernUIKit.CreateModernButton(
                panelWarehouses.transform, "Btn_Depot_FleetUpgrade", "FİLO YÜKSELT",
                ModernButtonVariant.Upgrade,
                new Vector2(0.04f, 0.652f), new Vector2(0.96f, 0.722f),
                out _txtDepotFleetUpgrade, "up", true, 16, 22);
            _imgDepotFleetUpgrade = _btnDepotFleetUpgrade.GetComponent<Image>();
            _btnDepotFleetUpgrade.onClick.AddListener(() =>
            {
                var fleet = FleetManager.Instance;
                if (fleet == null) return;
                if (!fleet.CanUpgradeFleet(out string reason))
                {
                    ShowToast(reason, isWarning: true);
                    return;
                }
                if (fleet.TryUpgradeFleet())
                {
                    AudioManager.Instance?.PlayUpgrade();
                    SaveManager.Instance?.SaveGame();
                    RefreshAllUI();
                    ShowToast($"Filo Sv.{fleet.FleetLevel} oldu!", isWarning: false);
                }
            });
        }

        private void EnsureDepotInsightsSection()
        {
            if (_depotInsightsRoot != null || panelWarehouses == null) return;

            // Eski/ust uste binen tum legacy Depo cocuklarini gizle (Header ve Yukselt butonlari haric)
            Transform whRoot = panelWarehouses.transform;
            for (int i = 0; i < whRoot.childCount; i++)
            {
                Transform ch = whRoot.GetChild(i);
                if (ch == null) continue;
                string n = ch.name;
                if (n == "Uniform_ModalHeader" || n == "Warehouses_Summary_Pills" || n == "Btn_Depot_FleetUpgrade" || n == "Depot_Insights_Section")
                    continue;
                if (btnUpgradeWarehouse != null && (ch == btnUpgradeWarehouse.transform || ch.IsChildOf(btnUpgradeWarehouse.transform)))
                    continue;
                ch.gameObject.SetActive(false);
            }

            GameObject root = new GameObject("Depot_Insights_Section", typeof(RectTransform));
            root.transform.SetParent(panelWarehouses.transform, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.04f, 0.03f);
            rt.anchorMax = new Vector2(0.96f, 0.732f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Color depotCardBg = new Color(0.118f, 0.227f, 0.322f, 0.96f);   // #1E3A52 yumusatilmis petrol mavi
            Color depotBorder = new Color(0.357f, 0.537f, 0.659f, 0.50f);   // #5B89A8 ince acik cerceve

            // 0. 3'lu Kompakt Ozet Bilgi Satiri (Toplam Arac, Toplam Sofor, Acik Bolge)
            GameObject statsRow = new GameObject("Depot_QuickStats_Row", typeof(RectTransform));
            statsRow.transform.SetParent(root.transform, false);
            UIStyleHelper.SetAnchors(statsRow.GetComponent<RectTransform>(), new Vector2(0f, 0.865f), new Vector2(1f, 0.985f));
            CreateDepotQuickStatPill(statsRow.transform, "QStat_Vehicles", "Toplam Araç", new Vector2(0f, 0f), new Vector2(0.32f, 1f), depotCardBg, depotBorder);
            CreateDepotQuickStatPill(statsRow.transform, "QStat_Drivers", "Toplam Şoför", new Vector2(0.34f, 0f), new Vector2(0.66f, 1f), depotCardBg, depotBorder);
            CreateDepotQuickStatPill(statsRow.transform, "QStat_Regions", "Açık Bölge", new Vector2(0.68f, 0f), new Vector2(1f, 1f), depotCardBg, depotBorder);

            // 1. Kapasite & Doluluk Cubuklari (daha siki padding)
            Image capCard = UIStyleHelper.CreatePanel(root.transform, "Capacity_Card", depotCardBg, UIKenneySkin.RoundedRectSprite,
                new Vector2(0f, 0.63f), new Vector2(1f, 0.84f), false);
            capCard.type = Image.Type.Sliced;
            capCard.pixelsPerUnitMultiplier = 1f;
            Outline capOl = capCard.gameObject.AddComponent<Outline>();
            capOl.effectColor = depotBorder;
            capOl.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(capCard.gameObject, -2f);

            _txtDepotVehCap = UIStyleHelper.CreateLabel(capCard.transform, "VehLbl", "Araç Slotu: 0/0", 13, 17,
                new Color(1f, 1f, 0.96f, 1f), TextAnchor.MiddleLeft, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.95f), UIFontWeight.SemiBold);
            _depotVehSlider = CreateSimpleDepotBar(capCard.transform, "VehBar", UITheme.Current.secondaryBlue,
                new Vector2(0.04f, 0.55f), new Vector2(0.96f, 0.70f));

            _txtDepotDrvCap = UIStyleHelper.CreateLabel(capCard.transform, "DrvLbl", "Şoför Kadrosu: 0/0", 13, 17,
                new Color(1f, 1f, 0.96f, 1f), TextAnchor.MiddleLeft, new Vector2(0.04f, 0.28f), new Vector2(0.96f, 0.51f), UIFontWeight.SemiBold);
            _depotDrvSlider = CreateSimpleDepotBar(capCard.transform, "DrvBar", UITheme.Current.primaryGreen,
                new Vector2(0.04f, 0.11f), new Vector2(0.96f, 0.26f));

            // 2. Kargo Cikis / Yukleme Hizi (ince, sik kapsul pill)
            Image spdCard = UIStyleHelper.CreatePanel(root.transform, "LoadingSpeed_Card", depotCardBg, UIKenneySkin.PillSprite,
                new Vector2(0f, 0.54f), new Vector2(1f, 0.608f), false);
            spdCard.type = Image.Type.Sliced;
            spdCard.pixelsPerUnitMultiplier = 1f;
            Outline spdOl = spdCard.gameObject.AddComponent<Outline>();
            spdOl.effectColor = depotBorder;
            spdOl.effectDistance = new Vector2(1.1f, -1.1f);
            _txtDepotLoadingSpeed = UIStyleHelper.CreateLabel(spdCard.transform, "SpeedTxt",
                "Kargo Yükleme Hızı: +%0  (Depo seviyesiyle artar)", 13, 17,
                new Color(0.91f, 0.96f, 1f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.SemiBold);

            // 4. Kurulu Lojistik Sirketleri Ozeti (genis alan, buyuk ve net okunakli baslik)
            UIStyleHelper.CreateLabel(root.transform, "CompaniesTitle", "KURULU LOJİSTİK ŞİRKETLERİ", 19, 25,
                UITheme.Current.glassSubtitleText, TextAnchor.MiddleLeft,
                new Vector2(0.01f, 0.456f), new Vector2(0.99f, 0.518f), UIFontWeight.Bold);

            GameObject compScroll = new GameObject("Depot_Companies_List", typeof(RectTransform), typeof(VerticalLayoutGroup));
            compScroll.transform.SetParent(root.transform, false);
            RectTransform csRt = compScroll.GetComponent<RectTransform>();
            csRt.anchorMin = new Vector2(0f, 0f);
            csRt.anchorMax = new Vector2(1f, 0.450f);
            csRt.offsetMin = Vector2.zero;
            csRt.offsetMax = Vector2.zero;
            VerticalLayoutGroup cvl = compScroll.GetComponent<VerticalLayoutGroup>();
            cvl.spacing = 8f;
            cvl.childControlWidth = true;
            cvl.childControlHeight = false;
            cvl.childForceExpandWidth = true;
            cvl.childForceExpandHeight = false;

            _depotCompaniesContent = compScroll.transform;
            _depotInsightsRoot = root;
        }

        private static void CreateDepotQuickStatPill(Transform parent, string name, string title, Vector2 aMin, Vector2 aMax, Color bgCol, Color borderCol)
        {
            Image pill = UIStyleHelper.CreatePanel(parent, name, bgCol, UIKenneySkin.RoundedRectSprite, aMin, aMax, false);
            pill.type = Image.Type.Sliced;
            pill.pixelsPerUnitMultiplier = 1f;
            Outline ol = pill.gameObject.AddComponent<Outline>();
            ol.effectColor = borderCol;
            ol.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(pill.gameObject, -2f);
            UIStyleHelper.CreateLabel(pill.transform, "Lbl", title, 15, 21, new Color(0.749f, 0.831f, 0.902f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.58f), new Vector2(0.96f, 0.94f), UIFontWeight.SemiBold);
            UIStyleHelper.CreateLabel(pill.transform, "Val", "-", 22, 32, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.60f), UIFontWeight.Bold);
        }

        private static void ApplyDepotPillButtonStyle(Button btn, Color bgCol)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = UIKenneySkin.PillSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = bgCol;
            }
            Outline ol = btn.GetComponent<Outline>();
            if (ol == null) ol = btn.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(1f, 1f, 1f, 0.32f);
            ol.effectDistance = new Vector2(1f, -1f);
            if (btn.GetComponent<Shadow>() == null)
                ModernUIKit.AddSoftShadow(btn.gameObject, -3f);
        }

        private Slider CreateSimpleDepotBar(Transform parent, string name, Color fillColor, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            UIStyleHelper.SetAnchors(go.GetComponent<RectTransform>(), anchorMin, anchorMax);
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.045f, 0.075f, 0.130f, 0.95f);
            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            UIStyleHelper.SetAnchors(fillArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            Image fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fill.transform.SetParent(fillArea.transform, false);
            UIStyleHelper.SetAnchors(fill.rectTransform, Vector2.zero, Vector2.one);
            fill.color = fillColor;
            Slider s = go.GetComponent<Slider>();
            s.targetGraphic = bg;
            s.fillRect = fill.rectTransform;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.interactable = false;
            return s;
        }

        private Coroutine _depotUpgradeTimerCo;
        private GameObject _depotSpeedUpRow;
        private Button _btnDepotSpeedUpGem;
        private Text _txtDepotSpeedUpGem;
        private Button _btnDepotSpeedUpAd;
        private Text _txtDepotSpeedUpAd;

        private void EnsureDepotSpeedUpButtons()
        {
            if (panelWarehouses == null || _depotSpeedUpRow != null) return;

            _depotSpeedUpRow = new GameObject("Depot_SpeedUp_Row", typeof(RectTransform));
            _depotSpeedUpRow.transform.SetParent(panelWarehouses.transform, false);
            UIStyleHelper.SetAnchors(_depotSpeedUpRow.GetComponent<RectTransform>(),
                new Vector2(0.03f, 0.696f), new Vector2(0.97f, 0.742f));

            _btnDepotSpeedUpGem = ModernUIKit.CreateModernButton(
                _depotSpeedUpRow.transform, "Btn_DepotSpeedUp_Gem", "⚡ 1 Elmas",
                ModernButtonVariant.Repair,
                new Vector2(0f, 0f), new Vector2(0.49f, 1f),
                out _txtDepotSpeedUpGem, "", true, 15, 20);
            _btnDepotSpeedUpGem.interactable = true;
            _btnDepotSpeedUpGem.onClick.AddListener(() =>
            {
                var bcm = World.BuildingConstructionManager.Instance;
                if (bcm == null || !bcm.IsUpgrading(World.WorldBuildingKind.Depot)) return;
                if (!bcm.TryInstantFinishWithGems(World.WorldBuildingKind.Depot))
                {
                    var fb = _btnDepotSpeedUpGem.GetComponent<UIButtonFeedback>();
                    if (fb == null) fb = _btnDepotSpeedUpGem.gameObject.AddComponent<UIButtonFeedback>();
                    fb.TriggerErrorShake();
                }
                else
                {
                    RefreshAllUI();
                }
            });

            _btnDepotSpeedUpAd = ModernUIKit.CreateModernButton(
                _depotSpeedUpRow.transform, "Btn_DepotSpeedUp_Ad", "▶ -%50 Süre",
                ModernButtonVariant.Primary,
                new Vector2(0.51f, 0f), new Vector2(1f, 1f),
                out _txtDepotSpeedUpAd, "", true, 15, 20);
            _btnDepotSpeedUpAd.interactable = true;
            _btnDepotSpeedUpAd.onClick.AddListener(() =>
            {
                var bcm = World.BuildingConstructionManager.Instance;
                if (bcm == null || !bcm.IsUpgrading(World.WorldBuildingKind.Depot)) return;
                if (!bcm.SpeedUpWithAd(World.WorldBuildingKind.Depot))
                {
                    var fb = _btnDepotSpeedUpAd.GetComponent<UIButtonFeedback>();
                    if (fb == null) fb = _btnDepotSpeedUpAd.gameObject.AddComponent<UIButtonFeedback>();
                    fb.TriggerErrorShake();
                    AudioManager.Instance?.PlayError();
                }
                RefreshDepotSpeedUpUI();
            });

            _depotSpeedUpRow.SetActive(false);
        }

        private void RefreshDepotSpeedUpUI()
        {
            var bcm = World.BuildingConstructionManager.Instance;
            bool isReady = bcm != null && bcm.IsReadyToComplete(World.WorldBuildingKind.Depot);
            bool isUpgrading = bcm != null && bcm.IsUpgrading(World.WorldBuildingKind.Depot);
            if (_depotSpeedUpRow == null) return;
            _depotSpeedUpRow.SetActive(isUpgrading && !isReady);
            if (!isUpgrading) return;

            if (isReady)
            {
                if (txtUpgradeWarehouse != null)
                {
                    txtUpgradeWarehouse.text = "YÜKSELTMEYİ BİTİR";
                    txtUpgradeWarehouse.color = Color.white;
                }
                if (btnUpgradeWarehouse != null)
                    ApplyDepotPillButtonStyle(btnUpgradeWarehouse, new Color(0.063f, 0.725f, 0.506f, 1f)); // #10B981
                return;
            }

            _depotSpeedUpRow.transform.SetAsLastSibling();
            float rem = bcm.GetRemainingUpgradeSeconds(World.WorldBuildingKind.Depot);
            int gemCost = World.BuildingConstructionManager.GetSpeedUpDiamondCost(rem);
            bool isFree = gemCost <= 0;
            bool canAffordGem = isFree || (EconomyManager.Instance != null && EconomyManager.Instance.CanAffordGems(gemCost));

            if (txtUpgradeWarehouse != null)
                txtUpgradeWarehouse.text = $"İNŞAATTA • {World.BuildingConstructionManager.FormatCountdown(rem)}";

            if (_btnDepotSpeedUpGem != null && _txtDepotSpeedUpGem != null)
            {
                _btnDepotSpeedUpGem.interactable = true;
                Color freeGreen = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981
                Color gemBlue = new Color(0.169f, 0.612f, 0.949f, 1f);   // #2B9CF2
                Color dimSlate = new Color(0.173f, 0.267f, 0.349f, 1f);  // #2C4459
                Color targetCol = isFree ? freeGreen : (canAffordGem ? gemBlue : dimSlate);
                Image gemImg = _btnDepotSpeedUpGem.GetComponent<Image>();
                if (gemImg != null)
                {
                    gemImg.sprite = UIKenneySkin.PillSprite;
                    gemImg.type = Image.Type.Sliced;
                    gemImg.pixelsPerUnitMultiplier = 1f;
                    gemImg.color = targetCol;
                }
                _txtDepotSpeedUpGem.text = isFree ? "ÜCRETSİZ BİTİR" : $"⚡ {gemCost} Elmas";
                _txtDepotSpeedUpGem.color = Color.white;
            }

            if (_btnDepotSpeedUpAd != null && _txtDepotSpeedUpAd != null)
            {
                int leftAds = bcm.GetRemainingAdSpeedUps(World.WorldBuildingKind.Depot);
                bool canAd = leftAds > 0;
                _btnDepotSpeedUpAd.interactable = canAd;
                _btnDepotSpeedUpAd.gameObject.SetActive(canAd);
                if (canAd)
                {
                    Image adImg = _btnDepotSpeedUpAd.GetComponent<Image>();
                    if (adImg != null)
                    {
                        adImg.sprite = UIKenneySkin.PillSprite;
                        adImg.type = Image.Type.Sliced;
                        adImg.pixelsPerUnitMultiplier = 1f;
                        adImg.color = new Color(0.545f, 0.361f, 0.965f, 1f); // #8B5CF6
                    }
                    _txtDepotSpeedUpAd.text = $"▶ -%50 Süre ({leftAds}/2)";
                    _txtDepotSpeedUpAd.color = Color.white;
                }
            }
        }

        private void EnsureDepotUpgradeTimerTick()
        {
            if (_depotUpgradeTimerCo != null) return;
            _depotUpgradeTimerCo = StartCoroutine(DepotUpgradeTimerRoutine());
        }

        private System.Collections.IEnumerator DepotUpgradeTimerRoutine()
        {
            var wait = new WaitForSecondsRealtime(1f);
            while (_activeTab == GameTab.Warehouses
                && World.BuildingConstructionManager.Instance != null
                && World.BuildingConstructionManager.Instance.IsUpgrading(World.WorldBuildingKind.Depot))
            {
                RefreshDepotSpeedUpUI();
                yield return wait;
            }
            _depotUpgradeTimerCo = null;
            if (_activeTab == GameTab.Warehouses) RefreshWarehousesPanel();
        }

        private void RefreshWarehousesPanel()
        {
            var eco = EconomyManager.Instance;
            var wh = WarehouseManager.Instance;
            var reg = RegionManager.Instance;
            var cityMgr = CityPrestigeManager.Instance;
            var fleet = FleetManager.Instance;
            if (eco == null || wh == null) return;

            if (panelWarehouses != null && (btnUpgradeWarehouse == null || btnUpgradeWarehouse.gameObject.name != "Btn_UpgradeWarehouse_Modern"))
            {
                if (btnUpgradeWarehouse != null)
                    btnUpgradeWarehouse.gameObject.SetActive(false);

                btnUpgradeWarehouse = ModernUIKit.CreateModernButton(
                    panelWarehouses.transform, "Btn_UpgradeWarehouse_Modern", "DEPO YÜKSELT",
                    ModernButtonVariant.Repair,
                    new Vector2(0.04f, 0.735f), new Vector2(0.96f, 0.808f),
                    out txtUpgradeWarehouse, "up", true, 16, 22);
                btnUpgradeWarehouse.onClick.AddListener(() =>
                {
                    var whInst = WarehouseManager.Instance;
                    var ecoInst = EconomyManager.Instance;
                    var bcm = World.BuildingConstructionManager.EnsureInstance();
                    if (whInst == null) return;

                    if (bcm.IsReadyToComplete(World.WorldBuildingKind.Depot))
                    {
                        bcm.ClaimCompletedUpgrade(World.WorldBuildingKind.Depot);
                        RefreshAllUI();
                        return;
                    }

                    if (bcm.IsUpgrading(World.WorldBuildingKind.Depot))
                    {
                        float rem = bcm.GetRemainingUpgradeSeconds(World.WorldBuildingKind.Depot);
                        ShowToast($"Depo inşaat halinde. Kalan süre: {World.BuildingConstructionManager.FormatCountdown(rem)}", isWarning: true);
                        return;
                    }

                    if (whInst.IsMaxLevel) return;
                    double upCost = whInst.GetUpgradeCost();
                    if (ecoInst == null || !ecoInst.CanAfford(upCost))
                    {
                        ShowToast($"Depo yükseltme için ₺{upCost:N0} gerekli.", isWarning: true);
                        return;
                    }
                    if (!ecoInst.SpendMoney(upCost)) return;

                    int targetLvl = whInst.WarehouseLevel + 1;
                    float dur = World.BuildingConstructionManager.GetUpgradeDurationSeconds(targetLvl);
                    if (bcm.StartTimedUpgrade(World.WorldBuildingKind.Depot, targetLvl, () =>
                    {
                        whInst.ApplyTimedUpgradeLevel(targetLvl);
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                    }))
                    {
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                        ShowToast($"Depo Sv.{targetLvl} inşaatı başladı ({World.BuildingConstructionManager.FormatCountdown(dur)})", isWarning: false);
                        EnsureDepotUpgradeTimerTick();
                    }
                });
            }

            EnsureDepotSpeedUpButtons();

            if (btnUpgradeWarehouse != null && txtUpgradeWarehouse != null)
            {
                btnUpgradeWarehouse.gameObject.SetActive(true);
                btnUpgradeWarehouse.transform.SetAsLastSibling();
                UIStyleHelper.SetAnchors(btnUpgradeWarehouse.GetComponent<RectTransform>(),
                    new Vector2(0.04f, 0.775f), new Vector2(0.96f, 0.865f));
                Image whBg = btnUpgradeWarehouse.GetComponent<Image>();
                btnUpgradeWarehouse.interactable = true;
                bool isDepotReady = World.BuildingConstructionManager.Instance != null
                    && World.BuildingConstructionManager.Instance.IsReadyToComplete(World.WorldBuildingKind.Depot);
                bool isDepotUpgrading = World.BuildingConstructionManager.Instance != null
                    && World.BuildingConstructionManager.Instance.IsUpgrading(World.WorldBuildingKind.Depot);
                if (isDepotReady)
                {
                    if (whBg != null) whBg.color = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981
                    txtUpgradeWarehouse.text = "YÜKSELTMEYİ BİTİR";
                }
                else if (isDepotUpgrading)
                {
                    float rem = World.BuildingConstructionManager.Instance.GetRemainingUpgradeSeconds(World.WorldBuildingKind.Depot);
                    if (whBg != null) whBg.color = new Color(0.851f, 0.467f, 0.024f, 1f); // amber #D97706
                    txtUpgradeWarehouse.text = $"İNŞAATTA • {World.BuildingConstructionManager.FormatCountdown(rem)}";
                    EnsureDepotUpgradeTimerTick();
                }
                else if (wh.IsMaxLevel)
                {
                    if (whBg != null) whBg.color = ColGreen;
                    txtUpgradeWarehouse.text = $"DEPO MAX (Sv.{wh.WarehouseLevel})  •  {wh.MaxCourierCapacity} Araç, {wh.MaxDriverCapacity} Şoför";
                }
                else
                {
                    double cost = wh.GetUpgradeCost();
                    bool canUp = eco.CanAfford(cost);
                    if (whBg != null) whBg.color = canUp ? ColGreen : ColDisabled;
                    txtUpgradeWarehouse.text = $"DEPO YÜKSELT  •  Lv.{wh.WarehouseLevel + 1} (₺{cost:N0})";
                }
                txtUpgradeWarehouse.color = DesignSystem.ColorTokens.Text.OnDark;
            }
            RefreshDepotSpeedUpUI();

            // Yan yana kompakt yukseltme butonlari (sol: DEPO YUKSELT, sag: FILO YUKSELT)
            Color inactiveBlueGray = new Color(0.173f, 0.267f, 0.349f, 1f); // #2C4459 okunakli pasif ton
            if (btnUpgradeWarehouse != null)
            {
                UIStyleHelper.SetAnchors(btnUpgradeWarehouse.GetComponent<RectTransform>(),
                    new Vector2(0.03f, 0.748f), new Vector2(0.49f, 0.808f));
                bool isDepotUpgrading = World.BuildingConstructionManager.Instance != null
                    && World.BuildingConstructionManager.Instance.IsUpgrading(World.WorldBuildingKind.Depot);
                bool canWh = wh != null && !wh.IsMaxLevel && eco != null && eco.CanAfford(wh.GetUpgradeCost());
                Color pillColor = isDepotUpgrading
                    ? new Color(0.851f, 0.467f, 0.024f, 1f)
                    : (canWh ? UITheme.Current.primaryGreen : inactiveBlueGray);
                ApplyDepotPillButtonStyle(btnUpgradeWarehouse, pillColor);
                if (txtUpgradeWarehouse != null) txtUpgradeWarehouse.color = Color.white;
            }
            EnsureDepotFleetUpgradeButton();
            if (_btnDepotFleetUpgrade != null && _txtDepotFleetUpgrade != null && fleet != null)
            {
                UIStyleHelper.SetAnchors(_btnDepotFleetUpgrade.GetComponent<RectTransform>(),
                    new Vector2(0.51f, 0.748f), new Vector2(0.97f, 0.808f));
                bool canFlt = fleet.CanUpgradeFleet(out string fltReason);
                ApplyDepotPillButtonStyle(_btnDepotFleetUpgrade, canFlt ? UITheme.Current.secondaryBlue : inactiveBlueGray);
                string cleanReason = string.IsNullOrEmpty(fltReason) ? "" : fltReason.Trim();
                if (cleanReason.StartsWith("FİLO YÜKSELT"))
                    _txtDepotFleetUpgrade.text = cleanReason;
                else
                    _txtDepotFleetUpgrade.text = string.IsNullOrEmpty(cleanReason) ? "FİLO YÜKSELT" : $"FİLO YÜKSELT  •  {cleanReason}";
                _txtDepotFleetUpgrade.color = Color.white;
            }

            if (_cityHubButtons != null)
            {
                for (int i = 0; i < _cityHubButtons.Count; i++)
                {
                    if (_cityHubButtons[i] != null) _cityHubButtons[i].gameObject.SetActive(false);
                }
            }

            EnsureDepotInsightsSection();
            if (_depotInsightsRoot != null && fleet != null)
            {
                Transform qRow = _depotInsightsRoot.transform.Find("Depot_QuickStats_Row");
                if (qRow != null)
                {
                    int totReg = reg != null && reg.Regions != null ? reg.Regions.Count : 0;
                    int openReg = 0;
                    if (reg != null && reg.Regions != null)
                    {
                        for (int ri = 0; ri < reg.Regions.Count; ri++)
                            if (reg.Regions[ri] != null && reg.Regions[ri].isUnlocked) openReg++;
                    }
                    int drvCount = fleet.HiredDrivers != null ? fleet.HiredDrivers.Count : 0;
                    SetSummaryVal(qRow, "QStat_Vehicles/Val", fleet.TotalOwnedVehicles.ToString());
                    SetSummaryVal(qRow, "QStat_Drivers/Val", drvCount.ToString());
                    SetSummaryVal(qRow, "QStat_Regions/Val", totReg > 0 ? $"{openReg}/{totReg}" : $"{openReg}");
                }
            }
            if (_depotVehSlider != null && _txtDepotVehCap != null && fleet != null)
            {
                int curV = fleet.TotalOwnedVehicles;
                int maxV = Mathf.Max(1, fleet.MaxVehicleSlots);
                _depotVehSlider.value = Mathf.Clamp01((float)curV / maxV);
                _txtDepotVehCap.text = $"Araç Slotu: {curV} / {maxV}";
            }
            if (_depotDrvSlider != null && _txtDepotDrvCap != null && fleet != null)
            {
                int curD = fleet.HiredDrivers != null ? fleet.HiredDrivers.Count : 0;
                int maxD = Mathf.Max(1, wh.MaxDriverCapacity);
                _depotDrvSlider.value = Mathf.Clamp01((float)curD / maxD);
                _txtDepotDrvCap.text = $"Şoför Kadrosu: {curD} / {maxD}";
            }
            if (_txtDepotLoadingSpeed != null)
            {
                int loadBonus = Mathf.Max(0, (wh.WarehouseLevel - 1) * 8);
                _txtDepotLoadingSpeed.text = $"Kargo Yükleme Hızı: +%{loadBonus}  (Depo Sv.{wh.WarehouseLevel})";
            }
            if (_depotCompaniesContent != null)
            {
                for (int i = _depotCompaniesContent.childCount - 1; i >= 0; i--)
                    Destroy(_depotCompaniesContent.GetChild(i).gameObject);

                Sprite rowSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
                if (reg != null && reg.Regions != null)
                {
                    for (int i = 0; i < reg.Regions.Count; i++)
                    {
                        var r = reg.Regions[i];
                        if (r == null || !r.isUnlocked) continue;
                        int vehCount = 0;
                        int compDeliveries = 0;
                        double compEarned = 0;
                        if (fleet != null && fleet.OwnedVehicles != null)
                        {
                            for (int v = 0; v < fleet.OwnedVehicles.Count; v++)
                            {
                                var u = fleet.OwnedVehicles[v];
                                if (u == null) continue;
                                string cid = string.IsNullOrEmpty(u.regionCompanyId) ? "reg_kucuk_mahalle" : u.regionCompanyId;
                                if (cid == r.regionId)
                                {
                                    vehCount++;
                                    compDeliveries += u.deliveriesCompleted;
                                    compEarned += u.totalEarned;
                                }
                            }
                        }

                        string capturedId = r.regionId;
                        GameObject row = new GameObject($"CompRow_{r.regionId}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                        row.transform.SetParent(_depotCompaniesContent, false);
                        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 82f);
                        row.GetComponent<LayoutElement>().preferredHeight = 82f;
                        Image rImg = row.GetComponent<Image>();
                        rImg.sprite = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : rowSpr;
                        rImg.type = Image.Type.Sliced;
                        rImg.pixelsPerUnitMultiplier = 1f;
                        rImg.color = new Color(0.118f, 0.227f, 0.322f, 0.96f); // #1E3A52
                        Outline rOl = row.AddComponent<Outline>();
                        rOl.effectColor = new Color(0.357f, 0.537f, 0.659f, 0.50f); // #5B89A8
                        rOl.effectDistance = new Vector2(1.1f, -1.1f);
                        UIStyleHelper.CreateLabel(row.transform, "Lbl",
                            $"{r.regionName} Lojistik  •  {vehCount} Araç",
                            20, 26, Color.white, TextAnchor.MiddleLeft,
                            new Vector2(0.04f, 0.06f), new Vector2(0.77f, 0.94f), UIFontWeight.Bold);
                        UIStyleHelper.CreateLabel(row.transform, "Arrow", "GÖR >", 19, 24,
                            new Color(0.310f, 0.765f, 0.969f, 1f), TextAnchor.MiddleRight,
                            new Vector2(0.77f, 0.06f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);
                        Button b = row.AddComponent<Button>();
                        b.targetGraphic = rImg;
                        b.onClick.AddListener(() =>
                        {
                            AudioManager.Instance?.PlayClick();
                            _selectedVehicleFilterCompanyId = capturedId;
                            if (FleetManager.Instance != null) FleetManager.Instance.ActivePurchaseCompanyId = capturedId;
                            SwitchTab(GameTab.Vehicles);
                        });
                    }
                }
            }

            // Bolge / Lojistik Sirket satin alma islemi artik Haritalar ekranina tasindi; Depolar'da gizlenir
            for (int i = 0; i < regionUnlockButtons.Count; i++)
            {
                if (regionUnlockButtons[i] != null)
                    regionUnlockButtons[i].gameObject.SetActive(false);
            }
            if (panelWarehouses != null)
            {
                Text[] whTexts = panelWarehouses.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < whTexts.Length; i++)
                {
                    if (whTexts[i] != null && whTexts[i].text.Contains("TESLİMAT BÖLGELERİ"))
                        whTexts[i].gameObject.SetActive(false);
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
