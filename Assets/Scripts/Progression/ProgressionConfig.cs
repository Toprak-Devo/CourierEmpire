using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.Progression
{
    public enum RegionLockVisualState
    {
        Open = 0,
        ComingSoon = 1,
        Locked = 2
    }

    public enum RegionQuestGoalType
    {
        DeliveriesCount = 0,
        TotalMoneyEarned = 1,
        OwnedVehiclesCount = 2,
        HiredDriversCount = 3,
        OwnSpecificBusiness = 4,
        UpgradeSpecificBusiness = 5,
        VehicleSpeedOrFleetLevel = 6,
        ReachPlayerLevel = 7
    }

    [Serializable]
    public class CareerRankData
    {
        public int minLevel = 1;
        public string titleTR = "Bağımsız Kurye";
        public string badgeCode = "I";
        public Color accentColor = new Color(0.051f, 0.580f, 0.533f, 1f);
    }

    [Serializable]
    public class FeatureUnlockData
    {
        public string featureId;
        public string titleTR;
        public string descriptionTR;
        public int requiredLevel = 1;
    }

    [Serializable]
    public class RegionData
    {
        public string regionId;
        public string regionNameTR;
        public string subtitleTR;
        public string contentSummaryTR;
        public string unlockRewardSummaryTR;
        public int requiredLevel = 1;
        public double unlockCashReward = 500;
        public int unlockGemReward = 5;
        public float incomeBonusMultiplier = 1.0f;
        public Color themeColor = new Color(0.18f, 0.72f, 0.56f, 1f);
        public string iconLabel = "MH";
        public bool requiresPurchase;
        public double optionalPurchaseCost;
    }

    [Serializable]
    public class BusinessData
    {
        public string businessId;
        public string businessNameTR;
        public string regionId;
        public string benefitSummaryTR;
        public int requiredLevel = 1;
        public double purchaseCost = 1000;
        public double baseUpgradeCost = 800;
        public float upgradeCostGrowth = 1.55f;
        public int maxLevel = 10;
        public float incomeBonusPerLevel = 0.08f; // Her seviye +%8 gelir katkisi
        public double passiveCashPerMinuteBase = 120;
        public Color accentColor = new Color(0.051f, 0.580f, 0.533f, 1f);
    }

    [Serializable]
    public class RegionQuestData
    {
        public string questId;
        public string regionId;
        public string titleTR;
        public string descriptionTR;
        public RegionQuestGoalType goalType;
        public double targetValue = 1;
        public string targetKey = ""; // Orn. "biz_repair_shop"
        public double cashReward = 500;
        public int xpReward = 150;
        public int gemReward = 2;
    }

    [Serializable]
    public class XpSourceConfig
    {
        public int xpPerDelivery = 24;
        public int xpPerDailyGift = 80;
        public int xpPerDriverHired = 70;
        public int xpPerVehicleBought = 110;
        public int xpPerVehicleOrFleetUpgrade = 45;
        public int xpPerWarehouseUpgrade = 95;
        public int xpPerBusinessPurchased = 150;
        public int xpPerBusinessUpgraded = 60;
        public int xpPerAchievementBonus = 120;
    }

    [Serializable]
    public class OwnedBusinessRecord
    {
        public string businessId;
        public bool isOwned;
        public int level;
    }

    [Serializable]
    public class ProgressionSaveData
    {
        public int playerLevel = 1;
        public int currentXp = 0;
        public long totalXp = 0;
        public string activeRegionId = "reg_kucuk_mahalle";
        public List<string> unlockedRegionIds = new List<string>();
        public List<OwnedBusinessRecord> businesses = new List<OwnedBusinessRecord>();
        public List<string> claimedRegionQuestIds = new List<string>();
    }

    [CreateAssetMenu(fileName = "DefaultProgressionConfig", menuName = "Courier Empire/Progression Config")]
    public class ProgressionConfig : ScriptableObject
    {
        [Header("Level & XP Egrisi")]
        public int maxPlayerLevel = 60;
        public int baseXpToLevel2 = 220;
        public float xpGrowthFactor = 1.28f;
        public double levelUpBaseCashReward = 260;
        public double levelUpCashPerLevel = 140;
        public int levelUpGemReward = 3;

        [Header("Galeri Arac Sinifi Acilma Levelleri")]
        public int[] galleryTierRequiredLevels = { 1, 2, 4, 11, 16, 7, 25 };

        [Header("XP Kaynaklari")]
        public XpSourceConfig xpSources = new XpSourceConfig();

        [Header("Kariyer Unvanlari")]
        public List<CareerRankData> careerRanks = new List<CareerRankData>();

        [Header("7 Bolge")]
        public List<RegionData> regions = new List<RegionData>();

        [Header("18 Ozellik Kilidi")]
        public List<FeatureUnlockData> featureUnlocks = new List<FeatureUnlockData>();

        [Header("8 Isletme")]
        public List<BusinessData> businesses = new List<BusinessData>();

        [Header("Bolgesel Gorev Zincirleri")]
        public List<RegionQuestData> regionQuests = new List<RegionQuestData>();

        public int GetXpRequiredForLevel(int currentLevel)
        {
            int lvl = Mathf.Max(1, currentLevel);
            double raw = baseXpToLevel2 * Math.Pow(Mathf.Max(1.05f, xpGrowthFactor), lvl - 1);
            // Okunakli yuvarlama (50'nin katlari)
            return Mathf.Max(100, Mathf.RoundToInt((float)(Math.Round(raw / 25.0) * 25.0)));
        }

        public double GetLevelUpCashReward(int reachedLevel)
        {
            return Math.Round(levelUpBaseCashReward + Math.Max(0, reachedLevel - 1) * levelUpCashPerLevel);
        }

        public int GetLevelUpGemReward(int reachedLevel)
        {
            return reachedLevel % 5 == 0 ? levelUpGemReward * 2 : levelUpGemReward;
        }

        public static ProgressionConfig CreateDefaultRuntimeInstance()
        {
            ProgressionConfig cfg = CreateInstance<ProgressionConfig>();
            cfg.PopulateDefaults();
            return cfg;
        }

        public void PopulateDefaults()
        {
            maxPlayerLevel = 60;
            baseXpToLevel2 = 220;
            xpGrowthFactor = 1.28f;
            levelUpBaseCashReward = 260;
            levelUpCashPerLevel = 140;
            levelUpGemReward = 3;
            galleryTierRequiredLevels = new int[] { 1, 2, 4, 11, 16, 7, 25 };
            xpSources = new XpSourceConfig();

            careerRanks = new List<CareerRankData>
            {
                new CareerRankData { minLevel = 1,  titleTR = "Yeni Kurulmuş Şirket",          badgeCode = "I",   accentColor = new Color(0.051f, 0.580f, 0.533f, 1f) },
                new CareerRankData { minLevel = 5,  titleTR = "Yerel Kargo Firması",           badgeCode = "II",  accentColor = new Color(0.086f, 0.639f, 0.290f, 1f) },
                new CareerRankData { minLevel = 10, titleTR = "Bölgesel Taşımacılık Şirketi",  badgeCode = "III", accentColor = new Color(0.008f, 0.518f, 0.780f, 1f) },
                new CareerRankData { minLevel = 15, titleTR = "Ulusal Kargo Şirketi",          badgeCode = "IV",  accentColor = new Color(0.961f, 0.520f, 0.043f, 1f) },
                new CareerRankData { minLevel = 20, titleTR = "Büyük Lojistik Grubu",          badgeCode = "V",   accentColor = new Color(0.486f, 0.227f, 0.929f, 1f) },
                new CareerRankData { minLevel = 30, titleTR = "Uluslararası Lojistik Markası", badgeCode = "VI",  accentColor = new Color(0.918f, 0.702f, 0.031f, 1f) }
            };

            regions = new List<RegionData>
            {
                new RegionData
                {
                    regionId = "reg_kucuk_mahalle",
                    regionNameTR = "Küçük Mahalle",
                    subtitleTR = "Başlangıç Bölgesi",
                    contentSummaryTR = "İlk teslimatlar, küçük marketler, restoranlar, ilk motosiklet ve başlangıç görevleri.",
                    unlockRewardSummaryTR = "Başlangıç Bölgesi (Açık) • 1.00x Gelir",
                    requiredLevel = 1,
                    unlockCashReward = 0,
                    unlockGemReward = 0,
                    incomeBonusMultiplier = 1.00f,
                    themeColor = new Color(0.086f, 0.639f, 0.290f, 1f),
                    iconLabel = "01"
                },
                new RegionData
                {
                    regionId = "reg_carsi_merkezi",
                    regionNameTR = "Çarşı Merkezi",
                    subtitleTR = "Yoğun Esnaf Hattı",
                    contentSummaryTR = "Daha yoğun siparişler, yeni esnaf işletmeleri, ikinci araç ve ilk şoför geliştirmeleri.",
                    unlockRewardSummaryTR = "+₺1.200 • +5 Elmas • +%15 Bölge Geliri",
                    requiredLevel = 5,
                    unlockCashReward = 1200,
                    unlockGemReward = 5,
                    incomeBonusMultiplier = 1.15f,
                    themeColor = new Color(0.051f, 0.580f, 0.533f, 1f),
                    iconLabel = "02"
                },
                new RegionData
                {
                    regionId = "reg_sanayi",
                    regionNameTR = "Sanayi Bölgesi",
                    subtitleTR = "Bakım & Teknik Merkez",
                    contentSummaryTR = "Tamir atölyesi, araç bakım sistemi, araç geliştirme ve sanayi görevleri.",
                    unlockRewardSummaryTR = "+₺3.000 • +8 Elmas • +%20 Bölge Geliri",
                    requiredLevel = 10,
                    unlockCashReward = 3000,
                    unlockGemReward = 8,
                    incomeBonusMultiplier = 1.20f,
                    themeColor = new Color(0.961f, 0.520f, 0.043f, 1f),
                    iconLabel = "03"
                },
                new RegionData
                {
                    regionId = "reg_ticaret",
                    regionNameTR = "Ticaret Bölgesi",
                    subtitleTR = "Kurumsal & Yüksek Kazanç",
                    contentSummaryTR = "Büyük işletmeler, kurumsal teslimatlar, yüksek kazançlı siparişler ve yeni personel.",
                    unlockRewardSummaryTR = "+₺7.500 • +12 Elmas • +%25 Bölge Geliri",
                    requiredLevel = 15,
                    unlockCashReward = 7500,
                    unlockGemReward = 12,
                    incomeBonusMultiplier = 1.25f,
                    themeColor = new Color(0.008f, 0.518f, 0.780f, 1f),
                    iconLabel = "04"
                },
                new RegionData
                {
                    regionId = "reg_lojistik_merkezi",
                    regionNameTR = "Lojistik Merkezi",
                    subtitleTR = "Büyük Depo & Otomasyon",
                    contentSummaryTR = "Büyük depo, şoför yönetimi, filo organizasyonu ve otomatik teslimat sistemleri.",
                    unlockRewardSummaryTR = "+₺15.000 • +15 Elmas • +%30 Bölge Geliri",
                    requiredLevel = 20,
                    unlockCashReward = 15000,
                    unlockGemReward = 15,
                    incomeBonusMultiplier = 1.30f,
                    themeColor = new Color(0.486f, 0.227f, 0.929f, 1f),
                    iconLabel = "05"
                },
                new RegionData
                {
                    regionId = "reg_buyuksehir",
                    regionNameTR = "Büyükşehir",
                    subtitleTR = "İkinci Şehir & Uzun Rotalar",
                    contentSummaryTR = "İkinci şehir, yeni harita, yeni müşteriler, daha uzun teslimat rotaları ve büyük işletmeler.",
                    unlockRewardSummaryTR = "+₺35.000 • +25 Elmas • +%40 Bölge Geliri",
                    requiredLevel = 30,
                    unlockCashReward = 35000,
                    unlockGemReward = 25,
                    incomeBonusMultiplier = 1.40f,
                    themeColor = new Color(0.863f, 0.149f, 0.149f, 1f),
                    iconLabel = "06"
                },
                new RegionData
                {
                    regionId = "reg_uluslararasi",
                    regionNameTR = "Uluslararası Bölge",
                    subtitleTR = "Küresel Lojistik Ağı",
                    contentSummaryTR = "Büyük lojistik ağı, özel teslimatlar, üst düzey işletmeler ve endgame görevleri.",
                    unlockRewardSummaryTR = "+₺100.000 • +50 Elmas • +%60 Bölge Geliri",
                    requiredLevel = 40,
                    unlockCashReward = 100000,
                    unlockGemReward = 50,
                    incomeBonusMultiplier = 1.60f,
                    themeColor = new Color(0.918f, 0.702f, 0.031f, 1f),
                    iconLabel = "07"
                }
            };

            featureUnlocks = new List<FeatureUnlockData>
            {
                new FeatureUnlockData { featureId = "feat_starter_moto",     requiredLevel = 1,  titleTR = "İlk Motosiklet & Teslimat",     descriptionTR = "Küçük Mahalle'de ilk kurye operasyonun başlar." },
                new FeatureUnlockData { featureId = "feat_vehicle_gallery",  requiredLevel = 1,  titleTR = "Araç Galerisi",                 descriptionTR = "Yeni araç sınıflarını incele ve filona araç ekle." },
                new FeatureUnlockData { featureId = "feat_profile_stats",    requiredLevel = 2,  titleTR = "Profil & İstatistikler",         descriptionTR = "Detaylı şirket istatistikleri ve kariyer unvanın." },
                new FeatureUnlockData { featureId = "feat_daily_quests",     requiredLevel = 3,  titleTR = "Günlük Görevler",                descriptionTR = "Ekstra para ve XP kazandıran görevler." },
                new FeatureUnlockData { featureId = "feat_first_driver",     requiredLevel = 4,  titleTR = "İlk Şoför",                      descriptionTR = "Personel havuzundan yeni şoför işe alma." },
                new FeatureUnlockData { featureId = "feat_carsi_merkezi",    requiredLevel = 5,  titleTR = "Çarşı Merkezi Bölgesi",          descriptionTR = "Yoğun esnaf siparişleri ve +%15 gelir." },
                new FeatureUnlockData { featureId = "feat_second_vehicle",   requiredLevel = 6,  titleTR = "İkinci Araç Satın Alma",         descriptionTR = "Filona ikinci teslimat aracını ekle." },
                new FeatureUnlockData { featureId = "feat_vehicle_upgrade",  requiredLevel = 7,  titleTR = "Araç Geliştirme",                descriptionTR = "Hız ve kapasite yükseltmeleri." },
                new FeatureUnlockData { featureId = "feat_finance_bank",     requiredLevel = 8,  titleTR = "Finans & Banka",                 descriptionTR = "Gelir çarpanı ve kârlılık takibi." },
                new FeatureUnlockData { featureId = "feat_repair_shop",      requiredLevel = 8,  titleTR = "Tamir Atölyesi",                 descriptionTR = "Seviye 8'de tamir atölyesini inşa edebilirsin." },
                new FeatureUnlockData { featureId = "feat_car_wash",         requiredLevel = 5,  titleTR = "Araç Yıkama Merkezi",            descriptionTR = "Seviye 5'te oto yıkama istasyonunu inşa edebilirsin." },
                new FeatureUnlockData { featureId = "feat_ticaret_bolgesi",  requiredLevel = 15, titleTR = "Ticaret Bölgesi",                descriptionTR = "Kurumsal teslimatlar ve yüksek kazançlı siparişler." },
                new FeatureUnlockData { featureId = "feat_first_depot",      requiredLevel = 17, titleTR = "İlk Depo",                       descriptionTR = "Büyük kargo depolama kapasitesi." },
                new FeatureUnlockData { featureId = "feat_lojistik_merkezi", requiredLevel = 20, titleTR = "Lojistik Merkezi",               descriptionTR = "Büyük depo ve gelişmiş filo organizasyonu." },
                new FeatureUnlockData { featureId = "feat_ads_contracts",    requiredLevel = 22, titleTR = "Reklam & Kurumsal Anlaşmalar",   descriptionTR = "Sürekli kurumsal gelir anlaşmaları." },
                new FeatureUnlockData { featureId = "feat_fleet_management", requiredLevel = 25, titleTR = "Filo Yönetimi",                  descriptionTR = "Üst düzey filo optimizasyonu." },
                new FeatureUnlockData { featureId = "feat_second_city",      requiredLevel = 30, titleTR = "Büyükşehir (2. Şehir)",          descriptionTR = "Yeni şehirde uzun mesafeli yüksek kazançlı rotalar." },
                new FeatureUnlockData { featureId = "feat_big_depot_auto",   requiredLevel = 35, titleTR = "Büyük Depo & Otomasyon",         descriptionTR = "Tam otomatik dağıtım hatları." },
                new FeatureUnlockData { featureId = "feat_intl_logistics",   requiredLevel = 40, titleTR = "Uluslararası Lojistik",          descriptionTR = "Küresel lojistik imparatorluğu!" }
            };

            businesses = new List<BusinessData>
            {
                new BusinessData
                {
                    businessId = "biz_garage",
                    businessNameTR = "Garaj",
                    regionId = "reg_kucuk_mahalle",
                    benefitSummaryTR = "Seviye başına +%6 teslimat geliri ve araç park desteği",
                    requiredLevel = 1,
                    purchaseCost = 600,
                    baseUpgradeCost = 550,
                    upgradeCostGrowth = 1.50f,
                    maxLevel = 30,
                    incomeBonusPerLevel = 0.06f,
                    passiveCashPerMinuteBase = 90,
                    accentColor = new Color(0.086f, 0.639f, 0.290f, 1f)
                },
                new BusinessData
                {
                    businessId = "biz_vehicle_gallery",
                    businessNameTR = "Araç Galerisi",
                    regionId = "reg_carsi_merkezi",
                    benefitSummaryTR = "Yeni araç sınıfları ve seviye başına +%8 filo geliri",
                    requiredLevel = 6,
                    purchaseCost = 1800,
                    baseUpgradeCost = 1400,
                    upgradeCostGrowth = 1.55f,
                    maxLevel = 30,
                    incomeBonusPerLevel = 0.08f,
                    passiveCashPerMinuteBase = 210,
                    accentColor = new Color(0.961f, 0.520f, 0.043f, 1f)
                },
                new BusinessData
                {
                    businessId = "biz_repair_shop",
                    businessNameTR = "Tamir Atölyesi",
                    regionId = "reg_sanayi",
                    benefitSummaryTR = "Araç bakımı, hız koruması ve seviye başına +%10 gelir",
                    requiredLevel = 10,
                    purchaseCost = 4200,
                    baseUpgradeCost = 2800,
                    upgradeCostGrowth = 1.55f,
                    maxLevel = 30,
                    incomeBonusPerLevel = 0.10f,
                    passiveCashPerMinuteBase = 420,
                    accentColor = new Color(0.863f, 0.149f, 0.149f, 1f)
                },
                new BusinessData
                {
                    businessId = "biz_car_wash",
                    businessNameTR = "Araç Yıkama Merkezi",
                    regionId = "reg_sanayi",
                    benefitSummaryTR = "Otomatik araç temizliği ve seviye başına +%10 verimlilik",
                    requiredLevel = 12,
                    purchaseCost = 5500,
                    baseUpgradeCost = 3400,
                    upgradeCostGrowth = 1.55f,
                    maxLevel = 30,
                    incomeBonusPerLevel = 0.10f,
                    passiveCashPerMinuteBase = 520,
                    accentColor = new Color(0.008f, 0.518f, 0.780f, 1f)
                },
                new BusinessData
                {
                    businessId = "biz_hr_office",
                    businessNameTR = "Personel Ofisi",
                    regionId = "reg_ticaret",
                    benefitSummaryTR = "Nitelikli şoför akışı ve seviye başına +%11 kazanç",
                    requiredLevel = 15,
                    purchaseCost = 9500,
                    baseUpgradeCost = 5500,
                    upgradeCostGrowth = 1.58f,
                    maxLevel = 30,
                    incomeBonusPerLevel = 0.11f,
                    passiveCashPerMinuteBase = 850,
                    accentColor = new Color(0.051f, 0.580f, 0.533f, 1f)
                },
                new BusinessData
                {
                    businessId = "biz_depot",
                    businessNameTR = "Depo",
                    regionId = "reg_ticaret",
                    benefitSummaryTR = "Kargo tasnif kapasitesi ve seviye başına +%12 kazanç",
                    requiredLevel = 17,
                    purchaseCost = 14000,
                    baseUpgradeCost = 8200,
                    upgradeCostGrowth = 1.60f,
                    maxLevel = 30,
                    incomeBonusPerLevel = 0.12f,
                    passiveCashPerMinuteBase = 1200,
                    accentColor = new Color(0.392f, 0.455f, 0.545f, 1f)
                },
                new BusinessData
                {
                    businessId = "biz_fuel_station",
                    businessNameTR = "Yakıt İstasyonu",
                    regionId = "reg_lojistik_merkezi",
                    benefitSummaryTR = "Filo yakıt tasarrufu ve seviye başına +%14 gelir",
                    requiredLevel = 20,
                    purchaseCost = 24000,
                    baseUpgradeCost = 14000,
                    upgradeCostGrowth = 1.60f,
                    maxLevel = 30,
                    incomeBonusPerLevel = 0.14f,
                    passiveCashPerMinuteBase = 1950,
                    accentColor = new Color(0.961f, 0.520f, 0.043f, 1f)
                },
                new BusinessData
                {
                    businessId = "biz_logistics_hub",
                    businessNameTR = "Lojistik Merkezi",
                    regionId = "reg_buyuksehir",
                    benefitSummaryTR = "Şehirlerarası dev dağıtım ağı ve seviye başına +%20 gelir",
                    requiredLevel = 30,
                    purchaseCost = 65000,
                    baseUpgradeCost = 35000,
                    upgradeCostGrowth = 1.62f,
                    maxLevel = 30,
                    incomeBonusPerLevel = 0.20f,
                    passiveCashPerMinuteBase = 4800,
                    accentColor = new Color(0.486f, 0.227f, 0.929f, 1f)
                }
            };

            regionQuests = new List<RegionQuestData>
            {
                // 1. Kucuk Mahalle (Lv.1 Depo & Galeri insa gorevleri dahil)
                new RegionQuestData { questId = "q_build_depot", regionId = "reg_kucuk_mahalle", titleTR = "Ana Depoyu İnşa Et", descriptionTR = "Haritadaki Depo inşaat alanına dokunup Sv.1 Depo inşa et.", goalType = RegionQuestGoalType.OwnSpecificBusiness, targetValue = 1, targetKey = "biz_depot", cashReward = 350, xpReward = 80, gemReward = 2 },
                new RegionQuestData { questId = "q_build_gallery", regionId = "reg_kucuk_mahalle", titleTR = "Araç Galerisini İnşa Et", descriptionTR = "Haritadaki Galeri inşaat alanına dokunup Sv.1 Galeri inşa et.", goalType = RegionQuestGoalType.OwnSpecificBusiness, targetValue = 1, targetKey = "biz_vehicle_gallery", cashReward = 650, xpReward = 110, gemReward = 2 },
                new RegionQuestData { questId = "q_mh_1", regionId = "reg_kucuk_mahalle", titleTR = "İlk Paketi Teslim Et", descriptionTR = "Mahallede 1 teslimat tamamla.", goalType = RegionQuestGoalType.DeliveriesCount, targetValue = 1, cashReward = 240, xpReward = 65, gemReward = 1 },
                new RegionQuestData { questId = "q_mh_2", regionId = "reg_kucuk_mahalle", titleTR = "5 Teslimat Tamamla", descriptionTR = "Toplam 5 paket teslim et.", goalType = RegionQuestGoalType.DeliveriesCount, targetValue = 5, cashReward = 500, xpReward = 100, gemReward = 2 },
                new RegionQuestData { questId = "q_mh_3", regionId = "reg_kucuk_mahalle", titleTR = "₺500 Para Kazan", descriptionTR = "Toplamda ₺500 gelir elde et.", goalType = RegionQuestGoalType.TotalMoneyEarned, targetValue = 500, cashReward = 450, xpReward = 110, gemReward = 2 },
                new RegionQuestData { questId = "q_mh_4", regionId = "reg_kucuk_mahalle", titleTR = "İlk Şoförünü İşe Al", descriptionTR = "En az 2 şoföre ulaş.", goalType = RegionQuestGoalType.HiredDriversCount, targetValue = 2, cashReward = 800, xpReward = 145, gemReward = 3 },

                // 2. Carsi Merkezi (Lv.5 Yikama insa gorevi dahil)
                new RegionQuestData { questId = "q_build_carwash", regionId = "reg_carsi_merkezi", titleTR = "Yıkama İstasyonunu İnşa Et", descriptionTR = "Seviye 5'te haritadaki Yıkama alanını inşa et.", goalType = RegionQuestGoalType.OwnSpecificBusiness, targetValue = 1, targetKey = "biz_car_wash", cashReward = 2400, xpReward = 260, gemReward = 5 },
                new RegionQuestData { questId = "q_cm_1", regionId = "reg_carsi_merkezi", titleTR = "10 Teslimat Yap", descriptionTR = "Çarşı hattında 10 teslimata ulaş.", goalType = RegionQuestGoalType.DeliveriesCount, targetValue = 10, cashReward = 1200, xpReward = 175, gemReward = 3 },
                new RegionQuestData { questId = "q_cm_2", regionId = "reg_carsi_merkezi", titleTR = "İkinci Aracını Satın Al", descriptionTR = "Filonda en az 2 araç olsun.", goalType = RegionQuestGoalType.OwnedVehiclesCount, targetValue = 2, cashReward = 1650, xpReward = 210, gemReward = 4 },
                new RegionQuestData { questId = "q_cm_3", regionId = "reg_carsi_merkezi", titleTR = "Araç Galerisini Kur", descriptionTR = "İşletmelerden Araç Galerisi satın al.", goalType = RegionQuestGoalType.OwnSpecificBusiness, targetValue = 1, targetKey = "biz_vehicle_gallery", cashReward = 2100, xpReward = 250, gemReward = 5 },

                // 3. Sanayi Bolgesi
                new RegionQuestData { questId = "q_sn_1", regionId = "reg_sanayi", titleTR = "Tamir Atölyesini Kur", descriptionTR = "Sanayi Bölgesi'nde Tamir Atölyesi aç.", goalType = RegionQuestGoalType.OwnSpecificBusiness, targetValue = 1, targetKey = "biz_repair_shop", cashReward = 3600, xpReward = 330, gemReward = 6 },
                new RegionQuestData { questId = "q_sn_2", regionId = "reg_sanayi", titleTR = "Tamir Atölyesini Geliştir", descriptionTR = "Tamir Atölyesini Sv.2 yap.", goalType = RegionQuestGoalType.UpgradeSpecificBusiness, targetValue = 2, targetKey = "biz_repair_shop", cashReward = 4400, xpReward = 370, gemReward = 6 },
                new RegionQuestData { questId = "q_sn_3", regionId = "reg_sanayi", titleTR = "Araç Geliştirmesi Yap", descriptionTR = "Araç Hız veya Filo seviyesini Sv.3 yap.", goalType = RegionQuestGoalType.VehicleSpeedOrFleetLevel, targetValue = 3, cashReward = 4900, xpReward = 410, gemReward = 7 },

                // 4. Ticaret Bolgesi
                new RegionQuestData { questId = "q_tc_1", regionId = "reg_ticaret", titleTR = "Kurumsal Teslimat: 40 Paket", descriptionTR = "Toplam 40 teslimat tamamla.", goalType = RegionQuestGoalType.DeliveriesCount, targetValue = 40, cashReward = 7800, xpReward = 520, gemReward = 8 },
                new RegionQuestData { questId = "q_tc_2", regionId = "reg_ticaret", titleTR = "Personel Ofisini Kur", descriptionTR = "Ticaret Bölgesi'nde Personel Ofisi aç.", goalType = RegionQuestGoalType.OwnSpecificBusiness, targetValue = 1, targetKey = "biz_hr_office", cashReward = 9800, xpReward = 620, gemReward = 10 },

                // 5. Lojistik Merkezi
                new RegionQuestData { questId = "q_lj_1", regionId = "reg_lojistik_merkezi", titleTR = "Yakıt İstasyonunu Kur", descriptionTR = "Filo için Yakıt İstasyonu aç.", goalType = RegionQuestGoalType.OwnSpecificBusiness, targetValue = 1, targetKey = "biz_fuel_station", cashReward = 18000, xpReward = 920, gemReward = 12 },
                new RegionQuestData { questId = "q_lj_2", regionId = "reg_lojistik_merkezi", titleTR = "Geniş Filo: 5 Araç", descriptionTR = "Toplam 5 araca ulaş.", goalType = RegionQuestGoalType.OwnedVehiclesCount, targetValue = 5, cashReward = 22500, xpReward = 1050, gemReward = 15 },

                // 6. Buyuksehir
                new RegionQuestData { questId = "q_bs_1", regionId = "reg_buyuksehir", titleTR = "Lojistik Merkezini Kur", descriptionTR = "Büyükşehir Lojistik Merkezi'ni kur.", goalType = RegionQuestGoalType.OwnSpecificBusiness, targetValue = 1, targetKey = "biz_logistics_hub", cashReward = 48000, xpReward = 1700, gemReward = 20 },
                new RegionQuestData { questId = "q_bs_2", regionId = "reg_buyuksehir", titleTR = "Metropol Ağı: 120 Teslimat", descriptionTR = "Toplam 120 teslimata ulaş.", goalType = RegionQuestGoalType.DeliveriesCount, targetValue = 120, cashReward = 58000, xpReward = 1950, gemReward = 25 },

                // 7. Uluslararasi Bolge
                new RegionQuestData { questId = "q_ul_1", regionId = "reg_uluslararasi", titleTR = "Lojistik İmparatoru", descriptionTR = "Seviye 40'a ulaş ve imparatorluğu ilan et.", goalType = RegionQuestGoalType.ReachPlayerLevel, targetValue = 40, cashReward = 160000, xpReward = 3200, gemReward = 50 }
            };
        }
    }
}
