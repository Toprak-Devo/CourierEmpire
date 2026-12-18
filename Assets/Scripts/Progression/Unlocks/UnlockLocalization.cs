using System;
using System.Collections.Generic;

namespace CourierEmpire.Progression.Unlocks
{
    public enum UnlockLanguage
    {
        TR = 0,
        EN = 1
    }

    /// <summary>
    /// Unlock kosullari ve kilit adlari icin TR/EN anahtar tabanli yerellestirme tablosu.
    /// </summary>
    public static class UnlockLocalization
    {
        public static UnlockLanguage CurrentLanguage { get; set; } = UnlockLanguage.TR;

        private static readonly Dictionary<string, string> Tr = new Dictionary<string, string>(32, StringComparer.Ordinal)
        {
            { "unlock.gallery.title", "Araç Galerisi" },
            { "unlock.warehouse.title", "Depo Merkezi" },
            { "unlock.carwash.title", "Oto Yıkama" },
            { "unlock.quests.title", "Görevler" },

            { "cond.player_level", "Oyuncu Seviyesi {0}/{1}" },
            { "cond.reputation", "İtibar {0}/{1}" },
            { "cond.satisfaction", "Memnuniyet %{0}/%{1}" },
            { "cond.subsystem.fleet", "Filo Seviyesi {0}/{1}" },
            { "cond.subsystem.carwash", "Yıkama Seviyesi {0}/{1}" },
            { "cond.subsystem.warehouse", "Depo Seviyesi {0}/{1}" },
            { "cond.subsystem.repairshop", "Atölye Seviyesi {0}/{1}" },
            { "cond.quest_count", "Tamamlanan Görev {0}/{1}" },
            { "cond.quest_id", "Görev: {2} ({0}/{1})" },
            { "cond.total_investment", "Toplam Yatırım ₺{0}/₺{1}" },
            { "cond.deliveries", "Teslimat {0}/{1}" },

            { "ui.locked_unknown", "?" },
            { "ui.next_goal", "Sonraki Hedef" },
            { "ui.unlocked_toast", "Yeni Kilit Açıldı: {0}" },
            { "ui.logic.all", "Tüm koşullar gerekli" },
            { "ui.logic.any", "Koşullardan biri yeterli" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(32, StringComparer.Ordinal)
        {
            { "unlock.gallery.title", "Vehicle Gallery" },
            { "unlock.warehouse.title", "Warehouse Hub" },
            { "unlock.carwash.title", "Car Wash" },
            { "unlock.quests.title", "Quests" },

            { "cond.player_level", "Player Level {0}/{1}" },
            { "cond.reputation", "Reputation {0}/{1}" },
            { "cond.satisfaction", "Satisfaction {0}%/{1}%" },
            { "cond.subsystem.fleet", "Fleet Level {0}/{1}" },
            { "cond.subsystem.carwash", "Car Wash Level {0}/{1}" },
            { "cond.subsystem.warehouse", "Warehouse Level {0}/{1}" },
            { "cond.subsystem.repairshop", "Repair Shop Level {0}/{1}" },
            { "cond.quest_count", "Quests Completed {0}/{1}" },
            { "cond.quest_id", "Quest: {2} ({0}/{1})" },
            { "cond.total_investment", "Total Investment ${0}/${1}" },
            { "cond.deliveries", "Deliveries {0}/{1}" },

            { "ui.locked_unknown", "?" },
            { "ui.next_goal", "Next Goal" },
            { "ui.unlocked_toast", "Unlocked: {0}" },
            { "ui.logic.all", "All conditions required" },
            { "ui.logic.any", "Any condition unlocks" }
        };

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            var map = CurrentLanguage == UnlockLanguage.EN ? En : Tr;
            if (map.TryGetValue(key, out string val)) return val;
            if (Tr.TryGetValue(key, out string fallback)) return fallback;
            return key;
        }

        public static string FormatProgress(in UnlockConditionProgress p)
        {
            string pattern = Get(p.LocKey);
            string curStr = p.Current.ToString("N0");
            string tgtStr = p.Target.ToString("N0");
            return string.Format(pattern, curStr, tgtStr, p.TargetId ?? string.Empty);
        }
    }
}
