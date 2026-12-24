using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Ust HUD (Top_HUD) cercevelerini, ikon rozetlerini ve tipografisini
    /// ModernUIKit (Kenney 9-slice + 2x ikonlar + yumusak golge) standardina yukseltir.
    /// </summary>
    public static class TopBarModernizer
    {
        private static readonly Color ColHudBackdrop = new Color(0.090f, 0.145f, 0.231f, 0.86f);
        private static readonly Color ColGemPurple = new Color(0.545f, 0.275f, 0.900f, 1f);
        private static readonly Color ColGemText = new Color(0.420f, 0.180f, 0.760f, 1f);
        private static readonly Color ColPillWhite = new Color(0.992f, 0.995f, 1.000f, 0.98f);

        public static void ApplyModernStyle(Transform canvasRoot)
        {
            if (canvasRoot == null) return;
            Transform topHud = canvasRoot.Find("Top_HUD");
            if (topHud == null) return;

            EnsureHudBackdrop(topHud);
            StyleProfileButton(topHud.Find("Btn_TopProfile"));
            StyleLevelPill(topHud.Find("Level_Pill"));
            StyleResourcePill(
                topHud.Find("Money_Pill"),
                "Coin_Icon", "coin", ModernPalette.AmberGold,
                "Txt_Money", ModernPalette.TextInk,
                "Btn_AddMoney", ModernPalette.RepairGreen);
            StyleResourcePill(
                topHud.Find("Gem_Pill"),
                "Gem_Icon", "gem", ColGemPurple,
                "Txt_Gems", ColGemText,
                "Btn_AddGems", ModernPalette.UpgradeBlue);
            StyleDailyGiftButton(topHud.Find("Btn_DailyGift"), canvasRoot);
        }

        private static void EnsureHudBackdrop(Transform topHud)
        {
            Transform existing = topHud.Find("TopHUD_ModernFrame");
            if (existing != null) return;

            Sprite frameSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
            Image bg = UIStyleHelper.CreatePanel(
                topHud, "TopHUD_ModernFrame", ColHudBackdrop, frameSpr,
                new Vector2(-0.012f, -0.06f), new Vector2(1.012f, 1.06f), false);
            bg.transform.SetAsFirstSibling();
            ModernUIKit.AddSoftShadow(bg.gameObject, -3f);
        }

        private static void StyleProfileButton(Transform profTr)
        {
            if (profTr == null) return;

            Transform oldChildRing = profTr.Find("ProfileRing");
            if (oldChildRing != null) Object.Destroy(oldChildRing.gameObject);

            Transform parent = profTr.parent;
            RectTransform profRt = profTr.GetComponent<RectTransform>();
            if (parent != null && profRt != null && parent.Find("TopHUD_ProfileRing") == null)
            {
                Sprite ringSpr = UIKenneySkin.ButtonSquare != null ? UIKenneySkin.ButtonSquare : UIKenneySkin.CardSurface;
                Vector2 pad = new Vector2(0.005f, 0.04f);
                Image ring = UIStyleHelper.CreatePanel(
                    parent, "TopHUD_ProfileRing", ModernPalette.PrimaryTeal, ringSpr,
                    profRt.anchorMin - pad, profRt.anchorMax + pad, false);
                ring.transform.SetSiblingIndex(profTr.GetSiblingIndex());
                ModernUIKit.AddSoftShadow(ring.gameObject, -2.5f);
            }

            Image profImg = profTr.GetComponent<Image>();
            if (profImg != null)
            {
                profImg.color = Color.white;
                profImg.preserveAspect = true;
            }

            if (profTr.GetComponent<UIButtonFeedback>() == null)
                profTr.gameObject.AddComponent<UIButtonFeedback>();
        }

        private static void StyleLevelPill(Transform pill)
        {
            if (pill == null) return;
            ApplyPillFrame(pill);

            if (pill.Find("LvlBadge") == null)
            {
                Image chip = UIStyleHelper.CreatePanel(
                    pill, "LvlBadge", ModernPalette.UpgradeBlue, UIKenneySkin.ButtonSquare,
                    new Vector2(0.03f, 0.14f), new Vector2(0.20f, 0.86f), false);
                UIKenneyIcons.PlaceIcon(
                    chip.transform, "trophy", Color.white,
                    new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), "TrophyIco");
            }

            Transform txtLvl = pill.Find("Txt_Level");
            if (txtLvl != null)
            {
                RectTransform rt = txtLvl.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.21f, 0.08f);
                    rt.anchorMax = new Vector2(0.46f, 0.92f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
                StyleTextCrisp(txtLvl, ModernPalette.HeaderNavy, UIFontWeight.Bold);
            }

            Transform xpBar = pill.Find("XP_Bar");
            if (xpBar != null)
            {
                RectTransform rt = xpBar.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.47f, 0.20f);
                    rt.anchorMax = new Vector2(0.95f, 0.80f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
                Image trackImg = xpBar.GetComponent<Image>();
                if (trackImg != null)
                {
                    Sprite trackSpr = UIKenneySkin.BarTrack != null ? UIKenneySkin.BarTrack : UIKenneySkin.ButtonFlat;
                    if (trackSpr != null)
                    {
                        trackImg.sprite = trackSpr;
                        trackImg.type = Image.Type.Sliced;
                    }
                    trackImg.color = ModernPalette.TrackNeutral;
                }

                Slider sl = xpBar.GetComponent<Slider>();
                if (sl != null && sl.fillRect != null)
                {
                    Image fillImg = sl.fillRect.GetComponent<Image>();
                    if (fillImg != null)
                    {
                        if (UIKenneySkin.ButtonFlat != null)
                        {
                            fillImg.sprite = UIKenneySkin.ButtonFlat;
                            fillImg.type = Image.Type.Sliced;
                        }
                        fillImg.color = ModernPalette.PrimaryTeal;
                    }
                }

                StyleTextCrisp(xpBar.Find("Txt_XP"), Color.white, UIFontWeight.SemiBold);
            }
        }

        private static void StyleResourcePill(
            Transform pill,
            string iconChildName,
            string kenneyIconKey,
            Color chipColor,
            string textChildName,
            Color textColor,
            string addBtnName,
            Color addBtnColor)
        {
            if (pill == null) return;
            ApplyPillFrame(pill);

            Transform oldIco = pill.Find(iconChildName);
            if (oldIco != null) oldIco.gameObject.SetActive(false);

            if (pill.Find("IconChip") == null)
            {
                Image chip = UIStyleHelper.CreatePanel(
                    pill, "IconChip", chipColor, UIKenneySkin.ButtonSquare,
                    new Vector2(0.035f, 0.14f), new Vector2(0.245f, 0.86f), false);
                UIKenneyIcons.PlaceIcon(
                    chip.transform, kenneyIconKey, Color.white,
                    new Vector2(0.16f, 0.16f), new Vector2(0.84f, 0.84f), "ResIco");
            }

            StyleTextCrisp(pill.Find(textChildName), textColor, UIFontWeight.Bold);

            Transform addBtn = pill.Find(addBtnName);
            if (addBtn != null)
            {
                Image btnImg = addBtn.GetComponent<Image>();
                if (btnImg != null)
                {
                    Sprite sq = UIKenneySkin.ButtonSquare != null ? UIKenneySkin.ButtonSquare : UIKenneySkin.ButtonDepth;
                    if (sq != null)
                    {
                        btnImg.sprite = sq;
                        btnImg.type = Image.Type.Sliced;
                    }
                    btnImg.color = addBtnColor;
                }
                ModernUIKit.AddSoftShadow(addBtn.gameObject, -1.8f);
                if (addBtn.GetComponent<UIButtonFeedback>() == null)
                    addBtn.gameObject.AddComponent<UIButtonFeedback>();

                Transform plusTxt = addBtn.Find("Plus");
                if (plusTxt != null) plusTxt.gameObject.SetActive(false);

                if (addBtn.Find("PlusIco") == null)
                {
                    UIKenneyIcons.PlaceIcon(
                        addBtn, "plus", Color.white,
                        new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), "PlusIco");
                }
            }
        }

        private static void StyleDailyGiftButton(Transform giftTr, Transform canvasRoot)
        {
            if (giftTr == null) return;

            // Memnuniyet gostergesinin (y: 0.854..0.899) altina tasi -> hicbir zaman cakismaz!
            if (canvasRoot != null && giftTr.parent != canvasRoot)
                giftTr.SetParent(canvasRoot, false);

            RectTransform rt = giftTr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.64f, 0.788f);
                rt.anchorMax = new Vector2(0.98f, 0.842f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            giftTr.SetAsLastSibling();

            Image img = giftTr.GetComponent<Image>();
            if (img != null)
            {
                Sprite btnSpr = UIKenneySkin.ButtonDepth != null ? UIKenneySkin.ButtonDepth : UIKenneySkin.ButtonFlat;
                if (btnSpr != null)
                {
                    img.sprite = btnSpr;
                    img.type = Image.Type.Sliced;
                }
                img.color = ModernPalette.WarningOrange;
            }
            ModernUIKit.AddSoftShadow(giftTr.gameObject, -2.5f);
            if (giftTr.GetComponent<UIButtonFeedback>() == null)
                giftTr.gameObject.AddComponent<UIButtonFeedback>();

            Transform oldIcon = giftTr.Find("Icon");
            if (oldIcon != null)
            {
                RectTransform irt = oldIcon.GetComponent<RectTransform>();
                if (irt != null)
                {
                    irt.anchorMin = new Vector2(0.06f, 0.16f);
                    irt.anchorMax = new Vector2(0.24f, 0.84f);
                    irt.offsetMin = Vector2.zero;
                    irt.offsetMax = Vector2.zero;
                }
                Image oldImg = oldIcon.GetComponent<Image>();
                Sprite giftSpr = UIKenneyIcons.Get("gift");
                if (oldImg != null && giftSpr != null)
                {
                    oldImg.sprite = giftSpr;
                    oldImg.color = Color.white;
                    oldImg.type = Image.Type.Simple;
                    oldImg.preserveAspect = true;
                }
            }

            Transform lblTr = giftTr.Find("Lbl");
            if (lblTr != null)
            {
                RectTransform lrt = lblTr.GetComponent<RectTransform>();
                if (lrt != null)
                {
                    lrt.anchorMin = new Vector2(0.25f, 0.06f);
                    lrt.anchorMax = new Vector2(0.95f, 0.94f);
                    lrt.offsetMin = Vector2.zero;
                    lrt.offsetMax = Vector2.zero;
                }
                Text t = lblTr.GetComponent<Text>();
                if (t != null)
                {
                    Font f = UITheme.GetFont(UIFontWeight.Bold);
                    if (f != null) t.font = f;
                    t.color = Color.white;
                    t.alignment = TextAnchor.MiddleCenter;
                    t.resizeTextForBestFit = false;
                    t.fontSize = 24;
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                    t.verticalOverflow = VerticalWrapMode.Overflow;
                    Outline ol = t.GetComponent<Outline>();
                    if (ol != null) ol.enabled = false;
                }
            }
        }

        private static void ApplyPillFrame(Transform pill)
        {
            Image img = pill.GetComponent<Image>();
            if (img != null)
            {
                Sprite cardSpr = UIKenneySkin.CardOutline != null ? UIKenneySkin.CardOutline : UIKenneySkin.CardSurface;
                if (cardSpr != null)
                {
                    img.sprite = cardSpr;
                    img.type = Image.Type.Sliced;
                }
                img.color = ColPillWhite;
            }
            ModernUIKit.AddSoftShadow(pill.gameObject, -2.5f);
        }

        private static void StyleTextCrisp(Transform txtTr, Color col, UIFontWeight weight)
        {
            if (txtTr == null) return;
            Text t = txtTr.GetComponent<Text>();
            if (t == null) return;
            Font f = UITheme.GetFont(weight);
            if (f != null) t.font = f;
            t.color = col;
        }
    }
}
