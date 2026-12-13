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

    public static class UIStyleHelper
    {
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

        // Eski imzalarla uyumluluk
        public static Text CreateLabel(Transform parent, string name, string content, int minSize, int maxSize, Color color, TextAnchor align, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = UITheme.UIFont;
            txt.text = content;
            txt.fontSize = maxSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = minSize;
            txt.resizeTextMaxSize = maxSize;
            SetAnchors(txt.rectTransform, min, max);
            return txt;
        }

        public static Button CreateButton(Transform parent, string name, string label, Color bgColor, Sprite sprite, Vector2 min, Vector2 max, out Text labelText, int minFont = 16, int maxFont = 26)
        {
            Image img = CreatePanel(parent, name, bgColor, sprite, min, max, true);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            labelText = CreateLabel(img.transform, "Lbl", label, minFont, maxFont, Color.white, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f));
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
