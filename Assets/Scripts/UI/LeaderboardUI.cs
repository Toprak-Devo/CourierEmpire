using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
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
                card.transform, "ŞEHİR SIRALAMASI", "Haftalık Kargo Şirketleri Yarışı", "trophy", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); CloseLeaderboard(); },
                new Vector2(0.02f, 0.89f), new Vector2(0.98f, 0.985f));

            // Ust oyuncu ozet karti (Koyu lacivert + yuksek kontrast beyaz/altin/cyan)
            Image sumCard = UIStyleHelper.CreatePanel(
                card.transform, "PlayerSummary", ModernPalette.HeaderNavy, UIKenneySkin.ButtonFlat,
                new Vector2(0.03f, 0.74f), new Vector2(0.97f, 0.875f), false);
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
                new Vector2(0.06f, 0.65f), new Vector2(0.94f, 0.725f),
                out _txtClaimTrophy, "trophy", true, 14, 18);
            _btnClaimTrophy.onClick.AddListener(HandleClaimTrophy);
            _btnClaimTrophy.gameObject.SetActive(false);

            _scrollContent = UIStyleHelper.CreateScrollView(
                card.transform, "LeaderboardScroll",
                new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.635f),
                new Color(0f, 0f, 0f, 0f));

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private void RefreshView()
        {
            var mgr = LeaderboardManager.EnsureInstance();
            var standings = mgr.BuildStandings();

            int pIdx = standings.FindIndex(e => e.IsPlayer);
            int pRank = pIdx >= 0 ? standings[pIdx].Rank : standings.Count;
            if (_txtSummaryRank != null) _txtSummaryRank.text = $"#{pRank}";
            if (_txtSummaryGap != null)
            {
                if (pRank <= 1)
                    _txtSummaryGap.text = "Şehir Liderisin!";
                else
                {
                    double diff = Math.Max(0, standings[pIdx - 1].WeeklyScore - standings[pIdx].WeeklyScore);
                    _txtSummaryGap.text = $"{pRank - 1}. sıraya +₺{diff:N0} kaldı";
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
            for (int i = 0; i < standings.Count; i++)
            {
                var e = standings[i];
                Color rowBg = e.IsPlayer
                    ? new Color(0.000f, 0.353f, 0.612f, 1f)       // #005A9C Oyuncu Vurgusu
                    : (e.Rank == 1 ? new Color(0.580f, 0.400f, 0.080f, 1f)   // Koyu Altin
                        : (e.Rank == 2 ? new Color(0.240f, 0.360f, 0.480f, 1f) // Slate Gumus
                            : (e.Rank == 3 ? new Color(0.490f, 0.285f, 0.165f, 1f) // Koyu Bronz
                                : ModernPalette.CardWhite)));

                Color whiteTxt = new Color(1f, 1f, 0.941f, 1f);
                Color scoreCol = e.Rank == 1 ? new Color(1f, 0.87f, 0.45f, 1f) : new Color(0.627f, 0.878f, 0.937f, 1f);

                GameObject row = ModernUIKit.CreateModernCard(_scrollContent, $"RankRow_{e.Rank}", y, rowH, rowBg);
                UIStyleHelper.CreateLabel(
                    row.transform, "Pos", $"#{e.Rank}", 18, 22, whiteTxt, TextAnchor.MiddleCenter,
                    new Vector2(0.02f, 0.10f), new Vector2(0.15f, 0.90f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(
                    row.transform, "Name", e.CompanyName, 16, 20, whiteTxt, TextAnchor.MiddleLeft,
                    new Vector2(0.16f, 0.10f), new Vector2(0.68f, 0.90f), e.IsPlayer ? UIFontWeight.Bold : UIFontWeight.SemiBold);
                UIStyleHelper.CreateLabel(
                    row.transform, "Score", $"₺{e.WeeklyScore:N0}", 15, 19, scoreCol, TextAnchor.MiddleRight,
                    new Vector2(0.69f, 0.10f), new Vector2(0.96f, 0.90f), UIFontWeight.Bold);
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
