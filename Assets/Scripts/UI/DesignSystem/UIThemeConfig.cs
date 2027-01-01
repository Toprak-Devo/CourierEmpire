using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;
using UnityEngine.UIElements;

namespace CourierEmpire.UI
{
    public enum UIButtonVariant
    {
        Primary = 0,
        Secondary = 1,
        Upgrade = 2,
        Purchase = 3,
        Danger = 4,
        Purple = 5,
        Disabled = 6,
        Ghost = 7
    }

    public enum UIFontWeight
    {
        Regular = 400,  // Aciklamalar ve normal metinler
        SemiBold = 600, // Alt basliklar ve butonlar
        Bold = 700      // Basliklar ve istatistikler / sayisal degerler
    }

    public enum UITextRole
    {
        H1 = 0,      // Ana ekran basliklari (40-46 on 1080x1920)
        H2 = 1,      // Bolum basliklari (32-36)
        H3 = 2,      // Kart basliklari (26-30)
        Body = 3,    // Normal govde metinleri (22-25)
        Caption = 4, // Yardimci bilgiler (18-21)
        Micro = 5    // Kucuk rozetler (16-18)
    }

    [CreateAssetMenu(fileName = "DefaultUITheme", menuName = "Courier Empire/UI Theme Config")]
    public class UIThemeConfig : ScriptableObject
    {
        [Header("Ana ve Ikincil Renkler (Toy City Modern Palet)")]
        public Color primary = new Color(0.051f, 0.580f, 0.533f, 1f);        // #0D9488 Petrol Turkuaz
        public Color primaryLight = new Color(0.078f, 0.722f, 0.651f, 1f);   // #14B8A6
        public Color secondary = new Color(0.976f, 0.451f, 0.086f, 1f);      // #F97316 Sicak Turuncu

        [Header("Yuzey ve Kart Renkleri")]
        public Color surfaceSheet = new Color(0.969f, 0.957f, 0.933f, 0.98f); // #F7F4EE Acik Krem
        public Color cardBackground = new Color(1.000f, 1.000f, 1.000f, 1f);  // #FFFFFF Saf Beyaz
        public Color cardMuted = new Color(0.937f, 0.925f, 0.894f, 1f);       // #EFECE4 Yumusak Kum
        public Color cardHighlight = new Color(0.910f, 0.980f, 0.965f, 1f);   // Yumusak Turkuaz Tonu
        public Color cardWarning = new Color(1.000f, 0.953f, 0.902f, 1f);     // Yumusak Turuncu Tonu
        public Color hudPillBg = new Color(1.000f, 1.000f, 1.000f, 0.95f);    // Ust HUD Beyaz Kapsul
        public Color navBarBg = new Color(1.000f, 1.000f, 1.000f, 0.97f);     // Alt Sabit Bar
        public Color modalScrim = new Color(0.059f, 0.090f, 0.165f, 0.58f);   // #0F172A %58 Karartma

        [Header("Tipografi Renkleri (Yuksek Kontrast)")]
        public Color textHeading = new Color(0.118f, 0.161f, 0.231f, 1f);     // #1E293B Koyu Lacivert
        public Color textBody = new Color(0.200f, 0.255f, 0.333f, 1f);        // #334155 Govde
        public Color textMuted = new Color(0.392f, 0.455f, 0.545f, 1f);       // #64748B Yardimci
        public Color textOnAccent = Color.white;

        [Header("Anlamsal (Semantic) Renkler")]
        public Color success = new Color(0.086f, 0.639f, 0.290f, 1f);         // #16A34A Yumusak Yesil
        public Color warning = new Color(0.918f, 0.345f, 0.047f, 1f);         // #EA580C Dengeli Turuncu
        public Color danger = new Color(0.863f, 0.149f, 0.149f, 1f);          // #DC2626 Kontrollu Kirmizi
        public Color disabledBg = new Color(0.796f, 0.835f, 0.882f, 1f);      // #CBD5E1 Pasif
        public Color disabledText = new Color(0.420f, 0.475f, 0.555f, 1f);
        public Color gemAccent = new Color(0.486f, 0.227f, 0.929f, 1f);       // #7C3AED Elmas Mor

        [Header("Merkezi Koyu Glass Tema Paleti (MainUITheme)")]
        public Color backdropColor = new Color(0.055f, 0.122f, 0.184f, 1f);      // #0E1F2F
        public Color backdropTopColor = new Color(0.098f, 0.212f, 0.310f, 1f);   // #19364F
        public Color glassCardBg = new Color(0.102f, 0.184f, 0.259f, 0.90f);     // #1A2F42 (~%90 alfa)
        public Color glassBorder = new Color(0.290f, 0.455f, 0.569f, 0.45f);     // #4A7491 (%45 alfa)
        public Color pillBg = new Color(0.071f, 0.137f, 0.200f, 0.95f);          // #122333
        public Color primaryGreen = new Color(0.165f, 0.780f, 0.478f, 1f);       // #2AC77A
        public Color secondaryBlue = new Color(0.169f, 0.612f, 0.949f, 1f);      // #2B9CF2
        public Color closeRed = new Color(0.910f, 0.298f, 0.298f, 1f);           // #E84C4C
        public Color goldBadge = new Color(0.965f, 0.725f, 0.231f, 1f);          // #F6B93B
        public Color lockedCardBg = new Color(0.149f, 0.204f, 0.259f, 0.92f);    // #263442
        public Color glassTitleText = new Color(1.000f, 1.000f, 1.000f, 1f);     // #FFFFFF
        public Color glassSubtitleText = new Color(0.624f, 0.706f, 0.780f, 1f);  // #9FB4C7
        public Color glassValueText = new Color(1.000f, 1.000f, 1.000f, 1f);     // #FFFFFF

