using System;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Save;
using CourierEmpire.World;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Benzin Istasyonu yonetim sayfasi.
    /// Mevcut seviye, yakit indirimi ve sonraki seviye sartlarini gosterir;
    /// sartlar saglaniyorsa yukseltme butonunu aktif eder.
    /// </summary>
    public class FuelStationPanelUI : MonoBehaviour
    {
        public static FuelStationPanelUI Instance { get; private set; }

        private GameObject _root;
        private Text _txtSummaryLine;
        private Text _txtCurrentDiscount;
        private Text _txtNextBenefit;
        private Text _txtReqStatus;
        private Text _txtButtonLabel;
        private Text _txtUpgradeHint;
        private Button _btnUpgrade;
        private bool _built;
        private bool _subscribed;

        public static FuelStationPanelUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;

            FuelStationPanelUI ui = parent.GetComponent<FuelStationPanelUI>();
            if (ui == null) ui = parent.gameObject.AddComponent<FuelStationPanelUI>();
            Instance = ui;
            return ui;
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
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        public void OpenFuelStation()
        {
            FuelStationManager.EnsureInstance();
            SubscribeEvents();
            if (!_built) BuildUI();
            RefreshView();
            _root.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_root, 0.16f);
        }

        public void CloseFuelStation()
        {
            if (_root != null && _root.activeSelf)
                UISmoothAnimator.Close(_root, 0.12f);
        }

        private void SubscribeEvents()
        {
            if (_subscribed) return;
            _subscribed = true;
            if (FuelStationManager.Instance != null)
                FuelStationManager.Instance.OnFuelStationStateChanged += RefreshIfOpen;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnLevelUp += HandleLevelUp;
        }

        private void UnsubscribeEvents()
        {
            if (!_subscribed) return;
            _subscribed = false;
            if (FuelStationManager.Instance != null)
                FuelStationManager.Instance.OnFuelStationStateChanged -= RefreshIfOpen;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
            if (PlayerLevelSystem.Instance != null)
                PlayerLevelSystem.Instance.OnLevelUp -= HandleLevelUp;
        }

        private void HandleMoneyChanged(double _) => RefreshIfOpen();
        private void HandleLevelUp(LevelUpEventArgs _) => RefreshIfOpen();

        private void RefreshIfOpen()
        {
            if (_root != null && _root.activeInHierarchy) RefreshView();
        }

        private void BuildUI()
        {
            _built = true;
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "FuelStation_Modal", new Color(0.05f, 0.08f, 0.14f, 0.72f), null,
                Vector2.zero, Vector2.one, true);
            Button bgBtn = scrim.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); CloseFuelStation(); });

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 84;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Sprite cardSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "FuelStationCard", ModernPalette.SurfaceBg, cardSpr,
                new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.76f), true);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            ModernUIKit.CreateModernHeader(
                card.transform, "BENZİN İSTASYONU", "Filo yakıt indirimi ve istasyon seviyesi", "fast", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); CloseFuelStation(); },
                new Vector2(0f, 0.84f), new Vector2(1f, 1f));

            // Koyu lacivert ozet seridi (Oto Yikama / Atolye standardi)
            Image summaryBar = UIStyleHelper.CreatePanel(
                card.transform, "SummaryBar", ModernPalette.HeaderNavy, UIKenneySkin.ButtonFlat,
                new Vector2(0.04f, 0.65f), new Vector2(0.96f, 0.81f), false);
            _txtSummaryLine = UIStyleHelper.CreateLabel(
                summaryBar.transform, "SummaryText", "", 13, 17, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.88f), UIFontWeight.SemiBold);

            // Mevcut etki karti
            Image curCard = UIStyleHelper.CreatePanel(
                card.transform, "CurrentDiscountCard", ModernPalette.HeaderNavy, UIKenneySkin.ButtonFlat,
                new Vector2(0.04f, 0.42f), new Vector2(0.48f, 0.61f), false);
            UIStyleHelper.CreateLabel(
                curCard.transform, "CurTitle", "MEVCUT İNDİRİM", 11, 14, new Color(0.627f, 0.878f, 0.937f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.90f), UIFontWeight.Bold);
            _txtCurrentDiscount = UIStyleHelper.CreateLabel(
                curCard.transform, "CurValue", "-%5", 20, 28, new Color(1f, 1f, 0.941f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.62f), UIFontWeight.Bold);

            // Sonraki seviye avantaji karti (mavi arka plan standardi)
            Image nextCard = UIStyleHelper.CreatePanel(
                card.transform, "NextBenefitCard", ModernPalette.UpgradeBlue, UIKenneySkin.ButtonFlat,
                new Vector2(0.52f, 0.42f), new Vector2(0.96f, 0.61f), false);
            UIStyleHelper.CreateLabel(
                nextCard.transform, "NextTitle", "SONRAKİ SEVİYE", 11, 14, new Color(0.89f, 0.95f, 1f, 0.95f),
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.90f), UIFontWeight.Bold);
            _txtNextBenefit = UIStyleHelper.CreateLabel(
                nextCard.transform, "NextValue", "-%10", 16, 22, new Color(1f, 1f, 0.941f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.14f), new Vector2(0.94f, 0.62f), UIFontWeight.Bold);

            // Sartlar bilgi kutusu
            Image reqBox = UIStyleHelper.CreatePanel(
                card.transform, "ReqBox", ModernPalette.HeaderNavy, UIKenneySkin.ButtonFlat,
                new Vector2(0.04f, 0.24f), new Vector2(0.96f, 0.39f), false);
            _txtReqStatus = UIStyleHelper.CreateLabel(
                reqBox.transform, "ReqText", "", 12, 16, new Color(1f, 1f, 0.941f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.90f), UIFontWeight.SemiBold);

            // Yukseltme butonu
            _btnUpgrade = ModernUIKit.CreateModernButton(
                card.transform, "Btn_UpgradeFuelStation", "SEVİYE ATLA",
                ModernButtonVariant.Repair,
                new Vector2(0.04f, 0.085f), new Vector2(0.96f, 0.205f),
                out _txtButtonLabel, "up", true, 14, 19);
            _btnUpgrade.onClick.AddListener(HandleUpgradeClicked);

            _txtUpgradeHint = UIStyleHelper.CreateLabel(
                card.transform, "UpgradeHint", "", 11, 14, ModernPalette.DangerRed,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.015f), new Vector2(0.96f, 0.075f), UIFontWeight.SemiBold);

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private void RefreshView()
        {
            var fs = FuelStationManager.EnsureInstance();
            int curLv = fs.StationLevel;
            int maxLv = FuelStationManager.MaxStationLevel;
            int playerLv = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            int reqLv = fs.GetRequiredPlayerLevelForNext();
            double cost = fs.GetUpgradeCost();
            bool canUpgrade = fs.CanUpgradeStation(out string reason);

            _txtSummaryLine.text =
                $"Bina Sv.{curLv}/{maxLv}  •  Yakıt İndirimi: -%{fs.FuelDiscountPercent:0.#}\n" +
                (fs.IsMaxLevel ? "İstasyon maksimum seviyede." : $"Sonraki seviye için gereken: Oyuncu Sv.{reqLv}");

            _txtCurrentDiscount.text = $"-{fs.FuelDiscountPercent:0.#}%";

            if (fs.IsMaxLevel)
            {
                _txtNextBenefit.text = "MAKS";
                _txtReqStatus.text = "Tüm istasyon geliştirmeleri tamamlandı.";
                _txtButtonLabel.text = "MAKSİMUM SEVİYE";
                _btnUpgrade.interactable = false;
                _txtUpgradeHint.text = string.Empty;
                return;
            }

            float nextDiscount = Mathf.Clamp(5f + curLv * 4.5f, 5f, 45.5f);
            _txtNextBenefit.text = $"-{nextDiscount:0.#}% Yakıt";

            double balance = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentMoney : 0;
            bool lvlOk = playerLv >= reqLv;
            bool moneyOk = balance >= cost;

            string lvlLine = lvlOk ? $"Şirket Seviyesi: Sv.{playerLv}/{reqLv} ✓" : $"Şirket Seviyesi: Sv.{playerLv}/{reqLv}";
            string moneyLine = moneyOk ? $"Maliyet: ₺{cost:N0} ✓" : $"Maliyet: ₺{cost:N0} (Bakiye: ₺{balance:N0})";
            _txtReqStatus.text = $"{lvlLine}\n{moneyLine}";

            var bcm = BuildingConstructionManager.Instance;
            bool isReady = bcm != null && bcm.IsReadyToComplete(WorldBuildingKind.FuelStation);
            bool isUpgrading = bcm != null && bcm.IsUpgrading(WorldBuildingKind.FuelStation);
            Image btnImg = _btnUpgrade.GetComponent<Image>();

            if (isReady)
            {
                _txtButtonLabel.text = "YÜKSELTMEYİ BİTİR";
                _btnUpgrade.interactable = true;
                if (btnImg != null) btnImg.color = new Color(0.063f, 0.725f, 0.506f, 1f);
                _txtUpgradeHint.text = "İnşaat tamamlandı! Seviyeyi almak için dokun.";
                return;
            }
            if (isUpgrading)
            {
                float rem = bcm.GetRemainingUpgradeSeconds(WorldBuildingKind.FuelStation);
                int gems = BuildingConstructionManager.GetSpeedUpDiamondCost(rem);
                _txtButtonLabel.text = gems <= 0
                    ? "ÜCRETSİZ BİTİR"
                    : $"İNŞAATTA • {BuildingConstructionManager.FormatCountdown(rem)} (⚡ {gems} Elmas)";
                _btnUpgrade.interactable = true;
                if (btnImg != null) btnImg.color = gems <= 0
                    ? new Color(0.063f, 0.725f, 0.506f, 1f)
                    : new Color(0.851f, 0.467f, 0.024f, 1f);
                _txtUpgradeHint.text = gems <= 0 ? "Son 10 saniye ücretsiz!" : "Dokunarak elmasla hızlandır.";
                return;
            }

            _txtButtonLabel.text = $"BİNA Lv.{curLv + 1} YÜKSELT (₺{cost:N0})";
            _btnUpgrade.interactable = canUpgrade;
            _txtUpgradeHint.text = canUpgrade ? string.Empty : reason;
        }

        private void HandleUpgradeClicked()
        {
            var fs = FuelStationManager.EnsureInstance();
            var bcm = BuildingConstructionManager.EnsureInstance();

            if (bcm.IsReadyToComplete(WorldBuildingKind.FuelStation))
            {
                bcm.ClaimCompletedUpgrade(WorldBuildingKind.FuelStation);
                RefreshView();
                return;
            }

            if (bcm.IsUpgrading(WorldBuildingKind.FuelStation))
            {
                if (!bcm.TryInstantFinishWithGems(WorldBuildingKind.FuelStation))
                {
                    var fb = _btnUpgrade != null ? _btnUpgrade.GetComponent<UIButtonFeedback>() : null;
                    if (fb == null && _btnUpgrade != null) fb = _btnUpgrade.gameObject.AddComponent<UIButtonFeedback>();
                    fb?.TriggerErrorShake();
                }
                RefreshView();
                return;
            }

            if (fs.CanUpgradeStation(out string reason))
            {
                double cost = fs.GetUpgradeCost();
                if (EconomyManager.Instance != null && EconomyManager.Instance.SpendMoney(cost))
                {
                    int nextLvl = fs.StationLevel + 1;
                    float dur = BuildingConstructionManager.GetUpgradeDurationSeconds(nextLvl);
                    bcm.StartTimedUpgrade(WorldBuildingKind.FuelStation, nextLvl, () =>
                    {
                        fs.ApplyTimedUpgradeLevel(nextLvl);
                        SaveManager.Instance?.SaveGame();
                    });
                    SaveManager.Instance?.SaveGame();
                    UIManager.Instance?.ShowInfoToast($"Benzin İstasyonu Sv.{nextLvl} inşaatı başladı ({BuildingConstructionManager.FormatCountdown(dur)})");
                    RefreshView();
                    return;
                }
            }

            UIManager.Instance?.ShowInfoToast($"Yükseltme yapılamadı: {reason}");
            RefreshView();
        }
    }
}
