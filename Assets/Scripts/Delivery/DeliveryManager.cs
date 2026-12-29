using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;

namespace CourierEmpire.Delivery
{
    public enum OrderStatus
    {
        Waiting,
        Accepted,
        InProgress,
        Completed
    }

    public enum OrderCargoType
    {
        Standard = 0,
        Express = 1,
        Fragile = 2,
        ColdChain = 3,
        Heavy = 4
    }

    [Serializable]
    public class DeliveryRoute
    {
        public string destinationName;
        public double baseReward = 110;
        public List<Transform> waypoints = new List<Transform>();
    }

    [Serializable]
    public class DeliveryOrder
    {
        public int orderId;
        public DeliveryRoute route;
        public double reward;
        public OrderStatus status;
        public bool isUrgent;
        public float urgentTimeLimit;
        public string urgentOfferId;
        public string regionId;
        public OrderCargoType cargoType;

        public void Reset(
            int id,
            DeliveryRoute targetRoute,
            double orderReward,
            bool urgent = false,
            float timeLimit = 0f,
            string offerId = "",
            string targetRegionId = "",
            OrderCargoType targetCargoType = OrderCargoType.Standard)
        {
            orderId = id;
            route = targetRoute;
            reward = orderReward;
            status = OrderStatus.Accepted;
            isUrgent = urgent;
            urgentTimeLimit = timeLimit;
            urgentOfferId = offerId ?? "";
            regionId = targetRegionId ?? "";
            cargoType = targetCargoType;
        }
    }

    public class DeliveryManager : MonoBehaviour
    {
        public static DeliveryManager Instance { get; private set; }

        [Header("Teslimat Rotalari")]
        [SerializeField] private List<DeliveryRoute> availableRoutes = new List<DeliveryRoute>();
        [SerializeField] private double defaultDeliveryReward = 110;

        public int CompletedDeliveriesCount { get; private set; }
        public event Action<DeliveryOrder> OnOrderCompleted;
        public event Action<int> OnDeliveryCountChanged;

        private readonly Queue<DeliveryOrder> _orderPool = new Queue<DeliveryOrder>(16);
        private int _routeIndex;
        private int _nextOrderId = 1;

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

        public void SetRoutes(List<DeliveryRoute> routes)
        {
            availableRoutes = routes;
        }

        public void LoadState(int completedCount)
        {
            CompletedDeliveriesCount = Mathf.Max(0, completedCount);
            OnDeliveryCountChanged?.Invoke(CompletedDeliveriesCount);
        }

        private double GetDeliveryScale()
        {
            return (EconomyManager.Instance != null && EconomyManager.Instance.Balance != null)
                ? Mathf.Clamp(EconomyManager.Instance.Balance.deliveryRewardScale, 0.2f, 2f)
                : 0.52;
        }

        public double GetAverageBaseDeliveryReward()
        {
            double scale = 0.55 * GetDeliveryScale();
            if (availableRoutes == null || availableRoutes.Count == 0)
                return Math.Max(22, defaultDeliveryReward * scale);

            double sum = 0;
            for (int i = 0; i < availableRoutes.Count; i++)
            {
                double r = availableRoutes[i].baseReward > 0 ? availableRoutes[i].baseReward : defaultDeliveryReward;
                sum += r * scale;
            }
            return sum / availableRoutes.Count;
        }

        /// <summary>
        /// Kuresel gelir carpanlarini uygular (arac + sofor carpanini kuryenin kendisi uygular -> cift carpim onlenir).
        /// </summary>
        public DeliveryOrder RequestNextOrder()
        {
            if (availableRoutes == null || availableRoutes.Count == 0) return null;

            DeliveryRoute selectedRoute = availableRoutes[_routeIndex % availableRoutes.Count];
            _routeIndex++;

            double scale = 0.55 * GetDeliveryScale();
            double baseVal = (selectedRoute.baseReward > 0 ? selectedRoute.baseReward : defaultDeliveryReward) * scale;
            float globalMult = EconomyManager.Instance != null ? EconomyManager.Instance.GetGlobalIncomeMultiplier() : 1f;
            float rushMult = WorldEventsManager.Instance != null ? WorldEventsManager.Instance.RushHourMultiplier : 1f;

            double baseOrderReward = Math.Max(22, Math.Round(baseVal * globalMult * rushMult));

            DeliveryOrder order = _orderPool.Count > 0 ? _orderPool.Dequeue() : new DeliveryOrder();
            string activeReg = CourierEmpire.Progression.UnlockManager.Instance != null
                ? CourierEmpire.Progression.UnlockManager.Instance.ActiveRegionId
                : "reg_kucuk_mahalle";
            OrderCargoType cargo = RollCargoTypeForProgression(CompletedDeliveriesCount, activeReg);
            order.Reset(_nextOrderId++, selectedRoute, baseOrderReward, cargo == OrderCargoType.Express && UnityEngine.Random.value < 0.35f, 45f, "", activeReg, cargo);
            return order;
        }

