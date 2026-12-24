using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.World.LivingWorld
{
    [Serializable]
    public class WeatherRule
    {
        public WeatherType type = WeatherType.Clear;
        public string locKey = "weather.clear";
        [Range(0f, 1f)] public float weight = 0.6f;
        public float minDurationSec = 90f;
        public float maxDurationSec = 180f;
        public float deliveryTimeMultiplier = 1.0f;
        public float washDirtMultiplier = 1.0f;
        public int maxParticles = 0;
        public float lightIntensityFactor = 1.0f;
    }

    [Serializable]
    public class DecorItemData
    {
        public string decorId;
        public string nameLocKey;
        public double price;
        public float reputationBonus;
        public float satisfactionBonus;
        public Vector2Int gridSize = Vector2Int.one;
        public Color visualColor = Color.green;
    }

    [Serializable]
    public class CosmeticItemData
    {
        public string cosmeticId;
        public CosmeticCategory category;
        public string nameLocKey;
        public double price;
        public Color primaryColor = Color.white;
    }

    /// <summary>
    /// Hava, gun-gece, performans butcesi, dekor ve kozmetik denge verileri (Remote Config uyumlu).
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultLivingWorldConfig", menuName = "Courier Empire/Living World Config")]
    public class LivingWorldConfigSO : ScriptableObject
    {
        [Header("Gun-Gece Dongusu")]
        public float dayCycleDurationSeconds = 480f;
        public float sunDayIntensity = 1.15f;
        public float sunNightIntensity = 0.32f;
        public Color sunDayColor = new Color(1.00f, 0.96f, 0.88f, 1f);
        public Color sunDuskColor = new Color(0.98f, 0.62f, 0.42f, 1f);
        public Color sunNightColor = new Color(0.45f, 0.56f, 0.82f, 1f);

        [Header("Mobil Performans Butcesi")]
        public int highQualityMaxParticles = 160;
        public int lowQualityMaxParticles = 45;
        public int highQualityMaxDynamicLights = 4;
        public int lowQualityMaxDynamicLights = 1;
        public float decorGridCellSize = 2.0f;

        [Header("Hava Kurallari")]
        public List<WeatherRule> weatherRules = new List<WeatherRule>();

        [Header("Dekor Katalogu")]
        public List<DecorItemData> decorItems = new List<DecorItemData>();

        [Header("Kozmetik Katalogu")]
        public List<CosmeticItemData> cosmeticItems = new List<CosmeticItemData>();

        public static LivingWorldConfigSO CreateDefaultRuntime()
        {
            var cfg = CreateInstance<LivingWorldConfigSO>();
            cfg.weatherRules = new List<WeatherRule>
            {
                new WeatherRule { type = WeatherType.Clear, locKey = "weather.clear", weight = 0.60f, minDurationSec = 120f, maxDurationSec = 220f, deliveryTimeMultiplier = 1.00f, washDirtMultiplier = 1.00f, maxParticles = 0,   lightIntensityFactor = 1.00f },
                new WeatherRule { type = WeatherType.Rain,  locKey = "weather.rain",  weight = 0.28f, minDurationSec = 75f,  maxDurationSec = 140f, deliveryTimeMultiplier = 1.18f, washDirtMultiplier = 1.65f, maxParticles = 140, lightIntensityFactor = 0.78f },
                new WeatherRule { type = WeatherType.Snow,  locKey = "weather.snow",  weight = 0.12f, minDurationSec = 65f,  maxDurationSec = 120f, deliveryTimeMultiplier = 1.25f, washDirtMultiplier = 1.35f, maxParticles = 110, lightIntensityFactor = 0.88f }
            };
            cfg.decorItems = new List<DecorItemData>
            {
                new DecorItemData { decorId = "dec_tree",   nameLocKey = "decor.tree",   price = 1200, reputationBonus = 0.4f, satisfactionBonus = 0.3f, visualColor = new Color(0.22f, 0.58f, 0.28f, 1f) },
                new DecorItemData { decorId = "dec_bench",  nameLocKey = "decor.bench",  price = 850,  reputationBonus = 0.2f, satisfactionBonus = 0.4f, visualColor = new Color(0.62f, 0.40f, 0.20f, 1f) },
                new DecorItemData { decorId = "dec_flower", nameLocKey = "decor.flower", price = 600,  reputationBonus = 0.2f, satisfactionBonus = 0.3f, visualColor = new Color(0.92f, 0.38f, 0.58f, 1f) },
                new DecorItemData { decorId = "dec_sign",   nameLocKey = "decor.sign",   price = 1800, reputationBonus = 0.7f, satisfactionBonus = 0.2f, visualColor = new Color(0.12f, 0.46f, 0.86f, 1f) }
            };
            cfg.cosmeticItems = new List<CosmeticItemData>
            {
                new CosmeticItemData { cosmeticId = "skin_default",  category = CosmeticCategory.VehicleSkin,  nameLocKey = "cosmetic.skin.default",  price = 0,    primaryColor = new Color(0.95f, 0.52f, 0.12f, 1f) },
                new CosmeticItemData { cosmeticId = "skin_stealth",  category = CosmeticCategory.VehicleSkin,  nameLocKey = "cosmetic.skin.stealth",  price = 4500, primaryColor = new Color(0.16f, 0.20f, 0.26f, 1f) },
                new CosmeticItemData { cosmeticId = "color_teal",    category = CosmeticCategory.CompanyColor, nameLocKey = "cosmetic.color.teal",    price = 0,    primaryColor = new Color(0.05f, 0.58f, 0.53f, 1f) },
                new CosmeticItemData { cosmeticId = "color_crimson", category = CosmeticCategory.CompanyColor, nameLocKey = "cosmetic.color.crimson", price = 3500, primaryColor = new Color(0.84f, 0.16f, 0.20f, 1f) },
                new CosmeticItemData { cosmeticId = "logo_classic",  category = CosmeticCategory.CompanyLogo,  nameLocKey = "cosmetic.logo.classic",  price = 0,    primaryColor = Color.white }
            };
            return cfg;
        }
    }
}
