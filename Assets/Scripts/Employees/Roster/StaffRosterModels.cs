using System;
using System.Collections.Generic;

namespace CourierEmpire.Employees.Roster
{
    public enum StaffRole
    {
        Fleet = 0,
        CarWash = 1,
        RepairShop = 2
    }

    public enum StaffRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2
    }

    public enum StaffTrait
    {
        Speedster = 0,
        Careful = 1,
        EcoDriver = 2,
        Detailer = 3,
        MechanicPro = 4
    }

    [Serializable]
    public class OwnedStaffCard
    {
        public string staffId;
        public int level = 1;
        public int copies = 1;
        public bool isAssigned = false;
    }

    /// <summary>
    /// Birlesik personel kadrosu ve kart/merge durumunu mevcut kayittan ayri tutan POCO sinifi.
    /// </summary>
    [Serializable]
    public class StaffRosterStatePOCO
    {
        // TODO(SAVE): Persist StaffRosterStatePOCO via SaveManager when save migration is approved.
        public List<OwnedStaffCard> ownedCards = new List<OwnedStaffCard>();
    }
}
