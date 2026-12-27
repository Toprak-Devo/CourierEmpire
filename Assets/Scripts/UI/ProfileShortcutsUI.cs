using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Profil paneline Sehir Siralamasi ve 7 Gunluk Giris Serisi kisayol butonlarini ekler.
    /// </summary>
    public static class ProfileShortcutsUI
    {
        public static void AttachToProfile(GameObject panelProfile, Text txtProfileStats, Button btnOpenSettingsSub)
        {
            if (panelProfile == null) return;
            Transform root = panelProfile.transform;
            if (root.Find("Profile_Shortcuts_Row") != null) return;

            float yMin = 0.15f;
            float yMax = 0.24f;

            if (btnOpenSettingsSub != null)
            {
                RectTransform settingsRt = btnOpenSettingsSub.GetComponent<RectTransform>();
                if (settingsRt != null && settingsRt.anchorMax.y > 0f && settingsRt.anchorMax.y < 0.45f)
                {
                    yMin = Mathf.Clamp(settingsRt.anchorMax.y + 0.02f, 0.12f, 0.36f);
                    yMax = yMin + 0.085f;
                }
            }

            if (txtProfileStats != null)
            {
                RectTransform statsRt = txtProfileStats.GetComponent<RectTransform>();
                if (statsRt != null && statsRt.anchorMin.y < yMax + 0.015f)
                    statsRt.anchorMin = new Vector2(statsRt.anchorMin.x, Mathf.Min(yMax + 0.015f, statsRt.anchorMax.y - 0.12f));
            }

            GameObject row = new GameObject("Profile_Shortcuts_Row", typeof(RectTransform));
            row.transform.SetParent(root, false);
            RectTransform rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.06f, yMin);
            rowRt.anchorMax = new Vector2(0.94f, yMax);
            rowRt.offsetMin = Vector2.zero;
            rowRt.offsetMax = Vector2.zero;

            Button btnLeaderboard = ModernUIKit.CreateModernButton(
                row.transform, "Btn_Profile_Leaderboard", "SIRALAMA",
                ModernButtonVariant.Upgrade,
                new Vector2(0f, 0f), new Vector2(0.235f, 1f),
                out _, "trophy", true, 10, 13);
            btnLeaderboard.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                LeaderboardUI.EnsureInstance()?.OpenLeaderboard();
            });

            Button btnStreak = ModernUIKit.CreateModernButton(
                row.transform, "Btn_Profile_LoginStreak", "SERİ",
                ModernButtonVariant.Repair,
                new Vector2(0.255f, 0f), new Vector2(0.49f, 1f),
                out _, "gift", true, 10, 13);
            btnStreak.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                LoginStreakPopupUI.EnsureInstance()?.OpenPopup();
            });

            Button btnCorporate = ModernUIKit.CreateModernButton(
                row.transform, "Btn_Profile_Corporate", "KURUMSAL",
                ModernButtonVariant.Primary,
                new Vector2(0.51f, 0f), new Vector2(0.745f, 1f),
                out _, "briefcase", true, 10, 13);
            btnCorporate.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                CorporateContractUI.EnsureInstance()?.OpenContracts();
            });

            Button btnAccount = ModernUIKit.CreateModernButton(
                row.transform, "Btn_Profile_Account", "HESAP",
                ModernButtonVariant.Secondary,
                new Vector2(0.765f, 0f), new Vector2(1f, 1f),
                out _, "profile", true, 10, 13);
            btnAccount.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                AuthModalUI.EnsureInstance()?.OpenAuthModal();
            });
        }
    }
}
