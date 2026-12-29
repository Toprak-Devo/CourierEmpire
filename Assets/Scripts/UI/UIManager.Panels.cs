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

            // 1. Ust HUD (Birlesik 2 Satirli)
            if (txtCompanyLevel != null) txtCompanyLevel.text = $"Lv.{companyLevel}";
            if (txtXpProgress != null) txtXpProgress.text = $"{xpInLevel:N0} / {xpToNext:N0}";
            if (sliderCompanyXp != null) sliderCompanyXp.value = xpProgress;
            if (txtMoney != null) txtMoney.text = NumberFormatter.FormatMoneyCompact(eco.CurrentMoney);
            SetGems(eco.CurrentGems);
            if (btnDailyGift != null) btnDailyGift.gameObject.SetActive(false);
            if (dailyGiftBadge != null) dailyGiftBadge.SetActive(eco.IsDailyGiftAvailable);

            if (_topHud != null)
            {
                if (_topHud.TotalDeliveriesText != null) _topHud.TotalDeliveriesText.text = NumberFormatter.FormatCompact(deliveries);
                if (_topHud.DailyIncomeText != null) _topHud.DailyIncomeText.text = NumberFormatter.FormatMoneyCompact(eco.TotalEarned);
                SetNextRewardCountdown(eco.GetTimeUntilNextDailyGift(), eco.IsDailyGiftAvailable);

                string companyName = PlayerPrefs.GetString(PREF_COMPANY_NAME, "CourierBoss");
                SetPlayerDisplayName(companyName);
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
            if (_txtOpenProgressionMap != null)
                _txtOpenProgressionMap.text = claimableMapCount > 0 ? $"HARİTA ({claimableMapCount})" : "HARİTA";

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
                string washNote = washCount > 0 ? $"  |  Yıkamada: {washCount}" : "";
                txtFleetHeader.text = $"Araç: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots}  •  Yolda: {fleet.ActiveCourierCount}{washNote}";
            }

            if (btnOpenVehicleGallery != null && txtOpenVehicleGallery != null)
            {
                bool galOpen = fleet.IsGalleryAccessible(out int reqGalLvl, out _);
                txtOpenVehicleGallery.text = galOpen
                    ? $"ARAÇ SATIN AL ({fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots})"
                    : $"🔒 ARAÇ SATIN AL (Oyuncu Sv.{reqGalLvl} Gerekli)";
                Image galOpenBg = btnOpenVehicleGallery.GetComponent<Image>();
                if (galOpenBg != null) galOpenBg.color = galOpen ? ColNavActive : ColSubInactive;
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
            rootRt.anchorMin = new Vector2(0.03f, 0.020f);
            rootRt.anchorMax = new Vector2(0.97f, 0.698f);
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Acilir-kapanir sirket filtre dropdown butonu
            Sprite spr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
            Image toggleImg = UIStyleHelper.CreatePanel(
                root.transform, "Btn_Company_Filter_Dropdown",
                new Color(0.106f, 0.212f, 0.365f, 0.98f), spr,
                new Vector2(0f, 0.905f), new Vector2(1f, 1f), false);
            toggleImg.pixelsPerUnitMultiplier = 1.0f;
            _txtVehicleFilterToggle = UIStyleHelper.CreateLabel(
                toggleImg.transform, "Lbl", "Filtre: Tümü  ▾", 13, 17,
                new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.Regular);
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

            // ScrollView (alinan araclarin listesi)
            GameObject scrollGo = new GameObject("Owned_Vehicles_Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            scrollGo.transform.SetParent(root.transform, false);
            RectTransform sRt = scrollGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0.888f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;

            // Dropdown acilir liste katmani (ustte acilir)
            GameObject ddGo = new GameObject("Company_Filter_DropdownList", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            ddGo.transform.SetParent(root.transform, false);
            RectTransform ddRt = ddGo.GetComponent<RectTransform>();
            ddRt.anchorMin = new Vector2(0f, 0.56f);
            ddRt.anchorMax = new Vector2(1f, 0.90f);
            ddRt.offsetMin = Vector2.zero;
            ddRt.offsetMax = Vector2.zero;
            Image ddBg = ddGo.GetComponent<Image>();
            ddBg.sprite = spr;
            ddBg.type = Image.Type.Sliced;
            ddBg.color = new Color(0.075f, 0.106f, 0.169f, 0.99f);
            VerticalLayoutGroup ddVl = ddGo.GetComponent<VerticalLayoutGroup>();
            ddVl.spacing = 6f;
            ddVl.padding = new RectOffset(8, 8, 8, 8);
            ddVl.childControlWidth = true;
            ddVl.childControlHeight = true;
            ddVl.childForceExpandWidth = true;
            ddVl.childForceExpandHeight = true;
            _ownedVehicleFilterRow = ddGo.transform;
            _vehicleFilterDropdownPanel = ddGo;
            ddGo.SetActive(false);

            Image sBg = scrollGo.GetComponent<Image>();
            sBg.color = new Color(0.075f, 0.106f, 0.169f, 0.45f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = true;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform cRt = contentGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vl = contentGo.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 14f;
            vl.padding = new RectOffset(10, 10, 10, 10);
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

            for (int i = _ownedVehicleFilterRow.childCount - 1; i >= 0; i--)
                Destroy(_ownedVehicleFilterRow.GetChild(i).gameObject);

            var regMgr = RegionManager.Instance;
            AddVehicleFilterChip("TÜMÜ", "");
            if (regMgr != null && regMgr.Regions != null)
            {
                for (int i = 0; i < regMgr.Regions.Count; i++)
                {
                    var r = regMgr.Regions[i];
                    if (r == null || !r.isUnlocked) continue;
                    string shortName = string.IsNullOrEmpty(r.regionName) ? $"Bölge {i + 1}" : r.regionName.Split(' ')[0];
                    AddVehicleFilterChip(shortName, r.regionId);
                }
            }

            for (int i = _ownedVehicleScrollContent.childCount - 1; i >= 0; i--)
                Destroy(_ownedVehicleScrollContent.GetChild(i).gameObject);

            var list = fleet.OwnedVehicles;
            if (list == null) return;

            int shown = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var unit = list[i];
                if (unit == null) continue;
                string compId = string.IsNullOrEmpty(unit.regionCompanyId) ? "reg_kucuk_mahalle" : unit.regionCompanyId;
                if (!string.IsNullOrEmpty(_selectedVehicleFilterCompanyId) && compId != _selectedVehicleFilterCompanyId)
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

        private void AddVehicleFilterChip(string label, string companyId)
        {
            bool active = _selectedVehicleFilterCompanyId == companyId;
            Color bg = active ? new Color(0.129f, 0.588f, 0.953f, 1f) : new Color(0.106f, 0.212f, 0.365f, 0.95f);
            Sprite spr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
            Image img = UIStyleHelper.CreatePanel(_ownedVehicleFilterRow, $"Chip_{label}", bg, spr, Vector2.zero, Vector2.one, true);
            img.pixelsPerUnitMultiplier = 1.2f;
            UIStyleHelper.CreateLabel(img.transform, "Lbl", label, 11, 14, new Color(1f, 1f, 0.941f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), UIFontWeight.Regular);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                _selectedVehicleFilterCompanyId = companyId;
                _isVehicleFilterDropdownOpen = false;
                if (_vehicleFilterDropdownPanel != null) _vehicleFilterDropdownPanel.SetActive(false);
                FleetManager.Instance.ActivePurchaseCompanyId = string.IsNullOrEmpty(companyId) ? "reg_kucuk_mahalle" : companyId;
                UpdateVehicleFilterToggleLabel();
                RefreshOwnedVehiclesSection(FleetManager.Instance);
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
            _txtVehicleFilterToggle.text = $"Filtre: {name}  {arrow}";
        }

        private void CreateOwnedVehicleCard(OwnedVehicleUnit unit, VehicleTierConfig tier, string compId, RegionManager regMgr)
        {
            Sprite cardSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;
            GameObject card = new GameObject($"VehCard_{unit.unitId}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            card.transform.SetParent(_ownedVehicleScrollContent, false);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 220f);
            LayoutElement le = card.GetComponent<LayoutElement>();
            le.minHeight = 220f;
            le.preferredHeight = 220f;
            le.flexibleHeight = 0f;

            Image cardImg = card.GetComponent<Image>();
            cardImg.sprite = cardSpr;
            cardImg.type = Image.Type.Sliced;
            cardImg.pixelsPerUnitMultiplier = 0.85f;
            cardImg.color = DesignSystem.ColorTokens.Surface.Card; // #FFFFFF

            // Sol: buyuk yuvarlatilmis arac fotografi cercevesi
            Image photoBg = UIStyleHelper.CreatePanel(card.transform, "PhotoFrame", DesignSystem.ColorTokens.Background.Secondary, cardSpr,
                new Vector2(0.025f, 0.08f), new Vector2(0.28f, 0.92f), false);
            photoBg.pixelsPerUnitMultiplier = 1.0f;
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
            string speedVal = tier != null ? $"{tier.speedMultiplier:0.0}x" : "1.0x";
            string capVal = tier != null ? $"{tier.cargoCapacityKg:N0} kg" : "-";
            int lifePct = Mathf.RoundToInt(unit.lifespanInitialized ? unit.lifespanPercent : 100f);

            // Orta: isim, alt bilgi ve buyuk net istatistik satiri
            UIStyleHelper.CreateLabel(card.transform, "Title", title, 22, 30, DesignSystem.ColorTokens.Text.Primary,
                TextAnchor.MiddleLeft, new Vector2(0.305f, 0.64f), new Vector2(0.74f, 0.94f), UIFontWeight.SemiBold);

            UIStyleHelper.CreateLabel(card.transform, "Sub",
                $"Sv.{unit.tierIndex + 1} • İdeal: {idealCargo} • {companyLabel}",
                16, 21, DesignSystem.ColorTokens.Text.Secondary,
                TextAnchor.MiddleLeft, new Vector2(0.305f, 0.40f), new Vector2(0.74f, 0.64f), UIFontWeight.Regular);

            UIStyleHelper.CreateLabel(card.transform, "Stats",
                $"Hız: {speedVal}",
                18, 24, DesignSystem.ColorTokens.Text.Primary,
                TextAnchor.MiddleLeft, new Vector2(0.305f, 0.10f), new Vector2(0.74f, 0.38f), UIFontWeight.Regular);

            // Sag: durum rozeti (Yolda / Garajda / Tamirde / Arizali)
            string statusText;
            Color statusBg;
            if (unit.isOutOfService)
            {
                statusText = "ARIZALI";
                statusBg = new Color(0.82f, 0.24f, 0.24f, 1f);
            }
            else if (unit.isInMaintenance)
            {
                statusText = "TAMİRDE";
                statusBg = new Color(0.90f, 0.56f, 0.16f, 1f);
            }
            else if (unit.isInCarWash)
            {
                statusText = "YIKAMADA";
                statusBg = new Color(0.22f, 0.62f, 0.88f, 1f);
            }
            else if (unit.assignedDriverId >= 0)
            {
                statusText = "YOLDA";
                statusBg = new Color(0.145f, 0.675f, 0.455f, 1f);
            }
            else
            {
                statusText = "GARAJDA";
                statusBg = new Color(0.184f, 0.290f, 0.388f, 0.95f);
            }

            Image badge = UIStyleHelper.CreatePanel(card.transform, "StatusBadge", statusBg, cardSpr,
                new Vector2(0.76f, 0.28f), new Vector2(0.975f, 0.72f), false);
            badge.pixelsPerUnitMultiplier = 1.0f;
            UIStyleHelper.CreateLabel(badge.transform, "Lbl", statusText, 12, 16, new Color(1f, 1f, 0.941f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), UIFontWeight.Regular);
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
                new Vector2(0.04f, 0.675f), new Vector2(0.96f, 0.755f),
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
                if (n == "Uniform_ModalHeader" || n == "Btn_Depot_FleetUpgrade" || n == "Depot_Insights_Section")
                    continue;
                if (btnUpgradeWarehouse != null && (ch == btnUpgradeWarehouse.transform || ch.IsChildOf(btnUpgradeWarehouse.transform)))
                    continue;
                ch.gameObject.SetActive(false);
            }

            GameObject root = new GameObject("Depot_Insights_Section", typeof(RectTransform));
            root.transform.SetParent(panelWarehouses.transform, false);
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.04f, 0.03f);
            rt.anchorMax = new Vector2(0.96f, 0.655f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Sprite cardSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : _sharedCardSprite;

            // 1. Kapasite & Doluluk Cubuklari (Arac Slotu + Sofor Kadrosu)
            Image capCard = UIStyleHelper.CreatePanel(root.transform, "Capacity_Card", new Color(0.106f, 0.212f, 0.365f, 0.96f), cardSpr,
                new Vector2(0f, 0.66f), new Vector2(1f, 1f), false);
            capCard.pixelsPerUnitMultiplier = 0.9f;
            ModernUIKit.AddSoftShadow(capCard.gameObject, -2f);

            _txtDepotVehCap = UIStyleHelper.CreateLabel(capCard.transform, "VehLbl", "Araç Slotu: 0/0", 14, 18,
                new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.94f), UIFontWeight.Regular);
            _depotVehSlider = CreateSimpleDepotBar(capCard.transform, "VehBar", new Color(0.129f, 0.588f, 0.953f, 1f),
                new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.71f));

            _txtDepotDrvCap = UIStyleHelper.CreateLabel(capCard.transform, "DrvLbl", "Şoför Kadrosu: 0/0", 14, 18,
                new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft, new Vector2(0.04f, 0.29f), new Vector2(0.96f, 0.51f), UIFontWeight.Regular);
            _depotDrvSlider = CreateSimpleDepotBar(capCard.transform, "DrvBar", new Color(0.145f, 0.675f, 0.455f, 1f),
                new Vector2(0.04f, 0.13f), new Vector2(0.96f, 0.28f));

            // 2. Kargo Cikis / Yukleme Hizi Karti
            Image spdCard = UIStyleHelper.CreatePanel(root.transform, "LoadingSpeed_Card", new Color(0.165f, 0.310f, 0.475f, 0.96f), cardSpr,
                new Vector2(0f, 0.48f), new Vector2(1f, 0.635f), false);
            spdCard.pixelsPerUnitMultiplier = 0.9f;
            _txtDepotLoadingSpeed = UIStyleHelper.CreateLabel(spdCard.transform, "SpeedTxt",
                "Kargo Yükleme Hızı: +%0  (Depo seviyesiyle artar)", 14, 18,
                new Color(0.890f, 0.949f, 0.992f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.Regular);

            // 4. Kurulu Lojistik Sirketleri Ozeti (tiklayinca Araclar ekranini o sirkete filtreler)
            UIStyleHelper.CreateLabel(root.transform, "CompaniesTitle", "KURULU LOJİSTİK ŞİRKETLERİ", 13, 17,
                DesignSystem.ColorTokens.Text.Primary, TextAnchor.MiddleLeft,
                new Vector2(0.01f, 0.405f), new Vector2(0.99f, 0.465f), UIFontWeight.SemiBold);

            GameObject compScroll = new GameObject("Depot_Companies_List", typeof(RectTransform), typeof(VerticalLayoutGroup));
            compScroll.transform.SetParent(root.transform, false);
            RectTransform csRt = compScroll.GetComponent<RectTransform>();
            csRt.anchorMin = new Vector2(0f, 0f);
            csRt.anchorMax = new Vector2(1f, 0.395f);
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
                    new Vector2(0.04f, 0.775f), new Vector2(0.96f, 0.865f),
                    out txtUpgradeWarehouse, "up", true, 16, 22);
                btnUpgradeWarehouse.onClick.AddListener(() =>
                {
                    var whInst = WarehouseManager.Instance;
                    var ecoInst = EconomyManager.Instance;
                    if (whInst == null || whInst.IsMaxLevel) return;
                    double upCost = whInst.GetUpgradeCost();
                    if (ecoInst == null || !ecoInst.CanAfford(upCost))
                    {
                        ShowToast($"Depo yükseltme için ₺{upCost:N0} gerekli.", isWarning: true);
                        return;
                    }
                    if (whInst.TryUpgradeWarehouse())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                        RefreshAllUI();
                        ShowToast($"Depo Sv.{whInst.WarehouseLevel} oldu! Kapasite: {whInst.MaxCourierCapacity} Araç, {whInst.MaxDriverCapacity} Şoför", isWarning: false);
                        SwitchTab(GameTab.Home);
                        MapManager.FocusAndAnimateBusinessInWorld("biz_depot");
                    }
                });
            }

            if (btnUpgradeWarehouse != null && txtUpgradeWarehouse != null)
            {
                btnUpgradeWarehouse.gameObject.SetActive(true);
                btnUpgradeWarehouse.transform.SetAsLastSibling();
                UIStyleHelper.SetAnchors(btnUpgradeWarehouse.GetComponent<RectTransform>(),
                    new Vector2(0.04f, 0.775f), new Vector2(0.96f, 0.865f));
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
                    if (whBg != null) whBg.color = canUp ? ColGreen : ColDisabled;
                    txtUpgradeWarehouse.text = $"DEPO YÜKSELT  •  Lv.{wh.WarehouseLevel + 1} (₺{cost:N0})";
                }
                txtUpgradeWarehouse.color = DesignSystem.ColorTokens.Text.OnDark;
            }

            EnsureDepotFleetUpgradeButton();
            if (_btnDepotFleetUpgrade != null && _txtDepotFleetUpgrade != null && fleet != null)
            {
                UIStyleHelper.SetAnchors(_btnDepotFleetUpgrade.GetComponent<RectTransform>(),
                    new Vector2(0.04f, 0.675f), new Vector2(0.96f, 0.755f));
                bool canFlt = fleet.CanUpgradeFleet(out string fltReason);
                if (_imgDepotFleetUpgrade != null) _imgDepotFleetUpgrade.color = canFlt ? ModernPalette.UpgradeBlue : ColDisabled;
                _txtDepotFleetUpgrade.text = $"FİLO YÜKSELT  •  {fltReason}";
            }

            if (_cityHubButtons != null)
            {
                for (int i = 0; i < _cityHubButtons.Count; i++)
                {
                    if (_cityHubButtons[i] != null) _cityHubButtons[i].gameObject.SetActive(false);
                }
            }

            EnsureDepotInsightsSection();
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
                        if (fleet != null && fleet.OwnedVehicles != null)
                        {
                            for (int v = 0; v < fleet.OwnedVehicles.Count; v++)
                            {
                                var u = fleet.OwnedVehicles[v];
                                if (u == null) continue;
                                string cid = string.IsNullOrEmpty(u.regionCompanyId) ? "reg_kucuk_mahalle" : u.regionCompanyId;
                                if (cid == r.regionId) vehCount++;
                            }
                        }

                        string capturedId = r.regionId;
                        GameObject row = new GameObject($"CompRow_{r.regionId}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                        row.transform.SetParent(_depotCompaniesContent, false);
                        row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 58f);
                        row.GetComponent<LayoutElement>().preferredHeight = 58f;
                        Image rImg = row.GetComponent<Image>();
                        rImg.sprite = rowSpr;
                        rImg.type = Image.Type.Sliced;
                        rImg.color = new Color(0.165f, 0.310f, 0.475f, 0.96f);
                        UIStyleHelper.CreateLabel(row.transform, "Lbl",
                            $"{r.regionName} Lojistik  •  {vehCount} Araç  •  {RegionManager.GetEffectiveMultiplier(r):0.00}x",
                            14, 18, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                            new Vector2(0.04f, 0.08f), new Vector2(0.84f, 0.92f), UIFontWeight.Regular);
                        UIStyleHelper.CreateLabel(row.transform, "Arrow", "GÖR >", 13, 16,
                            new Color(0.627f, 0.878f, 0.937f, 1f), TextAnchor.MiddleRight,
                            new Vector2(0.80f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.Regular);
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
