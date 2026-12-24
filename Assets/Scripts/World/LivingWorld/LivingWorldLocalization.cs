using System;
using System.Collections.Generic;

namespace CourierEmpire.World.LivingWorld
{
    public static class LivingWorldLocalization
    {
        public static bool UseEnglish { get; set; }

        private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>(16, StringComparer.Ordinal)
        {
            { "weather.clear", "Açık" },
            { "weather.rain", "Yağmurlu" },
            { "weather.snow", "Karlı" },
            { "decor.tree", "Süs Ağacı" },
            { "decor.bench", "Şehir Bankı" },
            { "decor.flower", "Çiçek Tarhı" },
            { "decor.sign", "Kurumsal Tabela" },
            { "cosmetic.skin.default", "Klasik Kaplama" },
            { "cosmetic.skin.stealth", "Gece Siyahı Kaplama" },
            { "cosmetic.color.teal", "Turkuaz Kurumsal" },
            { "cosmetic.color.crimson", "Kızıl Kurumsal" },
            { "cosmetic.logo.classic", "Klasik Logo" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(16, StringComparer.Ordinal)
        {
            { "weather.clear", "Clear" },
            { "weather.rain", "Rainy" },
            { "weather.snow", "Snowy" },
            { "decor.tree", "Decorative Tree" },
            { "decor.bench", "City Bench" },
            { "decor.flower", "Flower Bed" },
            { "decor.sign", "Brand Sign" },
            { "cosmetic.skin.default", "Classic Wrap" },
            { "cosmetic.skin.stealth", "Stealth Black Wrap" },
            { "cosmetic.color.teal", "Corporate Teal" },
            { "cosmetic.color.crimson", "Corporate Crimson" },
            { "cosmetic.logo.classic", "Classic Logo" }
        };

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            var map = UseEnglish ? En : Tr;
            if (map.TryGetValue(key, out string v)) return v;
            if (Tr.TryGetValue(key, out string fb)) return fb;
            return key;
        }
    }
}
