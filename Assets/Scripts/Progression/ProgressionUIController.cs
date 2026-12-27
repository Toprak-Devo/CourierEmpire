using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.UI;

namespace CourierEmpire.Progression
{
    /// <summary>
    /// UI Toolkit tabanli Harita (7 Bolge + Kilitli Alan Bilgi Modali), 8 Isletme,
    /// Bolge Gorevleri, 18 Ozellik Kilidi ve Seviye Atlama Kutlama ekrani denetleyicisi.
    /// Kapaliyken root pickingMode=Ignore oldugu icin mevcut UGUI ve 3D kamerayi engellemez.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class ProgressionUIController : MonoBehaviour
    {
        public static ProgressionUIController Instance { get; private set; }

        private UIDocument _document;
        private VisualElement _root;

        // Ana Hub
        private VisualElement _hubScrim;
        private VisualElement _hubSheet;
        private Label _hubLevelNumber;
        private Label _hubRankTitle;
        private Label _hubXpLabel;
        private VisualElement _hubXpFill;
        private Label _hubSummaryLeft;
        private Label _hubSummaryRight;
        private VisualElement _hubContent;
        private Button _btnHubClose;
        private Button _tabMap;
        private Button _tabBusinesses;
        private Button _tabQuests;
        private Button _tabUnlocks;

        // Bolge Bilgi Modali
        private VisualElement _regionModalScrim;
        private VisualElement _regionModalCard;
        private VisualElement _regionBanner;
        private Label _regionBadgeText;
        private Label _regionModalName;
        private Label _regionModalSub;
        private Label _regionReqLevel;
        private Label _regionCurLevel;
        private Label _regionRemaining;
        private Label _regionContentText;
        private Label _regionRewardText;
        private VisualElement _regionModalQuests;
        private Button _btnRegionClose;
        private Button _btnRegionOk;

        // Seviye Atlama Kutlama Modali
        private VisualElement _levelUpScrim;
        private VisualElement _levelUpCard;
        private Label _levelUpTransition;
        private Label _levelUpRankPill;
        private Label _levelUpCash;
        private Label _levelUpGems;
        private VisualElement _levelUpUnlocksBox;
        private VisualElement _levelUpUnlocksList;
        private Button _btnLevelUpClaim;

        private int _activeTab; // 0=Harita, 1=Isletme, 2=Gorev, 3=Kilitler
        private string _inspectedRegionId;
        private bool _bound;
        private bool _systemsSubscribed;

        public bool IsReady => _bound && _hubScrim != null;

        public bool IsAnyOverlayOpen =>
            (_hubScrim != null && !_hubScrim.ClassListContains("hidden")) ||
            (_regionModalScrim != null && !_regionModalScrim.ClassListContains("hidden")) ||
            (_levelUpScrim != null && !_levelUpScrim.ClassListContains("hidden"));

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _document = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            BindVisualTree();
            SubscribeSystems();
        }

        private void Start()
        {
            // Script execution order nedeniyle OnEnable sirasinda henuz Awake olmamis yoneticilere aboneligi garanti et
            SubscribeSystems();
        }

