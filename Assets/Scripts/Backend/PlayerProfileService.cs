using System;
using CourierEmpire.Auth;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// users/{uid} profil dokumanini ve kullanici adi degisiklik kuralini yonetir.
    /// Kalici kayit tamamlanmadan kullanici adi degistirilemez.
    /// </summary>
    public class PlayerProfileService
    {
        public const string MSG_REGISTER_REQUIRED_FOR_USERNAME =
            "Please register your account to unlock username customization.";

        private readonly PlayerIdentityService _identity;

        public BackendUserProfile CurrentProfile { get; private set; }
        public event Action<BackendUserProfile> OnProfileUpdated;

        public PlayerProfileService(PlayerIdentityService identity)
        {
            _identity = identity;
        }

        public void InitializeOrLoadProfile(AuthUser authUser, Action<BackendOpResult<BackendUserProfile>> onCompleted)
        {
            if (authUser == null)
            {
                onCompleted?.Invoke(BackendOpResult<BackendUserProfile>.Fail("unauthenticated", "Oturum bulunamadı."));
                return;
            }

#if FIREBASE_FUNCTIONS_ENABLED
            // Cloud Function initializePlayerProfile atomically reserves publicId & auto username.
            var funcs = Firebase.Functions.FirebaseFunctions.DefaultInstance;
            funcs.GetHttpsCallable("initializePlayerProfile").CallAsync(null).ContinueWith(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    onCompleted?.Invoke(BackendOpResult<BackendUserProfile>.Fail(
                        "init-failed", FirebaseErrorHandler.MapErrorMessage(task.Exception)));
                    return;
                }
                var profile = BuildLocalProfile(authUser);
                CurrentProfile = profile;
                OnProfileUpdated?.Invoke(profile);
                onCompleted?.Invoke(BackendOpResult<BackendUserProfile>.Ok(profile));
            });
#else
            var profile = BuildLocalProfile(authUser);
            CurrentProfile = profile;
            OnProfileUpdated?.Invoke(profile);
            onCompleted?.Invoke(BackendOpResult<BackendUserProfile>.Ok(profile));
#endif
        }

        public void TryChangeUsername(string newUsername, Action<BackendOpResult<string>> onCompleted)
        {
            if (CurrentProfile == null || CurrentProfile.isAnonymous || !CurrentProfile.registrationCompleted)
            {
                onCompleted?.Invoke(BackendOpResult<string>.Fail("registration-required", MSG_REGISTER_REQUIRED_FOR_USERNAME));
                return;
            }

            if (!PlayerIdentityService.IsValidUsername(newUsername))
            {
                onCompleted?.Invoke(BackendOpResult<string>.Fail("invalid-username",
                    "Kullanıcı adı 4-20 karakter (harf, rakam, _) olmalıdır."));
                return;
            }

            string clean = newUsername.Trim();

#if FIREBASE_FUNCTIONS_ENABLED
            var funcs = Firebase.Functions.FirebaseFunctions.DefaultInstance;
            var payload = new System.Collections.Generic.Dictionary<string, object> { { "newUsername", clean } };
            funcs.GetHttpsCallable("changeUsername").CallAsync(payload).ContinueWith(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    onCompleted?.Invoke(BackendOpResult<string>.Fail(
                        "username-failed", FirebaseErrorHandler.MapErrorMessage(task.Exception)));
                    return;
                }
                ApplyLocalUsernameUpdate(clean);
                onCompleted?.Invoke(BackendOpResult<string>.Ok(clean));
            });
#else
            ApplyLocalUsernameUpdate(clean);
            onCompleted?.Invoke(BackendOpResult<string>.Ok(clean));
#endif
        }

        public void MarkRegistrationCompleted(string email)
        {
            if (CurrentProfile == null) return;
            CurrentProfile.isAnonymous = false;
            CurrentProfile.registrationCompleted = true;
            CurrentProfile.authProvider = "password";
            CurrentProfile.email = email ?? CurrentProfile.email;
            CurrentProfile.updatedAt = DateTime.UtcNow.ToString("o");
            _identity.CacheIdentity(CurrentProfile.publicId, CurrentProfile.username, true);
            OnProfileUpdated?.Invoke(CurrentProfile);
        }

        private BackendUserProfile BuildLocalProfile(AuthUser authUser)
        {
            string publicId = _identity.GetOrCreateLocalPublicId();
            string username = _identity.GetOrCreateLocalAutoUsername();
            bool regDone = !authUser.IsGuest || _identity.CachedRegistrationCompleted;
            _identity.CacheIdentity(publicId, username, regDone);

            string nowIso = DateTime.UtcNow.ToString("o");
            return new BackendUserProfile
            {
                uid = authUser.UserId,
                publicId = publicId,
                username = username,
                displayName = username,
                email = authUser.Email ?? string.Empty,
                authProvider = authUser.IsGuest ? "anonymous" : "password",
                isAnonymous = authUser.IsGuest,
                registrationCompleted = regDone,
                accountStatus = "active",
                createdAt = nowIso,
                updatedAt = nowIso,
                lastLoginAt = nowIso,
                lastActiveAt = nowIso,
                schemaVersion = 1
            };
        }

        private void ApplyLocalUsernameUpdate(string clean)
        {
            CurrentProfile.username = clean;
            CurrentProfile.displayName = clean;
            CurrentProfile.updatedAt = DateTime.UtcNow.ToString("o");
            _identity.CacheIdentity(CurrentProfile.publicId, clean, true);
            OnProfileUpdated?.Invoke(CurrentProfile);
        }
    }
}
