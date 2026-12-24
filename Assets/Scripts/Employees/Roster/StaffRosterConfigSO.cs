using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.Employees.Roster
{
    [Serializable]
    public class StaffCharacterDef
    {
        public string staffId;
        public string nameLocKey;
        public StaffRole role;
        public StaffRarity rarity;
        public StaffTrait trait;
        public float baseSkillBonus = 0.08f;
        public float bonusPerLevel = 0.04f;
        public int baseCopiesToMerge = 2;
        public double mergeCashCostBase = 1500;
        public int maxLevel = 10;
    }

    /// <summary>
    /// Filo, Yikama ve Atolye icin ortak personel kartlari ve merge dengesi (Remote Config uyumlu).
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultStaffRosterConfig", menuName = "Courier Empire/Staff Roster Config")]
    public class StaffRosterConfigSO : ScriptableObject
    {
        public List<StaffCharacterDef> characters = new List<StaffCharacterDef>();

        public static StaffRosterConfigSO CreateDefaultRuntime()
        {
            var cfg = CreateInstance<StaffRosterConfigSO>();
            cfg.characters = new List<StaffCharacterDef>
            {
                new StaffCharacterDef { staffId = "st_ali",    nameLocKey = "staff.ali",    role = StaffRole.Fleet,      rarity = StaffRarity.Common, trait = StaffTrait.Speedster,   baseSkillBonus = 0.06f, bonusPerLevel = 0.03f, baseCopiesToMerge = 2, mergeCashCostBase = 1000 },
                new StaffCharacterDef { staffId = "st_elif",   nameLocKey = "staff.elif",   role = StaffRole.Fleet,      rarity = StaffRarity.Rare,   trait = StaffTrait.Careful,     baseSkillBonus = 0.10f, bonusPerLevel = 0.04f, baseCopiesToMerge = 2, mergeCashCostBase = 1800 },
                new StaffCharacterDef { staffId = "st_mert",   nameLocKey = "staff.mert",   role = StaffRole.CarWash,    rarity = StaffRarity.Common, trait = StaffTrait.Detailer,    baseSkillBonus = 0.08f, bonusPerLevel = 0.035f, baseCopiesToMerge = 2, mergeCashCostBase = 1200 },
                new StaffCharacterDef { staffId = "st_selin",  nameLocKey = "staff.selin",  role = StaffRole.RepairShop, rarity = StaffRarity.Epic,   trait = StaffTrait.MechanicPro, baseSkillBonus = 0.14f, bonusPerLevel = 0.05f, baseCopiesToMerge = 3, mergeCashCostBase = 2600 }
            };
            return cfg;
        }
    }
}
