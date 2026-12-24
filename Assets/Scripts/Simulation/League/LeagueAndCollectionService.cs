using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;

namespace CourierEmpire.Simulation.League
{
    /// <summary>
    /// Yerel simulasyonlu haftalik AI rakip ligi, basarim acilis ve koleksiyon albumu servisi.
    /// </summary>
    public class LeagueAndCollectionService : MonoBehaviour
    {
        public static LeagueAndCollectionService Instance { get; private set; }

        [SerializeField] private LeagueAndCollectionConfigSO config;
        private readonly LeagueAndCollectionStatePOCO _state = new LeagueAndCollectionStatePOCO();
        private IPlatformSocialService _platformSocial;
        private bool _subscribed;

        public LeagueAndCollectionStatePOCO State => _state;
        public LeagueAndCollectionConfigSO Config => config;

        public event Action OnLeagueUpdated;
        public event Action<string> OnAchievementUnlocked;
        public event Action<string> OnCollectionItemUnlocked;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (config == null)
                config = Resources.Load<LeagueAndCollectionConfigSO>("Configs/DefaultLeagueConfig")
                    ?? LeagueAndCollectionConfigSO.CreateDefaultRuntime();
        }

        private void Start()
        {
            if (!_subscribed && DeliveryManager.Instance != null)
            {
                DeliveryManager.Instance.OnOrderCompleted += HandleOrderCompleted;
                _subscribed = true;
            }
        }

        private void OnDestroy()
        {
            if (_subscribed && DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted -= HandleOrderCompleted;
            _subscribed = false;
            if (Instance == this) Instance = null;
        }

        public void RegisterSocialService(IPlatformSocialService service) => _platformSocial = service;

        public List<AiRivalScoreEntry> GetWeeklyStandings()
        {
            var list = new List<AiRivalScoreEntry>(config.rivals.Count + 1);
            for (int i = 0; i < config.rivals.Count; i++)
            {
                var r = config.rivals[i];
                int score = Mathf.RoundToInt(r.baseWeeklyScore * r.difficultyWeight * config.leagueDifficultyMultiplier);
                list.Add(new AiRivalScoreEntry { rivalId = r.rivalId, displayName = r.nameLocKey, score = score, isPlayer = false });
            }
            list.Add(new AiRivalScoreEntry { rivalId = "player", displayName = "PLAYER", score = _state.playerLeagueScore, isPlayer = true });
            list.Sort((a, b) => b.score.CompareTo(a.score));
            return list;
        }

        public void UnlockCollectionItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || _state.collectedItemIds.Contains(itemId)) return;
            _state.collectedItemIds.Add(itemId);
            OnCollectionItemUnlocked?.Invoke(itemId);
        }

        public bool IsCollected(string itemId) => _state.collectedItemIds.Contains(itemId);

        public double ClaimWeeklyLeagueReward()
        {
            var standings = GetWeeklyStandings();
            int rank = standings.FindIndex(x => x.isPlayer) + 1;
            double reward = rank == 1 ? config.firstPlaceRewardCash : (rank <= 3 ? config.topThreeRewardCash : 0);
            if (reward > 0) EconomyManager.Instance?.AddMoney(reward);

            _state.playerLeagueScore = 0;
            _state.currentLeagueWeek++;
            OnLeagueUpdated?.Invoke();
            return reward;
        }

        private void HandleOrderCompleted(DeliveryOrder order)
        {
            _state.playerLeagueScore += 10;
            _platformSocial?.SubmitLeaderboardScore("weekly_courier_league", _state.playerLeagueScore);

            int totalDel = DeliveryManager.Instance != null ? DeliveryManager.Instance.CompletedDeliveriesCount : 0;
            for (int i = 0; i < config.achievements.Count; i++)
            {
                var ach = config.achievements[i];
                if (totalDel >= ach.targetDeliveries && !_state.unlockedAchievementIds.Contains(ach.achievementId))
                {
                    _state.unlockedAchievementIds.Add(ach.achievementId);
                    EconomyManager.Instance?.AddMoney(ach.rewardCash);
                    _platformSocial?.UnlockAchievement(ach.achievementId);
                    OnAchievementUnlocked?.Invoke(ach.achievementId);
                }
            }
            OnLeagueUpdated?.Invoke();
        }
    }
}
