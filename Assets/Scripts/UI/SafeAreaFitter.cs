using UnityEngine;

namespace CourierEmpire.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        [SerializeField] private bool applyTop = true;
        [SerializeField] private bool applyBottom = true;

        private RectTransform _rectTransform;
        private Vector2 _baseAnchorMin;
        private Vector2 _baseAnchorMax;
        private bool _capturedBase;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;

        public void Configure(bool top, bool bottom)
        {
            applyTop = top;
            applyBottom = bottom;
            CaptureBaseIfNeeded();
            ApplySafeArea();
        }

        private void Awake()
        {
            CaptureBaseIfNeeded();
            ApplySafeArea();
        }

        private void CaptureBaseIfNeeded()
        {
            if (_capturedBase) return;
            _rectTransform = GetComponent<RectTransform>();
            _baseAnchorMin = _rectTransform.anchorMin;
            _baseAnchorMax = _rectTransform.anchorMax;
            _capturedBase = true;
        }

        private void Update()
        {
            if (_lastSafeArea != Screen.safeArea ||
                _lastScreenSize.x != Screen.width ||
                _lastScreenSize.y != Screen.height)
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea()
        {
            CaptureBaseIfNeeded();
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safeArea = Screen.safeArea;
            _lastSafeArea = safeArea;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);

            float topInsetNorm = 1f - ((safeArea.y + safeArea.height) / Screen.height);
            float bottomInsetNorm = safeArea.y / Screen.height;

            Vector2 min = _baseAnchorMin;
            Vector2 max = _baseAnchorMax;

            if (applyTop && topInsetNorm > 0.001f)
            {
                min.y = Mathf.Max(0f, min.y - topInsetNorm);
                max.y = Mathf.Max(min.y + 0.04f, max.y - topInsetNorm);
            }

            if (applyBottom && bottomInsetNorm > 0.001f)
            {
                min.y = Mathf.Min(0.95f, min.y + bottomInsetNorm);
                max.y = Mathf.Min(1f, max.y + bottomInsetNorm);
            }

            _rectTransform.anchorMin = min;
            _rectTransform.anchorMax = max;
        }
    }
}
