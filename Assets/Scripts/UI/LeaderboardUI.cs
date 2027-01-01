using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Progression;
using CourierEmpire.Simulation;
using CourierEmpire.Simulation.League;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Pastel temali, yuvarlatilmis satirli Sehir Siralamasi (Leaderboard) paneli.
    /// Event tabanli guncellenir; her frame UI yenilemez.
    /// </summary>
    public class LeaderboardUI : MonoBehaviour
    {
        public static LeaderboardUI Instance { get; private set; }

        private GameObject _root;
        private Text _txtSummaryRank;
        private Text _txtSummaryGap;
        private Text _txtSummaryReset;
        private RectTransform _scrollContent;
        private Button _btnClaimTrophy;
        private Text _txtClaimTrophy;
        private readonly List<GameObject> _rows = new List<GameObject>(12);
        private readonly Button[] _tabButtons = new Button[3];
        private readonly Image[] _tabBgs = new Image[3];
        private int _activeTab; // 0=Seviye, 1=Itibar, 2=En Cok Kazanan
        private bool _built;
        private bool _subscribed;

        public static LeaderboardUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;

            LeaderboardUI ui = parent.GetComponent<LeaderboardUI>();
            if (ui == null) ui = parent.gameObject.AddComponent<LeaderboardUI>();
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
            if (_subscribed && LeaderboardManager.Instance != null)
                LeaderboardManager.Instance.OnLeaderboardChanged -= RefreshIfOpen;
            _subscribed = false;
            if (Instance == this) Instance = null;
        }

        public void OpenLeaderboard()
        {
            var mgr = LeaderboardManager.EnsureInstance();
            mgr.EvaluateWeekRollover();
            if (!_subscribed)
            {
                mgr.OnLeaderboardChanged += RefreshIfOpen;
                _subscribed = true;
            }
            if (!_built) BuildUI();
            RefreshView();
            _root.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_root, 0.16f);
        }

        public void CloseLeaderboard()
        {
            if (_root != null && _root.activeSelf)
                UISmoothAnimator.Close(_root, 0.12f);
        }

        private void RefreshIfOpen()
        {
            if (_root != null && _root.activeInHierarchy) RefreshView();
        }

        private void BuildUI()
        {
            _built = true;
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;

            UIThemeConfig theme = UITheme.Current;
            Sprite pillSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : UIKenneySkin.ButtonFlat;
            Sprite roundSpr = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : UIKenneySkin.ButtonFlat;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "City_Leaderboard_Modal", theme.backdropColor, null,
                Vector2.zero, Vector2.one, true);

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 80;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "LeaderboardCard", theme.backdropColor, null,
                Vector2.zero, Vector2.one, true);
            card.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.BackdropBg, theme, false);

            // Ortak UIPanelHeader standardi (#14283B + #4A7491 alt cizgi + 22px alt baslik + yumusak X)
            ModernModalTheme.ApplyUniformShell(
                card.transform, "ŞEHİR SIRALAMASI", "Seviye, İtibar ve Kazanç Yarışı", "trophy", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); CloseLeaderboard(); });

            // 3 Pill Sekme: Seviye / Itibar / Kazanc
            string[] tabTitles = { "SEVİYE", "İTİBAR", "KAZANÇ" };
            for (int t = 0; t < 3; t++)
            {
                int captured = t;
                float x0 = 0.03f + t * 0.318f;
                float x1 = x0 + 0.304f;
                _tabButtons[t] = ModernUIKit.CreateModernButton(
                    card.transform, $"LbTab_{t}", tabTitles[t],
                    t == _activeTab ? ModernButtonVariant.Upgrade : ModernButtonVariant.Secondary,
                    new Vector2(x0, 0.818f), new Vector2(x1, 0.876f),
                    out Text tabLbl, null, true, 13, 18);
                _tabBgs[t] = _tabButtons[t].GetComponent<Image>();
                if (_tabBgs[t] != null)
                {
                    _tabBgs[t].sprite = pillSpr;
                    _tabBgs[t].type = Image.Type.Sliced;
                    _tabBgs[t].pixelsPerUnitMultiplier = 1f;
                }
                Outline tOut = _tabButtons[t].GetComponent<Outline>();
                if (tOut == null) tOut = _tabButtons[t].gameObject.AddComponent<Outline>();
                tOut.effectColor = theme.glassBorder;
                tOut.effectDistance = new Vector2(1f, -1f);
                if (tabLbl != null) tabLbl.fontStyle = FontStyle.Bold;
                _tabButtons[t].onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _activeTab = captured;
                    RefreshView();
                });
            }

            // Oyuncu ozet karti (#1A2F42 + #4A7491 border + golge)
            Image sumCard = UIStyleHelper.CreatePanel(
                card.transform, "PlayerSummary", theme.glassCardBg, roundSpr,
                new Vector2(0.03f, 0.692f), new Vector2(0.97f, 0.804f), false);
            sumCard.type = Image.Type.Sliced;
            sumCard.pixelsPerUnitMultiplier = 1f;
            Outline sumOut = sumCard.gameObject.AddComponent<Outline>();
            sumOut.effectColor = theme.glassBorder;
            sumOut.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(sumCard.gameObject, -3f);

            // Solda altin sarisi sira rozeti
            Image rankBadge = UIStyleHelper.CreatePanel(
                sumCard.transform, "RankBadge", theme.goldBadge, roundSpr,
                new Vector2(0.025f, 0.14f), new Vector2(0.195f, 0.86f), false);
            rankBadge.type = Image.Type.Sliced;
            _txtSummaryRank = UIStyleHelper.CreateLabel(
                rankBadge.transform, "Rank", "#1", 24, 34, new Color(0.10f, 0.08f, 0.02f, 1f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, UIFontWeight.Bold);

            _txtSummaryGap = UIStyleHelper.CreateLabel(
                sumCard.transform, "Gap", "", 15, 21, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.22f, 0.48f), new Vector2(0.97f, 0.90f), UIFontWeight.Bold);

            Image resetPill = UIStyleHelper.CreatePanel(
                sumCard.transform, "ResetPill", theme.pillBg, pillSpr,
                new Vector2(0.22f, 0.12f), new Vector2(0.70f, 0.44f), false);
            resetPill.type = Image.Type.Sliced;
            UIKenneyIcons.PlaceIcon(resetPill.transform, "star", new Color(0.310f, 0.765f, 0.969f, 1f),
                new Vector2(0.05f, 0.22f), new Vector2(0.16f, 0.78f), "ClockIco");
            _txtSummaryReset = UIStyleHelper.CreateLabel(
                resetPill.transform, "Reset", "", 12, 16, new Color(0.749f, 0.831f, 0.902f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.18f, 0.06f), new Vector2(0.96f, 0.94f), UIFontWeight.SemiBold);

            _btnClaimTrophy = ModernUIKit.CreateModernButton(
                card.transform, "BtnClaimTrophy", "GEÇEN HAFTA ÖDÜLÜNÜ AL",
                ModernButtonVariant.Repair,
                new Vector2(0.05f, 0.610f), new Vector2(0.95f, 0.678f),
                out _txtClaimTrophy, "trophy", true, 14, 18);
            _btnClaimTrophy.onClick.AddListener(HandleClaimTrophy);
            _btnClaimTrophy.gameObject.SetActive(false);

            _scrollContent = UIStyleHelper.CreateScrollView(
                card.transform, "LeaderboardScroll",
                new Vector2(0.03f, 0.025f), new Vector2(0.97f, 0.600f),
                new Color(0f, 0f, 0f, 0f));

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private void RefreshView()
        {
            var mgr = LeaderboardManager.EnsureInstance();
            var raw = mgr.BuildStandings();

            UIThemeConfig theme = UITheme.Current;
            for (int t = 0; t < 3; t++)
            {
                bool isAct = (t == _activeTab);
                if (_tabBgs[t] != null)
                    _tabBgs[t].color = isAct ? theme.secondaryBlue : theme.pillBg;
                Text tLbl = _tabButtons[t] != null ? _tabButtons[t].GetComponentInChildren<Text>(true) : null;
                if (tLbl != null)
                    tLbl.color = isAct ? Color.white : theme.glassSubtitleText;
            }

            int pLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            int pRep = CompanySimulationManager.Instance != null
                ? Mathf.Max(0, Mathf.RoundToInt(CompanySimulationManager.Instance.GetCompanyOverallReputation() * 10f))
                : 600;

            var entries = new List<(string name, bool isPlayer, double metric, string metricLabel)>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                var r = raw[i];
                double metric;
                string label;
                if (_activeTab == 0)
                {
                    int lvl = r.IsPlayer ? pLvl : Mathf.Max(1, pLvl + ((i % 5) - 2) + (r.Rank <= 3 ? 2 : 0));
                    metric = lvl;
                    label = $"Sv.{lvl}";
                }
                else if (_activeTab == 1)
                {
                    int rep = r.IsPlayer ? pRep : Mathf.Max(100, pRep + ((i % 7) - 3) * 85 + (r.Rank <= 3 ? 140 : 0));
                    metric = rep;
                    label = $"{rep:N0} Puan";
                }
                else
                {
                    metric = r.WeeklyScore;
                    label = $"₺{r.WeeklyScore:N0}";
                }
                entries.Add((r.CompanyName, r.IsPlayer, metric, label));
            }
            entries.Sort((a, b) => b.metric.CompareTo(a.metric));

            int pIdx = entries.FindIndex(e => e.isPlayer);
            int pRank = pIdx >= 0 ? pIdx + 1 : entries.Count;
            if (_txtSummaryRank != null) _txtSummaryRank.text = $"#{pRank}";
            if (_txtSummaryGap != null)
            {
                if (pRank <= 1)
                    _txtSummaryGap.text = _activeTab == 0 ? "Seviye Liderisin!" : (_activeTab == 1 ? "İtibar Liderisin!" : "Kazanç Liderisin!");
                else
                {
                    double diff = Math.Max(0, entries[pIdx - 1].metric - entries[pIdx].metric);
                    if (_activeTab == 0) _txtSummaryGap.text = $"{pRank - 1}. sıraya +{diff:0} seviye kaldı";
                    else if (_activeTab == 1) _txtSummaryGap.text = $"{pRank - 1}. sıraya +{diff:N0} itibar kaldı";
                    else _txtSummaryGap.text = $"{pRank - 1}. sıraya +₺{diff:N0} kaldı";
                }
            }
            if (_txtSummaryReset != null)
                _txtSummaryReset.text = $"Yenilenmeye: {mgr.GetDaysUntilReset()} gün";

            if (_btnClaimTrophy != null)
            {
                bool show = mgr.HasPendingWeeklyReward;
                _btnClaimTrophy.gameObject.SetActive(show);
                if (show && _txtClaimTrophy != null)
                    _txtClaimTrophy.text = $"#{mgr.PendingRewardRank} KUPA ÖDÜLÜ: ₺{mgr.PendingRewardCash:N0} + {mgr.PendingRewardXp} XP";
            }

            for (int i = 0; i < _rows.Count; i++)
                if (_rows[i] != null) Destroy(_rows[i]);
            _rows.Clear();

            Sprite pillSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : UIKenneySkin.ButtonFlat;
            Sprite roundSpr = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : UIKenneySkin.ButtonFlat;
            float y = -6f;
            const float rowH = 82f;
            const float gap = 9f;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                int rank = i + 1;
                Color rowBg = e.isPlayer
                    ? new Color(0.047f, 0.353f, 0.639f, 1f)       // parlak mavi oyuncu satiri
                    : (rank == 1 ? new Color(0.455f, 0.310f, 0.060f, 1f)
                        : (rank == 2 ? new Color(0.184f, 0.263f, 0.345f, 1f)
                            : (rank == 3 ? new Color(0.380f, 0.215f, 0.125f, 1f)
                                : theme.glassCardBg))); // #1A2F42 (eski beyaz zemin kaldirildi)

                Color borderCol = e.isPlayer
                    ? new Color(0.376f, 0.757f, 0.898f, 0.90f)
                    : (rank == 1 ? new Color(0.965f, 0.725f, 0.231f, 0.75f)
                        : (rank == 2 ? new Color(0.75f, 0.84f, 0.92f, 0.55f)
                            : (rank == 3 ? new Color(0.88f, 0.58f, 0.35f, 0.55f)
                                : theme.glassBorder)));

                Color scoreCol = rank == 1 ? new Color(1f, 0.87f, 0.45f, 1f) : new Color(0.310f, 0.765f, 0.969f, 1f); // #4FC3F7

                Image rowImg = UIStyleHelper.CreatePanel(
                    _scrollContent, $"RankRow_{rank}", rowBg, roundSpr,
                    new Vector2(0.01f, 1f), new Vector2(0.99f, 1f), false);
                rowImg.type = Image.Type.Sliced;
                rowImg.pixelsPerUnitMultiplier = 1f;
                RectTransform rrt = rowImg.rectTransform;
                rrt.pivot = new Vector2(0.5f, 1f);
                rrt.anchoredPosition = new Vector2(0f, y);
                rrt.sizeDelta = new Vector2(0f, rowH);

                Outline rOut = rowImg.gameObject.AddComponent<Outline>();
                rOut.effectColor = borderCol;
                rOut.effectDistance = new Vector2(e.isPlayer ? 1.8f : 1.1f, e.isPlayer ? -1.8f : -1.1f);
                ModernUIKit.AddSoftShadow(rowImg.gameObject, -2f);

                // #1 tac, #2 gumus madalya, #3 bronz madalya ikonu
                if (rank <= 3)
                {
                    string icoKey = rank == 1 ? "trophy" : (rank == 2 ? "medal" : "medal2");
                    Color icoCol = rank == 1 ? new Color(1f, 0.84f, 0.25f, 1f) : (rank == 2 ? new Color(0.84f, 0.90f, 0.96f, 1f) : new Color(0.92f, 0.60f, 0.34f, 1f));
                    UIKenneyIcons.PlaceIcon(rowImg.transform, icoKey, icoCol,
                        new Vector2(0.03f, 0.22f), new Vector2(0.11f, 0.78f), "MedalIco");
                    UIStyleHelper.CreateLabel(
                        rowImg.transform, "Pos", $"#{rank}", 16, 20, icoCol, TextAnchor.MiddleCenter,
                        new Vector2(0.11f, 0.10f), new Vector2(0.19f, 0.90f), UIFontWeight.Bold);
                }
                else
                {
                    UIStyleHelper.CreateLabel(
                        rowImg.transform, "Pos", $"#{rank}", 17, 22, e.isPlayer ? Color.white : theme.glassSubtitleText, TextAnchor.MiddleCenter,
                        new Vector2(0.02f, 0.10f), new Vector2(0.17f, 0.90f), UIFontWeight.Bold);
                }

                float nameXMax = e.isPlayer ? 0.56f : 0.68f;
                UIStyleHelper.CreateLabel(
                    rowImg.transform, "Name", e.name, 16, 21, Color.white, TextAnchor.MiddleLeft,
                    new Vector2(0.19f, 0.10f), new Vector2(nameXMax, 0.90f), e.isPlayer ? UIFontWeight.Bold : UIFontWeight.SemiBold);

                if (e.isPlayer)
                {
                    Image youPill = UIStyleHelper.CreatePanel(
                        rowImg.transform, "YouBadge", new Color(0.086f, 0.780f, 0.478f, 1f), pillSpr,
                        new Vector2(0.57f, 0.27f), new Vector2(0.675f, 0.73f), false);
                    youPill.type = Image.Type.Sliced;
                    UIStyleHelper.CreateLabel(youPill.transform, "Lbl", "SİZ", 11, 14, Color.white,
                        TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, UIFontWeight.Bold);
                }

                UIStyleHelper.CreateLabel(
                    rowImg.transform, "Score", e.metricLabel, 16, 21, scoreCol, TextAnchor.MiddleRight,
                    new Vector2(0.68f, 0.10f), new Vector2(0.96f, 0.90f), UIFontWeight.Bold);

                _rows.Add(rowImg.gameObject);
                y -= (rowH + gap);
            }
            _scrollContent.sizeDelta = new Vector2(0f, Mathf.Abs(y) + 12f);
        }

        private void HandleClaimTrophy()
        {
            if (LeaderboardManager.EnsureInstance().TryClaimLastWeekReward(out double cash, out int xp, out int rank))
            {
                UIManager.Instance?.ShowInfoToast($"Haftalık #{rank} Kupa Ödülü: +₺{cash:N0} • +{xp} XP");
                UIManager.Instance?.RefreshAllUI();
                RefreshView();
            }
        }
    }
}
