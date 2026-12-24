using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Save;
using CourierEmpire.UI;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Simulation
{
    public class RetentionAndEventsManager : MonoBehaviour
    {
        public static RetentionAndEventsManager Instance { get; private set; }

        private const float MARKET_EVENT_CYCLE_SECONDS = 115f;
        private const float SYNC_INTERVAL_SECONDS = 2.0f;

        private static readonly MarketEventType[] ValidMarketEvents =
        {
            MarketEventType.FuelPriceSpike,
            MarketEventType.HighOrderDemand,
            MarketEventType.MaintenanceDiscount,
            MarketEventType.ShoppingCampaign,
            MarketEventType.RegionalSurge,
            MarketEventType.CompetitorPromo
        };

        private readonly List<TimedGoalRecord> _goals = new List<TimedGoalRecord>(16);
        private readonly List<AchievementRecord> _achievements = new List<AchievementRecord>(8);
        private readonly List<string> _dailyDeliveredRegionIds = new List<string>(8);
        private readonly List<string> _weeklyDeliveredVehicleIds = new List<string>(16);
        private readonly List<string> _claimedGoalHistoryIds = new List<string>(64);
        private ActiveMarketEvent _activeMarketEvent = new ActiveMarketEvent();
        private SeasonalEventRecord _activeSeasonalEvent = new SeasonalEventRecord();

        private long _lastDailyUtcDay;
        private long _lastWeeklyUtcWeek;
        private float _weeklyBaselineMaxShare;
        private int _seasonalIndex;
        private float _syncTimer;
        private bool _subscribed;
        private bool _initialized;

        public IReadOnlyList<TimedGoalRecord> Goals => _goals;
        public IReadOnlyList<AchievementRecord> Achievements => _achievements;
        public ActiveMarketEvent ActiveMarketEvent => _activeMarketEvent;
        public SeasonalEventRecord ActiveSeasonalEvent => _activeSeasonalEvent;

        public event Action OnRetentionStateChanged;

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

        private void Start()
        {
            TrySubscribe();
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (Instance == this) Instance = null;
        }

        private void TrySubscribe()
        {
            if (_subscribed) return;
            if (CompanySimulationManager.Instance != null)
                CompanySimulationManager.Instance.OnDeliveryOutcomeRecorded += HandleDeliveryOutcome;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += HandleStateChangedForSync;
            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnLevelUp += HandleLevelUpForSync;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChangedForSync;
            if (World.BuildingConstructionManager.Instance != null)
                World.BuildingConstructionManager.Instance.OnBuildingConstructed += HandleBuildingConstructedForGoals;
            _subscribed = CompanySimulationManager.Instance != null;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            if (CompanySimulationManager.Instance != null)
                CompanySimulationManager.Instance.OnDeliveryOutcomeRecorded -= HandleDeliveryOutcome;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= HandleStateChangedForSync;
            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnLevelUp -= HandleLevelUpForSync;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChangedForSync;
            if (World.BuildingConstructionManager.Instance != null)
                World.BuildingConstructionManager.Instance.OnBuildingConstructed -= HandleBuildingConstructedForGoals;
            _subscribed = false;
        }

        private void HandleStateChangedForSync() => SyncCumulativeProgress();
        private void HandleLevelUpForSync(LevelUpEventArgs _) => SyncCumulativeProgress();
        private void HandleMoneyChangedForSync(double _) => SyncCumulativeProgress();
        private void HandleBuildingConstructedForGoals(World.WorldBuildingKind _)
        {
            if (EnsurePeriodGoalsComplete(GoalPeriod.Daily))
                OnRetentionStateChanged?.Invoke();
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            if (_achievements.Count == 0) BuildDefaultAchievements();
            RefreshDailyWeeklyCyclesIfNeeded();
            if (_activeSeasonalEvent == null || string.IsNullOrEmpty(_activeSeasonalEvent.eventId))
                StartSeasonalEvent(_seasonalIndex);
            _activeMarketEvent = new ActiveMarketEvent();

            PushEventMultipliersToSimulation();
            TrySubscribe();
        }

        private void Update()
        {
            if (!_subscribed) TrySubscribe();
            float dt = Time.deltaTime;

            if (_activeSeasonalEvent != null && _activeSeasonalEvent.remainingSeconds > 0f)
            {
                _activeSeasonalEvent.remainingSeconds -= dt;
                if (_activeSeasonalEvent.remainingSeconds <= 0f)
                {
                    _seasonalIndex = (_seasonalIndex + 1) % 4;
                    StartSeasonalEvent(_seasonalIndex);
                }
            }

            _syncTimer += dt;
            if (_syncTimer >= SYNC_INTERVAL_SECONDS)
            {
                _syncTimer = 0f;
                RefreshDailyWeeklyCyclesIfNeeded();
            }
        }

        private static long GetCurrentUtcDaySerial()
        {
            return DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay;
        }

        private static long GetCurrentUtcWeekSerial()
        {
            return DateTime.UtcNow.Ticks / (TimeSpan.TicksPerDay * 7);
        }

        public TimeSpan GetTimeUntilDailyReset()
        {
            long nextDayTicks = (_lastDailyUtcDay + 1) * TimeSpan.TicksPerDay;
            long rem = Math.Max(0L, nextDayTicks - DateTime.UtcNow.Ticks);
            return TimeSpan.FromTicks(rem);
        }

        public TimeSpan GetTimeUntilWeeklyReset()
        {
            long nextWeekTicks = (_lastWeeklyUtcWeek + 1) * TimeSpan.TicksPerDay * 7;
            long rem = Math.Max(0L, nextWeekTicks - DateTime.UtcNow.Ticks);
            return TimeSpan.FromTicks(rem);
        }

        private void RefreshDailyWeeklyCyclesIfNeeded()
        {
            long curDay = GetCurrentUtcDaySerial();
            long curWeek = GetCurrentUtcWeekSerial();
            bool changed = false;

            if (_lastDailyUtcDay != curDay || !_goals.Exists(g => g.period == (int)GoalPeriod.Daily))
            {
                _lastDailyUtcDay = curDay;
                _dailyDeliveredRegionIds.Clear();
                RebuildGoalsForPeriod(GoalPeriod.Daily);
                changed = true;
            }
            else if (EnsurePeriodGoalsComplete(GoalPeriod.Daily))
            {
                changed = true;
            }

            if (_lastWeeklyUtcWeek != curWeek || !_goals.Exists(g => g.period == (int)GoalPeriod.Weekly))
            {
                _lastWeeklyUtcWeek = curWeek;
                _weeklyDeliveredVehicleIds.Clear();
                _weeklyBaselineMaxShare = CompanySimulationManager.Instance != null
                    ? CompanySimulationManager.Instance.GetHighestPlayerMarketShare()
                    : 10f;
                RebuildGoalsForPeriod(GoalPeriod.Weekly);
                changed = true;
            }
            else if (EnsurePeriodGoalsComplete(GoalPeriod.Weekly))
            {
                changed = true;
            }

            if (changed) OnRetentionStateChanged?.Invoke();
        }

        private void AddGoalIfMissing(TimedGoalRecord candidate)
        {
            if (candidate == null) return;
            for (int i = 0; i < _goals.Count; i++)
            {
                if (_goals[i].goalId == candidate.goalId) return;
            }
            if (_claimedGoalHistoryIds.Contains(candidate.goalId))
            {
                candidate.isClaimed = true;
                candidate.currentValue = candidate.targetValue;
            }
            _goals.Add(candidate);
        }

        private bool EnsurePeriodGoalsComplete(GoalPeriod period)
        {
            int before = _goals.Count;
            PopulateGoalsForPeriod(period);
            return _goals.Count != before;
        }

        private void RebuildGoalsForPeriod(GoalPeriod period)
        {
            _goals.RemoveAll(g => g.period == (int)period);
            PopulateGoalsForPeriod(period);
        }

        private static double GetEstimatedAvgTripIncome(int lvl)
        {
            float vehMult = FleetManager.Instance != null ? FleetManager.Instance.CurrentVehicleRewardMultiplier : 1f;
            double baseReward = 220.0 * Math.Pow(1.16, Math.Max(0, lvl - 1)) * Math.Max(1f, vehMult);
            return Math.Max(150.0, baseReward);
        }

        private static int GetXpToNextLevel(int lvl)
        {
            if (PlayerLevelSystem.Instance != null && PlayerLevelSystem.Instance.XpToNextLevel > 0)
                return PlayerLevelSystem.Instance.XpToNextLevel;
            return Math.Max(100, (int)Math.Round(180.0 * Math.Pow(1.28, Math.Max(0, lvl - 1))));
        }

        private static double CalcDynamicCash(double avgTripIncome, double multiplier)
        {
            double raw = avgTripIncome * multiplier;
            double rounded = Math.Round(raw / 50.0) * 50.0;
            return Math.Max(50.0, rounded);
        }

        private static int CalcDynamicXp(int xpToNext, float ratio)
        {
            double raw = xpToNext * ratio;
            int rounded = (int)(Math.Round(raw / 10.0) * 10.0);
            return Math.Max(15, rounded);
        }

        private void PopulateGoalsForPeriod(GoalPeriod period)
        {
            int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            double avgTrip = GetEstimatedAvgTripIncome(lvl);
            int xpNext = GetXpToNextLevel(lvl);

            if (period == GoalPeriod.Daily)
            {
                // 1. Galeri & Depo Seviye 1 Gorevleri: Para %30-%50, XP %5-%8
                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"daily_del10_{_lastDailyUtcDay}",
                    titleTR = "Hızlı Başlangıç",
                    descriptionTR = "Bugün 10 teslimat tamamla.",
                    period = (int)GoalPeriod.Daily,
                    goalType = (int)GoalType.Deliveries,
                    targetValue = 10,
                    cashReward = CalcDynamicCash(avgTrip, 0.35),
                    xpReward = CalcDynamicXp(xpNext, 0.06f),
                    gemReward = 3
                });

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"daily_del_{_lastDailyUtcDay}",
                    titleTR = "Günlük Teslimat",
                    descriptionTR = "Bugün 20 teslimat tamamla.",
                    period = (int)GoalPeriod.Daily,
                    goalType = (int)GoalType.Deliveries,
                    targetValue = 20,
                    cashReward = CalcDynamicCash(avgTrip, 0.45),
                    xpReward = CalcDynamicXp(xpNext, 0.07f),
                    gemReward = 5
                });

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"daily_del35_{_lastDailyUtcDay}",
                    titleTR = "Yoğun Mesai",
                    descriptionTR = "Bugün toplam 35 teslimat tamamla.",
                    period = (int)GoalPeriod.Daily,
                    goalType = (int)GoalType.Deliveries,
                    targetValue = 35,
                    cashReward = CalcDynamicCash(avgTrip, 0.50),
                    xpReward = CalcDynamicXp(xpNext, 0.08f),
                    gemReward = 6
                });

                double revTarget = Math.Round((avgTrip * 6.0) / 50.0) * 50.0;
                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"daily_rev_{_lastDailyUtcDay}",
                    titleTR = "Günlük Ciro Hedefi",
                    descriptionTR = $"Bugün ₺{revTarget:N0} ciro elde et.",
                    period = (int)GoalPeriod.Daily,
                    goalType = (int)GoalType.Revenue,
                    targetValue = revTarget,
                    cashReward = CalcDynamicCash(avgTrip, 0.40),
                    xpReward = CalcDynamicXp(xpNext, 0.07f),
                    gemReward = 5
                });

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"daily_reg3_{_lastDailyUtcDay}",
                    titleTR = "Bölge Keşfi",
                    descriptionTR = "3 farklı bölgede teslimat yap.",
                    period = (int)GoalPeriod.Daily,
                    goalType = (int)GoalType.DistinctRegionsDelivered,
                    targetValue = 3,
                    cashReward = CalcDynamicCash(avgTrip, 0.45),
                    xpReward = CalcDynamicXp(xpNext, 0.08f),
                    gemReward = 6
                });

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"daily_ok5_{_lastDailyUtcDay}",
                    titleTR = "Kusursuz Teslimat",
                    descriptionTR = "5 müşteriye zamanında ve hasarsız teslimat gerçekleştir.",
                    period = (int)GoalPeriod.Daily,
                    goalType = (int)GoalType.HighSatisfactionDeliveries,
                    targetValue = 5,
                    cashReward = CalcDynamicCash(avgTrip, 0.38),
                    xpReward = CalcDynamicXp(xpNext, 0.06f),
                    gemReward = 4
                });

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"daily_urg2_{_lastDailyUtcDay}",
                    titleTR = "Ekspres Müdahale",
                    descriptionTR = "2 acil teslimatı süre dolmadan tamamla.",
                    period = (int)GoalPeriod.Daily,
                    goalType = (int)GoalType.UrgentDeliveries,
                    targetValue = 2,
                    cashReward = CalcDynamicCash(avgTrip, 0.50),
                    xpReward = CalcDynamicXp(xpNext, 0.08f),
                    gemReward = 6
                });

                // 2. Benzin Istasyonu (Lv.3, isBuilt == true): Para %50-%70, XP %8-%12
                bool isFuelBuilt = World.BuildingConstructionManager.Instance != null
                    && World.BuildingConstructionManager.Instance.IsConstructed(World.WorldBuildingKind.FuelStation);
                if (isFuelBuilt)
                {
                    AddGoalIfMissing(new TimedGoalRecord
                    {
                        goalId = $"daily_fuel1_{_lastDailyUtcDay}",
                        titleTR = "Depo Dolumu",
                        descriptionTR = "Bir araç için yakıt doldur.",
                        period = (int)GoalPeriod.Daily,
                        goalType = (int)GoalType.VehicleRefuels,
                        targetValue = 1,
                        cashReward = CalcDynamicCash(avgTrip, 0.60),
                        xpReward = CalcDynamicXp(xpNext, 0.10f),
                        gemReward = 3
                    });
                }

                // 3. Oto Yikama (Lv.5, isBuilt == true): Para %70-%90, XP %10-%14
                bool isWashBuilt = World.BuildingConstructionManager.Instance != null
                    && World.BuildingConstructionManager.Instance.IsConstructed(World.WorldBuildingKind.CarWash);
                if (isWashBuilt)
                {
                    AddGoalIfMissing(new TimedGoalRecord
                    {
                        goalId = $"daily_wash_clean_{_lastDailyUtcDay}",
                        titleTR = "Parlak Filo",
                        descriptionTR = "Yüksek memnuniyetle 3 teslimat tamamla.",
                        period = (int)GoalPeriod.Daily,
                        goalType = (int)GoalType.HighSatisfactionDeliveries,
                        targetValue = 3,
                        cashReward = CalcDynamicCash(avgTrip, 0.80),
                        xpReward = CalcDynamicXp(xpNext, 0.12f),
                        gemReward = 4
                    });
                }

                // 4. Atolye (Lv.8, isBuilt == true): Para 1.0x-1.4x, XP %12-%16
                bool isWorkshopBuilt = World.BuildingConstructionManager.Instance != null
                    && World.BuildingConstructionManager.Instance.IsConstructed(World.WorldBuildingKind.Workshop);
                if (isWorkshopBuilt)
                {
                    AddGoalIfMissing(new TimedGoalRecord
                    {
                        goalId = $"daily_ws_upg_{_lastDailyUtcDay}",
                        titleTR = "Atölye Bakım & Yükseltme",
                        descriptionTR = "Bir araç veya filo yükseltmesi gerçekleştir.",
                        period = (int)GoalPeriod.Daily,
                        goalType = (int)GoalType.VehicleUpgrades,
                        targetValue = 1,
                        cashReward = CalcDynamicCash(avgTrip, 1.20),
                        xpReward = CalcDynamicXp(xpNext, 0.14f),
                        gemReward = 5
                    });
                }

                // 5. Sehir Merkezi / City HQ (Lv.12, isBuilt == true): Para 1.5x-2.5x, XP %15-%20
                bool isHqBuilt = World.BuildingConstructionManager.Instance != null
                    && World.BuildingConstructionManager.Instance.IsConstructed(World.WorldBuildingKind.CityHQ);
                if (isHqBuilt)
                {
                    AddGoalIfMissing(new TimedGoalRecord
                    {
                        goalId = $"daily_hq_rev_{_lastDailyUtcDay}",
                        titleTR = "Merkez Gelir Hedefi",
                        descriptionTR = "Şehir Merkezi yönetimiyle günlük ciro hedefini yakala.",
                        period = (int)GoalPeriod.Daily,
                        goalType = (int)GoalType.Revenue,
                        targetValue = Math.Round((avgTrip * 12.0) / 50.0) * 50.0,
                        cashReward = CalcDynamicCash(avgTrip, 2.00),
                        xpReward = CalcDynamicXp(xpNext, 0.18f),
                        gemReward = 6
                    });
                }

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"daily_upg1_{_lastDailyUtcDay}",
                    titleTR = "Filo Güçlendirme",
                    descriptionTR = "Bir araç veya filo yükseltmesi gerçekleştir.",
                    period = (int)GoalPeriod.Daily,
                    goalType = (int)GoalType.VehicleUpgrades,
                    targetValue = 1,
                    cashReward = Math.Round((450 + lvl * 60) / 25.0) * 25.0,
                    xpReward = 135,
                    gemReward = 5
                });
            }
            else
            {
                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"weekly_del100_{_lastWeeklyUtcWeek}",
                    titleTR = "Haftalık Teslimat Maratonu",
                    descriptionTR = "Bu hafta toplam 100 teslimat tamamla.",
                    period = (int)GoalPeriod.Weekly,
                    goalType = (int)GoalType.Deliveries,
                    targetValue = 100,
                    cashReward = Math.Round((1400 + lvl * 140) / 50.0) * 50.0,
                    xpReward = 320,
                    gemReward = 14
                });

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"weekly_del250_{_lastWeeklyUtcWeek}",
                    titleTR = "Süper Lojistik Haftası",
                    descriptionTR = "Bu hafta toplam 250 teslimat tamamla.",
                    period = (int)GoalPeriod.Weekly,
                    goalType = (int)GoalType.Deliveries,
                    targetValue = 250,
                    cashReward = Math.Round((2800 + lvl * 220) / 50.0) * 50.0,
                    xpReward = 520,
                    gemReward = 22
                });

                double weeklyRevTarget = Math.Round((25000 + lvl * 2500) / 500.0) * 500.0;
                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"weekly_rev500k_{_lastWeeklyUtcWeek}",
                    titleTR = "Büyük Ciro Hedefi",
                    descriptionTR = $"Bu hafta toplam ₺{weeklyRevTarget:N0} para kazan.",
                    period = (int)GoalPeriod.Weekly,
                    goalType = (int)GoalType.Revenue,
                    targetValue = weeklyRevTarget,
                    cashReward = Math.Round((3200 + lvl * 260) / 50.0) * 50.0,
                    xpReward = 550,
                    gemReward = 24
                });

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"weekly_sat_{_lastWeeklyUtcWeek}",
                    titleTR = "Kaliteli Hizmet",
                    descriptionTR = "50 başarılı (zamanında ve hasarsız) teslimat gerçekleştir.",
                    period = (int)GoalPeriod.Weekly,
                    goalType = (int)GoalType.HighSatisfactionDeliveries,
                    targetValue = 50,
                    cashReward = Math.Round((1250 + lvl * 130) / 50.0) * 50.0,
                    xpReward = 260,
                    gemReward = 12
                });

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"weekly_cnt3_{_lastWeeklyUtcWeek}",
                    titleTR = "Sözleşme Uzmanı",
                    descriptionTR = "Bu hafta 3 teslimat sözleşmesini başarıyla tamamla.",
                    period = (int)GoalPeriod.Weekly,
                    goalType = (int)GoalType.ContractsCompleted,
                    targetValue = 3,
                    cashReward = Math.Round((1650 + lvl * 160) / 50.0) * 50.0,
                    xpReward = 310,
                    gemReward = 14
                });

                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"weekly_veh10_{_lastWeeklyUtcWeek}",
                    titleTR = "Aktif Filo Operasyonu",
                    descriptionTR = "10 farklı aracın teslimat görevini tamamlamasını sağla.",
                    period = (int)GoalPeriod.Weekly,
                    goalType = (int)GoalType.DistinctVehicleDeliveries,
                    targetValue = 10,
                    cashReward = Math.Round((2100 + lvl * 180) / 50.0) * 50.0,
                    xpReward = 380,
                    gemReward = 16
                });

                int shareTarget = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(15f, _weeklyBaselineMaxShare + 5f)), 15, 100);
                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"weekly_share_{_lastWeeklyUtcWeek}",
                    titleTR = "Pazar Hakimiyeti",
                    descriptionTR = $"Bir bölgede pazar hakimiyetini %{shareTarget} seviyesine çıkar.",
                    period = (int)GoalPeriod.Weekly,
                    goalType = (int)GoalType.RegionMarketShare,
                    targetValue = shareTarget,
                    cashReward = Math.Round((1350 + lvl * 130) / 50.0) * 50.0,
                    xpReward = 280,
                    gemReward = 12
                });

                float curRep = CompanySimulationManager.Instance != null ? CompanySimulationManager.Instance.GetCompanyOverallReputation() : 58f;
                int repTarget = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(65f, curRep + 5f)), 65, 95);
                AddGoalIfMissing(new TimedGoalRecord
                {
                    goalId = $"weekly_rep_{_lastWeeklyUtcWeek}",
                    titleTR = "Kurumsal İtibar",
                    descriptionTR = $"Şirket itibarını %{repTarget} seviyesine yükselt.",
                    period = (int)GoalPeriod.Weekly,
                    goalType = (int)GoalType.CompanyReputationLevel,
                    targetValue = repTarget,
                    cashReward = Math.Round((1500 + lvl * 140) / 50.0) * 50.0,
                    xpReward = 300,
                    gemReward = 14
                });
            }
        }

        private void BuildDefaultAchievements()
        {
            _achievements.Clear();
            _achievements.Add(new AchievementRecord { achievementId = "ach_del_100", titleTR = "İlk 100 Teslimat", descriptionTR = "Toplam 100 paketi müşterilere ulaştır.", targetValue = 100, cashReward = 1500, gemReward = 8, xpReward = 160 });
            _achievements.Add(new AchievementRecord { achievementId = "ach_del_1000", titleTR = "İlk 1.000 Teslimat", descriptionTR = "Toplam 1.000 başarılı teslimata ulaş.", targetValue = 1000, cashReward = 12000, gemReward = 35, xpReward = 650 });
            _achievements.Add(new AchievementRecord { achievementId = "ach_corp_1", titleTR = "İlk Kurumsal Sözleşme", descriptionTR = "Büyük bir kurumsal müşteri sözleşmesini tamamla.", targetValue = 1, cashReward = 3500, gemReward = 15, xpReward = 250 });
            _achievements.Add(new AchievementRecord { achievementId = "ach_fleet_10", titleTR = "10 Araçlık Filo", descriptionTR = "Garajında 10 araca ulaş.", targetValue = 10, cashReward = 6000, gemReward = 20, xpReward = 360 });
            _achievements.Add(new AchievementRecord { achievementId = "ach_leader", titleTR = "Bölge Pazar Lideri", descriptionTR = "Bir bölgede %50 pazar payını aş.", targetValue = 50, cashReward = 9000, gemReward = 30, xpReward = 500 });
            _achievements.Add(new AchievementRecord { achievementId = "ach_days_100", titleTR = "100 Günlük Yönetim", descriptionTR = "Şirketini 100 oyun günü boyunca yönet.", targetValue = 100, cashReward = 15000, gemReward = 45, xpReward = 700 });
            _achievements.Add(new AchievementRecord { achievementId = "ach_sat_90", titleTR = "Müşteri Dostu", descriptionTR = "Müşteri memnuniyetini %90 üzerine çıkar.", targetValue = 90, cashReward = 2500, gemReward = 12, xpReward = 200 });
            _achievements.Add(new AchievementRecord { achievementId = "ach_air_1", titleTR = "Gökyüzü Lojistiği", descriptionTR = "Filona bir Hava Kargo uçağı ekle.", targetValue = 1, cashReward = 25000, gemReward = 60, xpReward = 900 });
        }

        private void HandleDeliveryOutcome(DeliveryOutcomeEventArgs args)
        {
            if (!string.IsNullOrEmpty(args.RegionId) && !_dailyDeliveredRegionIds.Contains(args.RegionId))
            {
                _dailyDeliveredRegionIds.Add(args.RegionId);
            }
            if (!string.IsNullOrEmpty(args.VehicleUnitId) && !_weeklyDeliveredVehicleIds.Contains(args.VehicleUnitId))
            {
                _weeklyDeliveredVehicleIds.Add(args.VehicleUnitId);
            }

            for (int i = 0; i < _goals.Count; i++)
            {
                var g = _goals[i];
                if (g.isClaimed) continue;

                switch ((GoalType)g.goalType)
                {
                    case GoalType.Deliveries:
                        g.currentValue++;
                        break;
                    case GoalType.UrgentDeliveries:
                        if (args.IsUrgent && args.UrgentOnTime) g.currentValue++;
                        break;
                    case GoalType.Revenue:
                        g.currentValue += Math.Max(0, args.RewardEarned);
                        break;
                    case GoalType.HighSatisfactionDeliveries:
                        if (!args.IsLate && !args.IsDamaged) g.currentValue++;
                        break;
                    case GoalType.DistinctRegionsDelivered:
                        g.currentValue = _dailyDeliveredRegionIds.Count;
                        break;
                    case GoalType.DistinctVehicleDeliveries:
                        g.currentValue = _weeklyDeliveredVehicleIds.Count;
                        break;
                }
            }

            if (_activeSeasonalEvent != null && !_activeSeasonalEvent.isRewardClaimed)
            {
                _activeSeasonalEvent.completedDeliveries++;
            }

            SyncCumulativeProgress();
        }

        public void NotifyVehicleRefueled()
        {
            bool updated = false;
            for (int i = 0; i < _goals.Count; i++)
            {
                var g = _goals[i];
                if (g.isClaimed) continue;
                if (g.goalType == (int)GoalType.VehicleRefuels)
                {
                    g.currentValue++;
                    updated = true;
                }
            }
            if (updated) OnRetentionStateChanged?.Invoke();
        }

        public void NotifyVehicleUpgraded()
        {
            bool updated = false;
            for (int i = 0; i < _goals.Count; i++)
            {
                var g = _goals[i];
                if (g.isClaimed) continue;
                if (g.goalType == (int)GoalType.VehicleUpgrades)
                {
                    g.currentValue++;
                    updated = true;
                }
            }
            if (updated) OnRetentionStateChanged?.Invoke();
        }

        public void SyncCumulativeProgress()
        {
            var sim = CompanySimulationManager.Instance;
            var comm = CommercialSystemsManager.Instance;
            var fleet = FleetManager.Instance;
            if (sim == null) return;

            float maxShare = sim.GetHighestPlayerMarketShare();
            int contractsDone = comm != null ? comm.CompletedContractsCount : 0;
            int corpDone = comm != null ? comm.CompletedCorporateContractsCount : 0;
            int fleetCount = fleet != null ? fleet.TotalOwnedVehicles : 1;
            int airCount = 0;
            if (fleet != null && fleet.OwnedVehicles != null)
            {
                for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
                {
                    if (fleet.OwnedVehicles[i].tierIndex == 6) airCount++;
                }
            }

            float repScore = sim.GetCompanyOverallReputation();
            for (int i = 0; i < _goals.Count; i++)
            {
                var g = _goals[i];
                if (g.isClaimed) continue;
                if (g.goalType == (int)GoalType.RegionMarketShare) g.currentValue = Math.Max(g.currentValue, maxShare);
                else if (g.goalType == (int)GoalType.ContractsCompleted) g.currentValue = Math.Max(g.currentValue, contractsDone);
                else if (g.goalType == (int)GoalType.DistinctRegionsDelivered) g.currentValue = Math.Max(g.currentValue, _dailyDeliveredRegionIds.Count);
                else if (g.goalType == (int)GoalType.DistinctVehicleDeliveries) g.currentValue = Math.Max(g.currentValue, _weeklyDeliveredVehicleIds.Count);
                else if (g.goalType == (int)GoalType.CompanyReputationLevel) g.currentValue = Math.Max(g.currentValue, repScore);
            }

            for (int i = 0; i < _achievements.Count; i++)
            {
                var a = _achievements[i];
                switch (a.achievementId)
                {
                    case "ach_del_100":
                    case "ach_del_1000":
                        a.currentValue = sim.History.totalDeliveries;
                        break;
                    case "ach_corp_1":
                        a.currentValue = corpDone;
                        break;
                    case "ach_fleet_10":
                        a.currentValue = fleetCount;
                        break;
                    case "ach_leader":
                        a.currentValue = maxShare;
                        break;
                    case "ach_days_100":
                        a.currentValue = sim.History.managedDaysCount;
                        break;
                    case "ach_sat_90":
                        a.currentValue = Mathf.Round(sim.CustomerSatisfaction);
                        break;
                    case "ach_air_1":
                        a.currentValue = airCount;
                        break;
                }
                if (a.currentValue >= a.targetValue) a.isUnlocked = true;
            }

            OnRetentionStateChanged?.Invoke();
        }

        public bool TryClaimGoal(string goalId, out ClaimedRewardInfo rewardInfo)
        {
            rewardInfo = default;
            if (string.IsNullOrEmpty(goalId) || _claimedGoalHistoryIds.Contains(goalId)) return false;

            TimedGoalRecord g = _goals.Find(x => x.goalId == goalId);
            if (g == null || g.isClaimed || g.currentValue < g.targetValue) return false;

            g.isClaimed = true;
            _claimedGoalHistoryIds.Add(goalId);
            if (_claimedGoalHistoryIds.Count > 250)
                _claimedGoalHistoryIds.RemoveAt(0);

            if (EconomyManager.Instance != null)
            {
                if (g.cashReward > 0) EconomyManager.Instance.AddMoney(g.cashReward);
                if (g.gemReward > 0) EconomyManager.Instance.AddGems(g.gemReward);
            }
            if (g.xpReward > 0) PlayerLevelSystem.Instance?.AddXp(g.xpReward, "goal_reward");
            AudioManager.Instance?.PlayUpgrade();
            SaveManager.Instance?.SaveGame();

            rewardInfo = new ClaimedRewardInfo
            {
                Kind = RandomRewardKind.ComboCashAndGems,
                SourceTitle = g.period == (int)GoalPeriod.Daily ? "GÜNLÜK GÖREV TAMAM!" : "HAFTALIK GÖREV TAMAM!",
                HeadlineLabel = $"+₺{g.cashReward:N0}",
                DetailLabel = $"{g.titleTR} • +{g.gemReward} Elmas & +{g.xpReward} XP",
                CashAmount = g.cashReward,
                GemAmount = g.gemReward,
                XpAmount = g.xpReward,
                PrimaryNumericTarget = g.cashReward,
                PrimaryPrefix = "+₺",
                PrimarySuffix = ""
            };

            OnRetentionStateChanged?.Invoke();
            return true;
        }

        public int GetClaimableGoalsCount(GoalPeriod? periodFilter = null)
        {
            int count = 0;
            for (int i = 0; i < _goals.Count; i++)
            {
                var g = _goals[i];
                if (periodFilter.HasValue && g.period != (int)periodFilter.Value) continue;
                if (!g.isClaimed && !_claimedGoalHistoryIds.Contains(g.goalId) && g.currentValue >= g.targetValue)
                    count++;
            }
            return count;
        }

        public bool TryClaimAchievement(string achievementId, out ClaimedRewardInfo rewardInfo)
        {
            rewardInfo = default;
            AchievementRecord a = _achievements.Find(x => x.achievementId == achievementId);
            if (a == null || !a.isUnlocked || a.isClaimed) return false;

            a.isClaimed = true;
            if (EconomyManager.Instance != null)
            {
                if (a.cashReward > 0) EconomyManager.Instance.AddMoney(a.cashReward);
                if (a.gemReward > 0) EconomyManager.Instance.AddGems(a.gemReward);
            }
            if (a.xpReward > 0) PlayerLevelSystem.Instance?.AddXp(a.xpReward, "achievement_reward");
            AudioManager.Instance?.PlayUpgrade();

            rewardInfo = new ClaimedRewardInfo
            {
                Kind = RandomRewardKind.ComboCashAndGems,
                SourceTitle = "BAŞARIM KAZANILDI!",
                HeadlineLabel = $"+₺{a.cashReward:N0}",
                DetailLabel = $"{a.titleTR} • +{a.gemReward} Elmas & +{a.xpReward} XP",
                CashAmount = a.cashReward,
                GemAmount = a.gemReward,
                XpAmount = a.xpReward,
                PrimaryNumericTarget = a.cashReward,
                PrimaryPrefix = "+₺",
                PrimarySuffix = ""
            };

            OnRetentionStateChanged?.Invoke();
            return true;
        }

        public bool TryClaimSeasonalReward(out ClaimedRewardInfo rewardInfo)
        {
            rewardInfo = default;
            var s = _activeSeasonalEvent;
            if (s == null || s.isRewardClaimed || s.completedDeliveries < s.targetDeliveries) return false;

            s.isRewardClaimed = true;
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddMoney(s.rewardCash);
                EconomyManager.Instance.AddGems(s.rewardGems);
            }
            PlayerLevelSystem.Instance?.AddXp(220, "seasonal_event");
            AudioManager.Instance?.PlayUpgrade();

            rewardInfo = new ClaimedRewardInfo
            {
                Kind = RandomRewardKind.ComboCashAndGems,
                SourceTitle = "SEZON ETKİNLİĞİ ÖDÜLÜ!",
                HeadlineLabel = $"+₺{s.rewardCash:N0}",
                DetailLabel = $"{s.titleTR} • +{s.rewardGems} Elmas & +220 XP",
                CashAmount = s.rewardCash,
                GemAmount = s.rewardGems,
                XpAmount = 220,
                PrimaryNumericTarget = s.rewardCash,
                PrimaryPrefix = "+₺",
                PrimarySuffix = ""
            };

            OnRetentionStateChanged?.Invoke();
            return true;
        }

        public int GetReadyToClaimCount()
        {
            int count = 0;
            for (int i = 0; i < _goals.Count; i++)
            {
                if (!_goals[i].isClaimed && _goals[i].currentValue >= _goals[i].targetValue) count++;
            }
            for (int i = 0; i < _achievements.Count; i++)
            {
                if (_achievements[i].isUnlocked && !_achievements[i].isClaimed) count++;
            }
            if (_activeSeasonalEvent != null && !_activeSeasonalEvent.isRewardClaimed &&
                _activeSeasonalEvent.completedDeliveries >= _activeSeasonalEvent.targetDeliveries)
            {
                count++;
            }
            return count;
        }

        public int GetUnlockedAchievementCount()
        {
            int count = 0;
            for (int i = 0; i < _achievements.Count; i++)
            {
                if (_achievements[i].isUnlocked) count++;
            }
            return count;
        }

        private void TriggerNextMarketEvent(bool silent)
        {
            MarketEventType chosenType = ValidMarketEvents[UnityEngine.Random.Range(0, ValidMarketEvents.Length)];
            int pick = (int)chosenType;
            var ev = new ActiveMarketEvent
            {
                eventType = pick,
                remainingSeconds = MARKET_EVENT_CYCLE_SECONDS,
                fuelPriceMultiplier = 1f,
                orderRewardMultiplier = 1f,
                maintenanceCostMultiplier = 1f,
                competitorAggressionMultiplier = 1f
            };

            switch (chosenType)
            {
                case MarketEventType.FuelPriceSpike:
                    ev.titleTR = "Akaryakıt Zammı";
                    ev.descriptionTR = "Yakıt fiyatları geçici olarak %35 arttı.";
                    ev.fuelPriceMultiplier = 1.35f;
                    break;
                case MarketEventType.HighOrderDemand:
                    ev.titleTR = "Yoğun Sipariş Dönemi";
                    ev.descriptionTR = "Şehirde talep patlaması! Teslimat gelirleri +%25.";
                    ev.orderRewardMultiplier = 1.25f;
                    break;
                case MarketEventType.MaintenanceDiscount:
                    ev.titleTR = "Araç Bakım İndirimi";
                    ev.descriptionTR = "Servis kampanyası! Araç bakım giderleri %35 düştü.";
                    ev.maintenanceCostMultiplier = 0.65f;
                    break;
                case MarketEventType.ShoppingCampaign:
                    ev.titleTR = "Özel Alışveriş Kampanyası";
                    ev.descriptionTR = "E-ticaret indirimi sayesinde teslimat kazançları +%30.";
                    ev.orderRewardMultiplier = 1.30f;
                    break;
                case MarketEventType.RegionalSurge:
                    ev.targetRegionId = UnlockManager.Instance != null ? UnlockManager.Instance.ActiveRegionId : "reg_kucuk_mahalle";
                    string regName = CompanySimulationManager.Instance != null
                        ? CompanySimulationManager.Instance.GetOrCreateRegionRecord(ev.targetRegionId).regionNameTR
                        : "Merkez";
                    ev.titleTR = $"Bölgesel Yoğunluk: {regName}";
                    ev.descriptionTR = $"{regName} bölgesinde sipariş geliri +%35 yükseldi.";
                    break;
                case MarketEventType.CompetitorPromo:
                    ev.titleTR = "Rakip Şirket Kampanyası";
                    ev.descriptionTR = "Rakipler agresif indirim başlattı! Rekabet kızıştı.";
                    ev.competitorAggressionMultiplier = 1.45f;
                    break;
            }

            _activeMarketEvent = ev;
            PushEventMultipliersToSimulation();
            OnRetentionStateChanged?.Invoke();

            if (!silent)
            {
                UIManager.Instance?.ShowToast($"Piyasa Olayı: {ev.titleTR} — {ev.descriptionTR}", isWarning: chosenType == MarketEventType.FuelPriceSpike || chosenType == MarketEventType.CompetitorPromo);
            }
        }

        private void StartSeasonalEvent(int index)
        {
            string[] titles = { "Bayram Ekspres Haftası", "Yılbaşı Kargo Şöleni", "Büyük İndirim Günleri", "Şehir Alışveriş Festivali" };
            string[] descs =
            {
                "Bayram hediye teslimatları yoğunlaştı! +20% Sipariş & XP.",
                "Yılbaşı kargolarında büyük artış! Sınırlı süreli bonus.",
                "E-ticaret indirim fırtınası! Teslimatları tamamla, ödülü kap.",
                "Şehir festivali boyunca ekstra ciro ve özel sözleşme fırsatları!"
            };
            int i = Mathf.Abs(index) % titles.Length;

            _activeSeasonalEvent = new SeasonalEventRecord
            {
                eventId = $"season_{i}",
                titleTR = titles[i],
                descriptionTR = descs[i],
                remainingSeconds = 360f,
                orderDemandMultiplier = 1.20f,
                bonusXpMultiplier = 1.20f,
                targetDeliveries = 25 + i * 5,
                completedDeliveries = 0,
                rewardCash = 3200 + i * 900,
                rewardGems = 12 + i * 4,
                isRewardClaimed = false
            };

            PushEventMultipliersToSimulation();
            OnRetentionStateChanged?.Invoke();
        }

        private void PushEventMultipliersToSimulation()
        {
            var sim = CompanySimulationManager.Instance;
            if (sim == null) return;

            // Piyasa olaylari kaldirildi; yalnizca hafif sezonluk etkinlik bonusu korunur
            sim.ActiveFuelPriceMultiplier = 1f;
            float seasonOrd = _activeSeasonalEvent != null ? Mathf.Min(1.08f, _activeSeasonalEvent.orderDemandMultiplier) : 1f;
            sim.ActiveOrderRewardMultiplier = seasonOrd;
            sim.ActiveMaintenanceCostMultiplier = 1f;
            sim.ActiveSalaryCostMultiplier = 1f;
            sim.ActiveCompetitorAggressionMultiplier = 1f;
            sim.ActiveBonusXpMultiplier = _activeSeasonalEvent != null ? _activeSeasonalEvent.bonusXpMultiplier : 1f;
            sim.ActiveSurgeRegionId = "";
            sim.RecalculateFuelPrice();
        }

        public void ExportToSaveData(SimulationSaveData target)
        {
            if (target == null) return;
            target.lastDailyGoalsUtcDay = _lastDailyUtcDay;
            target.lastWeeklyGoalsUtcWeek = _lastWeeklyUtcWeek;
            target.weeklyBaselineMaxShare = _weeklyBaselineMaxShare;
            target.seasonalIndex = _seasonalIndex;
            target.goals = new List<TimedGoalRecord>(_goals);
            target.dailyDeliveredRegionIds = new List<string>(_dailyDeliveredRegionIds);
            target.weeklyDeliveredVehicleIds = new List<string>(_weeklyDeliveredVehicleIds);
            target.claimedGoalHistoryIds = new List<string>(_claimedGoalHistoryIds);
            target.achievements = new List<AchievementRecord>(_achievements);
            target.activeMarketEvent = _activeMarketEvent ?? new ActiveMarketEvent();
            target.activeSeasonalEvent = _activeSeasonalEvent ?? new SeasonalEventRecord();
        }

        public void LoadFromSaveData(SimulationSaveData saved)
        {
            if (saved == null || !saved.initialized)
            {
                ResetRetention();
                return;
            }

            _initialized = true;
            _lastDailyUtcDay = saved.lastDailyGoalsUtcDay;
            _lastWeeklyUtcWeek = saved.lastWeeklyGoalsUtcWeek;
            _weeklyBaselineMaxShare = saved.weeklyBaselineMaxShare;
            _seasonalIndex = saved.seasonalIndex;

            _dailyDeliveredRegionIds.Clear();
            if (saved.dailyDeliveredRegionIds != null) _dailyDeliveredRegionIds.AddRange(saved.dailyDeliveredRegionIds);

            _weeklyDeliveredVehicleIds.Clear();
            if (saved.weeklyDeliveredVehicleIds != null) _weeklyDeliveredVehicleIds.AddRange(saved.weeklyDeliveredVehicleIds);

            _claimedGoalHistoryIds.Clear();
            if (saved.claimedGoalHistoryIds != null) _claimedGoalHistoryIds.AddRange(saved.claimedGoalHistoryIds);

            _goals.Clear();
            if (saved.goals != null)
            {
                for (int i = 0; i < saved.goals.Count; i++)
                {
                    var g = saved.goals[i];
                    if (g == null) continue;
                    if (_claimedGoalHistoryIds.Contains(g.goalId)) g.isClaimed = true;
                    else if (g.isClaimed) _claimedGoalHistoryIds.Add(g.goalId);
                    _goals.Add(g);
                }
            }

            _achievements.Clear();
            if (saved.achievements != null && saved.achievements.Count > 0)
                _achievements.AddRange(saved.achievements);
            else
                BuildDefaultAchievements();

            _activeMarketEvent = new ActiveMarketEvent();
            _activeSeasonalEvent = saved.activeSeasonalEvent != null && !string.IsNullOrEmpty(saved.activeSeasonalEvent.eventId)
                ? saved.activeSeasonalEvent
                : new SeasonalEventRecord();

            if (string.IsNullOrEmpty(_activeSeasonalEvent.eventId)) StartSeasonalEvent(_seasonalIndex);
            RefreshDailyWeeklyCyclesIfNeeded();
            PushEventMultipliersToSimulation();
            TrySubscribe();
            OnRetentionStateChanged?.Invoke();
        }

        private static bool IsValidMarketEventType(int eventType)
        {
            for (int i = 0; i < ValidMarketEvents.Length; i++)
            {
                if ((int)ValidMarketEvents[i] == eventType) return true;
            }
            return false;
        }

        public void ResetRetention()
        {
            _initialized = false;
            _lastDailyUtcDay = 0;
            _lastWeeklyUtcWeek = 0;
            _weeklyBaselineMaxShare = 0f;
            _seasonalIndex = 0;
            _dailyDeliveredRegionIds.Clear();
            _weeklyDeliveredVehicleIds.Clear();
            _claimedGoalHistoryIds.Clear();
            _goals.Clear();
            _achievements.Clear();
            _activeMarketEvent = new ActiveMarketEvent();
            _activeSeasonalEvent = new SeasonalEventRecord();
            EnsureInitialized();
            OnRetentionStateChanged?.Invoke();
        }
    }
}
