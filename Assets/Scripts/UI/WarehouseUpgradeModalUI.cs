using System;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Ayri ve kapsamli Depo Yukseltme Ekrani.
    /// Mevcut/sonraki seviye, arac ve sofor kapasitesi, tasnif avantaji, maliyet ve bakiye karsilastirmasi sunar.
    /// </summary>
    public class WarehouseUpgradeModalUI : MonoBehaviour
    {
        public static WarehouseUpgradeModalUI Instance { get; private set; }

        private Sprite _cardSprite;
        private Sprite _closeSprite;
        private GameObject _overlayRoot;

        private Text _txtLevelTransition;
        private Text _txtVehicleCapacity;
        private Text _txtDriverCapacity;
        private Text _txtEfficiencyBonus;
        private Text _txtAdvantages;
        private Text _txtCostComparison;
        private Button _btnConfirmUpgrade;
        private Image _imgConfirmBg;
        private Text _txtConfirmLabel;

        private bool _built;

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

        public void Initialize(Transform parentCanvas, Sprite cardSprite, Sprite closeSprite)
        {
            _cardSprite = cardSprite;
            _closeSprite = closeSprite;
            if (!_built)
            {
                BuildModal(parentCanvas);
                _built = true;
            }
        }

        private void BuildModal(Transform parentCanvas)
        {
            Image container = UIStyleHelper.CreatePanel(
                parentCanvas, "Warehouse_Upgrade_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = container.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 65;
            container.gameObject.AddComponent<GraphicRaycaster>();

            Image scrimClose = UIStyleHelper.CreatePanel(
                container.transform, "WH_ScrimClose", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrimClose.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(Close);

            Sprite sheetSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : _cardSprite;
            Image card = UIStyleHelper.CreatePanel(
                container.transform, "WH_UpgradeCard", UIPalette.SurfaceCream, sheetSpr,
                new Vector2(0.05f, 0.11f), new Vector2(0.95f, 0.89f), true);
            UIKenneySkin.AddModalBorderOverlay(card.transform);

            // Baslik seridi
            Image header = UIStyleHelper.CreatePanel(
                card.transform, "HeaderBand", UIPalette.PrimaryDark, _cardSprite,
                new Vector2(0.03f, 0.875f), new Vector2(0.97f, 0.975f), false);

            UIKenneyIcons.PlaceIcon(
                header.transform, "home", Color.white,
                new Vector2(0.025f, 0.18f), new Vector2(0.115f, 0.82f), "HdrIcon");

            UIStyleHelper.CreateLabel(
                header.transform, "Title", "DEPO YÜKSELTME MERKEZİ", 22, 29,
                Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.13f, 0.08f), new Vector2(0.84f, 0.92f));

            Button btnClose = UIStyleHelper.CreateIconButton(
                header.transform, "Btn_Close", UIPalette.Danger, _cardSprite, _closeSprite,
                new Vector2(0.86f, 0.14f), new Vector2(0.97f, 0.86f), 0.25f);
            btnClose.onClick.AddListener(Close);

            // Seviye gecis rozeti
            Image lvlBox = UIStyleHelper.CreatePanel(
                card.transform, "LevelBand", UIPalette.SlateDark, _cardSprite,
                new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.855f), false);

            _txtLevelTransition = UIStyleHelper.CreateLabel(
                lvlBox.transform, "LvlTxt", "DEPO Sv.1  →  Sv.2", 22, 29,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));

            // Kapasite & Verimlilik Karti (Alt baslik + dengeli istatistik hiyerarsisi)
            Image capPanel = UIStyleHelper.CreatePanel(
                card.transform, "CapacityCard", Color.white, _cardSprite,
                new Vector2(0.04f, 0.495f), new Vector2(0.96f, 0.725f), false);

            UIStyleHelper.CreateLabel(
                capPanel.transform, "CapSectionTitle", "KAPASİTE & VERİMLİLİK ARTIŞI", 17, 21,
                UIPalette.PrimaryDark, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.94f));

            _txtVehicleCapacity = UIStyleHelper.CreateLabel(
                capPanel.transform, "VehCap", "• Araç Kapasitesi: 2 → 4 Araç", 19, 24,
                UIPalette.TextDark, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.50f), new Vector2(0.95f, 0.72f));

            _txtDriverCapacity = UIStyleHelper.CreateLabel(
                capPanel.transform, "DrvCap", "• Şoför Kapasitesi: 3 → 5 Şoför", 19, 24,
                UIPalette.PrimaryDark, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.27f), new Vector2(0.95f, 0.49f));

            _txtEfficiencyBonus = UIStyleHelper.CreateLabel(
                capPanel.transform, "EffCap", "• Tasnif Verimliliği: 1.00x → 1.05x", 18, 23,
                UIPalette.Success, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.26f));

            // Avantajlar Aciklamasi (Alt baslik + okunakli satir aralikli maddeler)
            Image advPanel = UIStyleHelper.CreatePanel(
                card.transform, "AdvantagesCard", new Color(0.93f, 0.98f, 0.96f, 0.98f), _cardSprite,
                new Vector2(0.04f, 0.275f), new Vector2(0.96f, 0.480f), false);

            UIStyleHelper.CreateLabel(
                advPanel.transform, "AdvSectionTitle", "YÜKSELTME AVANTAJLARI", 17, 21,
                UIPalette.SecondaryDark, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.75f), new Vector2(0.95f, 0.94f));

            _txtAdvantages = UIStyleHelper.CreateLabel(
                advPanel.transform, "AdvTxt", "", 18, 22,
                UIPalette.TextDark, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.74f));
            _txtAdvantages.lineSpacing = 1.24f;

            // Maliyet ve Mevcut Bakiye Karsilastirmasi
            Image costPanel = UIStyleHelper.CreatePanel(
                card.transform, "CostCard", new Color(0.98f, 0.96f, 0.90f, 0.98f), _cardSprite,
                new Vector2(0.04f, 0.155f), new Vector2(0.96f, 0.260f), false);

            _txtCostComparison = UIStyleHelper.CreateLabel(
                costPanel.transform, "CostTxt", "Maliyet: ₺0  •  Mevcut Paran: ₺0", 19, 24,
                UIPalette.TextDark, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));

            // Alt Butonlar (Kapat + Onayla)
            Button btnCancel = UIStyleHelper.CreateButton(
                card.transform, "Btn_Cancel", "KAPAT",
                UIPalette.SlateInactive, _cardSprite,
                new Vector2(0.04f, 0.035f), new Vector2(0.36f, 0.135f), out _, 18, 23);
            btnCancel.onClick.AddListener(Close);

            _btnConfirmUpgrade = UIStyleHelper.CreateButton(
                card.transform, "Btn_ConfirmUpgrade", "ONAYLA & YÜKSELT",
                UIPalette.Success, _cardSprite,
                new Vector2(0.39f, 0.035f), new Vector2(0.96f, 0.135f), out _txtConfirmLabel, 17, 22);
            _imgConfirmBg = _btnConfirmUpgrade.GetComponent<Image>();
            UIKenneyIcons.AttachLeftIconToButton(_btnConfirmUpgrade, _txtConfirmLabel, "up", Color.white, 0.16f, 0.20f);
            _btnConfirmUpgrade.onClick.AddListener(HandleConfirmClicked);

            _overlayRoot = container.gameObject;
            _overlayRoot.SetActive(false);
        }

        public void Open()
        {
            if (!_built && UIManager.Instance != null)
            {
                Initialize(UIManager.Instance.transform, null, UIManager.Instance.closeIconSprite);
            }
            if (_overlayRoot == null) return;

            AudioManager.Instance?.PlayClick();
            Refresh();
            _overlayRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_overlayRoot, 0.16f);
        }

        public void Close()
        {
            AudioManager.Instance?.PlayClick();
            if (_overlayRoot != null)
                UISmoothAnimator.Close(_overlayRoot, 0.12f);
        }

        public void Refresh()
        {
            var wh = WarehouseManager.Instance;
            var eco = EconomyManager.Instance;
            var fleet = FleetManager.Instance;
            if (wh == null || eco == null) return;

            int curLvl = wh.WarehouseLevel;
            bool isMax = wh.IsMaxLevel;
            int nextLvl = isMax ? curLvl : curLvl + 1;

            int curVehCap = wh.MaxCourierCapacity;
            int nextVehCap = wh.GetCourierCapacityForLevel(nextLvl);
            int ownedVeh = fleet != null ? fleet.TotalOwnedVehicles : 0;

            int curDrvCap = wh.MaxDriverCapacity;
            int nextDrvCap = wh.GetDriverCapacityForLevel(nextLvl);
            int hiredDrv = fleet != null ? fleet.HiredDrivers.Count : 0;

            float curEff = wh.DispatchEfficiencyMultiplier;
            float nextEff = wh.GetDispatchEfficiencyForLevel(nextLvl);

            if (_txtLevelTransition != null)
            {
                _txtLevelTransition.text = isMax
                    ? $"DEPO MAKSİMUM SEVİYE (Sv.{curLvl})"
                    : $"DEPO SEVİYESİ:  Sv.{curLvl}   →   Sv.{nextLvl}";
            }

            if (_txtVehicleCapacity != null)
            {
                _txtVehicleCapacity.text = isMax
                    ? $"• Araç Kapasitesi: {ownedVeh}/{curVehCap} Araç (MAX)"
                    : $"• Araç Kapasitesi: {curVehCap} → {nextVehCap} Araç  (Aktif: {ownedVeh})";
            }

            if (_txtDriverCapacity != null)
            {
                _txtDriverCapacity.text = isMax
                    ? $"• Şoför Kapasitesi: {hiredDrv}/{curDrvCap} Şoför (MAX)"
                    : $"• Şoför Kapasitesi: {curDrvCap} → {nextDrvCap} Şoför  (Aktif: {hiredDrv})";
            }

            if (_txtEfficiencyBonus != null)
            {
                _txtEfficiencyBonus.text = isMax
                    ? $"• Tasnif Verimliliği: {curEff:0.00}x (MAX)"
                    : $"• Tasnif Verimliliği: {curEff:0.00}x → {nextEff:0.00}x (+%5 Gelir)";
            }

            if (_txtAdvantages != null)
            {
                _txtAdvantages.text = isMax
                    ? "Tebrikler! Ana depon en üst lojistik kapasitesine ulaştı.\nTüm araç parkı, şoför kontenjanı ve dağıtım bölgeleri destekleniyor."
                    : $"• +{nextVehCap - curVehCap} yeni araç ve filo genişletme kapasitesi\n• +{nextDrvCap - curDrvCap} ek şoför istihdam kontenjanı\n• Yeni bölgeler açılır ve sevkiyat +%5 hızlanır.";
            }

            double cost = isMax ? 0 : wh.GetUpgradeCost();
            double money = eco.CurrentMoney;
            bool canAfford = !isMax && eco.CanAfford(cost);

            if (_txtCostComparison != null)
            {
                if (isMax)
                {
                    _txtCostComparison.text = $"Mevcut Paran: ₺{money:N0}  •  Yükseltme Tamamlandı";
                    _txtCostComparison.color = UIPalette.Success;
                }
                else if (canAfford)
                {
                    _txtCostComparison.text = $"Maliyet: ₺{cost:N0}   |   Mevcut Paran: ₺{money:N0}";
                    _txtCostComparison.color = UIPalette.TextDark;
                }
                else
                {
                    double missing = Math.Max(1, Math.Ceiling(cost - money));
                    _txtCostComparison.text = $"Maliyet: ₺{cost:N0}   |   Mevcut: ₺{money:N0}  (Eksik: ₺{missing:N0})";
                    _txtCostComparison.color = UIPalette.Danger;
                }
            }

            if (_btnConfirmUpgrade != null && _txtConfirmLabel != null)
            {
                _btnConfirmUpgrade.interactable = true;
                if (isMax)
                {
                    _txtConfirmLabel.text = "MAKSİMUM SEVİYE";
                    if (_imgConfirmBg != null) _imgConfirmBg.color = UIPalette.Disabled;
                }
                else if (canAfford)
                {
                    _txtConfirmLabel.text = $"ONAYLA & YÜKSELT (₺{cost:N0})";
                    if (_imgConfirmBg != null) _imgConfirmBg.color = UIPalette.Success;
                }
                else
                {
                    _txtConfirmLabel.text = $"YETERSİZ PARA (₺{cost:N0})";
                    if (_imgConfirmBg != null) _imgConfirmBg.color = UIPalette.Secondary;
                }
            }
        }

        private void HandleConfirmClicked()
        {
            var wh = WarehouseManager.Instance;
            if (wh == null) return;

            if (wh.IsMaxLevel)
            {
                UIManager.Instance?.ShowToast("Depo zaten maksimum seviyede!", isWarning: false);
                return;
            }

            double cost = wh.GetUpgradeCost();
            if (EconomyManager.Instance == null || !EconomyManager.Instance.CanAfford(cost))
            {
                double missing = EconomyManager.Instance != null ? Math.Ceiling(cost - EconomyManager.Instance.CurrentMoney) : cost;
                ActionFeedbackManager.ShowBlockedFeedback(
                    new ActionCheckResult
                    {
                        Allowed = false,
                        Blocker = ActionBlockerType.InsufficientMoney,
                        Title = "Yetersiz Bakiye",
                        Message = $"Depo yükseltmek için ₺{missing:N0} daha kazanman gerekiyor.",
                        RedirectTarget = ActionRedirectTarget.MapQuests,
                        RedirectButtonLabel = "GÖREVLERDEN KAZAN >"
                    });
                return;
            }

            if (wh.TryUpgradeWarehouse())
            {
                AudioManager.Instance?.PlayUpgrade();
                SaveManager.Instance?.SaveGame();
                UIManager.Instance?.RefreshAllUI();
                UIManager.Instance?.ShowToast($"Depo Sv.{wh.WarehouseLevel} oldu! Kapasite: {wh.MaxCourierCapacity} Araç, {wh.MaxDriverCapacity} Şoför", isWarning: false);
                Close();
                UIManager.Instance?.SwitchTab(GameTab.Home);
                CourierEmpire.Progression.MapManager.FocusAndAnimateBusinessInWorld("biz_depot");
            }
        }
    }
}
