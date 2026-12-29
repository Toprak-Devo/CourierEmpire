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

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "City_Leaderboard_Modal", new Color(0.05f, 0.08f, 0.14f, 0.70f), null,
                Vector2.zero, Vector2.one, true);
            Button bgBtn = scrim.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); CloseLeaderboard(); });

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 80;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Sprite cardSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "LeaderboardCard", ModernPalette.SurfaceBg, cardSpr,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), true);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            ModernUIKit.CreateModernHeader(
                card.transform, "ŞEHİR SIRALAMASI", "Seviye, İtibar ve Kazanç Yarışı", "trophy", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); CloseLeaderboard(); },
                new Vector2(0.02f, 0.89f), new Vector2(0.98f, 0.985f));

            // 3 Sekme: Seviye / Itibar / En Cok Kazanan
            string[] tabTitles = { "SEVİYE", "İTİBAR", "KAZANÇ" };
            for (int t = 0; t < 3; t++)
            {
                int captured = t;
                float x0 = 0.03f + t * 0.318f;
                float x1 = x0 + 0.304f;
                _tabButtons[t] = ModernUIKit.CreateModernButton(
                    card.transform, $"LbTab_{t}", tabTitles[t],
                    t == _activeTab ? ModernButtonVariant.Upgrade : ModernButtonVariant.Secondary,
                    new Vector2(x0, 0.818f), new Vector2(x1, 0.878f),
                    out _, null, true, 12, 16);
                _tabBgs[t] = _tabButtons[t].GetComponent<Image>();
                _tabButtons[t].onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _activeTab = captured;
                    RefreshView();
                });
            }

            // Ust oyuncu ozet karti (Koyu lacivert + yuksek kontrast beyaz/altin/cyan)
            Image sumCard = UIStyleHelper.CreatePanel(
                card.transform, "PlayerSummary", ModernPalette.HeaderNavy, UIKenneySkin.ButtonFlat,
                new Vector2(0.03f, 0.69f), new Vector2(0.97f, 0.805f), false);
            sumCard.pixelsPerUnitMultiplier = 2.0f;
            ModernUIKit.AddSoftShadow(sumCard.gameObject, -2.5f);

            _txtSummaryRank = UIStyleHelper.CreateLabel(
                sumCard.transform, "Rank", "#1", 26, 36, ModernPalette.AmberGold, TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.10f), new Vector2(0.22f, 0.90f), UIFontWeight.Bold);
            _txtSummaryGap = UIStyleHelper.CreateLabel(
                sumCard.transform, "Gap", "", 15, 20, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.24f, 0.45f), new Vector2(0.97f, 0.90f), UIFontWeight.Bold);
            _txtSummaryReset = UIStyleHelper.CreateLabel(
                sumCard.transform, "Reset", "", 13, 17, new Color(0.627f, 0.878f, 0.937f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.24f, 0.10f), new Vector2(0.97f, 0.48f), UIFontWeight.SemiBold);

            _btnClaimTrophy = ModernUIKit.CreateModernButton(
                card.transform, "BtnClaimTrophy", "GEÇEN HAFTA ÖDÜLÜNÜ AL",
                ModernButtonVariant.Repair,
                new Vector2(0.06f, 0.605f), new Vector2(0.94f, 0.678f),
                out _txtClaimTrophy, "trophy", true, 14, 18);
            _btnClaimTrophy.onClick.AddListener(HandleClaimTrophy);
            _btnClaimTrophy.gameObject.SetActive(false);

            _scrollContent = UIStyleHelper.CreateScrollView(
                card.transform, "LeaderboardScroll",
                new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.595f),
                new Color(0f, 0f, 0f, 0f));

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private void RefreshView()
        {
            var mgr = LeaderboardManager.EnsureInstance();
            var raw = mgr.BuildStandings();

            for (int t = 0; t < 3; t++)
            {
                if (_tabBgs[t] != null)
                    _tabBgs[t].color = (t == _activeTab) ? ModernPalette.UpgradeBlue : ModernPalette.SecondaryGray;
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

            float y = -6f;
            const float rowH = 74f;
            const float gap = 8f;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                int rank = i + 1;
                Color rowBg = e.isPlayer
                    ? new Color(0.000f, 0.353f, 0.612f, 1f)       // #005A9C Oyuncu Vurgusu
                    : (rank == 1 ? new Color(0.580f, 0.400f, 0.080f, 1f)
                        : (rank == 2 ? new Color(0.240f, 0.360f, 0.480f, 1f)
                            : (rank == 3 ? new Color(0.490f, 0.285f, 0.165f, 1f)
                                : ModernPalette.CardWhite)));

                Color whiteTxt = new Color(1f, 1f, 0.941f, 1f);
                Color scoreCol = rank == 1 ? new Color(1f, 0.87f, 0.45f, 1f) : new Color(0.627f, 0.878f, 0.937f, 1f);

                GameObject row = ModernUIKit.CreateModernCard(_scrollContent, $"RankRow_{rank}", y, rowH, rowBg);
                UIStyleHelper.CreateLabel(
                    row.transform, "Pos", $"#{rank}", 18, 22, whiteTxt, TextAnchor.MiddleCenter,
                    new Vector2(0.02f, 0.10f), new Vector2(0.15f, 0.90f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(
                    row.transform, "Name", e.name, 16, 20, whiteTxt, TextAnchor.MiddleLeft,
                    new Vector2(0.16f, 0.10f), new Vector2(0.66f, 0.90f), e.isPlayer ? UIFontWeight.Bold : UIFontWeight.SemiBold);
                UIStyleHelper.CreateLabel(
                    row.transform, "Score", e.metricLabel, 15, 19, scoreCol, TextAnchor.MiddleRight,
                    new Vector2(0.67f, 0.10f), new Vector2(0.96f, 0.90f), UIFontWeight.Regular);
                _rows.Add(row);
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
