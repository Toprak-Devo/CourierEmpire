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
        private RectTransform _lvlUpCardRt;
        private RectTransform _lvlUpBadgeRt;
        private CanvasGroup _lvlUpRewardGroup;
        private Text _lvlUpTransition;
        private Text _lvlUpFromSub;
        private Text _lvlUpRank;
        private Text _lvlUpRewards;
        private Text _lvlUpUnlocks;
        private readonly List<Image> _lvlUpConfetti = new List<Image>(16);
        private Coroutine _lvlUpAnimRoutine;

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

        public bool IsMapOpen => _nativeModalRoot != null && _nativeModalRoot.activeSelf;

        public void OpenMap(int initialTab = 0)
        {
            if (ProgressionUIController.Instance != null && ProgressionUIController.Instance.IsAnyOverlayOpen)
            {
                ProgressionUIController.Instance.CloseHub();
            }

            if (!_nativeBuilt) BuildNativeMapHub();
            if (_nativeModalRoot == null) return;

            AudioManager.Instance?.PlayClick();
            _activeTab = Mathf.Clamp(initialTab, 0, 2);
            RefreshNativeHub();
            _nativeModalRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_nativeModalRoot, 0.16f);
            UIManager.Instance?.SetMapNavActive(true);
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
            UIManager.Instance?.SetMapNavActive(false);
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

            UIThemeConfig theme = UITheme.Current;
            Sprite roundSpr = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : _cardSprite;
            Sprite pillSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : _cardSprite;

            Image sheet = UIStyleHelper.CreatePanel(
                root.transform, "MapSheet", theme.backdropColor, null,
                new Vector2(0f, 0.088f), new Vector2(1f, 1f), true);
            sheet.type = Image.Type.Simple;
            sheet.color = new Color(0.055f, 0.122f, 0.184f, 1f); // #0E1F2F tam ekran opak zemin
            sheet.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.BackdropBg, theme, false);

            // Ust Oyuncu Level & Unvan Basligi (Ortak UIThemeConfig CardBg stili)
            Image header = UIStyleHelper.CreatePanel(
                sheet.transform, "HeaderCard", theme.glassCardBg, roundSpr,
                new Vector2(0.03f, 0.894f), new Vector2(0.97f, 0.980f), false);
            header.type = Image.Type.Sliced;
            Outline hdrOl = header.gameObject.AddComponent<Outline>();
            hdrOl.effectColor = theme.glassBorder;
            hdrOl.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(header.gameObject, -4f);
            header.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.CardBg, theme, true);

            Image lvlCircle = UIStyleHelper.CreatePanel(
                header.transform, "LvlCircle", theme.goldBadge, pillSpr,
                new Vector2(0.022f, 0.14f), new Vector2(0.150f, 0.86f), false);
            lvlCircle.type = Image.Type.Sliced;
            lvlCircle.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.GoldBadge, theme, false);
            _txtHeaderLvl = UIStyleHelper.CreateLabel(
                lvlCircle.transform, "LvlNum", "Sv.1", 16, 22,
                new Color(0.08f, 0.10f, 0.16f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));

            _txtHeaderRank = UIStyleHelper.CreateLabel(
                header.transform, "RankTxt", "Yeni Kurulmuş Şirket", 16, 22,
                theme.glassTitleText, TextAnchor.MiddleLeft,
                new Vector2(0.17f, 0.54f), new Vector2(0.84f, 0.94f));
            _txtHeaderRank.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.TitleText, theme, false);

            _txtHeaderXp = UIStyleHelper.CreateLabel(
                header.transform, "XpTxt", "0 / 220 XP", 12, 16,
                theme.glassSubtitleText, TextAnchor.MiddleLeft,
                new Vector2(0.17f, 0.26f), new Vector2(0.84f, 0.54f));
            _txtHeaderXp.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.SubtitleText, theme, false);

            Image xpTrack = UIStyleHelper.CreatePanel(
                header.transform, "XpTrack", theme.pillBg, pillSpr,
                new Vector2(0.17f, 0.10f), new Vector2(0.83f, 0.23f), false);
            xpTrack.type = Image.Type.Sliced;
            xpTrack.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.PillBg, theme, false);
            _xpFill = UIStyleHelper.CreatePanel(
                xpTrack.transform, "XpFill", theme.secondaryBlue, pillSpr,
                Vector2.zero, new Vector2(0.15f, 1f), false);
            _xpFill.type = Image.Type.Sliced;
            _xpFill.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.SecondaryBtn, theme, false);

            Button btnClose = UIStyleHelper.CreateIconButton(
                header.transform, "Btn_Close", theme.closeRed, pillSpr, _closeSprite,
                new Vector2(0.868f, 0.16f), new Vector2(0.975f, 0.84f), 0.25f);
            btnClose.transform.SetAsLastSibling();
            Image closeBg = btnClose.GetComponent<Image>();
            if (closeBg != null) closeBg.raycastTarget = true;
            btnClose.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.CloseBtn, theme, false);
            btnClose.onClick.RemoveAllListeners();
            btnClose.onClick.AddListener(CloseMap);

            // 3 Sekme Cubugu (Kilitler kaldirildi, net basliklar)
            string[] tabTitles = { "BÖLGELER", "İŞLETME", "GÖREV" };
            for (int i = 0; i < 3; i++)
            {
                int capturedTab = i;
                float x0 = 0.03f + i * 0.318f;
                float x1 = x0 + 0.304f;
                _tabButtons[i] = UIStyleHelper.CreateButton(
                    sheet.transform, $"Tab_{i}", tabTitles[i],
                    i == 0 ? theme.secondaryBlue : theme.lockedCardBg, roundSpr,
                    new Vector2(x0, 0.822f), new Vector2(x1, 0.880f), out _tabLabels[i], 15, 21);
                _tabBgs[i] = _tabButtons[i].GetComponent<Image>();
                _tabButtons[i].onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _activeTab = capturedTab;
                    RefreshNativeHub();
                });
            }

            // Ozet Seridi (Ortak PillBg temasi)
            Image sumL = UIStyleHelper.CreatePanel(
                sheet.transform, "SumLeft", theme.pillBg, pillSpr,
                new Vector2(0.03f, 0.758f), new Vector2(0.97f, 0.810f), false);
            sumL.type = Image.Type.Sliced;
            Outline sumOl = sumL.gameObject.AddComponent<Outline>();
            sumOl.effectColor = theme.glassBorder;
            sumOl.effectDistance = new Vector2(1f, -1f);
            sumL.gameObject.AddComponent<UIThemedElement>().Configure(UIElementThemeRole.PillBg, theme, true);
            _txtSummaryLeft = UIStyleHelper.CreateLabel(
                sumL.transform, "Txt", "", UITypography.BodyMin, UITypography.BodyMax, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));

            Image sumR = UIStyleHelper.CreatePanel(
                sheet.transform, "SumRight", ModernPalette.CardWhite, _cardSprite,
                new Vector2(0.51f, 0.758f), new Vector2(0.97f, 0.810f), false);
            sumR.gameObject.SetActive(false);
            _txtSummaryRight = UIStyleHelper.CreateLabel(
                sumR.transform, "Txt", "", UITypography.BodyMin, UITypography.BodyMax, new Color(0.627f, 0.878f, 0.937f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));

            // Kaydirilabilir liste alani (genisletildi)
            _scrollContent = UIStyleHelper.CreateScrollView(
                sheet.transform, "Map_ScrollView",
                new Vector2(0.03f, 0.025f), new Vector2(0.97f, 0.748f),
                new Color(0f, 0f, 0f, 0f));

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
                root.transform, "LvlScrim", new Color(0.02f, 0.05f, 0.11f, 0.84f), null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrimClose.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(CloseNativeLevelUpModal);

            UIThemeConfig t = UITheme.Current;
            // Hafif konfeti partikul katmani (kartin arkasinda, kucuk temiz noktalar)
            Transform confettiLayer = new GameObject("ConfettiLayer", typeof(RectTransform)).transform;
            confettiLayer.SetParent(root.transform, false);
            UIStyleHelper.SetAnchors(confettiLayer as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            Color[] palette =
            {
                t.goldBadge,
                t.secondaryBlue,
                t.primaryGreen,
                new Color(0.40f, 0.91f, 1f, 1f),
                new Color(0.96f, 0.45f, 0.65f, 1f)
            };
            Sprite dotSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : _cardSprite;
            _lvlUpConfetti.Clear();
            for (int i = 0; i < 14; i++)
            {
                GameObject pGo = new GameObject($"Confetti_{i}", typeof(RectTransform), typeof(Image));
                pGo.transform.SetParent(confettiLayer, false);
                RectTransform pRt = pGo.GetComponent<RectTransform>();
                pRt.sizeDelta = new Vector2(i % 2 == 0 ? 12f : 9f, i % 3 == 0 ? 9f : 12f);
                Image pImg = pGo.GetComponent<Image>();
                pImg.sprite = dotSpr;
                pImg.color = palette[i % palette.Length];
                pImg.raycastTarget = false;
                pGo.SetActive(false);
                _lvlUpConfetti.Add(pImg);
            }

            Sprite roundSpr = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : _cardSprite;
            Sprite pillSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : _cardSprite;

            // Kompakt, koyu lacivert-petrol MainUITheme seviye atlama modali
            Image card = UIStyleHelper.CreatePanel(
                root.transform, "LvlCard", t.backdropColor, roundSpr,
                new Vector2(0.08f, 0.29f), new Vector2(0.92f, 0.71f), true);
            card.type = Image.Type.Sliced;
            card.pixelsPerUnitMultiplier = 1f;
            Outline cardOut = card.gameObject.AddComponent<Outline>();
            cardOut.effectColor = new Color(0.965f, 0.725f, 0.231f, 0.65f); // ince altin cerceve
            cardOut.effectDistance = new Vector2(1.8f, -1.8f);
            ModernUIKit.AddSoftShadow(card.gameObject, -6f);
            _lvlUpCardRt = card.GetComponent<RectTransform>();

            // Modern koyu petrol ust baslik + altin kupa rozeti
            Image ribbon = UIStyleHelper.CreatePanel(
                card.transform, "Ribbon", new Color(0.078f, 0.157f, 0.231f, 1f), roundSpr,
                new Vector2(0.03f, 0.79f), new Vector2(0.97f, 0.96f), false);
            ribbon.type = Image.Type.Sliced;
            ribbon.pixelsPerUnitMultiplier = 1f;
            Image trophyChip = UIStyleHelper.CreatePanel(
                ribbon.transform, "TrophyChip", t.goldBadge, roundSpr,
                new Vector2(0.035f, 0.16f), new Vector2(0.165f, 0.84f), false);
            trophyChip.type = Image.Type.Sliced;
            UIKenneyIcons.PlaceIcon(trophyChip.transform, "trophy", Color.white,
                new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f), "TrophyIco");
            UIStyleHelper.CreateLabel(
                ribbon.transform, "Kicker", "TEBRİKLER! SEVİYE ATLADIN", 16, 22, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.18f, 0.08f), new Vector2(0.96f, 0.92f), UIFontWeight.Bold);

            // Kompakt, yuvarlak altin + mavi yeni seviye rozeti
            Image badgeOuter = UIStyleHelper.CreatePanel(
                card.transform, "LevelBadgeOuter", t.goldBadge, pillSpr,
                new Vector2(0.35f, 0.565f), new Vector2(0.65f, 0.755f), false);
            badgeOuter.type = Image.Type.Sliced;
            ModernUIKit.AddSoftShadow(badgeOuter.gameObject, -3f);
            _lvlUpBadgeRt = badgeOuter.GetComponent<RectTransform>();
            Image badgeInner = UIStyleHelper.CreatePanel(
                badgeOuter.transform, "LevelBadgeInner", t.secondaryBlue, pillSpr,
                new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), false);
            badgeInner.type = Image.Type.Sliced;
            _lvlUpTransition = UIStyleHelper.CreateLabel(
                badgeInner.transform, "HeroNum", "5", 30, 44, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.92f), UIFontWeight.Bold);
            _lvlUpFromSub = UIStyleHelper.CreateLabel(
                badgeInner.transform, "FromSub", "Sv.4 → Sv.5", 10, 13, new Color(0.89f, 0.95f, 1f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.28f), UIFontWeight.SemiBold);

            // Odul & Unvan kutusu (koyu #1A2F42 + #4A7491 border, yuksek kontrast)
            GameObject rewardArea = new GameObject("RewardRevealGroup", typeof(RectTransform), typeof(CanvasGroup));
            rewardArea.transform.SetParent(card.transform, false);
            UIStyleHelper.SetAnchors(rewardArea.GetComponent<RectTransform>(), new Vector2(0.05f, 0.19f), new Vector2(0.95f, 0.545f));
            _lvlUpRewardGroup = rewardArea.GetComponent<CanvasGroup>();

            Image rewardBox = UIStyleHelper.CreatePanel(
                rewardArea.transform, "RewardCard", t.glassCardBg, roundSpr,
                new Vector2(0f, 0.44f), new Vector2(1f, 0.96f), false);
            rewardBox.type = Image.Type.Sliced;
            Outline rbOut = rewardBox.gameObject.AddComponent<Outline>();
            rbOut.effectColor = t.glassBorder;
            rbOut.effectDistance = new Vector2(1.1f, -1.1f);
            _lvlUpRank = UIStyleHelper.CreateLabel(
                rewardBox.transform, "Rank", "", 13, 18, new Color(0.40f, 0.91f, 1f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);
            _lvlUpRewards = UIStyleHelper.CreateLabel(
                rewardBox.transform, "Rewards", "", 14, 20, t.goldBadge, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.50f), UIFontWeight.Bold);

            _lvlUpUnlocks = UIStyleHelper.CreateLabel(
                rewardArea.transform, "Unlocks", "", 13, 17, new Color(0.847f, 0.910f, 0.961f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.40f), UIFontWeight.SemiBold);

            Button btnOk = ModernUIKit.CreateModernButton(
                card.transform, "Btn_ClaimLvl", "HARİKA!", ModernButtonVariant.Repair,
                new Vector2(0.14f, 0.045f), new Vector2(0.86f, 0.160f), out Text okLbl, "trophy", true, 16, 22);
            Image okImg = btnOk.GetComponent<Image>();
            if (okImg != null)
            {
                okImg.sprite = pillSpr;
                okImg.type = Image.Type.Sliced;
                okImg.pixelsPerUnitMultiplier = 1f;
                okImg.color = t.primaryGreen;
            }
            if (okLbl != null) okLbl.color = Color.white;
            btnOk.onClick.AddListener(CloseNativeLevelUpModal);

            _lvlUpRoot = root.gameObject;
            _lvlUpRoot.SetActive(false);
        }

        private void CloseNativeLevelUpModal()
        {
            AudioManager.Instance?.PlayCoin();
            if (_lvlUpAnimRoutine != null) { StopCoroutine(_lvlUpAnimRoutine); _lvlUpAnimRoutine = null; }
            for (int i = 0; i < _lvlUpConfetti.Count; i++)
                if (_lvlUpConfetti[i] != null) _lvlUpConfetti[i].gameObject.SetActive(false);
            if (_lvlUpRoot != null) UISmoothAnimator.Close(_lvlUpRoot, 0.14f);
        }

        private void ShowNativeLevelUpModal(LevelUpEventArgs args)
        {
            if (args == null) return;
            if (!_nativeBuilt) BuildNativeMapHub();
            if (_lvlUpRoot == null) return;
            AudioManager.Instance?.PlayApplause();

            if (_lvlUpTransition != null) _lvlUpTransition.text = args.NewLevel.ToString();
            if (_lvlUpFromSub != null) _lvlUpFromSub.text = $"Sv.{args.OldLevel}'ten yükseldi";
            if (_lvlUpRank != null && args.NewRank != null)
            {
                _lvlUpRank.text = args.RankPromoted
                    ? $"YENİ UNVAN: {args.NewRank.titleTR}!"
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
                        lines.Add($"• Yeni Bölge: {args.NewlyUnlockedRegions[i].regionNameTR}");
                }
                if (args.NewlyUnlockedFeatures != null)
                {
                    for (int i = 0; i < args.NewlyUnlockedFeatures.Count; i++)
                        lines.Add($"• Yeni Özellik: {args.NewlyUnlockedFeatures[i].titleTR}");
                }
                _lvlUpUnlocks.text = lines.Count > 0 ? string.Join("\n", lines) : "Yeni seviye bonusu hesabına eklendi!";
            }

            _lvlUpRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_lvlUpRoot, 0.18f);

            if (_lvlUpAnimRoutine != null) StopCoroutine(_lvlUpAnimRoutine);
            _lvlUpAnimRoutine = StartCoroutine(PlayLevelUpCelebrationSequence());
        }

        private System.Collections.IEnumerator PlayLevelUpCelebrationSequence()
        {
            if (_lvlUpBadgeRt != null) _lvlUpBadgeRt.localScale = Vector3.one * 0.65f;
            if (_lvlUpRewardGroup != null) _lvlUpRewardGroup.alpha = 0f;

            // Konfeti baslangic vektorleri
            Vector2[] dirs = new Vector2[_lvlUpConfetti.Count];
            float[] speeds = new float[_lvlUpConfetti.Count];
            for (int i = 0; i < _lvlUpConfetti.Count; i++)
            {
                float angle = (i / (float)_lvlUpConfetti.Count) * Mathf.PI * 2f + 0.25f;
                dirs[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.85f + 0.25f).normalized;
                speeds[i] = 280f + (i % 4) * 95f;
                if (_lvlUpConfetti[i] != null)
                {
                    _lvlUpConfetti[i].rectTransform.anchoredPosition = Vector2.zero;
                    _lvlUpConfetti[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 28f);
                    Color c = _lvlUpConfetti[i].color;
                    c.a = 1f;
                    _lvlUpConfetti[i].color = c;
                    _lvlUpConfetti[i].gameObject.SetActive(true);
                }
            }

            float elapsed = 0f;
            const float totalDur = 0.95f;
            while (elapsed < totalDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / totalDur);

                // Seviye kapsulu punch-bounce (0 -> 0.35 sn)
                if (_lvlUpBadgeRt != null)
                {
                    float bt = Mathf.Clamp01(elapsed / 0.35f);
                    float inv = 1f - bt;
                    float scale = bt < 0.7f
                        ? Mathf.Lerp(0.65f, 1.12f, 1f - inv * inv)
                        : Mathf.Lerp(1.12f, 1.0f, (bt - 0.7f) / 0.3f);
                    _lvlUpBadgeRt.localScale = Vector3.one * scale;
                }

                // Odul alani gecikmeli yumusak gorunum (0.14 -> 0.44 sn)
                if (_lvlUpRewardGroup != null)
                {
                    float rt = Mathf.Clamp01((elapsed - 0.14f) / 0.30f);
                    _lvlUpRewardGroup.alpha = 1f - (1f - rt) * (1f - rt);
                }

                // Konfeti dagilma + yercekimi + yumusak kaybolma
                for (int i = 0; i < _lvlUpConfetti.Count; i++)
                {
                    var img = _lvlUpConfetti[i];
                    if (img == null) continue;
                    float ease = 1f - Mathf.Pow(1f - t, 2.2f);
                    Vector2 pos = dirs[i] * (speeds[i] * ease) + new Vector2(0f, -140f * t * t);
                    img.rectTransform.anchoredPosition = pos;
                    img.rectTransform.Rotate(0f, 0f, (i % 2 == 0 ? 180f : -180f) * Time.unscaledDeltaTime);
                    Color c = img.color;
                    c.a = t < 0.55f ? 1f : 1f - ((t - 0.55f) / 0.45f);
                    img.color = c;
                }

                yield return null;
            }

            if (_lvlUpBadgeRt != null) _lvlUpBadgeRt.localScale = Vector3.one;
            if (_lvlUpRewardGroup != null) _lvlUpRewardGroup.alpha = 1f;
            for (int i = 0; i < _lvlUpConfetti.Count; i++)
                if (_lvlUpConfetti[i] != null) _lvlUpConfetti[i].gameObject.SetActive(false);
            _lvlUpAnimRoutine = null;
        }

        private void ClearDynamicRows()
        {
            for (int i = 0; i < _dynamicRows.Count; i++)
            {
                if (_dynamicRows[i] != null) Destroy(_dynamicRows[i]);
            }
            _dynamicRows.Clear();

            // Guvenlik: _dynamicRows disinda kalmis cocuk varsa tamamen temizle
            if (_scrollContent != null)
            {
                for (int i = _scrollContent.childCount - 1; i >= 0; i--)
                {
                    Transform ch = _scrollContent.GetChild(i);
                    if (ch != null) Destroy(ch.gameObject);
                }
            }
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

            for (int i = 0; i < 3; i++)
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
                    _txtSummaryRight.text = "";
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
                int rem = Mathf.Max(0, r.requiredLevel - curLvl);
                var regMgr = Regions.RegionManager.Instance;
                bool isStarter = r.requiredLevel <= 1;
                double regionCost = isStarter ? 0 : System.Math.Round((45000 + r.requiredLevel * r.requiredLevel * 2200.0) / 5000.0) * 5000.0;
                Regions.DeliveryRegionData regEntry = null;
                if (regMgr != null)
                {
                    regEntry = regMgr.EnsureRegionEntry(
                        r.regionId,
                        r.regionNameTR,
                        isStarter ? 1 : Mathf.Clamp(r.requiredLevel / 5 + 1, 2, 5),
                        regionCost,
                        Mathf.Max(1.05f, r.incomeBonusMultiplier),
                        isStarter);
                }
                // Seviye dolunca OTOMATIK kurulmaz; yalnizca ucretini odeyip satin alininca acilir!
                bool isPurchased = isStarter || (regEntry != null && regEntry.isUnlocked);

                int companyVehCount = 0;
                var fleet = Vehicles.FleetManager.Instance;
                if (fleet != null && fleet.OwnedVehicles != null)
                {
                    for (int v = 0; v < fleet.OwnedVehicles.Count; v++)
                    {
                        var unit = fleet.OwnedVehicles[v];
                        if (unit == null) continue;
                        string cid = string.IsNullOrEmpty(unit.regionCompanyId) ? "reg_kucuk_mahalle" : unit.regionCompanyId;
                        if (cid == r.regionId) companyVehCount++;
                    }
                }

                Color cardBg = isPurchased
                    ? new Color(0.106f, 0.270f, 0.365f, 0.98f)
                    : ModernPalette.HeaderNavy;

                string sub = isPurchased
                    ? $"{r.subtitleTR}  •  {r.incomeBonusMultiplier:0.00}x Gelir  •  {companyVehCount} Araç"
                    : $"{r.subtitleTR}  •  {r.incomeBonusMultiplier:0.00}x Gelir";

                string btnText;
                Color btnCol;
                if (isPurchased)
                {
                    btnText = "KURULDU";
                    btnCol = UIPalette.Success;
                }
                else if (regEntry != null && regMgr.CanUnlockRegion(regEntry, out string lockReason))
                {
                    btnText = $"SATIN AL\n₺{regEntry.unlockCost:N0}";
                    btnCol = ModernPalette.AmberGold;
                }
                else if (regEntry != null)
                {
                    regMgr.CanUnlockRegion(regEntry, out string reason);
                    btnText = string.IsNullOrEmpty(reason) ? $"🔒 Sv.{r.requiredLevel}" : reason;
                    btnCol = UIPalette.SlateInactive;
                }
                else
                {
                    btnText = $"🔒 Sv.{r.requiredLevel}\n({rem} Lv)";
                    btnCol = UIPalette.SlateInactive;
                }

                RegionData captured = r;
                var capturedEntry = regEntry;
                AddListCard(y, rowH, cardBg, $"{r.iconLabel}  {r.regionNameTR} Lojistik", sub, btnText, btnCol, () =>
                {
                    if (isPurchased)
                    {
                        UIManager.Instance?.ShowToast($"{captured.regionNameTR} Lojistik şirketi zaten kurulu.", isWarning: false);
                        return;
                    }
                    if (regMgr != null && capturedEntry != null && regMgr.TryUnlockRegion(capturedEntry.regionId))
                    {
                        AudioManager.Instance?.PlayApplause();
                        SaveManager.Instance?.SaveGame();
                        RefreshNativeHub();
                        UIManager.Instance?.RefreshAllUI();
                        UIManager.Instance?.ShowToast($"{captured.regionNameTR} Lojistik şirketi kuruldu!", isWarning: false);
                    }
                    else
                    {
                        string msg = (regMgr != null && capturedEntry != null && !regMgr.CanUnlockRegion(capturedEntry, out string lr))
                            ? lr
                            : $"Sv.{captured.requiredLevel} gerekli.";
                        UIManager.Instance?.ShowToast(msg, isWarning: true);
                    }
                });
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

                Color cardBg = owned ? new Color(0.110f, 0.340f, 0.320f, 0.98f) : (lvlOpen ? ModernPalette.CardWhite : ModernPalette.HeaderNavy);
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
                        if (bizMgr.TryUpgradeBusiness(capturedId))
                        {
                            int newLvl = bizMgr.GetBusinessLevel(capturedId);
                            UIManager.Instance?.ShowToast($"{b.businessNameTR} yükseltildi! (Sv.{newLvl})", isWarning: false);
                            CloseMap();
                            FocusAndAnimateBusinessInWorld(capturedId);
                        }
                    }
                    else
                    {
                        if (bizMgr.TryPurchaseBusiness(capturedId))
                        {
                            UIManager.Instance?.ShowToast($"{b.businessNameTR} kuruldu!", isWarning: false);
                            CloseMap();
                            FocusAndAnimateBusinessInWorld(capturedId);
                        }
                    }
                }, buttonInteractable: canAct);
                y -= (rowH + gap);
            }
            return y;
        }

        public static void FocusAndAnimateBusinessInWorld(string businessId)
        {
            CourierEmpire.World.BuildingStageSource? targetSource = businessId switch
            {
                "biz_vehicle_gallery" => CourierEmpire.World.BuildingStageSource.AutoGallery,
                "biz_repair_shop"     => CourierEmpire.World.BuildingStageSource.Workshop,
                "biz_car_wash"        => CourierEmpire.World.BuildingStageSource.CarWash,
                "biz_depot"           => CourierEmpire.World.BuildingStageSource.Depot,
                "biz_fuel_station"    => CourierEmpire.World.BuildingStageSource.FuelStation,
                "biz_city_hq"         => CourierEmpire.World.BuildingStageSource.CityHQ,
                _                     => null
            };

            if (targetSource.HasValue)
            {
                var controllers = FindObjectsByType<CourierEmpire.World.BuildingVisualStageController>();
                for (int i = 0; i < controllers.Length; i++)
                {
                    var ctrl = controllers[i];
                    if (ctrl != null && ctrl.SourceType == targetSource.Value)
                    {
                        Vector3 pos = ctrl.GroundCenter;
                        CourierEmpire.Core.IsometricCameraController.Instance?.FocusAndZoomOnWorldPoint(pos, 12.5f, 5.2f);
                        CourierEmpire.World.BuildingConstructionFX.PlayUpgradeTransition(null, ctrl.gameObject, pos, 1f);
                        return;
                    }
                }
            }

            string[] exactNames = businessId switch
            {
                "biz_vehicle_gallery" => new[] { "AutoGallery_CustomModel", "VehicleGallery" },
                "biz_repair_shop"     => new[] { "Workshop_CustomModel", "RepairShop" },
                "biz_car_wash"        => new[] { "CarWash_CustomModel", "CarWash" },
                "biz_depot"           => new[] { "Main_Warehouse", "Warehouse_Building" },
                "biz_fuel_station"    => new[] { "FuelStation_CustomModel", "FuelStation" },
                "biz_city_hq"         => new[] { "CityHQ_CustomModel", "CityHQ" },
                _                     => System.Array.Empty<string>()
            };

            for (int n = 0; n < exactNames.Length; n++)
            {
                GameObject found = GameObject.Find(exactNames[n]);
                if (found != null)
                {
                    Vector3 pos = found.transform.position;
                    CourierEmpire.Core.IsometricCameraController.Instance?.FocusAndZoomOnWorldPoint(pos, 12.5f, 5.2f);
                    CourierEmpire.World.BuildingConstructionFX.PlayUpgradeTransition(null, found, pos, 1f);
                    return;
                }
            }
        }

        private bool _showLockedMapQuests;

        private void AddModernQuestCard(
            float y, float height, Color cardBg, Color borderCol,
            string badgeText, Color badgeBg, Color badgeInk, string title,
            string descWithProgress, float normProgress, Color barFillCol,
            double cashReward, int xpReward, int gemReward,
            string btnTxt, Color btnCol, string btnIconKey, UnityEngine.Events.UnityAction onClick)
        {
            Sprite roundSpr = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : _cardSprite;
            Sprite pillSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : _cardSprite;

            Image card = UIStyleHelper.CreatePanel(
                _scrollContent, "QuestCard", cardBg, roundSpr,
                new Vector2(0.01f, 1f), new Vector2(0.99f, 1f), false);
            _dynamicRows.Add(card.gameObject);
            card.type = Image.Type.Sliced;
            card.pixelsPerUnitMultiplier = 1f;
            RectTransform crt = card.rectTransform;
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = new Vector2(0f, y);
            crt.sizeDelta = new Vector2(0f, height);

            Outline cOut = card.gameObject.AddComponent<Outline>();
            cOut.effectColor = borderCol;
            cOut.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(card.gameObject, -3f);

            // 1. Satir: Buyutulmus renkli etiket rozeti + kalin beyaz baslik
            Image badge = UIStyleHelper.CreatePanel(
                card.transform, "TagBadge", badgeBg, pillSpr,
                new Vector2(0.03f, 0.70f), new Vector2(0.255f, 0.91f), false);
            badge.type = Image.Type.Sliced;
            UIStyleHelper.CreateLabel(badge.transform, "Lbl", badgeText, 13, 17, badgeInk,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), UIFontWeight.Bold);

            UIStyleHelper.CreateLabel(card.transform, "Title", title, 18, 24, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0.275f, 0.67f), new Vector2(0.73f, 0.94f), UIFontWeight.Bold);

            // 2. Satir: Aciklama + ilerleme metni + belirgin kalin rounded progress bar
            UIStyleHelper.CreateLabel(card.transform, "Desc", descWithProgress, 15, 19,
                new Color(0.784f, 0.855f, 0.914f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.42f), new Vector2(0.73f, 0.66f), UIFontWeight.Regular);

            Image track = UIStyleHelper.CreatePanel(
                card.transform, "ProgTrack", new Color(0.04f, 0.08f, 0.14f, 0.92f), pillSpr,
                new Vector2(0.03f, 0.30f), new Vector2(0.73f, 0.385f), false);
            track.type = Image.Type.Sliced;
            Image fill = UIStyleHelper.CreatePanel(
                track.transform, "ProgFill", barFillCol, pillSpr,
                Vector2.zero, new Vector2(Mathf.Max(0.05f, normProgress), 1f), false);
            fill.type = Image.Type.Sliced;

            // 3. Satir: Belirgin buyutulmus odul haplari (Para, XP, Elmas)
            float px = 0.03f;
            px = PlaceRewardPill(card.transform, "Rew_Cash", "coin", $"+₺{cashReward:N0}",
                new Color(0.965f, 0.725f, 0.231f, 0.24f), new Color(1f, 0.88f, 0.40f, 1f), px, 0.24f, pillSpr);
            px = PlaceRewardPill(card.transform, "Rew_Xp", "star", $"+{xpReward} XP",
                new Color(0.169f, 0.612f, 0.949f, 0.24f), new Color(0.55f, 0.82f, 1f, 1f), px, 0.22f, pillSpr);
            if (gemReward > 0)
            {
                PlaceRewardPill(card.transform, "Rew_Gem", "gem", $"+{gemReward}",
                    new Color(0.00f, 0.76f, 1.00f, 0.24f), new Color(0.40f, 0.91f, 1f, 1f), px, 0.18f, pillSpr);
            }

            // Sag aksiyon butonu (daha yuksek ve okunakli)
            Image btnImg = UIStyleHelper.CreatePanel(
                card.transform, "Btn_Action", btnCol, pillSpr,
                new Vector2(0.750f, 0.22f), new Vector2(0.970f, 0.78f), true);
            btnImg.type = Image.Type.Sliced;
            Outline bOut = btnImg.gameObject.AddComponent<Outline>();
            bOut.effectColor = new Color(1f, 1f, 1f, 0.30f);
            bOut.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(btnImg.gameObject, -2.5f);

            if (!string.IsNullOrEmpty(btnIconKey))
            {
                UIKenneyIcons.PlaceIcon(btnImg.transform, btnIconKey, Color.white,
                    new Vector2(0.07f, 0.28f), new Vector2(0.28f, 0.72f), "Ico");
                UIStyleHelper.CreateLabel(btnImg.transform, "Lbl", btnTxt, 15, 21, Color.white,
                    TextAnchor.MiddleCenter, new Vector2(0.28f, 0.06f), new Vector2(0.95f, 0.94f), UIFontWeight.Bold);
            }
            else
            {
                UIStyleHelper.CreateLabel(btnImg.transform, "Lbl", btnTxt, 15, 21, Color.white,
                    TextAnchor.MiddleCenter, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), UIFontWeight.Bold);
            }

            Button btn = btnImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            btnImg.gameObject.AddComponent<UIButtonFeedback>();
            if (onClick != null) btn.onClick.AddListener(onClick);
        }

        private static float PlaceRewardPill(
            Transform parent, string name, string iconKey, string text,
            Color bgCol, Color fgCol, float xStart, float width, Sprite pillSpr)
        {
            Image p = UIStyleHelper.CreatePanel(
                parent, name, bgCol, pillSpr,
                new Vector2(xStart, 0.055f), new Vector2(xStart + width, 0.265f), false);
            p.type = Image.Type.Sliced;
            UIKenneyIcons.PlaceIcon(p.transform, iconKey, fgCol,
                new Vector2(0.06f, 0.16f), new Vector2(0.27f, 0.84f), "Ico");
            UIStyleHelper.CreateLabel(p.transform, "Txt", text, 14, 19, fgCol,
                TextAnchor.MiddleLeft, new Vector2(0.29f, 0.04f), new Vector2(0.95f, 0.96f), UIFontWeight.Bold);
            return xStart + width + 0.015f;
        }

        private float PopulateQuestsTab(float y)
        {
            UIThemeConfig theme = UITheme.Current;
            var unlockMgr = UnlockManager.Instance;
            var questMgr = RegionQuestManager.Instance;
            if (unlockMgr == null || questMgr == null) return y;

            float rowH = 164f;
            float gap = 12f;
            var regions = unlockMgr.AllRegions;

            var ordered = new System.Collections.Generic.List<(RegionData r, RegionQuestData q, bool open, bool claimed, bool canClaim, double cur)>();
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
                    ordered.Add((r, q, open, claimed, canClaim, cur));
                }
            }

            // Tamamlanmamis / alinabilir gorevler ustte, alinmis / tamamlanmis gorevler altta
            ordered.Sort((a, b) =>
            {
                int pa = a.claimed ? 3 : (a.canClaim ? 0 : (a.open ? 1 : 2));
                int pb = b.claimed ? 3 : (b.canClaim ? 0 : (b.open ? 1 : 2));
                return pa.CompareTo(pb);
            });

            // Hazir gorev varsa en ustte cok belirgin "TÜMÜNÜ AL" karti goster (tamamlanmis tum gorevleri tek seferde bitirir!)
            int readyCount = 0;
            for (int ri = 0; ri < ordered.Count; ri++)
                if (ordered[ri].canClaim && !ordered[ri].claimed) readyCount++;

            if (readyCount >= 1)
            {
                var readyList = ordered.FindAll(x => x.canClaim && !x.claimed);
                AddListCard(y, 152f, new Color(0.078f, 0.486f, 0.302f, 1f),
                    $"★ HAZIR ÖDÜLLER ({readyCount} GÖREV)",
                    "Tamamlanmış tüm bölge görevlerini tek tıkla bitir ve ödülleri topla!",
                    $"TÜMÜNÜ AL\n({readyCount})", new Color(0.902f, 0.608f, 0.118f, 1f), () =>
                    {
                        double sumCash = 0;
                        int sumXp = 0;
                        int sumGem = 0;
                        int claimedNow = 0;
                        for (int ci = 0; ci < readyList.Count; ci++)
                        {
                            var rq = readyList[ci].q;
                            if (questMgr.TryClaimQuest(rq.questId))
                            {
                                sumCash += rq.cashReward;
                                sumXp += rq.xpReward;
                                sumGem += rq.gemReward;
                                claimedNow++;
                            }
                        }
                        if (claimedNow > 0)
                        {
                            SaveManager.Instance?.SaveGame();
                            RefreshNativeHub();
                            UIManager.Instance?.RefreshAllUI();
                            string gemTxt = sumGem > 0 ? $", +{sumGem} Elmas" : "";
                            UIManager.Instance?.ShowRewardCelebration(new ClaimedRewardInfo
                            {
                                Kind = sumGem > 0 ? RandomRewardKind.ComboCashAndGems : RandomRewardKind.Cash,
                                SourceTitle = $"{claimedNow} GÖREV TAMAMLANDI!",
                                DetailLabel = $"Toplu ödül: +{sumXp} XP{gemTxt}",
                                CashAmount = sumCash,
                                GemAmount = sumGem,
                                XpAmount = sumXp,
                                PrimaryNumericTarget = sumCash,
                                PrimaryPrefix = "+₺",
                                PrimarySuffix = ""
                            });
                        }
                    });
                y -= (152f + gap);
            }

            int lockedSkipped = 0;
            for (int idx = 0; idx < ordered.Count; idx++)
            {
                var item = ordered[idx];
                RegionData r = item.r;
                RegionQuestData q = item.q;
                bool open = item.open;
                bool claimed = item.claimed;
                bool canClaim = item.canClaim;
                double cur = item.cur;

                if (!open && !_showLockedMapQuests)
                {
                    lockedSkipped++;
                    continue;
                }

                Color cardBg = canClaim
                    ? new Color(0.075f, 0.305f, 0.225f, 0.96f)
                    : (claimed ? new Color(0.078f, 0.133f, 0.196f, 0.92f) : (open ? theme.glassCardBg : theme.lockedCardBg));
                string btnTxt = claimed ? "ALINDI" : (canClaim ? "ÖDÜL AL" : (open ? "GİT >" : "KİLİTLİ"));
                Color btnCol = canClaim ? theme.primaryGreen : (claimed ? new Color(0.173f, 0.267f, 0.349f, 1f) : (open ? theme.secondaryBlue : new Color(0.149f, 0.204f, 0.259f, 1f)));
                string badgeText = open ? r.regionNameTR : $"Sv.{r.requiredLevel}";
                Color badgeCol = open ? theme.secondaryBlue : theme.goldBadge;
                Color badgeInk = open ? Color.white : new Color(0.10f, 0.08f, 0.02f, 1f);
                string btnIcon = claimed ? "check" : (canClaim ? "gift" : (open ? null : "lock"));
                float normProg = q.targetValue > 0 ? Mathf.Clamp01((float)(cur / q.targetValue)) : 0f;
                string gemNote = q.gemReward > 0 ? $", +{q.gemReward} Elmas" : "";
                float qCardH = 212f;

                string capturedQ = q.questId;
                AddModernQuestCard(
                    y, qCardH, cardBg, theme.glassBorder,
                    badgeText, badgeCol, badgeInk, q.titleTR,
                    $"{q.descriptionTR}  ({Mathf.Min((float)cur, (float)q.targetValue):N0}/{q.targetValue:N0})",
                    normProg, canClaim ? theme.primaryGreen : theme.secondaryBlue,
                    q.cashReward, q.xpReward, q.gemReward,
                    btnTxt, btnCol, btnIcon,
                    () =>
                    {
                        if (questMgr.TryClaimQuest(capturedQ))
                        {
                            RefreshNativeHub();
                            var rewardInfo = new ClaimedRewardInfo
                            {
                                Kind = q.gemReward > 0 ? RandomRewardKind.ComboCashAndGems : RandomRewardKind.Cash,
                                SourceTitle = "GÖREV TAMAMLANDI!",
                                DetailLabel = $"{q.titleTR} • +{q.xpReward} XP{gemNote}",
                                CashAmount = q.cashReward,
                                GemAmount = q.gemReward,
                                XpAmount = q.xpReward,
                                PrimaryNumericTarget = q.cashReward,
                                PrimaryPrefix = "+₺",
                                PrimarySuffix = ""
                            };
                            UIManager.Instance?.ShowRewardCelebration(rewardInfo);
                        }
                        else if (!open)
                        {
                            UIManager.Instance?.ShowToast($"Bu görev için {r.regionNameTR} (Sv.{r.requiredLevel}) açılmalı!", isWarning: true);
                        }
                        else if (!claimed)
                        {
                            AudioManager.Instance?.PlayClick();
                            string comb = $"{q.titleTR} {q.descriptionTR}".ToLowerInvariant();
                            CloseMap();
                            var ui = UIManager.Instance;
                            if (ui != null)
                            {
                                if (comb.Contains("şoför") || comb.Contains("sofor")) ui.SwitchTab(GameTab.Drivers);
                                else if (comb.Contains("yıkama") || comb.Contains("yikama")) ui.SwitchTab(GameTab.CarWash);
                                else if (comb.Contains("tamir") || comb.Contains("bakım")) ui.OpenRepairShop();
                                else if (comb.Contains("depo")) ui.SwitchTab(GameTab.Warehouses);
                                else if (comb.Contains("araç") || comb.Contains("arac") || comb.Contains("filo")) ui.SwitchTab(GameTab.Vehicles);
                                else ui.SwitchTab(GameTab.Home);
                            }
                        }
                    });
                y -= (qCardH + gap);
                continue;
                y -= (rowH + gap);
            }

            if (lockedSkipped > 0 || _showLockedMapQuests)
            {
                string toggleTitle = _showLockedMapQuests
                    ? "Kilitli Bölge Görevlerini Gizle"
                    : $"Kilitli Bölge Görevleri ({lockedSkipped})";
                string toggleSub = _showLockedMapQuests
                    ? "Listeyi sadeleştirmek için tekrar daralt."
                    : "İleride açılacak bölgelerin görevlerini görüntülemek için dokun.";
                AddListCard(y, 122f, new Color(0.149f, 0.243f, 0.365f, 1f),
                    toggleTitle, toggleSub, _showLockedMapQuests ? "GİZLE" : "GÖSTER",
                    new Color(0.243f, 0.365f, 0.510f, 1f), () =>
                    {
                        AudioManager.Instance?.PlayClick();
                        _showLockedMapQuests = !_showLockedMapQuests;
                        RefreshNativeHub();
                    });
                y -= (122f + gap);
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

        private void AddListCard(float yTop, float height, Color bgColor, string title, string subtitle, string btnText, Color btnColor, UnityEngine.Events.UnityAction onClick, bool buttonInteractable = true)
        {
            GameObject go = new GameObject("MapRowCard");
            go.transform.SetParent(_scrollContent, false);
            _dynamicRows.Add(go);

            Image bg = go.AddComponent<Image>();
            bg.color = bgColor;
            if (_cardSprite != null) { bg.sprite = _cardSprite; bg.type = Image.Type.Sliced; }

            // Arka plan parlakligina gore yuksek kontrastli metin rengi (beyaz ustune beyaz hatasini onler!)
            float bgLum = 0.299f * bgColor.r + 0.587f * bgColor.g + 0.114f * bgColor.b;
            bool isLightBg = bgLum > 0.55f;
            Color titleColor = isLightBg ? new Color(0.078f, 0.153f, 0.243f, 1f) : Color.white;                    // #14273E / #FFFFFF
            Color subColor   = isLightBg ? new Color(0.200f, 0.255f, 0.333f, 1f) : new Color(0.886f, 0.933f, 0.969f, 1f); // #334155 / #E2EEF7

            Outline cardOut = go.AddComponent<Outline>();
            cardOut.effectColor = isLightBg ? new Color(0.620f, 0.698f, 0.776f, 0.60f) : new Color(0.06f, 0.11f, 0.18f, 0.35f);
            cardOut.effectDistance = new Vector2(1.25f, -1.25f);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.015f, 1f);
            rt.anchorMax = new Vector2(0.985f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yTop);
            rt.sizeDelta = new Vector2(0f, height);

            Text titleLbl = UIStyleHelper.CreateLabel(go.transform, "Title", title, 20, 27, titleColor, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.54f), new Vector2(0.68f, 0.94f), UIFontWeight.Bold);
            titleLbl.fontStyle = FontStyle.Bold;

            Text subLbl = UIStyleHelper.CreateLabel(go.transform, "Sub", subtitle, 17, 22, subColor, TextAnchor.MiddleLeft,
                new Vector2(0.03f, 0.06f), new Vector2(0.68f, 0.52f), UIFontWeight.Regular);
            subLbl.lineSpacing = 1.18f;

            Button btn = UIStyleHelper.CreateButton(go.transform, "Btn", btnText, btnColor, _cardSprite,
                new Vector2(0.70f, 0.14f), new Vector2(0.975f, 0.86f), out Text btnLbl, 16, 22);
            if (btnLbl != null)
            {
                float btnLum = 0.299f * btnColor.r + 0.587f * btnColor.g + 0.114f * btnColor.b;
                btnLbl.color = btnLum > 0.62f ? new Color(0.078f, 0.153f, 0.243f, 1f) : Color.white;
                btnLbl.font = UITheme.FontBold;
                btnLbl.fontStyle = FontStyle.Bold;
            }
            btn.interactable = buttonInteractable && onClick != null;
            if (onClick != null && buttonInteractable) btn.onClick.AddListener(onClick);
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
