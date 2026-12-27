using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Mobil cihazda sanal klavye acildiginda InputField iceren karti yumusakca yukari kaydirir.
    /// </summary>
    public class KeyboardShiftHelper : MonoBehaviour
    {
        [SerializeField] private RectTransform targetCard;
        [SerializeField] private float liftNormY = 0.14f;

        private Vector2 _baseMin;
        private Vector2 _baseMax;
        private bool _captured;
        private bool _isLifted;
        private InputField[] _fields;

        public void Configure(RectTransform card, float liftAmount = 0.14f)
        {
            targetCard = card;
            liftNormY = Mathf.Clamp(liftAmount, 0.05f, 0.25f);
            CaptureBase();
        }

        private void CaptureBase()
        {
            if (_captured || targetCard == null) return;
            _baseMin = targetCard.anchorMin;
            _baseMax = targetCard.anchorMax;
            _fields = targetCard.GetComponentsInChildren<InputField>(true);
            _captured = true;
        }

        private void LateUpdate()
        {
            if (!_captured)
            {
                CaptureBase();
                if (!_captured) return;
            }

            bool anyFocused = false;
            if (_fields != null)
            {
                for (int i = 0; i < _fields.Length; i++)
                {
                    if (_fields[i] != null && _fields[i].isFocused)
                    {
                        anyFocused = true;
                        break;
                    }
                }
            }

            bool shouldLift = anyFocused && (Application.isMobilePlatform || TouchScreenKeyboard.visible);
            if (shouldLift == _isLifted) return;

            _isLifted = shouldLift;
            float dy = _isLifted ? liftNormY : 0f;
            float maxY = Mathf.Min(0.98f, _baseMax.y + dy);
            float actualDy = maxY - _baseMax.y;
            targetCard.anchorMin = new Vector2(_baseMin.x, _baseMin.y + actualDy);
            targetCard.anchorMax = new Vector2(_baseMax.x, maxY);
        }
    }
}
