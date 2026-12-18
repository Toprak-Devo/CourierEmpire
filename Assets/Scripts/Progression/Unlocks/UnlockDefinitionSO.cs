using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.Progression.Unlocks
{
    [CreateAssetMenu(fileName = "Unlock_New", menuName = "Courier Empire/Unlock Definition")]
    public class UnlockDefinitionSO : ScriptableObject
    {
        public string unlockId;
        public string titleLocKey;
        public int sortOrder;
        public UnlockLogicOperator logicOperator = UnlockLogicOperator.All;
        public List<UnlockConditionSpec> conditions = new List<UnlockConditionSpec>();
    }
}
