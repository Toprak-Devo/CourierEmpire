using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.UI;

namespace CourierEmpire.Progression
{
    /// <summary>
    /// Harita ve Ilerleme Merkezi yoneticisi.
    /// UI Toolkit overlay sahnedeyse onu kullanir; sahnede yoksa ayni verilerle (7 Bolge, 8 Isletme,
    /// Bolge Gorevleri, 18 Ozellik Kilidi ve Level-Up Kutlamasi) tam fonksiyonel Toy City harita ekranini acar.
    /// </summary>
    public class MapManager : MonoBehaviour
    {
        public static MapManager Instance { get; private set; }

        private GameObject _nativeModalRoot;
        private Text _txtHeaderLvl;
        private Text _txtHeaderRank;
        private Text _txtHeaderXp;
        private Image _xpFill;
        private Text _txtSummaryLeft;
        private Text _txtSummaryRight;
        private RectTransform _scrollContent;

        private readonly Button[] _tabButtons = new Button[4];
        private readonly Image[] _tabBgs = new Image[4];
        private readonly Text[] _tabLabels = new Text[4];
        private readonly List<GameObject> _dynamicRows = new List<GameObject>(24);

        // Bolge Detay Modali
        private GameObject _regionDetailRoot;
        private Image _detailHeaderBg;
        private Text _detailTitle;
        private Text _detailSub;
        private Text _detailStats;
        private Text _detailBody;
        private Button _detailActionBtn;
        private Text _detailActionLabel;
        private string _detailRegionId;

        // Native Level-Up Kutlama Modali
        private GameObject _lvlUpRoot;
        private Text _lvlUpTransition;
        private Text _lvlUpRank;
        private Text _lvlUpRewards;
        private Text _lvlUpUnlocks;

        private Sprite _cardSprite;
        private Sprite _closeSprite;
        private int _activeTab;
        private bool _nativeBuilt;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        private void SubscribeEvents()
        {
            if (PlayerLevelSystem.Instance != null)
            {
                PlayerLevelSystem.Instance.OnLevelUp += HandleLevelUp;
                PlayerLevelSystem.Instance.OnXpChanged += HandleXpChanged;
            }
            if (UnlockManager.Instance != null)
                UnlockManager.Instance.OnUnlocksChanged += RefreshIfOpen;
            if (BusinessManager.Instance != null)
                BusinessManager.Instance.OnBusinessesChanged += RefreshIfOpen;
            if (RegionQuestManager.Instance != null)
                RegionQuestManager.Instance.OnRegionQuestsChanged += RefreshIfOpen;
        }

        private void UnsubscribeEvents()
        {
            if (PlayerLevelSystem.Instance != null)
            {
                PlayerLevelSystem.Instance.OnLevelUp -= HandleLevelUp;
                PlayerLevelSystem.Instance.OnXpChanged -= HandleXpChanged;
            }
            if (UnlockManager.Instance != null)
                UnlockManager.Instance.OnUnlocksChanged -= RefreshIfOpen;
            if (BusinessManager.Instance != null)
                BusinessManager.Instance.OnBusinessesChanged -= RefreshIfOpen;
            if (RegionQuestManager.Instance != null)
                RegionQuestManager.Instance.OnRegionQuestsChanged -= RefreshIfOpen;
        }

        private void HandleXpChanged(int _, int __, int ___) => RefreshIfOpen();

        private void HandleLevelUp(LevelUpEventArgs args)
        {
            RefreshIfOpen();
            // UI Toolkit kutlamasi sahnede yoksa native Level-Up kutlamasini goster
            if (ProgressionUIController.Instance == null || !ProgressionUIController.Instance.IsReady)
            {
                ShowNativeLevelUpModal(args);
            }
        }

        public void OpenMap(int initialTab = 0)
        {
            if (ProgressionUIController.Instance != null && ProgressionUIController.Instance.IsAnyOverlayOpen)
            {
                ProgressionUIController.Instance.CloseHub();
            }

            if (!_nativeBuilt) BuildNativeMapHub();
            if (_nativeModalRoot == null) return;

            AudioManager.Instance?.PlayClick();
            _activeTab = Mathf.Clamp(initialTab, 0, 3);
            RefreshNativeHub();
            _nativeModalRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_nativeModalRoot, 0.16f);
        }

