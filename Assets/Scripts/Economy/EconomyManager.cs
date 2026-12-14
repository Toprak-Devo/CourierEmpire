using System;
using UnityEngine;
using CourierEmpire.Company;
using CourierEmpire.Progression;
using CourierEmpire.Regions;

namespace CourierEmpire.Economy
{
    public enum RandomRewardKind
    {
        Cash = 0,
        Gems = 1,
        Xp = 2,
        ComboCashAndGems = 3
    }

    public struct ClaimedRewardInfo
    {
        public RandomRewardKind Kind;
        public string SourceTitle;
        public string HeadlineLabel;
        public string DetailLabel;
        public double CashAmount;
        public int GemAmount;
        public int XpAmount;
        public double PrimaryNumericTarget;
        public string PrimaryPrefix;
        public string PrimarySuffix;
    }

    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        private const string PREF_LAST_DAILY_GIFT_TICKS = "CE_DailyGift_LastClaimTicks_V1";
        private const string PREF_DAILY_GIFT_TYPE = "CE_DailyGift_NextType_V1";
        private const string PREF_DAILY_GIFT_AMOUNT = "CE_DailyGift_NextAmount_V1";
        private const double DAILY_GIFT_COOLDOWN_HOURS = 24.0;
        private const int DEFAULT_STARTING_GEMS = 35;

        [Header("Denge Yapilandirmasi")]
        [SerializeField] private GameBalanceConfig balanceConfig = null;

        public GameBalanceConfig Balance => balanceConfig;
        public double CurrentMoney { get; private set; }
        public int CurrentGems { get; private set; } = DEFAULT_STARTING_GEMS;
        public double TotalEarned { get; private set; }
        public double TotalSpent { get; private set; }
        public double TotalWashExpenses { get; private set; }
        public double TotalSalaryExpenses { get; private set; }
        public double TotalPenaltyExpenses { get; private set; }
        public int LateDeliveriesCount { get; private set; }
        public int IncomeUpgradeLevel { get; private set; } = 1;
        public int IncomeLevel => IncomeUpgradeLevel;
        public int MaxIncomeLevel => balanceConfig != null ? Mathf.Max(1, balanceConfig.maxIncomeLevel) : 20;
        public bool IsIncomeMaxLevel => IncomeUpgradeLevel >= MaxIncomeLevel;

        public bool IsDailyGiftAvailable { get; private set; }
        public string PendingDailyGiftLabel { get; private set; } = "";
        public string LastClaimedDailyGiftMessage { get; private set; } = "";

        public long LastDailyGiftClaimTicks => _lastDailyGiftClaimTicks;
        public int NextDailyGiftType => _nextDailyGiftType;
        public int NextDailyGiftAmount => _nextDailyGiftAmount;

        private long _lastDailyGiftClaimTicks;
        private int _nextDailyGiftType;
        private int _nextDailyGiftAmount = 750;
        private float _dailyGiftCheckTimer;

        public float CurrentIncomeMultiplier
        {
            get
            {
                float step = balanceConfig != null ? Mathf.Max(0.05f, balanceConfig.incomeMultiplierPerLevel * 0.6f) : 0.15f;
                return 1.0f + (IncomeUpgradeLevel - 1) * step;
            }
        }

        public event Action<double> OnMoneyChanged;
        public event Action OnUpgradesChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            CurrentMoney = balanceConfig != null ? balanceConfig.startingMoney : 2500;
            LoadLegacyDailyGiftPrefs();
            RefreshDailyGiftState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (IsDailyGiftAvailable) return;

            _dailyGiftCheckTimer += Time.deltaTime;
            if (_dailyGiftCheckTimer < 1.0f) return;
            _dailyGiftCheckTimer = 0f;

