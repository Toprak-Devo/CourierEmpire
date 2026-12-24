using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.World;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Insaata hazir harabe alanina tiklandiginda acilan modern yarim saydam insaat onay penceresi.
    /// Anlik bakiye kontrolu, kirmizi maliyet/yetersiz bakiye uyarisi ve titreme (shake) geri bildirimi icerir.
    /// </summary>
    public class ConstructionPopupUI : MonoBehaviour
    {
        public static ConstructionPopupUI Instance { get; private set; }

        private GameObject _root;
        private Text _txtTitle;
        private Text _txtDesc;
        private Text _txtWarning;
        private Button _btnBuild;
        private Image _btnBuildBg;
        private Text _txtBuildCost;
        private RectTransform _btnShakeRect;
        private Coroutine _shakeCoroutine;

        private ConstructionSitePlot _activePlot;
        private BuildingBuildMeta _activeMeta;
        private bool _built;
        private bool _subscribed;

        public static ConstructionPopupUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;

            ConstructionPopupUI comp = parent.GetComponent<ConstructionPopupUI>();
            if (comp == null) comp = parent.gameObject.AddComponent<ConstructionPopupUI>();
            Instance = comp;
            return comp;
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
            UnsubscribeBalance();
            if (Instance == this) Instance = null;
        }

        public void OpenForPlot(ConstructionSitePlot plot)
        {
            if (plot == null) return;
            var mgr = BuildingConstructionManager.EnsureInstance();
            if (!mgr.TryGetMeta(plot.BuildingKind, out var meta)) return;

            _activePlot = plot;
            _activeMeta = meta;
            if (!_built) BuildUI();

            if (_txtTitle != null) _txtTitle.text = meta.TitleTR;
            if (_txtDesc != null) _txtDesc.text = meta.DescriptionTR;

            SubscribeBalance();
            RefreshBalanceState();

            _root.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_root, 0.16f);
        }

        public void Close()
        {
            UnsubscribeBalance();
            if (_root != null && _root.activeSelf)
                UISmoothAnimator.Close(_root, 0.12f);
        }

        private void BuildUI()
        {
            _built = true;
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Construction_Build_Popup", new Color(0.05f, 0.08f, 0.14f, 0.72f), null,
                Vector2.zero, Vector2.one, true);
            Button bgBtn = scrim.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); Close(); });

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 68;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Sprite cardSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "BuildCard", ModernPalette.CardWhite, cardSpr,
                new Vector2(0.09f, 0.30f), new Vector2(0.91f, 0.70f), true);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            ModernUIKit.CreateModernHeader(
                card.transform, "İNŞAAT ALANI", "Yeni Tesis Kurulumu", "up", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); Close(); },
                new Vector2(0f, 0.77f), new Vector2(1f, 1f));

            _txtTitle = UIStyleHelper.CreateLabel(
                card.transform, "BldTitle", string.Empty,
                20, 26, ModernPalette.HeaderNavy, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.60f), new Vector2(0.94f, 0.74f), UIFontWeight.Bold);

            _txtDesc = UIStyleHelper.CreateLabel(
                card.transform, "BldDesc", string.Empty,
                14, 19, ModernPalette.TextMuted, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.38f), new Vector2(0.92f, 0.60f), UIFontWeight.Regular);

            _txtWarning = UIStyleHelper.CreateLabel(
                card.transform, "InsuffWarning", "Yetersiz bakiye",
                14, 18, ModernPalette.DangerRed, TextAnchor.MiddleCenter,
                new Vector2(0.10f, 0.28f), new Vector2(0.90f, 0.37f), UIFontWeight.Bold);
            _txtWarning.gameObject.SetActive(false);

            // Buton kapsayici (yetersiz bakiyede tiklaninca shake verebilmek icin)
            Image btnHit = UIStyleHelper.CreatePanel(
                card.transform, "BuildBtnWrap", new Color(1f, 1f, 1f, 0f), null,
                new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.25f), true);
            _btnShakeRect = btnHit.rectTransform;
            Button shakeTap = btnHit.gameObject.AddComponent<Button>();
            shakeTap.transition = Selectable.Transition.None;
            shakeTap.onClick.AddListener(HandleDisabledShakeTap);

            _btnBuild = ModernUIKit.CreateModernButton(
                btnHit.transform, "BtnConstruct", "İnşaat Et",
                ModernButtonVariant.Repair, Vector2.zero, Vector2.one,
                out _txtBuildCost, "up", true, 16, 22);
            _btnBuildBg = _btnBuild.GetComponent<Image>();
            _btnBuild.onClick.AddListener(HandleConstructClicked);

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private void SubscribeBalance()
        {
            if (_subscribed || EconomyManager.Instance == null) return;
            _subscribed = true;
            EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
        }

        private void UnsubscribeBalance()
        {
            if (!_subscribed) return;
            _subscribed = false;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
        }

        private void HandleMoneyChanged(double _) => RefreshBalanceState();

        private void RefreshBalanceState()
        {
            bool canAfford = EconomyManager.Instance != null && EconomyManager.Instance.CanAfford(_activeMeta.BuildCost);

            if (_txtBuildCost != null)
            {
                _txtBuildCost.text = $"İnşaat Et: ₺{_activeMeta.BuildCost:N0}";
                _txtBuildCost.color = canAfford ? Color.white : ModernPalette.DangerRed;
            }
            if (_btnBuild != null) _btnBuild.interactable = canAfford;
            if (_btnBuildBg != null)
                _btnBuildBg.color = canAfford ? ModernPalette.RepairGreen : ModernPalette.DisabledGray;
            if (_txtWarning != null) _txtWarning.gameObject.SetActive(!canAfford);
        }

        private void HandleConstructClicked()
        {
            if (_activePlot == null) return;
            var mgr = BuildingConstructionManager.EnsureInstance();
            if (mgr.TryConstruct(_activePlot.BuildingKind, out _))
            {
                Close();
            }
            else
            {
                RefreshBalanceState();
                TriggerShake();
            }
        }

        private void HandleDisabledShakeTap()
        {
            if (_btnBuild != null && !_btnBuild.interactable)
            {
                double money = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentMoney : 0;
                WarningPopupUI.ShowInsufficientBalance(_activeMeta.BuildCost, money);
                TriggerShake();
            }
        }

        private void TriggerShake()
        {
            if (_btnShakeRect == null) return;
            if (_shakeCoroutine != null) StopCoroutine(_shakeCoroutine);
            _shakeCoroutine = StartCoroutine(ShakeRoutine());
        }

        private IEnumerator ShakeRoutine()
        {
            Vector2 orig = _btnShakeRect.anchoredPosition;
            const float dur = 0.26f;
            float t = 0f;
            while (t < dur && _btnShakeRect != null)
            {
                t += Time.unscaledDeltaTime;
                float amp = (1f - t / dur) * 14f;
                _btnShakeRect.anchoredPosition = orig + new Vector2(Mathf.Sin(t * 52f) * amp, 0f);
                yield return null;
            }
            if (_btnShakeRect != null) _btnShakeRect.anchoredPosition = orig;
            _shakeCoroutine = null;
        }
    }
}
