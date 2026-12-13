using System;
using UnityEngine;
using CourierEmpire.CarWash;
using CourierEmpire.Delivery;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Economy
{
    public class OfflineManager : MonoBehaviour
    {
        public static OfflineManager Instance { get; private set; }

        [Header("Offline Kazanc Ayarlari")]
        [SerializeField] private double maxOfflineSeconds = 8 * 3600;
        [SerializeField] private double minOfflineSecondsToShowPopup = 30;
        [SerializeField] private float offlineEfficiencyRate = 0.65f;

        public event Action<TimeSpan, double> OnOfflineEarningsCalculated;

        public bool HasPendingOfflinePopup { get; private set; }
        public TimeSpan PendingOfflineDuration { get; private set; }
        public double PendingOfflineReward { get; private set; }

        private long _pausedAtUtcTicks;
        private bool _checkedOnStartup;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void CheckOfflineEarningsOnStartup()
        {
            if (_checkedOnStartup) return;
            _checkedOnStartup = true;

            if (SaveManager.Instance == null || !SaveManager.Instance.HasSavedData) return;
            GameSaveData data = SaveManager.Instance.LoadedData;
            if (data == null || data.lastSaveUtcTicks <= 0) return;

            ProcessElapsedOfflineSince(data.lastSaveUtcTicks);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                _pausedAtUtcTicks = DateTime.UtcNow.Ticks;
            }
            else if (_pausedAtUtcTicks > 0)
            {
                long sinceTicks = _pausedAtUtcTicks;
                _pausedAtUtcTicks = 0;
                ProcessElapsedOfflineSince(sinceTicks);
            }
        }

        private void ProcessElapsedOfflineSince(long fromUtcTicks)
        {
            long nowTicks = DateTime.UtcNow.Ticks;
            long diffTicks = nowTicks - fromUtcTicks;
            if (diffTicks <= 0) return;

            double elapsedSeconds = TimeSpan.FromTicks(diffTicks).TotalSeconds;
            if (elapsedSeconds <= 1.0) return;

            double clampedSeconds = Math.Min(elapsedSeconds, maxOfflineSeconds);

            // Offline sureyi Oto Yikama isletmesine de uygula (devam eden yikamalar ve kuyruk guncellenir)
            CarWashManager.Instance?.ProcessOfflineTime(clampedSeconds);

            if (elapsedSeconds < minOfflineSecondsToShowPopup) return;

            double earned = CalculateEarningsForDuration(clampedSeconds);

            if (earned > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddMoney(earned);
                SaveManager.Instance?.SaveGame();

                TimeSpan duration = TimeSpan.FromSeconds(clampedSeconds);
                PendingOfflineDuration = duration;
                PendingOfflineReward = earned;
                HasPendingOfflinePopup = true;
                OnOfflineEarningsCalculated?.Invoke(duration, earned);
            }
        }

        public void AcknowledgeOfflinePopup()
        {
            HasPendingOfflinePopup = false;
            PendingOfflineReward = 0;
            PendingOfflineDuration = TimeSpan.Zero;
        }

        public double CalculateEarningsForDuration(double seconds)
        {
            int couriers = FleetManager.Instance != null ? Mathf.Max(1, FleetManager.Instance.ActiveCourierCount) : 1;
            float speed = FleetManager.Instance != null ? Mathf.Max(2f, FleetManager.Instance.CurrentCourierSpeed) : 5.5f;
            float globalMult = EconomyManager.Instance != null ? EconomyManager.Instance.GetGlobalIncomeMultiplier() : 1f;
            float avgFleetMult = FleetManager.Instance != null ? FleetManager.Instance.GetAverageActiveVehicleRewardMultiplier() : 1f;
            double avgBase = DeliveryManager.Instance != null ? DeliveryManager.Instance.GetAverageBaseDeliveryReward() : 65.0;

            double avgTripSeconds = Math.Max(4.0, 75.0 / speed);
            double deliveriesPerSecond = couriers / avgTripSeconds;
            double rewardPerDelivery = Math.Max(45.0, avgBase * globalMult * avgFleetMult);

            double total = deliveriesPerSecond * rewardPerDelivery * seconds * offlineEfficiencyRate;
            return Math.Round(total);
        }

#if UNITY_EDITOR
        public void SimulateTwoHoursOffline()
        {
            double simulatedSeconds = 2 * 3600;
            CarWashManager.Instance?.ProcessOfflineTime(simulatedSeconds);
            double earned = CalculateEarningsForDuration(simulatedSeconds);
            if (earned > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddMoney(earned);
                TimeSpan duration = TimeSpan.FromSeconds(simulatedSeconds);
                PendingOfflineDuration = duration;
                PendingOfflineReward = earned;
                HasPendingOfflinePopup = true;
                OnOfflineEarningsCalculated?.Invoke(duration, earned);
            }
        }
#endif
    }
}
