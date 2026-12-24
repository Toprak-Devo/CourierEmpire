using System;
using UnityEngine;
using CourierEmpire.CarWash;
using CourierEmpire.Delivery;
using CourierEmpire.RepairShop;
using CourierEmpire.Save;
using CourierEmpire.Simulation;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Economy
{
    public class OfflineManager : MonoBehaviour
    {
        public static OfflineManager Instance { get; private set; }

        [Header("Offline Kazanc Ayarlari")]
        [SerializeField] private double maxOfflineSeconds = 4 * 3600;
        [SerializeField] private double minOfflineSecondsToShowPopup = 30;
        [SerializeField] private float offlineEfficiencyRate = 0.45f;

        public event Action<TimeSpan, double> OnOfflineEarningsCalculated;
        public event Action<OfflineReportData> OnOfflineReportCalculated;

        public bool HasPendingOfflinePopup { get; private set; }
        public TimeSpan PendingOfflineDuration { get; private set; }
        public double PendingOfflineReward { get; private set; }
        public OfflineReportData PendingOfflineReport { get; private set; }

        private long _pausedAtUtcTicks;
        private bool _checkedOnStartup;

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
            if (Instance == this) Instance = null;
        }

        public void CheckOfflineEarningsOnStartup()
        {
            if (_checkedOnStartup) return;
            _checkedOnStartup = true;

            if (SaveManager.Instance == null || !SaveManager.Instance.HasSavedData) return;
            GameSaveData data = SaveManager.Instance.LoadedData;
            if (data == null || data.lastSaveUtcTicks <= 0) return;

            ProcessElapsedOfflineSince(data.lastSaveUtcTicks);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                _pausedAtUtcTicks = DateTime.UtcNow.Ticks;
            }
            else if (_pausedAtUtcTicks > 0)
            {
                long sinceTicks = _pausedAtUtcTicks;
                _pausedAtUtcTicks = 0;
                ProcessElapsedOfflineSince(sinceTicks);
            }
        }

        private void ProcessElapsedOfflineSince(long fromUtcTicks)
        {
            long nowTicks = DateTime.UtcNow.Ticks;
            long diffTicks = nowTicks - fromUtcTicks;
            if (diffTicks <= 0) return;

            double elapsedSeconds = TimeSpan.FromTicks(diffTicks).TotalSeconds;
            if (elapsedSeconds <= 1.0) return;

            double clampedSeconds = Math.Min(elapsedSeconds, maxOfflineSeconds);

            // Offline sureyi Oto Yikama isletmesine de uygula (devam eden yikamalar ve kuyruk guncellenir)
            CarWashManager.Instance?.ProcessOfflineTime(clampedSeconds);
            RepairShopManager.Instance?.ProcessOfflineTime(clampedSeconds);

            if (elapsedSeconds < minOfflineSecondsToShowPopup) return;

            OfflineReportData report = CalculateOfflineReport(clampedSeconds);
            ApplyOfflineFinancials(report, clampedSeconds);

            TimeSpan duration = TimeSpan.FromSeconds(clampedSeconds);
            PendingOfflineDuration = duration;
            PendingOfflineReward = report.netProfit;
            PendingOfflineReport = report;
            HasPendingOfflinePopup = true;

            SaveManager.Instance?.SaveGame();
            OnOfflineReportCalculated?.Invoke(report);
            OnOfflineEarningsCalculated?.Invoke(duration, report.netProfit);
        }

        public void AcknowledgeOfflinePopup()
        {
            HasPendingOfflinePopup = false;
            PendingOfflineReward = 0;
            PendingOfflineDuration = TimeSpan.Zero;
            PendingOfflineReport = null;
        }

        public OfflineReportData CalculateOfflineReport(double seconds)
        {
            var fleet = FleetManager.Instance;
            var eco = EconomyManager.Instance;
            var sim = CompanySimulationManager.Instance;
            var bal = eco != null ? eco.Balance : null;

            int activeVehicles = fleet != null ? Mathf.Max(0, fleet.ActiveCourierCount) : 1;
            int totalVehicles = fleet != null ? Mathf.Max(1, fleet.TotalOwnedVehicles) : 1;
            int driverCount = fleet != null && fleet.HiredDrivers != null ? fleet.HiredDrivers.Count : 1;

            float speed = fleet != null ? Mathf.Max(2f, fleet.CurrentCourierSpeed * fleet.GetAverageActiveEffectiveSpeedMultiplier()) : 5.5f;
            float globalMult = eco != null ? eco.GetGlobalIncomeMultiplier() : 1f;
            float avgFleetMult = fleet != null ? fleet.GetAverageActiveVehicleRewardMultiplier() : 1f;
            double avgBase = DeliveryManager.Instance != null ? DeliveryManager.Instance.GetAverageBaseDeliveryReward() : 65.0;

            float avgSatisfaction = sim != null ? sim.CustomerSatisfaction : 80f;
            float satEfficiency = Mathf.Lerp(0.70f, 1.08f, Mathf.Clamp01(avgSatisfaction / 100f));

            double avgTripSeconds = Math.Max(9.0, 95.0 / speed);
            double potentialDeliveries = (Mathf.Max(1, activeVehicles) / avgTripSeconds) * seconds * offlineEfficiencyRate * satEfficiency;

            // Dusuk memnuniyet veya yakiti az araclar yuzunden iptal edilen siparis tahmini
            int lowFuelCount = 0;
            if (fleet != null && fleet.OwnedVehicles != null)
            {
                for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
                {
                    var v = fleet.OwnedVehicles[i];
                    if (v != null && v.assignedDriverId >= 0 && v.fuelLevel < 20f && fleet.GetTierFuelTankLitres(v.tierIndex) > 0.1f)
                        lowFuelCount++;
                }
            }

            float cancelRate = Mathf.Clamp((lowFuelCount / (float)Mathf.Max(1, totalVehicles)) * 0.25f + (avgSatisfaction < 60f ? 0.12f : 0.03f), 0.02f, 0.35f);
            int totalAttempted = Math.Max(1, (int)Math.Round(potentialDeliveries));
            int cancelledOrders = activeVehicles == 0 ? totalAttempted : Mathf.Min(totalAttempted - 1, Mathf.Max(0, (int)Math.Round(totalAttempted * cancelRate)));
            int completedDeliveries = activeVehicles == 0 ? 0 : Math.Max(1, totalAttempted - cancelledOrders);

            double rewardPerDelivery = Math.Max(20.0, avgBase * globalMult * avgFleetMult * 0.55);
            double grossRevenue = Math.Round(completedDeliveries * rewardPerDelivery);

            double minutes = seconds / 60.0;
            double drvSalaryPerMin = bal != null ? bal.driverSalaryPerMinute : 16.0;
            double maintPerMin = bal != null ? bal.vehicleMaintenancePerMinute : 10.0;
            float fuelPrice = sim != null ? sim.GetEffectiveFuelPricePerLitre(out _) : CompanySimulationManager.BASE_FUEL_PRICE;

            double fuelExpense = Math.Round(completedDeliveries * 0.42 * fuelPrice * 0.32);
            double salaryExpense = Math.Round(driverCount * drvSalaryPerMin * minutes * 0.45);
            double maintenanceExpense = Math.Round(totalVehicles * maintPerMin * minutes * 0.45);
            double insuranceExpense = sim != null ? Math.Round(sim.GetTotalInsurancePremiumPerMinute() * minutes * 0.45) : 0;

            double totalExpenses = fuelExpense + salaryExpense + maintenanceExpense + insuranceExpense;
            double netProfit = Math.Round(grossRevenue - totalExpenses);

            return new OfflineReportData
            {
                elapsedSeconds = seconds,
                completedDeliveries = completedDeliveries,
                cancelledOrders = cancelledOrders,
                grossRevenue = grossRevenue,
                fuelExpense = fuelExpense,
                salaryExpense = salaryExpense,
                maintenanceExpense = maintenanceExpense,
                insuranceExpense = insuranceExpense,
                netProfit = netProfit,
                averageSatisfaction = avgSatisfaction,
                summaryNote = activeVehicles == 0
                    ? "Atanmış veya müsait yakıtlı aktif aracın olmadığı için çevrimdışı teslimat yapılamadı."
                    : "Oyunda aktifken acil teslimatlar, sözleşmeler ve yakıt yönetimi ile daha yüksek kâr elde edersin."
            };
        }

        private void ApplyOfflineFinancials(OfflineReportData report, double clampedSeconds)
        {
            if (report == null || EconomyManager.Instance == null) return;

            if (report.grossRevenue > 0) EconomyManager.Instance.AddMoney(report.grossRevenue);
            if (report.fuelExpense > 0) EconomyManager.Instance.ChargeFuelExpense(report.fuelExpense);
            if (report.salaryExpense > 0) EconomyManager.Instance.ChargeOperatingExpense(report.salaryExpense, isSalary: true);
            if (report.maintenanceExpense > 0) EconomyManager.Instance.ChargeMaintenanceExpense(report.maintenanceExpense);
            if (report.insuranceExpense > 0) EconomyManager.Instance.ChargeInsuranceExpense(report.insuranceExpense);

            // Aktif araclardan makul yakit dusumu (%18'in altina dusurmeden oyuncuyu hemen kilitlemez)
            if (FleetManager.Instance != null && FleetManager.Instance.OwnedVehicles != null && report.completedDeliveries > 0)
            {
                float drain = Mathf.Clamp((float)(clampedSeconds / 3600.0) * 14f, 2f, 45f);
                for (int i = 0; i < FleetManager.Instance.OwnedVehicles.Count; i++)
                {
                    var v = FleetManager.Instance.OwnedVehicles[i];
                    if (v != null && v.assignedDriverId >= 0 && FleetManager.Instance.GetTierFuelTankLitres(v.tierIndex) > 0.1f)
                    {
                        v.fuelLevel = Mathf.Max(18f, v.fuelLevel - drain);
                    }
                }
            }

            CompanySimulationManager.Instance?.NotifyOfflineReportApplied(report);
        }

        public double CalculateEarningsForDuration(double seconds)
        {
            int couriers = FleetManager.Instance != null ? Mathf.Max(1, FleetManager.Instance.ActiveCourierCount) : 1;
            float speed = FleetManager.Instance != null ? Mathf.Max(2f, FleetManager.Instance.CurrentCourierSpeed) : 5.5f;
            float globalMult = EconomyManager.Instance != null ? EconomyManager.Instance.GetGlobalIncomeMultiplier() : 1f;
            float avgFleetMult = FleetManager.Instance != null ? FleetManager.Instance.GetAverageActiveVehicleRewardMultiplier() : 1f;
            double avgBase = DeliveryManager.Instance != null ? DeliveryManager.Instance.GetAverageBaseDeliveryReward() : 65.0;

            double avgTripSeconds = Math.Max(9.0, 95.0 / speed);
            double deliveriesPerSecond = couriers / avgTripSeconds;
            double rewardPerDelivery = Math.Max(20.0, avgBase * globalMult * avgFleetMult * 0.55);

            double total = deliveriesPerSecond * rewardPerDelivery * seconds * offlineEfficiencyRate;
            return Math.Round(total);
        }

#if UNITY_EDITOR
        public void SimulateTwoHoursOffline()
        {
            double simulatedSeconds = 2 * 3600;
            CarWashManager.Instance?.ProcessOfflineTime(simulatedSeconds);
            OfflineReportData report = CalculateOfflineReport(simulatedSeconds);
            ApplyOfflineFinancials(report, simulatedSeconds);

            TimeSpan duration = TimeSpan.FromSeconds(simulatedSeconds);
            PendingOfflineDuration = duration;
            PendingOfflineReward = report.netProfit;
            PendingOfflineReport = report;
            HasPendingOfflinePopup = true;
            OnOfflineReportCalculated?.Invoke(report);
            OnOfflineEarningsCalculated?.Invoke(duration, report.netProfit);
        }
#endif
    }
}