            if (Check24HoursElapsed())
            {
                RefreshDailyGiftState();
                OnUpgradesChanged?.Invoke();
            }
        }

        private static double SanitizeDouble(double value, double fallback = 0)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0) return fallback;
            return value;
        }

        private void LoadLegacyDailyGiftPrefs()
        {
            string rawTicks = PlayerPrefs.GetString(PREF_LAST_DAILY_GIFT_TICKS, "");
            if (!long.TryParse(rawTicks, out _lastDailyGiftClaimTicks) || _lastDailyGiftClaimTicks < 0)
            {
                _lastDailyGiftClaimTicks = 0;
            }

            if (PlayerPrefs.HasKey(PREF_DAILY_GIFT_TYPE))
            {
                _nextDailyGiftType = PlayerPrefs.GetInt(PREF_DAILY_GIFT_TYPE, 0);
                _nextDailyGiftAmount = Mathf.Max(1, PlayerPrefs.GetInt(PREF_DAILY_GIFT_AMOUNT, 750));
            }
            else
            {
                RollNextRandomDailyGift();
            }
        }

        private bool Check24HoursElapsed()
        {
            if (_lastDailyGiftClaimTicks <= 0 || _lastDailyGiftClaimTicks > DateTime.MaxValue.Ticks)
                return true;

            DateTime lastClaimUtc = new DateTime(_lastDailyGiftClaimTicks, DateTimeKind.Utc);
            double elapsedHours = (DateTime.UtcNow - lastClaimUtc).TotalHours;
            return elapsedHours >= DAILY_GIFT_COOLDOWN_HOURS;
        }

        public void RefreshDailyGiftState()
        {
            IsDailyGiftAvailable = Check24HoursElapsed();

            if (IsDailyGiftAvailable)
            {
                if (_nextDailyGiftAmount <= 0) RollNextRandomDailyGift();
                PendingDailyGiftLabel = _nextDailyGiftType == 1
                    ? $"+{_nextDailyGiftAmount} Elmas"
                    : $"+₺{_nextDailyGiftAmount:N0}";
            }
            else
            {
                PendingDailyGiftLabel = "";
            }
        }

        private void RollNextRandomDailyGift()
        {
            int roll = UnityEngine.Random.Range(0, 3);
            _nextDailyGiftType = (roll == 1) ? 1 : 0;

            if (_nextDailyGiftType == 1)
            {
                int[] gemOptions = { 10, 15, 25, 35 };
                _nextDailyGiftAmount = gemOptions[UnityEngine.Random.Range(0, gemOptions.Length)];
            }
            else
            {
                int[] cashOptions = { 650, 1000, 1500, 2250 };
                _nextDailyGiftAmount = cashOptions[UnityEngine.Random.Range(0, cashOptions.Length)];
            }
        }

        public TimeSpan GetTimeUntilNextDailyGift()
        {
            if (_lastDailyGiftClaimTicks <= 0 || _lastDailyGiftClaimTicks > DateTime.MaxValue.Ticks)
                return TimeSpan.Zero;

            DateTime nextAvailable = new DateTime(_lastDailyGiftClaimTicks, DateTimeKind.Utc).AddHours(DAILY_GIFT_COOLDOWN_HOURS);
            TimeSpan remaining = nextAvailable - DateTime.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        public void LoadState(
            double savedMoney,
            double savedTotalEarned,
            double savedTotalSpent,
            int savedIncomeLevel,
            int savedGems = DEFAULT_STARTING_GEMS,
            long savedDailyGiftTicks = -1,
            int savedGiftType = -1,
            int savedGiftAmount = -1,
            double savedWashExpenses = 0,
            double savedSalaryExpenses = 0)
        {
            double defaultMoney = balanceConfig != null ? balanceConfig.startingMoney : 2500;
            CurrentMoney = SanitizeDouble(savedMoney, defaultMoney);
            TotalEarned = SanitizeDouble(savedTotalEarned, 0);
            TotalSpent = SanitizeDouble(savedTotalSpent, 0);
            TotalWashExpenses = SanitizeDouble(savedWashExpenses, 0);
            TotalSalaryExpenses = SanitizeDouble(savedSalaryExpenses, 0);
            IncomeUpgradeLevel = Mathf.Clamp(savedIncomeLevel, 1, MaxIncomeLevel);
            CurrentGems = Mathf.Max(0, savedGems);

            if (savedDailyGiftTicks >= 0) _lastDailyGiftClaimTicks = savedDailyGiftTicks;
            if (savedGiftType >= 0 && savedGiftAmount > 0)
            {
                _nextDailyGiftType = savedGiftType;
                _nextDailyGiftAmount = savedGiftAmount;
            }

            RefreshDailyGiftState();
            OnMoneyChanged?.Invoke(CurrentMoney);
            OnUpgradesChanged?.Invoke();
        }

        public void ResetEconomy()
        {
            CurrentMoney = balanceConfig != null ? balanceConfig.startingMoney : 2500;
            CurrentGems = DEFAULT_STARTING_GEMS;
            TotalEarned = 0;
            TotalSpent = 0;
            TotalWashExpenses = 0;
            TotalSalaryExpenses = 0;
            TotalPenaltyExpenses = 0;
            LateDeliveriesCount = 0;
            IncomeUpgradeLevel = 1;
            _lastDailyGiftClaimTicks = 0;
            RollNextRandomDailyGift();
            PlayerPrefs.DeleteKey(PREF_LAST_DAILY_GIFT_TICKS);
            PlayerPrefs.DeleteKey(PREF_DAILY_GIFT_TYPE);
            PlayerPrefs.DeleteKey(PREF_DAILY_GIFT_AMOUNT);
            PlayerPrefs.Save();
            RefreshDailyGiftState();
            OnMoneyChanged?.Invoke(CurrentMoney);
            OnUpgradesChanged?.Invoke();
        }

        public void AddMoney(double amount)
        {
            if (double.IsNaN(amount) || double.IsInfinity(amount) || amount <= 0) return;
            CurrentMoney = Math.Round(CurrentMoney + amount);
            TotalEarned = Math.Round(TotalEarned + amount);
            OnMoneyChanged?.Invoke(CurrentMoney);
        }

        public void AddGems(int amount)
        {
            if (amount <= 0) return;
            CurrentGems += amount;
            OnUpgradesChanged?.Invoke();
        }

        public bool CanAffordGems(int cost) => cost >= 0 && CurrentGems >= cost;

        public bool SpendGems(int cost)
        {
            if (cost < 0 || !CanAffordGems(cost)) return false;
            CurrentGems -= cost;
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool TryClaimDailyGift()
        {
            return TryClaimDailyGift(out _);
        }

        public bool TryClaimDailyGift(out ClaimedRewardInfo reward)
        {
            reward = default;
            RefreshDailyGiftState();
            if (!IsDailyGiftAvailable) return false;

            int playerLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            double levelScale = 1.0 + Math.Max(0, playerLvl - 1) * 0.14;

            // Tiklandigi anda rastgele odul turu ve miktari belirlenir
            int roll = UnityEngine.Random.Range(0, 100);
            int baseDailyXp = PlayerLevelSystem.Instance != null
                ? PlayerLevelSystem.Instance.Config.xpSources.xpPerDailyGift
                : 120;

            if (roll < 40)
            {
                // Rastgele Nakit
                int[] cashPool = { 750, 1100, 1500, 2000, 2600 };
                double cash = Math.Round(cashPool[UnityEngine.Random.Range(0, cashPool.Length)] * levelScale / 50.0) * 50.0;
                AddMoney(cash);
                ExperienceManager.Instance?.AwardDailyGiftXp();

                reward = new ClaimedRewardInfo
                {
                    Kind = RandomRewardKind.Cash,
                    SourceTitle = "GÜNLÜK ÖDÜL KAZANDIN!",
                    HeadlineLabel = $"+₺{cash:N0}",
                    DetailLabel = $"Sürpriz Nakit Ödülü • +{baseDailyXp} XP",
                    CashAmount = cash,
                    XpAmount = baseDailyXp,
                    PrimaryNumericTarget = cash,
                    PrimaryPrefix = "+₺",
                    PrimarySuffix = ""
                };
                LastClaimedDailyGiftMessage = $"Günlük Ödül: +₺{cash:N0} Kazandın!";
            }
            else if (roll < 70)
            {
                // Rastgele Elmas
                int[] gemPool = { 10, 15, 20, 25, 35 };
                int gems = gemPool[UnityEngine.Random.Range(0, gemPool.Length)];
                AddGems(gems);
                ExperienceManager.Instance?.AwardDailyGiftXp();

                reward = new ClaimedRewardInfo
                {
                    Kind = RandomRewardKind.Gems,
                    SourceTitle = "GÜNLÜK ÖDÜL KAZANDIN!",
                    HeadlineLabel = $"+{gems} ELMAS",
                    DetailLabel = $"Sürpriz Elmas Paketi • +{baseDailyXp} XP",
                    GemAmount = gems,
                    XpAmount = baseDailyXp,
                    PrimaryNumericTarget = gems,
                    PrimaryPrefix = "+",
                    PrimarySuffix = " ELMAS"
                };
                LastClaimedDailyGiftMessage = $"Günlük Ödül: +{gems} Elmas Kazandın!";
            }
            else if (roll < 85)
            {
                // Rastgele XP Paketi
                int[] xpPool = { 180, 250, 320, 420 };
                int bonusXp = xpPool[UnityEngine.Random.Range(0, xpPool.Length)];
                PlayerLevelSystem.Instance?.AddXp(bonusXp, "daily_random_xp");

                reward = new ClaimedRewardInfo
                {
                    Kind = RandomRewardKind.Xp,
                    SourceTitle = "GÜNLÜK ÖDÜL KAZANDIN!",
                    HeadlineLabel = $"+{bonusXp} XP",
                    DetailLabel = "Sürpriz Deneyim (XP) Takviyesi!",
                    XpAmount = bonusXp,
                    PrimaryNumericTarget = bonusXp,
                    PrimaryPrefix = "+",
                    PrimarySuffix = " XP"
                };
                LastClaimedDailyGiftMessage = $"Günlük Ödül: +{bonusXp} XP Kazandın!";
            }
            else
            {
                // Rastgele Super Kombo (Nakit + Elmas)
                double cash = Math.Round(UnityEngine.Random.Range(900, 1900) * levelScale / 50.0) * 50.0;
                int gems = UnityEngine.Random.Range(8, 21);
                AddMoney(cash);
                AddGems(gems);
                ExperienceManager.Instance?.AwardDailyGiftXp();

                reward = new ClaimedRewardInfo
                {
                    Kind = RandomRewardKind.ComboCashAndGems,
                    SourceTitle = "SÜPER SÜRPRİZ ÖDÜL!",
                    HeadlineLabel = $"+₺{cash:N0}",
                    DetailLabel = $"+{gems} Elmas ve +{baseDailyXp} XP Bonus!",
                    CashAmount = cash,
                    GemAmount = gems,
                    XpAmount = baseDailyXp,
                    PrimaryNumericTarget = cash,
                    PrimaryPrefix = "+₺",
                    PrimarySuffix = ""
                };
                LastClaimedDailyGiftMessage = $"Süper Ödül: +₺{cash:N0} & +{gems} Elmas!";
            }

            _lastDailyGiftClaimTicks = DateTime.UtcNow.Ticks;
            RollNextRandomDailyGift();

            IsDailyGiftAvailable = false;
            PendingDailyGiftLabel = "";
            OnUpgradesChanged?.Invoke();
            return true;
        }

        public bool CanAfford(double cost) => !double.IsNaN(cost) && !double.IsInfinity(cost) && CurrentMoney >= cost;

        public bool SpendMoney(double cost)
        {
            if (double.IsNaN(cost) || double.IsInfinity(cost) || cost < 0 || !CanAfford(cost)) return false;
            CurrentMoney = Math.Round(CurrentMoney - cost);
            TotalSpent = Math.Round(TotalSpent + cost);
            OnMoneyChanged?.Invoke(CurrentMoney);
            return true;
        }

        /// <summary>
        /// Isletme giderini (yikama sarfi / personel maasi) kasayi eksiye dusurmeden kaydeder.
        /// </summary>
        public double ChargeOperatingExpense(double amount, bool isSalary)
        {
            if (double.IsNaN(amount) || double.IsInfinity(amount) || amount <= 0) return 0;
            double payable = Math.Min(CurrentMoney, Math.Round(amount));
            if (payable <= 0) return 0;

            CurrentMoney = Math.Round(CurrentMoney - payable);
            TotalSpent = Math.Round(TotalSpent + payable);
            if (isSalary) TotalSalaryExpenses = Math.Round(TotalSalaryExpenses + payable);
            else TotalWashExpenses = Math.Round(TotalWashExpenses + payable);

            OnMoneyChanged?.Invoke(CurrentMoney);
            return payable;
        }

        /// <summary>
        /// Trafik gecikmesi sonucu musteri memnuniyetsizligi paket tazminatini keser (kasayi eksiye dusurmez).
        /// </summary>
        public double ChargePackagePenalty(double amount)
        {
            LateDeliveriesCount++;
            if (double.IsNaN(amount) || double.IsInfinity(amount) || amount <= 0) return 0;
            double payable = Math.Min(CurrentMoney, Math.Round(amount));
            if (payable <= 0) return 0;

            CurrentMoney = Math.Round(CurrentMoney - payable);
            TotalSpent = Math.Round(TotalSpent + payable);
            TotalPenaltyExpenses = Math.Round(TotalPenaltyExpenses + payable);

            OnMoneyChanged?.Invoke(CurrentMoney);
            return payable;
        }

        public float GetGlobalIncomeMultiplier()
        {
            float regionMult = RegionManager.Instance != null ? RegionManager.Instance.TotalRegionBonusMultiplier : 1.0f;
            float progRegionMult = UnlockManager.Instance != null ? UnlockManager.Instance.TotalRegionIncomeMultiplier : 1.0f;
            float bizMult = BusinessManager.Instance != null ? BusinessManager.Instance.TotalBusinessIncomeMultiplier : 1.0f;
            float mgrMult = OperationsManager.Instance != null ? OperationsManager.Instance.ManagerIncomeMultiplier : 1.0f;
            float cityMult = CityPrestigeManager.Instance != null ? CityPrestigeManager.Instance.ActiveCityIncomeMultiplier : 1.0f;
            return CurrentIncomeMultiplier * regionMult * progRegionMult * bizMult * mgrMult * cityMult;
        }

        public double GetIncomeUpgradeCost()
        {
            if (balanceConfig != null)
                return balanceConfig.GetIncomeUpgradeCost(IncomeUpgradeLevel);
            return Math.Round(1350 * Math.Pow(1.55, IncomeUpgradeLevel - 1));
        }

        public bool TryUpgradeIncome()
        {
            if (IsIncomeMaxLevel) return false;
            double cost = GetIncomeUpgradeCost();
            if (!SpendMoney(cost)) return false;

            IncomeUpgradeLevel++;
            OnUpgradesChanged?.Invoke();
            return true;
        }
    }
}
