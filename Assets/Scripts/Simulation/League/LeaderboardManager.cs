using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Simulation.League
{
    public struct LeaderboardEntry
    {
        public int Rank;
        public string CompanyName;
        public double WeeklyScore;
        public bool IsPlayer;
    }

    /// <summary>
    /// Sunucusuz (offline-first), haftalik (Pazartesi) sifirlanan Sehir Siralamasi yoneticisi.
    /// Update() icinde dongu kullanmaz; yalnizca teslimat event'i ve panel acilisinda guncellenir.
    /// </summary>
    public class LeaderboardManager : MonoBehaviour
    {
        public static LeaderboardManager Instance { get; private set; }

        private const string DATE_FMT = "yyyy-MM-dd";

        private static readonly string[] BotNames =
        {
            "HızlıKargo A.Ş.",
            "Anadolu Lojistik",
            "Yıldız Ekspres",
            "Mavi Hat Filo",
            "Kuzey Kurye",
            "Boğaz Taşımacılık",
            "Atlas Paket",
            "Rüzgar Dağıtım",
            "Ege Trans"
        };

        private static readonly float[] BotPowerWeights =
        {
            1.45f, 1.28f, 1.15f, 1.02f, 0.90f, 0.78f, 0.66f, 0.54f, 0.42f
        };

        public string WeekStartDate { get; private set; } = string.Empty;
        public double WeeklyPlayerScore { get; private set; }
        public int LeaderboardSeed { get; private set; } = 101;
        public bool IsLastWeekRewardClaimed { get; private set; } = true;
        public int PendingRewardRank { get; private set; }
        public double PendingRewardCash { get; private set; }
        public int PendingRewardXp { get; private set; }
        public bool HasPendingWeeklyReward => !IsLastWeekRewardClaimed && PendingRewardRank >= 1 && PendingRewardRank <= 3;

        public event Action OnLeaderboardChanged;
        private bool _subscribed;

        public static LeaderboardManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("LeaderboardManager");
            Instance = go.AddComponent<LeaderboardManager>();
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
            if (!_subscribed && DeliveryManager.Instance != null)
            {
                DeliveryManager.Instance.OnOrderCompleted += HandleOrderCompleted;
                _subscribed = true;
            }

            if (SaveManager.Instance != null && SaveManager.Instance.LoadedData != null)
            {
                var d = SaveManager.Instance.LoadedData;
                LoadFromSave(d.weekStartDate, d.weeklyPlayerScore, d.leaderboardSeed, d.isLastWeekRewardClaimed);
            }
            else
            {
                EvaluateWeekRollover();
            }
        }

        private void OnDestroy()
        {
            if (_subscribed && DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted -= HandleOrderCompleted;
            _subscribed = false;
            if (Instance == this) Instance = null;
        }

        public void LoadFromSave(string savedWeekStart, double savedScore, int savedSeed, bool savedClaimed)
        {
            WeekStartDate = savedWeekStart ?? string.Empty;
            WeeklyPlayerScore = Math.Max(0, savedScore);
            LeaderboardSeed = savedSeed > 0 ? savedSeed : UnityEngine.Random.Range(100, 9999);
            IsLastWeekRewardClaimed = savedClaimed;
            EvaluateWeekRollover();
        }

        private static DateTime GetMondayOfWeek(DateTime date)
        {
            int diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.Date.AddDays(-diff);
        }

        public int GetDaysUntilReset()
        {
            DateTime today = DateTime.Now.Date;
            DateTime nextMonday = GetMondayOfWeek(today).AddDays(7);
            return Mathf.Max(1, (nextMonday - today).Days);
        }

        public void EvaluateWeekRollover()
        {
            DateTime currentMonday = GetMondayOfWeek(DateTime.Now.Date);
            string mondayStr = currentMonday.ToString(DATE_FMT);

            if (string.IsNullOrEmpty(WeekStartDate))
            {
                WeekStartDate = mondayStr;
                LeaderboardSeed = UnityEngine.Random.Range(100, 9999);
                IsLastWeekRewardClaimed = true;
                OnLeaderboardChanged?.Invoke();
                return;
            }

            if (WeekStartDate != mondayStr)
            {
                // Gecen hafta final sirasini hesapla ve Ilk 3 ise kupa odulu olustur
                var lastStandings = BuildStandings(daysElapsedOverride: 7);
                int finalRank = lastStandings.FindIndex(e => e.IsPlayer) + 1;
                if (finalRank >= 1 && finalRank <= 3)
                {
                    PendingRewardRank = finalRank;
                    CalculateTrophyReward(finalRank, out double cash, out int xp);
                    PendingRewardCash = cash;
                    PendingRewardXp = xp;
                    IsLastWeekRewardClaimed = false;
                }
                else
                {
                    PendingRewardRank = 0;
                    PendingRewardCash = 0;
                    PendingRewardXp = 0;
                    IsLastWeekRewardClaimed = true;
                }

                WeekStartDate = mondayStr;
                WeeklyPlayerScore = 0;
                LeaderboardSeed = UnityEngine.Random.Range(100, 9999);
                OnLeaderboardChanged?.Invoke();
            }
        }

        private void HandleOrderCompleted(DeliveryOrder order)
        {
            if (order == null) return;
            EvaluateWeekRollover();
            WeeklyPlayerScore += Math.Max(0, order.reward);
            OnLeaderboardChanged?.Invoke();
        }

        public void AddWeeklyScore(double amount)
        {
            if (amount <= 0) return;
            EvaluateWeekRollover();
            WeeklyPlayerScore += amount;
            OnLeaderboardChanged?.Invoke();
        }

        public List<LeaderboardEntry> BuildStandings(int daysElapsedOverride = -1)
        {
            int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            float vehMult = FleetManager.Instance != null ? FleetManager.Instance.CurrentVehicleRewardMultiplier : 1f;
            double avgTrip = Math.Max(150.0, 220.0 * Math.Pow(1.16, Math.Max(0, lvl - 1)) * Math.Max(1f, vehMult));

            DateTime today = DateTime.Now.Date;
            DateTime monday = GetMondayOfWeek(today);
            int daysElapsed = daysElapsedOverride >= 0 ? daysElapsedOverride : Mathf.Clamp((today - monday).Days + 1, 1, 7);
            double weeklyBase = avgTrip * 26.0 * (daysElapsed / 7.0);

            var list = new List<LeaderboardEntry>(BotNames.Length + 1);
            for (int i = 0; i < BotNames.Length; i++)
            {
                float jitter = 0.90f + ((LeaderboardSeed + i * 37) % 21) * 0.01f;
                double score = Math.Round((weeklyBase * BotPowerWeights[i] * jitter) / 50.0) * 50.0;
                list.Add(new LeaderboardEntry { CompanyName = BotNames[i], WeeklyScore = Math.Max(100, score), IsPlayer = false });
            }

            list.Add(new LeaderboardEntry { CompanyName = "Senin Şirketin", WeeklyScore = Math.Round(WeeklyPlayerScore), IsPlayer = true });
            list.Sort((a, b) => b.WeeklyScore.CompareTo(a.WeeklyScore));

            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                item.Rank = i + 1;
                list[i] = item;
            }
            return list;
        }

        public bool TryClaimLastWeekReward(out double cash, out int xp, out int rank)
        {
            cash = 0; xp = 0; rank = 0;
            if (!HasPendingWeeklyReward) return false;

            IsLastWeekRewardClaimed = true;
            cash = PendingRewardCash;
            xp = PendingRewardXp;
            rank = PendingRewardRank;
            PendingRewardRank = 0;

            EconomyManager.Instance?.AddMoney(cash);
            PlayerLevelSystem.Instance?.AddXp(xp, "weekly_leaderboard_trophy");
            AudioManager.Instance?.PlayUpgrade();
            SaveManager.Instance?.SaveGame();
            OnLeaderboardChanged?.Invoke();
            return true;
        }

        private static void CalculateTrophyReward(int rank, out double cash, out int xp)
        {
            int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            double avgTrip = Math.Max(150.0, 220.0 * Math.Pow(1.16, Math.Max(0, lvl - 1)));
            int xpNext = PlayerLevelSystem.Instance != null ? Math.Max(100, PlayerLevelSystem.Instance.XpToNextLevel) : 180;

            double cashMult = rank == 1 ? 3.5 : (rank == 2 ? 2.2 : 1.4);
            float xpRatio = rank == 1 ? 0.25f : (rank == 2 ? 0.16f : 0.10f);
            cash = Math.Max(100.0, Math.Round((avgTrip * cashMult) / 50.0) * 50.0);
            xp = Math.Max(20, (int)(Math.Round((xpNext * xpRatio) / 10.0) * 10.0));
        }
    }
}