        public static string GetCargoLabel(OrderCargoType cargo)
        {
            switch (cargo)
            {
                case OrderCargoType.Express:   return "Acil";
                case OrderCargoType.Fragile:   return "Kırılgan";
                case OrderCargoType.ColdChain: return "Soğuk Zincir";
                case OrderCargoType.Heavy:     return "Ağır Yük";
                default:                       return "Standart";
            }
        }

        public static string GetIdealCargoLabelForTier(int tierIndex)
        {
            if (tierIndex <= 2) return "Acil";
            if (tierIndex <= 5) return "Kırılgan";
            if (tierIndex <= 9) return "Soğuk Zincir";
            return "Ağır Yük";
        }

        public static float GetVehicleMatchMultiplier(OrderCargoType cargo, int tierIndex, out bool isPerfectMatch, out bool isMismatch)
        {
            isPerfectMatch = false;
            isMismatch = false;
            switch (cargo)
            {
                case OrderCargoType.Express:
                    if (tierIndex <= 2) { isPerfectMatch = true; return 1.35f; }
                    if (tierIndex >= 8) { isMismatch = true; return 0.85f; }
                    return 1.0f;
                case OrderCargoType.Fragile:
                    if (tierIndex >= 3 && tierIndex <= 7) { isPerfectMatch = true; return 1.30f; }
                    if (tierIndex <= 1) { isMismatch = true; return 0.82f; }
                    return 1.0f;
                case OrderCargoType.ColdChain:
                    if (tierIndex >= 5 && tierIndex <= 10) { isPerfectMatch = true; return 1.45f; }
                    if (tierIndex <= 2) { isMismatch = true; return 0.78f; }
                    return 1.0f;
                case OrderCargoType.Heavy:
                    if (tierIndex >= 8) { isPerfectMatch = true; return 1.50f; }
                    if (tierIndex <= 3) { isMismatch = true; return 0.75f; }
                    return 1.0f;
                default:
                    return 1.0f;
            }
        }

        private static OrderCargoType RollCargoTypeForProgression(int completedDeliveries, string regionId)
        {
            float r = UnityEngine.Random.value;
            if (completedDeliveries < 8)
                return r < 0.35f ? OrderCargoType.Express : OrderCargoType.Standard;

            if (!string.IsNullOrEmpty(regionId) && regionId.Contains("liman"))
            {
                if (r < 0.35f) return OrderCargoType.Heavy;
                if (r < 0.60f) return OrderCargoType.ColdChain;
                if (r < 0.80f) return OrderCargoType.Fragile;
                return OrderCargoType.Express;
            }

            if (r < 0.28f) return OrderCargoType.Standard;
            if (r < 0.50f) return OrderCargoType.Express;
            if (r < 0.70f) return OrderCargoType.Fragile;
            if (r < 0.86f) return OrderCargoType.ColdChain;
            return OrderCargoType.Heavy;
        }

        public void CompleteOrder(DeliveryOrder order)
        {
            if (order == null || order.status == OrderStatus.Completed) return;

            order.status = OrderStatus.Completed;
            CompletedDeliveriesCount++;

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddMoney(order.reward);
            }

            OnDeliveryCountChanged?.Invoke(CompletedDeliveriesCount);
            OnOrderCompleted?.Invoke(order);
            Social.ClanManager.Instance?.RecordDeliveryContribution();

            // Havuza geri koy (GC tahsisini azalt)
            order.route = null;
            if (_orderPool.Count < 32)
            {
                _orderPool.Enqueue(order);
            }
        }
    }
}
