using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Company
{
    [Serializable]
    public class ManagerCardData
    {
        public string id;
        public string titleTR;
        public string titleEN;
        public string descTR;
        public double hireCost;
        public bool isHired;
    }

    [Serializable]
    public class QuestDefinition
    {
        public string titleTR;
        public string titleEN;
        public int targetDeliveries;
        public int targetCouriers;
        public double cashReward;
    }

    public class OperationsManager : MonoBehaviour
    {
        public static OperationsManager Instance { get; private set; }

        public List<ManagerCardData> Managers { get; private set; } = new List<ManagerCardData>
        {
            new ManagerCardData { id = "mgr_speed", titleTR = "Baş Lojistik Şefi", titleEN = "Chief Logistics Lead", descTR = "Tüm Filo Hızı +%25", hireCost = 7500, isHired = false },
            new ManagerCardData { id = "mgr_income", titleTR = "Finans Direktörü", titleEN = "Finance Director", descTR = "Tüm Teslimat Geliri +%40", hireCost = 15000, isHired = false },
            new ManagerCardData { id = "mgr_vip", titleTR = "VIP Müşteri Temsilcisi", titleEN = "VIP Account Manager", descTR = "Her 15sn +₺750 Pasif Prim", hireCost = 25000, isHired = false }
        };

        private readonly List<QuestDefinition> _quests = new List<QuestDefinition>
        {
            new QuestDefinition { titleTR = "İlk Adım: 5 Teslimat Yap", titleEN = "First Step: 5 Deliveries", targetDeliveries = 5, targetCouriers = 1, cashReward = 1500 },
            new QuestDefinition { titleTR = "Ekibi Büyüt: 2 Kuryeye Ulaş", titleEN = "Grow Team: Reach 2 Couriers", targetDeliveries = 5, targetCouriers = 2, cashReward = 3000 },
            new QuestDefinition { titleTR = "Seri Dağıtım: 20 Teslimat Yap", titleEN = "Fast Dispatch: 20 Deliveries", targetDeliveries = 20, targetCouriers = 2, cashReward = 6500 },
            new QuestDefinition { titleTR = "Geniş Filo: 4 Kuryeye Ulaş", titleEN = "Wide Fleet: Reach 4 Couriers", targetDeliveries = 20, targetCouriers = 4, cashReward = 14000 },
            new QuestDefinition { titleTR = "Şehir Lideri: 60 Teslimat Yap", titleEN = "City Leader: 60 Deliveries", targetDeliveries = 60, targetCouriers = 4, cashReward = 30000 },
            new QuestDefinition { titleTR = "Lojistik Devi: 150 Teslimat Yap", titleEN = "Logistics Giant: 150 Deliveries", targetDeliveries = 150, targetCouriers = 6, cashReward = 75000 }
        };

        public int CurrentQuestIndex { get; private set; }
        public int TotalQuestCount => _quests.Count;
        public event Action OnOperationsChanged;

        private float _vipBonusTimer;

        public float ManagerSpeedMultiplier => Managers[0].isHired ? 1.25f : 1.0f;
        public float ManagerIncomeMultiplier => Managers[1].isHired ? 1.40f : 1.0f;
        public bool IsVipPassiveActive => Managers[2].isHired;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            LoadLegacyPrefsFallback();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (Managers[2].isHired && EconomyManager.Instance != null)
            {
                _vipBonusTimer += Time.deltaTime;
                if (_vipBonusTimer >= 15f)
                {
                    _vipBonusTimer = 0f;
                    EconomyManager.Instance.AddMoney(750);
                }
            }
        }

        public bool TryHireManager(int index)
        {
            if (index < 0 || index >= Managers.Count) return false;
            var mgr = Managers[index];
            if (mgr.isHired) return false;

            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(mgr.hireCost))
                return false;

            mgr.isHired = true;

            // Hiz yoneticisi ise alindiginda mevcut filonun hizini aninda guncelle
            if (mgr.id == "mgr_speed")
            {
                FleetManager.Instance?.RefreshAllCourierSpeeds();
            }

            OnOperationsChanged?.Invoke();
            return true;
        }

        public QuestDefinition GetCurrentQuest()
        {
            if (CurrentQuestIndex < 0 || CurrentQuestIndex >= _quests.Count) return null;
            return _quests[CurrentQuestIndex];
        }

        public bool IsCurrentQuestCompleted()
        {
            QuestDefinition q = GetCurrentQuest();
            if (q == null) return false;

            int deliveries = DeliveryManager.Instance != null ? DeliveryManager.Instance.CompletedDeliveriesCount : 0;
            int couriers = FleetManager.Instance != null ? FleetManager.Instance.ActiveCourierCount : 1;

            return deliveries >= q.targetDeliveries && couriers >= q.targetCouriers;
        }

        public float GetCurrentQuestProgress(out string progressLabel)
        {
            QuestDefinition q = GetCurrentQuest();
            if (q == null)
            {
                progressLabel = "TAMAMLANDI";
                return 1f;
            }

            int deliveries = DeliveryManager.Instance != null ? DeliveryManager.Instance.CompletedDeliveriesCount : 0;
            int couriers = FleetManager.Instance != null ? FleetManager.Instance.ActiveCourierCount : 1;

            // Eger teslimat hedefi zaten dolduysa kurye hedefini goster
            if (deliveries >= q.targetDeliveries && couriers < q.targetCouriers)
            {
                progressLabel = $"{couriers} / {q.targetCouriers} Kurye";
                return Mathf.Clamp01((float)couriers / Mathf.Max(1, q.targetCouriers));
            }

            float delProg = Mathf.Clamp01((float)deliveries / Mathf.Max(1, q.targetDeliveries));
            float courProg = Mathf.Clamp01((float)couriers / Mathf.Max(1, q.targetCouriers));
            progressLabel = q.targetCouriers > 1 && couriers < q.targetCouriers
                ? $"{Mathf.Min(deliveries, q.targetDeliveries)}/{q.targetDeliveries} Tes. • {couriers}/{q.targetCouriers} Kurye"
                : $"{Mathf.Min(deliveries, q.targetDeliveries)} / {q.targetDeliveries}";

            return (delProg + courProg) * 0.5f;
        }

        public bool TryClaimQuestReward()
        {
            if (!IsCurrentQuestCompleted()) return false;
            QuestDefinition q = GetCurrentQuest();

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddMoney(q.cashReward);
            }

            CurrentQuestIndex++;
            OnOperationsChanged?.Invoke();
            return true;
        }

        public List<string> GetHiredManagerIds()
        {
            var ids = new List<string>();
            for (int i = 0; i < Managers.Count; i++)
            {
                if (Managers[i].isHired) ids.Add(Managers[i].id);
            }
            return ids;
        }

        public void LoadState(List<string> hiredIds, int questIndex)
        {
            for (int i = 0; i < Managers.Count; i++)
            {
                Managers[i].isHired = hiredIds != null && hiredIds.Contains(Managers[i].id);
            }
            CurrentQuestIndex = Mathf.Clamp(questIndex, 0, _quests.Count);
            OnOperationsChanged?.Invoke();
        }

        public void ResetOperations()
        {
            for (int i = 0; i < Managers.Count; i++)
            {
                Managers[i].isHired = false;
                PlayerPrefs.DeleteKey("CE_MGR_" + Managers[i].id);
            }
            CurrentQuestIndex = 0;
            _vipBonusTimer = 0f;
            PlayerPrefs.DeleteKey("CE_QUEST_IDX");
            PlayerPrefs.Save();
            OnOperationsChanged?.Invoke();
        }

        private void LoadLegacyPrefsFallback()
        {
            for (int i = 0; i < Managers.Count; i++)
            {
                Managers[i].isHired = PlayerPrefs.GetInt("CE_MGR_" + Managers[i].id, 0) == 1;
            }
            CurrentQuestIndex = Mathf.Clamp(PlayerPrefs.GetInt("CE_QUEST_IDX", 0), 0, _quests.Count);
        }
    }
}
