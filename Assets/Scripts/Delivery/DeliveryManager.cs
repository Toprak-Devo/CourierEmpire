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

        public void Reset(int id, DeliveryRoute targetRoute, double orderReward)
        {
            orderId = id;
            route = targetRoute;
            reward = orderReward;
            status = OrderStatus.Accepted;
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

        public double GetAverageBaseDeliveryReward()
        {
            if (availableRoutes == null || availableRoutes.Count == 0)
                return Math.Max(45, defaultDeliveryReward * 0.55);

            double sum = 0;
            for (int i = 0; i < availableRoutes.Count; i++)
            {
                double r = availableRoutes[i].baseReward > 0 ? availableRoutes[i].baseReward : defaultDeliveryReward;
                sum += r * 0.55;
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

            double baseVal = (selectedRoute.baseReward > 0 ? selectedRoute.baseReward : defaultDeliveryReward) * 0.55;
            float globalMult = EconomyManager.Instance != null ? EconomyManager.Instance.GetGlobalIncomeMultiplier() : 1f;
            float rushMult = WorldEventsManager.Instance != null ? WorldEventsManager.Instance.RushHourMultiplier : 1f;

            double baseOrderReward = Math.Max(45, Math.Round(baseVal * globalMult * rushMult));

            DeliveryOrder order = _orderPool.Count > 0 ? _orderPool.Dequeue() : new DeliveryOrder();
            order.Reset(_nextOrderId++, selectedRoute, baseOrderReward);
            return order;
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

            // Havuza geri koy (GC tahsisini azalt)
            order.route = null;
            if (_orderPool.Count < 32)
            {
                _orderPool.Enqueue(order);
            }
        }
    }
}