        private void OnDisable()
        {
            UnsubscribeSystems();
            UnbindVisualTree();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void BindVisualTree()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            if (_document == null) return;

            VisualElement docRoot = _document.rootVisualElement;
            if (docRoot == null) return;
            docRoot.pickingMode = PickingMode.Ignore;

            _root = docRoot.Q<VisualElement>("progression-root");
            if (_root != null) _root.pickingMode = PickingMode.Ignore;

            FontDefinition fontDef = UITheme.UIToolkitFontDefinition;
            docRoot.style.unityFontDefinition = fontDef;
            if (_root != null) _root.style.unityFontDefinition = fontDef;

            _hubScrim = docRoot.Q<VisualElement>("hub-scrim");
            _hubSheet = docRoot.Q<VisualElement>("hub-sheet");
            _hubLevelNumber = docRoot.Q<Label>("hub-level-number");
            _hubRankTitle = docRoot.Q<Label>("hub-rank-title");
            _hubXpLabel = docRoot.Q<Label>("hub-xp-label");
            _hubXpFill = docRoot.Q<VisualElement>("hub-xp-fill");
            _hubSummaryLeft = docRoot.Q<Label>("hub-summary-left");
            _hubSummaryRight = docRoot.Q<Label>("hub-summary-right");
            _hubContent = docRoot.Q<VisualElement>("hub-content");
            _btnHubClose = docRoot.Q<Button>("btn-hub-close");
            _tabMap = docRoot.Q<Button>("tab-map");
            _tabBusinesses = docRoot.Q<Button>("tab-businesses");
            _tabQuests = docRoot.Q<Button>("tab-quests");
            _tabUnlocks = docRoot.Q<Button>("tab-unlocks");

            _regionModalScrim = docRoot.Q<VisualElement>("region-modal-scrim");
            _regionModalCard = docRoot.Q<VisualElement>("region-modal-card");
            _regionBanner = docRoot.Q<VisualElement>("region-banner");
            _regionBadgeText = docRoot.Q<Label>("region-badge-text");
            _regionModalName = docRoot.Q<Label>("region-modal-name");
            _regionModalSub = docRoot.Q<Label>("region-modal-sub");
            _regionReqLevel = docRoot.Q<Label>("region-req-level");
            _regionCurLevel = docRoot.Q<Label>("region-cur-level");
            _regionRemaining = docRoot.Q<Label>("region-remaining");
            _regionContentText = docRoot.Q<Label>("region-content-text");
            _regionRewardText = docRoot.Q<Label>("region-reward-text");
            _regionModalQuests = docRoot.Q<VisualElement>("region-modal-quests");
            _btnRegionClose = docRoot.Q<Button>("btn-region-close");
            _btnRegionOk = docRoot.Q<Button>("btn-region-ok");

            _levelUpScrim = docRoot.Q<VisualElement>("levelup-scrim");
            _levelUpCard = docRoot.Q<VisualElement>("levelup-card");
            _levelUpTransition = docRoot.Q<Label>("levelup-transition");
            _levelUpRankPill = docRoot.Q<Label>("levelup-rank-pill");
            _levelUpCash = docRoot.Q<Label>("levelup-cash");
            _levelUpGems = docRoot.Q<Label>("levelup-gems");
            _levelUpUnlocksBox = docRoot.Q<VisualElement>("levelup-unlocks-box");
            _levelUpUnlocksList = docRoot.Q<VisualElement>("levelup-unlocks-list");
            _btnLevelUpClaim = docRoot.Q<Button>("btn-levelup-claim");

            if (_bound) return;
            _bound = true;

            if (_btnHubClose != null) _btnHubClose.clicked += CloseHub;
            if (_tabMap != null) _tabMap.clicked += () => SelectTab(0);
            if (_tabBusinesses != null) _tabBusinesses.clicked += () => SelectTab(1);
            if (_tabQuests != null) _tabQuests.clicked += () => SelectTab(2);
            if (_tabUnlocks != null) _tabUnlocks.clicked += () => SelectTab(3);

            if (_btnRegionClose != null) _btnRegionClose.clicked += CloseRegionModal;
            if (_btnRegionOk != null) _btnRegionOk.clicked += CloseRegionModal;
            if (_btnLevelUpClaim != null) _btnLevelUpClaim.clicked += CloseLevelUpModal;

            if (_hubScrim != null) _hubScrim.RegisterCallback<PointerDownEvent>(OnHubScrimPointerDown);
            if (_regionModalScrim != null) _regionModalScrim.RegisterCallback<PointerDownEvent>(OnRegionScrimPointerDown);
            if (_levelUpScrim != null) _levelUpScrim.RegisterCallback<PointerDownEvent>(OnLevelUpScrimPointerDown);
        }

        private void UnbindVisualTree()
        {
            if (!_bound) return;
            _bound = false;

            if (_hubScrim != null) _hubScrim.UnregisterCallback<PointerDownEvent>(OnHubScrimPointerDown);
            if (_regionModalScrim != null) _regionModalScrim.UnregisterCallback<PointerDownEvent>(OnRegionScrimPointerDown);
            if (_levelUpScrim != null) _levelUpScrim.UnregisterCallback<PointerDownEvent>(OnLevelUpScrimPointerDown);
        }

