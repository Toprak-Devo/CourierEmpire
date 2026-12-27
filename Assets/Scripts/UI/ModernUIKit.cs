using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    public enum ModernButtonVariant
    {
        Primary = 0,   // Turkuaz / Ana islem
        Upgrade = 1,   // Mavi / Yukseltme
        Repair = 2,    // Yesil / Tamir & Onay
        Secondary = 3, // Acik gri / Ikincil islem
        Danger = 4,    // Kirmizi / Tehlikeli islem
        Disabled = 5   // Pasif
    }

    /// <summary>
    /// Sirket Yonetimi ve Tamir Atolyesi icin ortak modern mobil tycoon renk paleti.
    /// </summary>
    public static class ModernPalette
    {
        // Classic Material Blue + Deep Ocean + Cyber Cyan + Muted Slate birlesik mavi tema
        public static readonly Color HeaderNavy = new Color(0.075f, 0.106f, 0.169f, 1f);      // #131B2B Deep Ocean
        public static readonly Color HeaderNavyMid = new Color(0.051f, 0.278f, 0.631f, 1f);   // #0D47A1 Classic Material Blue
        public static readonly Color PrimaryTeal = new Color(0.000f, 0.353f, 0.612f, 1f);     // #005A9C Cyber Blue
        public static readonly Color UpgradeBlue = new Color(0.129f, 0.588f, 0.953f, 1f);     // #2196F3 Material Blue
        public static readonly Color RepairGreen = new Color(0.145f, 0.675f, 0.455f, 1f);     // #25AC74 Uyumlu Yesil
        public static readonly Color WarningOrange = new Color(0.949f, 0.463f, 0.369f, 1f);   // #F2765E Warm Accent CTA
        public static readonly Color AmberGold = new Color(0.961f, 0.722f, 0.180f, 1f);       // #F5B82E Itibar Altin
        public static readonly Color DangerRed = new Color(0.890f, 0.235f, 0.265f, 1f);       // #E33C44 Kirmizi
        public static readonly Color SecondaryGray = new Color(0.192f, 0.357f, 0.549f, 1f);   // #315B8C Muted Slate
        public static readonly Color DisabledGray = new Color(0.184f, 0.290f, 0.388f, 0.85f); // #2F4A63 Pasif Mavi

        public static readonly Color SurfaceBg = new Color(0.106f, 0.212f, 0.365f, 1f);       // #1B365D Ana Menu Mavi Zemin
        public static readonly Color CardWhite = new Color(0.184f, 0.290f, 0.388f, 1f);       // #2F4A63 Kart Yuzeyi
        public static readonly Color CardSoft = new Color(0.192f, 0.357f, 0.549f, 1f);        // #315B8C Muted Slate Kart
        public static readonly Color CardMint = new Color(0.125f, 0.360f, 0.440f, 1f);        // Koyu Cyan/Ocean Kart
        public static readonly Color CardWarm = new Color(0.245f, 0.290f, 0.420f, 1f);        // Slate Vurgu Kart
        public static readonly Color TrackNeutral = new Color(0.075f, 0.106f, 0.169f, 0.92f); // #131B2B Bar Izi
        public static readonly Color BorderSubtle = new Color(0.376f, 0.757f, 0.898f, 0.35f); // #60C1E5 Ince Cyan Kenarlik
        public static readonly Color ShadowSoft = new Color(0.039f, 0.067f, 0.118f, 0.38f);   // Yumusak Koyu Golge

        public static readonly Color TextInk = new Color(1.000f, 1.000f, 1.000f, 1f);         // #FFFFFF Beyaz Yazi
        public static readonly Color TextMuted = new Color(0.812f, 0.918f, 0.878f, 1f);       // #CFEAE0 Acik Fog/Mavi
    }

    public struct ModernProgressBarHandle
    {
        public RectTransform FillRect;
        public Image FillImage;
        public Text PercentLabel;
    }

    public struct ModernStatCardHandle
    {
        public GameObject Root;
        public Text ValueLabel;
        public Image AccentIcon;
    }

    /// <summary>
    /// Modern mobil tycoon arayuzu icin 10 ortak bilesen:
    /// ModernHeader, ModernButton, ModernCard, ModernProgressBar, NotificationCard,
    /// CountdownBadge, StatCard, VehicleCard, StatusBadge, EmptyState.
    /// </summary>
    public static class ModernUIKit
    {
        public static Shadow AddSoftShadow(GameObject go, float offsetY = -3f)
        {
            if (go == null) return null;
            Shadow sh = go.GetComponent<Shadow>();
            if (sh == null) sh = go.AddComponent<Shadow>();
            sh.effectColor = ModernPalette.ShadowSoft;
            sh.effectDistance = new Vector2(0f, offsetY);
            return sh;
        }

        // 1. ModernHeader
        public static Image CreateModernHeader(
            Transform parent,
            string title,
            string subtitle,
            string iconKey,
            Sprite closeIconSprite,
            UnityAction onClose,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            Sprite hdrSpr = UIKenneySkin.ButtonFlat;
            Image hdr = UIStyleHelper.CreatePanel(parent, "ModernHeader", ModernPalette.HeaderNavy, hdrSpr, anchorMin, anchorMax, false);
            AddSoftShadow(hdr.gameObject, -3f);

            Image iconChip = UIStyleHelper.CreatePanel(
                hdr.transform, "IconChip", ModernPalette.HeaderNavyMid, UIKenneySkin.ButtonSquare,
                new Vector2(0.025f, 0.14f), new Vector2(0.125f, 0.86f), false);
            UIKenneyIcons.PlaceIcon(iconChip.transform, iconKey, Color.white, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), "HdrIco");

            bool hasSub = !string.IsNullOrEmpty(subtitle);
            UIStyleHelper.CreateLabel(
                hdr.transform, "Title", title,
                22, 29, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.145f, hasSub ? 0.44f : 0.08f), new Vector2(0.84f, 0.92f));

            if (hasSub)
            {
                UIStyleHelper.CreateLabel(
                    hdr.transform, "Sub", subtitle,
                    14, 18, new Color(0.76f, 0.85f, 0.95f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.145f, 0.08f), new Vector2(0.84f, 0.45f));
            }

            Button closeBtn = UIStyleHelper.CreateIconButton(
                hdr.transform, "BtnClose", ModernPalette.DangerRed, UIKenneySkin.ButtonSquare, closeIconSprite,
                new Vector2(0.86f, 0.15f), new Vector2(0.975f, 0.85f), 0.24f);
            if (onClose != null) closeBtn.onClick.AddListener(onClose);

            return hdr;
        }

        // 2. ModernButton (standart dikdortgen, golgeli, basma animasyonlu, ikon+metin hizali)
        public static Button CreateModernButton(
            Transform parent,
            string name,
            string label,
            ModernButtonVariant variant,
            Vector2 anchorMin,
            Vector2 anchorMax,
            out Text labelText,
            string iconKey = null,
            bool interactable = true,
            int minFont = 15,
            int maxFont = 20)
        {
            GetButtonColors(variant, out Color bg, out Color fg);
            Sprite spr = (variant == ModernButtonVariant.Primary || variant == ModernButtonVariant.Upgrade || variant == ModernButtonVariant.Repair)
                ? UIKenneySkin.ButtonDepth
                : UIKenneySkin.ButtonFlat;

            Image img = UIStyleHelper.CreatePanel(parent, name, bg, spr, anchorMin, anchorMax, true);
            if (interactable && variant != ModernButtonVariant.Disabled)
                AddSoftShadow(img.gameObject, -2.5f);

            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.interactable = interactable;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.95f, 0.96f, 0.98f, 1f);
            cb.pressedColor = new Color(0.84f, 0.86f, 0.89f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.90f, 0.92f, 0.94f, 1f);
            btn.colors = cb;

            img.gameObject.AddComponent<UIButtonFeedback>();
            labelText = UIStyleHelper.CreateLabel(
                img.transform, "Lbl", label, minFont, maxFont,
                fg, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f), UIFontWeight.SemiBold);

            if (!string.IsNullOrEmpty(iconKey))
            {
                UIKenneyIcons.AttachLeftIconToButton(btn, labelText, iconKey, fg, 0.21f, 0.22f);
            }

            return btn;
        }

        public static void GetButtonColors(ModernButtonVariant variant, out Color bg, out Color fg)
        {
            switch (variant)
            {
                case ModernButtonVariant.Primary:
                    bg = ModernPalette.PrimaryTeal;
                    fg = Color.white;
                    break;
                case ModernButtonVariant.Upgrade:
                    bg = ModernPalette.UpgradeBlue;
                    fg = Color.white;
                    break;
                case ModernButtonVariant.Repair:
                    bg = ModernPalette.RepairGreen;
                    fg = Color.white;
                    break;
                case ModernButtonVariant.Danger:
                    bg = ModernPalette.DangerRed;
                    fg = Color.white;
                    break;
                case ModernButtonVariant.Secondary:
                    bg = ModernPalette.SecondaryGray;
                    fg = ModernPalette.TextInk;
                    break;
                default:
                    bg = ModernPalette.DisabledGray;
                    fg = ModernPalette.TextMuted;
                    break;
            }
        }

        // 3. ModernCard (Scroll icerigi icin standart golgeli & kenarlikli kart)
        public static GameObject CreateModernCard(Transform scrollContent, string name, float yTop, float height, Color bgColor)
        {
            Sprite cardSpr = UIKenneySkin.CardOutline != null ? UIKenneySkin.CardOutline : UIKenneySkin.CardSurface;
            Image img = UIStyleHelper.CreatePanel(
                scrollContent, name, bgColor, cardSpr,
                new Vector2(0f, 1f), new Vector2(1f, 1f), false);
            AddSoftShadow(img.gameObject, -3f);

            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.015f, 1f);
            rt.anchorMax = new Vector2(0.985f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yTop);
            rt.sizeDelta = new Vector2(0f, height);
            return img.gameObject;
        }

        // 4. ModernProgressBar (yuvarlatilmis track + hafif parlaklik seritli doluluk + yuzde)
        public static ModernProgressBarHandle CreateModernProgressBar(
            Transform parent,
            string name,
            float initialRatio,
            Color fillColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            bool showPercentInside = false)
        {
            Sprite trackSpr = UIKenneySkin.BarTrack != null ? UIKenneySkin.BarTrack : UIKenneySkin.ButtonFlat;
            Sprite fillSpr = UIKenneySkin.ButtonFlat;

            Image track = UIStyleHelper.CreatePanel(parent, name, ModernPalette.TrackNeutral, trackSpr, anchorMin, anchorMax, false);
            float clamped = Mathf.Clamp01(initialRatio);

            Image fill = UIStyleHelper.CreatePanel(track.transform, "Fill", fillColor, fillSpr, Vector2.zero, new Vector2(clamped, 1f), false);
            // Hafif gradient / ust parlaklik efekti (mobil performans dostu)
            UIStyleHelper.CreatePanel(
                fill.transform, "TopSheen", new Color(1f, 1f, 1f, 0.22f), null,
                new Vector2(0f, 0.55f), new Vector2(1f, 0.94f), false);

            Text pct = null;
            if (showPercentInside)
            {
                pct = UIStyleHelper.CreateLabel(
                    track.transform, "Pct", $"%{clamped * 100f:0}",
                    13, 16, ModernPalette.TextInk, TextAnchor.MiddleCenter,
                    new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            }

            return new ModernProgressBarHandle
            {
                FillRect = fill.rectTransform,
                FillImage = fill,
                PercentLabel = pct
            };
        }

        // 5. StatusBadge (tam yuvarlak / kapsul durum rozeti)
        public static Image CreateStatusBadge(
            Transform parent,
            string name,
            string text,
            Color bgColor,
            Color textColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            out Text badgeText,
            int minFont = 13,
            int maxFont = 17)
        {
            Image pill = UIStyleHelper.CreatePanel(parent, name, bgColor, UIKenneySkin.ButtonFlat, anchorMin, anchorMax, false);
            badgeText = UIStyleHelper.CreateLabel(
                pill.transform, "Txt", text, minFont, maxFont, textColor,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));
            return pill;
        }

        // 6. CountdownBadge (sure azaldikca otomatik turuncu/kirmizi donusen zaman etiketi)
        public static Image CreateCountdownBadge(
            Transform parent,
            string name,
            float remainingSeconds,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            Color col = remainingSeconds <= 10f
                ? ModernPalette.DangerRed
                : (remainingSeconds <= 25f ? ModernPalette.WarningOrange : ModernPalette.UpgradeBlue);

            Image pill = UIStyleHelper.CreatePanel(parent, name, col, UIKenneySkin.ButtonFlat, anchorMin, anchorMax, false);
            UIKenneyIcons.PlaceIcon(pill.transform, "fast", Color.white, new Vector2(0.08f, 0.18f), new Vector2(0.30f, 0.82f), "TimeIco");
            int sec = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
            string txt = sec >= 60 ? $"{sec / 60}d {sec % 60:00}s" : $"{sec} sn";
            UIStyleHelper.CreateLabel(
                pill.transform, "TimeTxt", txt, 14, 18, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.30f, 0.06f), new Vector2(0.94f, 0.94f));
            return pill;
        }

        // 7. StatCard (ust KPI kutusu: ikon + kucuk baslik + buyuk deger)
        public static ModernStatCardHandle CreateStatCard(
            Transform parent,
            string name,
            string label,
            string initialValue,
            string iconKey,
            Color accentColor,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            Image card = UIStyleHelper.CreatePanel(parent, name, ModernPalette.CardWhite, UIKenneySkin.CardOutline, anchorMin, anchorMax, false);
            AddSoftShadow(card.gameObject, -2f);

            Image icoBg = UIStyleHelper.CreatePanel(
                card.transform, "IcoBg", accentColor, UIKenneySkin.ButtonSquare,
                new Vector2(0.04f, 0.18f), new Vector2(0.24f, 0.82f), false);
            Image ico = UIKenneyIcons.PlaceIcon(icoBg.transform, iconKey, Color.white, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), "Ico");

            UIStyleHelper.CreateLabel(
                card.transform, "Lbl", label, 12, 15, ModernPalette.TextMuted,
                TextAnchor.MiddleLeft, new Vector2(0.27f, 0.54f), new Vector2(0.96f, 0.92f), UIFontWeight.SemiBold);

            Text val = UIStyleHelper.CreateLabel(
                card.transform, "Val", initialValue, 16, 21, ModernPalette.TextInk,
                TextAnchor.MiddleLeft, new Vector2(0.27f, 0.08f), new Vector2(0.96f, 0.54f), UIFontWeight.Bold);

            return new ModernStatCardHandle { Root = card.gameObject, ValueLabel = val, AccentIcon = ico };
        }

        // 8. NotificationCard (ikon + baslik + aciklama + sag durum/zaman rozeti)
        public static GameObject CreateNotificationCard(
            Transform scrollContent,
            string name,
            float yTop,
            float height,
            string title,
            string description,
            string iconKey,
            Color accentColor,
            Color cardBg,
            string statusText = null,
            float? countdownSeconds = null)
        {
            GameObject card = CreateModernCard(scrollContent, name, yTop, height, cardBg);

            Image icoChip = UIStyleHelper.CreatePanel(
                card.transform, "NotifIco", accentColor, UIKenneySkin.ButtonSquare,
                new Vector2(0.025f, 0.22f), new Vector2(0.145f, 0.78f), false);
            UIKenneyIcons.PlaceIcon(icoChip.transform, iconKey, Color.white, new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f), "Ico");

            UIStyleHelper.CreateLabel(
                card.transform, "Title", title, 19, 24, ModernPalette.TextInk,
                TextAnchor.MiddleLeft, new Vector2(0.165f, 0.56f), new Vector2(0.71f, 0.92f));
            UIStyleHelper.CreateLabel(
                card.transform, "Desc", description, 15, 19, ModernPalette.TextMuted,
                TextAnchor.MiddleLeft, new Vector2(0.165f, 0.10f), new Vector2(0.71f, 0.54f));

            if (countdownSeconds.HasValue)
            {
                CreateCountdownBadge(card.transform, "TimeBadge", countdownSeconds.Value, new Vector2(0.73f, 0.28f), new Vector2(0.97f, 0.72f));
            }
            else if (!string.IsNullOrEmpty(statusText))
            {
                CreateStatusBadge(card.transform, "StatusBadge", statusText, accentColor, Color.white, new Vector2(0.73f, 0.28f), new Vector2(0.97f, 0.72f), out _);
            }

            return card;
        }

        // 9. VehicleCard Header (arac ikonu/gorseli + arac adi + durum rozeti)
        public static void PopulateVehicleCardHeader(
            Transform cardParent,
            string vehicleName,
            Sprite vehiclePreview,
            string statusLabel,
            Color statusColor,
            float yMin = 0.68f,
            float yMax = 0.94f)
        {
            Image thumbBox = UIStyleHelper.CreatePanel(
                cardParent, "VehThumb", ModernPalette.CardSoft, UIKenneySkin.CardOutline,
                new Vector2(0.025f, yMin), new Vector2(0.145f, yMax), false);

            if (vehiclePreview != null)
            {
                Image previewImg = UIStyleHelper.CreatePanel(
                    thumbBox.transform, "Preview", Color.white, vehiclePreview,
                    new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), false);
                previewImg.type = Image.Type.Simple;
                previewImg.preserveAspect = true;
            }
            else
            {
                UIKenneyIcons.PlaceIcon(thumbBox.transform, "fast", ModernPalette.PrimaryTeal, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), "VehIco");
            }

            UIStyleHelper.CreateLabel(
                cardParent, "Title", vehicleName,
                20, 25, ModernPalette.TextInk, TextAnchor.MiddleLeft,
                new Vector2(0.165f, yMin), new Vector2(0.65f, yMax));

            CreateStatusBadge(
                cardParent, "StateBadge", statusLabel, statusColor, Color.white,
                new Vector2(0.67f, yMin + 0.02f), new Vector2(0.975f, yMax - 0.02f), out _, 13, 17);
        }

        // 10. EmptyState
        public static GameObject CreateEmptyState(Transform scrollContent, string name, float yTop, string message, string iconKey = "info")
        {
            GameObject card = CreateModernCard(scrollContent, name, yTop, 114f, ModernPalette.CardWhite);
            UIKenneyIcons.PlaceIcon(card.transform, iconKey, ModernPalette.TextMuted, new Vector2(0.04f, 0.24f), new Vector2(0.14f, 0.76f), "EmptyIco");
            UIStyleHelper.CreateLabel(
                card.transform, "EmptyTxt", message,
                16, 20, ModernPalette.TextMuted, TextAnchor.MiddleLeft,
                new Vector2(0.16f, 0.10f), new Vector2(0.96f, 0.90f));
            return card;
        }
    }
}
