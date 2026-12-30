using UnityEngine;

namespace CourierEmpire.UI.DesignSystem
{
    /// <summary>
    /// Courier Empire official centralized color design token system.
    /// Single source of truth for UGUI components, matching DesignTokens.uss.
    /// </summary>
    public static class ColorTokens
    {
        public static class Brand
        {
            public static readonly Color Primary   = Hex("#3D6699"); // Deep Pastel Blue (daha koyu, tok ve okunakli)
            public static readonly Color Secondary = Hex("#10B981"); // Secondary Green
            public static readonly Color Accent    = Hex("#F59E0B"); // Accent Orange
        }

        public static class Background
        {
            public static readonly Color Main      = Hex("#F4F2EE"); // Pampas Main Background (244, 242, 238)
            public static readonly Color Secondary = Hex("#EEF2FF"); // Secondary Surface
            public static readonly Color Overlay   = new Color(0f, 0f, 0f, 0.25f); // #00000040
        }

        public static class Surface
        {
            public static readonly Color Primary = Hex("#FFFFFF"); // Primary Surface
            public static readonly Color Card    = Hex("#FFFFFF"); // Card Background
        }

        public static class Border
        {
            public static readonly Color Default = Hex("#E2E8F0"); // Soft Border
        }

        public static class Text
        {
            public static readonly Color Primary   = Hex("#1F2937"); // Primary Text
            public static readonly Color Secondary = Hex("#64748B"); // Secondary Text
            public static readonly Color Disabled  = Hex("#9CA3AF"); // Disabled Text
            public static readonly Color OnDark    = Hex("#FFFFFF"); // Text on colored buttons/headers
        }

        public static class Button
        {
            public static readonly Color Primary         = Brand.Primary;
            public static readonly Color PrimaryPressed  = Hex("#2F527D");
            public static readonly Color Success         = Hex("#22C55E");
            public static readonly Color SuccessPressed  = Hex("#16A34A");
            public static readonly Color Warning         = Hex("#F97316");
            public static readonly Color WarningPressed  = Hex("#EA580C");
            public static readonly Color Danger          = Hex("#EF4444");
            public static readonly Color Disabled        = Hex("#CBD5E1");
        }

        public static class State
        {
            public static readonly Color Success = Hex("#22C55E"); // Success Green
            public static readonly Color Warning = Hex("#F97316"); // Warning Orange
            public static readonly Color Error   = Hex("#EF4444"); // Danger Red
            public static readonly Color Info    = Hex("#06B6D4"); // Information Cyan
            public static readonly Color Locked  = Hex("#9CA3AF"); // Locked / Inactive
        }

        public static class Nav
        {
            public static readonly Color Active   = Brand.Primary;
            public static readonly Color Inactive = Text.Secondary;
            public static readonly Color Surface  = ColorTokens.Surface.Primary;
            public static readonly Color Pressed  = Background.Secondary;
        }

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }
    }
}