        private void SubscribeSystems()
        {
            if (_systemsSubscribed) return;
            if (PlayerLevelSystem.Instance == null) return;
            _systemsSubscribed = true;

            PlayerLevelSystem.Instance.OnXpChanged += HandleXpChanged;
            PlayerLevelSystem.Instance.OnLevelUp += ShowLevelUpModal;

            if (UnlockManager.Instance != null)
                UnlockManager.Instance.OnUnlocksChanged += RefreshIfOpen;
            if (BusinessManager.Instance != null)
                BusinessManager.Instance.OnBusinessesChanged += RefreshIfOpen;
            if (RegionQuestManager.Instance != null)
                RegionQuestManager.Instance.OnRegionQuestsChanged += RefreshIfOpen;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;
        }

        private void UnsubscribeSystems()
        {
            if (!_systemsSubscribed) return;
            _systemsSubscribed = false;

            if (PlayerLevelSystem.Instance != null)
            {
                PlayerLevelSystem.Instance.OnXpChanged -= HandleXpChanged;
                PlayerLevelSystem.Instance.OnLevelUp -= ShowLevelUpModal;
            }
            if (UnlockManager.Instance != null)
                UnlockManager.Instance.OnUnlocksChanged -= RefreshIfOpen;
            if (BusinessManager.Instance != null)
                BusinessManager.Instance.OnBusinessesChanged -= RefreshIfOpen;
            if (RegionQuestManager.Instance != null)
                RegionQuestManager.Instance.OnRegionQuestsChanged -= RefreshIfOpen;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
        }

        private void HandleXpChanged(int _, int __, int ___) => RefreshIfOpen();
        private void HandleMoneyChanged(double _) => RefreshIfOpen();

        private void OnHubScrimPointerDown(PointerDownEvent evt)
        {
            if (evt.target == _hubScrim) CloseHub();
        }

        private void OnRegionScrimPointerDown(PointerDownEvent evt)
        {
            if (evt.target == _regionModalScrim) CloseRegionModal();
        }

        private void OnLevelUpScrimPointerDown(PointerDownEvent evt)
        {
            if (evt.target == _levelUpScrim) CloseLevelUpModal();
        }

        public void OpenHub(int initialTab = 0)
        {
            if (!_bound) BindVisualTree();
            if (_hubScrim == null) return;

            AudioManager.Instance?.PlayClick();
            _activeTab = Mathf.Clamp(initialTab, 0, 3);
            _hubScrim.RemoveFromClassList("hidden");

            if (_hubSheet != null)
            {
                _hubSheet.AddToClassList("hub-sheet--closed");
                _hubSheet.schedule.Execute(() => _hubSheet.RemoveFromClassList("hub-sheet--closed")).StartingIn(10);
            }

            RefreshHub();
        }

        public void CloseHub()
        {
            AudioManager.Instance?.PlayClick();
            CloseRegionModalSilent();
            if (_hubScrim != null) _hubScrim.AddToClassList("hidden");
        }

        public void SelectTab(int tabIndex)
        {
            AudioManager.Instance?.PlayClick();
            _activeTab = Mathf.Clamp(tabIndex, 0, 3);
            RefreshHub();
        }

        private void RefreshIfOpen()
        {
            if (_hubScrim != null && !_hubScrim.ClassListContains("hidden"))
                RefreshHub();

            if (_regionModalScrim != null && !_regionModalScrim.ClassListContains("hidden") && !string.IsNullOrEmpty(_inspectedRegionId))
            {
                RegionData r = UnlockManager.Instance != null ? UnlockManager.Instance.GetRegionById(_inspectedRegionId) : null;
                if (r != null) PopulateRegionModal(r);
            }
        }