        public void CloseMap()
        {
            if (ProgressionUIController.Instance != null && ProgressionUIController.Instance.IsAnyOverlayOpen)
            {
                ProgressionUIController.Instance.CloseHub();
            }

            if (_nativeModalRoot != null && _nativeModalRoot.activeSelf)
            {
                AudioManager.Instance?.PlayClick();
                if (_regionDetailRoot != null) _regionDetailRoot.SetActive(false);
                UISmoothAnimator.Close(_nativeModalRoot, 0.12f);
            }
        }

        private void RefreshIfOpen()
        {
            if (_nativeModalRoot != null && _nativeModalRoot.activeInHierarchy)
            {
                RefreshNativeHub();
            }
        }

        private void BuildNativeMapHub()
        {
            if (UIManager.Instance == null) return;
            Transform parentCanvas = UIManager.Instance.transform;
            _closeSprite = UIManager.Instance.closeIconSprite;
            _cardSprite = UIKenneySkin.CardOutline;
            if (_cardSprite == null && UIManager.Instance.btnOpenVehicleGallery != null)
            {
                var img = UIManager.Instance.btnOpenVehicleGallery.GetComponent<Image>();
                if (img != null) _cardSprite = img.sprite;
            }

            Image root = UIStyleHelper.CreatePanel(
                parentCanvas, "Map_Progression_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = root.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 74;
            root.gameObject.AddComponent<GraphicRaycaster>();

            Image scrimClose = UIStyleHelper.CreatePanel(
                root.transform, "MapScrim", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrimClose.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(CloseMap);

            Image sheet = UIStyleHelper.CreatePanel(
                root.transform, "MapSheet", UIPalette.SurfaceCream, _cardSprite,
                new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f), true);

            // Ust Oyuncu Level & Unvan Basligi
            Image header = UIStyleHelper.CreatePanel(
                sheet.transform, "HeaderCard", Color.white, _cardSprite,
                new Vector2(0.03f, 0.84f), new Vector2(0.97f, 0.97f), false);

            Image lvlCircle = UIStyleHelper.CreatePanel(
                header.transform, "LvlCircle", UIPalette.Secondary, _cardSprite,
                new Vector2(0.025f, 0.12f), new Vector2(0.18f, 0.88f), false);
            _txtHeaderLvl = UIStyleHelper.CreateLabel(
                lvlCircle.transform, "LvlNum", "Sv.1", 19, 27,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));

            _txtHeaderRank = UIStyleHelper.CreateLabel(
                header.transform, "RankTxt", "Yeni Kurulmuş Şirket", 20, 27,
                UIPalette.TextDark, TextAnchor.MiddleLeft,
                new Vector2(0.20f, 0.56f), new Vector2(0.84f, 0.94f));

            _txtHeaderXp = UIStyleHelper.CreateLabel(
                header.transform, "XpTxt", "0 / 220 XP", 15, 20,
                UIPalette.TextBody, TextAnchor.MiddleLeft,
                new Vector2(0.20f, 0.28f), new Vector2(0.84f, 0.56f));

            Image xpTrack = UIStyleHelper.CreatePanel(
                header.transform, "XpTrack", new Color(0.88f, 0.91f, 0.94f, 1f), _cardSprite,
                new Vector2(0.20f, 0.10f), new Vector2(0.83f, 0.24f), false);
            _xpFill = UIStyleHelper.CreatePanel(
                xpTrack.transform, "XpFill", UIPalette.Primary, _cardSprite,
                Vector2.zero, new Vector2(0.15f, 1f), false);

            Button btnClose = UIStyleHelper.CreateIconButton(
                header.transform, "Btn_Close", UIPalette.Danger, _cardSprite, _closeSprite,
                new Vector2(0.86f, 0.16f), new Vector2(0.975f, 0.84f), 0.25f);
            btnClose.onClick.AddListener(CloseMap);

            // 4 Sekme Cubugu
            string[] tabTitles = { "HARİTA", "İŞLETME", "GÖREV", "KİLİTLER" };
            for (int i = 0; i < 4; i++)
            {
                int capturedTab = i;
                float x0 = 0.03f + i * 0.238f;
                float x1 = x0 + 0.226f;
                _tabButtons[i] = UIStyleHelper.CreateButton(
                    sheet.transform, $"Tab_{i}", tabTitles[i],
                    i == 0 ? UIPalette.Primary : UIPalette.SlateInactive, _cardSprite,
                    new Vector2(x0, 0.755f), new Vector2(x1, 0.825f), out _tabLabels[i], 15, 21);
                _tabBgs[i] = _tabButtons[i].GetComponent<Image>();
                _tabButtons[i].onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _activeTab = capturedTab;
                    RefreshNativeHub();
                });
            }

            // Ozet Seridi
            Image sumL = UIStyleHelper.CreatePanel(
                sheet.transform, "SumLeft", Color.white, _cardSprite,
                new Vector2(0.03f, 0.685f), new Vector2(0.49f, 0.742f), false);
            _txtSummaryLeft = UIStyleHelper.CreateLabel(
                sumL.transform, "Txt", "", UITypography.BodyMin, UITypography.BodyMax, UIPalette.TextDark, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));

            Image sumR = UIStyleHelper.CreatePanel(
                sheet.transform, "SumRight", new Color(0.86f, 0.96f, 0.94f, 1f), _cardSprite,
                new Vector2(0.51f, 0.685f), new Vector2(0.97f, 0.742f), false);
            _txtSummaryRight = UIStyleHelper.CreateLabel(
                sumR.transform, "Txt", "", UITypography.BodyMin, UITypography.BodyMax, UIPalette.PrimaryDark, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));

            // Kaydirilabilir liste alani
            _scrollContent = UIStyleHelper.CreateScrollView(
                sheet.transform, "Map_ScrollView",
                new Vector2(0.03f, 0.025f), new Vector2(0.97f, 0.672f),
                UIPalette.ScrollSoftBg);

            BuildRegionDetailSubModal(root.transform);
            BuildNativeLevelUpModal(parentCanvas);

            _nativeModalRoot = root.gameObject;
            _nativeModalRoot.SetActive(false);
            _nativeBuilt = true;
        }

        private void BuildRegionDetailSubModal(Transform rootParent)
        {
            Image wrap = UIStyleHelper.CreatePanel(
                rootParent, "Region_Detail_SubModal", new Color(0.04f, 0.07f, 0.14f, 0.65f), null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = wrap.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _regionDetailRoot.SetActive(false); });

            Image card = UIStyleHelper.CreatePanel(
                wrap.transform, "DetailCard", UIPalette.SurfaceCream, _cardSprite,
                new Vector2(0.07f, 0.18f), new Vector2(0.93f, 0.82f), true);

            _detailHeaderBg = UIStyleHelper.CreatePanel(
                card.transform, "Banner", UIPalette.Primary, _cardSprite,
                new Vector2(0.03f, 0.81f), new Vector2(0.97f, 0.97f), false);

            _detailTitle = UIStyleHelper.CreateLabel(
                _detailHeaderBg.transform, "Name", "Bölge Adı", 21, 29, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.44f), new Vector2(0.84f, 0.94f));
            _detailSub = UIStyleHelper.CreateLabel(
                _detailHeaderBg.transform, "Sub", "Alt Başlık", 15, 20, new Color(1f, 1f, 1f, 0.9f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.08f), new Vector2(0.84f, 0.45f));

            Button btnClose = UIStyleHelper.CreateIconButton(
                _detailHeaderBg.transform, "Btn_Close", UIPalette.Danger, _cardSprite, _closeSprite,
                new Vector2(0.86f, 0.16f), new Vector2(0.97f, 0.84f), 0.25f);
            btnClose.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _regionDetailRoot.SetActive(false); });

            Image statsBox = UIStyleHelper.CreatePanel(
                card.transform, "StatsBox", Color.white, _cardSprite,
                new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.78f), false);
            _detailStats = UIStyleHelper.CreateLabel(
                statsBox.transform, "StatsTxt", "", 17, 23, UIPalette.TextDark, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));

            Image bodyBox = UIStyleHelper.CreatePanel(
                card.transform, "BodyBox", Color.white, _cardSprite,
                new Vector2(0.04f, 0.20f), new Vector2(0.96f, 0.60f), false);
            _detailBody = UIStyleHelper.CreateLabel(
                bodyBox.transform, "BodyTxt", "", 16, 22, UIPalette.TextBody, TextAnchor.MiddleLeft,
                new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.94f));

            Button btnOk = UIStyleHelper.CreateButton(
                card.transform, "Btn_Ok", "KAPAT", UIPalette.SlateInactive, _cardSprite,
                new Vector2(0.04f, 0.04f), new Vector2(0.37f, 0.17f), out _, 17, 23);
            btnOk.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); _regionDetailRoot.SetActive(false); });

            _detailActionBtn = UIStyleHelper.CreateButton(
                card.transform, "Btn_RegionAct", "BÖLGEYE GEÇ", UIPalette.Success, _cardSprite,
                new Vector2(0.40f, 0.04f), new Vector2(0.96f, 0.17f), out _detailActionLabel, 17, 24);
            _detailActionBtn.onClick.AddListener(HandleDetailActionClicked);

            _regionDetailRoot = wrap.gameObject;
            _regionDetailRoot.SetActive(false);
        }

        private void BuildNativeLevelUpModal(Transform parentCanvas)
        {
            Image root = UIStyleHelper.CreatePanel(
                parentCanvas, "Native_LevelUp_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = root.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 90;
            root.gameObject.AddComponent<GraphicRaycaster>();

            Image scrimClose = UIStyleHelper.CreatePanel(
                root.transform, "LvlScrim", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrimClose.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayCoin(); _lvlUpRoot.SetActive(false); });

            Image card = UIStyleHelper.CreatePanel(
                root.transform, "LvlCard", UIPalette.SurfaceCream, _cardSprite,
                new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.76f), true);

            Image ribbon = UIStyleHelper.CreatePanel(
                card.transform, "Ribbon", UIPalette.Secondary, _cardSprite,
                new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.95f), false);
            UIStyleHelper.CreateLabel(
                ribbon.transform, "Kicker", "SEVİYE ATLADIN!", 24, 34, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));

            _lvlUpTransition = UIStyleHelper.CreateLabel(
                card.transform, "Trans", "Sv.1 → Sv.2", 28, 38, UIPalette.PrimaryDark, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.63f), new Vector2(0.94f, 0.78f));

            _lvlUpRank = UIStyleHelper.CreateLabel(
                card.transform, "Rank", "", 18, 24, UIPalette.Gem, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.51f), new Vector2(0.94f, 0.62f));

            _lvlUpRewards = UIStyleHelper.CreateLabel(
                card.transform, "Rewards", "", 19, 26, UIPalette.Success, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.37f), new Vector2(0.94f, 0.50f));

            _lvlUpUnlocks = UIStyleHelper.CreateLabel(
                card.transform, "Unlocks", "", 15, 21, UIPalette.TextBody, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.19f), new Vector2(0.94f, 0.36f));

            Button btnOk = UIStyleHelper.CreateButton(
                card.transform, "Btn_ClaimLvl", "HARİKA!", UIPalette.Success, _cardSprite,
                new Vector2(0.16f, 0.04f), new Vector2(0.84f, 0.16f), out _, 20, 28);
            btnOk.onClick.AddListener(() => { AudioManager.Instance?.PlayCoin(); _lvlUpRoot.SetActive(false); });

            _lvlUpRoot = root.gameObject;
            _lvlUpRoot.SetActive(false);
        }

        private void ShowNativeLevelUpModal(LevelUpEventArgs args)
        {
            if (args == null) return;
            if (!_nativeBuilt) BuildNativeMapHub();
            if (_lvlUpRoot == null) return;

            if (_lvlUpTransition != null) _lvlUpTransition.text = $"Sv.{args.OldLevel}   →   Sv.{args.NewLevel}";
            if (_lvlUpRank != null && args.NewRank != null)
            {
                _lvlUpRank.text = args.RankPromoted
                    ? $"YENİ KARİYER UNVANI: {args.NewRank.titleTR}!"
                    : $"Unvan: {args.NewRank.titleTR}";
            }
            if (_lvlUpRewards != null)
                _lvlUpRewards.text = $"+₺{args.CashReward:N0} Nakit   •   +{args.GemReward} Elmas";

            if (_lvlUpUnlocks != null)
            {
                var lines = new List<string>();
                if (args.NewlyUnlockedRegions != null)
                {
                    for (int i = 0; i < args.NewlyUnlockedRegions.Count; i++)
                        lines.Add($"• Yeni Bölge Açıldı: {args.NewlyUnlockedRegions[i].regionNameTR}");
                }
                if (args.NewlyUnlockedFeatures != null)
                {
                    for (int i = 0; i < args.NewlyUnlockedFeatures.Count; i++)
                        lines.Add($"• Özellik Açıldı: {args.NewlyUnlockedFeatures[i].titleTR}");
                }
                _lvlUpUnlocks.text = lines.Count > 0 ? string.Join("\n", lines) : "Yeni seviye bonusu hesabına eklendi!";
            }

            _lvlUpRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_lvlUpRoot, 0.18f);
        }

        private void ClearDynamicRows()
        {
            for (int i = 0; i < _dynamicRows.Count; i++)
            {
                if (_dynamicRows[i] != null) Destroy(_dynamicRows[i]);
            }
            _dynamicRows.Clear();
        }

        private void RefreshNativeHub()
        {
            var lvl = PlayerLevelSystem.Instance;
            var unlockMgr = UnlockManager.Instance;
            var bizMgr = BusinessManager.Instance;
            var questMgr = RegionQuestManager.Instance;
            if (!_nativeBuilt) return;

            int curLvl = lvl != null ? lvl.CurrentLevel : 1;
            int curXp = lvl != null ? lvl.CurrentXp : 0;
            int nextXp = lvl != null ? lvl.XpToNextLevel : 220;
            long totalXp = lvl != null ? lvl.TotalXp : 0;
            float normXp = lvl != null ? lvl.NormalizedXpProgress : 0f;
            string rank = (lvl != null && lvl.CurrentRank != null) ? lvl.CurrentRank.titleTR : "Yeni Kurulmuş Şirket";

            if (_txtHeaderLvl != null) _txtHeaderLvl.text = $"Sv.{curLvl}";
            if (_txtHeaderRank != null) _txtHeaderRank.text = rank;
            if (_txtHeaderXp != null) _txtHeaderXp.text = $"{curXp:N0} / {nextXp:N0} XP • Toplam: {totalXp:N0}";
            if (_xpFill != null) UIStyleHelper.SetAnchors(_xpFill.rectTransform, Vector2.zero, new Vector2(Mathf.Clamp(normXp, 0.03f, 1f), 1f));

            int claimable = questMgr != null ? questMgr.GetClaimableQuestCount() : 0;
            if (_tabLabels[2] != null) _tabLabels[2].text = claimable > 0 ? $"GÖREV ({claimable})" : "GÖREV";

            for (int i = 0; i < 4; i++)
            {
                if (_tabBgs[i] != null) _tabBgs[i].color = (_activeTab == i) ? UIPalette.Primary : UIPalette.SlateInactive;
            }

            if (_txtSummaryLeft != null && _txtSummaryRight != null)
            {
                if (_activeTab == 0)
                {
                    int openReg = unlockMgr != null ? unlockMgr.GetUnlockedRegionCount() : 1;
                    int totReg = unlockMgr != null ? unlockMgr.AllRegions.Count : 7;
                    float regMult = unlockMgr != null ? unlockMgr.TotalRegionIncomeMultiplier : 1f;
                    _txtSummaryLeft.text = $"Açık Bölge: {openReg} / {totReg}";
                    _txtSummaryRight.text = $"Bölge Çarpanı: {regMult:0.00}x";
                }
                else if (_activeTab == 1)
                {
                    int ownedBiz = bizMgr != null ? bizMgr.GetOwnedBusinessCount() : 0;
                    int totBiz = bizMgr != null ? bizMgr.AllBusinesses.Count : 8;
                    float bizMult = bizMgr != null ? bizMgr.TotalBusinessIncomeMultiplier : 1f;
                    _txtSummaryLeft.text = $"Kurulu İşletme: {ownedBiz} / {totBiz}";
                    _txtSummaryRight.text = $"İşletme Katkısı: {bizMult:0.00}x";
                }
                else if (_activeTab == 2)
                {
                    _txtSummaryLeft.text = $"Alınabilir Ödül: {claimable}";
                    _txtSummaryRight.text = $"Oyuncu Seviyesi: Sv.{curLvl}";
                }
                else
                {
                    _txtSummaryLeft.text = $"Mevcut Seviye: Sv.{curLvl}";
                    _txtSummaryRight.text = $"Unvan: {rank}";
                }
            }

            ClearDynamicRows();
            float y = -8f;

            switch (_activeTab)
            {
                case 0: y = PopulateRegionsTab(y); break;
                case 1: y = PopulateBusinessesTab(y); break;
                case 2: y = PopulateQuestsTab(y); break;
                case 3: y = PopulateUnlocksTab(y); break;
            }

            _scrollContent.sizeDelta = new Vector2(0f, Mathf.Max(300f, Mathf.Abs(y) + 18f));
        }

        private float PopulateRegionsTab(float y)
        {
            var unlockMgr = UnlockManager.Instance;
            int curLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (unlockMgr == null) return y;

            float rowH = 148f;
            float gap = 12f;
            var regions = unlockMgr.AllRegions;

            for (int i = 0; i < regions.Count; i++)
            {
                RegionData r = regions[i];
                if (r == null) continue;

                RegionLockVisualState st = unlockMgr.GetRegionVisualState(r);
                bool isActive = unlockMgr.ActiveRegionId == r.regionId;
                int rem = Mathf.Max(0, r.requiredLevel - curLvl);

                Color cardBg = st == RegionLockVisualState.Open
                    ? (isActive ? new Color(0.86f, 0.98f, 0.94f, 0.98f) : Color.white)
                    : (st == RegionLockVisualState.ComingSoon ? new Color(0.99f, 0.96f, 0.88f, 0.98f) : new Color(0.89f, 0.91f, 0.95f, 0.95f));

                string sub = st == RegionLockVisualState.Open
                    ? $"{r.subtitleTR}  •  {r.incomeBonusMultiplier:0.00}x Gelir"
                    : (st == RegionLockVisualState.ComingSoon
                        ? $"Yakında Açılacak • Sv.{r.requiredLevel} ({rem} seviye kaldı)"
                        : $"Kilitli (İnşaat Halinde) • Sv.{r.requiredLevel} Gerekli");

                string btnText = isActive
                    ? "AKTİF\nBÖLGE"
                    : (st == RegionLockVisualState.Open ? "İNCELE\n& SEÇ" : $"🔒 Sv.{r.requiredLevel}\nDETAY");
                Color btnCol = isActive
                    ? UIPalette.Success
                    : (st == RegionLockVisualState.Open ? UIPalette.Primary : (st == RegionLockVisualState.ComingSoon ? UIPalette.Secondary : UIPalette.SlateInactive));

                RegionData captured = r;
                AddListCard(y, rowH, cardBg, $"{r.iconLabel}  {r.regionNameTR}", sub, btnText, btnCol, () => OpenRegionDetail(captured));
                y -= (rowH + gap);
            }
            return y;
        }

        private float PopulateBusinessesTab(float y)
        {
            var bizMgr = BusinessManager.Instance;
            if (bizMgr == null) return y;

            float rowH = 158f;
            float gap = 12f;
            var list = bizMgr.AllBusinesses;

            for (int i = 0; i < list.Count; i++)
            {
                BusinessData b = list[i];
                if (b == null) continue;

                bool lvlOpen = bizMgr.IsBusinessLevelUnlocked(b);
                bool owned = bizMgr.IsBusinessOwned(b.businessId);
                int lvl = bizMgr.GetBusinessLevel(b.businessId);

                Color cardBg = owned ? new Color(0.90f, 0.98f, 0.93f, 0.98f) : (lvlOpen ? Color.white : new Color(0.90f, 0.92f, 0.95f, 0.95f));
                string title = owned ? $"{b.businessNameTR}  (Sv.{lvl}/{b.maxLevel})" : $"{b.businessNameTR}  (Gerekli: Sv.{b.requiredLevel})";
                string sub = owned
                    ? $"{b.benefitSummaryTR} • Aktif Katkı: +%{Mathf.RoundToInt(lvl * b.incomeBonusPerLevel * 100f)}"
                    : b.benefitSummaryTR;

                bool canAct;
                string btnLbl;
                if (!owned) canAct = bizMgr.CanPurchaseBusiness(b, out btnLbl);
                else canAct = bizMgr.CanUpgradeBusiness(b, out btnLbl);

                Color btnCol = canAct ? (owned ? UIPalette.Primary : UIPalette.Secondary) : UIPalette.Disabled;
                string capturedId = b.businessId;
                bool capturedOwned = owned;

                AddListCard(y, rowH, cardBg, title, sub, btnLbl, btnCol, () =>
                {
                    if (capturedOwned)
                    {
                        if (bizMgr.TryUpgradeBusiness(capturedId)) { RefreshNativeHub(); return; }
                        double upCost = bizMgr.GetUpgradeCost(b);
                        bool isMax = lvl >= b.maxLevel;
                        ActionFeedbackManager.ShowBlockedFeedback(
                            ActionRequirementChecker.CheckGenericMoneyOrLevel(b.businessNameTR, isMax, 0, upCost));
                    }
                    else
                    {
                        if (bizMgr.TryPurchaseBusiness(capturedId)) { RefreshNativeHub(); return; }
                        ActionFeedbackManager.ShowBlockedFeedback(
                            ActionRequirementChecker.CheckGenericMoneyOrLevel(b.businessNameTR, false, b.requiredLevel, b.purchaseCost));
                    }
                });
                y -= (rowH + gap);
            }
            return y;
        }

        private float PopulateQuestsTab(float y)
        {
            var unlockMgr = UnlockManager.Instance;
            var questMgr = RegionQuestManager.Instance;
            if (unlockMgr == null || questMgr == null) return y;

            float rowH = 164f;
            float gap = 12f;
            var regions = unlockMgr.AllRegions;

            for (int rIdx = 0; rIdx < regions.Count; rIdx++)
            {
                RegionData r = regions[rIdx];
                if (r == null) continue;
                var quests = questMgr.GetQuestsForRegion(r.regionId);
                if (quests.Count == 0) continue;

                bool open = unlockMgr.IsRegionUnlocked(r.regionId);
                for (int qIdx = 0; qIdx < quests.Count; qIdx++)
                {
                    RegionQuestData q = quests[qIdx];
                    bool claimed = questMgr.IsClaimed(q.questId);
                    bool canClaim = open && questMgr.CanClaim(q);
                    double cur = questMgr.GetCurrentProgressValue(q);

                    Color cardBg = canClaim
                        ? new Color(0.86f, 0.98f, 0.90f, 0.98f)
                        : (claimed ? new Color(0.93f, 0.95f, 0.97f, 0.92f) : (open ? Color.white : new Color(0.89f, 0.91f, 0.94f, 0.92f)));

                    string title = open ? $"[{r.regionNameTR}] {q.titleTR}" : $"[🔒 Sv.{r.requiredLevel}] {q.titleTR}";
                    string gemNote = q.gemReward > 0 ? $", +{q.gemReward} Elmas" : "";
                    string sub = $"{q.descriptionTR} ({Mathf.Min((float)cur, (float)q.targetValue):N0}/{q.targetValue:N0}) • +₺{q.cashReward:N0}, +{q.xpReward} XP{gemNote}";
                    string btnTxt = claimed ? "ALINDI" : (canClaim ? "ÖDÜLÜ\nAL!" : (open ? "DEVAM" : "KİLİTLİ"));
                    Color btnCol = canClaim ? UIPalette.Success : (claimed ? UIPalette.Disabled : UIPalette.SlateInactive);

                    string capturedQ = q.questId;
                    AddListCard(y, rowH, cardBg, title, sub, btnTxt, btnCol, () =>
                    {
                        if (questMgr.TryClaimQuest(capturedQ))
                        {
                            RefreshNativeHub();
                        }
                        else if (!open)
                        {
                            UIManager.Instance?.ShowToast($"Bu görev için {r.regionNameTR} (Sv.{r.requiredLevel}) açılmalı!", isWarning: true);
                        }
                        else if (!claimed)
                        {
                            UIManager.Instance?.ShowToast("Görev henüz tamamlanmadı!", isWarning: true);
                        }
                    });
                    y -= (rowH + gap);
                }
            }
            return y;
        }

        private float PopulateUnlocksTab(float y)
        {
            var unlockMgr = UnlockManager.Instance;
            int curLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (unlockMgr == null) return y;

            float rowH = 128f;
            float gap = 10f;
            var feats = unlockMgr.AllFeatures;

            for (int i = 0; i < feats.Count; i++)
            {
                var f = feats[i];
                if (f == null) continue;
                bool open = curLvl >= f.requiredLevel;
                Color bg = open ? new Color(0.90f, 0.98f, 0.93f, 0.98f) : new Color(0.90f, 0.92f, 0.95f, 0.95f);
                AddListCard(y, rowH, bg, f.titleTR, f.descriptionTR, open ? $"Sv.{f.requiredLevel}\nAÇIK" : $"🔒 Sv.{f.requiredLevel}",
                    open ? UIPalette.Success : UIPalette.SlateInactive, null);
                y -= (rowH + gap);
            }
            return y;
        }

        private void AddListCard(float yTop, float height, Color bgColor, string title, string subtitle, string btnText, Color btnColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("MapRowCard");
            go.transform.SetParent(_scrollContent, false);
            _dynamicRows.Add(go);

            Image bg = go.AddComponent<Image>();
            bg.color = bgColor;
            if (_cardSprite != null) { bg.sprite = _cardSprite; bg.type = Image.Type.Sliced; }

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.015f, 1f);
            rt.anchorMax = new Vector2(0.985f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yTop);
            rt.sizeDelta = new Vector2(0f, height);

            UIStyleHelper.CreateLabel(go.transform, "Title", title, 18, 24, UIPalette.TextDark, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.54f), new Vector2(0.68f, 0.94f));
            UIStyleHelper.CreateLabel(go.transform, "Sub", subtitle, 15, 20, UIPalette.TextBody, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.06f), new Vector2(0.68f, 0.52f));

            Button btn = UIStyleHelper.CreateButton(go.transform, "Btn", btnText, btnColor, _cardSprite,
                new Vector2(0.70f, 0.12f), new Vector2(0.975f, 0.88f), out _, UITypography.ButtonMin, UITypography.ButtonMax);
            if (onClick != null) btn.onClick.AddListener(onClick);
            else btn.interactable = false;
        }

        private void OpenRegionDetail(RegionData r)
        {
            if (r == null || _regionDetailRoot == null) return;
            AudioManager.Instance?.PlayClick();
            _detailRegionId = r.regionId;

            int curLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            bool isOpen = UnlockManager.Instance != null && UnlockManager.Instance.IsRegionUnlocked(r.regionId);
            bool isActive = UnlockManager.Instance != null && UnlockManager.Instance.ActiveRegionId == r.regionId;
            int rem = Mathf.Max(0, r.requiredLevel - curLvl);

            if (_detailHeaderBg != null) _detailHeaderBg.color = isOpen ? r.themeColor : UIPalette.SlateInactive;
            if (_detailTitle != null) _detailTitle.text = r.regionNameTR;
            if (_detailSub != null) _detailSub.text = r.subtitleTR;
            if (_detailStats != null)
            {
                _detailStats.text = isOpen
                    ? $"Durum: AÇIK  •  Seviye: Sv.{curLvl}/{r.requiredLevel}  •  Gelir: {r.incomeBonusMultiplier:0.00}x"
                    : $"Durum: KİLİTLİ  •  Gerekli: Sv.{r.requiredLevel}  •  Kalan: {rem} Seviye";
            }

            if (_detailBody != null)
            {
                _detailBody.text =
                    $"<b>İçerik:</b>\n{r.contentSummaryTR}\n\n" +
                    $"<b>Açılma Ödülü & Katkı:</b>\n{r.unlockRewardSummaryTR}";
            }

            if (_detailActionBtn != null && _detailActionLabel != null)
            {
                _detailActionBtn.gameObject.SetActive(isOpen && !isActive);
                _detailActionLabel.text = "BÖLGEYE GEÇ >";
            }

            _regionDetailRoot.transform.SetAsLastSibling();
            _regionDetailRoot.SetActive(true);
        }

        private void HandleDetailActionClicked()
        {
            if (string.IsNullOrEmpty(_detailRegionId) || UnlockManager.Instance == null) return;
            if (UnlockManager.Instance.TrySelectActiveRegion(_detailRegionId))
            {
                AudioManager.Instance?.PlayUpgrade();
                SaveManager.Instance?.SaveGame();
                RegionData r = UnlockManager.Instance.GetRegionById(_detailRegionId);
                UIManager.Instance?.ShowToast($"Aktif bölge değiştirildi: {r?.regionNameTR}", isWarning: false);
                _regionDetailRoot.SetActive(false);
                RefreshNativeHub();
            }
        }
    }
}
