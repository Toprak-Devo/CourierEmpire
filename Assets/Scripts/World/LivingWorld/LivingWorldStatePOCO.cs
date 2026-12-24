using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.World.LivingWorld
{
    public enum WeatherType
    {
        Clear = 0,
        Rain = 1,
        Snow = 2
    }

    public enum CosmeticCategory
    {
        VehicleSkin = 0,
        CompanyColor = 1,
        CompanyLogo = 2
    }

    [Serializable]
    public class PlacedDecorEntry
    {
        public string decorId;
        public Vector2Int gridCell;
    }

    /// <summary>
    /// Canli Dunya, Dekor ve Kozmetik durumunu mevcut kayit sisteminden ayri tutan POCO sinifi.
    /// </summary>
    [Serializable]
    public class LivingWorldStatePOCO
    {
        // TODO(SAVE): Persist LivingWorldStatePOCO via SaveManager when save migration is approved.
        public List<PlacedDecorEntry> placedDecors = new List<PlacedDecorEntry>();
        public List<string> ownedCosmeticIds = new List<string>();
        public string activeVehicleSkinId = "skin_default";
        public string activeCompanyColorId = "color_teal";
        public string activeLogoId = "logo_classic";
        public bool lowQualityMode = false;
    }
}