        private void RefreshHub()
        {
            var lvl = PlayerLevelSystem.Instance;
            var unlockMgr = UnlockManager.Instance;
            var bizMgr = BusinessManager.Instance;
            var questMgr = RegionQuestManager.Instance;

            int level = lvl != null ? lvl.CurrentLevel : 1;
            int curXp = lvl != null ? lvl.CurrentXp : 0;
            int nextXp = lvl != null ? lvl.XpToNextLevel : 150;
            long totalXp = lvl != null ? lvl.TotalXp : 0;
            float xpNorm = lvl != null ? lvl.NormalizedXpProgress : 0f;
            string rankTitle = lvl != null && lvl.CurrentRank != null ? lvl.CurrentRank.titleTR : "Bağımsız Kurye";

            if (_hubLevelNumber != null) _hubLevelNumber.text = level.ToString();
            if (_hubRankTitle != null) _hubRankTitle.text = rankTitle;
            if (_hubXpLabel != null) _hubXpLabel.text = $"{curXp:N0} / {nextXp:N0} XP  •  Toplam: {totalXp:N0}";
            if (_hubXpFill != null) _hubXpFill.style.width = Length.Percent(Mathf.Clamp01(xpNorm) * 100f);

            int openRegions = unlockMgr != null ? unlockMgr.GetUnlockedRegionCount() : 1;
            int totalRegions = unlockMgr != null ? unlockMgr.AllRegions.Count : 7;
            int ownedBiz = bizMgr != null ? bizMgr.GetOwnedBusinessCount() : 0;
            int totalBiz = bizMgr != null ? bizMgr.AllBusinesses.Count : 8;
            int claimable = questMgr != null ? questMgr.GetClaimableQuestCount() : 0;

            if (_tabQuests != null)
                _tabQuests.text = claimable > 0 ? $"GÖREV ({claimable})" : "GÖREV";

            UpdateTabHighlight(_tabMap, _activeTab == 0);
            UpdateTabHighlight(_tabBusinesses, _activeTab == 1);
            UpdateTabHighlight(_tabQuests, _activeTab == 2);
            UpdateTabHighlight(_tabUnlocks, _activeTab == 3);

            if (_hubSummaryLeft != null && _hubSummaryRight != null)
            {
                if (_activeTab == 0)
                {
                    float regMult = unlockMgr != null ? unlockMgr.TotalRegionIncomeMultiplier : 1f;
                    _hubSummaryLeft.text = $"Açık Bölge: {openRegions} / {totalRegions}";
                    _hubSummaryRight.text = $"Bölge Gelir Çarpanı: {regMult:0.00}x";
                }
                else if (_activeTab == 1)
                {
                    float bizMult = bizMgr != null ? bizMgr.TotalBusinessIncomeMultiplier : 1f;
                    _hubSummaryLeft.text = $"Kurulu İşletme: {ownedBiz} / {totalBiz}";
                    _hubSummaryRight.text = $"İşletme Katkısı: {bizMult:0.00}x";
                }
                else if (_activeTab == 2)
                {
                    _hubSummaryLeft.text = $"Alınabilir Ödül: {claimable}";
                    _hubSummaryRight.text = $"Oyuncu Seviyesi: Sv.{level}";
                }
                else
                {
                    _hubSummaryLeft.text = $"Mevcut Seviye: Sv.{level}";
                    _hubSummaryRight.text = $"Unvan: {rankTitle}";
                }
            }

            if (_hubContent == null) return;
            _hubContent.Clear();

            switch (_activeTab)
            {
                case 0: BuildRegionsList(); break;
                case 1: BuildBusinessesList(); break;
                case 2: BuildQuestsList(); break;
                case 3: BuildFeatureUnlocksList(); break;
            }
        }

        private static void UpdateTabHighlight(Button btn, bool active)
        {
            if (btn == null) return;
            if (active) btn.AddToClassList("tab-btn--active");
            else btn.RemoveFromClassList("tab-btn--active");
        }

