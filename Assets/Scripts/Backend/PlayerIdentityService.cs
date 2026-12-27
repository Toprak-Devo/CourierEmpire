using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CourierEmpire.Backend
{
    /// <summary>
    /// 15 karakterli M-onekli degismez Garagio Player ID ve otomatik M+rakam kullanici adi uretir/dogrular.
    /// Uretim ortami: Cloud Functions initializePlayerProfile ile atomik transaction uzerinden tahsis edilir.
    /// </summary>
    public class PlayerIdentityService
    {
        private const string ALPHABET = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        private static readonly Regex PlayerIdRegex = new Regex("^M[A-Z0-9]{14}$", RegexOptions.Compiled);
        private static readonly Regex UsernameRegex = new Regex("^[A-Za-z0-9_]{4,20}$", RegexOptions.Compiled);

        private const string PREF_PUBLIC_ID = "CE_Backend_PublicId_V1";
        private const string PREF_USERNAME = "CE_Backend_Username_V1";
        private const string PREF_REG_DONE = "CE_Backend_RegDone_V1";

        public string CachedPublicId => PlayerPrefs.GetString(PREF_PUBLIC_ID, string.Empty);
        public string CachedUsername => PlayerPrefs.GetString(PREF_USERNAME, string.Empty);
        public bool CachedRegistrationCompleted => PlayerPrefs.GetInt(PREF_REG_DONE, 0) == 1;

        public static bool IsValidPublicId(string publicId) =>
            !string.IsNullOrEmpty(publicId) && PlayerIdRegex.IsMatch(publicId);

        public static bool IsValidUsername(string username) =>
            !string.IsNullOrWhiteSpace(username) && UsernameRegex.IsMatch(username.Trim());

        public static string NormalizeUsername(string username) =>
            (username ?? string.Empty).Trim().ToLowerInvariant();

        public string GetOrCreateLocalPublicId()
        {
            string existing = CachedPublicId;
            if (IsValidPublicId(existing)) return existing;

            string generated = GeneratePublicId();
            PlayerPrefs.SetString(PREF_PUBLIC_ID, generated);
            PlayerPrefs.Save();
            return generated;
        }

        public string GetOrCreateLocalAutoUsername()
        {
            string existing = CachedUsername;
            if (!string.IsNullOrEmpty(existing)) return existing;

            string generated = GenerateAutoUsername();
            PlayerPrefs.SetString(PREF_USERNAME, generated);
            PlayerPrefs.Save();
            return generated;
        }

        public void CacheIdentity(string publicId, string username, bool registrationCompleted)
        {
            if (IsValidPublicId(publicId))
                PlayerPrefs.SetString(PREF_PUBLIC_ID, publicId);
            if (!string.IsNullOrWhiteSpace(username))
                PlayerPrefs.SetString(PREF_USERNAME, username.Trim());
            PlayerPrefs.SetInt(PREF_REG_DONE, registrationCompleted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private static string GeneratePublicId()
        {
            char[] chars = new char[15];
            chars[0] = 'M';
            byte[] rng = new byte[14];
            using (var provider = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                provider.GetBytes(rng);
            }
            for (int i = 0; i < 14; i++)
                chars[i + 1] = ALPHABET[rng[i] % ALPHABET.Length];
            return new string(chars);
        }

        private static string GenerateAutoUsername()
        {
            byte[] rng = new byte[4];
            using (var provider = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                provider.GetBytes(rng);
            }
            uint val = BitConverter.ToUInt32(rng, 0) % 90000000u + 10000000u;
            return $"M{val}";
        }
    }
}
