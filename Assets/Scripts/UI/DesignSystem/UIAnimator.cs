using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Tum butonlarda akici dokunsal basma/birakma animasyonu (0.94 scale).
    /// </summary>
    public class UIButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _targetScale = Vector3.one;
        private Button _button;
        private bool _captured;

        private void Awake()
        {
            _button = GetComponent<Button>();
            CaptureBase();
        }

        private void CaptureBase()
        {
            if (_captured) return;
            _baseScale = transform.localScale;
            if (_baseScale.sqrMagnitude < 0.01f) _baseScale = Vector3.one;
            _targetScale = _baseScale;
            _captured = true;
        }

        private void OnEnable()
        {
            CaptureBase();
            transform.localScale = _baseScale;
            _targetScale = _baseScale;
        }

        private Coroutine _shakeCoroutine;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable)
            {
                TriggerErrorShake();
                return;
            }
            CaptureBase();
            _targetScale = _baseScale * 0.94f;
        }

        /// <summary>
        /// Yetersiz bakiye veya kilitli buton tiklandiginda yatay titreme (~0.20s, ±6px),
        /// hafif kirmizi parlama ve yumusak hata sesi oynatir.
        /// </summary>
        public void TriggerErrorShake(float amplitude = 6f, float duration = 0.20f)
        {
            Audio.AudioManager.Instance?.PlayError();
            if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = StartCoroutine(ErrorShakeRoutine(amplitude, duration));
        }

        private System.Collections.IEnumerator ErrorShakeRoutine(float amplitude, float duration)
        {
            RectTransform rt = transform as RectTransform;
            Vector2 origPos = rt != null ? rt.anchoredPosition : Vector2.zero;
            Image img = GetComponent<Image>();
            Color origCol = img != null ? img.color : Color.white;
            Color flashCol = new Color(0.95f, 0.30f, 0.30f, origCol.a);

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float norm = Mathf.Clamp01(t / duration);
                float offsetX = Mathf.Sin(norm * Mathf.PI * 5f) * amplitude * (1f - norm);
                if (rt != null) rt.anchoredPosition = origPos + new Vector2(offsetX, 0f);
                if (img != null) img.color = Color.Lerp(flashCol, origCol, norm);
                yield return null;
            }

            if (rt != null) rt.anchoredPosition = origPos;
            if (img != null) img.color = origCol;
            _shakeCoroutine = null;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _targetScale = _baseScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetScale = _baseScale;
        }

        private void Update()
        {
            if ((transform.localScale - _targetScale).sqrMagnitude > 0.00005f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, Time.unscaledDeltaTime * 22f);
            }
        }
    }

    /// <summary>
    /// Bottom Sheet (alttan kayma + fade) ve Modal (scale pop + fade) acilis gecisi.
    /// </summary>
    public class UIPanelTransition : MonoBehaviour
    {
        public bool slideFromBottom = true;
        public float slideOffsetY = 90f;
        public float duration = 0.22f;

        private CanvasGroup _canvasGroup;
        private RectTransform _rect;
        private Vector2 _restAnchoredPos;
        private bool _captured;
        private float _elapsed;
        private bool _playing;

        private void Awake()
        {
            EnsureComponents();
        }

        private void EnsureComponents()
        {
            if (_captured && _canvasGroup != null) return;
            _rect = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            if (!_captured && _rect != null) _restAnchoredPos = _rect.anchoredPosition;
            _captured = true;
        }

        public void PlayOpen()
        {
            EnsureComponents();
            _elapsed = 0f;
            _playing = true;
            if (_canvasGroup != null) _canvasGroup.alpha = 0f;

            if (slideFromBottom && _rect != null)
            {
                _rect.anchoredPosition = _restAnchoredPos + new Vector2(0f, -slideOffsetY);
            }
            else
            {
                transform.localScale = Vector3.one * 0.92f;
            }
        }

        private void OnEnable()
        {
            // [ASAMA 1 - TESHIS] Stretched RectTransform kaymasi ve alpha=0 baslatma devre disi
            // PlayOpen();
        }

        private void Update()
        {
            if (!_playing) return;

            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, duration));
            float eased = 1f - Mathf.Pow(1f - t, 3f); // EaseOutCubic

            if (_canvasGroup != null) _canvasGroup.alpha = eased;

            if (slideFromBottom && _rect != null)
            {
                _rect.anchoredPosition = Vector2.Lerp(_restAnchoredPos + new Vector2(0f, -slideOffsetY), _restAnchoredPos, eased);
            }
            else
            {
                transform.localScale = Vector3.Lerp(Vector3.one * 0.92f, Vector3.one, eased);
            }

            if (t >= 1f) _playing = false;
        }
    }

    /// <summary>
    /// Para kazanma ve seviye atlama icin kisa ve akici HUD punch animasyonu.
    /// </summary>
    public class UIPunchEffect : MonoBehaviour
    {
        private Vector3 _baseScale = Vector3.one;
        private float _punchTimer;
        private float _punchDuration = 0.22f;
        private float _punchStrength = 0.11f;
        private bool _captured;

        private void Awake()
        {
            Capture();
        }

        private void Capture()
        {
            if (_captured) return;
            _baseScale = transform.localScale;
            if (_baseScale.sqrMagnitude < 0.01f) _baseScale = Vector3.one;
            _captured = true;
        }

        public void Trigger(float strength = 0.11f, float duration = 0.22f)
        {
            Capture();
            _punchStrength = strength;
            _punchDuration = Mathf.Max(0.08f, duration);
            _punchTimer = _punchDuration;
        }

        private void Update()
        {
            if (_punchTimer <= 0f) return;

            _punchTimer -= Time.unscaledDeltaTime;
            if (_punchTimer <= 0f)
            {
                transform.localScale = _baseScale;
                return;
            }

            float normalized = 1f - (_punchTimer / _punchDuration);
            float bump = Mathf.Sin(normalized * Mathf.PI) * _punchStrength;
            transform.localScale = _baseScale * (1f + bump);
        }
    }

    /// <summary>
    /// Basarili islem, yetersiz bakiye veya seviye atlama icin kisa sureli ust Toast bildirimi.
    /// </summary>
    public class UIToastBanner : MonoBehaviour
    {
        public static UIToastBanner Instance { get; private set; }

        private CanvasGroup _group;
        private Image _bg;
        private UITextHandle _label;
        private float _timer;
        private float _visibleDuration = 1.8f;

        public static UIToastBanner CreateOn(Transform canvasRoot)
        {
            if (Instance != null) return Instance;

            GameObject go = new GameObject("UI_Toast_Banner");
            go.transform.SetParent(canvasRoot, false);

            Canvas c = go.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 90;

            Image bg = go.AddComponent<Image>();
            bg.sprite = UISpriteKit.Pill;
            bg.type = Image.Type.Sliced;
            bg.color = UITheme.Current.textHeading;
            bg.raycastTarget = false;

            UIStyleHelper.SetAnchors(go.GetComponent<RectTransform>(), new Vector2(0.10f, 0.745f), new Vector2(0.90f, 0.805f));

            UITextHandle lbl = UIStyleHelper.CreateText(
                go.transform, "ToastText", "", UITextRole.Body, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f));

            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;

            UIToastBanner banner = go.AddComponent<UIToastBanner>();
            banner._group = cg;
            banner._bg = bg;
            banner._label = lbl;
            Instance = banner;
            return banner;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Show(string message, Color bgColor, float duration = 1.8f)
        {
            if (string.IsNullOrEmpty(message)) return;
            _label.Text = message;
            _bg.color = bgColor;
            _visibleDuration = Mathf.Max(0.8f, duration);
            _timer = _visibleDuration;
            _group.alpha = 1f;
        }

        public static void ShowSuccess(string message) => Instance?.Show(message, UITheme.Current.success);
        public static void ShowInfo(string message) => Instance?.Show(message, UITheme.Current.primary);
        public static void ShowWarning(string message) => Instance?.Show(message, UITheme.Current.warning);
        public static void ShowError(string message) => Instance?.Show(message, UITheme.Current.danger);

        private void Update()
        {
            if (_timer <= 0f) return;

            _timer -= Time.unscaledDeltaTime;
            if (_timer <= 0f)
            {
                _group.alpha = 0f;
            }
            else if (_timer < 0.35f)
            {
                _group.alpha = _timer / 0.35f;
            }
        }
    }
}