        private void BuildRegionsList()
        {
            var unlockMgr = UnlockManager.Instance;
            var questMgr = RegionQuestManager.Instance;
            int curLevel = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (unlockMgr == null) return;

            IReadOnlyList<RegionData> regions = unlockMgr.AllRegions;
            for (int i = 0; i < regions.Count; i++)
            {
                RegionData r = regions[i];
                if (r == null) continue;

                RegionLockVisualState state = unlockMgr.GetRegionVisualState(r);
                int remaining = Mathf.Max(0, r.requiredLevel - curLevel);

                var card = new VisualElement();
                card.AddToClassList("region-card");
                if (state == RegionLockVisualState.ComingSoon) card.AddToClassList("region-card--coming");
                else if (state == RegionLockVisualState.Locked) card.AddToClassList("region-card--locked");
                else card.style.borderBottomColor = r.themeColor;

                var iconBox = new VisualElement();
                iconBox.AddToClassList("region-icon-box");
                iconBox.style.backgroundColor = state == RegionLockVisualState.Locked
                    ? new Color(0.45f, 0.51f, 0.59f, 1f)
                    : r.themeColor;

                var iconLbl = new Label(state == RegionLockVisualState.Open ? r.iconLabel : "🔒");
                iconLbl.AddToClassList("region-icon-text");
                iconBox.Add(iconLbl);

                var infoCol = new VisualElement();
                infoCol.AddToClassList("region-card-info");

                var titleLbl = new Label(r.regionNameTR);
                titleLbl.AddToClassList("region-card-title");

                var subLbl = new Label(r.subtitleTR);
                subLbl.AddToClassList("region-card-sub");

                string metaText;
                if (state == RegionLockVisualState.Open)
                {
                    int qTotal = questMgr != null ? questMgr.GetQuestsForRegion(r.regionId).Count : 0;
                    metaText = $"{r.incomeBonusMultiplier:0.00}x Gelir  •  {qTotal} Bölge Görevi";
                }
                else if (state == RegionLockVisualState.ComingSoon)
                {
                    metaText = $"Yakında Açılacak • Sv.{r.requiredLevel} ({remaining} seviye kaldı)";
                }
                else
                {
                    metaText = $"İnşaat Halinde • Sv.{r.requiredLevel} Gerekli";
                }

                var metaLbl = new Label(metaText);
                metaLbl.AddToClassList("region-card-meta");

                infoCol.Add(titleLbl);
                infoCol.Add(subLbl);
                infoCol.Add(metaLbl);

                string pillText = state == RegionLockVisualState.Open
                    ? "AÇIK"
                    : (state == RegionLockVisualState.ComingSoon ? $"YAKINDA\nSv.{r.requiredLevel}" : $"KİLİTLİ\nSv.{r.requiredLevel}");

                var pill = new Label(pillText);
                pill.AddToClassList("region-status-pill");
                if (state == RegionLockVisualState.Open) pill.AddToClassList("region-status-pill--open");
                else if (state == RegionLockVisualState.ComingSoon) pill.AddToClassList("region-status-pill--coming");
                else pill.AddToClassList("region-status-pill--locked");

                card.Add(iconBox);
                card.Add(infoCol);
                card.Add(pill);

                RegionData captured = r;
                card.RegisterCallback<ClickEvent>(_ => OpenRegionModal(captured));

                _hubContent.Add(card);
            }
        }

