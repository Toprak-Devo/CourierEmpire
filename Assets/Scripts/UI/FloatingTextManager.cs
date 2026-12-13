using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Delivery;

namespace CourierEmpire.UI
{
    public class FloatingTextManager : MonoBehaviour
    {
        public static FloatingTextManager Instance { get; private set; }

        private readonly Queue<FloatingText> _pool = new Queue<FloatingText>(16);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (WorldEventsManager.Instance != null)
            {
                WorldEventsManager.Instance.OnVipCrateCollected += HandleVipCrateCollected;
            }
        }

        private void OnDestroy()
        {
            if (WorldEventsManager.Instance != null)
            {
                WorldEventsManager.Instance.OnVipCrateCollected -= HandleVipCrateCollected;
            }
            if (Instance == this) Instance = null;
        }

        private void HandleVipCrateCollected(Vector3 worldPos, double amount)
        {
            SpawnMoneyPopup(worldPos, amount);
        }

        public void SpawnMoneyPopup(Vector3 worldPosition, double amount)
        {
            FloatingText item = GetFromPool();
            item.Show(worldPosition, $"+₺{amount:N0}", new Color(1f, 0.78f, 0.16f, 1f), ReturnToPool);
        }

        private FloatingText GetFromPool()
        {
            while (_pool.Count > 0)
            {
                FloatingText pooled = _pool.Dequeue();
                if (pooled != null) return pooled;
            }

            GameObject go = new GameObject("FloatingCashText");
            go.transform.SetParent(transform);

            TextMesh tm = go.AddComponent<TextMesh>();
            tm.fontSize = 48;
            tm.characterSize = 0.14f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;

            return go.AddComponent<FloatingText>();
        }

        private void ReturnToPool(FloatingText item)
        {
            if (item != null && _pool.Count < 24)
            {
                _pool.Enqueue(item);
            }
        }
    }
}
