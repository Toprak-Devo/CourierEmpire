using System;
using CourierEmpire.Auth;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// Mevcut AuthManager uzerinden anonim giris, kalici hesap kaydi ve
    /// UID / Player ID / veri korunarak hesap baglama islemlerini yonetir.
    /// </summary>
    public class AuthenticationService
    {
        public bool IsSignedIn => AuthManager.Instance != null && AuthManager.Instance.IsSignedIn;
        public bool IsAnonymous => AuthManager.Instance == null || AuthManager.Instance.IsGuest;
        public AuthUser CurrentUser => AuthManager.Instance != null ? AuthManager.Instance.CurrentUser : null;

        public void SignInAnonymously(Action<AuthResult> onCompleted)
        {
            var mgr = AuthManager.EnsureInstance();
            if (mgr.IsSignedIn && mgr.CurrentUser != null)
            {
                onCompleted?.Invoke(AuthResult.Ok(mgr.CurrentUser));
                return;
            }
            mgr.SignInAsGuest(onCompleted);
        }

        public void LinkPermanentEmail(string displayName, string email, string password, Action<AuthResult> onCompleted)
        {
            var mgr = AuthManager.EnsureInstance();
            if (mgr.IsSignedIn && mgr.IsGuest)
                mgr.LinkEmailToGuest(displayName, email, password, onCompleted);
            else
                mgr.RegisterWithEmail(displayName, email, password, onCompleted);
        }

        public void SignInWithEmail(string email, string password, Action<AuthResult> onCompleted)
        {
            AuthManager.EnsureInstance().SignInWithEmail(email, password, onCompleted);
        }

        public void SendPasswordReset(string email, Action<AuthResult> onCompleted)
        {
            AuthManager.EnsureInstance().SendPasswordReset(email, onCompleted);
        }

        public void SignOut(Action onCompleted = null)
        {
            AuthManager.EnsureInstance().SignOut(onCompleted);
        }
    }
}