        private void BuildBusinessesList()
        {
            var bizMgr = BusinessManager.Instance;
            if (bizMgr == null) return;

            IReadOnlyList<BusinessData> list = bizMgr.AllBusinesses;
            for (int i = 0; i < list.Count; i++)
            {
                BusinessData b = list[i];
                if (b == null) continue;

                bool lvlUnlocked = bizMgr.IsBusinessLevelUnlocked(b);
                bool owned = bizMgr.IsBusinessOwned(b.businessId);
                int curLvl = bizMgr.GetBusinessLevel(b.businessId);

                var card = new VisualElement();
                card.AddToClassList("item-card");
                if (!lvlUnlocked) card.AddToClassList("item-card--locked");

                var topRow = new VisualElement();
                topRow.AddToClassList("item-top-row");

                var title = new Label(b.businessNameTR);
                title.AddToClassList("item-title");

                string badgeStr = owned
                    ? $"SV.{curLvl}/{b.maxLevel}"
                    : (lvlUnlocked ? "KURULABİLİR" : $"🔒 SV.{b.requiredLevel}");
                var badge = new Label(badgeStr);
                badge.AddToClassList("item-badge");
                if (!lvlUnlocked) badge.AddToClassList("item-badge--locked");
                else if (owned) badge.AddToClassList("item-badge--done");

                topRow.Add(title);
                topRow.Add(badge);

                var desc = new Label(b.benefitSummaryTR);
                desc.AddToClassList("item-desc");

                var footer = new VisualElement();
                footer.AddToClassList("item-footer-row");

                string statsText = owned
                    ? $"Aktif Katkı: +%{Mathf.RoundToInt(curLvl * b.incomeBonusPerLevel * 100f)} Gelir"
                    : (lvlUnlocked
                        ? $"Kilit Açıldı! Kurulum Bedeli: ₺{b.purchaseCost:N0}"
                        : $"Açılma Seviyesi: Sv.{b.requiredLevel} • Kurulum: ₺{b.purchaseCost:N0}");

                var statsLbl = new Label(statsText);
                statsLbl.AddToClassList("item-reward-text");

                string btnText;
                bool canAct;
                string btnExtraClass;
                if (!owned)
                {
                    canAct = bizMgr.CanPurchaseBusiness(b, out btnText);
                    btnExtraClass = canAct ? "action-btn--buy" : "action-btn--disabled";
                }
                else
                {
                    canAct = bizMgr.CanUpgradeBusiness(b, out btnText);
                    btnExtraClass = canAct ? "" : "action-btn--disabled";
                }

                var actionBtn = new Button { text = btnText };
                actionBtn.AddToClassList("action-btn");
                if (!string.IsNullOrEmpty(btnExtraClass)) actionBtn.AddToClassList(btnExtraClass);
                actionBtn.SetEnabled(canAct);

                string capturedId = b.businessId;
                bool capturedOwned = owned;
                actionBtn.clicked += () =>
                {
                    bool ok = capturedOwned
                        ? bizMgr.TryUpgradeBusiness(capturedId)
                        : bizMgr.TryPurchaseBusiness(capturedId);
                    if (ok) RefreshHub();
                };

                footer.Add(statsLbl);
                footer.Add(actionBtn);

                card.Add(topRow);
                card.Add(desc);
                card.Add(footer);
                _hubContent.Add(card);
            }
        }

        private void BuildQuestsList()
        {
            var unlockMgr = UnlockManager.Instance;
            var questMgr = RegionQuestManager.Instance;
            if (unlockMgr == null || questMgr == null) return;

            IReadOnlyList<RegionData> regions = unlockMgr.AllRegions;
            for (int rIdx = 0; rIdx < regions.Count; rIdx++)
            {
                RegionData r = regions[rIdx];
                if (r == null) continue;

                List<RegionQuestData> quests = questMgr.GetQuestsForRegion(r.regionId);
                if (quests.Count == 0) continue;

                bool regionOpen = unlockMgr.IsRegionUnlocked(r.regionId);
                var heading = new Label(regionOpen
                    ? $"{r.regionNameTR.ToUpperInvariant()} GÖREVLERİ"
                    : $"🔒 {r.regionNameTR.ToUpperInvariant()} (Sv.{r.requiredLevel} Gerekli)");
                heading.AddToClassList("section-heading");
                _hubContent.Add(heading);

                for (int qIdx = 0; qIdx < quests.Count; qIdx++)
                {
                    _hubContent.Add(CreateQuestCard(quests[qIdx], regionOpen));
                }
            }
        }

