using System;

namespace CourierEmpire.Auth
{
    [Serializable]
    public class AuthUser
    {
        public string UserId = string.Empty;
        public string DisplayName = "Misafir Kurye";
        public string Email = string.Empty;
        public bool IsGuest = true;
    }

    public struct AuthResult
    {
        public bool Success;
        public AuthUser User;
        public string ErrorMessage;

        public static AuthResult Ok(AuthUser user) => new AuthResult
        {
            Success = true,
            User = user,
            ErrorMessage = string.Empty
        };

        public static AuthResult Fail(string message) => new AuthResult
        {
            Success = false,
            User = null,
            ErrorMessage = message ?? "İşlem başarısız."
        };
    }

    public interface IAuthService
    {
        string ProviderLabel { get; }
        bool IsSignedIn { get; }
        AuthUser CurrentUser { get; }

        void Initialize(Action<AuthResult> onCompleted);
        void SignInAsGuest(Action<AuthResult> onCompleted);
        void SignInWithEmail(string email, string password, Action<AuthResult> onCompleted);
        void RegisterWithEmail(string displayName, string email, string password, Action<AuthResult> onCompleted);
        void LinkEmailToGuest(string displayName, string email, string password, Action<AuthResult> onCompleted);
        void SendPasswordReset(string email, Action<AuthResult> onCompleted);
        void SignOut(Action onCompleted);
    }
}
