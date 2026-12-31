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
                new Vector2(0f, 0f), new Vector2(0.32f, 1f),
                out _, "trophy", true, 11, 15);
            btnLeaderboard.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                LeaderboardUI.EnsureInstance()?.OpenLeaderboard();
            });

            Button btnStreak = ModernUIKit.CreateModernButton(
                row.transform, "Btn_Profile_LoginStreak", "SERİ",
                ModernButtonVariant.Repair,
                new Vector2(0.34f, 0f), new Vector2(0.66f, 1f),
                out _, "gift", true, 11, 15);
            btnStreak.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                LoginStreakPopupUI.EnsureInstance()?.OpenPopup();
            });

            Button btnAccount = ModernUIKit.CreateModernButton(
                row.transform, "Btn_Profile_Account", "HESAP",
                ModernButtonVariant.Secondary,
                new Vector2(0.68f, 0f), new Vector2(1f, 1f),
                out Text accLbl, "users", true, 12, 16);
            Image accBg = btnAccount.GetComponent<Image>();
            if (accBg != null) { accBg.sprite = UIKenneySkin.RoundedRectSprite; accBg.type = Image.Type.Sliced; accBg.color = new Color(0.243f, 0.365f, 0.510f, 1f); }
            if (accLbl != null) { accLbl.color = Color.white; accLbl.font = UITheme.FontBold; accLbl.fontStyle = FontStyle.Bold; }
            btnAccount.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                AuthModalUI.EnsureInstance()?.OpenAuthModal();
            });

            RefreshBadges(panelProfile);
        }

        public static void RefreshBadges(GameObject panelProfile)
        {
            if (panelProfile == null) return;
            Transform row = panelProfile.transform.Find("Profile_Shortcuts_Row");
            if (row == null) return;

            bool streakReady = Progression.LoginStreakManager.Instance != null && Progression.LoginStreakManager.Instance.CanClaimToday;

            Transform btnStreak = row.Find("Btn_Profile_LoginStreak");
            if (btnStreak != null) SetMiniRedDot(btnStreak, "MiniRedDot", streakReady);
        }

        public static void SetMiniRedDot(Transform parent, string dotName, bool show)
        {
            if (parent == null) return;
            Transform existing = parent.Find(dotName);
            if (!show)
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }

            if (existing == null)
            {
                GameObject dotGo = new GameObject(dotName, typeof(RectTransform), typeof(Image));
                dotGo.transform.SetParent(parent, false);
                RectTransform rt = dotGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-4f, -4f);
                rt.sizeDelta = new Vector2(16f, 16f);

                Image img = dotGo.GetComponent<Image>();
                Sprite flat = UIKenneySkin.ButtonFlat;
                if (flat != null)
                {
                    img.sprite = flat;
                    img.type = Image.Type.Sliced;
                    img.pixelsPerUnitMultiplier = 2.6f;
                }
                img.color = new Color(0.92f, 0.20f, 0.22f, 1f);
                img.raycastTarget = false;
                existing = dotGo.transform;
            }

            existing.gameObject.SetActive(true);
            existing.SetAsLastSibling();
        }
    }
}
