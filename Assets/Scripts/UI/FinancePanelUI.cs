using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Company;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Regions;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Modern Finans ekrani: Saatlik/gunluk kazanc, toplam gelir/gider, oto yikama sarf/maas dokumu,
    /// net kar, aktif carpan analizi ve hizli gelir yukseltme karti.
    /// </summary>
    public class FinancePanelUI : MonoBehaviour
    {
        private UITextHandle _txtHourlyHero;
        private UITextHandle _txtNetProfitHero;
        private UITextHandle _txtTotalMultHero;
        private RectTransform _scrollContent;
        private readonly List<UICardView> _cardPool = new List<UICardView>(8);
        private bool _built;

        public void Initialize()
        {
            if (!_built)
            {
                BuildLayout();
                _built = true;
            }
            Refresh();
        }

        private void OnEnable()
        {
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
                EconomyManager.Instance.OnUpgradesChanged += Refresh;
            }
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged += Refresh;

            if (_built) Refresh();
        }

        private void OnDisable()
        {
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
                EconomyManager.Instance.OnUpgradesChanged -= Refresh;
            }
            if (CarWashManager.Instance != null)
                CarWashManager.Instance.OnCarWashStateChanged -= Refresh;
        }

        private void HandleMoneyChanged(double _)
        {
            if (_built && gameObject.activeInHierarchy) Refresh();
        }

        private void BuildLayout()
        {
            var theme = UITheme.Current;

            // Ust 3'lu KPI Ozet Karti (y: 0.74 - 0.96)
            Image heroBg = UIStyleHelper.CreatePanel(
                transform, "Finance_HeroCard", theme.cardBackground, UISpriteKit.Card,
                new Vector2(0.03f, 0.74f), new Vector2(0.97f, 0.96f), false);

            BuildKpiColumn(heroBg.transform, "KPI_Hourly", "SAATLİK GELİR", "₺0/sa", theme.primary, new Vector2(0.02f, 0.08f), new Vector2(0.34f, 0.92f), out _txtHourlyHero);
            BuildKpiColumn(heroBg.transform, "KPI_Net", "NET KÂR", "₺0", theme.success, new Vector2(0.35f, 0.08f), new Vector2(0.67f, 0.92f), out _txtNetProfitHero);
            BuildKpiColumn(heroBg.transform, "KPI_Mult", "TOPLAM ÇARPAN", "1.00x", theme.secondary, new Vector2(0.68f, 0.08f), new Vector2(0.98f, 0.92f), out _txtTotalMultHero);

            // Detay Kartlari ScrollView (y: 0.02 - 0.72)
            _scrollContent = UIStyleHelper.CreateScrollView(transform, "Finance_Scroll", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.72f));
        }

        private static void BuildKpiColumn(Transform parent, string name, string caption, string initialValue, Color valueColor, Vector2 min, Vector2 max, out UITextHandle valueHandle)
        {
            Image box = UIStyleHelper.CreatePanel(parent, name, UITheme.Current.cardMuted, UISpriteKit.CardFlat, min, max, false);
            UIStyleHelper.CreateText(box.transform, "Cap", caption, UITextRole.Micro, UITheme.Current.textMuted, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.92f));
            valueHandle = UIStyleHelper.CreateText(box.transform, "Val", initialValue, UITextRole.H3, valueColor, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.58f));
        }

        public void Refresh()
        {
            var eco = EconomyManager.Instance;
            var fleet = FleetManager.Instance;
            if (!_built || eco == null || fleet == null) return;

            var theme = UITheme.Current;
            var del = DeliveryManager.Instance;
            var reg = RegionManager.Instance;
            var city = CityPrestigeManager.Instance;
            var ops = OperationsManager.Instance;
            var cw = CarWashManager.Instance;
            var events = WorldEventsManager.Instance;

            double estHourly = OfflineManager.Instance != null
                ? OfflineManager.Instance.CalculateEarningsForDuration(3600)
                : Math.Round(fleet.ActiveCourierCount * 3600.0 * eco.GetGlobalIncomeMultiplier());
            double estDaily = Math.Round(estHourly * 24.0);
            double netProfit = eco.TotalEarned - eco.TotalSpent;
            float totalMult = eco.GetGlobalIncomeMultiplier() * fleet.GetAverageActiveVehicleRewardMultiplier() * (events != null ? events.RushHourMultiplier : 1f);

            _txtHourlyHero.Text = $"₺{estHourly:N0}/sa";
            _txtNetProfitHero.Text = $"₺{netProfit:N0}";
            _txtNetProfitHero.Color = netProfit >= 0 ? theme.success : theme.danger;
            _txtTotalMultHero.Text = $"{totalMult:0.00}x";

            int idx = 0;
            float rowH = theme.cardHeightCompact;
            float gap = theme.cardSpacing;

            // 1. Gelir Ozeti
            int deliveries = del != null ? del.CompletedDeliveriesCount : 0;
            UICardView.GetOrCreate(_cardPool, _scrollContent, idx, "FinCard").Configure(
                idx++, rowH, gap, theme.cardBackground, null,
                $"Toplam Gelir: ₺{eco.TotalEarned:N0}",
                $"Tahmini Günlük: ₺{estDaily:N0}  •  Teslimat: {deliveries}  •  Sözleşme: +₺{eco.TotalContractIncome:N0}",
                badgeText: "GELİR", badgeColor: theme.success);

            // 2. Isletme Giderleri (Personel Maasi + Arac Bakimi + Oto Yikama + Yakit + Sigorta)
            double totalOp = eco.TotalWashExpenses + eco.TotalSalaryExpenses + eco.TotalMaintenanceExpenses + eco.TotalFuelExpenses + eco.TotalInsuranceExpenses;
            double cwSalaryPerMin = cw != null ? cw.GetTotalWorkerSalaryPerMinute() : 0;
            UICardView.GetOrCreate(_cardPool, _scrollContent, idx, "FinCard").Configure(
                idx++, rowH, gap, theme.cardBackground, null,
                $"İşletme Giderleri: ₺{totalOp:N0}",
                $"Maaş: ₺{eco.TotalSalaryExpenses:N0} • Bakım: ₺{eco.TotalMaintenanceExpenses:N0} • Yakıt: ₺{eco.TotalFuelExpenses:N0} • Sigorta: ₺{eco.TotalInsuranceExpenses:N0} • Yıkama: ₺{eco.TotalWashExpenses:N0} (₺{cwSalaryPerMin:N0}/dk)",
                badgeText: "GİDER", badgeColor: theme.warning);

            // 3. Genel Harcamalar
            UICardView.GetOrCreate(_cardPool, _scrollContent, idx, "FinCard").Configure(
                idx++, rowH, gap, theme.cardBackground, null,
                $"Toplam Yatırım & Harcama: ₺{eco.TotalSpent:N0}",
                $"Mevcut Kasa: ₺{eco.CurrentMoney:N0}  •  Elmas: {eco.CurrentGems}",
                badgeText: "KASA", badgeColor: theme.primary);

            // 4. Aktif Carpan Analizi
            float regM = reg != null ? reg.TotalRegionBonusMultiplier : 1f;
            float cityM = city != null ? city.ActiveCityIncomeMultiplier : 1f;
            float mgrM = ops != null ? ops.ManagerIncomeMultiplier : 1f;
            UICardView.GetOrCreate(_cardPool, _scrollContent, idx, "FinCard").Configure(
                idx++, rowH, gap, theme.cardHighlight, null,
                $"Gelir Çarpanları  •  Toplam {totalMult:0.00}x",
                $"Gelir: {eco.CurrentIncomeMultiplier:0.00}x  •  Bölge: {regM:0.00}x  •  Şehir: {cityM:0.0}x  •  Yönetici: {mgrM:0.00}x");

            // 5. Hizli Gelir Yukseltme Yatirimi
            bool isMax = eco.IsIncomeMaxLevel;
            double upCost = eco.GetIncomeUpgradeCost();
            bool canAfford = !isMax && eco.CanAfford(upCost);
            UICardView.GetOrCreate(_cardPool, _scrollContent, idx, "FinCard").Configure(
                idx++, rowH, gap, theme.cardBackground, null,
                $"Teslimat Gelir Seviyesi (Sv.{eco.IncomeLevel}/{eco.MaxIncomeLevel})",
                isMax ? "Maksimum gelir seviyesine ulaşıldı." : $"Sonraki seviye tüm teslimat gelirini artırır.",
                primaryText: isMax ? "MAX" : $"YÜKSELT\n₺{upCost:N0}",
                primaryVariant: UIButtonVariant.Upgrade,
                primaryInteractable: canAfford,
                onPrimary: () =>
                {
                    if (EconomyManager.Instance.TryUpgradeIncome())
                    {
                        AudioManager.Instance?.PlayUpgrade();
                        SaveManager.Instance?.SaveGame();
                        UIToastBanner.ShowSuccess($"Gelir seviyesi Sv.{EconomyManager.Instance.IncomeLevel} oldu!");
                        Refresh();
                    }
                    else
                    {
                        UIToastBanner.ShowError($"Yetersiz bakiye (₺{upCost:N0} gerekli)");
                    }
                });

            for (int i = idx; i < _cardPool.Count; i++)
                _cardPool[i].Root.SetActive(false);

            _scrollContent.sizeDelta = new Vector2(0f, Mathf.Max(260f, idx * (rowH + gap) + 16f));
        }
    }
}
