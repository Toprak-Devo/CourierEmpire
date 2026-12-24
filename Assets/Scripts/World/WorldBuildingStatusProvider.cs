using UnityEngine;
using CourierEmpire.CarWash;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.RepairShop;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.World
{
    public enum WorldBuildingKind
    {
        Depot = 0,
        AutoGallery = 1,
        CarWash = 2,
        Workshop = 3,
        CityHQ = 4,
        FuelStation = 5,
        HROffice = 6
    }

    /// <summary>
    /// 5 ana binanin (Depo, Galeri, Yikama, Atolye, Merkez) mevcut seviyesini ve
    /// seviye atlatilabilir (upgradeable) durumunu merkezi olarak sorgular.
    /// </summary>
    public static class WorldBuildingStatusProvider
    {
        private static Sprite _cachedCircleSprite;

        public static void GetStatus(WorldBuildingKind kind, out int level, out bool canUpgrade)
        {
            level = 1;
            canUpgrade = false;

            switch (kind)
            {
                case WorldBuildingKind.Depot:
                {
                    var wm = WarehouseManager.Instance;
                    if (wm == null) return;
                    level = wm.WarehouseLevel;
                    canUpgrade = !wm.IsMaxLevel
                        && EconomyManager.Instance != null
                        && EconomyManager.Instance.CanAfford(wm.GetUpgradeCost());
                    break;
                }
                case WorldBuildingKind.AutoGallery:
                {
                    var fm = FleetManager.Instance;
                    if (fm == null) return;
                    level = fm.GalleryLevel;
                    canUpgrade = fm.CanUpgradeGallery(out _);
                    break;
                }
                case WorldBuildingKind.CarWash:
                {
                    var cw = CarWashManager.Instance;
                    if (cw == null) return;
                    level = cw.BuildingLevel;
                    canUpgrade = cw.CanUpgradeBuilding(out _);
                    break;
                }
                case WorldBuildingKind.Workshop:
                {
                    var rs = RepairShopManager.Instance;
                    if (rs == null) return;
                    level = rs.ShopLevel;
                    canUpgrade = rs.CanUpgradeShop(out _);
                    break;
                }
                case WorldBuildingKind.CityHQ:
                {
                    var pl = PlayerLevelSystem.Instance;
                    if (pl == null) return;
                    level = pl.CurrentLevel;
                    canUpgrade = false;
                    break;
                }
                case WorldBuildingKind.FuelStation:
                {
                    var fs = FuelStationManager.EnsureInstance();
                    if (fs == null) return;
                    level = fs.StationLevel;
                    canUpgrade = fs.CanUpgradeStation(out _);
                    break;
                }
                case WorldBuildingKind.HROffice:
                {
                    var pl = PlayerLevelSystem.Instance;
                    if (pl == null) return;
                    level = Mathf.Clamp(pl.CurrentLevel, 1, 10);
                    canUpgrade = false;
                    break;
                }
            }
        }

        public static Sprite GetCircleSprite()
        {
            if (_cachedCircleSprite != null) return _cachedCircleSprite;

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = (size - 1) * 0.5f;
            float r = half - 1.5f;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - dist + 1.0f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _cachedCircleSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _cachedCircleSprite;
        }
    }
}
