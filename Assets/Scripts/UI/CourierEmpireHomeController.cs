using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Ana ekran UI Toolkit kontrolcüsü. Oyun verisini bilmez; dışarıdan Set... metotlarıyla beslenir.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class CourierEmpireHomeController : MonoBehaviour
    {
        private const string ActiveNavClass = "nav-button--active";
        private const string TransparentCityClass = "city-view--transparent";

        public event Action DeliverClicked;
        public event Action<string> NavigationClicked; // "home", "fleet", "business", "finance", "more"

        /// <summary>Şehir alanı. İleride 3D kamera RenderTexture'ı veya şeffaf viewport buraya bağlanabilir.</summary>
        public VisualElement CityView { get; private set; }

        [Header("3D Şehir Görünümü (Opsiyonel RenderTexture)")]
        [SerializeField] private RenderTexture cityTexture = null;

        private VisualElement _root;
        private VisualElement _safeArea;
        private VisualElement _xpFill;
        private Label _balance;
        private Label _income;
        private Label _level;
        private Label _xpLabel;
        private Label _quest;
        private Label _cityPlaceholder;
        private Button _deliverButton;

        private readonly Dictionary<string, Button> _navButtons = new Dictionary<string, Button>(5);
        private readonly List<(Button button, Action handler)> _navHandlers = new List<(Button, Action)>(5);
        private EventCallback<GeometryChangedEvent> _geometryCallback;

        private void OnEnable()
        {
            UIDocument doc = GetComponent<UIDocument>();
            if (doc == null || doc.rootVisualElement == null)
            {
                Debug.LogWarning("[CourierEmpireHomeController] UIDocument veya rootVisualElement bulunamadı.");
                return;
            }

            _root = doc.rootVisualElement;
            _safeArea = _root.Q("safe-area");
            _balance = _root.Q<Label>("balance-label");
            _income = _root.Q<Label>("income-label");
            _level = _root.Q<Label>("level-label");
            _xpLabel = _root.Q<Label>("xp-label");
            _xpFill = _root.Q("xp-fill");
            _quest = _root.Q<Label>("quest-label");
            CityView = _root.Q("city-view");
            _cityPlaceholder = CityView != null ? CityView.Q<Label>(className: "city-placeholder") : null;
            _deliverButton = _root.Q<Button>("deliver-button");

            if (_deliverButton != null)
                _deliverButton.clicked += HandleDeliverClicked;

            _navButtons.Clear();
            _navHandlers.Clear();
            BindNav(_root, "nav-home", "home");
            BindNav(_root, "nav-fleet", "fleet");
            BindNav(_root, "nav-business", "business");
            BindNav(_root, "nav-finance", "finance");
            BindNav(_root, "nav-more", "more");

            _geometryCallback = _ => ApplySafeArea(_root);
            _root.RegisterCallback(_geometryCallback);
            ApplySafeArea(_root);

            if (cityTexture != null)
            {
                SetCityTexture(cityTexture);
            }
        }

        private void OnDisable()
        {
            if (_deliverButton != null)
                _deliverButton.clicked -= HandleDeliverClicked;

            for (int i = 0; i < _navHandlers.Count; i++)
            {
                var entry = _navHandlers[i];
                if (entry.button != null)
                    entry.button.clicked -= entry.handler;
            }
            _navHandlers.Clear();
            _navButtons.Clear();

            if (_root != null && _geometryCallback != null)
            {
                _root.UnregisterCallback(_geometryCallback);
                _geometryCallback = null;
            }
        }

        private void HandleDeliverClicked()
        {
            DeliverClicked?.Invoke();
        }

        private void BindNav(VisualElement root, string buttonName, string id)
        {
            Button btn = root.Q<Button>(buttonName);
            if (btn == null) return;

            Action handler = () => NavigationClicked?.Invoke(id);
            btn.clicked += handler;
            _navButtons[id] = btn;
            _navHandlers.Add((btn, handler));
        }

        private void ApplySafeArea(VisualElement root)
        {
            if (root == null || _safeArea == null || root.panel == null) return;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            float w = root.resolvedStyle.width;
            float h = root.resolvedStyle.height;
            if (float.IsNaN(w) || float.IsNaN(h) || w <= 0f || h <= 0f) return;

            Rect sa = Screen.safeArea;
            float left = (sa.xMin / Screen.width) * w;
            float right = ((Screen.width - sa.xMax) / Screen.width) * w;
            float top = ((Screen.height - sa.yMax) / Screen.height) * h;
            float bottom = (sa.yMin / Screen.height) * h;

            _safeArea.style.paddingLeft = left;
            _safeArea.style.paddingRight = right;
            _safeArea.style.paddingTop = top;
            _safeArea.style.paddingBottom = bottom;
        }

        // ---- Dışarıdan veri aktarımı ----
        public void SetBalance(double amount)
        {
            if (_balance != null) _balance.text = "₺" + Format(amount);
        }

        public void SetHourlyIncome(double value)
        {
            if (_income != null) _income.text = "₺" + Format(value) + "/sa";
        }

        public void SetLevel(int level)
        {
            if (_level != null) _level.text = Mathf.Max(1, level).ToString();
        }

        public void SetQuest(string text)
        {
            if (_quest != null) _quest.text = string.IsNullOrEmpty(text) ? "Görev yok" : text;
        }

        public void SetXp(float current, float required)
        {
            if (_xpLabel != null) _xpLabel.text = $"{Format(current)} / {Format(required)} XP";
            if (_xpFill != null)
            {
                float pct = required > 0f ? Mathf.Clamp01(current / required) * 100f : 0f;
                _xpFill.style.width = Length.Percent(pct);
            }
        }

        public void SetDeliverButtonState(string label, bool enabled)
        {
            if (_deliverButton == null) return;
            if (!string.IsNullOrEmpty(label)) _deliverButton.text = label;
            _deliverButton.SetEnabled(enabled);
        }

        public void SetActiveNav(string activeId)
        {
            foreach (var kvp in _navButtons)
            {
                if (kvp.Value == null) continue;
                if (kvp.Key == activeId) kvp.Value.AddToClassList(ActiveNavClass);
                else kvp.Value.RemoveFromClassList(ActiveNavClass);
            }
        }

        /// <summary>
        /// 3D şehir kamerasından üretilen RenderTexture'ı doğrudan şehir alanına (city-view) bağlar.
        /// </summary>
        public void SetCityTexture(RenderTexture renderTexture)
        {
            cityTexture = renderTexture;
            if (CityView == null) return;

            if (renderTexture != null)
            {
                CityView.style.backgroundImage = Background.FromRenderTexture(renderTexture);
                CityView.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
                CityView.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
                CityView.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
                if (_cityPlaceholder != null) _cityPlaceholder.style.display = DisplayStyle.None;
            }
            else
            {
                CityView.style.backgroundImage = StyleKeyword.None;
                if (_cityPlaceholder != null) _cityPlaceholder.style.display = DisplayStyle.Flex;
            }
        }

        public void SetCityRenderTexture(RenderTexture renderTexture) => SetCityTexture(renderTexture);

        /// <summary>
        /// İleride UI arkasındaki 3D şehir kamerasını şeffaf pencereden göstermek için kullanılır.
        /// </summary>
        public void SetCityTransparentForWorldCamera(bool transparent)
        {
            if (CityView == null) return;
            CityView.EnableInClassList(TransparentCityClass, transparent);
            if (_cityPlaceholder != null)
                _cityPlaceholder.style.display = transparent ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private static string Format(double v)
        {
            if (v >= 1_000_000_000) return (v / 1_000_000_000).ToString("0.##") + "B";
            if (v >= 1_000_000) return (v / 1_000_000).ToString("0.##") + "M";
            if (v >= 10_000) return (v / 1_000).ToString("0.#") + "K";
            return v.ToString("N0");
        }
    }
}
