using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Company;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.UI
{
    /// <summary>
    /// CourierEmpireHomeController (UI Toolkit) ile mevcut Courier Empire oyun sistemleri arasındaki
    /// veri ve aksiyon köprüsü. Sahnede olmayan sistemler için sahte veri veya sahte işlev üretmez.
    /// </summary>
    [RequireComponent(typeof(CourierEmpireHomeController))]
    public class CourierEmpireHomePresenter : MonoBehaviour
    {
        private const float XP_PER_DELIVERY = 100f;
        private const float XP_PER_LEVEL = 1200f;

        private CourierEmpireHomeController _view;
        private string _activeNavId = "home";

        private void Awake()
        {
            _view = GetComponent<CourierEmpireHomeController>();
        }

        private void OnEnable()
        {
            if (_view != null)
            {
                _view.DeliverClicked += HandleDeliverClicked;
                _view.NavigationClicked += HandleNavigationClicked;
            }
            SubscribeGameManagers();
            RefreshView();
        }

        private void OnDisable()
        {
            if (_view != null)
            {
                _view.DeliverClicked -= HandleDeliverClicked;
                _view.NavigationClicked -= HandleNavigationClicked;
            }
            UnsubscribeGameManagers();
        }

        private void SubscribeGameManagers()
        {
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
                EconomyManager.Instance.OnUpgradesChanged += RefreshView;
            }
            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted += HandleOrderCompleted;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += RefreshView;
            if (OperationsManager.Instance != null)
                OperationsManager.Instance.OnOperationsChanged += RefreshView;
            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnXpChanged += HandleXpChanged;
        }

        private void UnsubscribeGameManagers()
        {
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
                EconomyManager.Instance.OnUpgradesChanged -= RefreshView;
            }
            if (DeliveryManager.Instance != null)
                DeliveryManager.Instance.OnOrderCompleted -= HandleOrderCompleted;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= RefreshView;
            if (OperationsManager.Instance != null)
                OperationsManager.Instance.OnOperationsChanged -= RefreshView;
            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnXpChanged -= HandleXpChanged;
        }

        private void HandleMoneyChanged(double _) => RefreshView();
        private void HandleOrderCompleted(DeliveryOrder _) => RefreshView();
        private void HandleXpChanged(int _, int __, int ___) => RefreshView();

        public void RefreshView()
        {
            if (_view == null) return;

            var eco = EconomyManager.Instance;
            var fleet = FleetManager.Instance;
            var del = DeliveryManager.Instance;
            var ops = OperationsManager.Instance;

            _view.SetActiveNav(_activeNavId);

            // 1. Bakiye & Saatlik Gelir (gerçek yöneticiler yoksa 0 gösterilir, sahte veri üretilmez)
            double balance = eco != null ? eco.CurrentMoney : 0;
            double hourlyIncome = (OfflineManager.Instance != null && eco != null && fleet != null)
                ? OfflineManager.Instance.CalculateEarningsForDuration(3600)
                : 0;

            _view.SetBalance(balance);
            _view.SetHourlyIncome(hourlyIncome);

            // 2. Seviye & XP
            var lvlSys = PlayerLevelSystem.Instance;
            int level = lvlSys != null ? lvlSys.CurrentLevel : (fleet != null ? fleet.GetCompanyLevel() : 1);
            int completedDeliveries = del != null ? del.CompletedDeliveriesCount : 0;
            float currentXp = lvlSys != null ? lvlSys.CurrentXp : (completedDeliveries % 12) * XP_PER_DELIVERY;
            float maxXp = lvlSys != null ? lvlSys.XpToNextLevel : XP_PER_LEVEL;

            _view.SetLevel(level);
            _view.SetXp(currentXp, maxXp);

            // 3. Aktif Görev & Ana Buton (sahte manuel teslimat aksiyonu oluşturulmaz)
            if (ops == null)
            {
                _view.SetQuest("İzole test sahnesi (oyun yöneticileri bağlı değil)");
                _view.SetDeliverButtonState("TESLİMATA BAŞLA", false);
                return;
            }

            QuestDefinition q = ops.GetCurrentQuest();
            if (q == null)
            {
                _view.SetQuest("Tüm görevler tamamlandı!");
                _view.SetDeliverButtonState("OTOMATİK TESLİMAT AKTİF", false);
                return;
            }

            ops.GetCurrentQuestProgress(out string progLabel);
            bool questDone = ops.IsCurrentQuestCompleted();
            _view.SetQuest($"{q.titleTR} ({progLabel})");

            if (questDone)
            {
                _view.SetDeliverButtonState("SÜRPRİZ ÖDÜLÜ AL!", true);
            }
            else
            {
                // Mevcut sistemde teslimatlar kuryelerce otomatik yapılır; manuel teslimat başlatma yoktur.
                _view.SetDeliverButtonState("OTOMATİK TESLİMAT AKTİF", false);
            }
        }

        private void HandleDeliverClicked()
        {
            var ops = OperationsManager.Instance;
            if (ops != null && ops.IsCurrentQuestCompleted())
            {
                if (ops.TryClaimQuestReward(out ClaimedRewardInfo reward))
                {
                    AudioManager.Instance?.PlayCoin();
                    SaveManager.Instance?.SaveGame();
                    RefreshView();
                    UIManager.Instance?.ShowRewardCelebration(reward);
                }
                return;
            }

            Debug.Log("[CourierEmpireHomePresenter] Manuel teslimat başlatma sistemi henüz mevcut değil (teslimatlar kuryeler tarafından otomatik yürütülür).");
        }

        private void HandleNavigationClicked(string tabId)
        {
            _activeNavId = tabId;
            _view?.SetActiveNav(tabId);
            AudioManager.Instance?.PlayClick();

            if (UIManager.Instance == null)
            {
                Debug.Log($"[CourierEmpireHomePresenter] Navigasyon seçildi: '{tabId}' (izole test sahnesinde UIManager bağlı değil).");
                return;
            }

            switch (tabId)
            {
                case "home":
                    UIManager.Instance.SwitchTab(GameTab.Home);
                    break;
                case "fleet":
                    UIManager.Instance.SwitchTab(GameTab.Vehicles);
                    break;
                case "business":
                    UIManager.Instance.SwitchTab(GameTab.Warehouses);
                    break;
                case "finance":
                case "more":
                    UIManager.Instance.SwitchTab(GameTab.Profile);
                    break;
                default:
                    Debug.LogWarning($"[CourierEmpireHomePresenter] Tanımsız navigasyon kimliği: {tabId}");
                    break;
            }
        }
    }
}
