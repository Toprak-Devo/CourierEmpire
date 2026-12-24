using System;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Progression
{
    public struct StreakReward
    {
        public int Day;
        public double Cash;
        public int Xp;
        public bool IsSpecialDay7;
    }

    /// <summary>
    /// 7 Gunluk Giris Serisi (Login Streak) yoneticisi.
    /// Yerel tarih (DateTime.Now.Date) uzerinden calisir; Update() icinde yoklama yapmaz.
    /// </summary>
    public class LoginStreakManager : MonoBehaviour
    {
        public static LoginStreakManager Instance { get; private set; }

        private const string DATE_FMT = "yyyy-MM-dd";
        private static readonly double[] DayCashMultipliers = { 0.25, 0.35, 0.45, 0.55, 0.68, 0.80, 2.50 };
        private static readonly float[] DayXpRatios = { 0.04f, 0.06f, 0.08f, 0.10f, 0.12f, 0.14f, 0.20f };

        public string LastLoginDate { get; private set; } = string.Empty;
        public int CurrentStreakDay { get; private set; } = 1;
        public bool IsTodayClaimed { get; private set; }
        public bool CanClaimToday => !IsTodayClaimed;

        public event Action OnStreakStateChanged;

        public static LoginStreakManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("LoginStreakManager");
            Instance = go.AddComponent<LoginStreakManager>();
            return Instance;
        }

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
            if (SaveManager.Instance != null && SaveManager.Instance.LoadedData != null)
            {
                var d = SaveManager.Instance.LoadedData;
                LoadFromSave(d.lastLoginDate, d.currentStreakDay, d.isTodayStreakClaimed);
            }
            else
            {
                EvaluateDateRollover();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void LoadFromSave(string savedDate, int savedDay, bool savedClaimed)
        {
            LastLoginDate = savedDate ?? string.Empty;
            CurrentStreakDay = Mathf.Clamp(savedDay <= 0 ? 1 : savedDay, 1, 7);
            IsTodayClaimed = savedClaimed;
            EvaluateDateRollover();
        }

        public void EvaluateDateRollover()
        {
            DateTime today = DateTime.Now.Date;
            string todayStr = today.ToString(DATE_FMT);

            if (string.IsNullOrEmpty(LastLoginDate))
            {
                CurrentStreakDay = 1;
                IsTodayClaimed = false;
                LastLoginDate = todayStr;
                OnStreakStateChanged?.Invoke();
                return;
            }

            if (LastLoginDate == todayStr)
            {
                OnStreakStateChanged?.Invoke();
                return;
            }

            if (DateTime.TryParseExact(LastLoginDate, DATE_FMT, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out DateTime prevDate))
            {
                int dayDiff = (today - prevDate.Date).Days;
                if (dayDiff == 1)
                {
                    if (IsTodayClaimed)
                        CurrentStreakDay = CurrentStreakDay >= 7 ? 1 : CurrentStreakDay + 1;
                    IsTodayClaimed = false;
                }
                else if (dayDiff > 1)
                {
                    CurrentStreakDay = 1;
                    IsTodayClaimed = false;
                }
                // dayDiff < 0 (cihaz saati geri alindi): cift odul vermemek icin mevcut durumu koru
                if (dayDiff > 0) LastLoginDate = todayStr;
            }
            else
            {
                CurrentStreakDay = 1;
                IsTodayClaimed = false;
                LastLoginDate = todayStr;
            }

            OnStreakStateChanged?.Invoke();
        }

        public StreakReward GetRewardForDay(int day)
        {
            int idx = Mathf.Clamp(day - 1, 0, 6);
            int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            float vehMult = FleetManager.Instance != null ? FleetManager.Instance.CurrentVehicleRewardMultiplier : 1f;
            double avgTrip = Math.Max(150.0, 220.0 * Math.Pow(1.16, Math.Max(0, lvl - 1)) * Math.Max(1f, vehMult));
            int xpNext = PlayerLevelSystem.Instance != null && PlayerLevelSystem.Instance.XpToNextLevel > 0
                ? PlayerLevelSystem.Instance.XpToNextLevel
                : Math.Max(100, (int)Math.Round(180.0 * Math.Pow(1.28, Math.Max(0, lvl - 1))));

            double cash = Math.Max(50.0, Math.Round((avgTrip * DayCashMultipliers[idx]) / 50.0) * 50.0);
            int xp = Math.Max(10, (int)(Math.Round((xpNext * DayXpRatios[idx]) / 10.0) * 10.0));

            return new StreakReward
            {
                Day = idx + 1,
                Cash = cash,
                Xp = xp,
                IsSpecialDay7 = (idx == 6)
            };
        }

        public bool TryClaimTodayReward(out StreakReward claimed)
        {
            claimed = default;
            EvaluateDateRollover();
            if (IsTodayClaimed) return false;

            IsTodayClaimed = true;
            LastLoginDate = DateTime.Now.Date.ToString(DATE_FMT);
            claimed = GetRewardForDay(CurrentStreakDay);

            EconomyManager.Instance?.AddMoney(claimed.Cash);
            PlayerLevelSystem.Instance?.AddXp(claimed.Xp, $"login_streak_day_{claimed.Day}");
            AudioManager.Instance?.PlayUpgrade();
            SaveManager.Instance?.SaveGame();

            OnStreakStateChanged?.Invoke();
            return true;
        }
    }
}
