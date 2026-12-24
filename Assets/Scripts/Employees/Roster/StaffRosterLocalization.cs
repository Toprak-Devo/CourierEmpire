using System;
using System.Collections.Generic;

namespace CourierEmpire.Employees.Roster
{
    public static class StaffRosterLocalization
    {
        public static bool UseEnglish { get; set; }

        private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>(16, StringComparer.Ordinal)
        {
            { "staff.ali", "Ali (Hızlı Kurye)" },
            { "staff.elif", "Elif (Dikkatli Sürücü)" },
            { "staff.mert", "Mert (Detay Ustası)" },
            { "staff.selin", "Selin (Baş Mekaniker)" },
            { "trait.speedster", "Hızlı Teslimat" },
            { "trait.careful", "Sıfır Hasar" },
            { "trait.ecodriver", "Ekonomik Sürüş" },
            { "trait.detailer", "Hızlı Yıkama" },
            { "trait.mechanicpro", "Usta Tamirci" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(16, StringComparer.Ordinal)
        {
            { "staff.ali", "Ali (Express Courier)" },
            { "staff.elif", "Elif (Careful Driver)" },
            { "staff.mert", "Mert (Detail Master)" },
            { "staff.selin", "Selin (Chief Mechanic)" },
            { "trait.speedster", "Fast Delivery" },
            { "trait.careful", "Low Damage" },
            { "trait.ecodriver", "Eco Driving" },
            { "trait.detailer", "Fast Wash" },
            { "trait.mechanicpro", "Master Mechanic" }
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
