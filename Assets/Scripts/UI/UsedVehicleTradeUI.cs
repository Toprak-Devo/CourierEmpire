using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.UI
{
    /// <summary>
    /// 2. El Arac Ticaret Pazari (Alim & Satim) modali.
    /// Mavi tema + ModernModalTheme + UISmoothAnimator ile tum ekranlarla uyumludur.
    /// </summary>
    public class UsedVehicleTradeUI : MonoBehaviour
    {
        public static UsedVehicleTradeUI Instance { get; private set; }

        private GameObject _root;
        private RectTransform _scrollContent;
        private readonly Button[] _tabBtns = new Button[2];
        private readonly Image[] _tabBgs = new Image[2];
        private readonly List<GameObject> _rows = new List<GameObject>(12);
        private int _activeTab; // 0 = 2. EL AL, 1 = ARAC SAT
        private bool _built;
        private bool _subscribed;

        public static UsedVehicleTradeUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;
            UsedVehicleTradeUI ui = parent.GetComponent<UsedVehicleTradeUI>();
            if (ui == null) ui = parent.gameObject.AddComponent<UsedVehicleTradeUI>();
            Instance = ui;
            return ui;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (_subscribed && UsedVehicleTradeManager.Instance != null)
                UsedVehicleTradeManager.Instance.OnListingsChanged -= RefreshIfOpen;
            if (Instance == this) Instance = null;
        }

        public void OpenTrade(int initialTab = 0)
        {
            var mgr = UsedVehicleTradeManager.EnsureInstance();
            mgr.EnsureListings();
            if (!_subscribed)
            {
                mgr.OnListingsChanged += RefreshIfOpen;
                _subscribed = true;
            }
            if (!_built) BuildUI();
            _activeTab = Mathf.Clamp(initialTab, 0, 1);
            RefreshView();
            _root.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_root, 0.20f);
        }

        public void CloseTrade()
        {
            if (_root != null && _root.activeSelf)
                UISmoothAnimator.Close(_root, 0.14f);
        }

        private void RefreshIfOpen()
        {
            if (_root != null && _root.activeInHierarchy) RefreshView();
        }

        private void BuildUI()
        {
            _built = true;
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Used_Vehicle_Trade_Modal", new Color(0.04f, 0.07f, 0.13f, 0.74f), null,
                Vector2.zero, Vector2.one, true);
            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 78;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Image dismissBg = UIStyleHelper.CreatePanel(scrim.transform, "Dismiss", new Color(0f, 0f, 0f, 0f), null, Vector2.zero, Vector2.one, true);
            Button dBtn = dismissBg.gameObject.AddComponent<Button>();
            dBtn.transition = Selectable.Transition.None;
            dBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); CloseTrade(); });

            Sprite cardSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "TradeCard", ModernPalette.SurfaceBg, cardSpr,
                new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.94f), true);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            ModernUIKit.CreateModernHeader(
                card.transform, "TİCARET PAZARI", "2. el araç al, eski araçlarını sat", "cart", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); CloseTrade(); },
                new Vector2(0.02f, 0.89f), new Vector2(0.98f, 0.985f));

            // 2 Sekme: 2. EL AL / ARAC SAT
            string[] titles = { "2. EL AL", "ARAÇ SAT" };
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                float x0 = i == 0 ? 0.03f : 0.51f;
                float x1 = i == 0 ? 0.49f : 0.97f;
                _tabBtns[i] = ModernUIKit.CreateModernButton(
                    card.transform, $"TradeTab_{i}", titles[i],
                    i == 0 ? ModernButtonVariant.Upgrade : ModernButtonVariant.Secondary,
                    new Vector2(x0, 0.812f), new Vector2(x1, 0.876f),
                    out _, null, true, 13, 18);
                _tabBgs[i] = _tabBtns[i].GetComponent<Image>();
                _tabBtns[i].onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _activeTab = idx;
                    RefreshView();
                });
            }

            // Ilan yenileme butonu (10 Elmas)
            Button btnRefresh = ModernUIKit.CreateModernButton(
                card.transform, "BtnRefreshListings", $"İLANLARI YENİLE ({UsedVehicleTradeManager.RefreshGemCost} Elmas)",
                ModernButtonVariant.Primary,
                new Vector2(0.03f, 0.742f), new Vector2(0.97f, 0.798f),
                out _, "gem", true, 12, 16);
            btnRefresh.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (UsedVehicleTradeManager.EnsureInstance().TryRefreshWithGems(out string err))
                    UIManager.Instance?.ShowToast("Yeni 2. el ilanlar eklendi!", isWarning: false);
                else
                    UIManager.Instance?.ShowToast(err, isWarning: true);
            });

            _scrollContent = UIStyleHelper.CreateScrollView(
                card.transform, "TradeScroll",
                new Vector2(0.03f, 0.025f), new Vector2(0.97f, 0.730f),
                new Color(0f, 0f, 0f, 0f));

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private void ClearRows()
        {
            for (int i = 0; i < _rows.Count; i++)
                if (_rows[i] != null) Destroy(_rows[i]);
            _rows.Clear();
        }

        private void RefreshView()
        {
            ClearRows();
            for (int i = 0; i < 2; i++)
                if (_tabBgs[i] != null)
                    _tabBgs[i].color = i == _activeTab ? ModernPalette.UpgradeBlue : ModernPalette.SecondaryGray;

            float y = -8f;
            const float rowH = 148f;
            const float gap = 12f;

            if (_activeTab == 0)
            {
                var listings = UsedVehicleTradeManager.EnsureInstance().Listings;
                for (int i = 0; i < listings.Count; i++)
                {
                    var item = listings[i];
                    string id = item.listingId;
                    Color cardCol = item.isSold ? ModernPalette.HeaderNavy : ModernPalette.CardWhite;
                    GameObject row = ModernUIKit.CreateModernCard(_scrollContent, $"UsedRow_{i}", y, rowH, cardCol);
                    UIStyleHelper.CreateLabel(row.transform, "Title", item.displayName, 16, 21, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                        new Vector2(0.03f, 0.62f), new Vector2(0.64f, 0.93f), UIFontWeight.Bold);
                    UIStyleHelper.CreateLabel(row.transform, "Sub", $"Ömür: %{item.lifespanPercent:0}  •  Yıpranma: %{item.wearPercent:0}  •  -%{item.discountPercent}",
                        12, 16, new Color(0.627f, 0.878f, 0.937f, 1f), TextAnchor.MiddleLeft,
                        new Vector2(0.03f, 0.34f), new Vector2(0.64f, 0.62f), UIFontWeight.SemiBold);

                    Color lifeCol = item.lifespanPercent >= 65f ? ModernPalette.RepairGreen : ModernPalette.AmberGold;
                    ModernUIKit.CreateModernProgressBar(row.transform, "LifeBar", item.lifespanPercent / 100f, lifeCol,
                        new Vector2(0.03f, 0.12f), new Vector2(0.62f, 0.28f), false);

                    Button btn = ModernUIKit.CreateModernButton(row.transform, "BtnBuy",
                        item.isSold ? "SATILDI" : $"AL\n₺{item.price:N0}",
                        item.isSold ? ModernButtonVariant.Disabled : ModernButtonVariant.Repair,
                        new Vector2(0.66f, 0.14f), new Vector2(0.97f, 0.86f),
                        out _, null, !item.isSold, 13, 18);
                    if (!item.isSold)
                    {
                        btn.onClick.AddListener(() =>
                        {
                            AudioManager.Instance?.PlayClick();
                            if (UsedVehicleTradeManager.EnsureInstance().TryBuyListing(id, out string err))
                                UIManager.Instance?.ShowToast($"{item.displayName} filona eklendi!", isWarning: false);
                            else
                                UIManager.Instance?.ShowToast(err, isWarning: true);
                        });
                    }
                    _rows.Add(row);
                    y -= (rowH + gap);
                }
            }
            else
            {
                var fleet = FleetManager.Instance;
                if (fleet != null && fleet.OwnedVehicles != null)
                {
                    for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
                    {
                        var v = fleet.OwnedVehicles[i];
                        if (v == null) continue;
                        string uId = v.unitId;
                        double sellPrice = fleet.GetVehicleResaleValue(v);
                        bool canSell = fleet.OwnedVehicles.Count > 1 && !v.isOnCorporateContract && !v.isInCarWash && !v.isInMaintenance;
                        string statusWarn = v.lifespanPercent < 30f ? "  •  Ömür Azaldı!" : "";

                        GameObject row = ModernUIKit.CreateModernCard(_scrollContent, $"SellRow_{i}", y, rowH, ModernPalette.CardWhite);
                        UIStyleHelper.CreateLabel(row.transform, "Title", v.displayName, 16, 21, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                            new Vector2(0.03f, 0.62f), new Vector2(0.64f, 0.93f), UIFontWeight.Bold);
                        UIStyleHelper.CreateLabel(row.transform, "Sub", $"Ömür: %{v.lifespanPercent:0}  •  Yıpranma: %{v.wearLevel:0}{statusWarn}",
                            12, 16, v.lifespanPercent < 30f ? ModernPalette.WarningOrange : new Color(0.627f, 0.878f, 0.937f, 1f), TextAnchor.MiddleLeft,
                            new Vector2(0.03f, 0.34f), new Vector2(0.64f, 0.62f), UIFontWeight.SemiBold);

                        Color lifeCol = v.lifespanPercent >= 65f ? ModernPalette.RepairGreen : (v.lifespanPercent >= 35f ? ModernPalette.AmberGold : ModernPalette.DangerRed);
                        ModernUIKit.CreateModernProgressBar(row.transform, "LifeBar", v.lifespanPercent / 100f, lifeCol,
                            new Vector2(0.03f, 0.12f), new Vector2(0.62f, 0.28f), false);

                        Button btn = ModernUIKit.CreateModernButton(row.transform, "BtnSell",
                            canSell ? $"SAT\n₺{sellPrice:N0}" : "SATILAMAZ",
                            canSell ? ModernButtonVariant.Danger : ModernButtonVariant.Disabled,
                            new Vector2(0.66f, 0.14f), new Vector2(0.97f, 0.86f),
                            out _, null, canSell, 13, 18);
                        if (canSell)
                        {
                            btn.onClick.AddListener(() =>
                            {
                                AudioManager.Instance?.PlayClick();
                                if (FleetManager.Instance.TrySellVehicleForTrade(uId, out double payout, out string err))
                                {
                                    SaveManager.Instance?.SaveGame();
                                    UIManager.Instance?.ShowToast($"Araç satıldı! +₺{payout:N0}", isWarning: false);
                                    RefreshView();
                                }
                                else
                                {
                                    UIManager.Instance?.ShowToast(err, isWarning: true);
                                }
                            });
                        }
                        _rows.Add(row);
                        y -= (rowH + gap);
                    }
                }
            }

            _scrollContent.sizeDelta = new Vector2(0f, Mathf.Max(260f, Mathf.Abs(y) + 16f));
        }
    }
}
