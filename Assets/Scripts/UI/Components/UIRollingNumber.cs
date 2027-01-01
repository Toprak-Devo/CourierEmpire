using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Para (₺) ve XP gibi sayisal degerleri aniden ziplamak yerine ~0.35s icinde
    /// yumusakca sayarak hedefe ulastirir. Animasyon yokken Update icinde sifir GC / islem yapar.
    /// </summary>
    public class UIRollingNumber : MonoBehaviour
    {
        [SerializeField] private float durationSeconds = 0.35f;
        [SerializeField] private string prefix = "";
        [SerializeField] private string suffix = "";

        private Text _legacyText;
        private TextMeshProUGUI _tmpText;
        private double _startValue;
        private double _currentValue;
        private double _targetValue;
        private float _elapsed;
        private bool _isAnimating;
        private bool _initialized;

        private void Awake()
        {
            _legacyText = GetComponent<Text>();
            _tmpText = GetComponent<TextMeshProUGUI>();
        }

        public void Configure(string newPrefix, string newSuffix = "", float duration = 0.35f)
        {
            prefix = newPrefix ?? "";
            suffix = newSuffix ?? "";
            durationSeconds = Mathf.Clamp(duration, 0.10f, 1.2f);
        }

        public void SetValue(double newValue, bool instant = false)
        {
            if (_legacyText == null && _tmpText == null)
            {
                _legacyText = GetComponent<Text>();
                _tmpText = GetComponent<TextMeshProUGUI>();
            }

            if (!_initialized || instant || Mathf.Abs((float)(newValue - _currentValue)) < 0.5f)
            {
                _initialized = true;
                _startValue = newValue;
                _currentValue = newValue;
                _targetValue = newValue;
                _isAnimating = false;
                ApplyFormattedText(_currentValue);
                return;
            }

            _startValue = _currentValue;
            _targetValue = newValue;
            _elapsed = 0f;
            _isAnimating = true;
        }

        private void Update()
        {
            if (!_isAnimating) return;

            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / durationSeconds);
            float ease = 1f - Mathf.Pow(1f - t, 3f); // EaseOutCubic
            _currentValue = _startValue + (_targetValue - _startValue) * ease;
            ApplyFormattedText(_currentValue);

            if (t >= 1f)
            {
                _currentValue = _targetValue;
                _isAnimating = false;
                ApplyFormattedText(_targetValue);
            }
        }

        private void ApplyFormattedText(double value)
        {
            string formatted = $"{prefix}{value:N0}{suffix}";
            if (_tmpText != null) _tmpText.text = formatted;
            if (_legacyText != null) _legacyText.text = formatted;
        }
    }
}
