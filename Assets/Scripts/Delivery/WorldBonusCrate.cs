using System;
using UnityEngine;

namespace CourierEmpire.Delivery
{
    public class WorldBonusCrate : MonoBehaviour
    {
        private double _rewardAmount;
        private float _lifeTimer;
        private float _maxLife = 16f;
        private Action<WorldBonusCrate> _onCollected;
        private Action<WorldBonusCrate> _onExpired;
        private Vector3 _startPos;

        public double RewardAmount => _rewardAmount;

        public void Init(Vector3 pos, double reward, Action<WorldBonusCrate> onCollected, Action<WorldBonusCrate> onExpired)
        {
            transform.position = pos + new Vector3(0f, 0.85f, 0f);
            _startPos = transform.position;
            _rewardAmount = reward;
            _lifeTimer = 0f;
            _onCollected = onCollected;
            _onExpired = onExpired;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            _lifeTimer += Time.deltaTime;
            if (_lifeTimer >= _maxLife)
            {
                _onExpired?.Invoke(this);
                return;
            }

            // Kendi etrafında dönme ve yukarı-aşağı süzülme animasyonu
            transform.Rotate(Vector3.up, 95f * Time.deltaTime, Space.World);
            float bob = Mathf.Sin(Time.time * 4f) * 0.22f;
            transform.position = _startPos + new Vector3(0f, bob, 0f);
        }

        public void Collect()
        {
            _onCollected?.Invoke(this);
        }
    }
}