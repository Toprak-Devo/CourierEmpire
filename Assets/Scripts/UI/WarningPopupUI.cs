using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Pastel ve yuvarlatilmis tasarimla tum kilitli, insa edilmemis ve yetersiz bakiye
    /// uyarilari icin ortak tek merkezli pop-up (hafif bounce animasyonlu).
    /// </summary>
    public class WarningPopupUI : MonoBehaviour
    {
        public static WarningPopupUI Instance { get; private set; }

        private GameObject _root;
        private RectTransform _cardRect;
        private Text _txtTitle;
        private Text _txtMessage;
        private Coroutine _bounceCoroutine;
        private bool _built;

        private static readonly Color ColPastelBg = new Color(0.106f, 0.212f, 0.365f, 1f); // #1B365D Mavi Tema
        private static readonly Color ColPastelAmber = new Color(0.851f, 0.467f, 0.024f, 1f);
        private static readonly Color ColScrim = new Color(0.04f, 0.07f, 0.13f, 0.72f);

        public static WarningPopupUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;

            WarningPopupUI existing = parent.GetComponent<WarningPopupUI>();
            if (existing == null) existing = parent.gameObject.AddComponent<WarningPopupUI>();
            Instance = existing;
            return existing;
        }

        public static void ShowWarning(string title, string message)
        {
            WarningPopupUI ui = EnsureInstance();
            if (ui == null)
            {
                UIManager.Instance?.ShowToast($"{title}: {message}", isWarning: true);
                return;
            }
            ui.Display(title, message);
        }

        public static void ShowLockedBuilding(int requiredLevel)
        {
            ShowWarning("Kilitli Bina", $"Bu binayı açmak için Seviye {requiredLevel} gerekli.");
        }

        public static void ShowNotBuilt()
        {
            ShowWarning("İnşa Edilmedi", "Önce bu binayı inşa etmelisin.");
        }

        public static void ShowInsufficientBalance(double cost, double currentMoney)
        {
            ShowWarning("Yetersiz Bakiye", $"Bu işlem için ₺{cost:N0} gerekli. Mevcut bakiye: ₺{currentMoney:N0}.");
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Display(string title, string message)
        {
            if (!_built) BuildUI();
            if (_txtTitle != null) _txtTitle.text = title;
            if (_txtMessage != null) _txtMessage.text = message;

            _root.transform.SetAsLastSibling();
            _root.SetActive(true);
            AudioManager.Instance?.PlayClick();

            if (_bounceCoroutine != null) StopCoroutine(_bounceCoroutine);
            _bounceCoroutine = StartCoroutine(BounceOpenRoutine());
        }

        public void Hide()
        {
            if (_root == null || !_root.activeSelf) return;
            AudioManager.Instance?.PlayClick();
            _root.SetActive(false);
        }

        private void BuildUI()
        {
            _built = true;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Warning_Popup_Overlay", ColScrim, null,
                Vector2.zero, Vector2.one, true);
            Button bgBtn = scrim.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(Hide);

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 90;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Sprite cardSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "WarningCard", ColPastelBg, cardSpr,
                new Vector2(0.10f, 0.36f), new Vector2(0.90f, 0.64f), true);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);
            _cardRect = card.rectTransform;

            // Ust pastel uyari seridi
            Image ribbon = UIStyleHelper.CreatePanel(
                card.transform, "TopRibbon", ColPastelAmber, UIKenneySkin.ButtonFlat,
                new Vector2(0f, 0.74f), new Vector2(1f, 1f), false);
            UIKenneyIcons.PlaceIcon(
                ribbon.transform, "warning", Color.white,
                new Vector2(0.05f, 0.18f), new Vector2(0.16f, 0.82f), "WarnIcon");

            _txtTitle = UIStyleHelper.CreateLabel(
                ribbon.transform, "WarnTitle", "Uyarı",
                18, 24, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.18f, 0.10f), new Vector2(0.94f, 0.90f), UIFontWeight.Bold);

            _txtMessage = UIStyleHelper.CreateLabel(
                card.transform, "WarnMsg", string.Empty,
                15, 20, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.07f, 0.32f), new Vector2(0.93f, 0.70f), UIFontWeight.SemiBold);

            Button okBtn = ModernUIKit.CreateModernButton(
                card.transform, "BtnWarnOk", "Tamam",
                ModernButtonVariant.Primary,
                new Vector2(0.24f, 0.08f), new Vector2(0.76f, 0.27f),
                out _, "check", true, 16, 21);
            okBtn.onClick.AddListener(Hide);

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private IEnumerator BounceOpenRoutine()
        {
            if (_cardRect == null) yield break;
            const float dur = 0.22f;
            float t = 0f;
            while (t < dur && _cardRect != null)
            {
                t += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(t / dur);
                float s = n < 0.65f ? Mathf.Lerp(0.72f, 1.06f, n / 0.65f) : Mathf.Lerp(1.06f, 1.00f, (n - 0.65f) / 0.35f);
                _cardRect.localScale = Vector3.one * s;
                yield return null;
            }
            if (_cardRect != null) _cardRect.localScale = Vector3.one;
            _bounceCoroutine = null;
        }
    }
}
