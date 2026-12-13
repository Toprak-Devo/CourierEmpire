using UnityEngine;

namespace CourierEmpire.Delivery
{
    public class DeliveryZoneBeacon : MonoBehaviour
    {
        [SerializeField] private Transform outerRing;
        [SerializeField] private Transform innerCoin;

        public void Bind(Transform ring, Transform coin)
        {
            outerRing = ring;
            innerCoin = coin;
        }

        private void Update()
        {
            float pulse = 1.0f + Mathf.Sin(Time.time * 4.2f) * 0.12f;

            if (outerRing != null)
            {
                outerRing.localScale = new Vector3(pulse, 1f, pulse);
                outerRing.Rotate(Vector3.up, 45f * Time.deltaTime, Space.Self);
            }

            if (innerCoin != null)
            {
                innerCoin.Rotate(Vector3.up, 110f * Time.deltaTime, Space.Self);
                float yOffset = 0.35f + Mathf.Sin(Time.time * 3.5f) * 0.10f;
                innerCoin.localPosition = new Vector3(0f, yOffset, 0f);
            }
        }
    }
}