        [Header("Tipografi Boyutlari (1080x1920 Referans Canvas)")]
        public int sizeH1 = 42;
        public int sizeH2 = 34;
        public int sizeH3 = 28;
        public int sizeBody = 23;
        public int sizeCaption = 19;
        public int sizeMicro = 17;

        [Header("Bosluk ve Olculer")]
        public float cardHeightStandard = 152f;
        public float cardHeightCompact = 128f;
        public float cardSpacing = 14f;
        public float panelAnimationSeconds = 0.22f;

        public int GetFontSize(UITextRole role)
        {
            switch (role)
            {
                case UITextRole.H1: return sizeH1;
                case UITextRole.H2: return sizeH2;
                case UITextRole.H3: return sizeH3;
                case UITextRole.Body: return sizeBody;
                case UITextRole.Caption: return sizeCaption;
                case UITextRole.Micro: return sizeMicro;
                default: return sizeBody;
            }
        }

        public Color GetTextColor(UITextRole role)
        {
            switch (role)
            {
                case UITextRole.H1:
                case UITextRole.H2:
                case UITextRole.H3:
                    return textHeading;
                case UITextRole.Body:
                    return textBody;
                case UITextRole.Caption:
                    return textMuted;
                case UITextRole.Micro:
                    return textOnAccent;
                default:
                    return textBody;
            }
        }

        public void GetButtonColors(UIButtonVariant variant, out Color bg, out Color fg)
        {
            switch (variant)
            {
                case UIButtonVariant.Primary:
                    bg = primary; fg = textOnAccent; break;
                case UIButtonVariant.Secondary:
                    bg = cardMuted; fg = textHeading; break;
                case UIButtonVariant.Upgrade:
                    bg = success; fg = textOnAccent; break;
                case UIButtonVariant.Purchase:
                    bg = secondary; fg = textOnAccent; break;
                case UIButtonVariant.Danger:
                    bg = danger; fg = textOnAccent; break;
                case UIButtonVariant.Purple:
                    bg = gemAccent; fg = textOnAccent; break;
                case UIButtonVariant.Ghost:
                    bg = new Color(1f, 1f, 1f, 0f); fg = textMuted; break;
                case UIButtonVariant.Disabled:
                default:
                    bg = disabledBg; fg = disabledText; break;
            }
        }
    }

    public static class UITheme
    {
        private static UIThemeConfig _current;
        private static Font _cachedUIFont;
        private static Font _cachedRegularFont;
        private static Font _cachedSemiBoldFont;
        private static Font _cachedBoldFont;
        private static FontAsset _cachedSdfFont;
        private static TMP_FontAsset _cachedTmpFont;
        private static bool _checkedTmpSupport;
        private static bool _canUseTmp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _current = null;
            _cachedRegularFont = null;
            _cachedSemiBoldFont = null;
            _cachedBoldFont = null;
            _cachedSdfFont = null;
            _cachedTmpFont = null;
            _checkedTmpSupport = false;
            _canUseTmp = false;
        }

        public static UIThemeConfig Current
        {
            get
            {
                if (_current == null)
                    _current = ScriptableObject.CreateInstance<UIThemeConfig>();
                return _current;
            }
        }

        public static void SetTheme(UIThemeConfig theme)
        {
            if (theme != null) _current = theme;
        }

