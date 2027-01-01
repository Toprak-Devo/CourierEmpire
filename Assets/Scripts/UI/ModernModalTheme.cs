using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using CourierEmpire.UI.DesignSystem;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Alt menu ve yan menu acilir ekranlarinin TAMAMI icin tek merkezli tema & baslik standardi.
    /// Tum renkler ColorTokens uzerinden beslenir.
    /// </summary>
    public static class ModernModalTheme
    {
        public static Color HeaderBg => ColorTokens.Brand.Primary;
        public static Color SurfaceBg => ColorTokens.Background.Main;
        public static Color CardBg => ColorTokens.Surface.Card;
        public static Color AccentPrimary => ColorTokens.Brand.Primary;
        public static Color AccentUpgrade => ColorTokens.Brand.Secondary;
        public static Color AccentSuccess => ColorTokens.State.Success;
        public static Color AccentGold => ColorTokens.Brand.Accent;
        public static Color TextHeading => ColorTokens.Text.Primary;
        public static Color TextMuted => ColorTokens.Text.Secondary;

        public static readonly Color UnifiedSurfaceBg   = new Color(0.922f, 0.941f, 0.961f, 1f); // #EBF0F5
        public static readonly Color UnifiedHeaderBg    = new Color(0.110f, 0.239f, 0.408f, 1f); // #1C3D68
        public static readonly Color UnifiedIconChipBg  = new Color(0.149f, 0.294f, 0.478f, 1f); // #264B7A
        public static readonly Color UnifiedSummaryBg   = new Color(0.169f, 0.286f, 0.431f, 1f); // #2B496E
        public static readonly Color UnifiedBarBg       = new Color(0.161f, 0.239f, 0.333f, 1f); // #293D55
        public static readonly Color UnifiedCardBg      = new Color(0.953f, 0.965f, 0.980f, 1f); // #F3F6FA
        public static readonly Color UnifiedCardBorder  = new Color(0.620f, 0.698f, 0.776f, 0.55f); // #9EB2C6
        public static readonly Color UnifiedCloseRed    = new Color(0.871f, 0.259f, 0.259f, 1f); // #DE4242
        public static readonly Color UnifiedBuyGreen    = new Color(0.149f, 0.729f, 0.424f, 1f); // #26BA6C
        public static readonly Color UnifiedBuyGreenSh  = new Color(0.094f, 0.522f, 0.294f, 1f); // #18854B
        public static readonly Color UnifiedAmber       = new Color(0.902f, 0.608f, 0.118f, 1f); // #E69B1E
        public static readonly Color UnifiedAmberSh     = new Color(0.651f, 0.412f, 0.043f, 1f); // #A6690B
        public static readonly Color UnifiedTitleInk    = new Color(0.078f, 0.153f, 0.243f, 1f); // #14273E
        public static readonly Color UnifiedSubInk      = new Color(0.294f, 0.373f, 0.459f, 1f); // #4B5F75

        public static void ApplyUniformShell(Transform panelRoot, string title, string subtitle, string iconKey, Sprite closeSprite, UnityAction onClose)
        {
            if (panelRoot == null) return;

            Image bg = panelRoot.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.type = Image.Type.Simple;
                bg.color = UnifiedSurfaceBg;
            }

            Transform existingHdr = panelRoot.Find("Uniform_ModalHeader");
            if (existingHdr != null)
            {
                StyleHeader(existingHdr);
                return;
            }

            // Eski Header/Close nesnelerini gizle, altta/ustte cakisma kalmasin
            string[] legacyNames = { "Header", "CloseBtn", "Btn_Close", "CloseButton", "TitleBar", "SubHeader" };
            for (int i = 0; i < legacyNames.Length; i++)
            {
                Transform old = panelRoot.Find(legacyNames[i]);
                if (old != null) old.gameObject.SetActive(false);
            }

            Transform hdrObj = ModernUIKit.CreateModernHeader(
                panelRoot, title, subtitle, iconKey, closeSprite, onClose,
                new Vector2(0f, 0.890f), new Vector2(1f, 1f)).transform;
            hdrObj.name = "Uniform_ModalHeader";
            StyleHeader(hdrObj);
        }

        private static void StyleHeader(Transform hdrTr)
        {
            if (hdrTr == null) return;
            RectTransform rt = hdrTr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, 0.890f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            Image hdrBg = hdrTr.GetComponent<Image>();
            if (hdrBg != null)
            {
                hdrBg.sprite = null;
                hdrBg.type = Image.Type.Simple;
                hdrBg.color = new Color(0.078f, 0.157f, 0.231f, 1f); // #14283B ortak modern koyu petrol header
            }

            // Alt kenarda ince parlak ayirici cizgi (#4A7491, alfa %35)
            if (hdrTr.Find("HeaderBottomDivider") == null)
            {
                Image div = UIStyleHelper.CreatePanel(
                    hdrTr, "HeaderBottomDivider", new Color(0.290f, 0.455f, 0.569f, 0.35f), null,
                    new Vector2(0f, 0f), new Vector2(1f, 0.03f), false);
                div.raycastTarget = false;
            }

            Shadow hdrSh = hdrTr.GetComponent<Shadow>();
            if (hdrSh != null)
            {
                hdrSh.effectColor = new Color(0.02f, 0.06f, 0.12f, 0.34f);
                hdrSh.effectDistance = new Vector2(0f, -4f);
            }

            Transform iconChip = hdrTr.Find("IconChip");
            if (iconChip != null)
            {
                RectTransform cRt = iconChip.GetComponent<RectTransform>();
                if (cRt != null)
                {
                    cRt.anchorMin = new Vector2(0.025f, 0.18f);
                    cRt.anchorMax = new Vector2(0.130f, 0.82f);
                    cRt.offsetMin = Vector2.zero;
                    cRt.offsetMax = Vector2.zero;
                }
                Image chipImg = iconChip.GetComponent<Image>();
                if (chipImg != null)
                {
                    chipImg.sprite = UIKenneySkin.RoundedRectSprite;
                    chipImg.type = Image.Type.Sliced;
                    chipImg.pixelsPerUnitMultiplier = 1f;
                    chipImg.color = new Color(0.169f, 0.612f, 0.949f, 1f); // #2B9CF2
                }
                if (iconChip.Find("TopSheen") == null)
                {
                    UIStyleHelper.CreatePanel(
                        iconChip, "TopSheen", new Color(1f, 1f, 1f, 0.22f), UIKenneySkin.RoundedRectSprite,
                        new Vector2(0.08f, 0.55f), new Vector2(0.92f, 0.92f), false);
                }
            }

            Transform titleTr = hdrTr.Find("Title");
            if (titleTr != null)
            {
                RectTransform tRt = titleTr.GetComponent<RectTransform>();
                if (tRt != null)
                {
                    tRt.anchorMin = new Vector2(0.155f, 0.45f);
                    tRt.anchorMax = new Vector2(0.83f, 0.90f);
                    tRt.offsetMin = Vector2.zero;
                    tRt.offsetMax = Vector2.zero;
                }
                Text ht = titleTr.GetComponent<Text>();
                if (ht != null)
                {
                    ht.font = UITheme.FontBold;
                    ht.fontStyle = FontStyle.Bold;
                    ht.fontSize = 44;
                    ht.resizeTextForBestFit = true;
                    ht.resizeTextMinSize = 28;
                    ht.resizeTextMaxSize = 48;
                    ht.color = Color.white;
                }
            }

            Transform subTr = hdrTr.Find("Sub");
            if (subTr != null)
            {
                RectTransform sRt = subTr.GetComponent<RectTransform>();
                if (sRt != null)
                {
                    sRt.anchorMin = new Vector2(0.155f, 0.12f);
                    sRt.anchorMax = new Vector2(0.83f, 0.44f);
                    sRt.offsetMin = Vector2.zero;
                    sRt.offsetMax = Vector2.zero;
                }
                Text st = subTr.GetComponent<Text>();
                if (st != null)
                {
                    st.font = UITheme.FontSemiBold;
                    st.fontSize = 22;
                    st.resizeTextForBestFit = true;
                    st.resizeTextMinSize = 18;
                    st.resizeTextMaxSize = 26;
                    st.color = new Color(0.847f, 0.910f, 0.961f, 1f); // #D8E8F5 net okunakli
                }
            }

            Transform closeTr = hdrTr.Find("BtnClose");
            if (closeTr != null)
            {
                RectTransform xRt = closeTr.GetComponent<RectTransform>();
                if (xRt != null)
                {
                    xRt.anchorMin = new Vector2(0.862f, 0.19f);
                    xRt.anchorMax = new Vector2(0.972f, 0.81f);
                    xRt.offsetMin = Vector2.zero;
                    xRt.offsetMax = Vector2.zero;
                }
                Image cbImg = closeTr.GetComponent<Image>();
                if (cbImg != null)
                {
                    cbImg.color = UnifiedCloseRed;
                    cbImg.pixelsPerUnitMultiplier = 1.1f;
                }
            }
        }

        public static void ApplyUnifiedCardStyle(GameObject cardGo)
        {
            if (cardGo == null) return;
            Image cardImg = cardGo.GetComponent<Image>();
            if (cardImg != null)
            {
                Sprite flatSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : UIKenneySkin.CardSurface;
                if (flatSpr != null) { cardImg.sprite = flatSpr; cardImg.type = Image.Type.Sliced; }
                cardImg.pixelsPerUnitMultiplier = 0.90f;
                cardImg.color = UnifiedCardBg;
            }
            Outline outl = cardGo.GetComponent<Outline>();
            if (outl == null) outl = cardGo.AddComponent<Outline>();
            outl.effectColor = UnifiedCardBorder;
            outl.effectDistance = new Vector2(1.25f, -1.25f);

            Shadow sh = cardGo.GetComponent<Shadow>();
            if (sh == null) sh = cardGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0.06f, 0.11f, 0.18f, 0.09f);
            sh.effectDistance = new Vector2(0f, -4f);
        }
    }
}
