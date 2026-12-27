using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace CourierEmpire.Core
{
    [RequireComponent(typeof(Camera))]
    public class IsometricCameraController : MonoBehaviour
    {
        public static IsometricCameraController Instance { get; private set; }

        [Header("Ekran Uyum Ayarlari")]
        [SerializeField] private float referenceAspect = 9f / 16f;
        [SerializeField] private float baseOrthographicSize = 24f;

        [Header("Yakinlastirma (Zoom) Ayarlari")]
        [SerializeField] private float minZoom = 6f;
        [SerializeField] private float maxZoom = 42f;
        [SerializeField] private float pinchZoomSensitivity = 65f;
        [SerializeField] private float mouseZoomStep = 2.5f;

        [Header("Harita Gezinme (Pan) Sinirlari")]
        [SerializeField] private float panSpeed = 1.15f;
        [SerializeField] private Vector2 panLimitX = new Vector2(-60f, 40f);
        [SerializeField] private Vector2 panLimitZ = new Vector2(-60f, 40f);

        private Camera _camera;
        private float _targetSize;
        private Vector2 _lastPanPosition;
        private bool _isPanning;
        private int _panTouchId = -1;

        private bool _isPinching;
        private float _lastPinchDistance;

        private bool _isAutoFocusing;
        private Vector3 _focusTargetPos;
        private float _focusSpeed = 5.5f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _camera = GetComponent<Camera>();
            _camera.orthographic = true;

            SanitizeSerializedSettings();
            AdjustForAspectRatio();
            _targetSize = _camera.orthographicSize;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Insaat/yukseltme aninda kamerayi belirtilen dunya noktasina yumusakca odaklar ve yakinlastirir.
        /// Kullanici dokunur/suruklerse otomatik odak iptal edilir.
        /// </summary>
        public void FocusAndZoomOnWorldPoint(Vector3 worldPoint, float targetOrthoSize = 12f, float speed = 5.5f)
        {
            Vector3 fwd = transform.forward;
            if (Mathf.Abs(fwd.y) < 0.01f) return;

            float t = (transform.position.y - worldPoint.y) / fwd.y;
            Vector3 desiredCamPos = worldPoint + fwd * t;
            desiredCamPos.x = Mathf.Clamp(desiredCamPos.x, panLimitX.x, panLimitX.y);
            desiredCamPos.z = Mathf.Clamp(desiredCamPos.z, panLimitZ.x, panLimitZ.y);
            desiredCamPos.y = transform.position.y;

            _focusTargetPos = desiredCamPos;
            _focusSpeed = Mathf.Max(1.5f, speed);
            _targetSize = Mathf.Clamp(targetOrthoSize, minZoom, maxZoom);
            _isAutoFocusing = true;
        }

        private void SanitizeSerializedSettings()
        {
            minZoom = Mathf.Clamp(minZoom, 4f, 18f);
            maxZoom = Mathf.Clamp(maxZoom, minZoom + 10f, 55f);
            baseOrthographicSize = Mathf.Clamp(baseOrthographicSize, minZoom, maxZoom);
            pinchZoomSensitivity = Mathf.Clamp(pinchZoomSensitivity, 16f, 140f);
            mouseZoomStep = Mathf.Clamp(mouseZoomStep, 0.5f, 8f);
            if (_camera.farClipPlane < 250f) _camera.farClipPlane = 250f;

            // Sahnede eski dar sinirlar kayitliysa tum 36 blokluk sehri gezecek sekilde genislet
            if (panLimitX.x > -58f) panLimitX.x = -60f;
            if (panLimitX.y < 36f) panLimitX.y = 40f;
            if (panLimitZ.x > -58f) panLimitZ.x = -60f;
            if (panLimitZ.y < 36f) panLimitZ.y = 40f;
            if (panSpeed < 0.5f) panSpeed = 1.15f;
        }

        private void AdjustForAspectRatio()
        {
            if (Screen.height <= 0) return;
            float currentAspect = (float)Screen.width / Screen.height;
            if (currentAspect < referenceAspect)
            {
                float ratio = Mathf.Clamp(referenceAspect / currentAspect, 1f, 1.35f);
                minZoom *= ratio;
                maxZoom *= ratio;
                _camera.orthographicSize = Mathf.Clamp(baseOrthographicSize * ratio, minZoom, maxZoom);
            }
            else
            {
                _camera.orthographicSize = baseOrthographicSize;
            }
        }

        private void Update()
        {
            HandleInput();
            SmoothZoom();
        }

        private static bool IsTouchOverUI(int touchId)
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject(touchId);
        }

        private static bool IsMouseOverUI()
        {
            if (EventSystem.current == null) return false;
            return EventSystem.current.IsPointerOverGameObject();
        }

        private void HandleInput()
        {
            // 1. Dokunmatik Ekran (Mobil: 2 Parmak Pinch Zoom + 1 Parmak Pan)
            if (HandleTouchInput())
            {
                return;
            }

            // 2. Fare & Klavye (Unity Editor / PC: Scroll Wheel Zoom + Sol Tik Pan)
            HandleMouseAndKeyboardInput();
        }

        private bool HandleTouchInput()
        {
            var touchscreen = Touchscreen.current;
            if (touchscreen == null) return false;

            TouchControl first = null;
            TouchControl second = null;

            int count = touchscreen.touches.Count;
            for (int i = 0; i < count; i++)
            {
                TouchControl t = touchscreen.touches[i];
                if (!t.press.isPressed) continue;

                if (first == null) first = t;
                else if (second == null) { second = t; break; }
            }

            // Aktif dokunus yoksa dokunma durumlarini sifirla
            if (first == null)
            {
                _isPinching = false;
                _panTouchId = -1;
                return false;
            }

            // 2 parmakla yakinlastirma / uzaklastirma (Pinch Zoom)
            if (second != null)
            {
                _isPanning = false;
                _panTouchId = -1;

                int id0 = first.touchId.ReadValue();
                int id1 = second.touchId.ReadValue();
                if (!_isPinching && (IsTouchOverUI(id0) || IsTouchOverUI(id1)))
                {
                    return true;
                }

                Vector2 p0 = first.position.ReadValue();
                Vector2 p1 = second.position.ReadValue();
                float currDist = Vector2.Distance(p0, p1);

                if (!_isPinching)
                {
                    _isPinching = true;
                    _lastPinchDistance = currDist;
                }
                else
                {
                    float pixelDelta = currDist - _lastPinchDistance;
                    _lastPinchDistance = currDist;

                    // Ekran yuksekligine gore normalize -> tum telefon cozunurluklerinde tutarli hissiyat
                    float normDelta = pixelDelta / Mathf.Max(1f, Screen.height);
                    _targetSize = Mathf.Clamp(_targetSize - normDelta * pinchZoomSensitivity, minZoom, maxZoom);
                }

                return true;
            }

            // 1 parmakla harita gezinme (Pan)
            _isPinching = false;
            int touchId = first.touchId.ReadValue();

            if (first.press.wasPressedThisFrame || _panTouchId != touchId)
            {
                if (IsTouchOverUI(touchId))
                {
                    _isPanning = false;
                    _panTouchId = -1;
                    return true;
                }
                _panTouchId = touchId;
                _lastPanPosition = first.position.ReadValue();
                _isPanning = true;
            }
            else if (_isPanning)
            {
                Vector2 currPos = first.position.ReadValue();
                ApplyPanDelta(currPos - _lastPanPosition);
                _lastPanPosition = currPos;
            }

            return true;
        }

        private void HandleMouseAndKeyboardInput()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                bool overUI = IsMouseOverUI();

                // Mouse tekerlegi ile yakinlastirma / uzaklastirma (UI ustunde degilken)
                if (!overUI)
                {
                    float scrollY = mouse.scroll.ReadValue().y;
                    if (Mathf.Abs(scrollY) > 0.001f)
                    {
                        // Unity 6 Input System (+-1) ve klasik Windows (+-120) tekerlek degerlerini tek olcege cevir
                        float normalizedScroll = Mathf.Abs(scrollY) > 10f ? (scrollY / 120f) : scrollY;
                        _targetSize = Mathf.Clamp(_targetSize - normalizedScroll * mouseZoomStep, minZoom, maxZoom);
                    }
                }

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    if (!overUI)
                    {
                        _lastPanPosition = mouse.position.ReadValue();
                        _isPanning = true;
                    }
                    else
                    {
                        _isPanning = false;
                    }
                }
                else if (mouse.leftButton.isPressed && _isPanning)
                {
                    Vector2 currPos = mouse.position.ReadValue();
                    ApplyPanDelta(currPos - _lastPanPosition);
                    _lastPanPosition = currPos;
                }
                else if (mouse.leftButton.wasReleasedThisFrame)
                {
                    _isPanning = false;
                }
            }

            // Opsiyonel PC test kisayollari (+ / -)
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed)
                    _targetSize = Mathf.Clamp(_targetSize - mouseZoomStep * 6f * Time.unscaledDeltaTime, minZoom, maxZoom);
                else if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed)
                    _targetSize = Mathf.Clamp(_targetSize + mouseZoomStep * 6f * Time.unscaledDeltaTime, minZoom, maxZoom);
            }
        }

        private void ApplyPanDelta(Vector2 delta)
        {
            _isAutoFocusing = false;
            Vector3 right = transform.right;
            right.y = 0f;
            if (right.sqrMagnitude < 0.0001f) return;
            right.Normalize();

            Vector3 forward = Vector3.Cross(right, Vector3.up);

            // Yakinlastirildiginda da parmak/fare hareketini 1:1 gercek dunya birimine olcekle
            float worldUnitsPerPixel = (2f * _camera.orthographicSize) / Mathf.Max(1f, Screen.height);
            float scale = worldUnitsPerPixel * Mathf.Clamp(panSpeed, 0.75f, 2.2f);
            Vector3 move = (-right * delta.x - forward * (delta.y * 1.45f)) * scale;

            Vector3 nextPos = transform.position + move;
            nextPos.x = Mathf.Clamp(nextPos.x, panLimitX.x, panLimitX.y);
            nextPos.z = Mathf.Clamp(nextPos.z, panLimitZ.x, panLimitZ.y);
            transform.position = nextPos;
        }

        private void SmoothZoom()
        {
            if (_isAutoFocusing)
            {
                transform.position = Vector3.Lerp(transform.position, _focusTargetPos, Time.unscaledDeltaTime * _focusSpeed);
                if ((transform.position - _focusTargetPos).sqrMagnitude < 0.04f)
                {
                    transform.position = _focusTargetPos;
                    _isAutoFocusing = false;
                }
            }

            if (Mathf.Abs(_camera.orthographicSize - _targetSize) > 0.01f)
            {
                _camera.orthographicSize = Mathf.Lerp(_camera.orthographicSize, _targetSize, Time.unscaledDeltaTime * 14f);
            }
        }
    }
}
