using System;
using System.Collections.Generic;

namespace CourierEmpire.Simulation.League
{
    /// <summary>
    /// Gelecekte Google Play Games lider tablosu/basarim entegrasyonu icin arayuz kancasi (iOS yok).
    /// </summary>
    public interface IPlatformSocialService
    {
        bool IsAuthenticated { get; }
        void SubmitLeaderboardScore(string boardId, long score);
        void UnlockAchievement(string achievementId);
    }

    [Serializable]
    public class AiRivalScoreEntry
    {
        public string rivalId;
        public string displayName;
        public int score;
        public bool isPlayer;
    }

    /// <summary>
    /// Haftalik AI lig, basarim ve koleksiyon albumu durumunu ayri tutan POCO sinifi.
    /// </summary>
    [Serializable]
    public class LeagueAndCollectionStatePOCO
    {
        // TODO(SAVE): Persist LeagueAndCollectionStatePOCO via SaveManager when save migration is approved.
        public int playerLeagueScore = 0;
        public int currentLeagueWeek = 1;
        public List<string> unlockedAchievementIds = new List<string>();
        public List<string> collectedItemIds = new List<string>();
    }
}
