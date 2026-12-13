using UnityEngine;

namespace CourierEmpire.UI
{
    public class FloatingText : MonoBehaviour
    {
        private TextMesh _textMesh;
        private float _timer;
        private float _duration = 1.1f;
        private Vector3 _moveVelocity = new Vector3(0f, 2.2f, 0f);
        private Transform _camTransform;
        private System.Action<FloatingText> _onFinished;

        private void Awake()
        {
            _textMesh = GetComponent<TextMesh>();
            if (Camera.main != null) _camTransform = Camera.main.transform;
        }

        public void Show(Vector3 worldPos, string message, Color color, System.Action<FloatingText> onFinished)
        {
            transform.position = worldPos + new Vector3(0f, 2.2f, 0f);
            _timer = 0f;
            _onFinished = onFinished;

            if (_textMesh != null)
            {
                _textMesh.text = message;
                _textMesh.color = color;
            }

            gameObject.SetActive(true);
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer >= _duration)
            {
                gameObject.SetActive(false);
                _onFinished?.Invoke(this);
                return;
            }

            transform.position += _moveVelocity * Time.deltaTime;

            if (_camTransform != null)
            {
                transform.rotation = _camTransform.rotation;
            }

            if (_textMesh != null)
            {
                Color c = _textMesh.color;
                c.a = Mathf.Lerp(1f, 0f, _timer / _duration);
                _textMesh.color = c;
            }
        }
    }
}