using System;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Mobil UI kapsullerinde tasmayi onlemek icin kompakt sayi/para bicimlendirici.
    /// Orn: 950 -> 950, 12500 -> 12,5B, 1400000 -> 1,4M, 2500000000 -> 2,5Mr
    /// </summary>
    public static class NumberFormatter
    {
        public static string FormatCompact(double value)
        {
            double abs = Math.Abs(value);
            string sign = value < 0 ? "-" : "";

            if (abs >= 1_000_000_000.0)
                return $"{sign}{abs / 1_000_000_000.0:0.##}Mr";
            if (abs >= 1_000_000.0)
                return $"{sign}{abs / 1_000_000.0:0.##}M";
            if (abs >= 10_000.0)
                return $"{sign}{abs / 1_000.0:0.#}B";

            return $"{sign}{abs:N0}";
        }

        public static string FormatMoneyCompact(double value)
        {
            return $"₺{FormatCompact(value)}";
        }
    }
}
