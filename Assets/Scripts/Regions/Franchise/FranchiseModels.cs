using System;
using System.Collections.Generic;

namespace CourierEmpire.Regions.Franchise
{
    public enum CitySpecialRule
    {
        Balanced = 0,
        HotColdChainBonus = 1,
        MountainExtraWear = 2,
        PortBulkDelivery = 3
    }

    [Serializable]
    public class CityStoryLine
    {
        public string npcNameLocKey;
        public string lineLocKey;
    }

    /// <summary>
    /// Franchise / Prestige (Marka Puani, acik sehirler, kalici bonuslar) durumunu ayri tutan POCO.
    /// Kalici: brandPoints, permanentBonusLevel, unlockedCityIds (+ basarim, kozmetik, koleksiyon).
    /// Sifirlanan: aktif sehir parasi, filo, bina seviyeleri, arastirma ve sozlesmeler.
    /// </summary>
    [Serializable]
    public class FranchiseStatePOCO
    {
        // TODO(SAVE): Persist FranchiseStatePOCO via SaveManager when save migration is approved.
        public int brandPoints = 0;
        public int permanentIncomeBonusLevel = 0;
        public int prestigeCount = 0;
        public string activeCityId = "city_starter";
        public List<string> unlockedCityIds = new List<string> { "city_starter" };
    }
}
