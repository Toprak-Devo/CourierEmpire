#if FIREBASE_AUTH_ENABLED
using System;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;

namespace CourierEmpire.Auth
{
    /// <summary>
    /// Firebase Unity Auth SDK baglandiginda (FIREBASE_AUTH_ENABLED define) aktif olur.
    /// </summary>
    public class FirebaseAuthService : IAuthService
    {
        private FirebaseAuth _auth;

        public string ProviderLabel => "Firebase Bulut";
        public bool IsSignedIn => _auth != null && _auth.CurrentUser != null;
        public AuthUser CurrentUser => MapUser(_auth != null ? _auth.CurrentUser : null);

        public void Initialize(Action<AuthResult> onCompleted)
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.Result != DependencyStatus.Available)
                {
                    onCompleted?.Invoke(AuthResult.Fail($"Firebase hazır değil: {task.Result}"));
                    return;
                }
                _auth = FirebaseAuth.DefaultInstance;
                if (_auth.CurrentUser != null)
                {
                    onCompleted?.Invoke(AuthResult.Ok(MapUser(_auth.CurrentUser)));
                    return;
                }
                SignInAsGuest(onCompleted);
            });
        }

        public void SignInAsGuest(Action<AuthResult> onCompleted)
        {
            if (_auth == null) { onCompleted?.Invoke(AuthResult.Fail("Firebase bağlantısı yok.")); return; }
            _auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    onCompleted?.Invoke(AuthResult.Fail("Misafir girişi başarısız."));
                    return;
                }
                onCompleted?.Invoke(AuthResult.Ok(MapUser(task.Result.User)));
            });
        }

        public void SignInWithEmail(string email, string password, Action<AuthResult> onCompleted)
        {
            if (!LocalFallbackAuthService.ValidateEmailPassword(email, password, out string err))
            {
                onCompleted?.Invoke(AuthResult.Fail(err));
                return;
            }
            if (_auth == null) { onCompleted?.Invoke(AuthResult.Fail("Firebase bağlantısı yok.")); return; }
            _auth.SignInWithEmailAndPasswordAsync(email.Trim(), password).ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    onCompleted?.Invoke(AuthResult.Fail("E-posta veya şifre hatalı."));
                    return;
                }
                onCompleted?.Invoke(AuthResult.Ok(MapUser(task.Result.User)));
            });
        }

        public void RegisterWithEmail(string displayName, string email, string password, Action<AuthResult> onCompleted)
        {
            if (!LocalFallbackAuthService.ValidateEmailPassword(email, password, out string err))
            {
                onCompleted?.Invoke(AuthResult.Fail(err));
                return;
            }
            if (_auth == null) { onCompleted?.Invoke(AuthResult.Fail("Firebase bağlantısı yok.")); return; }
            _auth.CreateUserWithEmailAndPasswordAsync(email.Trim(), password).ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    onCompleted?.Invoke(AuthResult.Fail("Kayıt oluşturulamadı. E-posta kullanımda olabilir."));
                    return;
                }
                FirebaseUser user = task.Result.User;
                if (!string.IsNullOrWhiteSpace(displayName))
                {
                    user.UpdateUserProfileAsync(new UserProfile { DisplayName = displayName.Trim() })
                        .ContinueWithOnMainThread(_ => onCompleted?.Invoke(AuthResult.Ok(MapUser(user))));
                }
                else
                {
                    onCompleted?.Invoke(AuthResult.Ok(MapUser(user)));
                }
            });
        }

        public void LinkEmailToGuest(string displayName, string email, string password, Action<AuthResult> onCompleted)
        {
            if (_auth == null || _auth.CurrentUser == null)
            {
                RegisterWithEmail(displayName, email, password, onCompleted);
                return;
            }
            if (!LocalFallbackAuthService.ValidateEmailPassword(email, password, out string err))
            {
                onCompleted?.Invoke(AuthResult.Fail(err));
                return;
            }
            Credential cred = EmailAuthProvider.GetCredential(email.Trim(), password);
            _auth.CurrentUser.LinkWithCredentialAsync(cred).ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    onCompleted?.Invoke(AuthResult.Fail("Hesap bağlanamadı. E-posta zaten kayıtlı olabilir."));
                    return;
                }
                FirebaseUser user = task.Result.User;
                if (!string.IsNullOrWhiteSpace(displayName))
                {
                    user.UpdateUserProfileAsync(new UserProfile { DisplayName = displayName.Trim() })
                        .ContinueWithOnMainThread(_ => onCompleted?.Invoke(AuthResult.Ok(MapUser(user))));
                }
                else
                {
                    onCompleted?.Invoke(AuthResult.Ok(MapUser(user)));
                }
            });
        }

        public void SendPasswordReset(string email, Action<AuthResult> onCompleted)
        {
            if (_auth == null) { onCompleted?.Invoke(AuthResult.Fail("Firebase bağlantısı yok.")); return; }
            _auth.SendPasswordResetEmailAsync(email.Trim()).ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                    onCompleted?.Invoke(AuthResult.Fail("Şifre sıfırlama e-postası gönderilemedi."));
                else
                    onCompleted?.Invoke(AuthResult.Ok(CurrentUser));
            });
        }

        public void SignOut(Action onCompleted)
        {
            _auth?.SignOut();
            onCompleted?.Invoke();
        }

        private static AuthUser MapUser(FirebaseUser u)
        {
            if (u == null) return null;
            return new AuthUser
            {
                UserId = u.UserId,
                DisplayName = string.IsNullOrEmpty(u.DisplayName) ? (u.IsAnonymous ? "Misafir Kurye" : "Kurye") : u.DisplayName,
                Email = u.Email ?? string.Empty,
                IsGuest = u.IsAnonymous
            };
        }
    }
}
#endif
