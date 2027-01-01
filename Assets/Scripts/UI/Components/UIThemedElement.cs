using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    public enum UIElementThemeRole
    {
        CardBg = 0,
        PillBg = 1,
        PrimaryBtn = 2,
        SecondaryBtn = 3,
        CloseBtn = 4,
        GoldBadge = 5,
        LockedCardBg = 6,
        BackdropBg = 7,
        TitleText = 8,
        SubtitleText = 9,
        ValueText = 10
    }

    /// <summary>
    /// Eklendigi Image, Outline, TextMeshProUGUI veya legacy Text bilesenine
    /// UIThemeConfig uzerinden secili role gore merkezi renk ve kenarlik uygular.
    /// Mevcut Sliced sprite ve border ayarlarini bozmaz.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class UIThemedElement : MonoBehaviour
    {
        [SerializeField] private UIElementThemeRole role = UIElementThemeRole.CardBg;
        [SerializeField] private UIThemeConfig themeOverride;
        [SerializeField] private bool applyOutlineOnCard = true;

        public UIElementThemeRole Role
        {
            get => role;
            set { role = value; ApplyTheme(); }
        }

        private void Awake() => ApplyTheme();
        private void OnEnable() => ApplyTheme();

#if UNITY_EDITOR
        private void OnValidate() => ApplyTheme();
#endif

        public void SetTheme(UIThemeConfig config)
        {
            themeOverride = config;
            ApplyTheme();
        }

        public void Configure(UIElementThemeRole newRole, UIThemeConfig config = null, bool withOutline = true)
        {
            role = newRole;
            if (config != null) themeOverride = config;
            applyOutlineOnCard = withOutline;
            ApplyTheme();
        }

        public void ApplyTheme()
        {
            UIThemeConfig t = themeOverride != null ? themeOverride : UITheme.Current;
            if (t == null) return;

            Image img = GetComponent<Image>();
            if (img != null && IsSurfaceRole(role))
            {
                img.color = GetColorForRole(t, role);
                if (applyOutlineOnCard && (role == UIElementThemeRole.CardBg || role == UIElementThemeRole.PillBg))
                {
                    Outline ol = GetComponent<Outline>();
                    if (ol != null) ol.effectColor = t.glassBorder;
                }
            }

            if (IsTextRole(role))
            {
                Color textCol = GetColorForRole(t, role);
                TextMeshProUGUI tmp = GetComponent<TextMeshProUGUI>();
                if (tmp != null) tmp.color = textCol;

                Text legacy = GetComponent<Text>();
                if (legacy != null) legacy.color = textCol;
            }
        }

        private static bool IsSurfaceRole(UIElementThemeRole r)
        {
            return r == UIElementThemeRole.CardBg
                || r == UIElementThemeRole.PillBg
                || r == UIElementThemeRole.PrimaryBtn
                || r == UIElementThemeRole.SecondaryBtn
                || r == UIElementThemeRole.CloseBtn
                || r == UIElementThemeRole.GoldBadge
                || r == UIElementThemeRole.LockedCardBg
                || r == UIElementThemeRole.BackdropBg;
        }

        private static bool IsTextRole(UIElementThemeRole r)
        {
            return r == UIElementThemeRole.TitleText
                || r == UIElementThemeRole.SubtitleText
                || r == UIElementThemeRole.ValueText;
        }

        private static Color GetColorForRole(UIThemeConfig t, UIElementThemeRole r)
        {
            switch (r)
            {
                case UIElementThemeRole.CardBg: return t.glassCardBg;
                case UIElementThemeRole.PillBg: return t.pillBg;
                case UIElementThemeRole.PrimaryBtn: return t.primaryGreen;
                case UIElementThemeRole.SecondaryBtn: return t.secondaryBlue;
                case UIElementThemeRole.CloseBtn: return t.closeRed;
                case UIElementThemeRole.GoldBadge: return t.goldBadge;
                case UIElementThemeRole.LockedCardBg: return t.lockedCardBg;
                case UIElementThemeRole.BackdropBg: return t.backdropColor;
                case UIElementThemeRole.TitleText: return t.glassTitleText;
                case UIElementThemeRole.SubtitleText: return t.glassSubtitleText;
                case UIElementThemeRole.ValueText: return t.glassValueText;
                default: return t.glassCardBg;
            }
        }
    }
}
