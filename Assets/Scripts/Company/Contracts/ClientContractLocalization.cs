using System;
using System.Collections.Generic;

namespace CourierEmpire.Company.Contracts
{
    public static class ClientContractLocalization
    {
        public static bool UseEnglish { get; set; }

        private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>(16, StringComparer.Ordinal)
        {
            { "client.market.name", "Anadolu Market Zinciri" },
            { "client.medical.name", "Nova Medikal Lojistik" },
            { "client.industry.name", "Demir Sanayi A.Ş." },
            { "client.type.retail", "Perakende" },
            { "client.type.healthcare", "Soğuk Zincir / Sağlık" },
            { "client.type.industrial", "Ağır Sanayi" },
            { "contract.risk.low", "Düşük Risk" },
            { "contract.risk.balanced", "Dengeli" },
            { "contract.risk.high", "Yüksek Ödül + Ceza" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(16, StringComparer.Ordinal)
        {
            { "client.market.name", "Anadolu Retail Chain" },
            { "client.medical.name", "Nova Medical Logistics" },
            { "client.industry.name", "Demir Industrial Corp." },
            { "client.type.retail", "Retail" },
            { "client.type.healthcare", "Cold Chain / Health" },
            { "client.type.industrial", "Heavy Industry" },
            { "contract.risk.low", "Low Risk" },
            { "contract.risk.balanced", "Balanced" },
            { "contract.risk.high", "High Reward + Penalty" }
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
