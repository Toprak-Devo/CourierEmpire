using System;
using System.Collections.Generic;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.Simulation;
using CourierEmpire.Vehicles;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Modern mobil tycoon tasarim dilinde Sirket Yonetimi ve Cevrimdisi Kazanc Raporu ekrani.
    /// Ortak ModernUIKit bilesenlerini kullanir.
    /// </summary>
    public class CompanyHubModalUI : MonoBehaviour
    {
        public static CompanyHubModalUI Instance { get; private set; }

        private Transform _canvasRoot;
        private Sprite _cardSprite;
        private Sprite _closeSprite;
        private bool _built;

        private GameObject _hubRoot;
        private RectTransform _scrollContent;
        private ModernStatCardHandle _statReputation;
        private ModernStatCardHandle _statSatisfaction;
        private ModernStatCardHandle _statFuelPrice;

        private readonly Button[] _tabButtons = new Button[3];
        private readonly Image[] _tabBgs = new Image[3];
        private readonly Text[] _tabLabels = new Text[3];
        private int _activeTab;
        private float _liveRefreshTimer;

        private struct AnimatedBarEntry
        {
            public string key;
            public RectTransform fillRt;
            public float targetRatio;
            public bool anchorFromRight;
        }

        private readonly List<GameObject> _dynamicObjects = new List<GameObject>(40);
        private readonly List<AnimatedBarEntry> _animatedBars = new List<AnimatedBarEntry>(16);
        private readonly Dictionary<string, float> _lastBarRatios = new Dictionary<string, float>(16);

        // Cevrimdisi Rapor Modali
        private GameObject _offlineModalRoot;
        private Text _offlineHeaderSub;
        private Text _offlineNetHeroText;
        private Text _offlineSummaryNote;
        private Text _offlineValDeliveries;
        private Text _offlineValGross;
        private Text _offlineValFuel;
        private Text _offlineValStaffMaint;
        private Text _offlineValInsurance;

        private static readonly string[] TabTitles = { "OPERASYON", "SÖZLEŞME", "HEDEFLER" };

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

        public void Initialize(Transform canvasRoot, Sprite cardSprite, Sprite closeSprite)
        {
            _canvasRoot = canvasRoot;
            _cardSprite = cardSprite;
            _closeSprite = closeSprite;
            SubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (CompanySimulationManager.Instance != null)
                CompanySimulationManager.Instance.OnSimulationChanged += RefreshIfOpen;
            if (CommercialSystemsManager.Instance != null)
                CommercialSystemsManager.Instance.OnCommercialStateChanged += RefreshIfOpen;
            if (RetentionAndEventsManager.Instance != null)
                RetentionAndEventsManager.Instance.OnRetentionStateChanged += RefreshIfOpen;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += RefreshIfOpen;
        }

        private void UnsubscribeEvents()
        {
            if (CompanySimulationManager.Instance != null)
                CompanySimulationManager.Instance.OnSimulationChanged -= RefreshIfOpen;
            if (CommercialSystemsManager.Instance != null)
                CommercialSystemsManager.Instance.OnCommercialStateChanged -= RefreshIfOpen;
            if (RetentionAndEventsManager.Instance != null)
                RetentionAndEventsManager.Instance.OnRetentionStateChanged -= RefreshIfOpen;
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= RefreshIfOpen;
        }

        private void Update()
        {
            if (_hubRoot != null && _hubRoot.activeInHierarchy)
            {
                float udt = Time.unscaledDeltaTime;
                for (int i = 0; i < _animatedBars.Count; i++)
                {
                    var bar = _animatedBars[i];
                    if (bar.fillRt == null) continue;
                    float cur = _lastBarRatios.TryGetValue(bar.key, out float prev) ? prev : 0f;
                    // Hedefe ulasmis bar'larda anchor yeniden yazarak Canvas'i dirty etme
                    if (Mathf.Abs(bar.targetRatio - cur) < 0.001f) continue;
                    float next = Mathf.Lerp(cur, bar.targetRatio, Mathf.Clamp01(udt * 8f));
                    if (Mathf.Abs(bar.targetRatio - next) < 0.002f) next = bar.targetRatio;
                    _lastBarRatios[bar.key] = next;
                    if (bar.anchorFromRight)
                    {
                        bar.fillRt.anchorMin = new Vector2(1f - next, 0f);
                        bar.fillRt.anchorMax = Vector2.one;
                    }
                    else
                    {
                        bar.fillRt.anchorMin = Vector2.zero;
                        bar.fillRt.anchorMax = new Vector2(next, 1f);
                    }
                }

                _liveRefreshTimer += udt;
                if (_liveRefreshTimer >= 1.0f)
                {
                    _liveRefreshTimer = 0f;
                    RefreshActiveTab();
                }
            }
        }

        public bool IsOpen => _hubRoot != null && _hubRoot.activeSelf;

        public void OpenHub(int tabIndex = 0)
        {
            if (!_built) BuildHubModal();
            if (_hubRoot == null) return;

            _activeTab = Mathf.Clamp(tabIndex, 0, TabTitles.Length - 1);
            SubscribeEvents();
            RefreshActiveTab();
            _hubRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_hubRoot, 0.16f);
        }

        public void CloseHub()
        {
            if (_hubRoot != null && _hubRoot.activeSelf)
                UISmoothAnimator.Close(_hubRoot, 0.12f);
        }

        private void RefreshIfOpen()
        {
            if (_hubRoot != null && _hubRoot.activeInHierarchy)
                RefreshActiveTab();
        }

        private void BuildHubModal()
        {
            if (_built || _canvasRoot == null) return;
            _built = true;

            Image rootOverlay = UIStyleHelper.CreatePanel(
                _canvasRoot, "Company_Hub_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = rootOverlay.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 68;
            c.pixelPerfect = true;
            rootOverlay.gameObject.AddComponent<GraphicRaycaster>();

            Image scrim = UIStyleHelper.CreatePanel(
                rootOverlay.transform, "HubScrim", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                CloseHub();
            });

            UIThemeConfig theme = UITheme.Current;
            Sprite pillSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : _cardSprite;
            Sprite roundSpr = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : _cardSprite;

            Image card = UIStyleHelper.CreatePanel(
                rootOverlay.transform, "HubCard", theme.backdropColor, null,
                Vector2.zero, Vector2.one, true);
            card.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.BackdropBg, theme, false);

            // 1. Ortak Modern Koyu Petrol Baslik (UIPanelHeader standardi)
            ModernModalTheme.ApplyUniformShell(
                card.transform,
                "ŞİRKET",
                "Operasyon • Sözleşme • Hedefler",
                "company",
                _closeSprite,
                () => { AudioManager.Instance?.PlayClick(); CloseHub(); });

            // 2. 3 KPI StatCard (Itibar, Memnuniyet, Yakit Fiyati)
            _statReputation = ModernUIKit.CreateStatCard(
                card.transform, "Stat_Rep", "İTİBAR", "%60", "star",
                theme.goldBadge,
                new Vector2(0.025f, 0.812f), new Vector2(0.332f, 0.880f));

            _statSatisfaction = ModernUIKit.CreateStatCard(
                card.transform, "Stat_Sat", "MEMNUNİYET", "%68", "medal",
                theme.primaryGreen,
                new Vector2(0.347f, 0.812f), new Vector2(0.653f, 0.880f));

            _statFuelPrice = ModernUIKit.CreateStatCard(
                card.transform, "Stat_Fuel", "YAKIT", "₺38/L", "fast",
                theme.secondaryBlue,
                new Vector2(0.668f, 0.812f), new Vector2(0.975f, 0.880f));

            // Ust 3 KPI kartini koyu PillBg (#122333) + ince border (#4A7491) + beyaz deger ile temala
            StyleDarkKpiCard(card.transform.Find("Stat_Rep"), theme);
            StyleDarkKpiCard(card.transform.Find("Stat_Sat"), theme);
            StyleDarkKpiCard(card.transform.Find("Stat_Fuel"), theme);

            // 3. Yuvarlatilmis Pill Sekme Butonlari
            float tabW = 0.95f / TabTitles.Length;
            for (int i = 0; i < TabTitles.Length; i++)
            {
                int idx = i;
                float xMin = 0.025f + i * tabW + 0.006f;
                float xMax = 0.025f + (i + 1) * tabW - 0.006f;
                _tabButtons[i] = ModernUIKit.CreateModernButton(
                    card.transform, $"Tab_{i}", TabTitles[i],
                    ModernButtonVariant.Secondary,
                    new Vector2(xMin, 0.742f), new Vector2(xMax, 0.800f),
                    out _tabLabels[i], null, true, 14, 19);
                _tabBgs[i] = _tabButtons[i].GetComponent<Image>();
                if (_tabBgs[i] != null)
                {
                    _tabBgs[i].sprite = pillSpr;
                    _tabBgs[i].type = Image.Type.Sliced;
                    _tabBgs[i].pixelsPerUnitMultiplier = 1f;
                }
                Outline tOut = _tabButtons[i].GetComponent<Outline>();
                if (tOut == null) tOut = _tabButtons[i].gameObject.AddComponent<Outline>();
                tOut.effectColor = theme.glassBorder;
                tOut.effectDistance = new Vector2(1f, -1f);
                _tabButtons[i].onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _activeTab = idx;
                    RefreshActiveTab();
                });
            }

            // 3b. Kurumsal Ilanlar (B2B) — ikon yazinin hemen solunda ortali (HorizontalLayoutGroup)
            Button btnCorporate = ModernUIKit.CreateModernButton(
                card.transform, "Btn_Company_Corporate", "KURUMSAL İLANLAR",
                ModernButtonVariant.Upgrade,
                new Vector2(0.025f, 0.674f), new Vector2(0.975f, 0.730f),
                out Text corpLbl, "company", true, 14, 19);
            Image corpImg = btnCorporate.GetComponent<Image>();
            if (corpImg != null)
            {
                corpImg.sprite = roundSpr;
                corpImg.type = Image.Type.Sliced;
                corpImg.pixelsPerUnitMultiplier = 1f;
                corpImg.color = new Color(0.118f, 0.227f, 0.322f, 0.96f); // #1E3A52
            }
            Outline corpOut = btnCorporate.GetComponent<Outline>();
            if (corpOut == null) corpOut = btnCorporate.gameObject.AddComponent<Outline>();
            corpOut.effectColor = theme.glassBorder;
            corpOut.effectDistance = new Vector2(1.2f, -1.2f);
            if (corpLbl != null) corpLbl.color = Color.white;
            // Ikonu metnin hemen soluna ortala
            Transform corpIco = btnCorporate.transform.Find("BtnIcon");
            if (corpIco != null)
            {
                UIStyleHelper.SetAnchors(corpIco.GetComponent<RectTransform>(), new Vector2(0.31f, 0.22f), new Vector2(0.365f, 0.78f));
                Image ci = corpIco.GetComponent<Image>();
                if (ci != null) ci.preserveAspect = true;
            }
            if (corpLbl != null)
            {
                UIStyleHelper.SetAnchors(corpLbl.rectTransform, new Vector2(0.375f, 0.08f), new Vector2(0.73f, 0.92f));
                corpLbl.alignment = TextAnchor.MiddleLeft;
            }
            btnCorporate.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                CorporateContractUI.EnsureInstance()?.OpenContracts();
            });

            // 4. Kaydirilabilir Icerik Alani
            _scrollContent = UIStyleHelper.CreateScrollView(
                card.transform, "HubScroll",
                new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.666f),
                new Color(0f, 0f, 0f, 0f));

            _hubRoot = rootOverlay.gameObject;
            _hubRoot.SetActive(false);
        }

        private void ClearDynamicItems()
        {
            _animatedBars.Clear();
            for (int i = 0; i < _dynamicObjects.Count; i++)
            {
                if (_dynamicObjects[i] != null) Destroy(_dynamicObjects[i]);
            }
            _dynamicObjects.Clear();
        }

        private void RefreshActiveTab()
        {
            if (!_built) return;

            var sim = CompanySimulationManager.Instance;
            if (sim != null)
            {
                if (_statReputation.ValueLabel != null)
                    _statReputation.ValueLabel.text = $"{Mathf.RoundToInt(sim.GetCompanyOverallReputation() * 10f):N0} P";
                if (_statSatisfaction.ValueLabel != null)
                    _statSatisfaction.ValueLabel.text = $"%{sim.CustomerSatisfaction:0}";
                if (_statFuelPrice.ValueLabel != null)
                {
                    float fuel = sim.GetEffectiveFuelPricePerLitre(out bool hasDiscount);
                    _statFuelPrice.ValueLabel.text = hasDiscount ? $"₺{fuel:0}/L (-%15)" : $"₺{fuel:0} / L";
                }
            }

            UIThemeConfig theme = UITheme.Current;
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                bool active = i == _activeTab;
                if (_tabBgs[i] != null) _tabBgs[i].color = active ? theme.secondaryBlue : theme.pillBg;
                if (_tabLabels[i] != null)
                {
                    _tabLabels[i].color = active ? Color.white : new Color(0.847f, 0.902f, 0.949f, 1f); // #D8E6F2
                    _tabLabels[i].fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                }
            }

            ClearDynamicItems();
            float y = -10f;

            switch (_activeTab)
            {
                case 0: y = BuildOperationsTab(y); break;
                case 1: y = BuildContractsTab(y); break;
                case 2: y = BuildGoalsTab(y); break;
            }

            EnforceDarkCardContrast(_scrollContent, theme);

            if (_scrollContent != null)
                _scrollContent.sizeDelta = new Vector2(0f, Mathf.Max(300f, Mathf.Abs(y) + 22f));
        }

        private static void StyleDarkKpiCard(Transform kpiTr, UIThemeConfig theme)
        {
            if (kpiTr == null || theme == null) return;
            Image bg = kpiTr.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : bg.sprite;
                bg.type = Image.Type.Sliced;
                bg.pixelsPerUnitMultiplier = 1f;
                bg.color = theme.pillBg; // #122333
                bg.raycastTarget = false;
            }
            Outline ol = kpiTr.GetComponent<Outline>();
            if (ol == null) ol = kpiTr.gameObject.AddComponent<Outline>();
            ol.effectColor = theme.glassBorder; // #4A7491
            ol.effectDistance = new Vector2(1.1f, -1.1f);

            Text[] txts = kpiTr.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < txts.Length; i++)
            {
                string n = txts[i].gameObject.name.ToLowerInvariant();
                if (n.Contains("val") || n.Contains("num"))
                {
                    txts[i].color = Color.white;
                    txts[i].fontStyle = FontStyle.Bold;
                }
                else
                {
                    txts[i].color = theme.glassSubtitleText; // #9FB4C7
                }
            }
        }

        /// <summary>
        /// Koyu lacivert kartlar (#1A2F42) uzerinde kalan koyu gri/siyah yazilari ve pasif
        /// buton arka planlarini yuksek kontrastli beyaz (#FFFFFF) ve acik gri-mavi (#BFD4E6) yapar.
        /// </summary>
        private static void EnforceDarkCardContrast(Transform container, UIThemeConfig theme)
        {
            if (container == null || theme == null) return;

            Color subLight = new Color(0.749f, 0.831f, 0.902f, 1f); // #BFD4E6
            Color disabledTxt = new Color(0.847f, 0.902f, 0.949f, 1f); // #D8E6F2

            // Pasif/koyu ya da soluk beyaz butonlari #263442 + #D8E6F2 yap
            Button[] btns = container.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < btns.Length; i++)
            {
                Button b = btns[i];
                if (b == null) continue;
                Image bImg = b.GetComponent<Image>();
                if (bImg != null)
                {
                    Color c = bImg.color;
                    float lum = (c.r + c.g + c.b) / 3f;
                    bool isNeutralGray = Mathf.Abs(c.r - c.g) < 0.08f && Mathf.Abs(c.g - c.b) < 0.08f;
                    if (!b.interactable || (isNeutralGray && lum > 0.55f))
                    {
                        bImg.color = theme.lockedCardBg; // #263442
                        Text[] bTxts = b.GetComponentsInChildren<Text>(true);
                        for (int j = 0; j < bTxts.Length; j++)
                            bTxts[j].color = disabledTxt;
                    }
                    else
                    {
                        Text[] bTxts = b.GetComponentsInChildren<Text>(true);
                        for (int j = 0; j < bTxts.Length; j++)
                        {
                            float tl = (bTxts[j].color.r + bTxts[j].color.g + bTxts[j].color.b) / 3f;
                            if (tl < 0.55f) bTxts[j].color = Color.white;
                        }
                    }
                }
            }

            // Kart icindeki kalan koyu metinleri yuksek kontrasta cevir
            Text[] texts = container.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (t == null) continue;
                Color c = t.color;
                float lum = (c.r + c.g + c.b) / 3f;
                if (lum < 0.55f)
                {
                    string n = t.gameObject.name.ToLowerInvariant();
                    bool isTitle = n.Contains("title") || n.Contains("name") || n.Contains("header") || t.fontStyle == FontStyle.Bold;
                    t.color = isTitle ? Color.white : subLight;
                }
                t.raycastTarget = false;
            }
        }

        private GameObject AddCard(float yTop, float height, Color bgColor)
        {
            UIThemeConfig theme = UITheme.Current;
            // Eski acik gri/beyaz kart renklerini koyu glass CardBg (#1A2F42) ile degistir
            float lum = (bgColor.r + bgColor.g + bgColor.b) / 3f;
            Color finalBg = lum > 0.65f ? theme.glassCardBg : bgColor;
            GameObject card = ModernUIKit.CreateModernCard(_scrollContent, $"HubCard_{_dynamicObjects.Count}", yTop, height, finalBg);
            Image cImg = card.GetComponent<Image>();
            if (cImg != null)
            {
                cImg.sprite = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : cImg.sprite;
                cImg.type = Image.Type.Sliced;
                cImg.pixelsPerUnitMultiplier = 1f;
                cImg.raycastTarget = false;
            }
            Outline ol = card.GetComponent<Outline>();
            if (ol == null) ol = card.AddComponent<Outline>();
            ol.effectColor = theme.glassBorder;
            ol.effectDistance = new Vector2(1.1f, -1.1f);
            _dynamicObjects.Add(card);
            return card;
        }

        private float AddSectionTitle(string title, float yTop)
        {
            GameObject go = new GameObject($"Sec_{_dynamicObjects.Count}");
            go.transform.SetParent(_scrollContent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.02f, 1f);
            rt.anchorMax = new Vector2(0.98f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yTop);
            rt.sizeDelta = new Vector2(0f, 46f);

            UIStyleHelper.CreatePanel(
                go.transform, "Accent", UITheme.Current.secondaryBlue, UIKenneySkin.PillSprite,
                new Vector2(0f, 0.18f), new Vector2(0.014f, 0.82f), false);

            UIStyleHelper.CreateLabel(
                go.transform, "Txt", title,
                18, 23, new Color(0.847f, 0.910f, 0.961f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.032f, 0.04f), new Vector2(0.98f, 0.96f), UIFontWeight.Bold);

            _dynamicObjects.Add(go);
            return yTop - 52f;
        }

        private float BuildOperationsTab(float y)
        {
            var sim = CompanySimulationManager.Instance;
            var comm = CommercialSystemsManager.Instance;
            var fleet = FleetManager.Instance;

            // 1. Musteri Memnuniyeti Karti
            if (sim != null)
            {
                float sat = sim.CustomerSatisfaction;
                float satMult = sim.GetSatisfactionIncomeMultiplier();
                Color barCol = sat >= 75f ? ModernPalette.RepairGreen : (sat >= 45f ? ModernPalette.WarningOrange : ModernPalette.DangerRed);

                GameObject satCard = AddCard(y, 166f, ModernPalette.CardWhite);

                UIStyleHelper.CreateLabel(
                    satCard.transform, "Title", "Müşteri Memnuniyeti",
                    20, 25, ModernPalette.TextInk,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.66f), new Vector2(0.66f, 0.94f));

                ModernUIKit.CreateStatusBadge(
                    satCard.transform, "MultBadge", $"Gelir {satMult:0.00}x",
                    barCol, Color.white,
                    new Vector2(0.68f, 0.68f), new Vector2(0.97f, 0.92f), out _, 13, 17);

                UIStyleHelper.CreateLabel(
                    satCard.transform, "Sub", "Zamanında ve hasarsız teslimatlarla kademeli olarak yükselir.",
                    15, 19, ModernPalette.TextMuted,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.40f), new Vector2(0.97f, 0.64f));

                float satTarget = Mathf.Clamp01(sat / 100f);
                string satKey = "hub_sat";
                float satStart = _lastBarRatios.TryGetValue(satKey, out float prevS) ? prevS : satTarget;
                var bar = ModernUIKit.CreateModernProgressBar(
                    satCard.transform, "SatBar", satStart, barCol,
                    new Vector2(0.03f, 0.14f), new Vector2(0.80f, 0.29f));
                Transform satBarTr = satCard.transform.Find("SatBar");
                if (satBarTr != null)
                {
                    Image trackImg = satBarTr.GetComponent<Image>();
                    if (trackImg != null)
                    {
                        trackImg.sprite = UIKenneySkin.PillSprite;
                        trackImg.type = Image.Type.Sliced;
                        trackImg.pixelsPerUnitMultiplier = 1f;
                        trackImg.color = new Color(0.071f, 0.137f, 0.200f, 0.96f); // #122333
                    }
                }
                if (bar.FillRect != null)
                {
                    Image fillImg = bar.FillRect.GetComponent<Image>();
                    if (fillImg != null)
                    {
                        fillImg.sprite = UIKenneySkin.PillSprite;
                        fillImg.type = Image.Type.Sliced;
                        fillImg.pixelsPerUnitMultiplier = 1f;
                        fillImg.color = barCol;
                    }
                }
                _animatedBars.Add(new AnimatedBarEntry { key = satKey, fillRt = bar.FillRect, targetRatio = satTarget, anchorFromRight = false });

                UIStyleHelper.CreateLabel(
                    satCard.transform, "SatPct", $"%{sat:0}",
                    18, 23, barCol, TextAnchor.MiddleRight,
                    new Vector2(0.82f, 0.10f), new Vector2(0.97f, 0.36f));

                y -= 180f;
            }

            // 2. Acil Teslimat Firsatlari
            y = AddSectionTitle("ACİL TESLİMAT FIRSATLARI", y);
            if (comm != null && comm.UrgentOffers.Count > 0)
            {
                for (int i = 0; i < comm.UrgentOffers.Count; i++)
                {
                    var u = comm.UrgentOffers[i];
                    GameObject card = AddCard(y, 178f, new Color(0.118f, 0.173f, 0.227f, 0.98f)); // #1E2C3A
                    Outline uOut = card.GetComponent<Outline>();
                    if (uOut == null) uOut = card.AddComponent<Outline>();
                    uOut.effectColor = new Color(0.961f, 0.620f, 0.043f, 0.65f); // #F59E0B %65 alfa
                    uOut.effectDistance = new Vector2(1.4f, -1.4f);

                    // Sol kenar ince dikey kehribar vurgu cizgisi
                    UIStyleHelper.CreatePanel(
                        card.transform, "UrgentLeftBar", new Color(0.961f, 0.620f, 0.043f, 1f), UIKenneySkin.PillSprite,
                        new Vector2(0.008f, 0.14f), new Vector2(0.018f, 0.86f), false);

                    UIStyleHelper.CreateLabel(
                        card.transform, "Title", $"ACİL • {u.clientName}",
                        20, 25, new Color(0.984f, 0.749f, 0.141f, 1f), // #FBBF24 Bold
                        TextAnchor.MiddleLeft, new Vector2(0.035f, 0.68f), new Vector2(0.66f, 0.94f), UIFontWeight.Bold);

                    // Geri sayim hapi: son 10 saniyede #EF4444 kirmizi, ustunde #D97706 kehribar
                    Color cdColor = u.remainingSeconds <= 10f
                        ? new Color(0.937f, 0.267f, 0.267f, 1f)  // #EF4444
                        : new Color(0.851f, 0.467f, 0.024f, 1f); // #D97706
                    Image cdPill = UIStyleHelper.CreatePanel(
                        card.transform, "OfferCountdown", cdColor, UIKenneySkin.PillSprite,
                        new Vector2(0.68f, 0.69f), new Vector2(0.97f, 0.93f), false);
                    cdPill.type = Image.Type.Sliced;
                    UIStyleHelper.CreateLabel(
                        cdPill.transform, "Txt", $"{Mathf.Max(0, Mathf.CeilToInt(u.remainingSeconds))} sn",
                        14, 18, Color.white, TextAnchor.MiddleCenter,
                        Vector2.zero, Vector2.one, UIFontWeight.Bold);

                    Text rewLbl = UIStyleHelper.CreateLabel(
                        card.transform, "Reward",
                        $"Ödül: <color=#34D399>+₺{u.reward:N0}</color>  •  Teslimat Limiti: {u.timeLimitSeconds:0} sn",
                        16, 20, Color.white,
                        TextAnchor.MiddleLeft, new Vector2(0.035f, 0.38f), new Vector2(0.64f, 0.64f), UIFontWeight.SemiBold);
                    rewLbl.supportRichText = true;

                    UIStyleHelper.CreateLabel(
                        card.transform, "Sub",
                        u.isAccepted ? "Kuryeye atandı! Yolda tamamlanıyor." : "Süre dolmadan kabul ederek ekstra gelir kazan.",
                        14, 18, new Color(0.749f, 0.831f, 0.902f, 1f), // #BFD4E6
                        TextAnchor.MiddleLeft, new Vector2(0.035f, 0.10f), new Vector2(0.64f, 0.36f), UIFontWeight.Regular);

                    string offerId = u.offerId;
                    Button btn = ModernUIKit.CreateModernButton(
                        card.transform, "BtnAccept", u.isAccepted ? "SIRADA" : "KABUL ET",
                        u.isAccepted ? ModernButtonVariant.Secondary : ModernButtonVariant.Upgrade,
                        new Vector2(0.66f, 0.12f), new Vector2(0.97f, 0.56f),
                        out Text acceptLbl, u.isAccepted ? "check" : "fast", !u.isAccepted, 15, 20);
                    Image accImg = btn.GetComponent<Image>();
                    if (accImg != null)
                    {
                        accImg.sprite = UIKenneySkin.PillSprite;
                        accImg.type = Image.Type.Sliced;
                        accImg.pixelsPerUnitMultiplier = 1f;
                        if (!u.isAccepted) accImg.color = new Color(0.063f, 0.725f, 0.506f, 1f); // #10B981
                    }
                    if (acceptLbl != null)
                    {
                        acceptLbl.color = Color.white;
                        acceptLbl.fontStyle = FontStyle.Bold;
                    }
                    btn.onClick.AddListener(() =>
                    {
                        AudioManager.Instance?.PlayClick();
                        string msg = "Acil teslimat için yolda aktif araç yok.";
                        if (CommercialSystemsManager.Instance != null && CommercialSystemsManager.Instance.TryAcceptUrgentOffer(offerId, out msg))
                        {
                            UIManager.Instance?.ShowToast(msg, isWarning: false);
                            RefreshActiveTab();
                        }
                        else
                        {
                            UIManager.Instance?.ShowToast(msg, isWarning: true);
                        }
                    });
                    y -= 192f;
                }
            }
            else
            {
                GameObject empty = ModernUIKit.CreateEmptyState(_scrollContent, $"EmptyUrg_{_dynamicObjects.Count}", y, "Şu an bekleyen acil teslimat teklifi bulunmuyor.", "info");
                _dynamicObjects.Add(empty);
                y -= 128f;
            }

            // 3. Filo Yakit ve Sigorta Yonetimi
            y = AddSectionTitle("FİLO YAKIT & SİGORTA YÖNETİMİ", y);
            GameObject refuelAllCard = AddCard(y, 132f, ModernPalette.CardMint);
            float fuelPrice = sim != null ? sim.GetEffectiveFuelPricePerLitre(out _) : CompanySimulationManager.BASE_FUEL_PRICE;
            UIStyleHelper.CreateLabel(
                refuelAllCard.transform, "InfoTitle", $"İstasyon Litre Fiyatı: ₺{fuelPrice:0}",
                16, 20, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.50f), new Vector2(0.60f, 0.90f), UIFontWeight.Bold);
            UIStyleHelper.CreateLabel(
                refuelAllCard.transform, "InfoSub", "Tüm filonun yakıt depolarını tek tıkla doldur.",
                13, 17, new Color(0.749f, 0.831f, 0.902f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.12f), new Vector2(0.60f, 0.52f), UIFontWeight.Regular);
            Button btnAllFuel = ModernUIKit.CreateModernButton(
                refuelAllCard.transform, "BtnRefuelAll", "TÜMÜNÜ DOLDUR",
                ModernButtonVariant.Primary,
                new Vector2(0.62f, 0.18f), new Vector2(0.97f, 0.82f),
                out _, "fast", true, 15, 19);
            btnAllFuel.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (FleetManager.Instance != null && FleetManager.Instance.TryRefuelAllVehicles(out int cnt, out double cost))
                {
                    SaveManager.Instance?.SaveGame();
                    UIManager.Instance?.ShowToast($"{cnt} aracın deposu dolduruldu (-₺{cost:N0}).", isWarning: false);
                    RefreshActiveTab();
                }
                else
                {
                    UIManager.Instance?.ShowToast("Doldurulacak araç veya yeterli bakiye yok.", isWarning: true);
                }
            });
            y -= 146f;

            // 5'ten fazla arac varsa Toplu Sigorta / Toplu Kasko karti
            if (fleet != null && fleet.OwnedVehicles != null && fleet.OwnedVehicles.Count > 5)
            {
                GameObject bulkInsCard = AddCard(y, 120f, ModernPalette.HeaderNavy);
                Button btnBulkBasic = ModernUIKit.CreateModernButton(
                    bulkInsCard.transform, "BtnBulkInsurance", "TOPLU SİGORTA (TEMEL)",
                    ModernButtonVariant.Upgrade,
                    new Vector2(0.03f, 0.16f), new Vector2(0.485f, 0.84f),
                    out _, "lock", true, 13, 17);
                btnBulkBasic.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    int cnt = 0;
                    for (int vi = 0; vi < fleet.OwnedVehicles.Count; vi++)
                    {
                        var fv = fleet.OwnedVehicles[vi];
                        if (fv != null && fv.insuranceTier < (int)InsuranceTier.Basic && fleet.TrySetVehicleInsurance(fv.unitId, InsuranceTier.Basic, out _))
                            cnt++;
                    }
                    if (cnt > 0)
                    {
                        SaveManager.Instance?.SaveGame();
                        UIManager.Instance?.ShowToast($"{cnt} araca Temel Sigorta yapıldı.", isWarning: false);
                        RefreshActiveTab();
                    }
                    else
                        UIManager.Instance?.ShowToast("Uygun araç veya yeterli bakiye yok.", isWarning: true);
                });

                Button btnBulkFull = ModernUIKit.CreateModernButton(
                    bulkInsCard.transform, "BtnBulkKasko", "TOPLU KASKO (FULL)",
                    ModernButtonVariant.Repair,
                    new Vector2(0.515f, 0.16f), new Vector2(0.97f, 0.84f),
                    out _, "star", true, 13, 17);
                btnBulkFull.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    int cnt = 0;
                    for (int vi = 0; vi < fleet.OwnedVehicles.Count; vi++)
                    {
                        var fv = fleet.OwnedVehicles[vi];
                        if (fv != null && fv.insuranceTier < (int)InsuranceTier.Comprehensive && fleet.TrySetVehicleInsurance(fv.unitId, InsuranceTier.Comprehensive, out _))
                            cnt++;
                    }
                    if (cnt > 0)
                    {
                        SaveManager.Instance?.SaveGame();
                        UIManager.Instance?.ShowToast($"{cnt} araca Full Kasko yapıldı.", isWarning: false);
                        RefreshActiveTab();
                    }
                    else
                        UIManager.Instance?.ShowToast("Uygun araç veya yeterli bakiye yok.", isWarning: true);
                });
                y -= 134f;
            }

            if (fleet != null && fleet.OwnedVehicles != null)
            {
                for (int i = 0; i < fleet.OwnedVehicles.Count; i++)
                {
                    var v = fleet.OwnedVehicles[i];
                    if (v == null) continue;
                    string uId = v.unitId;
                    float tank = fleet.GetTierFuelTankLitres(v.tierIndex);
                    string fuelTxt = tank <= 0.1f ? "Elektrikli / Yakıtsız" : $"Yakıt: %{v.fuelLevel:0}";
                    InsuranceTier curIns = (InsuranceTier)v.insuranceTier;
                    InsuranceTier nextIns = (InsuranceTier)(((int)curIns + 1) % 4);
                    double nextCost = CompanySimulationManager.GetInsuranceUpfrontCost(nextIns);

                    var tierCfg = fleet.GetTierConfig(v.tierIndex);
                    Sprite preview = tierCfg != null ? tierCfg.previewIcon : null;
                    VehicleOperationalState vState = fleet.GetVehicleState(v);
                    Color stCol = vState == VehicleOperationalState.Delivering ? ModernPalette.RepairGreen
                        : (vState == VehicleOperationalState.Broken || vState == VehicleOperationalState.OutOfFuel ? ModernPalette.DangerRed
                        : (vState == VehicleOperationalState.InMaintenance || vState == VehicleOperationalState.InCarWash ? ModernPalette.WarningOrange : ModernPalette.HeaderNavyMid));

                    GameObject vCard = AddCard(y, 240f, ModernPalette.CardWhite);

                    ModernUIKit.PopulateVehicleCardHeader(
                        vCard.transform, v.displayName, preview,
                        FleetManager.GetVehicleStateLabel(vState), stCol, 0.69f, 0.94f);

                    UIStyleHelper.CreateLabel(
                        vCard.transform, "Sub",
                        $"{fuelTxt}  •  Ömür: %{v.lifespanPercent:0}  •  Sigorta: {CompanySimulationManager.GetInsuranceLabel(curIns)}",
                        15, 19, ModernPalette.TextMuted,
                        TextAnchor.MiddleLeft, new Vector2(0.03f, 0.48f), new Vector2(0.97f, 0.67f));

                    if (tank > 0.1f)
                    {
                        Color fCol = v.fuelLevel > 35f ? ModernPalette.PrimaryTeal : (v.fuelLevel > 15f ? ModernPalette.WarningOrange : ModernPalette.DangerRed);
                        ModernUIKit.CreateModernProgressBar(
                            vCard.transform, "FuelBar", v.fuelLevel / 100f, fCol,
                            new Vector2(0.03f, 0.36f), new Vector2(0.97f, 0.46f));
                    }

                    // Esit olculerde modern dikdortgen Yakit ve Sigorta butonlari
                    bool canRefuel = tank > 0.1f && v.fuelLevel < 99.5f;
                    string fuelBtnTxt = tank <= 0.1f ? "YAKIT GEREKMEZ"
                        : (v.fuelLevel >= 99f ? "DEPO DOLU" : $"YAKIT AL (₺{fleet.GetRefuelCostForVehicle(v):N0})");
                    ModernButtonVariant fuelVar = !canRefuel
                        ? ModernButtonVariant.Disabled
                        : (v.fuelLevel <= 15f ? ModernButtonVariant.Danger : ModernButtonVariant.Primary);

                    Button fBtn = ModernUIKit.CreateModernButton(
                        vCard.transform, "BtnFuel", fuelBtnTxt,
                        fuelVar,
                        new Vector2(0.03f, 0.07f), new Vector2(0.488f, 0.31f),
                        out _, canRefuel ? "fast" : null, canRefuel, 14, 18);
                    fBtn.onClick.AddListener(() =>
                    {
                        AudioManager.Instance?.PlayClick();
                        string msg = "Yakıt alınamadı.";
                        if (FleetManager.Instance != null && FleetManager.Instance.TryRefuelVehicle(uId, out _, out msg))
                        {
                            SaveManager.Instance?.SaveGame();
                            UIManager.Instance?.ShowToast(msg, isWarning: false);
                            RefreshActiveTab();
                        }
                        else
                        {
                            UIManager.Instance?.ShowToast(msg, isWarning: true);
                        }
                    });

                    bool isInsMax = curIns >= InsuranceTier.Comprehensive;
                    nextIns = isInsMax ? InsuranceTier.Comprehensive : (InsuranceTier)((int)curIns + 1);
                    nextCost = isInsMax ? 0 : CompanySimulationManager.GetInsuranceUpfrontCost(nextIns);
                    string insBtnLabel = isInsMax
                        ? "KASKO MAX"
                        : $"SİGORTA: {CompanySimulationManager.GetInsuranceLabel(nextIns).Split(' ')[0].ToUpperInvariant()} (₺{nextCost:N0})";
                    ModernButtonVariant insVar = isInsMax ? ModernButtonVariant.Disabled : ModernButtonVariant.Upgrade;
                    Button iBtn = ModernUIKit.CreateModernButton(
                        vCard.transform, "BtnIns", insBtnLabel,
                        insVar,
                        new Vector2(0.512f, 0.07f), new Vector2(0.97f, 0.31f),
                        out _, isInsMax ? null : "lock", !isInsMax, 14, 18);
                    if (!isInsMax)
                    {
                        iBtn.onClick.AddListener(() =>
                        {
                            AudioManager.Instance?.PlayClick();
                            string msg = $"Sigorta için ₺{nextCost:N0} gerekli.";
                            if (FleetManager.Instance != null && FleetManager.Instance.TrySetVehicleInsurance(uId, nextIns, out msg))
                            {
                                SaveManager.Instance?.SaveGame();
                                UIManager.Instance?.ShowToast(msg, isWarning: false);
                                RefreshActiveTab();
                            }
                            else
                            {
                                UIManager.Instance?.ShowToast(msg, isWarning: true);
                            }
                        });
                    }

                    y -= 254f;
                }
            }

            return y;
        }

        private float BuildContractsTab(float y)
        {
            var comm = CommercialSystemsManager.Instance;
            if (comm == null) return y;

            y = AddSectionTitle($"AKTİF SÖZLEŞMELER ({comm.ActiveContracts.Count}/{CommercialSystemsManager.MAX_ACTIVE_CONTRACTS})", y);
            if (comm.ActiveContracts.Count == 0)
            {
                GameObject empty = ModernUIKit.CreateEmptyState(_scrollContent, $"EmptyCnt_{_dynamicObjects.Count}", y, "Aktif teslimat sözleşmen yok. Aşağıdan yeni anlaşma imzalayabilirsin.", "info");
                _dynamicObjects.Add(empty);
                y -= 128f;
            }
            else
            {
                for (int i = 0; i < comm.ActiveContracts.Count; i++)
                {
                    var c = comm.ActiveContracts[i];
                    GameObject card = AddCard(y, 192f, ModernPalette.CardMint);
                    string tag = c.isCorporate ? "[KURUMSAL]" : (c.tier == (int)ContractTier.MarketChain ? "[MARKET]" : "[ESNAF]");

                    UIStyleHelper.CreateLabel(
                        card.transform, "Title", $"{tag} {c.clientName} • {c.completedDeliveries}/{c.requiredDeliveries}",
                        19, 24, ModernPalette.TextInk,
                        TextAnchor.MiddleLeft, new Vector2(0.03f, 0.68f), new Vector2(0.68f, 0.94f));

                    ModernUIKit.CreateCountdownBadge(
                        card.transform, "CntTimer", c.remainingSeconds,
                        new Vector2(0.70f, 0.69f), new Vector2(0.97f, 0.93f));

                    float prog = Mathf.Clamp01((float)c.completedDeliveries / Mathf.Max(1, c.requiredDeliveries));
                    ModernUIKit.CreateModernProgressBar(
                        card.transform, "ProgBar", prog, ModernPalette.RepairGreen,
                        new Vector2(0.03f, 0.50f), new Vector2(0.97f, 0.63f));

                    UIStyleHelper.CreateLabel(
                        card.transform, "Sub",
                        $"Prim: +₺{c.fixedPayout:N0} (+₺{c.perDeliveryBonus:N0}/tes) • Min %{c.minSatisfactionRequired:0} Memnuniyet\nİhlal Cezası: ₺{c.penaltyAmount:N0}",
                        15, 19, ModernPalette.TextMuted,
                        TextAnchor.MiddleLeft, new Vector2(0.03f, 0.06f), new Vector2(0.97f, 0.46f));
                    y -= 206f;
                }
            }

            y = AddSectionTitle("YENİ SÖZLEŞME TEKLİFLERİ", y);
            for (int i = 0; i < comm.AvailableContracts.Count; i++)
            {
                var c = comm.AvailableContracts[i];
                string cId = c.contractId;
                string durLabel = c.durationType == 2 ? "Aylık" : (c.durationType == 1 ? "Haftalık" : "Günlük");
                string regName = CompanySimulationManager.Instance != null
                    ? CompanySimulationManager.Instance.GetOrCreateRegionRecord(c.regionId).regionNameTR
                    : c.regionId;

                GameObject card = AddCard(y, 194f, c.isCorporate ? ModernPalette.CardWarm : ModernPalette.CardWhite);
                UIStyleHelper.CreateLabel(
                    card.transform, "Title",
                    $"{(c.isCorporate ? "[KURUMSAL] " : "")}{c.clientName} ({durLabel})",
                    19, 24, ModernPalette.TextInk,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.64f), new Vector2(0.66f, 0.94f));
                UIStyleHelper.CreateLabel(
                    card.transform, "Sub",
                    $"Bölge: {regName} • Hedef: {c.requiredDeliveries} Teslimat ({Mathf.CeilToInt(c.totalDurationSeconds)}sn)\n" +
                    $"Ödeme: ₺{c.fixedPayout:N0} + ₺{c.perDeliveryBonus:N0}/paket • Min %{c.minSatisfactionRequired:0}",
                    15, 19, ModernPalette.TextMuted,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(0.66f, 0.62f));

                Button signBtn = ModernUIKit.CreateModernButton(
                    card.transform, "BtnSign", "İMZALA",
                    ModernButtonVariant.Primary,
                    new Vector2(0.68f, 0.20f), new Vector2(0.97f, 0.80f),
                    out _, "check", true, 16, 20);
                signBtn.onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    string msg = "Sözleşme imzalanamadı.";
                    if (CommercialSystemsManager.Instance != null && CommercialSystemsManager.Instance.TryAcceptContract(cId, out msg))
                    {
                        SaveManager.Instance?.SaveGame();
                        UIManager.Instance?.ShowToast(msg, isWarning: false);
                        RefreshActiveTab();
                    }
                    else
                    {
                        UIManager.Instance?.ShowToast(msg, isWarning: true);
                    }
                });
                y -= 208f;
            }

            return y;
        }

        private float BuildCompetitionTab(float y)
        {
            var sim = CompanySimulationManager.Instance;
            var comm = CommercialSystemsManager.Instance;

            y = AddSectionTitle("BÖLGESEL İTİBAR & PAZAR HAKİMİYETİ", y);
            if (sim != null)
            {
                Color rivalColor = new Color(0.88f, 0.34f, 0.34f, 0.88f);

                for (int i = 0; i < sim.RegionReputations.Count; i++)
                {
                    var r = sim.RegionReputations[i];
                    float rivalShare = comm != null ? comm.GetTotalCompetitorShareInRegion(r.regionId) : 45f;
                    bool isLeader = r.marketSharePercent >= 50f;

                    GameObject card = AddCard(y, 246f, ModernPalette.CardWhite);

                    UIStyleHelper.CreateLabel(
                        card.transform, "Title", r.regionNameTR,
                        20, 26, ModernPalette.TextInk,
                        TextAnchor.MiddleLeft, new Vector2(0.03f, 0.77f), new Vector2(0.60f, 0.95f));

                    ModernUIKit.CreateStatusBadge(
                        card.transform, "Badge",
                        isLeader ? $"LİDER • {r.deliveriesCompleted} tes." : $"Teslimat: {r.deliveriesCompleted}",
                        isLeader ? ModernPalette.RepairGreen : ModernPalette.CardMint,
                        isLeader ? Color.white : ModernPalette.PrimaryTeal,
                        new Vector2(0.62f, 0.78f), new Vector2(0.97f, 0.94f), out _, 13, 17);

                    // Bolgesel Itibar
                    UIStyleHelper.CreateLabel(
                        card.transform, "RepLbl", "Bölgesel İtibar",
                        15, 19, ModernPalette.TextInk,
                        TextAnchor.MiddleLeft, new Vector2(0.03f, 0.59f), new Vector2(0.55f, 0.74f));
                    UIStyleHelper.CreateLabel(
                        card.transform, "RepPct", $"{Mathf.RoundToInt(r.reputationScore * 10f):N0} P",
                        17, 21, ModernPalette.WarningOrange,
                        TextAnchor.MiddleRight, new Vector2(0.65f, 0.59f), new Vector2(0.97f, 0.74f));

                    float repTarget = Mathf.Clamp01(r.reputationScore / 100f);
                    string repKey = $"rep_{r.regionId}";
                    float repStart = _lastBarRatios.TryGetValue(repKey, out float prevRep) ? prevRep : 0f;
                    var repBar = ModernUIKit.CreateModernProgressBar(
                        card.transform, "RepBg", repStart, ModernPalette.AmberGold,
                        new Vector2(0.03f, 0.44f), new Vector2(0.97f, 0.56f));
                    _animatedBars.Add(new AnimatedBarEntry { key = repKey, fillRt = repBar.FillRect, targetRatio = repTarget, anchorFromRight = false });

                    // Pazar Hakimiyeti
                    UIStyleHelper.CreateLabel(
                        card.transform, "DomLbl", "Pazar Hakimiyeti",
                        15, 19, ModernPalette.TextInk,
                        TextAnchor.MiddleLeft, new Vector2(0.03f, 0.25f), new Vector2(0.44f, 0.40f));
                    UIStyleHelper.CreateLabel(
                        card.transform, "DomPct", $"Sen: %{r.marketSharePercent:0.0}  |  Rakip: %{rivalShare:0.0}",
                        15, 19, ModernPalette.PrimaryTeal,
                        TextAnchor.MiddleRight, new Vector2(0.44f, 0.25f), new Vector2(0.97f, 0.40f));

                    float playerTarget = Mathf.Clamp01(r.marketSharePercent / 100f);
                    string domKey = $"dom_{r.regionId}";
                    float domStart = _lastBarRatios.TryGetValue(domKey, out float prevDom) ? prevDom : 0f;
                    var domBar = ModernUIKit.CreateModernProgressBar(
                        card.transform, "ShareBg", domStart, ModernPalette.PrimaryTeal,
                        new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.21f));
                    _animatedBars.Add(new AnimatedBarEntry { key = domKey, fillRt = domBar.FillRect, targetRatio = playerTarget, anchorFromRight = false });

                    float rivalTarget = Mathf.Clamp(rivalShare / 100f, 0f, Mathf.Max(0f, 1f - playerTarget));
                    string rivKey = $"riv_{r.regionId}";
                    float rivStart = _lastBarRatios.TryGetValue(rivKey, out float prevRiv) ? prevRiv : 0f;
                    Image rivFill = UIStyleHelper.CreatePanel(
                        domBar.FillRect.parent, "RivalFill", rivalColor, UIKenneySkin.ButtonFlat,
                        new Vector2(1f - rivStart, 0f), Vector2.one, false);
                    _animatedBars.Add(new AnimatedBarEntry { key = rivKey, fillRt = rivFill.rectTransform, targetRatio = rivalTarget, anchorFromRight = true });

                    y -= 260f;
                }
            }

            y = AddSectionTitle("RAKİP KARGO FİRMALARI", y);
            if (comm != null)
            {
                for (int i = 0; i < comm.Competitors.Count; i++)
                {
                    var comp = comm.Competitors[i];
                    GameObject card = ModernUIKit.CreateNotificationCard(
                        _scrollContent, $"Comp_{i}", y, 146f,
                        comp.companyName,
                        $"Filo: {comp.fleetSize} Araç  •  Kalite: %{comp.serviceQuality:0}  •  Hız: {comp.deliverySpeedScore:0}  •  Fiyat: {comp.pricingIndex:0.00}x",
                        "users",
                        comp.activeCampaignTimer > 0f ? ModernPalette.WarningOrange : ModernPalette.HeaderNavyMid,
                        ModernPalette.CardWhite,
                        comp.activeCampaignTimer > 0f ? "KAMPANYA" : "AKTİF");
                    _dynamicObjects.Add(card);
                    y -= 160f;
                }
            }

            return y;
        }

        private float BuildGoalsTab(float y)
        {
            var ret = RetentionAndEventsManager.Instance;
            if (ret == null) return y;

            if (ret.ActiveSeasonalEvent != null)
            {
                var s = ret.ActiveSeasonalEvent;
                y = AddSectionTitle("SEZONLUK ETKİNLİK", y);
                GameObject sCard = AddCard(y, 190f, ModernPalette.CardWarm);

                UIStyleHelper.CreateLabel(
                    sCard.transform, "Title", $"{s.titleTR} ({Mathf.Min(s.completedDeliveries, s.targetDeliveries)}/{s.targetDeliveries})",
                    19, 25, ModernPalette.WarningOrange,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.66f), new Vector2(0.65f, 0.94f));

                ModernUIKit.CreateCountdownBadge(
                    sCard.transform, "SeasonTime", s.remainingSeconds,
                    new Vector2(0.67f, 0.68f), new Vector2(0.97f, 0.92f));

                UIStyleHelper.CreateLabel(
                    sCard.transform, "Sub", $"{s.descriptionTR}\nÖdül: ₺{s.rewardCash:N0} + {s.rewardGems} Elmas",
                    15, 19, ModernPalette.TextInk,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(0.65f, 0.62f));

                bool ready = !s.isRewardClaimed && s.completedDeliveries >= s.targetDeliveries;
                Button sBtn = ModernUIKit.CreateModernButton(
                    sCard.transform, "BtnSeasonClaim",
                    s.isRewardClaimed ? "TAMAMLANDI" : (ready ? "TAMAMLA" : "SÜRÜYOR"),
                    s.isRewardClaimed ? ModernButtonVariant.Repair : (ready ? ModernButtonVariant.Primary : ModernButtonVariant.Disabled),
                    new Vector2(0.67f, 0.12f), new Vector2(0.97f, 0.56f),
                    out _, (s.isRewardClaimed || ready) ? "check" : null, ready, 15, 19);
                sBtn.onClick.AddListener(() =>
                {
                    if (RetentionAndEventsManager.Instance != null && RetentionAndEventsManager.Instance.TryClaimSeasonalReward(out ClaimedRewardInfo reward))
                    {
                        UIManager.Instance?.ShowRewardCelebration(reward);
                        SaveManager.Instance?.SaveGame();
                        RefreshActiveTab();
                    }
                });
                y -= 204f;
            }

            y = AddSectionTitle("GÜNLÜK & HAFTALIK GÖREVLER", y);
            int claimableGoals = ret.GetClaimableGoalsCount();
            GameObject questsBanner = AddCard(y, 146f, claimableGoals > 0 ? ModernPalette.CardWarm : ModernPalette.CardMint);
            UIStyleHelper.CreateLabel(
                questsBanner.transform, "Title",
                claimableGoals > 0 ? $"Görevler Merkezi ({claimableGoals} Hazır)" : "Günlük & Haftalık Görevler",
                19, 24, ModernPalette.TextInk,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.54f), new Vector2(0.63f, 0.92f));
            UIStyleHelper.CreateLabel(
                questsBanner.transform, "Sub",
                "Tüm görev ilerlemelerini ve ödülleri özel görev ekranından yönet.",
                15, 19, ModernPalette.TextMuted,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.08f), new Vector2(0.63f, 0.52f));

            Button openQuestsBtn = ModernUIKit.CreateModernButton(
                questsBanner.transform, "BtnOpenQuests",
                claimableGoals > 0 ? $"GÖREVLERE GİT ({claimableGoals})" : "GÖREVLERİ AÇ",
                claimableGoals > 0 ? ModernButtonVariant.Upgrade : ModernButtonVariant.Primary,
                new Vector2(0.65f, 0.18f), new Vector2(0.97f, 0.82f),
                out _, "quests", true, 14, 18);
            openQuestsBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                CloseHub();
                QuestsModalUI.Instance?.OpenQuests(0);
            });
            y -= 160f;

            y = AddSectionTitle("BAŞARIMLAR", y);
            for (int i = 0; i < ret.Achievements.Count; i++)
            {
                var a = ret.Achievements[i];
                string aId = a.achievementId;
                bool ready = a.isUnlocked && !a.isClaimed;

                GameObject card = AddCard(y, 174f, a.isUnlocked ? ModernPalette.CardMint : ModernPalette.CardWhite);
                UIStyleHelper.CreateLabel(
                    card.transform, "Title", $"{a.titleTR} ({Math.Min(a.currentValue, a.targetValue):N0}/{a.targetValue:N0})",
                    19, 24, ModernPalette.TextInk,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.64f), new Vector2(0.66f, 0.94f));
                UIStyleHelper.CreateLabel(
                    card.transform, "Sub", $"{a.descriptionTR} • +₺{a.cashReward:N0} & +{a.gemReward} Elmas",
                    15, 19, ModernPalette.TextMuted,
                    TextAnchor.MiddleLeft, new Vector2(0.03f, 0.32f), new Vector2(0.66f, 0.62f));

                float prog = a.targetValue > 0 ? Mathf.Clamp01((float)(a.currentValue / a.targetValue)) : 1f;
                ModernUIKit.CreateModernProgressBar(
                    card.transform, "AchBar", prog, a.isUnlocked ? ModernPalette.RepairGreen : ModernPalette.UpgradeBlue,
                    new Vector2(0.03f, 0.10f), new Vector2(0.66f, 0.24f));

                Button btn = ModernUIKit.CreateModernButton(
                    card.transform, "BtnAch",
                    a.isClaimed ? "TAMAMLANDI" : (ready ? "TAMAMLA" : "KİLİTLİ"),
                    a.isClaimed ? ModernButtonVariant.Repair : (ready ? ModernButtonVariant.Primary : ModernButtonVariant.Disabled),
                    new Vector2(0.68f, 0.16f), new Vector2(0.97f, 0.84f),
                    out _, (a.isClaimed || ready) ? "check" : "lock", ready, 15, 19);
                btn.onClick.AddListener(() =>
                {
                    if (RetentionAndEventsManager.Instance != null && RetentionAndEventsManager.Instance.TryClaimAchievement(aId, out ClaimedRewardInfo reward))
                    {
                        UIManager.Instance?.ShowRewardCelebration(reward);
                        SaveManager.Instance?.SaveGame();
                        RefreshActiveTab();
                    }
                });
                y -= 188f;
            }

            return y;
        }

        // ================== CEVRIMDISI KAZANC RAPORU ==================
        public void ShowOfflineReportModal(OfflineReportData report)
        {
            if (report == null || _canvasRoot == null) return;
            EnsureOfflineModalBuilt();
            if (_offlineModalRoot == null) return;

            TimeSpan span = TimeSpan.FromSeconds(report.elapsedSeconds);
            string durationTxt = span.TotalHours >= 1.0
                ? $"{(int)span.TotalHours} saat {span.Minutes} dakika"
                : $"{Mathf.Max(1, span.Minutes)} dakika {span.Seconds} saniye";

            _offlineHeaderSub.text = $"Çevrimdışı Geçen Süre: {durationTxt}";
            string sign = report.netProfit >= 0 ? "+" : "-";
            _offlineNetHeroText.text = $"NET KÂR: {sign}₺{Math.Abs(report.netProfit):N0}";
            _offlineNetHeroText.color = report.netProfit >= 0 ? ModernPalette.RepairGreen : ModernPalette.DangerRed;

            if (_offlineSummaryNote != null)
                _offlineSummaryNote.text = $"Filo operasyonları sürdü • Ort. Memnuniyet: %{report.averageSatisfaction:0}";

            _offlineValDeliveries.text = report.cancelledOrders > 0
                ? $"{report.completedDeliveries:N0} paket ({report.cancelledOrders} iptal)"
                : $"{report.completedDeliveries:N0} paket";
            _offlineValGross.text = $"+₺{report.grossRevenue:N0}";
            _offlineValFuel.text = $"-₺{report.fuelExpense:N0}";
            _offlineValStaffMaint.text = $"-₺{(report.salaryExpense + report.maintenanceExpense):N0}";
            _offlineValInsurance.text = $"-₺{report.insuranceExpense:N0}";

            _offlineModalRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_offlineModalRoot, 0.16f);
        }

        private void EnsureOfflineModalBuilt()
        {
            if (_offlineModalRoot != null || _canvasRoot == null) return;

            Image root = UIStyleHelper.CreatePanel(
                _canvasRoot, "Offline_Detailed_Report_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = root.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 85;
            c.pixelPerfect = true;
            root.gameObject.AddComponent<GraphicRaycaster>();

            Image scrim = UIStyleHelper.CreatePanel(
                root.transform, "OfflineScrim", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button sBtn = scrim.gameObject.AddComponent<Button>();
            sBtn.transition = Selectable.Transition.None;
            sBtn.onClick.AddListener(DismissOfflineReport);

            Sprite offSheetSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : _cardSprite;
            Image card = UIStyleHelper.CreatePanel(
                root.transform, "OfflineCard", ModernPalette.SurfaceBg, offSheetSpr,
                new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.84f), true);
            UIKenneySkin.AddModalBorderOverlay(card.transform, ModernPalette.BorderSubtle);

            Image hdr = UIStyleHelper.CreatePanel(
                card.transform, "Hdr", ModernPalette.HeaderNavy, UIKenneySkin.ButtonFlat,
                new Vector2(0.03f, 0.835f), new Vector2(0.97f, 0.975f), false);

            UIKenneyIcons.PlaceIcon(
                hdr.transform, "trophy", ModernPalette.AmberGold,
                new Vector2(0.03f, 0.22f), new Vector2(0.12f, 0.78f), "OfflineHdrIcon");

            UIStyleHelper.CreateLabel(
                hdr.transform, "Title", "ÇEVRİMDIŞI KAZANÇ RAPORU",
                21, 27, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.12f, 0.46f), new Vector2(0.88f, 0.92f));

            _offlineHeaderSub = UIStyleHelper.CreateLabel(
                hdr.transform, "Sub", "Çevrimdışı Geçen Süre: 0 dk",
                15, 19, new Color(0.80f, 0.88f, 0.96f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.46f));

            Image heroBox = UIStyleHelper.CreatePanel(
                card.transform, "NetHeroBox", ModernPalette.CardWhite, UIKenneySkin.CardOutline,
                new Vector2(0.04f, 0.64f), new Vector2(0.96f, 0.81f), false);
            ModernUIKit.AddSoftShadow(heroBox.gameObject, -2f);

            _offlineNetHeroText = UIStyleHelper.CreateLabel(
                heroBox.transform, "NetHero", "NET KÂR: +₺0",
                24, 32, ModernPalette.RepairGreen,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.92f));

            _offlineSummaryNote = UIStyleHelper.CreateLabel(
                heroBox.transform, "Note", "Filo operasyonları otomatik sürdü",
                14, 18, ModernPalette.TextMuted,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.42f));

            _offlineValDeliveries = CreateOfflineMetricRow(card.transform, "Row_Del", "Tamamlanan Teslimat", ModernPalette.TextInk, 0.540f, 0.620f);
            _offlineValGross = CreateOfflineMetricRow(card.transform, "Row_Gross", "Brüt Gelir", ModernPalette.RepairGreen, 0.450f, 0.530f);
            _offlineValFuel = CreateOfflineMetricRow(card.transform, "Row_Fuel", "Yakıt Gideri", ModernPalette.DangerRed, 0.360f, 0.440f);
            _offlineValStaffMaint = CreateOfflineMetricRow(card.transform, "Row_Op", "Maaş & Araç Bakımı", ModernPalette.DangerRed, 0.270f, 0.350f);
            _offlineValInsurance = CreateOfflineMetricRow(card.transform, "Row_Ins", "Sigorta Primi", ModernPalette.TextMuted, 0.180f, 0.260f);

            Button closeBtn = ModernUIKit.CreateModernButton(
                card.transform, "BtnCollectOffline", "TOPLA VE DEVAM ET",
                ModernButtonVariant.Primary,
                new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.15f),
                out _, "check", true, 18, 23);
            closeBtn.onClick.AddListener(DismissOfflineReport);

            _offlineModalRoot = root.gameObject;
            _offlineModalRoot.SetActive(false);
        }

        private Text CreateOfflineMetricRow(Transform parent, string rowName, string leftLabel, Color rightColor, float yMin, float yMax)
        {
            Image rowBg = UIStyleHelper.CreatePanel(
                parent, rowName, ModernPalette.CardWhite, UIKenneySkin.CardOutline,
                new Vector2(0.04f, yMin), new Vector2(0.96f, yMax), false);

            UIStyleHelper.CreateLabel(
                rowBg.transform, "Lbl", leftLabel,
                17, 21, ModernPalette.TextInk,
                TextAnchor.MiddleLeft, new Vector2(0.05f, 0.06f), new Vector2(0.55f, 0.94f));

            return UIStyleHelper.CreateLabel(
                rowBg.transform, "Val", "0",
                17, 21, rightColor,
                TextAnchor.MiddleRight, new Vector2(0.56f, 0.06f), new Vector2(0.95f, 0.94f));
        }

        private void DismissOfflineReport()
        {
            AudioManager.Instance?.PlayCoin();
            OfflineManager.Instance?.AcknowledgeOfflinePopup();
            if (_offlineModalRoot != null) UISmoothAnimator.Close(_offlineModalRoot, 0.13f);
        }
    }
}
