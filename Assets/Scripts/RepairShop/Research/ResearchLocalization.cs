using System;
using System.Collections.Generic;

namespace CourierEmpire.RepairShop.Research
{
    public static class ResearchLocalization
    {
        public static bool UseEnglish { get; set; }

        private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>(16, StringComparer.Ordinal)
        {
            { "res.speed.1", "Hafif Şasi Optimizasyonu" },
            { "res.speed.auto", "Otomatik Sevkiyat Modülü" },
            { "res.speed.cap", "Ekspres İmparatorluğu (İmza)" },
            { "res.qual.1", "Hasarsız Paketleme" },
            { "res.qual.cap", "Kusursuz Hizmet (İmza)" },
            { "res.vol.1", "Geniş Bagaj Düzeni" },
            { "res.vol.cap", "Mega Filo Kapasitesi (İmza)" },
            { "res.err.limit", "Maksimum araştırma limitine ulaşıldı." },
            { "res.err.exclusive", "Bu üst seviye gruptan zaten seçim yapıldı." }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(16, StringComparer.Ordinal)
        {
            { "res.speed.1", "Light Chassis Tuning" },
            { "res.speed.auto", "Auto-Dispatch Module" },
            { "res.speed.cap", "Express Empire (Signature)" },
            { "res.qual.1", "Safe Packaging" },
            { "res.qual.cap", "Flawless Service (Signature)" },
            { "res.vol.1", "Cargo Bay Expansion" },
            { "res.vol.cap", "Mega Fleet Capacity (Signature)" },
            { "res.err.limit", "Maximum research node limit reached." },
            { "res.err.exclusive", "A node from this exclusive group is already unlocked." }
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
