using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Alt menu ve yan menu acilir ekranlarinin TAMAMI icin tek merkezli tema & baslik standardi.
    /// Bir renk degistiginde tum paneller bu sinif uzerinden otomatik guncellenir.
    /// </summary>
    public static class ModernModalTheme
    {
        public static Color HeaderBg => ModernPalette.HeaderNavy;
        public static Color SurfaceBg => ModernPalette.SurfaceBg;
        public static Color CardBg => ModernPalette.CardSoft;
        public static Color AccentPrimary => ModernPalette.PrimaryTeal;
        public static Color AccentUpgrade => ModernPalette.UpgradeBlue;
        public static Color AccentSuccess => ModernPalette.RepairGreen;
        public static Color AccentGold => ModernPalette.AmberGold;
        public static Color TextHeading => ModernPalette.TextInk;
        public static Color TextMuted => ModernPalette.TextMuted;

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
                new Vector2(0.02f, 0.875f), new Vector2(0.98f, 0.982f)).transform;
            hdrObj.name = "Uniform_ModalHeader";
        }
    }
}
