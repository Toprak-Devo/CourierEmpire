using System;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// Firebase Auth, Firestore ve Cloud Functions hatalarini kullanici dostu mesajlara cevirir.
    /// </summary>
    public static class FirebaseErrorHandler
    {
        public static string MapErrorMessage(Exception ex, string fallback = "Bağlantı hatası oluştu. Lütfen tekrar deneyin.")
        {
            if (ex == null) return fallback;
            string raw = ex.Message ?? string.Empty;
            string lower = raw.ToLowerInvariant();

            if (lower.Contains("already-exists") || lower.Contains("email-already-in-use") || lower.Contains("already in use"))
                return "Bu e-posta adresi veya kullanıcı adı zaten kullanımda.";
            if (lower.Contains("wrong-password") || lower.Contains("invalid-credential") || lower.Contains("user-not-found"))
                return "E-posta veya şifre hatalı.";
            if (lower.Contains("network") || lower.Contains("unavailable") || lower.Contains("timeout"))
                return "İnternet bağlantınızı kontrol edip tekrar deneyin.";
            if (lower.Contains("permission-denied"))
                return "Bu işlem için yetkiniz bulunmuyor.";
            if (lower.Contains("please register your account"))
                return "Please register your account to unlock username customization.";
            if (lower.Contains("weak-password"))
                return "Şifre en az 6 karakter olmalıdır.";
            if (lower.Contains("invalid-email"))
                return "Geçerli bir e-posta adresi girin.";
            if (lower.Contains("unauthenticated"))
                return "Oturum süresi doldu. Lütfen tekrar giriş yapın.";

            return fallback;
        }
    }
}
