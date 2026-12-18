using System;
using System.Collections.Generic;

namespace CourierEmpire.Progression.Unlocks
{
    /// <summary>
    /// Acilmis kilit durumunu mevcut Save sisteminden bagimsiz tutan POCO.
    /// </summary>
    [Serializable]
    public sealed class UnlockStatePOCO
    {
        // TODO(SAVE): Kayit sistemi entegre edildiginde UnlockedIds listesini kalici depoya bagla.
        private readonly HashSet<string> _unlockedIds = new HashSet<string>(StringComparer.Ordinal);

        public IReadOnlyCollection<string> UnlockedIds => _unlockedIds;

        public bool Contains(string unlockId)
        {
            return !string.IsNullOrEmpty(unlockId) && _unlockedIds.Contains(unlockId);
        }

        public bool MarkUnlocked(string unlockId)
        {
            if (string.IsNullOrEmpty(unlockId)) return false;
            return _unlockedIds.Add(unlockId);
        }

        public void Clear()
        {
            _unlockedIds.Clear();
        }
    }
}
