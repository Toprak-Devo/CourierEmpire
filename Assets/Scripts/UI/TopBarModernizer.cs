using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Ust HUD referans paketi; UIManager tum metin, slider, buton ve badge alanlarini
    /// tek merkezden ve event-driven olarak gunceller.
    /// </summary>
    public sealed class TopHudHandles
    {
        public GameObject Root;
        public Button ProfileButton;
        public Button EditNameButton;
        public Text PlayerNameText;
        public Text LevelText;
        public Slider XpSlider;
        public Text XpText;

        public Text MoneyText;
        public Button AddMoneyButton;
        public Text GemsText;
        public Button AddGemsButton;

        public Button ReputationButton;
        public Text ReputationText;
        public Image ReputationArrow;
        public Button SatisfactionButton;
        public Text SatisfactionText;
        public Image SatisfactionArrow;

        public Text TotalDeliveriesText;
        public Text DailyIncomeText;
        public Button NextRewardButton;
        public Text NextRewardText;

        public Button ContractsButton;
        public GameObject ContractsBadge;
        public Text ContractsBadgeText;

        public Button NotificationsButton;
        public GameObject NotificationsBadge;
        public Text NotificationsBadgeText;

        public Button SettingsButton;
    }

    /// <summary>
    /// Ferah 3 satirli, Mavi Tema (#131B2B / #1B365D / #2F4A63 / #2196F3 / #60C1E5)
    /// ve Safe Area uyumlu Ust HUD. Tum yazilar ve ikonlar yuksek kontrastli beyazdir.
    /// </summary>
    public static class TopBarModernizer
    {
        // Deep Ocean & Cyber Cyan uyumlu palet (hafifletilmis cam efekti, daha tok gorunum)
        private static readonly Color ColGlassNavy = new Color(0.055f, 0.114f, 0.196f, 0.95f);   // tok koyu lacivert
        private static readonly Color ColOuterBorder = new Color(0.450f, 0.820f, 0.960f, 0.34f); // ince cerceve
        private static readonly Color ColPillBlue = new Color(0.055f, 0.114f, 0.196f, 0.95f);
        private static readonly Color ColSubPillSlate = new Color(0.055f, 0.114f, 0.196f, 0.94f);
        private static readonly Color ColActionBlue = new Color(0.051f, 0.278f, 0.631f, 0.98f);  // #0D47A1
        private static readonly Color ColXpCyan = new Color(0.180f, 0.780f, 0.980f, 1f);         // parlak cyan-blue
        private static readonly Color ColMaterialBlue = new Color(0.129f, 0.588f, 0.953f, 1f);   // #2196F3
        private static readonly Color ColAddGreen = new Color(0.063f, 0.725f, 0.506f, 1f);       // zumrut yesili #10B981
        private static readonly Color ColWarmAccent = new Color(0.949f, 0.463f, 0.369f, 1f);     // #F2765E
        private static readonly Color ColAmber = new Color(0.961f, 0.722f, 0.180f, 1f);          // #F5B82E
        private static readonly Color ColBadgeRed = new Color(0.900f, 0.220f, 0.240f, 1f);
        private static readonly Color ColTrackDark = new Color(0.028f, 0.060f, 0.118f, 0.88f);
        private static readonly Color ColTextWhite = new Color(1.000f, 1.000f, 0.960f, 1f);
        private static readonly Color ColTextLightBlue = new Color(0.860f, 0.940f, 0.995f, 1f);

        public static void EnsureCanvasScaler(Transform canvasRoot)
        {
            if (canvasRoot == null) return;
            CanvasScaler scaler = canvasRoot.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.matchWidthOrHeight = 0.5f;
            }
        }

        public static TopHudHandles BuildUnifiedTopHud(
            Transform canvasRoot,
            Transform existingTopHud,
            Sprite fallbackCardSprite,
            UnityAction onProfileClick,
            UnityAction onEditNameClick,
            UnityAction onAddMoneyClick,
            UnityAction onAddGemsClick,
            UnityAction onReputationClick,
            UnityAction onSatisfactionClick,
            UnityAction onNextRewardClick,
            UnityAction onContractsClick,
            UnityAction onNotificationsClick,
            UnityAction onSettingsClick)
        {
            if (canvasRoot == null) return null;
            EnsureCanvasScaler(canvasRoot);

            if (existingTopHud != null)
                existingTopHud.gameObject.SetActive(false);

            Transform oldKpi = canvasRoot.Find("Top_Company_KPI_Bar");
            if (oldKpi != null) oldKpi.gameObject.SetActive(false);

            Transform prev = canvasRoot.Find("Top_HUD_Unified");
            if (prev != null) Object.Destroy(prev.gameObject);

            Sprite panelSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : (UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : fallbackCardSprite);
            Sprite pillSpr = UIKenneySkin.PillSprite;
            Sprite btnSpr = UIKenneySkin.RoundedRectSprite;

            // Ust bar ekrana sagdan-soldan ve ustten tam sigsin (#00171F + #073B4C alt cizgi)
            GameObject root = new GameObject("Top_HUD_Unified");
            root.transform.SetParent(canvasRoot, false);
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0f, 0.825f);
            rootRt.anchorMax = new Vector2(1f, 1f);
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            SafeAreaFitter safeFitter = root.AddComponent<SafeAreaFitter>();
            safeFitter.Configure(top: true, bottom: false);

            Image frameImg = root.AddComponent<Image>();
            frameImg.sprite = null;
            frameImg.type = Image.Type.Simple;
            frameImg.color = new Color(0f, 0f, 0f, 0f); // tamamen seffaf — ogeler sehir uzerinde bagimsiz yuzer
            frameImg.raycastTarget = false;

            TopHudHandles h = new TopHudHandles { Root = root };

            // SATIR 1 (Ust): Profil Avatar (Lv.) + Oyuncu Adi + Duzenle + XP Bar | 3 Hizli Aksiyon Butonu
            BuildRow1ProfileAndActions(root.transform, btnSpr, pillSpr, existingTopHud, h,
                onProfileClick, onEditNameClick, onContractsClick, onNotificationsClick, onSettingsClick);

            // SATIR 2 (Orta): Genis Para (+) ve Elmas (+) Kapsulleri
            BuildRow2Resources(root.transform, pillSpr, btnSpr, h, onAddMoneyClick, onAddGemsClick);

            // SATIR 3 (Alt): Itibar (%) | Memnuniyet (%) | Sonraki Odul (Geri Sayim / HAZIR!)
            BuildRow3KpiAndReward(root.transform, pillSpr, btnSpr, h,
                onReputationClick, onSatisfactionClick, onNextRewardClick);

            root.transform.SetAsLastSibling();
            return h;
        }

        private static void BuildRow1ProfileAndActions(
            Transform parent, Sprite btnSpr, Sprite pillSpr, Transform legacyTopHud,
            TopHudHandles h, UnityAction onProfileClick, UnityAction onEditNameClick,
            UnityAction onContractsClick, UnityAction onNotificationsClick, UnityAction onSettingsClick)
        {
            const float yMin = 0.675f;
            const float yMax = 0.960f;

            // Profil Avatar Cercevesi (koyu lacivert #14283B, ince parlak cerceve, beyaz bosluk yok)
            Image avatarFrame = UIStyleHelper.CreatePanel(
                parent, "ProfileAvatar_Frame", new Color(0.078f, 0.157f, 0.231f, 0.98f), btnSpr,
                new Vector2(0.014f, 0.652f), new Vector2(0.148f, 0.978f), true);
            avatarFrame.type = Image.Type.Sliced;
            avatarFrame.pixelsPerUnitMultiplier = 1f;
            Outline avOut = avatarFrame.gameObject.AddComponent<Outline>();
            avOut.effectColor = new Color(0.376f, 0.757f, 0.898f, 0.68f); // #60C1E5 ince cerceve
            avOut.effectDistance = new Vector2(1.4f, -1.4f);
            ModernUIKit.AddSoftShadow(avatarFrame.gameObject, -3f);

            Sprite avatarSpr = null;
            if (legacyTopHud != null)
            {
                Transform legProf = legacyTopHud.Find("Btn_TopProfile");
                if (legProf != null)
                {
                    Image legImg = legProf.GetComponent<Image>();
                    if (legImg != null) avatarSpr = legImg.sprite;
                }
            }

            // Mask ile avatar gorselini cerceveye temizce oturt (garip beyaz halka olmasin)
            Image avatarMask = UIStyleHelper.CreatePanel(
                avatarFrame.transform, "AvatarMask", new Color(0.078f, 0.157f, 0.231f, 1f), btnSpr,
                new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), false);
            avatarMask.type = Image.Type.Sliced;
            Mask m = avatarMask.gameObject.AddComponent<Mask>();
            m.showMaskGraphic = false;

            Image avatarImg = UIStyleHelper.CreatePanel(
                avatarMask.transform, "ProfileAvatar", Color.white, avatarSpr != null ? avatarSpr : btnSpr,
                new Vector2(0f, 0f), new Vector2(1f, 1f), false);
            avatarImg.preserveAspect = true;
            if (avatarSpr == null)
            {
                avatarImg.color = ColPillBlue;
                UIKenneyIcons.PlaceIcon(avatarImg.transform, "users", ColTextWhite,
                    new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), "AvatarIco");
            }

            Button profBtn = avatarFrame.gameObject.AddComponent<Button>();
            profBtn.targetGraphic = avatarFrame;
            avatarFrame.gameObject.AddComponent<UIButtonFeedback>();
            if (onProfileClick != null) profBtn.onClick.AddListener(onProfileClick);
            h.ProfileButton = profBtn;

            // Alt kenarda ortalanmis kompakt altin sarisi Seviye Rozeti (SV. X — yuzu/omzu kesmez)
            Image lvlBadge = UIStyleHelper.CreatePanel(
                avatarFrame.transform, "LevelBadge", ColAmber, pillSpr,
                new Vector2(0.12f, -0.14f), new Vector2(0.88f, 0.24f), false);
            lvlBadge.type = Image.Type.Sliced;
            lvlBadge.pixelsPerUnitMultiplier = 1f;
            UIStyleHelper.CreatePanel(
                lvlBadge.transform, "TopSheen", new Color(1f, 1f, 1f, 0.28f), pillSpr,
                new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.92f), false);
            Outline lvOut = lvlBadge.gameObject.AddComponent<Outline>();
            lvOut.effectColor = new Color(1f, 0.95f, 0.72f, 0.85f);
            lvOut.effectDistance = new Vector2(1f, -1f);
            ModernUIKit.AddSoftShadow(lvlBadge.gameObject, -2f);
            h.LevelText = UIStyleHelper.CreateLabel(
                lvlBadge.transform, "Txt_Level", "Lv.1",
                11, 15, new Color(0.10f, 0.08f, 0.02f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), UIFontWeight.Bold);

            // Sirket Adi koyu yari saydam kapsul rozet icinde (#0E1F2F, %88 alfa, #4A7491 border)
            Image namePill = UIStyleHelper.CreatePanel(
                parent, "PlayerName_Pill", new Color(0.055f, 0.122f, 0.184f, 0.88f), pillSpr,
                new Vector2(0.168f, 0.838f), new Vector2(0.600f, 0.962f), false);
            namePill.type = Image.Type.Sliced;
            namePill.pixelsPerUnitMultiplier = 1f;
            Outline npOut = namePill.gameObject.AddComponent<Outline>();
            npOut.effectColor = new Color(0.290f, 0.455f, 0.569f, 0.65f); // #4A7491
            npOut.effectDistance = new Vector2(1.1f, -1.1f);
            ModernUIKit.AddSoftShadow(namePill.gameObject, -2f);

            h.PlayerNameText = UIStyleHelper.CreateLabel(
                namePill.transform, "Txt_PlayerName", "CourierBoss",
                15, 20, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), UIFontWeight.Bold);

            h.EditNameButton = null;

            // Genis ve parlak camgobeği XP Progress Bar (sag ust buton kaldirildigi icin tam genis)
            Image xpTrack = UIStyleHelper.CreatePanel(
                parent, "XP_Bar", ColTrackDark, pillSpr,
                new Vector2(0.168f, 0.672f), new Vector2(0.978f, 0.822f), false);
            xpTrack.type = Image.Type.Sliced;
            xpTrack.pixelsPerUnitMultiplier = 1f;
            Outline xpOut = xpTrack.gameObject.AddComponent<Outline>();
            xpOut.effectColor = new Color(0.45f, 0.82f, 0.96f, 0.40f);
            xpOut.effectDistance = new Vector2(1f, -1f);
            ModernUIKit.AddSoftShadow(xpTrack.gameObject, -2f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(xpTrack.transform, false);
            UIStyleHelper.SetAnchors(fillArea.AddComponent<RectTransform>(), new Vector2(0.010f, 0.12f), new Vector2(0.990f, 0.88f));

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = pillSpr;
            fillImg.type = Image.Type.Sliced;
            fillImg.pixelsPerUnitMultiplier = 1.0f;
            fillImg.color = ColXpCyan;
            fillImg.raycastTarget = false;
            UIStyleHelper.CreatePanel(
                fillGo.transform, "TopSheen", new Color(1f, 1f, 1f, 0.30f), pillSpr,
                new Vector2(0.02f, 0.54f), new Vector2(0.98f, 0.92f), false);
            RectTransform fillRt = fillImg.rectTransform;
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            Slider xpSlider = xpTrack.gameObject.AddComponent<Slider>();
            xpSlider.interactable = false;
            xpSlider.transition = Selectable.Transition.None;
            xpSlider.fillRect = fillRt;
            xpSlider.minValue = 0f;
            xpSlider.maxValue = 1f;
            xpSlider.value = 0.25f;
            h.XpSlider = xpSlider;

            h.XpText = UIStyleHelper.CreateLabel(
                xpTrack.transform, "Txt_XP", "0 / 100",
                12, 16, ColTextWhite, TextAnchor.MiddleCenter,
                new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f), UIFontWeight.Bold);
            ModernUIKit.AddSoftShadow(h.XpText.gameObject, -1.5f);

            // Sag ustteki market butonu kaldirildi (sepet ikonu artik Elmas kapsulu icinde)
            h.ContractsButton = null;
            h.ContractsBadge = null;
            h.ContractsBadgeText = null;

            h.NotificationsButton = null;
            h.NotificationsBadge = null;
            h.NotificationsBadgeText = null;
            h.SettingsButton = null;
        }

        private static void BuildRow2Resources(
            Transform parent, Sprite pillSpr, Sprite btnSpr, TopHudHandles h,
            UnityAction onAddMoneyClick, UnityAction onAddGemsClick)
        {
            const float yMin = 0.360f;
            const float yMax = 0.625f;

            Color moneyBg = ColGlassNavy;
            Color moneyBorder = new Color(1.000f, 0.800f, 0.220f, 0.58f);
            Color moneyChip = new Color(1.000f, 0.780f, 0.080f, 1.00f);
            Color moneyText = new Color(1.000f, 0.880f, 0.400f, 1.00f); // #FFE066

            Color gemBg = ColGlassNavy;
            Color gemBorder = new Color(0.200f, 0.840f, 1.000f, 0.62f);
            Color gemChip = new Color(0.000f, 0.760f, 1.000f, 1.00f);
            Color gemText = new Color(0.400f, 0.910f, 1.000f, 1.00f);   // #66E8FF

            // Daraltilmis, belirgin altin Para Kapsulu
            Image moneyPill = CreateBluePill(parent, "Pill_Money", moneyBg, pillSpr, 0.09f, 0.47f, yMin, yMax);
            Outline moneyOl = moneyPill.GetComponent<Outline>();
            if (moneyOl != null) moneyOl.effectColor = moneyBorder;
            PlaceChipIcon(moneyPill.transform, "coin", moneyChip, btnSpr, 0.030f, 0.220f);
            h.MoneyText = UIStyleHelper.CreateLabel(
                moneyPill.transform, "Txt_Money", "₺0",
                15, 22, moneyText, TextAnchor.MiddleCenter,
                new Vector2(0.23f, 0.08f), new Vector2(0.77f, 0.92f), UIFontWeight.Bold);
            if (UITheme.FontBold != null) h.MoneyText.font = UITheme.FontBold;
            Outline moneyBold = h.MoneyText.gameObject.AddComponent<Outline>();
            moneyBold.effectColor = new Color(moneyText.r, moneyText.g, moneyText.b, 0.55f);
            moneyBold.effectDistance = new Vector2(0.65f, -0.65f);
            ModernUIKit.AddSoftShadow(h.MoneyText.gameObject, -1.5f);
            h.AddMoneyButton = CreateRoundActionButton(moneyPill.transform, "Btn_AddMoney", "plus", onAddMoneyClick);

            // Daraltilmis, belirgin turkuaz Elmas Kapsulu (+ yerine Sepet/Market ikonu)
            Image gemPill = CreateBluePill(parent, "Pill_Gems", gemBg, pillSpr, 0.53f, 0.91f, yMin, yMax);
            Outline gemOl = gemPill.GetComponent<Outline>();
            if (gemOl != null) gemOl.effectColor = gemBorder;
            PlaceChipIcon(gemPill.transform, "gem", gemChip, btnSpr, 0.030f, 0.220f);
            h.GemsText = UIStyleHelper.CreateLabel(
                gemPill.transform, "Txt_Gems", "0",
                15, 22, gemText, TextAnchor.MiddleCenter,
                new Vector2(0.23f, 0.08f), new Vector2(0.77f, 0.92f), UIFontWeight.Bold);
            if (UITheme.FontBold != null) h.GemsText.font = UITheme.FontBold;
            Outline gemBold = h.GemsText.gameObject.AddComponent<Outline>();
            gemBold.effectColor = new Color(gemText.r, gemText.g, gemText.b, 0.55f);
            gemBold.effectDistance = new Vector2(0.65f, -0.65f);
            ModernUIKit.AddSoftShadow(h.GemsText.gameObject, -1.5f);
            h.AddGemsButton = CreateRoundActionButton(gemPill.transform, "Btn_AddGems", "cart", onAddGemsClick);
        }

        private static void BuildRow3KpiAndReward(
            Transform parent, Sprite pillSpr, Sprite btnSpr, TopHudHandles h,
            UnityAction onReputationClick, UnityAction onSatisfactionClick, UnityAction onNextRewardClick)
        {
            const float yMin = 0.055f;
            const float yMax = 0.315f;
            const float xStart = 0.016f;
            const float xEnd = 0.984f;
            const float gap = 0.014f;
            float w = (xEnd - xStart - gap * 2f) / 3f;

            // 1. Itibar (%)
            float x0 = xStart;
            Image repPill = CreateBluePill(parent, "Pill_Reputation", ColSubPillSlate, pillSpr, x0, x0 + w, yMin, yMax);
            PlaceChipIcon(repPill.transform, "star", ColAmber, btnSpr, 0.045f, 0.265f);
            UIStyleHelper.CreateLabel(
                repPill.transform, "Lbl_Rep", "İtibar",
                9, 12, ColTextLightBlue, TextAnchor.MiddleLeft,
                new Vector2(0.30f, 0.50f), new Vector2(0.81f, 0.90f), UIFontWeight.SemiBold);
            h.ReputationText = UIStyleHelper.CreateLabel(
                repPill.transform, "Txt_Rep", "60.0%",
                12, 17, ColTextWhite, TextAnchor.MiddleLeft,
                new Vector2(0.30f, 0.10f), new Vector2(0.81f, 0.54f), UIFontWeight.Bold);
            h.ReputationArrow = UIKenneyIcons.PlaceIcon(repPill.transform, "up", ColAddGreen,
                new Vector2(0.82f, 0.26f), new Vector2(0.945f, 0.74f), "ArrowUp");
            Button repBtn = repPill.gameObject.AddComponent<Button>();
            repBtn.targetGraphic = repPill;
            repPill.gameObject.AddComponent<UIButtonFeedback>();
            if (onReputationClick != null) repBtn.onClick.AddListener(onReputationClick);
            h.ReputationButton = repBtn;

            // 2. Memnuniyet (%)
            float x1 = x0 + w + gap;
            Image satPill = CreateBluePill(parent, "Pill_Satisfaction", ColSubPillSlate, pillSpr, x1, x1 + w, yMin, yMax);
            PlaceChipIcon(satPill.transform, "medal2", ColAddGreen, btnSpr, 0.045f, 0.265f);
            UIStyleHelper.CreateLabel(
                satPill.transform, "Lbl_Sat", "Memnuniyet",
                9, 12, ColTextLightBlue, TextAnchor.MiddleLeft,
                new Vector2(0.30f, 0.50f), new Vector2(0.81f, 0.90f), UIFontWeight.SemiBold);
            h.SatisfactionText = UIStyleHelper.CreateLabel(
                satPill.transform, "Txt_Sat", "68.0%",
                12, 17, ColTextWhite, TextAnchor.MiddleLeft,
                new Vector2(0.30f, 0.10f), new Vector2(0.81f, 0.54f), UIFontWeight.Bold);
            h.SatisfactionArrow = UIKenneyIcons.PlaceIcon(satPill.transform, "up", ColAddGreen,
                new Vector2(0.82f, 0.26f), new Vector2(0.945f, 0.74f), "ArrowUp");
            Button satBtn = satPill.gameObject.AddComponent<Button>();
            satBtn.targetGraphic = satPill;
            satPill.gameObject.AddComponent<UIButtonFeedback>();
            if (onSatisfactionClick != null) satBtn.onClick.AddListener(onSatisfactionClick);
            h.SatisfactionButton = satBtn;

            // 3. Sonraki Odul (Geri Sayim / HAZIR!)
            float x2 = x1 + w + gap;
            Image rewPill = CreateBluePill(parent, "Badge_NextReward", ColSubPillSlate, pillSpr, x2, x2 + w, yMin, yMax);
            PlaceChipIcon(rewPill.transform, "gift", ColWarmAccent, btnSpr, 0.045f, 0.265f);
            UIStyleHelper.CreateLabel(
                rewPill.transform, "Lbl", "Sonraki Ödül",
                9, 12, ColTextLightBlue, TextAnchor.MiddleLeft,
                new Vector2(0.30f, 0.50f), new Vector2(0.945f, 0.90f), UIFontWeight.SemiBold);
            h.NextRewardText = UIStyleHelper.CreateLabel(
                rewPill.transform, "Val", "00:00:00",
                11, 16, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0.30f, 0.10f), new Vector2(0.945f, 0.54f), UIFontWeight.Bold);
            Button rewBtn = rewPill.gameObject.AddComponent<Button>();
            rewBtn.targetGraphic = rewPill;
            rewPill.gameObject.AddComponent<UIButtonFeedback>();
            if (onNextRewardClick != null) rewBtn.onClick.AddListener(onNextRewardClick);
            h.NextRewardButton = rewBtn;
        }

        private static Image CreateBluePill(
            Transform parent, string name, Color bgCol, Sprite spr,
            float xMin, float xMax, float yMin, float yMax)
        {
            Sprite pillSpr = UIKenneySkin.PillSprite != null ? UIKenneySkin.PillSprite : spr;
            Image pill = UIStyleHelper.CreatePanel(
                parent, name, bgCol, pillSpr,
                new Vector2(xMin, yMin), new Vector2(xMax, yMax), true);
            pill.type = Image.Type.Sliced;
            pill.pixelsPerUnitMultiplier = 1.0f;

            // Ust kenarda hafif vurgu cizgisi (azaltilmis cam efekti)
            UIStyleHelper.CreatePanel(
                pill.transform, "TopHighlightLine", new Color(0.85f, 0.95f, 1f, 0.10f), pillSpr,
                new Vector2(0.08f, 0.86f), new Vector2(0.92f, 0.96f), false);

            Outline outline = pill.gameObject.AddComponent<Outline>();
            outline.effectColor = ColOuterBorder;
            outline.effectDistance = new Vector2(1.1f, -1.1f);
            ModernUIKit.AddSoftShadow(pill.gameObject, -3f);
            return pill;
        }

        private static void PlaceChipIcon(
            Transform pill, string iconKey, Color chipColor, Sprite btnSpr, float xMin, float xMax)
        {
            Image chip = UIStyleHelper.CreatePanel(
                pill, "IconChip", chipColor, UIKenneySkin.PillSprite,
                new Vector2(xMin, 0.14f), new Vector2(xMax, 0.86f), false);
            chip.type = Image.Type.Sliced;
            chip.pixelsPerUnitMultiplier = 1.0f;
            UIStyleHelper.CreatePanel(
                chip.transform, "TopSheen", new Color(1f, 1f, 1f, 0.30f), UIKenneySkin.PillSprite,
                new Vector2(0.10f, 0.56f), new Vector2(0.90f, 0.92f), false);
            Outline cOut = chip.gameObject.AddComponent<Outline>();
            cOut.effectColor = new Color(1f, 1f, 1f, 0.42f);
            cOut.effectDistance = new Vector2(1f, -1f);
            ModernUIKit.AddSoftShadow(chip.gameObject, -2f);
            UIKenneyIcons.PlaceIcon(chip.transform, iconKey, ColTextWhite,
                new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f), "ResIco");
        }

        private static Button CreateRoundActionButton(
            Transform pill, string name, string iconKey, UnityAction onClick)
        {
            Image bg = UIStyleHelper.CreatePanel(
                pill, name, ColAddGreen, UIKenneySkin.PillSprite,
                new Vector2(0.79f, 0.12f), new Vector2(0.97f, 0.88f), true);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 1.0f;

            // Parlak ust yansima, ince border ve yumusak golge
            UIStyleHelper.CreatePanel(
                bg.transform, "TopSheen", new Color(1f, 1f, 1f, 0.28f), UIKenneySkin.PillSprite,
                new Vector2(0.10f, 0.54f), new Vector2(0.90f, 0.90f), false);
            Outline plusOut = bg.gameObject.AddComponent<Outline>();
            plusOut.effectColor = new Color(0.75f, 1f, 0.88f, 0.50f);
            plusOut.effectDistance = new Vector2(1f, -1f);
            ModernUIKit.AddSoftShadow(bg.gameObject, -2.5f);

            UIKenneyIcons.PlaceIcon(bg.transform, iconKey, ColTextWhite,
                new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), "ActionIco");
            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            bg.gameObject.AddComponent<UIButtonFeedback>();
            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }

        private static Button CreateActionSquare(
            Transform parent, string name, string iconKey, Sprite btnSpr,
            float xMin, float xMax, float yMin, float yMax, UnityAction onClick,
            out GameObject badgeGo, out Text badgeTxt)
        {
            Image bg = UIStyleHelper.CreatePanel(
                parent, name, ColActionBlue, btnSpr,
                new Vector2(xMin, yMin), new Vector2(xMax, yMax), true);
            bg.pixelsPerUnitMultiplier = 2.0f;
            Outline actOut = bg.gameObject.AddComponent<Outline>();
            actOut.effectColor = new Color(0.55f, 0.78f, 1f, 0.35f);
            actOut.effectDistance = new Vector2(1f, -1f);
            ModernUIKit.AddSoftShadow(bg.gameObject, -2.5f);

            UIKenneyIcons.PlaceIcon(bg.transform, iconKey, ColTextWhite,
                new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), "ActionIco");

            Sprite circleSpr = CourierEmpire.World.WorldBuildingStatusProvider.GetCircleSprite();
            Image badge = UIStyleHelper.CreatePanel(
                bg.transform, "Badge", ColBadgeRed, circleSpr != null ? circleSpr : btnSpr,
                new Vector2(0.58f, 0.60f), new Vector2(1.06f, 1.08f), false);
            badge.type = Image.Type.Simple;
            Outline bOut = badge.gameObject.AddComponent<Outline>();
            bOut.effectColor = new Color(1f, 1f, 1f, 0.75f);
            bOut.effectDistance = new Vector2(1f, -1f);
            badgeTxt = UIStyleHelper.CreateLabel(
                badge.transform, "Count", "0",
                9, 13, ColTextWhite, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, UIFontWeight.Bold);
            badge.gameObject.SetActive(false);
            badgeGo = badge.gameObject;

            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            bg.gameObject.AddComponent<UIButtonFeedback>();
            if (onClick != null) btn.onClick.AddListener(onClick);
            return btn;
        }
    }
}
