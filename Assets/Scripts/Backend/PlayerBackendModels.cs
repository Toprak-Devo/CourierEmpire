using System;
using System.Collections.Generic;

namespace CourierEmpire.Backend
{
    [Serializable]
    public class BackendUserProfile
    {
        public string uid = string.Empty;
        public string publicId = string.Empty;              // 15 chars, starts with 'M'
        public string username = string.Empty;              // Auto 'M' + 8 digits until registered
        public string displayName = string.Empty;
        public string email = string.Empty;
        public string authProvider = "anonymous";
        public bool isAnonymous = true;
        public bool registrationCompleted = false;
        public string accountStatus = "active";
        public string createdAt = string.Empty;
        public string updatedAt = string.Empty;
        public string lastLoginAt = string.Empty;
        public string lastActiveAt = string.Empty;
        public int schemaVersion = 1;
    }

    [Serializable]
    public class BackendGameProfile
    {
        public int level = 1;
        public long experience = 0;
        public bool tutorialCompleted = false;
        public float currentProgress = 0f;
        public List<string> unlockedFeatures = new List<string>();
    }

    [Serializable]
    public class BackendWallet
    {
        public double coins = 0;
        public int gems = 0;
        public string updatedAt = string.Empty;
    }

    [Serializable]
    public class BackendSettings
    {
        public string language = "tr";
        public bool soundEnabled = true;
        public bool musicEnabled = true;
        public bool notificationsEnabled = true;
        public bool showInLeaderboard = true;
    }

    [Serializable]
    public class BackendRewardRecord
    {
        public string rewardId = string.Empty;
        public string rewardType = "coins";
        public double rewardAmount = 0;
        public string claimStatus = "unclaimed";
        public string claimedAt = string.Empty;
        public string source = string.Empty;
    }

    public struct BackendOpResult<T>
    {
        public bool Success;
        public T Data;
        public string ErrorCode;
        public string ErrorMessage;

        public static BackendOpResult<T> Ok(T data) => new BackendOpResult<T>
        {
            Success = true,
            Data = data,
            ErrorCode = string.Empty,
            ErrorMessage = string.Empty
        };

        public static BackendOpResult<T> Fail(string code, string message) => new BackendOpResult<T>
        {
            Success = false,
            Data = default,
            ErrorCode = code ?? "unknown",
            ErrorMessage = message ?? "An error occurred."
        };
    }
}
