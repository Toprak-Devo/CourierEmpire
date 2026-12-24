using System;

namespace CourierEmpire.Economy.Depth
{
    /// <summary>
    /// Gelecekte sehir/etkinlik para birimi eklemek icin genisletilebilir para birimi kancasi.
    /// </summary>
    public enum CurrencyKind
    {
        SoftCash = 0,
        PremiumGems = 1,
        CityOrEventToken = 2
    }

    public interface ICurrencyWalletHook
    {
        double GetBalance(CurrencyKind kind);
        bool TrySpend(CurrencyKind kind, double amount);
        void Add(CurrencyKind kind, double amount);
    }

    /// <summary>
    /// Yedek parca tedarik zinciri ve opsiyonel ekonomi derinligi verilerini tutan ayri POCO sinifi.
    /// </summary>
    [Serializable]
    public class EconomyDepthStatePOCO
    {
        // TODO(SAVE): Persist EconomyDepthStatePOCO via SaveManager when save migration is approved.
        public int sparePartsStock = 0;
        public float currentFuelPriceMultiplier = 1.0f;
        public double totalTaxesPaid = 0;
        public double totalMaintenancePaid = 0;
    }
}
