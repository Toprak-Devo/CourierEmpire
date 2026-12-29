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
            item.Show(worldPosition, $"+₺{amount:N0}", new Color(0.18f, 0.88f, 0.42f, 1f), ReturnToPool);
        }

        public void SpawnPenaltyPopup(Vector3 worldPosition, double penaltyAmount, string label = "Gecikme!")
        {
            FloatingText item = GetFromPool();
            string text = penaltyAmount > 0 ? $"-₺{penaltyAmount:N0}\n{label}" : label;
            item.Show(worldPosition, text, new Color(0.98f, 0.26f, 0.26f, 1f), ReturnToPool);
        }

        public void SpawnInfoPopup(Vector3 worldPosition, string message, Color color)
        {
            FloatingText item = GetFromPool();
            item.Show(worldPosition, message, color, ReturnToPool);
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
            tm.fontStyle = FontStyle.Normal;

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
