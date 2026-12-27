using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// users/{uid}/gameData/profile ve users/{uid}/settings/preferences verilerini yonetir.
    /// </summary>
    public class PlayerDataService
    {
        public BackendGameProfile CachedGameProfile { get; private set; } = new BackendGameProfile();
        public BackendSettings CachedSettings { get; private set; } = new BackendSettings();

        public void SyncGameProfile(int level, long experience, bool tutorialCompleted, float progress, List<string> unlockedFeatures, Action<bool> onDone = null)
        {
            CachedGameProfile = new BackendGameProfile
            {
                level = Mathf.Max(1, level),
                experience = Math.Max(0, experience),
                tutorialCompleted = tutorialCompleted,
                currentProgress = progress,
                unlockedFeatures = unlockedFeatures != null ? new List<string>(unlockedFeatures) : new List<string>()
            };

#if FIREBASE_FIRESTORE_ENABLED
            var uid = CourierEmpire.Auth.AuthManager.Instance?.CurrentUser?.UserId;
            if (string.IsNullOrEmpty(uid)) { onDone?.Invoke(false); return; }

            var db = Firebase.Firestore.FirebaseFirestore.DefaultInstance;
            var doc = db.Collection("users").Document(uid).Collection("gameData").Document("profile");
            var payload = new Dictionary<string, object>
            {
                { "level", CachedGameProfile.level },
                { "experience", CachedGameProfile.experience },
                { "tutorialCompleted", CachedGameProfile.tutorialCompleted },
                { "currentProgress", CachedGameProfile.currentProgress },
                { "unlockedFeatures", CachedGameProfile.unlockedFeatures }
            };
            doc.SetAsync(payload, Firebase.Firestore.SetOptions.MergeAll).ContinueWith(t => onDone?.Invoke(!t.IsFaulted && !t.IsCanceled));
#else
            onDone?.Invoke(true);
#endif
        }

        public void SyncSettings(BackendSettings settings, Action<bool> onDone = null)
        {
            if (settings == null) { onDone?.Invoke(false); return; }
            CachedSettings = settings;

#if FIREBASE_FIRESTORE_ENABLED
            var uid = CourierEmpire.Auth.AuthManager.Instance?.CurrentUser?.UserId;
            if (string.IsNullOrEmpty(uid)) { onDone?.Invoke(false); return; }

            var db = Firebase.Firestore.FirebaseFirestore.DefaultInstance;
            var doc = db.Collection("users").Document(uid).Collection("settings").Document("preferences");
            var payload = new Dictionary<string, object>
            {
                { "language", settings.language },
                { "soundEnabled", settings.soundEnabled },
                { "musicEnabled", settings.musicEnabled },
                { "notificationsEnabled", settings.notificationsEnabled },
                { "privacySettings", new Dictionary<string, object> { { "showInLeaderboard", settings.showInLeaderboard } } }
            };
            doc.SetAsync(payload, Firebase.Firestore.SetOptions.MergeAll).ContinueWith(t => onDone?.Invoke(!t.IsFaulted && !t.IsCanceled));
#else
            onDone?.Invoke(true);
#endif
        }
    }
}
