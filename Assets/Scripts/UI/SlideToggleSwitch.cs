using System;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    public class SlideToggleSwitch : MonoBehaviour
    {
        [SerializeField] private Button clickArea = null;
        [SerializeField] private Image trackBackground = null;
        [SerializeField] private RectTransform knobTransform = null;

        private bool _isOn = true;
        private Action<bool> _onValueChanged;

        private readonly Color _onColor = new Color(0.20f, 0.76f, 0.34f, 1f);
        private readonly Color _offColor = new Color(0.45f, 0.49f, 0.56f, 1f);

        public void Bind(Button btn, Image track, RectTransform knob, bool initialState, Action<bool> callback)
        {
            if (btn != null) clickArea = btn;
            if (track != null) trackBackground = track;
            if (knob != null) knobTransform = knob;
            _onValueChanged = callback;

            if (clickArea != null)
            {
                clickArea.onClick.RemoveAllListeners();
                clickArea.onClick.AddListener(Toggle);
            }

            SetState(initialState, false);
        }

        public void SetState(bool isOn, bool invokeCallback = true)
        {
            _isOn = isOn;
            if (trackBackground != null)
                trackBackground.color = _isOn ? _onColor : _offColor;

            if (knobTransform != null)
            {
                knobTransform.anchorMin = _isOn ? new Vector2(0.52f, 0.10f) : new Vector2(0.06f, 0.10f);
                knobTransform.anchorMax = _isOn ? new Vector2(0.94f, 0.90f) : new Vector2(0.48f, 0.90f);
                knobTransform.offsetMin = Vector2.zero;
                knobTransform.offsetMax = Vector2.zero;
            }

            if (invokeCallback)
                _onValueChanged?.Invoke(_isOn);
        }

        private void Toggle()
        {
            SetState(!_isOn, true);
        }
    }
}
