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
        private Camera _cam;
        private Transform _billboardTr;

        public double RewardAmount => _rewardAmount;

        public void SetBillboard(Transform billboardTr)
        {
            _billboardTr = billboardTr;
        }

        public void Init(Vector3 pos, double reward, Action<WorldBonusCrate> onCollected, Action<WorldBonusCrate> onExpired)
        {
            transform.position = pos + new Vector3(0f, 1.45f, 0f);
            _startPos = transform.position;
            _rewardAmount = reward;
            _lifeTimer = 0f;
            _onCollected = onCollected;
            _onExpired = onExpired;
            _cam = Camera.main;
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

            // Yukari-asagi suzulme + yumusak nabiz animasyonu
            float bob = Mathf.Sin(Time.time * 3.6f) * 0.25f;
            transform.position = _startPos + new Vector3(0f, bob, 0f);

            if (_billboardTr != null)
            {
                if (_cam == null) _cam = Camera.main;
                if (_cam != null) _billboardTr.forward = _cam.transform.forward;
                float pulse = 1f + Mathf.Sin(Time.time * 5.0f) * 0.08f;
                _billboardTr.localScale = Vector3.one * (0.022f * pulse);
            }
            else
            {
                transform.Rotate(Vector3.up, 95f * Time.deltaTime, Space.World);
            }
        }

        public void Collect()
        {
            _onCollected?.Invoke(this);
        }
    }
}