        private static Font LoadLocalOrFallbackFont(string resourceName, string[] osFallbacks)
        {
            Font f = Resources.Load<Font>(resourceName);
            if (f != null) return f;

            f = Font.CreateDynamicFontFromOSFont(osFallbacks, 48);
            if (f != null) return f;

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>
        /// Nunito Regular (400) — Yumusak, yuvarlatilmis ve son derece okunakli mobil oyun fontu.
        /// </summary>
        public static Font FontRegular
        {
            get
            {
                if (_cachedRegularFont == null)
                    _cachedRegularFont = LoadLocalOrFallbackFont("Fonts/Nunito-Regular", new[] { "Nunito", "Inter", "Segoe UI", "Roboto", "Arial" });
                return _cachedRegularFont;
            }
        }

        /// <summary>
        /// Nunito SemiBold (600) — Alt basliklar ve butonlar.
        /// </summary>
        public static Font FontSemiBold
        {
            get
            {
                if (_cachedSemiBoldFont == null)
                    _cachedSemiBoldFont = LoadLocalOrFallbackFont("Fonts/Nunito-SemiBold", new[] { "Nunito", "Inter SemiBold", "Segoe UI Semibold", "Roboto Medium", "Arial" });
                return _cachedSemiBoldFont;
            }
        }

        /// <summary>
        /// Nunito Bold (700) — Basliklar.
        /// </summary>
        public static Font FontBold
        {
            get
            {
                if (_cachedBoldFont == null)
                    _cachedBoldFont = LoadLocalOrFallbackFont("Fonts/Nunito-Bold", new[] { "Nunito", "Inter Bold", "Segoe UI Bold", "Roboto Bold", "Arial Bold" });
                return _cachedBoldFont;
            }
        }

        public static Font GetFont(UIFontWeight weight)
        {
            switch (weight)
            {
                case UIFontWeight.Regular: return FontRegular;
                case UIFontWeight.Bold: return FontBold;
                default: return FontSemiBold;
            }
        }

        public static Font UIFont => FontSemiBold;

        /// <summary>
        /// Sahnedeki mevcut UGUI Text bilesenlerini yerel Inter ailesine (400/600/700) donusturur.
        /// RectTransform veya yerlesimlere dokunmaz; yalnizca font kalitesini ve tutarliligini uygular.
        /// </summary>
        public static void ApplySceneFontConsistency(Transform root)
        {
            if (root == null) return;

            // Mobil olcekli Canvas'ta pixelPerfect=false -> yumusak anti-aliased yazi ve yuvarlak koseler
            Canvas[] canvases = root.GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null) canvases[i].pixelPerfect = false;
            }

            Text[] allTexts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < allTexts.Length; i++)
            {
                Text t = allTexts[i];
                if (t == null) continue;

                string n = t.gameObject.name.ToLowerInvariant();
                bool isButtonChild = t.GetComponentInParent<UnityEngine.UI.Button>() != null;
                bool isNumericTarget = n.Contains("money") || n.Contains("gem") || n.Contains("level") ||
                                       n.Contains("lvl") || n.Contains("stat") || n.Contains("val") ||
                                       n.Contains("earning") || n.Contains("hourly") || n.Contains("growth") ||
                                       n.Contains("score") || n.Contains("price") || n.Contains("cost") || n.Contains("xp");
                bool isBoldTarget = n.Contains("title") || n.Contains("header") || n.Contains("hero");
                bool isDescTarget = n.Contains("desc") || n.Contains("info") || n.Contains("note") ||
                                    n.Contains("body") || n.Contains("detail") || n.Contains("stats");

                if (isNumericTarget)
                {
                    t.font = FontRegular;
                    t.fontStyle = FontStyle.Normal;
                }
                else if (isButtonChild)
                {
                    t.font = FontSemiBold;
                    t.fontStyle = FontStyle.Normal;
                }
                else if (isBoldTarget && !isDescTarget)
                {
                    t.font = FontBold;
                    t.fontStyle = FontStyle.Normal;
                }
                else if (isDescTarget)
                {
                    t.font = FontRegular;
                    t.fontStyle = FontStyle.Normal;
                }
                else
                {
                    t.font = FontSemiBold;
                    t.fontStyle = FontStyle.Normal;
                }

                t.alignByGeometry = true;
                if (t.fontSize < 24)
                {
                    t.fontSize = Mathf.Clamp(Mathf.RoundToInt(t.fontSize * 1.32f) + 2, 22, 46);
                }
                if (t.resizeTextForBestFit)
                {
                    if (t.resizeTextMinSize < 18) t.resizeTextMinSize = 18;
                    if (t.resizeTextMaxSize < 26) t.resizeTextMaxSize = Mathf.Max(26, t.fontSize);
                }
            }
        }

        public static FontAsset UIToolkitSdfFont
        {
            get
            {
                if (_cachedSdfFont == null && UIFont != null)
                {
                    _cachedSdfFont = FontAsset.CreateFontAsset(
                        UIFont, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024);
                }
                return _cachedSdfFont;
            }
        }

        public static FontDefinition UIToolkitFontDefinition
        {
            get
            {
                if (UIToolkitSdfFont != null)
                    return FontDefinition.FromSDFFont(UIToolkitSdfFont);
                return FontDefinition.FromFont(UIFont);
            }
        }

        /// <summary>
        /// TMP Essential Resources projeye import edildiginde otomatik Dynamic SDF TMP_FontAsset kullanir.
        /// Import edilmemisse pembe/gorunmez metin riskini onlemek icin temiz modern UGUI Text'e duser.
        /// </summary>
        public static bool CanUseTextMeshPro
        {
            get
            {
                if (!_checkedTmpSupport)
                {
                    _checkedTmpSupport = true;
                    Shader sdfShader = Shader.Find("TextMeshPro/Mobile/Distance Field");
                    if (sdfShader != null && UIFont != null)
                    {
                        _cachedTmpFont = TMP_FontAsset.CreateFontAsset(UIFont);
                        _canUseTmp = _cachedTmpFont != null && _cachedTmpFont.material != null;
                    }
                    else
                    {
                        _canUseTmp = false;
                    }
                }
                return _canUseTmp;
            }
        }

        public static TMP_FontAsset TmpFont => CanUseTextMeshPro ? _cachedTmpFont : null;
    }
}
