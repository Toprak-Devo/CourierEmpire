using System;
using System.Collections.Generic;
using CourierEmpire.Company.Contracts;
using CourierEmpire.Employees.Roster;

namespace CourierEmpire.Delivery.Dispatch
{
    [Serializable]
    public class UrgentDispatchOrder
    {
        public string orderId;
        public string titleLocKey;
        public CargoCategory cargo;
        public StaffTrait idealTrait;
        public double baseReward;
        public float matchBonusMultiplier;
        public float remainingSeconds;
        public float totalSeconds;
    }

    /// <summary>
    /// Aktif/acil sevkiyat (Dispatch) istatistiklerini mevcut kayittan ayri tutan POCO sinifi.
    /// </summary>
    [Serializable]
    public class DispatchStatePOCO
    {
        // TODO(SAVE): Persist DispatchStatePOCO via SaveManager when save migration is approved.
        public int totalManualMatches = 0;
        public int totalAutoDispatches = 0;
        public double totalDispatchBonusEarned = 0;
    }
}
