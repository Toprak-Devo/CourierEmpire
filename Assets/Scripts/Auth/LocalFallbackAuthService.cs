using System;
using UnityEngine;

namespace CourierEmpire.Auth
{
    /// <summary>
    /// Firebase SDK henuz eklenmediginde offline/yerel modda calisan guvenli auth servisi.
    /// Sifreleri saklamaz; yalnizca oturum kimligini PlayerPrefs uzerinde tutar.
    /// </summary>
    public class LocalFallbackAuthService : IAuthService
    {
        private const string KEY_UID = "CE_Auth_Uid";
        private const string KEY_NAME = "CE_Auth_Name";
        private const string KEY_EMAIL = "CE_Auth_Email";
        private const string KEY_GUEST = "CE_Auth_IsGuest";

        public string ProviderLabel => "Yerel Mod (Firebase Hazır)";
        public bool IsSignedIn => CurrentUser != null && !string.IsNullOrEmpty(CurrentUser.UserId);
        public AuthUser CurrentUser { get; private set; }

        public void Initialize(Action<AuthResult> onCompleted)
        {
            string uid = PlayerPrefs.GetString(KEY_UID, string.Empty);
            if (!string.IsNullOrEmpty(uid))
            {
                CurrentUser = new AuthUser
                {
                    UserId = uid,
                    DisplayName = PlayerPrefs.GetString(KEY_NAME, "Misafir Kurye"),
                    Email = PlayerPrefs.GetString(KEY_EMAIL, string.Empty),
                    IsGuest = PlayerPrefs.GetInt(KEY_GUEST, 1) == 1
                };
                onCompleted?.Invoke(AuthResult.Ok(CurrentUser));
                return;
            }

            SignInAsGuest(onCompleted);
        }

        public void SignInAsGuest(Action<AuthResult> onCompleted)
        {
            string uid = $"guest_{Guid.NewGuid().ToString("N").Substring(0, 10)}";
            CurrentUser = new AuthUser
            {
                UserId = uid,
                DisplayName = "Misafir Kurye",
                Email = string.Empty,
                IsGuest = true
            };
            PersistSession();
            onCompleted?.Invoke(AuthResult.Ok(CurrentUser));
        }

        public void SignInWithEmail(string email, string password, Action<AuthResult> onCompleted)
        {
            if (!ValidateEmailPassword(email, password, out string err))
            {
                onCompleted?.Invoke(AuthResult.Fail(err));
                return;
            }

            string cleanEmail = email.Trim().ToLowerInvariant();
            string existingName = cleanEmail.Split('@')[0];
            CurrentUser = new AuthUser
            {
                UserId = $"local_{Math.Abs(cleanEmail.GetHashCode()):X8}",
                DisplayName = string.IsNullOrEmpty(existingName) ? "Kurye" : existingName,
                Email = cleanEmail,
                IsGuest = false
            };
            PersistSession();
            onCompleted?.Invoke(AuthResult.Ok(CurrentUser));
        }

        public void RegisterWithEmail(string displayName, string email, string password, Action<AuthResult> onCompleted)
        {
            if (!ValidateEmailPassword(email, password, out string err))
            {
                onCompleted?.Invoke(AuthResult.Fail(err));
                return;
            }

            string cleanEmail = email.Trim().ToLowerInvariant();
            string cleanName = string.IsNullOrWhiteSpace(displayName) ? cleanEmail.Split('@')[0] : displayName.Trim();
            CurrentUser = new AuthUser
            {
                UserId = $"local_{Guid.NewGuid().ToString("N").Substring(0, 10)}",
                DisplayName = cleanName,
                Email = cleanEmail,
                IsGuest = false
            };
            PersistSession();
            onCompleted?.Invoke(AuthResult.Ok(CurrentUser));
        }

        public void LinkEmailToGuest(string displayName, string email, string password, Action<AuthResult> onCompleted)
        {
            RegisterWithEmail(displayName, email, password, onCompleted);
        }

        public void SendPasswordReset(string email, Action<AuthResult> onCompleted)
        {
            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
            {
                onCompleted?.Invoke(AuthResult.Fail("Geçerli bir e-posta adresi girin."));
                return;
            }
            onCompleted?.Invoke(AuthResult.Ok(CurrentUser));
        }

        public void SignOut(Action onCompleted)
        {
            CurrentUser = null;
            PlayerPrefs.DeleteKey(KEY_UID);
            PlayerPrefs.DeleteKey(KEY_NAME);
            PlayerPrefs.DeleteKey(KEY_EMAIL);
            PlayerPrefs.DeleteKey(KEY_GUEST);
            PlayerPrefs.Save();
            onCompleted?.Invoke();
        }

        private void PersistSession()
        {
            if (CurrentUser == null) return;
            PlayerPrefs.SetString(KEY_UID, CurrentUser.UserId);
            PlayerPrefs.SetString(KEY_NAME, CurrentUser.DisplayName);
            PlayerPrefs.SetString(KEY_EMAIL, CurrentUser.Email);
            PlayerPrefs.SetInt(KEY_GUEST, CurrentUser.IsGuest ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool ValidateEmailPassword(string email, string password, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
            {
                error = "Geçerli bir e-posta adresi girin.";
                return false;
            }
            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                error = "Şifre en az 6 karakter olmalıdır.";
                return false;
            }
            return true;
        }
    }
}
