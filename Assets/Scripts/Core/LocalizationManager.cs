using System;
using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.Core
{
    public class LocalizationManager : MonoBehaviour
    {
        public static LocalizationManager Instance { get; private set; }

        public bool IsTurkish { get; private set; } = true;
        public event Action OnLanguageChanged;

        private readonly Dictionary<string, (string tr, string en)> _dict = new Dictionary<string, (string, string)>
        {
            { "tab_city", ("Sehir", "City") },
            { "tab_orders", ("Siparis", "Orders") },
            { "tab_fleet", ("Filo", "Fleet") },
            { "tab_regions", ("Bolge", "Regions") },
            { "tab_company", ("Sirket", "Company") },
            { "tab_finance", ("Finans", "Finance") },
            { "tab_settings", ("Ayar", "Settings") },
            { "quick_hire", ("HIZLI KURYE AL", "QUICK HIRE") },
            { "quick_express", ("EKSPRES TESLIMAT (+500 TL)", "EXPRESS BONUS (+500)") },
            { "hdr_orders", ("TESLIMAT HATLARI", "DELIVERY ROUTES") },
            { "hdr_fleet", ("FILO VE YONETICILER", "FLEET & MANAGERS") },
            { "hdr_regions", ("SEHIR BOLGELERI", "CITY DISTRICTS") },
            { "hdr_company", ("SIRKET VE GOREVLER", "COMPANY & QUESTS") },
            { "hdr_finance", ("FINANSAL BILANCO", "FINANCIAL SHEET") },
            { "hdr_settings", ("OYUN AYARLARI", "GAME SETTINGS") },
            { "welcome_title", ("HOS GELDIN!", "WELCOME BACK!") },
            { "collect_btn", ("KAZANCI TOPLA", "COLLECT EARNINGS") }
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            IsTurkish = PlayerPrefs.GetInt("CE_LANG_TR", 1) == 1;
        }

        public void ToggleLanguage()
        {
            IsTurkish = !IsTurkish;
            PlayerPrefs.SetInt("CE_LANG_TR", IsTurkish ? 1 : 0);
            PlayerPrefs.Save();
            OnLanguageChanged?.Invoke();
        }

        public string Get(string key)
        {
            if (_dict.TryGetValue(key, out var pair))
            {
                return IsTurkish ? pair.tr : pair.en;
            }
            return key;
        }
    }
}