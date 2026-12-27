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
            int urgentOffersBadge = CommercialSystemsManager.Instance != null ? CommercialSystemsManager.Instance.UrgentOffers.Count : 0;
            SetTopBadges(urgentOffersBadge, readyGoalsBadge);

            int claimableMapCount = RegionQuestManager.Instance != null ? RegionQuestManager.Instance.GetClaimableQuestCount() : 0;
            SetSideBadge(_badgeMapSide, _txtBadgeMapSide, claimableMapCount);
            if (_txtOpenProgressionMap != null)
                _txtOpenProgressionMap.text = claimableMapCount > 0 ? $"HARİTA ({claimableMapCount})" : "HARİTA";

            SetSideBadge(_badgeQuestsSide, _txtBadgeQuestsSide, readyGoalsBadge);
            if (_txtOpenQuests != null)
                _txtOpenQuests.text = readyGoalsBadge > 0 ? $"GÖREVLER ({readyGoalsBadge})" : "GÖREVLER";

            int readyNonGoals = RetentionAndEventsManager.Instance != null
                ? Mathf.Max(0, RetentionAndEventsManager.Instance.GetReadyToClaimCount() - readyGoalsBadge)
                : 0;
            int companyBadgeCnt = readyNonGoals + urgentOffersBadge;
            SetSideBadge(_badgeCompanySide, _txtBadgeCompanySide, companyBadgeCnt);
            if (_txtOpenCompanyHub != null)
                _txtOpenCompanyHub.text = companyBadgeCnt > 0 ? $"ŞİRKET ({companyBadgeCnt})" : "ŞİRKET";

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

            // Alt bar Yikama sekmesi canli sayaci
            if (navButtonLabels != null && navButtonLabels.Count > 4 && navButtonLabels[4] != null)
            {
                var cwMgr = CarWashManager.Instance;
                int washPending = cwMgr != null ? (cwMgr.ActiveWashingBayCount + cwMgr.WashQueue.Count) : 0;
                navButtonLabels[4].text = washPending > 0 ? $"Yıkama ({washPending})" : "Yıkama";
            }

            // 3. Aktif Cekmece Paneli
            if (_activeTab == GameTab.Vehicles) RefreshVehiclesPanel();
            else if (_activeTab == GameTab.Warehouses) RefreshWarehousesPanel();
            else if (_activeTab == GameTab.CarWash) _carWashPanelUI?.RefreshAll();
            else if (_activeTab == GameTab.Profile) RefreshProfilePanel(deliveries, companyLevel, estHourly);
        }

        private void RefreshVehiclesPanel()
        {
            var eco = EconomyManager.Instance;
            var fleet = FleetManager.Instance;
            if (eco == null || fleet == null) return;

            if (txtFleetHeader != null)
            {
                int washCount = CarWashManager.Instance != null ? (CarWashManager.Instance.ActiveWashingBayCount + CarWashManager.Instance.WashQueue.Count) : 0;
                string washNote = washCount > 0 ? $"  |  Yıkamada: {washCount}" : "";
                txtFleetHeader.text = $"Araç: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots} (Yolda: {fleet.ActiveCourierCount}){washNote}  |  Galeri Sv.{fleet.GalleryLevel}  |  Filo Sv.{fleet.FleetLevel}";
            }

            if (btnOpenVehicleGallery != null && txtOpenVehicleGallery != null)
            {
                bool galOpen = fleet.IsGalleryAccessible(out int reqGalLvl, out _);
                txtOpenVehicleGallery.text = galOpen
                    ? $"ARAÇ GALERİSİ & SATIN AL ({fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots})"
                    : $"🔒 ARAÇ GALERİSİ (Oyuncu Sv.{reqGalLvl} Gerekli)";
                Image galOpenBg = btnOpenVehicleGallery.GetComponent<Image>();
                if (galOpenBg != null) galOpenBg.color = galOpen ? ColNavActive : ColSubInactive;
                btnOpenVehicleGallery.interactable = true;
            }

            if (btnUpgradeGallery != null && txtUpgradeGallery != null)
            {
                bool canGal = fleet.CanUpgradeGallery(out string galReason);
                btnUpgradeGallery.interactable = true;
                Image gBg = btnUpgradeGallery.GetComponent<Image>();
                if (gBg != null) gBg.color = canGal ? ColAmber : ColDisabled;
                txtUpgradeGallery.text = galReason;
            }

            if (btnUpgradeFleet != null && txtUpgradeFleet != null)
            {
                bool canFlt = fleet.CanUpgradeFleet(out string fltReason);
                btnUpgradeFleet.interactable = true;
                Image fBg = btnUpgradeFleet.GetComponent<Image>();
                if (fBg != null) fBg.color = canFlt ? ColGreen : ColDisabled;
                txtUpgradeFleet.text = fltReason;
            }

            if (btnUpgradeSpeed != null && txtUpgradeSpeed != null)
            {
                Image sBg = btnUpgradeSpeed.GetComponent<Image>();
                if (fleet.IsSpeedMaxLevel)
                {
                    btnUpgradeSpeed.interactable = true;
                    if (sBg != null) sBg.color = ColGreen;
                    txtUpgradeSpeed.text = $"HIZ MAX\nSv.{fleet.VehicleSpeedLevel}";
                }
                else
                {
                    double spdCost = fleet.GetSpeedUpgradeCost();
                    bool canSpd = eco.CanAfford(spdCost);
                    btnUpgradeSpeed.interactable = true;
                    if (sBg != null) sBg.color = canSpd ? ModernPalette.UpgradeBlue : ColDisabled;
                    txtUpgradeSpeed.text = $"HIZ Lv.{fleet.VehicleSpeedLevel} → Lv.{fleet.VehicleSpeedLevel + 1}\n{NumberFormatter.FormatMoneyCompact(spdCost)}";
                }
            }

            if (btnUpgradeIncome != null && txtUpgradeIncome != null)
            {
                Image iBg = btnUpgradeIncome.GetComponent<Image>();
                if (eco.IsIncomeMaxLevel)
                {
                    btnUpgradeIncome.interactable = true;
                    if (iBg != null) iBg.color = ColGreen;
                    txtUpgradeIncome.text = $"GELİR MAX\nSv.{eco.IncomeLevel}";
                }
                else
                {
                    double incCost = eco.GetIncomeUpgradeCost();
                    bool canInc = eco.CanAfford(incCost);
                    btnUpgradeIncome.interactable = true;
                    if (iBg != null) iBg.color = canInc ? ColGreen : ColDisabled;
                    txtUpgradeIncome.text = $"GELİR Lv.{eco.IncomeLevel} → Lv.{eco.IncomeLevel + 1}\n{NumberFormatter.FormatMoneyCompact(incCost)}";
                }
            }
        }

        private void RefreshWarehousesPanel()
        {
            var eco = EconomyManager.Instance;
            var wh = WarehouseManager.Instance;
            var reg = RegionManager.Instance;
            var cityMgr = CityPrestigeManager.Instance;
            var fleet = FleetManager.Instance;
            if (eco == null || wh == null) return;

            if (btnUpgradeWarehouse != null && txtUpgradeWarehouse != null)
            {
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
                    if (whBg != null) whBg.color = canUp ? ColNavActive : ColAmber;
                    txtUpgradeWarehouse.text = $"DEPO YÜKSELT (Sv.{wh.WarehouseLevel})  •  {wh.MaxCourierCapacity} Araç, {wh.MaxDriverCapacity} Şoför >";
                }
            }

            if (reg != null)
            {
                var list = reg.Regions;
                for (int i = 0; i < regionUnlockButtons.Count && i < list.Count; i++)
                {
                    var r = list[i];
                    float effMult = RegionManager.GetEffectiveMultiplier(r);
                    Image rBg = regionUnlockButtons[i].GetComponent<Image>();
                    if (r.isUnlocked)
                    {
                        regionUnlockButtons[i].interactable = false;
                        if (rBg != null) rBg.color = ColGreen;
                        regionButtonTexts[i].text = $"{r.regionName}  •  {effMult:0.00}x  •  AÇIK";
                    }
                    else
                    {
                        bool canOpen = reg.CanUnlockRegion(r, out string lockReason);
                        regionUnlockButtons[i].interactable = true;
                        if (rBg != null) rBg.color = canOpen ? ColAmber : ColSubInactive;
                        regionButtonTexts[i].text = $"{r.regionName} ({effMult:0.00}x)  •  {lockReason}";
                    }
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
