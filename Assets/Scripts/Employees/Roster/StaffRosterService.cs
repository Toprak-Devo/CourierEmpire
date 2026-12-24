using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;

namespace CourierEmpire.Employees.Roster
{
    /// <summary>
    /// Filo, Yikama ve Atolye personel kartlarini tek catida toplayan, kart ekleme,
    /// birlestirme (merge) ve sozlesme/dispatch icin ozellik sorgulama servisi.
    /// </summary>
    public class StaffRosterService : MonoBehaviour
    {
        public static StaffRosterService Instance { get; private set; }

        [SerializeField] private StaffRosterConfigSO config;
        private readonly StaffRosterStatePOCO _state = new StaffRosterStatePOCO();
        private readonly Dictionary<string, StaffCharacterDef> _defs = new Dictionary<string, StaffCharacterDef>(8, StringComparer.Ordinal);

        public StaffRosterStatePOCO State => _state;
        public StaffRosterConfigSO Config => config;

        public event Action OnRosterChanged;
        public event Action<string, int> OnStaffMerged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (config == null)
                config = Resources.Load<StaffRosterConfigSO>("Configs/DefaultStaffRosterConfig")
                    ?? StaffRosterConfigSO.CreateDefaultRuntime();

            RebuildLookup();
            SeedStarterCards();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void RebuildLookup()
        {
            _defs.Clear();
            if (config == null || config.characters == null) return;
            for (int i = 0; i < config.characters.Count; i++)
            {
                var c = config.characters[i];
                if (c != null && !string.IsNullOrEmpty(c.staffId))
                    _defs[c.staffId] = c;
            }
        }

        private void SeedStarterCards()
        {
            if (_state.ownedCards.Count > 0) return;
            AddCardCopies("st_ali", 1);
            AddCardCopies("st_mert", 1);
        }

        public void AddCardCopies(string staffId, int amount)
        {
            if (amount <= 0 || !_defs.ContainsKey(staffId)) return;
            OwnedStaffCard card = FindOwned(staffId);
            if (card == null)
            {
                card = new OwnedStaffCard { staffId = staffId, level = 1, copies = amount, isAssigned = false };
                _state.ownedCards.Add(card);
            }
            else
            {
                card.copies += amount;
            }
            OnRosterChanged?.Invoke();
        }

        public int GetRequiredCopiesForMerge(string staffId)
        {
            if (!_defs.TryGetValue(staffId, out var def)) return 999;
            OwnedStaffCard card = FindOwned(staffId);
            int lv = card != null ? card.level : 1;
            return def.baseCopiesToMerge + (lv - 1);
        }

        public double GetMergeCost(string staffId)
        {
            if (!_defs.TryGetValue(staffId, out var def)) return 0;
            OwnedStaffCard card = FindOwned(staffId);
            int lv = card != null ? card.level : 1;
            return Math.Round(def.mergeCashCostBase * Math.Pow(1.65, lv - 1));
        }

        public bool TryMergeStaff(string staffId)
        {
            if (!_defs.TryGetValue(staffId, out var def)) return false;
            OwnedStaffCard card = FindOwned(staffId);
            if (card == null || card.level >= def.maxLevel) return false;

            int need = GetRequiredCopiesForMerge(staffId);
            if (card.copies < need) return false;

            double cost = GetMergeCost(staffId);
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(cost)) return false;

            card.copies -= need;
            card.level++;
            OnStaffMerged?.Invoke(staffId, card.level);
            OnRosterChanged?.Invoke();
            return true;
        }

        public float GetRoleTotalBonus(StaffRole role)
        {
            float total = 0f;
            for (int i = 0; i < _state.ownedCards.Count; i++)
            {
                var card = _state.ownedCards[i];
                if (!_defs.TryGetValue(card.staffId, out var def) || def.role != role) continue;
                total += def.baseSkillBonus + (card.level - 1) * def.bonusPerLevel;
            }
            return total;
        }

        public bool HasTrait(StaffTrait trait, int minLevel = 1)
        {
            for (int i = 0; i < _state.ownedCards.Count; i++)
            {
                var card = _state.ownedCards[i];
                if (card.level < minLevel) continue;
                if (_defs.TryGetValue(card.staffId, out var def) && def.trait == trait)
                    return true;
            }
            return false;
        }

        private OwnedStaffCard FindOwned(string staffId)
        {
            for (int i = 0; i < _state.ownedCards.Count; i++)
                if (_state.ownedCards[i].staffId == staffId) return _state.ownedCards[i];
            return null;
        }
    }
}
