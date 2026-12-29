using UnityEngine;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Stretched RectTransform anchor/pozisyonuna HIC dokunmadan yalnizca localScale + CanvasGroup.alpha
    /// ile yumusak acilis/kapanis ve dikkat vurgusu (pulse) animasyonlari oynatir.
    /// </summary>
    public class UISmoothAnimator : MonoBehaviour
    {
        private enum AnimState { Idle, Opening, Closing, Pulsing }

        private CanvasGroup _group;
        private AnimState _state = AnimState.Idle;
        private float _elapsed;
        private float _duration = 0.18f;
        private Vector3 _baseScale = Vector3.one;
        private bool _capturedBase;

        private void EnsureSetup()
        {
            if (!_capturedBase)
            {
                _baseScale = transform.localScale;
                if (_baseScale.sqrMagnitude < 0.01f) _baseScale = Vector3.one;
                _capturedBase = true;
            }
            if (_group == null)
            {
                _group = UIStyleHelper.GetOrAddComponent<CanvasGroup>(gameObject);
            }
        }

        private void OnDisable()
        {
            if (_state != AnimState.Idle)
            {
                _state = AnimState.Idle;
                if (_capturedBase) transform.localScale = _baseScale;
                if (_group != null) _group.alpha = 1f;
            }
        }

        public static void Open(GameObject target, float duration = 0.18f)
        {
            if (target == null) return;
            UISmoothAnimator anim = UIStyleHelper.GetOrAddComponent<UISmoothAnimator>(target);
            if (!target.activeSelf) target.SetActive(true);
            anim.PlayOpen(duration);
        }

        public static void Close(GameObject target, float duration = 0.12f)
        {
            if (target == null || !target.activeSelf) return;
            UISmoothAnimator anim = UIStyleHelper.GetOrAddComponent<UISmoothAnimator>(target);
            anim.PlayClose(duration);
        }

        public static void Pulse(GameObject target, float duration = 0.42f)
        {
            if (target == null || !target.activeInHierarchy) return;
            UISmoothAnimator anim = UIStyleHelper.GetOrAddComponent<UISmoothAnimator>(target);
            anim.PlayPulse(duration);
        }

        public void PlayOpen(float duration = 0.20f)
        {
            EnsureSetup();
            _duration = Mathf.Max(0.08f, duration);
            _elapsed = 0f;
            _state = AnimState.Opening;
            transform.localScale = _baseScale * 0.90f;
            if (_group != null)
            {
                _group.alpha = 0f;
                _group.interactable = true;
                _group.blocksRaycasts = true;
            }
        }

        public void PlayClose(float duration = 0.14f)
        {
            EnsureSetup();
            _duration = Mathf.Max(0.06f, duration);
            _elapsed = 0f;
            _state = AnimState.Closing;
            if (_group != null)
            {
                _group.interactable = false;
                _group.blocksRaycasts = false;
            }
        }

        public void PlayPulse(float duration = 0.42f)
        {
            EnsureSetup();
            _duration = Mathf.Max(0.15f, duration);
            _elapsed = 0f;
            _state = AnimState.Pulsing;
        }

        private void Update()
        {
            if (_state == AnimState.Idle) return;

            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);

            if (_state == AnimState.Opening)
            {
                // Yumusak spring EaseOutBack (dengeli yaylanma + net gorunurluk)
                float c1 = 1.65f;
                float c3 = c1 + 1f;
                float tm1 = t - 1f;
                float scaleEase = 1f + c3 * tm1 * tm1 * tm1 + c1 * tm1 * tm1;
                float alphaEase = 1f - Mathf.Pow(1f - t, 3f);

                transform.localScale = _baseScale * Mathf.LerpUnclamped(0.90f, 1.0f, scaleEase);
                if (_group != null) _group.alpha = alphaEase;

                if (t >= 1f)
                {
                    transform.localScale = _baseScale;
                    if (_group != null) _group.alpha = 1f;
                    _state = AnimState.Idle;
                }
            }
            else if (_state == AnimState.Closing)
            {
                float eased = t * t;
                transform.localScale = _baseScale * Mathf.Lerp(1.0f, 0.92f, eased);
                if (_group != null) _group.alpha = 1f - eased;

                if (t >= 1f)
                {
                    _state = AnimState.Idle;
                    transform.localScale = _baseScale;
                    if (_group != null)
                    {
                        _group.alpha = 1f;
                        _group.interactable = true;
                        _group.blocksRaycasts = true;
                    }
                    gameObject.SetActive(false);
                }
            }
            else if (_state == AnimState.Pulsing)
            {
                // 2 kez yumusak dikkat vurgusu (Filo Yukselt butonu icin)
                float bump = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 0.09f;
                transform.localScale = _baseScale * (1f + bump);
                if (t >= 1f)
                {
                    transform.localScale = _baseScale;
                    _state = AnimState.Idle;
                }
            }
        }
    }
}
