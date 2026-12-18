using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// TextMeshProUGUI (TMP Essentials varsa) ve UGUI Text (yoksa guvenli Turkce font fallback)
    /// arasinda tek temiz soyutlama. Pembe/eksik shader riskini sifirlar.
    /// </summary>
    public sealed class UITextHandle
    {
        public readonly RectTransform RectTransform;
        private readonly TextMeshProUGUI _tmp;
        private readonly Text _legacy;

        public UITextHandle(TextMeshProUGUI tmp)
        {
            _tmp = tmp;
            RectTransform = tmp.rectTransform;
        }

        public UITextHandle(Text legacy)
        {
            _legacy = legacy;
            RectTransform = legacy.rectTransform;
        }

        public string Text
        {
            get => _tmp != null ? _tmp.text : (_legacy != null ? _legacy.text : "");
            set
            {
                if (_tmp != null) _tmp.text = value;
                else if (_legacy != null) _legacy.text = value;
            }
        }

        public Color Color
        {
            get => _tmp != null ? _tmp.color : (_legacy != null ? _legacy.color : Color.white);
            set
            {
                if (_tmp != null) _tmp.color = value;
                else if (_legacy != null) _legacy.color = value;
            }
        }
    }

    /// <summary>
    /// Tum menulerde ortak modern Courier Empire renk paleti (tek merkezden yonetilir).
    /// </summary>
    public static class UIPalette
    {
        public static readonly Color Primary        = new Color(0.051f, 0.580f, 0.533f, 1f);  // #0D9488 Petrol Turkuaz
        public static readonly Color PrimaryDark    = new Color(0.043f, 0.420f, 0.392f, 1f);  // #0B6B64 Koyu Petrol
        public static readonly Color PrimaryLight   = new Color(0.078f, 0.722f, 0.651f, 1f);  // #14B8A6 Canli Turkuaz
        public static readonly Color Secondary      = new Color(0.961f, 0.520f, 0.043f, 1f);  // #F5850B Sicak Turuncu
        public static readonly Color SecondaryDark  = new Color(0.761f, 0.376f, 0.031f, 1f);  // #C26008 Koyu Turuncu
        public static readonly Color Success        = new Color(0.086f, 0.639f, 0.290f, 1f);  // #16A34A Yumusak Yesil
        public static readonly Color Info           = new Color(0.008f, 0.518f, 0.780f, 1f);  // #0284C7 Temiz Mavi
        public static readonly Color Gem            = new Color(0.486f, 0.227f, 0.929f, 1f);  // #7C3AED Elmas Mor
        public static readonly Color Danger         = new Color(0.863f, 0.149f, 0.149f, 1f);  // #DC2626 Kontrollu Kirmizi
        public static readonly Color SlateDark      = new Color(0.118f, 0.161f, 0.231f, 1f);  // #1E293B Koyu Lacivert
        public static readonly Color SlateInactive  = new Color(0.200f, 0.255f, 0.333f, 1f);  // #334155 Pasif Sekme
        public static readonly Color NavInactiveTxt = new Color(0.278f, 0.333f, 0.412f, 1f);  // #475569 Alt Bar Pasif
        public static readonly Color Disabled       = new Color(0.580f, 0.639f, 0.722f, 1f);  // #94A3B8 Devre Disi
        public static readonly Color SurfaceCream   = new Color(0.953f, 0.961f, 0.976f, 0.84f); // Yari Seffaf Buzlu Panel (%84)
        public static readonly Color NavBarGlass    = new Color(0.973f, 0.980f, 0.988f, 0.88f); // Alt Bar Yari Seffaf (%88)
        public static readonly Color HudPillGlass   = new Color(0.973f, 0.980f, 0.988f, 0.86f); // Ust HUD Yari Seffaf (%86)
        public static readonly Color CardWhite      = new Color(1.000f, 1.000f, 1.000f, 0.90f); // Ferah Beyaz Kart (%90)
        public static readonly Color CardMint       = new Color(0.910f, 0.992f, 0.953f, 0.90f); // Aktif Yesil Kart (%90)
        public static readonly Color CardWarm       = new Color(1.000f, 0.976f, 0.906f, 0.90f); // Sicak Kart (%90)
        public static readonly Color ScrollSoftBg   = new Color(0.059f, 0.090f, 0.165f, 0.06f); // Hafif Liste Alani
        public static readonly Color ModalScrim     = new Color(0.059f, 0.090f, 0.165f, 0.62f); // Karartma
        public static readonly Color TextDark       = new Color(0.059f, 0.090f, 0.165f, 1f);  // #0F172A Baslik
        public static readonly Color TextBody       = new Color(0.200f, 0.255f, 0.333f, 1f);  // #334155 Govde
    }

    /// <summary>
    /// Mobil portrait ekranlar icin merkezi tipografi olcegi (GlobalFontBoostPx dahil son boyutlar).
    /// Tum ekranlarda tutarli baslik, govde, yardimci metin, sayi ve buton okunabilirligi saglar.
    /// </summary>
    public static class UITypography
    {
        public const int ScreenTitleMin = 21;
        public const int ScreenTitleMax = 29;
        public const int SectionTitleMin = 18;
        public const int SectionTitleMax = 24;
        public const int CardTitleMin = 17;
        public const int CardTitleMax = 23;
        public const int BodyMin = 15;
        public const int BodyMax = 20;
        public const int HelperMin = 14;
        public const int HelperMax = 18;
        public const int BigNumberMin = 24;
        public const int BigNumberMax = 34;
        public const int ButtonMin = 15;
        public const int ButtonMax = 21;
    }

    public static class UIStyleHelper
    {
        // 1080x1920 referans mobil canvas icin merkezi yazi buyutme & keskinlik olcegi
        public const float GlobalFontScaleMin = 1.32f;
        public const float GlobalFontScaleMax = 1.42f;
        public const int GlobalFontBoostPx = 4;

        public static Font DefaultFont => UITheme.UIFont;

        public static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            if (go == null) return null;
            T existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }

        public static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max)
        {
            if (rt == null) return;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static Image CreatePanel(Transform parent, string name, Color color, Sprite sprite, Vector2 min, Vector2 max, bool raycastTarget = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
            }
            img.color = color;
            img.raycastTarget = raycastTarget;
            SetAnchors(go.GetComponent<RectTransform>(), min, max);
            return img;
        }

        public static UITextHandle CreateText(
            Transform parent,
            string name,
            string content,
            UITextRole role,
            Color? overrideColor,
            TextAnchor align,
            Vector2 min,
            Vector2 max)
        {
            var theme = UITheme.Current;
            int maxSize = theme.GetFontSize(role);
            int minSize = Mathf.Max(14, Mathf.RoundToInt(maxSize * 0.68f));
            Color col = overrideColor ?? theme.GetTextColor(role);
            bool isBold = role == UITextRole.H1 || role == UITextRole.H2 || role == UITextRole.H3 || role == UITextRole.Micro;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);

            if (UITheme.CanUseTextMeshPro && UITheme.TmpFont != null)
            {
                TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
                tmp.font = UITheme.TmpFont;
                tmp.text = content;
                tmp.fontSize = maxSize;
                tmp.fontStyle = isBold ? FontStyles.Bold : FontStyles.Normal;
                tmp.color = col;
                tmp.alignment = ConvertAlignment(align);
                tmp.raycastTarget = false;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = minSize;
                tmp.fontSizeMax = maxSize;
                tmp.textWrappingMode = TextWrappingModes.Normal;
                tmp.overflowMode = TextOverflowModes.Ellipsis;
                SetAnchors(tmp.rectTransform, min, max);
                return new UITextHandle(tmp);
            }

            Text txt = go.AddComponent<Text>();
            txt.font = UITheme.UIFont;
            txt.text = content;
            txt.fontSize = maxSize;
            txt.fontStyle = isBold ? FontStyle.Bold : FontStyle.Normal;
            txt.color = col;
            txt.alignment = align;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
            SetAnchors(txt.rectTransform, min, max);
            return new UITextHandle(txt);
        }

        // Geriye donuk uyumluluk (mevcut sahne Text bilesenlerini stillendirmek icin)
        public static void RestyleLegacyText(Text txt, UITextRole role, Color? overrideColor = null)
        {
            // [ASAMA 1 - TESHIS] Runtime dinamik font ve BestFit mudahalesi devre disi
            /*
            if (txt == null) return;
            var theme = UITheme.Current;
            int maxSize = theme.GetFontSize(role);
            int minSize = Mathf.Max(14, Mathf.RoundToInt(maxSize * 0.68f));
            bool isBold = role == UITextRole.H1 || role == UITextRole.H2 || role == UITextRole.H3 || role == UITextRole.Micro;

            txt.font = UITheme.UIFont;
            txt.fontSize = maxSize;
            txt.fontStyle = isBold ? FontStyle.Bold : FontStyle.Normal;
            txt.color = overrideColor ?? theme.GetTextColor(role);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
            txt.raycastTarget = false;
            */
        }

        public static Button CreateStyledButton(
            Transform parent,
            string name,
            string label,
            UIButtonVariant variant,
            Vector2 min,
            Vector2 max,
            out UITextHandle labelHandle,
            UITextRole textRole = UITextRole.Body,
            Sprite customSprite = null)
        {
            UITheme.Current.GetButtonColors(variant, out Color bg, out Color fg);
            Sprite spr = customSprite != null ? customSprite : UISpriteKit.Button;

            Image img = CreatePanel(parent, name, bg, spr, min, max, true);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
            cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = Color.white;
            btn.colors = cb;

            img.gameObject.AddComponent<UIButtonFeedback>();

            labelHandle = CreateText(
                img.transform, "Lbl", label, textRole, fg,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
            return btn;
        }

        public static void ApplyButtonStyle(Button btn, Image bgImage, UITextHandle label, UIButtonVariant variant)
        {
            UITheme.Current.GetButtonColors(variant, out Color bg, out Color fg);
            if (bgImage != null) bgImage.color = bg;
            if (label != null) label.Color = fg;
        }

        public static void RestyleExistingButton(Button btn, UIButtonVariant variant, Sprite sprite = null)
        {
            // [ASAMA 1 - TESHIS] Refresh aninda buton sprite/font yeniden stillendirmesi devre disi
            /*
            if (btn == null) return;
            UITheme.Current.GetButtonColors(variant, out Color bg, out Color fg);

            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = sprite != null ? sprite : UISpriteKit.Button;
                img.type = Image.Type.Sliced;
                img.color = bg;
            }

            if (btn.GetComponent<UIButtonFeedback>() == null)
                btn.gameObject.AddComponent<UIButtonFeedback>();

            Text legacyLbl = btn.GetComponentInChildren<Text>(true);
            if (legacyLbl != null)
            {
                RestyleLegacyText(legacyLbl, UITextRole.Body, fg);
            }
            */
        }

        public static RectTransform CreateScrollView(Transform parent, string name, Vector2 min, Vector2 max, Color? bgColor = null)
        {
            Image scrollBg = CreatePanel(
                parent, name, bgColor ?? new Color(0f, 0f, 0f, 0f), null, min, max, true);

            ScrollRect sr = scrollBg.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.elasticity = 0.12f;
            sr.scrollSensitivity = 28f;

            Image vp = CreatePanel(scrollBg.transform, "Viewport", new Color(1f, 1f, 1f, 0.005f), null, Vector2.zero, Vector2.one, true);
            Mask mask = vp.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            sr.viewport = vp.rectTransform;

            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(vp.transform, false);
            RectTransform contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 300f);
            sr.content = contentRt;

            return contentRt;
        }

        // Eski ve yeni imzalarla tam uyumlu merkezi Inter tipografi ureticisi
        public static Text CreateLabel(Transform parent, string name, string content, UITextRole role, Color color, TextAnchor align, Vector2 min, Vector2 max)
        {
            switch (role)
            {
                case UITextRole.H1:
                    return CreateLabel(parent, name, content, UITypography.ScreenTitleMin, UITypography.ScreenTitleMax, color, align, min, max, UIFontWeight.Bold);
                case UITextRole.H2:
                    return CreateLabel(parent, name, content, UITypography.SectionTitleMin, UITypography.SectionTitleMax, color, align, min, max, UIFontWeight.Bold);
                case UITextRole.H3:
                    return CreateLabel(parent, name, content, UITypography.CardTitleMin, UITypography.CardTitleMax, color, align, min, max, UIFontWeight.SemiBold);
                case UITextRole.Caption:
                case UITextRole.Micro:
                    return CreateLabel(parent, name, content, UITypography.HelperMin, UITypography.HelperMax, color, align, min, max, UIFontWeight.Regular);
                default:
                    return CreateLabel(parent, name, content, UITypography.BodyMin, UITypography.BodyMax, color, align, min, max, UIFontWeight.Regular);
            }
        }

        public static Text CreateLabel(Transform parent, string name, string content, int minSize, int maxSize, Color color, TextAnchor align, Vector2 min, Vector2 max)
        {
            UIFontWeight inferredWeight = InferFontWeight(name, maxSize);
            return CreateLabel(parent, name, content, minSize, maxSize, color, align, min, max, inferredWeight);
        }

        public static Text CreateLabel(Transform parent, string name, string content, int minSize, int maxSize, Color color, TextAnchor align, Vector2 min, Vector2 max, UIFontWeight weight)
        {
            int adjMin = Mathf.Clamp(Mathf.RoundToInt(minSize * GlobalFontScaleMin) + 2, 20, 44);
            int adjMax = Mathf.Clamp(Mathf.RoundToInt(maxSize * GlobalFontScaleMax) + GlobalFontBoostPx, adjMin + 2, 54);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = UITheme.GetFont(weight);
            txt.text = content;
            txt.fontSize = adjMax;
            // Gercek Inter 400/600/700 vektor dosyasi kullanildigi icin yapay bold bulanikligi uygulanmaz
            txt.fontStyle = FontStyle.Normal;
            txt.color = color;
            txt.alignment = align;
            txt.alignByGeometry = true;
            txt.lineSpacing = weight == UIFontWeight.Regular ? 1.18f : 1.06f;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = adjMin;
            txt.resizeTextMaxSize = adjMax;
            SetAnchors(txt.rectTransform, min, max);
            return txt;
        }

        private static UIFontWeight InferFontWeight(string name, int maxSize)
        {
            string n = string.IsNullOrEmpty(name) ? "" : name.ToLowerInvariant();
            if (n.Contains("desc") || n.Contains("sub") || n.Contains("note") || n.Contains("empty") ||
                n.Contains("info") || n.Contains("adv") || n.Contains("feat") || n.Contains("costlbl") ||
                n.Contains("esttxt"))
            {
                return UIFontWeight.Regular;
            }
            if (n.Contains("title") || n.Contains("hero") || n.Contains("val") || n.Contains("num") ||
                n.Contains("pct") || n.Contains("lvl") || n.Contains("stat") || n.Contains("prog") ||
                maxSize >= 25)
            {
                return UIFontWeight.Bold;
            }
            return UIFontWeight.SemiBold;
        }

        public static Button CreateButton(Transform parent, string name, string label, Color bgColor, Sprite sprite, Vector2 min, Vector2 max, out Text labelText, int minFont = 16, int maxFont = 26)
        {
            Sprite btnSprite = UIKenneySkin.ButtonDepth != null ? UIKenneySkin.ButtonDepth : sprite;
            Image img = CreatePanel(parent, name, bgColor, btnSprite, min, max, true);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.86f, 0.88f, 0.90f, 1f);
            btn.colors = cb;
            img.gameObject.AddComponent<UIButtonFeedback>();
            labelText = CreateLabel(img.transform, "Lbl", label, minFont, maxFont, Color.white, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.90f), UIFontWeight.SemiBold);
            return btn;
        }

        public static Button CreateIconButton(Transform parent, string name, Color bgColor, Sprite bgSprite, Sprite iconSprite, Vector2 min, Vector2 max, float iconPad = 0.24f)
        {
            Sprite sqSprite = UIKenneySkin.ButtonSquare != null ? UIKenneySkin.ButtonSquare : bgSprite;
            Image img = CreatePanel(parent, name, bgColor, sqSprite, min, max, true);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.86f, 0.88f, 0.90f, 1f);
            btn.colors = cb;
            img.gameObject.AddComponent<UIButtonFeedback>();

            if (iconSprite != null)
            {
                Image ico = CreatePanel(img.transform, "Icon", Color.white, iconSprite, new Vector2(iconPad, iconPad), new Vector2(1f - iconPad, 1f - iconPad), false);
                ico.type = Image.Type.Simple;
                ico.preserveAspect = true;
            }
            else
            {
                CreateLabel(img.transform, "Lbl", "×", 20, 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f));
            }
            return btn;
        }

        private static TextAlignmentOptions ConvertAlignment(TextAnchor align)
        {
            switch (align)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.MidlineLeft;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.MidlineRight;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
                default: return TextAlignmentOptions.Center;
            }
        }
    }
}
