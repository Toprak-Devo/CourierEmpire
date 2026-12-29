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
        // Deep Ocean & Classic Material Blue & Cyber Cyan uyumlu palet
        private static readonly Color ColOuterFrame = new Color(0.075f, 0.106f, 0.169f, 0.96f);  // #131B2B
        private static readonly Color ColOuterBorder = new Color(0.376f, 0.757f, 0.898f, 0.55f); // #60C1E5
        private static readonly Color ColPillBlue = new Color(0.106f, 0.212f, 0.365f, 0.78f);    // #1B365D yarim saydam
        private static readonly Color ColSubPillSlate = new Color(0.184f, 0.290f, 0.388f, 0.74f);// #2F4A63 yarim saydam
        private static readonly Color ColActionBlue = new Color(0.051f, 0.278f, 0.631f, 0.98f);  // #0D47A1
        private static readonly Color ColXpCyan = new Color(0.376f, 0.757f, 0.898f, 1f);         // #60C1E5
        private static readonly Color ColMaterialBlue = new Color(0.129f, 0.588f, 0.953f, 1f);   // #2196F3
        private static readonly Color ColAddGreen = new Color(0.145f, 0.675f, 0.455f, 1f);       // #25AC74
        private static readonly Color ColWarmAccent = new Color(0.949f, 0.463f, 0.369f, 1f);     // #F2765E
        private static readonly Color ColAmber = new Color(0.961f, 0.722f, 0.180f, 1f);          // #F5B82E
        private static readonly Color ColBadgeRed = new Color(0.900f, 0.220f, 0.240f, 1f);
        private static readonly Color ColTrackDark = new Color(0.045f, 0.075f, 0.130f, 0.95f);
        private static readonly Color ColTextWhite = new Color(1.000f, 1.000f, 0.941f, 1f); // #FFFFF0
        private static readonly Color ColTextLightBlue = new Color(0.890f, 0.949f, 0.992f, 1f);  // #E3F2FD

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
            Sprite pillSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : panelSpr;
            Sprite btnSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : panelSpr;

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
            frameImg.color = new Color(0.000f, 0.090f, 0.122f, 0.78f); // #00171F yarim saydam

            UIStyleHelper.CreatePanel(
                root.transform, "BottomHairline", new Color(0.027f, 0.231f, 0.298f, 1f), null,
                new Vector2(0f, 0f), new Vector2(1f, 0.02f), false);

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

            // Profil Avatar Cercevesi (yuksekligi artirildi)
            Image avatarFrame = UIStyleHelper.CreatePanel(
                parent, "ProfileAvatar_Frame", ColMaterialBlue, btnSpr,
                new Vector2(0.014f, 0.648f), new Vector2(0.148f, 0.982f), true);
            ModernUIKit.AddSoftShadow(avatarFrame.gameObject, -2f);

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

            Image avatarImg = UIStyleHelper.CreatePanel(
                avatarFrame.transform, "ProfileAvatar", Color.white, avatarSpr != null ? avatarSpr : btnSpr,
                new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f), false);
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

            // Alt-sag Seviye Rozeti (Lv. X)
            Image lvlBadge = UIStyleHelper.CreatePanel(
                avatarFrame.transform, "LevelBadge", ColAmber, btnSpr,
                new Vector2(0.42f, -0.06f), new Vector2(1.18f, 0.36f), false);
            h.LevelText = UIStyleHelper.CreateLabel(
                lvlBadge.transform, "Txt_Level", "Lv.1",
                11, 16, new Color(0.08f, 0.10f, 0.16f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f), UIFontWeight.Regular);

            // Sirket Adi (XP barinin hemen uzerinde, genis)
            h.PlayerNameText = UIStyleHelper.CreateLabel(
                parent, "Txt_PlayerName", "CourierBoss",
                15, 22, ColTextWhite, TextAnchor.MiddleLeft,
                new Vector2(0.165f, 0.832f), new Vector2(0.830f, 0.962f), UIFontWeight.Bold);

            h.EditNameButton = null;

            // Genis ve yuksek XP Progress Bar
            Image xpTrack = UIStyleHelper.CreatePanel(
                parent, "XP_Bar", ColTrackDark, pillSpr,
                new Vector2(0.165f, 0.672f), new Vector2(0.830f, 0.822f), false);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(xpTrack.transform, false);
            UIStyleHelper.SetAnchors(fillArea.AddComponent<RectTransform>(), new Vector2(0.012f, 0.12f), new Vector2(0.988f, 0.88f));

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : pillSpr;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = ColXpCyan;
            fillImg.raycastTarget = false;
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
                new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.96f), UIFontWeight.Regular);

            // Sag: Tek hizli aksiyon butonu (Sozlesmeler; Gorevler ve Ayarlar kaldirildi)
            h.ContractsButton = CreateActionSquare(
                parent, "Btn_QuickContracts", "quests", btnSpr,
                0.856f, 0.982f, yMin + 0.015f, yMax - 0.015f, onContractsClick,
                out GameObject cBadge, out Text cBadgeTxt);
            h.ContractsBadge = cBadge;
            h.ContractsBadgeText = cBadgeTxt;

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

            // Genis Para Kapsulu
            Image moneyPill = CreateBluePill(parent, "Pill_Money", ColPillBlue, pillSpr, 0.016f, 0.490f, yMin, yMax);
            PlaceChipIcon(moneyPill.transform, "coin", ColAmber, btnSpr, 0.025f, 0.195f);
            h.MoneyText = UIStyleHelper.CreateLabel(
                moneyPill.transform, "Txt_Money", "₺0",
                14, 21, ColTextWhite, TextAnchor.MiddleCenter,
                new Vector2(0.21f, 0.08f), new Vector2(0.79f, 0.92f), UIFontWeight.Regular);
            h.AddMoneyButton = CreatePlusButton(moneyPill.transform, "Btn_AddMoney", btnSpr, onAddMoneyClick);

            // Genis Elmas Kapsulu
            Image gemPill = CreateBluePill(parent, "Pill_Gems", ColPillBlue, pillSpr, 0.510f, 0.984f, yMin, yMax);
            PlaceChipIcon(gemPill.transform, "gem", ColMaterialBlue, btnSpr, 0.025f, 0.195f);
            h.GemsText = UIStyleHelper.CreateLabel(
                gemPill.transform, "Txt_Gems", "0",
                14, 21, ColTextWhite, TextAnchor.MiddleCenter,
                new Vector2(0.21f, 0.08f), new Vector2(0.79f, 0.92f), UIFontWeight.Regular);
            h.AddGemsButton = CreatePlusButton(gemPill.transform, "Btn_AddGems", btnSpr, onAddGemsClick);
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
            PlaceChipIcon(repPill.transform, "star", ColAmber, btnSpr, 0.035f, 0.255f);
            UIStyleHelper.CreateLabel(
                repPill.transform, "Lbl_Rep", "İtibar",
                9, 12, ColTextLightBlue, TextAnchor.MiddleLeft,
                new Vector2(0.28f, 0.50f), new Vector2(0.84f, 0.94f), UIFontWeight.SemiBold);
            h.ReputationText = UIStyleHelper.CreateLabel(
                repPill.transform, "Txt_Rep", "60.0%",
                12, 17, ColTextWhite, TextAnchor.MiddleLeft,
                new Vector2(0.28f, 0.06f), new Vector2(0.82f, 0.54f), UIFontWeight.Regular);
            h.ReputationArrow = UIKenneyIcons.PlaceIcon(repPill.transform, "up", ColAddGreen,
                new Vector2(0.82f, 0.24f), new Vector2(0.96f, 0.76f), "ArrowUp");
            Button repBtn = repPill.gameObject.AddComponent<Button>();
            repBtn.targetGraphic = repPill;
            repPill.gameObject.AddComponent<UIButtonFeedback>();
            if (onReputationClick != null) repBtn.onClick.AddListener(onReputationClick);
            h.ReputationButton = repBtn;

            // 2. Memnuniyet (%)
            float x1 = x0 + w + gap;
            Image satPill = CreateBluePill(parent, "Pill_Satisfaction", ColSubPillSlate, pillSpr, x1, x1 + w, yMin, yMax);
            PlaceChipIcon(satPill.transform, "medal2", ColAddGreen, btnSpr, 0.035f, 0.255f);
            UIStyleHelper.CreateLabel(
                satPill.transform, "Lbl_Sat", "Memnuniyet",
                9, 12, ColTextLightBlue, TextAnchor.MiddleLeft,
                new Vector2(0.28f, 0.50f), new Vector2(0.84f, 0.94f), UIFontWeight.SemiBold);
            h.SatisfactionText = UIStyleHelper.CreateLabel(
                satPill.transform, "Txt_Sat", "68.0%",
                12, 17, ColTextWhite, TextAnchor.MiddleLeft,
                new Vector2(0.28f, 0.06f), new Vector2(0.82f, 0.54f), UIFontWeight.Regular);
            h.SatisfactionArrow = UIKenneyIcons.PlaceIcon(satPill.transform, "up", ColAddGreen,
                new Vector2(0.82f, 0.24f), new Vector2(0.96f, 0.76f), "ArrowUp");
            Button satBtn = satPill.gameObject.AddComponent<Button>();
            satBtn.targetGraphic = satPill;
            satPill.gameObject.AddComponent<UIButtonFeedback>();
            if (onSatisfactionClick != null) satBtn.onClick.AddListener(onSatisfactionClick);
            h.SatisfactionButton = satBtn;

            // 3. Sonraki Odul (Geri Sayim / HAZIR!)
            float x2 = x1 + w + gap;
            Image rewPill = CreateBluePill(parent, "Badge_NextReward", ColSubPillSlate, pillSpr, x2, x2 + w, yMin, yMax);
            PlaceChipIcon(rewPill.transform, "gift", ColWarmAccent, btnSpr, 0.035f, 0.255f);
            UIStyleHelper.CreateLabel(
                rewPill.transform, "Lbl", "Sonraki Ödül",
                9, 12, ColTextLightBlue, TextAnchor.MiddleLeft,
                new Vector2(0.28f, 0.50f), new Vector2(0.96f, 0.94f), UIFontWeight.SemiBold);
            h.NextRewardText = UIStyleHelper.CreateLabel(
                rewPill.transform, "Val", "00:00:00",
                11, 16, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0.28f, 0.06f), new Vector2(0.96f, 0.54f), UIFontWeight.Regular);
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
            return UIStyleHelper.CreatePanel(
                parent, name, bgCol, spr,
                new Vector2(xMin, yMin), new Vector2(xMax, yMax), true);
        }

        private static void PlaceChipIcon(
            Transform pill, string iconKey, Color chipColor, Sprite btnSpr, float xMin, float xMax)
        {
            Image chip = UIStyleHelper.CreatePanel(
                pill, "IconChip", chipColor, btnSpr,
                new Vector2(xMin, 0.14f), new Vector2(xMax, 0.86f), false);
            chip.pixelsPerUnitMultiplier = 2.0f;
            UIKenneyIcons.PlaceIcon(chip.transform, iconKey, ColTextWhite,
                new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f), "ResIco");
        }

        private static Button CreatePlusButton(
            Transform pill, string name, Sprite btnSpr, UnityAction onClick)
        {
            Image bg = UIStyleHelper.CreatePanel(
                pill, name, ColAddGreen, btnSpr,
                new Vector2(0.81f, 0.12f), new Vector2(0.975f, 0.88f), true);
            bg.pixelsPerUnitMultiplier = 2.0f;
            UIKenneyIcons.PlaceIcon(bg.transform, "plus", ColTextWhite,
                new Vector2(0.24f, 0.24f), new Vector2(0.76f, 0.76f), "PlusIco");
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
            UIKenneyIcons.PlaceIcon(bg.transform, iconKey, ColTextWhite,
                new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), "ActionIco");

            Image badge = UIStyleHelper.CreatePanel(
                bg.transform, "Badge", ColBadgeRed, btnSpr,
                new Vector2(0.56f, 0.58f), new Vector2(1.06f, 1.06f), false);
            badge.pixelsPerUnitMultiplier = 2.5f;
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
