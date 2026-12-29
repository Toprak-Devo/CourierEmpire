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

        public static void ApplyUniformShell(Transform panelRoot, string title, string subtitle, string iconKey, Sprite closeSprite, UnityAction onClose)
        {
            if (panelRoot == null) return;

            Image bg = panelRoot.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = SurfaceBg;
                Sprite surfSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
                if (surfSpr != null) { bg.sprite = surfSpr; bg.type = Image.Type.Sliced; }
            }

            if (panelRoot.Find("Uniform_ModalHeader") != null) return;

            // Eski Header/Close nesnelerini gizle, altta/ustte cakisma kalmasin
            string[] legacyNames = { "Header", "CloseBtn", "Btn_Close", "CloseButton", "TitleBar", "SubHeader" };
            for (int i = 0; i < legacyNames.Length; i++)
            {
                Transform old = panelRoot.Find(legacyNames[i]);
                if (old != null) old.gameObject.SetActive(false);
            }

            Transform hdrObj = ModernUIKit.CreateModernHeader(
                panelRoot, title, subtitle, iconKey, closeSprite, onClose,
                new Vector2(0.02f, 0.885f), new Vector2(0.98f, 0.986f)).transform;
            hdrObj.name = "Uniform_ModalHeader";
        }
    }
}
