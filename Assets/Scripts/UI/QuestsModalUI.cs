using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.Simulation;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Gunluk ve Haftalik Gorevler icin ayri, tam ozellikli Toy City Gorevler ekrani.
    /// </summary>
    public class QuestsModalUI : MonoBehaviour
    {
        public static QuestsModalUI Instance { get; private set; }

        private Transform _canvasRoot;
        private Sprite _cardSprite;
        private Sprite _closeSprite;
        private bool _built;

        private GameObject _modalRoot;
        private RectTransform _scrollContent;
        private readonly Button[] _tabButtons = new Button[2];
        private readonly Image[] _tabBgs = new Image[2];
        private readonly Text[] _tabLabels = new Text[2];
        private Text _txtTimerBanner;
        private Text _txtSummaryBanner;
        private int _activeTab; // 0 = Gunluk, 1 = Haftalik
        private float _refreshTimer;

        private readonly List<GameObject> _dynamicObjects = new List<GameObject>(32);
        private readonly List<TimedGoalRecord> _sortedTabGoals = new List<TimedGoalRecord>(12);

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
            if (RetentionAndEventsManager.Instance != null)
                RetentionAndEventsManager.Instance.OnRetentionStateChanged += RefreshIfOpen;
        }

        private void UnsubscribeEvents()
        {
            if (RetentionAndEventsManager.Instance != null)
                RetentionAndEventsManager.Instance.OnRetentionStateChanged -= RefreshIfOpen;
        }

        public bool IsOpen => _modalRoot != null && _modalRoot.activeSelf;

        public void OpenQuests(int tabIndex = 0)
        {
            if (!_built) BuildModal();
            if (_modalRoot == null) return;

            _activeTab = Mathf.Clamp(tabIndex, 0, 1);
            SubscribeEvents();
            RefreshContent();
            _modalRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_modalRoot, 0.16f);
        }

        public void CloseQuests()
        {
            if (_modalRoot != null && _modalRoot.activeSelf)
                UISmoothAnimator.Close(_modalRoot, 0.12f);
        }

        private void RefreshIfOpen()
        {
            if (_modalRoot != null && _modalRoot.activeInHierarchy)
                RefreshContent();
        }

        private void Update()
        {
            if (_modalRoot != null && _modalRoot.activeInHierarchy)
            {
                _refreshTimer += Time.unscaledDeltaTime;
                if (_refreshTimer >= 1.0f)
                {
                    _refreshTimer = 0f;
                    UpdateTimerLabel();
                }
            }
        }

        private static Sprite GetRectSprite()
        {
            Sprite s = UIKenneySkin.ButtonFlat;
            return s != null ? s : UIKenneySkin.CardSurface;
        }

        private void BuildModal()
        {
            if (_built || _canvasRoot == null) return;
            _built = true;

            Sprite rectSpr = GetRectSprite();

            Image rootOverlay = UIStyleHelper.CreatePanel(
                _canvasRoot, "Quests_Dedicated_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = rootOverlay.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 70;
            c.pixelPerfect = true;
            rootOverlay.gameObject.AddComponent<GraphicRaycaster>();

            Image scrim = UIStyleHelper.CreatePanel(
                rootOverlay.transform, "QuestsScrim", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                CloseQuests();
            });

            Sprite sheetSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : _cardSprite;
            Image card = UIStyleHelper.CreatePanel(
                rootOverlay.transform, "QuestsCard", UIPalette.SurfaceCream, sheetSpr,
                new Vector2(0.03f, 0.055f), new Vector2(0.97f, 0.945f), true);
            UIKenneySkin.AddModalBorderOverlay(card.transform);

            // 1. Baslik Seridi (Arac Satin Al ile ayni koyu lacivert #1C3D68)
            Image hdr = UIStyleHelper.CreatePanel(
                card.transform, "HeaderBand", new Color(0.110f, 0.239f, 0.408f, 1f), rectSpr,
                new Vector2(0.020f, 0.890f), new Vector2(0.980f, 0.982f), false);
            hdr.type = Image.Type.Sliced;

            UIKenneyIcons.PlaceIcon(
                hdr.transform, "quests", Color.white,
                new Vector2(0.025f, 0.18f), new Vector2(0.110f, 0.82f), "HdrIcon");

            Text hdrTitle = UIStyleHelper.CreateLabel(
                hdr.transform, "Title", "GÖREVLER MERKEZİ",
                26, 34, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.125f, 0.08f), new Vector2(0.84f, 0.92f), UIFontWeight.Bold);
            hdrTitle.fontStyle = FontStyle.Bold;

            Button closeBtn = UIStyleHelper.CreateIconButton(
                hdr.transform, "BtnClose", new Color(0.871f, 0.259f, 0.259f, 1f), rectSpr, _closeSprite,
                new Vector2(0.86f, 0.14f), new Vector2(0.97f, 0.86f), 0.24f);
            closeBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                CloseQuests();
            });

            // 2. Iki Ana Sekme (Gunluk & Haftalik)
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                float xMin = i == 0 ? 0.025f : 0.508f;
                float xMax = i == 0 ? 0.492f : 0.975f;
                string initialTitle = i == 0 ? "GÜNLÜK GÖREVLER" : "HAFTALIK GÖREVLER";

                _tabButtons[i] = UIStyleHelper.CreateButton(
                    card.transform, $"QuestTab_{i}", initialTitle,
                    UIPalette.CardWhite, rectSpr,
                    new Vector2(xMin, 0.810f), new Vector2(xMax, 0.878f),
                    out _tabLabels[i], 18, 24);
                _tabBgs[i] = _tabButtons[i].GetComponent<Image>();
                if (_tabBgs[i] != null) _tabBgs[i].type = Image.Type.Sliced;

                _tabButtons[i].onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _activeTab = idx;
                    RefreshContent();
                });
            }

            // 3. Yenilenme Zamani ve Ilerleme Ozeti Seridi (yuksek kontrastli #2B496E koyu bar)
            Image infoStrip = UIStyleHelper.CreatePanel(
                card.transform, "InfoStrip", new Color(0.169f, 0.286f, 0.431f, 1f), rectSpr,
                new Vector2(0.025f, 0.742f), new Vector2(0.975f, 0.798f), false);
            infoStrip.type = Image.Type.Sliced;

            _txtSummaryBanner = UIStyleHelper.CreateLabel(
                infoStrip.transform, "SumTxt", "Tamamlanan: 0/0",
                17, 22, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.08f), new Vector2(0.49f, 0.92f), UIFontWeight.Bold);

            _txtTimerBanner = UIStyleHelper.CreateLabel(
                infoStrip.transform, "TimerTxt", "Yenilenmeye: 00:00",
                17, 22, new Color(0.886f, 0.933f, 0.969f, 1f), TextAnchor.MiddleRight,
                new Vector2(0.49f, 0.08f), new Vector2(0.97f, 0.92f), UIFontWeight.SemiBold);

            // 4. Kaydirilabilir Gorev Listesi
            _scrollContent = UIStyleHelper.CreateScrollView(
                card.transform, "QuestsScroll",
                new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.730f),
                UIPalette.ScrollSoftBg);

            _modalRoot = rootOverlay.gameObject;
            _modalRoot.SetActive(false);
        }

        private void ClearDynamicItems()
        {
            for (int i = 0; i < _dynamicObjects.Count; i++)
            {
                if (_dynamicObjects[i] != null) Destroy(_dynamicObjects[i]);
            }
            _dynamicObjects.Clear();
        }

        private void UpdateTimerLabel()
        {
            var ret = RetentionAndEventsManager.Instance;
            if (_txtTimerBanner == null || ret == null) return;

            if (_activeTab == 0)
            {
                TimeSpan rem = ret.GetTimeUntilDailyReset();
                _txtTimerBanner.text = $"Yenilenme: {(int)rem.TotalHours:00} sa {rem.Minutes:00} dk";
            }
            else
            {
                TimeSpan rem = ret.GetTimeUntilWeeklyReset();
                _txtTimerBanner.text = $"Yenilenme: {rem.Days} gün {rem.Hours:00} sa";
            }
        }

        private void RefreshContent()
        {
            if (!_built) return;
            var ret = RetentionAndEventsManager.Instance;
            if (ret == null) return;

            GoalPeriod targetPeriod = _activeTab == 0 ? GoalPeriod.Daily : GoalPeriod.Weekly;
            int dailyReady = ret.GetClaimableGoalsCount(GoalPeriod.Daily);
            int weeklyReady = ret.GetClaimableGoalsCount(GoalPeriod.Weekly);

            for (int i = 0; i < 2; i++)
            {
                bool active = i == _activeTab;
                if (_tabBgs[i] != null) _tabBgs[i].color = active ? UIPalette.Primary : UIPalette.CardWhite;
                if (_tabLabels[i] != null)
                {
                    _tabLabels[i].color = active ? Color.white : UIPalette.TextDark;
                    if (i == 0) _tabLabels[i].text = dailyReady > 0 ? $"GÜNLÜK ({dailyReady})" : "GÜNLÜK GÖREVLER";
                    else _tabLabels[i].text = weeklyReady > 0 ? $"HAFTALIK ({weeklyReady})" : "HAFTALIK GÖREVLER";
                }
            }

            UpdateTimerLabel();
            ClearDynamicItems();

            Sprite rectSpr = GetRectSprite();
            Color trackBg = new Color(0.82f, 0.86f, 0.90f, 1f);
            float y = -12f;
            int totalInTab = 0;
            int doneInTab = 0;

            _sortedTabGoals.Clear();
            for (int i = 0; i < ret.Goals.Count; i++)
            {
                var g = ret.Goals[i];
                if (g == null || g.period != (int)targetPeriod) continue;
                _sortedTabGoals.Add(g);
            }

            // Tamamlananlar (once odulu hazir olanlar, sonra tamamlanip alinanlar) en ustte gosterilir
            _sortedTabGoals.Sort(CompareGoalsCompletedFirst);

            // Birden fazla odulu hazir gorev varsa en uste toplu "TUMUNU AL" butonu ekle
            int readyInTab = targetPeriod == GoalPeriod.Daily ? dailyReady : weeklyReady;
            if (readyInTab >= 2 && _scrollContent != null)
            {
                Button btnClaimAll = ModernUIKit.CreateModernButton(
                    _scrollContent, "Btn_ClaimAll_Goals", $"TÜMÜNÜ AL ({readyInTab})",
                    ModernButtonVariant.Repair,
                    new Vector2(0.02f, 1f), new Vector2(0.98f, 1f),
                    out _, "gift", true, 15, 20);
                RectTransform caRt = btnClaimAll.GetComponent<RectTransform>();
                caRt.pivot = new Vector2(0.5f, 1f);
                caRt.anchoredPosition = new Vector2(0f, y);
                caRt.sizeDelta = new Vector2(0f, 64f);
                _dynamicObjects.Add(btnClaimAll.gameObject);
                btnClaimAll.onClick.AddListener(() =>
                {
                    int claimed = 0;
                    for (int k = 0; k < _sortedTabGoals.Count; k++)
                    {
                        var goal = _sortedTabGoals[k];
                        if (goal != null && !goal.isClaimed && goal.currentValue >= goal.targetValue)
                        {
                            if (ret.TryClaimGoal(goal.goalId, out _)) claimed++;
                        }
                    }
                    if (claimed > 0)
                    {
                        AudioManager.Instance?.PlayApplause();
                        SaveManager.Instance?.SaveGame();
                        UIManager.Instance?.RefreshAllUI();
                        UIManager.Instance?.ShowToast($"{claimed} görevin ödülü topluca alındı!", isWarning: false);
                        RefreshContent();
                    }
                });
                y -= 76f;
            }

            for (int i = 0; i < _sortedTabGoals.Count; i++)
            {
                var g = _sortedTabGoals[i];
                totalInTab++;

                bool isCompleted = g.currentValue >= g.targetValue;
                bool isClaimed = g.isClaimed;
                bool canClaim = !isClaimed && isCompleted;
                if (isCompleted || isClaimed) doneInTab++;

                Color cardBg = isClaimed
                    ? new Color(0.914f, 0.973f, 0.941f, 1f) // #E9F8F0 temiz mint
                    : (canClaim ? new Color(0.996f, 0.969f, 0.898f, 1f) : new Color(0.953f, 0.965f, 0.980f, 1f));

                Image cardImg = UIStyleHelper.CreatePanel(
                    _scrollContent, $"QuestCard_{i}", cardBg, rectSpr,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), false);
                Outline qOut = cardImg.gameObject.AddComponent<Outline>();
                qOut.effectColor = canClaim
                    ? new Color(0.902f, 0.608f, 0.118f, 0.75f)
                    : (isClaimed ? new Color(0.149f, 0.729f, 0.424f, 0.55f) : new Color(0.620f, 0.698f, 0.776f, 0.60f));
                qOut.effectDistance = new Vector2(1.25f, -1.25f);

                RectTransform rt = cardImg.rectTransform;
                rt.anchorMin = new Vector2(0.015f, 1f);
                rt.anchorMax = new Vector2(0.985f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(0f, 240f);
                _dynamicObjects.Add(cardImg.gameObject);

                // Ust Satir: Gorev Basligi (kalin koyu lacivert #14273E)
                Text qTitle = UIStyleHelper.CreateLabel(
                    cardImg.transform, "Title", g.titleTR,
                    22, 29, new Color(0.078f, 0.153f, 0.243f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.03f, 0.74f), new Vector2(0.97f, 0.95f), UIFontWeight.Bold);
                qTitle.fontStyle = FontStyle.Bold;

                // Sol Alan: Aciklama + Kisaltilmis Progress Bar + Odul Ozeti
                UIStyleHelper.CreateLabel(
                    cardImg.transform, "Desc", g.descriptionTR,
                    18, 23, new Color(0.200f, 0.255f, 0.333f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.03f, 0.52f), new Vector2(0.63f, 0.73f), UIFontWeight.Regular);

                float ratio = g.targetValue > 0 ? Mathf.Clamp01((float)(g.currentValue / g.targetValue)) : 1f;
                Image barBg = UIStyleHelper.CreatePanel(
                    cardImg.transform, "BarBg", trackBg, rectSpr,
                    new Vector2(0.03f, 0.31f), new Vector2(0.46f, 0.47f), false);
                barBg.type = Image.Type.Sliced;

                Color fillCol = isClaimed || isCompleted ? new Color(0.149f, 0.729f, 0.424f, 1f) : new Color(0.196f, 0.510f, 0.965f, 1f);
                Image barFill = UIStyleHelper.CreatePanel(
                    barBg.transform, "Fill", fillCol, rectSpr,
                    Vector2.zero, new Vector2(ratio, 1f), false);
                barFill.type = Image.Type.Sliced;

                double shownCur = Math.Min(g.currentValue, g.targetValue);
                Text progLbl = UIStyleHelper.CreateLabel(
                    cardImg.transform, "ProgTxt", $"{shownCur:N0}/{g.targetValue:N0}",
                    17, 21, new Color(0.078f, 0.153f, 0.243f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.48f, 0.29f), new Vector2(0.64f, 0.49f), UIFontWeight.Bold);
                progLbl.fontStyle = FontStyle.Bold;

                string rewardSummary = $"Ödül: +₺{g.cashReward:N0} • +{g.xpReward} XP • +{g.gemReward} Elmas";
                UIStyleHelper.CreateLabel(
                    cardImg.transform, "RewardTxt", rewardSummary,
                    16, 21, new Color(0.110f, 0.239f, 0.408f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.03f, 0.07f), new Vector2(0.64f, 0.27f), UIFontWeight.SemiBold);

                // Sag Alan: Yuksek kontrastli aksiyon butonu (tamamlanmamis ise "GİT >" hizli yonlendirme!)
                string goalId = g.goalId;
                string btnLabel = isClaimed ? "TAMAMLANDI" : (canClaim ? "TAMAMLA" : $"GİT >\n%{ratio * 100f:0}");
                Color btnColor = isClaimed
                    ? new Color(0.086f, 0.639f, 0.290f, 1f)   // #16A34A
                    : (canClaim ? new Color(0.902f, 0.608f, 0.118f, 1f) : new Color(0.169f, 0.286f, 0.431f, 1f)); // #E69B1E / #2B496E
                Color btnTxtCol = Color.white;

                Button claimBtn = UIStyleHelper.CreateButton(
                    cardImg.transform, "BtnClaim", btnLabel,
                    btnColor, rectSpr,
                    new Vector2(0.66f, 0.14f), new Vector2(0.97f, 0.66f),
                    out Text claimLbl, 18, 25);
                Image claimBg = claimBtn.GetComponent<Image>();
                if (claimBg != null) claimBg.type = Image.Type.Sliced;
                if (claimLbl != null)
                {
                    claimLbl.color = btnTxtCol;
                    claimLbl.font = UITheme.FontBold;
                    claimLbl.fontStyle = FontStyle.Bold;
                }
                if (canClaim || isClaimed)
                {
                    UIKenneyIcons.AttachLeftIconToButton(claimBtn, claimLbl, "check", Color.white, 0.24f, 0.24f);
                }
                claimBtn.interactable = !isClaimed;

                string capturedTitle = g.titleTR ?? "";
                string capturedDesc = g.descriptionTR ?? "";
                claimBtn.onClick.AddListener(() =>
                {
                    if (canClaim)
                    {
                        if (RetentionAndEventsManager.Instance != null &&
                            RetentionAndEventsManager.Instance.TryClaimGoal(goalId, out ClaimedRewardInfo reward))
                        {
                            UIManager.Instance?.ShowRewardCelebration(reward);
                            UIManager.Instance?.RefreshAllUI();
                            RefreshContent();
                        }
                    }
                    else if (!isClaimed)
                    {
                        AudioManager.Instance?.PlayClick();
                        NavigateToQuestTarget(capturedTitle, capturedDesc);
                    }
                });

                y -= 254f;
            }

            if (_txtSummaryBanner != null)
            {
                _txtSummaryBanner.text = $"Tamamlanan: {doneInTab} / {totalInTab}";
            }

            if (_scrollContent != null)
                _scrollContent.sizeDelta = new Vector2(0f, Mathf.Max(300f, Mathf.Abs(y) + 20f));
        }

        private static int CompareGoalsCompletedFirst(TimedGoalRecord a, TimedGoalRecord b)
        {
            int rankA = GetGoalSortRank(a);
            int rankB = GetGoalSortRank(b);
            if (rankA != rankB) return rankA.CompareTo(rankB);

            double ratioA = a.targetValue > 0 ? a.currentValue / a.targetValue : 0;
            double ratioB = b.targetValue > 0 ? b.currentValue / b.targetValue : 0;
            return ratioB.CompareTo(ratioA);
        }

        private static int GetGoalSortRank(TimedGoalRecord g)
        {
            bool done = g.currentValue >= g.targetValue;
            if (!g.isClaimed && done) return 0; // Tamamla bekleyen en ustte
            if (g.isClaimed) return 1;          // Tamamlanmis hemen altinda
            return 2;
        }

        private void NavigateToQuestTarget(string title, string desc)
        {
            string combined = $"{title} {desc}".ToLowerInvariant();
            CloseQuests();
            var ui = UIManager.Instance;
            if (ui == null) return;

            if (combined.Contains("şoför") || combined.Contains("sofor") || combined.Contains("kurye"))
                ui.SwitchTab(GameTab.Drivers);
            else if (combined.Contains("yıkama") || combined.Contains("yikama"))
                ui.SwitchTab(GameTab.CarWash);
            else if (combined.Contains("tamir") || combined.Contains("bakım") || combined.Contains("bakim"))
                ui.OpenRepairShop();
            else if (combined.Contains("depo"))
                ui.SwitchTab(GameTab.Warehouses);
            else if (combined.Contains("araç") || combined.Contains("arac") || combined.Contains("filo"))
                ui.SwitchTab(GameTab.Vehicles);
            else if (combined.Contains("bölge") || combined.Contains("bolge") || combined.Contains("şehir") || combined.Contains("sehir"))
                CourierEmpire.Progression.MapManager.Instance?.OpenMap();
            else
                ui.SwitchTab(GameTab.Home);
        }
    }
}
