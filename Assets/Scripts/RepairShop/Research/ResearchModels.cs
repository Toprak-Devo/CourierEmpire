using System;
using System.Collections.Generic;

namespace CourierEmpire.RepairShop.Research
{
    public enum ResearchBranch
    {
        Speed = 0,
        Quality = 1,
        Volume = 2
    }

    [Serializable]
    public class ActiveResearchJob
    {
        public string nodeId;
        public float remainingSeconds;
        public float totalSeconds;
    }

    /// <summary>
    /// Atolye Ar-Ge / Yetenek agaci durumunu mevcut kayit sisteminden ayri tutan POCO sinifi.
    /// </summary>
    [Serializable]
    public class ResearchStatePOCO
    {
        // TODO(SAVE): Persist ResearchStatePOCO via SaveManager when save migration is approved.
        public List<string> completedNodeIds = new List<string>();
        public ActiveResearchJob activeJob = new ActiveResearchJob();
    }
}
