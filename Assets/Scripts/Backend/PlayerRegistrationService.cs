using System;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// Anonim ilk giris -> Player ID + otomatik kullanici adi -> kalici hesap baglama
    /// -> kullanici adi ozellestirme yasam dongusunu tek yerde koordine eder.
    /// </summary>
    public class PlayerRegistrationService
    {
        private readonly AuthenticationService _auth;
        private readonly PlayerIdentityService _identity;
        private readonly PlayerProfileService _profile;

        public PlayerRegistrationService(
            AuthenticationService auth,
            PlayerIdentityService identity,
            PlayerProfileService profile)
        {
            _auth = auth;
            _identity = identity;
            _profile = profile;
        }

        public void EnsureSessionInitialized(Action<BackendOpResult<BackendUserProfile>> onCompleted)
        {
            _auth.SignInAnonymously(authRes =>
            {
                if (!authRes.Success)
                {
                    onCompleted?.Invoke(BackendOpResult<BackendUserProfile>.Fail("auth-failed", authRes.ErrorMessage));
                    return;
                }
                _profile.InitializeOrLoadProfile(authRes.User, onCompleted);
            });
        }

        public void CompletePermanentRegistration(
            string displayName,
            string email,
            string password,
            Action<BackendOpResult<BackendUserProfile>> onCompleted)
        {
            _auth.LinkPermanentEmail(displayName, email, password, linkRes =>
            {
                if (!linkRes.Success)
                {
                    onCompleted?.Invoke(BackendOpResult<BackendUserProfile>.Fail("link-failed", linkRes.ErrorMessage));
                    return;
                }

                _profile.MarkRegistrationCompleted(linkRes.User != null ? linkRes.User.Email : email);

#if FIREBASE_FUNCTIONS_ENABLED
                var funcs = Firebase.Functions.FirebaseFunctions.DefaultInstance;
                funcs.GetHttpsCallable("syncAccountRegistration").CallAsync(null).ContinueWith(_ =>
                {
                    onCompleted?.Invoke(BackendOpResult<BackendUserProfile>.Ok(_profile.CurrentProfile));
                });
#else
                onCompleted?.Invoke(BackendOpResult<BackendUserProfile>.Ok(_profile.CurrentProfile));
#endif
            });
        }

        public void TryUpdateUsername(string newUsername, Action<BackendOpResult<string>> onCompleted)
        {
            _profile.TryChangeUsername(newUsername, onCompleted);
        }
    }
}
