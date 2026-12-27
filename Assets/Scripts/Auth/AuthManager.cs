using System;
using UnityEngine;

namespace CourierEmpire.Auth
{
    /// <summary>
    /// Oyun ici Kayit / Giris yoneticisi.
    /// FIREBASE_AUTH_ENABLED tanimliysa FirebaseAuthService, degilse LocalFallbackAuthService kullanir.
    /// </summary>
    public class AuthManager : MonoBehaviour
    {
        public static AuthManager Instance { get; private set; }

        private IAuthService _service;

        public bool IsSignedIn => _service != null && _service.IsSignedIn;
        public bool IsGuest => CurrentUser == null || CurrentUser.IsGuest;
        public AuthUser CurrentUser => _service != null ? _service.CurrentUser : null;
        public string ProviderLabel => _service != null ? _service.ProviderLabel : "Yerel Mod";

        public event Action<AuthUser> OnAuthStateChanged;

        public static AuthManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("AuthManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AuthManager>();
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
            DontDestroyOnLoad(gameObject);

#if FIREBASE_AUTH_ENABLED
            _service = new FirebaseAuthService();
#else
            _service = new LocalFallbackAuthService();
#endif
            _service.Initialize(res =>
            {
                if (res.Success)
                    OnAuthStateChanged?.Invoke(res.User);
            });
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SignInAsGuest(Action<AuthResult> onCompleted)
        {
            _service.SignInAsGuest(res =>
            {
                if (res.Success) OnAuthStateChanged?.Invoke(res.User);
                onCompleted?.Invoke(res);
            });
        }

        public void SignInWithEmail(string email, string password, Action<AuthResult> onCompleted)
        {
            _service.SignInWithEmail(email, password, res =>
            {
                if (res.Success) OnAuthStateChanged?.Invoke(res.User);
                onCompleted?.Invoke(res);
            });
        }

        public void RegisterWithEmail(string displayName, string email, string password, Action<AuthResult> onCompleted)
        {
            _service.RegisterWithEmail(displayName, email, password, res =>
            {
                if (res.Success) OnAuthStateChanged?.Invoke(res.User);
                onCompleted?.Invoke(res);
            });
        }

        public void LinkEmailToGuest(string displayName, string email, string password, Action<AuthResult> onCompleted)
        {
            _service.LinkEmailToGuest(displayName, email, password, res =>
            {
                if (res.Success) OnAuthStateChanged?.Invoke(res.User);
                onCompleted?.Invoke(res);
            });
        }

        public void SendPasswordReset(string email, Action<AuthResult> onCompleted)
        {
            _service.SendPasswordReset(email, onCompleted);
        }

        public void SignOut(Action onCompleted = null)
        {
            _service.SignOut(() =>
            {
                OnAuthStateChanged?.Invoke(null);
                onCompleted?.Invoke();
            });
        }
    }
}