        private VisualElement CreateQuestCard(RegionQuestData q, bool regionOpen)
        {
            var questMgr = RegionQuestManager.Instance;
            bool claimed = questMgr != null && questMgr.IsClaimed(q.questId);
            double curVal = questMgr != null ? questMgr.GetCurrentProgressValue(q) : 0;
            float norm = q.targetValue > 0 ? Mathf.Clamp01((float)(curVal / q.targetValue)) : 1f;
            bool canClaim = regionOpen && questMgr != null && questMgr.CanClaim(q);

            var card = new VisualElement();
            card.AddToClassList("item-card");
            if (!regionOpen) card.AddToClassList("item-card--locked");
            else if (canClaim) card.AddToClassList("item-card--ready");

            var topRow = new VisualElement();
            topRow.AddToClassList("item-top-row");

            var title = new Label(q.titleTR);
            title.AddToClassList("item-title");

            string badgeStr = claimed ? "ALINDI" : (canClaim ? "HAZIR!" : $"{Mathf.Min((float)curVal, (float)q.targetValue):N0}/{q.targetValue:N0}");
            var badge = new Label(badgeStr);
            badge.AddToClassList("item-badge");
            if (!regionOpen) badge.AddToClassList("item-badge--locked");
            else if (claimed || canClaim) badge.AddToClassList("item-badge--done");

            topRow.Add(title);
            topRow.Add(badge);

            var desc = new Label(q.descriptionTR);
            desc.AddToClassList("item-desc");

            var track = new VisualElement();
            track.AddToClassList("quest-track");
            var fill = new VisualElement();
            fill.AddToClassList("quest-fill");
            fill.style.width = Length.Percent(norm * 100f);
            track.Add(fill);

            var footer = new VisualElement();
            footer.AddToClassList("item-footer-row");

            string gemPart = q.gemReward > 0 ? $"  •  +{q.gemReward} Elmas" : "";
            var rewardLbl = new Label($"Ödül: +₺{q.cashReward:N0}  •  +{q.xpReward} XP{gemPart}");
            rewardLbl.AddToClassList("item-reward-text");

            var claimBtn = new Button
            {
                text = claimed ? "TAMAMLANDI" : (canClaim ? "ÖDÜLÜ AL" : (regionOpen ? "DEVAM EDİYOR" : "KİLİTLİ"))
            };
            claimBtn.AddToClassList("action-btn");
            if (canClaim) claimBtn.AddToClassList("action-btn--claim");
            else claimBtn.AddToClassList("action-btn--disabled");
            claimBtn.SetEnabled(canClaim);

            string capturedQuestId = q.questId;
            claimBtn.clicked += () =>
            {
                if (RegionQuestManager.Instance != null && RegionQuestManager.Instance.TryClaimQuest(capturedQuestId))
                {
                    RefreshIfOpen();
                }
            };

            footer.Add(rewardLbl);
            footer.Add(claimBtn);

            card.Add(topRow);
            card.Add(desc);
            card.Add(track);
            card.Add(footer);
            return card;
        }

        private void BuildFeatureUnlocksList()
        {
            var unlockMgr = UnlockManager.Instance;
            int curLevel = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (unlockMgr == null) return;

            IReadOnlyList<FeatureUnlockData> features = unlockMgr.AllFeatures;
            for (int i = 0; i < features.Count; i++)
            {
                FeatureUnlockData f = features[i];
                if (f == null) continue;

                bool open = curLevel >= f.requiredLevel;
                var card = new VisualElement();
                card.AddToClassList("item-card");
                if (!open) card.AddToClassList("item-card--locked");

                var topRow = new VisualElement();
                topRow.AddToClassList("item-top-row");

                var title = new Label(f.titleTR);
                title.AddToClassList("item-title");

                var badge = new Label(open ? $"SV.{f.requiredLevel} • AÇIK" : $"🔒 SV.{f.requiredLevel}");
                badge.AddToClassList("item-badge");
                if (open) badge.AddToClassList("item-badge--done");
                else badge.AddToClassList("item-badge--locked");

                topRow.Add(title);
                topRow.Add(badge);

                var desc = new Label(f.descriptionTR);
                desc.AddToClassList("item-desc");

                card.Add(topRow);
                card.Add(desc);
                _hubContent.Add(card);
            }
        }

        public void OpenRegionModal(RegionData region)
        {
            if (region == null) return;
            if (!_bound) BindVisualTree();
            if (_regionModalScrim == null) return;

            AudioManager.Instance?.PlayClick();
            _inspectedRegionId = region.regionId;
            PopulateRegionModal(region);

            _regionModalScrim.RemoveFromClassList("hidden");
            if (_regionModalCard != null)
            {
                _regionModalCard.AddToClassList("dialog-card--closed");
                _regionModalCard.schedule.Execute(() => _regionModalCard.RemoveFromClassList("dialog-card--closed")).StartingIn(10);
            }
        }

