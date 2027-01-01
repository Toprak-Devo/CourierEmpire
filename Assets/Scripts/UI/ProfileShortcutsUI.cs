using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CourierEmpire.Audio;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Profil panelinin alt kisminda referans gorselle birebir uyumlu 4 adet kompakt
    /// slate-indigo (#4F5D83) kart butonu: Siralamalar, Gunluk, Hesap ve Ayarlar.
    /// Cercevesiz, koyu konturlu buyuk acik buz-mavisi/beyaz ikonlar kutunun ust kenarindan
    /// yukari tasar ve kartin onunde durur.
    /// </summary>
    public static class ProfileShortcutsUI
    {
        private static readonly Color ColCardFill = new Color(0.086f, 0.173f, 0.298f, 0.98f);   // #162C4C (kendi paletimizden koyu lacivert)
        private static readonly Color ColCardBorder = new Color(0.376f, 0.757f, 0.898f, 0.45f); // #60C1E5 yumusak cyan kenarlik
        private static readonly Color ColIconTint = new Color(0.910f, 0.957f, 1.000f, 1.000f);  // #E8F4FF
        private static readonly Color ColDarkOutline = new Color(0.027f, 0.071f, 0.125f, 0.95f);// #071220

        public static void AttachToProfile(GameObject panelProfile, Text txtProfileStats, Button btnOpenSettingsSub)
        {
            if (panelProfile == null) return;
            Transform root = panelProfile.transform;

            Transform oldRow = root.Find("Profile_Shortcuts_Row");
            if (oldRow != null) Object.Destroy(oldRow.gameObject);

            if (btnOpenSettingsSub != null)
                btnOpenSettingsSub.gameObject.SetActive(false);

            GameObject row = new GameObject("Profile_Shortcuts_Row", typeof(RectTransform));
            row.transform.SetParent(root, false);
            RectTransform rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.020f, 0.145f);
            rowRt.anchorMax = new Vector2(0.980f, 0.205f);
            rowRt.offsetMin = Vector2.zero;
            rowRt.offsetMax = Vector2.zero;

            const float gap = 0.015f;
            float w = (1f - gap * 3f) / 4f;

            // 1. Siralamalar
            CreateReferenceCard(
                row.transform, "Btn_Profile_Leaderboard", "Sıralama", "trophy",
                0f, w, () =>
                {
                    AudioManager.Instance?.PlayClick();
                    LeaderboardUI.EnsureInstance()?.OpenLeaderboard();
                });

            // 2. Gunluk
            CreateReferenceCard(
                row.transform, "Btn_Profile_LoginStreak", "Günlük", "gift",
                (w + gap) * 1f, (w + gap) * 1f + w, () =>
                {
                    AudioManager.Instance?.PlayClick();
                    LoginStreakPopupUI.EnsureInstance()?.OpenPopup();
                });

            // 3. Hesap
            CreateReferenceCard(
                row.transform, "Btn_Profile_Account", "Hesap", "users",
                (w + gap) * 2f, (w + gap) * 2f + w, () =>
                {
                    AudioManager.Instance?.PlayClick();
                    AuthModalUI.EnsureInstance()?.OpenAuthModal();
                });

            // 4. Ayarlar
            CreateReferenceCard(
                row.transform, "Btn_Profile_Settings", "Ayarlar", "gear",
                (w + gap) * 3f, 1f, () =>
                {
                    AudioManager.Instance?.PlayClick();
                    if (btnOpenSettingsSub != null && btnOpenSettingsSub.onClick != null)
                        btnOpenSettingsSub.onClick.Invoke();
                });

            RefreshBadges(panelProfile);

            // Basarimlar butonu (Profile_Shortcuts_Row ustunde kompakt hap buton + kirmizi bildirim noktasi)
            Transform oldAch = root.Find("Btn_Profile_Achievements");
            if (oldAch != null) Object.Destroy(oldAch.gameObject);
            Button btnAch = UIStyleHelper.CreateButton(
                root, "Btn_Profile_Achievements", "BAŞARIMLAR & ROZETLER",
                ColCardFill, UIKenneySkin.PillSprite,
                new Vector2(0.020f, 0.222f), new Vector2(0.980f, 0.278f), out Text achLbl, 17, 23);
            Image achBg = btnAch.GetComponent<Image>();
            if (achBg != null) { achBg.type = Image.Type.Sliced; achBg.pixelsPerUnitMultiplier = 1f; }
            Outline achOl = btnAch.gameObject.AddComponent<Outline>();
            achOl.effectColor = ColCardBorder;
            achOl.effectDistance = new Vector2(1.2f, -1.2f);
            if (achLbl != null) { achLbl.color = Color.white; achLbl.font = UITheme.FontBold; }
            btnAch.gameObject.AddComponent<UIButtonFeedback>();
            btnAch.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                AchievementPanelUI.EnsureInstance()?.OpenPanel();
            });
            RefreshBadges(panelProfile);
        }

        private static Button CreateReferenceCard(
            Transform parent, string name, string label, string iconKey,
            float xMin, float xMax, UnityAction onClick)
        {
            Sprite cardSpr = UIKenneySkin.RoundedRectSprite;

            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(xMin, 0f);
            rt.anchorMax = new Vector2(xMax, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = go.GetComponent<Image>();
            bg.sprite = cardSpr;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 1.2f;
            bg.color = ColCardFill;
            bg.raycastTarget = true;

            // Referanstaki ince acik mavi-gri kenarlik ve yumusak alt golge
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = ColCardBorder;
            ol.effectDistance = new Vector2(1.4f, -1.4f);

            Shadow sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.06f, 0.09f, 0.16f, 0.58f);
            sh.effectDistance = new Vector2(0f, -3.5f);

            // Alt yazi: ekstra kalin, buyuk, beyaz, koyu lacivert konturlu (referansla birebir agirlik)
            Text lbl = UIStyleHelper.CreateLabel(
                go.transform, "Label", label,
                20, 30, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.04f), new Vector2(0.98f, 0.58f), UIFontWeight.Bold);
            if (lbl != null)
            {
                if (UITheme.FontBold != null) lbl.font = UITheme.FontBold;
                lbl.color = Color.white;
                lbl.fontStyle = FontStyle.Bold;

                // Beyaz ic kalinlastirma konturu (yazi govdesini ekstra bold gosterir)
                Outline boldStroke = lbl.gameObject.AddComponent<Outline>();
                boldStroke.effectColor = new Color(1f, 1f, 1f, 0.65f);
                boldStroke.effectDistance = new Vector2(0.75f, -0.75f);

                // Dis koyu lacivert kontur ve golge
                Outline txtOut = lbl.gameObject.AddComponent<Outline>();
                txtOut.effectColor = ColDarkOutline;
                txtOut.effectDistance = new Vector2(2.2f, -2.2f);
                Shadow txtSh = lbl.gameObject.AddComponent<Shadow>();
                txtSh.effectColor = new Color(0.05f, 0.08f, 0.15f, 0.80f);
                txtSh.effectDistance = new Vector2(0f, -2.8f);
            }

            // Ust cizginin ortasindan yukari tasan, cercevesiz buyuk acik ikon (kutunun onunde)
            Image ico = UIKenneyIcons.PlaceIcon(
                go.transform, iconKey, ColIconTint,
                new Vector2(0.5f, 0.96f), new Vector2(0.5f, 0.96f), "TopIcon");
            if (ico != null)
            {
                RectTransform irt = ico.rectTransform;
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.anchoredPosition = Vector2.zero;
                irt.sizeDelta = new Vector2(78f, 78f);
                ico.preserveAspect = true;
                ico.raycastTarget = false;

                Outline iOut = ico.gameObject.AddComponent<Outline>();
                iOut.effectColor = ColDarkOutline;
                iOut.effectDistance = new Vector2(1.8f, -1.8f);
                Shadow iSh = ico.gameObject.AddComponent<Shadow>();
                iSh.effectColor = new Color(0.05f, 0.08f, 0.15f, 0.70f);
                iSh.effectDistance = new Vector2(0f, -2.5f);

                ico.transform.SetAsLastSibling();
            }

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            go.AddComponent<UIButtonFeedback>();
            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

        public static void RefreshBadges(GameObject panelProfile)
        {
            if (panelProfile == null) return;
            Transform row = panelProfile.transform.Find("Profile_Shortcuts_Row");
            if (row == null) return;

            bool streakReady = Progression.LoginStreakManager.Instance != null && Progression.LoginStreakManager.Instance.CanClaimToday;

            Transform btnStreak = row.Find("Btn_Profile_LoginStreak");
            if (btnStreak != null) SetMiniRedDot(btnStreak, "MiniRedDot", streakReady);

            bool achReady = Progression.AchievementManager.Instance != null && Progression.AchievementManager.Instance.HasClaimableAchievement;
            Transform btnAch = panelProfile.transform.Find("Btn_Profile_Achievements");
            if (btnAch != null) SetMiniRedDot(btnAch, "MiniRedDot", achReady);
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
                rt.anchoredPosition = new Vector2(-8f, -8f);
                rt.sizeDelta = new Vector2(16f, 16f);

                Image img = dotGo.GetComponent<Image>();
                img.sprite = UIKenneySkin.PillSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = new Color(0.92f, 0.20f, 0.22f, 1f);
                img.raycastTarget = false;
                existing = dotGo.transform;
            }

            existing.gameObject.SetActive(true);
            existing.SetAsLastSibling();
        }
    }
}
