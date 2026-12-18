using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Simulation
{
    public struct DeliveryOutcomeEventArgs
    {
        public string VehicleUnitId;
        public int DriverId;
        public string RegionId;
        public double RewardEarned;
        public bool IsLate;
        public bool IsDamaged;
        public bool IsUrgent;
        public bool UrgentOnTime;
        public float CurrentSatisfaction;
    }

    public struct PendingUrgentDispatch
    {
        public bool HasOffer;
        public string OfferId;
        public string ClientName;
        public string RegionId;
        public double Reward;
        public float TimeLimitSeconds;
    }

    public class CompanySimulationManager : MonoBehaviour
    {
        public static CompanySimulationManager Instance { get; private set; }

        public const float BASE_FUEL_PRICE = 38f;
        private const float FUEL_PRICE_CYCLE_SECONDS = 90f;

        private readonly List<RegionReputationRecord> _regionReputations = new List<RegionReputationRecord>(8);
        private CompanyHistoryStats _history = new CompanyHistoryStats();

        private float _fuelPriceFactor = 1f;
        private float _fuelPriceTimer = FUEL_PRICE_CYCLE_SECONDS;
        private float _playTimeFlushTimer;
        private float _historySampleTimer;
        private bool _initialized;

        // Piyasa / Sezon Etkinlik Carpanlari (RetentionAndEventsManager tarafindan guncellenir)
        public float ActiveFuelPriceMultiplier { get; set; } = 1f;
        public float ActiveOrderRewardMultiplier { get; set; } = 1f;
        public float ActiveMaintenanceCostMultiplier { get; set; } = 1f;
        public float ActiveSalaryCostMultiplier { get; set; } = 1f;
        public float ActiveCompetitorAggressionMultiplier { get; set; } = 1f;
        public float ActiveBonusXpMultiplier { get; set; } = 1f;
        public string ActiveSurgeRegionId { get; set; } = "";

        public float CustomerSatisfaction { get; private set; } = 68f;
        public float CurrentFuelPricePerLitre { get; private set; } = BASE_FUEL_PRICE;
        public IReadOnlyList<RegionReputationRecord> RegionReputations => _regionReputations;
        public CompanyHistoryStats History => _history;

        public Func<PendingUrgentDispatch> UrgentOfferConsumer;
        public event Action<DeliveryOutcomeEventArgs> OnDeliveryOutcomeRecorded;
        public event Action OnSimulationChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureInitialized();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            _fuelPriceTimer -= dt;
            if (_fuelPriceTimer <= 0f)
            {
                _fuelPriceTimer = FUEL_PRICE_CYCLE_SECONDS;
                _fuelPriceFactor = UnityEngine.Random.Range(0.88f, 1.14f);
                RecalculateFuelPrice();
                OnSimulationChanged?.Invoke();
            }

            _playTimeFlushTimer += dt;
            if (_playTimeFlushTimer >= 10f)
            {
                _history.totalPlaySeconds += _playTimeFlushTimer;
                _history.managedDaysCount = Mathf.Max(1, 1 + (int)(_history.totalPlaySeconds / 180.0));
                _playTimeFlushTimer = 0f;
            }

            _historySampleTimer += dt;
            if (_historySampleTimer >= 45f)
            {
                _historySampleTimer = 0f;
                RecordTrendSnapshot();
            }
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            BuildDefaultRegionReputations();
            RecalculateFuelPrice();
            if (_history.satisfactionHistory.Count == 0)
            {
                _history.satisfactionHistory.Add(CustomerSatisfaction);
                _history.profitHistory.Add(0);
            }
        }

        private void BuildDefaultRegionReputations()
        {
            _regionReputations.Clear();
            var cfg = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.Config : null;
            if (cfg != null && cfg.regions != null && cfg.regions.Count > 0)
            {
                for (int i = 0; i < cfg.regions.Count; i++)
                {
                    var r = cfg.regions[i];
                    if (r == null) continue;
                    bool starter = r.regionId == "reg_kucuk_mahalle" || i == 0;
                    _regionReputations.Add(new RegionReputationRecord
                    {
                        regionId = r.regionId,
                        regionNameTR = r.regionNameTR,
                        reputationScore = starter ? 60f : 48f,
                        marketSharePercent = starter ? 14f : 2f
                    });
                }
                return;
            }

            _regionReputations.Add(new RegionReputationRecord
            {
                regionId = "reg_kucuk_mahalle",
                regionNameTR = "Küçük Mahalle",
                reputationScore = 60f,
                marketSharePercent = 14f
            });
        }

        public RegionReputationRecord GetOrCreateRegionRecord(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) regionId = "reg_kucuk_mahalle";
            for (int i = 0; i < _regionReputations.Count; i++)
            {
                if (_regionReputations[i].regionId == regionId)
                    return _regionReputations[i];
            }

            string displayName = regionId;
            if (UnlockManager.Instance != null)
            {
                var rData = UnlockManager.Instance.GetRegionById(regionId);
                if (rData != null && !string.IsNullOrEmpty(rData.regionNameTR))
                    displayName = rData.regionNameTR;
            }

            var rec = new RegionReputationRecord
            {
                regionId = regionId,
                regionNameTR = displayName,
                reputationScore = 50f,
                marketSharePercent = 2f
            };
            _regionReputations.Add(rec);
            return rec;
        }

        public float GetRegionReputation(string regionId)
        {
            return GetOrCreateRegionRecord(regionId).reputationScore;
        }

        public float GetRegionMarketShare(string regionId)
        {
            return GetOrCreateRegionRecord(regionId).marketSharePercent;
        }

        public float GetHighestPlayerMarketShare()
        {
            float max = 0f;
            for (int i = 0; i < _regionReputations.Count; i++)
            {
                if (_regionReputations[i].marketSharePercent > max)
                    max = _regionReputations[i].marketSharePercent;
            }
            return max;
        }

        public float GetCompanyOverallReputation()
        {
            if (_regionReputations.Count == 0) return 55f;

            string activeRegion = UnlockManager.Instance != null ? UnlockManager.Instance.ActiveRegionId : "";
            double weightedSum = 0;
            double totalWeight = 0;

            for (int i = 0; i < _regionReputations.Count; i++)
            {
                var r = _regionReputations[i];
                if (r == null) continue;
                bool isUnlocked = UnlockManager.Instance == null || UnlockManager.Instance.IsRegionUnlocked(r.regionId);
                if (!isUnlocked && _regionReputations.Count > 1) continue;

                double w = r.regionId == activeRegion ? 1.5 : 1.0;
                weightedSum += Mathf.Clamp(r.reputationScore, 0f, 100f) * w;
                totalWeight += w;
            }

            if (totalWeight <= 0.01)
            {
                for (int i = 0; i < _regionReputations.Count; i++)
                {
                    if (_regionReputations[i] == null) continue;
                    weightedSum += Mathf.Clamp(_regionReputations[i].reputationScore, 0f, 100f);
                    totalWeight += 1.0;
                }
            }

            return totalWeight > 0 ? Mathf.Clamp((float)(weightedSum / totalWeight), 0f, 100f) : 55f;
        }

        public void RecalculateFuelPrice()
        {
            bool hasFuelStation = BusinessManager.Instance != null && BusinessManager.Instance.IsBusinessOwned("biz_fuel_station");
            float stationMult = hasFuelStation ? 0.85f : 1.0f;
            CurrentFuelPricePerLitre = Mathf.Clamp(
                Mathf.Round(BASE_FUEL_PRICE * _fuelPriceFactor * ActiveFuelPriceMultiplier * stationMult),
                24f, 82f);
        }

        public float GetEffectiveFuelPricePerLitre(out bool hasStationDiscount)
        {
            hasStationDiscount = BusinessManager.Instance != null && BusinessManager.Instance.IsBusinessOwned("biz_fuel_station");
            RecalculateFuelPrice();
            return CurrentFuelPricePerLitre;
        }

        public static double GetInsuranceUpfrontCost(InsuranceTier tier)
        {
            switch (tier)
            {
                case InsuranceTier.Basic: return 180;
                case InsuranceTier.Standard: return 450;
                case InsuranceTier.Comprehensive: return 950;
                default: return 0;
            }
        }

        public static double GetInsurancePremiumPerMinute(InsuranceTier tier)
        {
            switch (tier)
            {
                case InsuranceTier.Basic: return 12;
                case InsuranceTier.Standard: return 24;
                case InsuranceTier.Comprehensive: return 42;
                default: return 0;
            }
        }

        public static float GetInsuranceCoverageRatio(InsuranceTier tier)
        {
            switch (tier)
            {
                case InsuranceTier.Basic: return 0.50f;
                case InsuranceTier.Standard: return 0.75f;
                case InsuranceTier.Comprehensive: return 0.95f;
                default: return 0f;
            }
        }

        public static string GetInsuranceLabel(InsuranceTier tier)
        {
            switch (tier)
            {
                case InsuranceTier.Basic: return "Temel (%50)";
                case InsuranceTier.Standard: return "Standart (%75)";
                case InsuranceTier.Comprehensive: return "Kasko (%95)";
                default: return "Sigortasız";
            }
        }

        public double GetTotalInsurancePremiumPerMinute()
        {
            var fleet = FleetManager.Instance;
            if (fleet == null || fleet.OwnedVehicles == null) return 0;

            double sum = 0;
            for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
            {
                var v = fleet.OwnedVehicles[i];
                if (v == null) continue;
                sum += GetInsurancePremiumPerMinute((InsuranceTier)v.insuranceTier);
            }
            return sum;
        }

        public float GetSatisfactionIncomeMultiplier()
        {
            if (CustomerSatisfaction < 40f)
                return Mathf.Lerp(0.84f, 0.94f, Mathf.Clamp01(CustomerSatisfaction / 40f));
            if (CustomerSatisfaction < 75f)
                return Mathf.Lerp(0.94f, 1.02f, (CustomerSatisfaction - 40f) / 35f);
            return Mathf.Lerp(1.02f, 1.08f, (CustomerSatisfaction - 75f) / 25f);
        }

        public float GetCombinedDeliveryIncomeMultiplier()
        {
            string activeReg = UnlockManager.Instance != null ? UnlockManager.Instance.ActiveRegionId : "reg_kucuk_mahalle";
            RegionReputationRecord rep = GetOrCreateRegionRecord(activeReg);

            float satMult = GetSatisfactionIncomeMultiplier();
            float repMult = 0.96f + (rep.reputationScore / 100f) * 0.08f; // 0.96 .. 1.04
            float domBonus = rep.marketSharePercent >= 50f ? 1.08f
                : (rep.marketSharePercent >= 25f ? 1.04f
                : (rep.marketSharePercent >= 10f ? 1.02f : 1.0f));

            float combined = satMult * repMult * domBonus * ActiveOrderRewardMultiplier;
            return Mathf.Clamp(combined, 0.75f, 1.25f);
        }

        /// <summary>
        /// Sefer sirasinda kaza/ariza ve paket hasar riskini degerlendirir.
        /// Sigorta varsa masrafin %50-%95'i karsilanir; yoksa tamami sirketten kesilir.
        /// </summary>
        public bool EvaluateTripIncident(OwnedVehicleUnit veh, HiredDriverUnit drv, out bool damagedPackage, out double netCostCharged, out string incidentSummary)
        {
            damagedPackage = false;
            netCostCharged = 0;
            incidentSummary = "";

            if (_history.totalDeliveries < 5 || veh == null) return false;

            float baseRisk = 0.018f;
            if (veh.dirtiness > 65f) baseRisk += 0.018f;
            if (drv != null) baseRisk *= drv.DamageRiskMultiplier;

            if (UnityEngine.Random.value > baseRisk) return false;

            damagedPackage = true;
            double baseIncidentCost = 140 + veh.tierIndex * 85;
            InsuranceTier ins = (InsuranceTier)veh.insuranceTier;
            float coverage = GetInsuranceCoverageRatio(ins);

            double covered = Math.Round(baseIncidentCost * coverage);
            double ownerPays = Math.Max(0, Math.Round(baseIncidentCost - covered));

            if (covered > 0) _history.totalInsuranceSaved = Math.Round(_history.totalInsuranceSaved + covered);

            if (ownerPays > 0 && EconomyManager.Instance != null)
            {
                netCostCharged = EconomyManager.Instance.ChargeMaintenanceExpense(ownerPays);
            }

            if (ins == InsuranceTier.None && UnityEngine.Random.value < 0.22f)
            {
                FleetManager.Instance?.SetVehicleOutOfService(veh.unitId, true);
                incidentSummary = $"Arıza & Hasar! Sigortasız (-₺{netCostCharged:N0})";
            }
            else if (covered > 0)
            {
                incidentSummary = $"Sigorta ₺{covered:N0} karşıladı (Pay: ₺{netCostCharged:N0})";
            }
            else
            {
                incidentSummary = $"Paket Hasarı (-₺{netCostCharged:N0})";
            }

            return true;
        }

        public void RecordDeliveryOutcome(
            string vehicleUnitId,
            int driverId,
            string regionId,
            double rewardEarned,
            bool isLate,
            bool isDamaged,
            bool isUrgent,
            bool urgentOnTime)
        {
            EnsureInitialized();

            if (string.IsNullOrEmpty(regionId))
                regionId = UnlockManager.Instance != null ? UnlockManager.Instance.ActiveRegionId : "reg_kucuk_mahalle";

            OwnedVehicleUnit veh = FleetManager.Instance != null ? FleetManager.Instance.GetVehicleByUnitId(vehicleUnitId) : null;
            HiredDriverUnit drv = FleetManager.Instance != null && driverId >= 0 ? FleetManager.Instance.GetDriverById(driverId) : null;

            float deltaSat = 0f;
            if (!isLate && !isDamaged)
            {
                // Memnuniyet kolay yukselmez: yuksek seviyelerde artis daha da yavaslar
                float highSatDamping = CustomerSatisfaction >= 85f ? 0.45f : (CustomerSatisfaction >= 72f ? 0.70f : 1.0f);
                deltaSat += 0.12f * highSatDamping;
                if (drv != null && drv.specialization == (int)DriverSpecialization.CarefulHandler)
                    deltaSat += 0.08f * highSatDamping;
            }
            if (isLate) deltaSat -= 3.8f;
            if (isDamaged) deltaSat -= 4.5f;
            if (veh != null && veh.dirtiness > 75f) deltaSat -= 0.55f;
            if (isUrgent) deltaSat += urgentOnTime ? 0.50f : -5.0f;

            CustomerSatisfaction = Mathf.Clamp(CustomerSatisfaction + deltaSat, 10f, 100f);

            // Bolgesel itibar & hakimiyet guncelle
            RegionReputationRecord reg = GetOrCreateRegionRecord(regionId);
            reg.deliveriesCompleted++;
            if (isLate) reg.lateDeliveries++;
            reg.totalRevenue = Math.Round(reg.totalRevenue + Math.Max(0, rewardEarned));

            float deltaRep = (!isLate && !isDamaged) ? 0.85f : -2.5f;
            if (isUrgent && urgentOnTime) deltaRep += 1.4f;
            reg.reputationScore = Mathf.Clamp(reg.reputationScore + deltaRep, 5f, 100f);

            float shareGain = (!isLate && !isDamaged) ? (0.35f + (CustomerSatisfaction / 100f) * 0.25f) : -0.45f;
            reg.marketSharePercent = Mathf.Clamp(reg.marketSharePercent + shareGain, 1f, 88f);

            // Sirket gecmisi
            _history.totalDeliveries++;
            if (isLate) _history.lateDeliveries++;
            else _history.onTimeDeliveries++;
            if (isDamaged) _history.damagedDeliveries++;
            if (isUrgent && urgentOnTime) _history.urgentDeliveriesCompleted++;

            IncrementRegionCounter(regionId, rewardEarned);
            if (veh != null && FleetManager.Instance != null)
            {
                veh.deliveriesCompleted++;
                var tier = FleetManager.Instance.GetTierConfig(veh.tierIndex);
                string catLabel = tier != null ? tier.tierName : "Araç";
                IncrementVehicleCounter(catLabel);
            }

            if (drv != null && FleetManager.Instance != null)
            {
                FleetManager.Instance.AwardDriverDeliveryXp(drv.driverId, !isLate, isUrgent && urgentOnTime);
                if (drv.deliveriesCompleted > _history.bestDriverDeliveries)
                {
                    _history.bestDriverDeliveries = drv.deliveriesCompleted;
                    _history.bestDriverName = drv.driverName;
                }
            }

            OnDeliveryOutcomeRecorded?.Invoke(new DeliveryOutcomeEventArgs
            {
                VehicleUnitId = vehicleUnitId,
                DriverId = driverId,
                RegionId = regionId,
                RewardEarned = rewardEarned,
                IsLate = isLate,
                IsDamaged = isDamaged,
                IsUrgent = isUrgent,
                UrgentOnTime = urgentOnTime,
                CurrentSatisfaction = CustomerSatisfaction
            });

            OnSimulationChanged?.Invoke();
        }

        public void AdjustRegionMarketShare(string regionId, float deltaPercent)
        {
            var reg = GetOrCreateRegionRecord(regionId);
            reg.marketSharePercent = Mathf.Clamp(reg.marketSharePercent + deltaPercent, 1f, 90f);
            OnSimulationChanged?.Invoke();
        }

        public void AdjustCustomerSatisfaction(float delta)
        {
            CustomerSatisfaction = Mathf.Clamp(CustomerSatisfaction + delta, 10f, 100f);
            OnSimulationChanged?.Invoke();
        }

        public void AddRegionReputation(string regionId, float delta)
        {
            var reg = GetOrCreateRegionRecord(regionId);
            reg.reputationScore = Mathf.Clamp(reg.reputationScore + delta, 5f, 100f);
            OnSimulationChanged?.Invoke();
        }

        public void RecordFuelConsumptionStats(float litresUsed)
        {
            if (litresUsed > 0f)
                _history.totalFuelLitresUsed += litresUsed;
        }

        public void NotifyOfflineReportApplied(OfflineReportData report)
        {
            if (report == null) return;
            _history.totalDeliveries += Mathf.Max(0, report.completedDeliveries);
            _history.onTimeDeliveries += Mathf.Max(0, report.completedDeliveries);
            _history.totalFuelExpenses = Math.Round(_history.totalFuelExpenses + Math.Max(0, report.fuelExpense));
            _history.totalInsuranceExpenses = Math.Round(_history.totalInsuranceExpenses + Math.Max(0, report.insuranceExpense));
            RecordTrendSnapshot(report.netProfit);
            OnSimulationChanged?.Invoke();
        }

        private void RecordTrendSnapshot(double? explicitProfit = null)
        {
            _history.satisfactionHistory.Add(Mathf.Round(CustomerSatisfaction));
            if (_history.satisfactionHistory.Count > 12)
                _history.satisfactionHistory.RemoveAt(0);

            double net = explicitProfit.HasValue
                ? explicitProfit.Value
                : (EconomyManager.Instance != null ? EconomyManager.Instance.TotalEarned - EconomyManager.Instance.TotalSpent : 0);
            _history.profitHistory.Add(Math.Round(net));
            if (_history.profitHistory.Count > 7)
                _history.profitHistory.RemoveAt(0);
        }

        private void IncrementRegionCounter(string regionId, double revenue)
        {
            for (int i = 0; i < _history.regionCounters.Count; i++)
            {
                if (_history.regionCounters[i].regionId == regionId)
                {
                    _history.regionCounters[i].deliveries++;
                    _history.regionCounters[i].revenue += Math.Max(0, revenue);
                    return;
                }
            }
            _history.regionCounters.Add(new RegionStatCounter { regionId = regionId, deliveries = 1, revenue = Math.Max(0, revenue) });
        }

        private void IncrementVehicleCounter(string categoryName)
        {
            for (int i = 0; i < _history.vehicleCategoryCounters.Count; i++)
            {
                if (_history.vehicleCategoryCounters[i].categoryName == categoryName)
                {
                    _history.vehicleCategoryCounters[i].deliveries++;
                    return;
                }
            }
            _history.vehicleCategoryCounters.Add(new VehicleCategoryStatCounter { categoryName = categoryName, deliveries = 1 });
        }

        public string GetTopRegionName()
        {
            RegionStatCounter best = null;
            for (int i = 0; i < _history.regionCounters.Count; i++)
            {
                if (best == null || _history.regionCounters[i].deliveries > best.deliveries)
                    best = _history.regionCounters[i];
            }
            if (best == null) return "Küçük Mahalle";
            return GetOrCreateRegionRecord(best.regionId).regionNameTR;
        }

        public string GetTopVehicleCategoryName()
        {
            VehicleCategoryStatCounter best = null;
            for (int i = 0; i < _history.vehicleCategoryCounters.Count; i++)
            {
                if (best == null || _history.vehicleCategoryCounters[i].deliveries > best.deliveries)
                    best = _history.vehicleCategoryCounters[i];
            }
            return best != null ? best.categoryName : "Motosiklet";
        }

        public void ExportToSaveData(SimulationSaveData target)
        {
            if (target == null) return;
            EnsureInitialized();
            target.initialized = true;
            target.customerSatisfaction = CustomerSatisfaction;
            target.currentFuelPricePerLitre = CurrentFuelPricePerLitre;
            target.regionReputations = new List<RegionReputationRecord>(_regionReputations);
            target.history = _history ?? new CompanyHistoryStats();
            if (EconomyManager.Instance != null)
            {
                target.history.totalFuelExpenses = EconomyManager.Instance.TotalFuelExpenses;
                target.history.totalInsuranceExpenses = EconomyManager.Instance.TotalInsuranceExpenses;
                target.history.totalContractIncome = EconomyManager.Instance.TotalContractIncome;
                target.history.totalContractPenalties = EconomyManager.Instance.TotalContractPenalties;
            }
        }

        public void LoadFromSaveData(SimulationSaveData saved)
        {
            if (saved == null || !saved.initialized)
            {
                ResetSimulation();
                return;
            }

            _initialized = true;
            CustomerSatisfaction = Mathf.Clamp(saved.customerSatisfaction <= 0f ? 82f : saved.customerSatisfaction, 10f, 100f);
            CurrentFuelPricePerLitre = Mathf.Clamp(saved.currentFuelPricePerLitre <= 0f ? BASE_FUEL_PRICE : saved.currentFuelPricePerLitre, 24f, 82f);

            _regionReputations.Clear();
            if (saved.regionReputations != null && saved.regionReputations.Count > 0)
            {
                for (int i = 0; i < saved.regionReputations.Count; i++)
                {
                    if (saved.regionReputations[i] != null)
                        _regionReputations.Add(saved.regionReputations[i]);
                }
            }
            else
            {
                BuildDefaultRegionReputations();
            }

            _history = saved.history ?? new CompanyHistoryStats();
            if (_history.managedDaysCount < 1) _history.managedDaysCount = 1;
            if (_history.satisfactionHistory == null) _history.satisfactionHistory = new List<float>();
            if (_history.profitHistory == null) _history.profitHistory = new List<double>();
            OnSimulationChanged?.Invoke();
        }

        public void ResetSimulation()
        {
            _initialized = false;
            CustomerSatisfaction = 68f;
            _fuelPriceFactor = 1f;
            _history = new CompanyHistoryStats();
            EnsureInitialized();
            OnSimulationChanged?.Invoke();
        }
    }
}