        private void PopulateRegionModal(RegionData region)
        {
            var unlockMgr = UnlockManager.Instance;
            var questMgr = RegionQuestManager.Instance;
            int curLevel = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            bool isOpen = unlockMgr != null && unlockMgr.IsRegionUnlocked(region.regionId);
            int remaining = Mathf.Max(0, region.requiredLevel - curLevel);

            if (_regionBanner != null)
                _regionBanner.style.backgroundColor = isOpen ? region.themeColor : new Color(0.28f, 0.34f, 0.42f, 1f);

            if (_regionBadgeText != null) _regionBadgeText.text = isOpen ? region.iconLabel : "🔒";
            if (_regionModalName != null) _regionModalName.text = region.regionNameTR;
            if (_regionModalSub != null) _regionModalSub.text = region.subtitleTR;
            if (_regionReqLevel != null) _regionReqLevel.text = $"Sv.{region.requiredLevel}";
            if (_regionCurLevel != null) _regionCurLevel.text = $"Sv.{curLevel}";
            if (_regionRemaining != null)
            {
                _regionRemaining.text = isOpen ? "AÇIK!" : $"{remaining} Sv. Kaldı";
            }

            if (_regionContentText != null) _regionContentText.text = region.contentSummaryTR;
            if (_regionRewardText != null) _regionRewardText.text = region.unlockRewardSummaryTR;

            if (_regionModalQuests != null)
            {
                _regionModalQuests.Clear();
                if (questMgr != null)
                {
                    List<RegionQuestData> rQuests = questMgr.GetQuestsForRegion(region.regionId);
                    for (int i = 0; i < rQuests.Count; i++)
                    {
                        _regionModalQuests.Add(CreateQuestCard(rQuests[i], isOpen));
                    }
                }
            }
        }

        private void CloseRegionModal()
        {
            AudioManager.Instance?.PlayClick();
            CloseRegionModalSilent();
        }

        private void CloseRegionModalSilent()
        {
            _inspectedRegionId = null;
            if (_regionModalScrim != null) _regionModalScrim.AddToClassList("hidden");
        }

        public void ShowLevelUpModal(LevelUpEventArgs args)
        {
            if (args == null) return;
            if (!_bound) BindVisualTree();
            if (_levelUpScrim == null) return;
            AudioManager.Instance?.PlayApplause();

            if (_levelUpTransition != null)
                _levelUpTransition.text = $"Sv.{args.OldLevel}  →  Sv.{args.NewLevel}";

            if (_levelUpRankPill != null && args.NewRank != null)
            {
                _levelUpRankPill.text = args.RankPromoted
                    ? $"YENİ UNVAN: {args.NewRank.titleTR}!"
                    : $"KARİYER UNVANI: {args.NewRank.titleTR}";
            }

            if (_levelUpCash != null) _levelUpCash.text = $"+₺{args.CashReward:N0}";
            if (_levelUpGems != null) _levelUpGems.text = $"+{args.GemReward} Elmas";

            if (_levelUpUnlocksBox != null && _levelUpUnlocksList != null)
            {
                _levelUpUnlocksList.Clear();
                int unlockedCount = 0;

                if (args.NewlyUnlockedRegions != null)
                {
                    for (int i = 0; i < args.NewlyUnlockedRegions.Count; i++)
                    {
                        var r = args.NewlyUnlockedRegions[i];
                        var line = new Label($"• YENİ BÖLGE: {r.regionNameTR} ({r.incomeBonusMultiplier:0.00}x Gelir)");
                        line.AddToClassList("unlock-line");
                        _levelUpUnlocksList.Add(line);
                        unlockedCount++;
                    }
                }

                if (args.NewlyUnlockedFeatures != null)
                {
                    for (int i = 0; i < args.NewlyUnlockedFeatures.Count; i++)
                    {
                        var f = args.NewlyUnlockedFeatures[i];
                        var line = new Label($"• ÖZELLİK AÇILDI: {f.titleTR}");
                        line.AddToClassList("unlock-line");
                        _levelUpUnlocksList.Add(line);
                        unlockedCount++;
                    }
                }

                if (unlockedCount > 0) _levelUpUnlocksBox.RemoveFromClassList("hidden");
                else _levelUpUnlocksBox.AddToClassList("hidden");
            }

            _levelUpScrim.RemoveFromClassList("hidden");
            if (_levelUpCard != null)
            {
                _levelUpCard.AddToClassList("levelup-card--closed");
                _levelUpCard.schedule.Execute(() => _levelUpCard.RemoveFromClassList("levelup-card--closed")).StartingIn(10);
            }
        }

        private void CloseLevelUpModal()
        {
            AudioManager.Instance?.PlayCoin();
            if (_levelUpScrim != null) _levelUpScrim.AddToClassList("hidden");
        }
    }
}
