using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.UI.DesignSystem;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Sag ust Market kisayolundan acilan Reklamsiz Paket ve Elmas Paketleri ekrani.
    /// Resmi Pampas (#F4F2EE) + Pastel Mavi (#608FC7) ColorTokens tasarim sistemini kullanir.
    /// </summary>
    public class MarketModalUI : MonoBehaviour
    {
        private const string PREF_NO_ADS = "CE_NoAdsPurchased_V1";
        private const string PREF_STARTER_PACK = "CE_StarterPackBought_V1";
        private const string PREF_DAILY_FREE_DATE = "CE_DailyFreeGemsDate_V1";
        private const string PREF_DAILY_AD_DATE = "CE_DailyAdGemsDate_V1";
        private const string PREF_DAILY_AD_COUNT = "CE_DailyAdGemsCount_V1";
        private const int MAX_DAILY_AD_GEMS = 3;

        private static MarketModalUI _instance;
        private GameObject _modalRoot;
        private Transform _content;
        private Text _txtGemBalance;

        public static bool IsNoAdsPurchased => PlayerPrefs.GetInt(PREF_NO_ADS, 0) == 1;

        public static MarketModalUI EnsureInstance()
        {
            if (_instance != null) return _instance;
            if (UIManager.Instance == null) return null;
            _instance = UIManager.Instance.gameObject.GetComponent<MarketModalUI>();
            if (_instance == null)
                _instance = UIManager.Instance.gameObject.AddComponent<MarketModalUI>();
            return _instance;
        }

        private void Awake()
        {
            if (_instance == null) _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public void OpenMarket()
        {
            if (_modalRoot == null) BuildModal();
            if (_modalRoot == null) return;

            RefreshMarket();
            _modalRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_modalRoot, 0.16f);
        }

        public void CloseMarket()
        {
            AudioManager.Instance?.PlayClick();
            if (_modalRoot != null && _modalRoot.activeSelf)
                UISmoothAnimator.Close(_modalRoot, 0.12f);
        }

        private void BuildModal()
        {
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : transform;
            Image scrim = UIStyleHelper.CreatePanel(
                parent, "Market_Modal_Overlay", ColorTokens.Background.Overlay, null,
                Vector2.zero, Vector2.one, true);

            Button scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(CloseMarket);

            Sprite cardSpr = UIKenneySkin.ButtonFlat;
            Image sheet = UIStyleHelper.CreatePanel(
                scrim.transform, "MarketCard", ColorTokens.Background.Main, cardSpr,
                new Vector2(0.025f, 0.10f), new Vector2(0.975f, 0.88f), true);
            sheet.pixelsPerUnitMultiplier = 0.85f;

            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;
            ModernModalTheme.ApplyUniformShell(
                sheet.transform, "MARKET", "Reklamsız Paket & Elmas Mağazası", "cart", closeSpr, CloseMarket);

            // Mevcut Elmas bakiye seridi
            Image balBar = UIStyleHelper.CreatePanel(
                sheet.transform, "GemBalanceBar", ColorTokens.Background.Secondary, cardSpr,
                new Vector2(0.04f, 0.80f), new Vector2(0.96f, 0.87f), false);
            balBar.pixelsPerUnitMultiplier = 1.0f;
            _txtGemBalance = UIStyleHelper.CreateLabel(
                balBar.transform, "Txt", "Mevcut Elmas: 0", 16, 21,
                ColorTokens.Brand.Primary, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), UIFontWeight.Regular);

            // Kaydirilabilir paket listesi
            GameObject scrollGo = new GameObject("Market_Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
            scrollGo.transform.SetParent(sheet.transform, false);
            UIStyleHelper.SetAnchors(scrollGo.GetComponent<RectTransform>(), new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.785f));
            scrollGo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;

            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform cRt = contentGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = Vector2.zero;

            VerticalLayoutGroup vl = contentGo.GetComponent<VerticalLayoutGroup>();
            vl.spacing = 12f;
            vl.padding = new RectOffset(4, 4, 4, 12);
            vl.childControlWidth = true;
            vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = cRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;

            _content = contentGo.transform;
            _modalRoot = scrim.gameObject;
            _modalRoot.SetActive(false);
        }

        private void RefreshMarket()
        {
            if (_content == null) return;
            for (int i = _content.childCount - 1; i >= 0; i--)
                Destroy(_content.GetChild(i).gameObject);

            int curGems = EconomyManager.Instance != null ? EconomyManager.Instance.CurrentGems : 0;
            if (_txtGemBalance != null)
                _txtGemBalance.text = $"Mevcut Elmas: {curGems:N0}";

            string today = System.DateTime.Now.ToString("yyyy-MM-dd");

            // 1. Gunluk Ucretsiz 5 Elmas
            bool freeClaimedToday = PlayerPrefs.GetString(PREF_DAILY_FREE_DATE, "") == today;
            AddPackCard(
                "Günlük Ücretsiz Elmas",
                "Her gün Market'e girerek +5 Elmas al!",
                freeClaimedToday ? "ALINDI" : "ÜCRETSİZ AL",
                freeClaimedToday ? ColorTokens.Button.Disabled : ColorTokens.State.Success,
                !freeClaimedToday,
                () =>
                {
                    PlayerPrefs.SetString(PREF_DAILY_FREE_DATE, today);
                    PlayerPrefs.Save();
                    EconomyManager.Instance?.AddGems(5);
                    AudioManager.Instance?.PlayCoin();
                    SaveManager.Instance?.SaveGame();
                    UIManager.Instance?.RefreshAllUI();
                    UIManager.Instance?.ShowToast("Günlük +5 Elmas alındı!", isWarning: false);
                    RefreshMarket();
                },
                "gift",
                highlight: false);

            // 2. Reklam Izle -> +10 Elmas (gunde 3 hak)
            string lastAdDate = PlayerPrefs.GetString(PREF_DAILY_AD_DATE, "");
            int adUsed = lastAdDate == today ? PlayerPrefs.GetInt(PREF_DAILY_AD_COUNT, 0) : 0;
            int adRemaining = Mathf.Max(0, MAX_DAILY_AD_GEMS - adUsed);
            AddPackCard(
                "Reklam İzle • +10 Elmas",
                $"Kalan günlük hak: {adRemaining}/{MAX_DAILY_AD_GEMS}",
                adRemaining > 0 ? "İZLE (+10)" : "BİTTİ",
                adRemaining > 0 ? ColorTokens.State.Info : ColorTokens.Button.Disabled,
                adRemaining > 0,
                () =>
                {
                    PlayerPrefs.SetString(PREF_DAILY_AD_DATE, today);
                    PlayerPrefs.SetInt(PREF_DAILY_AD_COUNT, adUsed + 1);
                    PlayerPrefs.Save();
                    EconomyManager.Instance?.AddGems(10);
                    AudioManager.Instance?.PlayCoin();
                    SaveManager.Instance?.SaveGame();
                    UIManager.Instance?.RefreshAllUI();
                    UIManager.Instance?.ShowToast($"Reklam tamamlandı! +10 Elmas ({adRemaining - 1} hak kaldı)", isWarning: false);
                    RefreshMarket();
                },
                "star",
                highlight: false);

            // 3. Baslangic / Buyume Paketi (tek seferlik)
            bool starterBought = PlayerPrefs.GetInt(PREF_STARTER_PACK, 0) == 1;
            AddPackCard(
                "Büyüme Paketi",
                "+100 Elmas • +₺25.000 Nakit (Tek Seferlik)",
                starterBought ? "ALINDI" : "₺149,99",
                starterBought ? ColorTokens.State.Success : ColorTokens.Brand.Accent,
                !starterBought,
                () =>
                {
                    PlayerPrefs.SetInt(PREF_STARTER_PACK, 1);
                    PlayerPrefs.Save();
                    EconomyManager.Instance?.AddGems(100);
                    EconomyManager.Instance?.AddMoney(25000);
                    AudioManager.Instance?.PlayApplause();
                    SaveManager.Instance?.SaveGame();
                    UIManager.Instance?.RefreshAllUI();
                    UIManager.Instance?.ShowToast("Büyüme Paketi alındı! +100 Elmas & +₺25.000 (Test)", isWarning: false);
                    RefreshMarket();
                },
                "trophy",
                highlight: true);

            // 4. Reklamsiz Paket
            bool noAdsOwned = IsNoAdsPurchased;
            AddPackCard(
                "Reklamsız Paket",
                "Zorunlu reklamları kalıcı kaldır + 50 Elmas hediye",
                noAdsOwned ? "AKTİF" : "₺99,99",
                noAdsOwned ? ColorTokens.State.Success : ColorTokens.Brand.Accent,
                !noAdsOwned,
                () =>
                {
                    PlayerPrefs.SetInt(PREF_NO_ADS, 1);
                    PlayerPrefs.Save();
                    EconomyManager.Instance?.AddGems(50);
                    AudioManager.Instance?.PlayApplause();
                    SaveManager.Instance?.SaveGame();
                    UIManager.Instance?.RefreshAllUI();
                    UIManager.Instance?.ShowToast("Reklamsız Paket aktif edildi! +50 Elmas (Test)", isWarning: false);
                    RefreshMarket();
                },
                "power",
                highlight: true);

            // Elmas Paketleri
            AddGemPack("100 Elmas", "Başlangıç elmas paketi", 100, "₺49,99");
            AddGemPack("275 Elmas", "Popüler • +%10 Bonus", 275, "₺119,99");
            AddGemPack("600 Elmas", "En İyi Değer • +%20 Bonus", 600, "₺229,99");
            AddGemPack("1.500 Elmas", "Mega Paket • +%35 Bonus", 1500, "₺499,99");
        }

        private void AddGemPack(string title, string subtitle, int gemAmount, string priceLabel)
        {
            AddPackCard(
                title,
                subtitle,
                priceLabel,
                ColorTokens.Brand.Secondary,
                true,
                () =>
                {
                    EconomyManager.Instance?.AddGems(gemAmount);
                    AudioManager.Instance?.PlayCoin();
                    SaveManager.Instance?.SaveGame();
                    UIManager.Instance?.RefreshAllUI();
                    UIManager.Instance?.ShowToast($"+{gemAmount:N0} Elmas eklendi! (Test Satın Alma)", isWarning: false);
                    RefreshMarket();
                },
                "gem",
                highlight: false);
        }

        private void AddPackCard(
            string title, string subtitle, string btnText, Color btnColor, bool interactable,
            UnityEngine.Events.UnityAction onClick, string iconKey, bool highlight)
        {
            Sprite spr = UIKenneySkin.ButtonFlat;
            GameObject card = new GameObject($"Pack_{title}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            card.transform.SetParent(_content, false);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 132f);
            LayoutElement le = card.GetComponent<LayoutElement>();
            le.minHeight = 132f;
            le.preferredHeight = 132f;

            Image cardImg = card.GetComponent<Image>();
            cardImg.sprite = spr;
            cardImg.type = Image.Type.Sliced;
            cardImg.pixelsPerUnitMultiplier = 0.9f;
            cardImg.color = highlight ? ColorTokens.Background.Secondary : ColorTokens.Surface.Card;

            // Sol ikon kutusu
            Image iconBg = UIStyleHelper.CreatePanel(
                card.transform, "IconBg", highlight ? ColorTokens.Brand.Accent : ColorTokens.Brand.Primary, spr,
                new Vector2(0.03f, 0.16f), new Vector2(0.19f, 0.84f), false);
            iconBg.pixelsPerUnitMultiplier = 1.0f;
            UIKenneyIcons.PlaceIcon(iconBg.transform, iconKey, ColorTokens.Text.OnDark,
                new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f), "Ico");

            // Orta metin
            UIStyleHelper.CreateLabel(
                card.transform, "Title", title, 18, 24,
                ColorTokens.Text.Primary, TextAnchor.MiddleLeft,
                new Vector2(0.22f, 0.52f), new Vector2(0.68f, 0.88f), UIFontWeight.SemiBold);

            UIStyleHelper.CreateLabel(
                card.transform, "Sub", subtitle, 13, 17,
                ColorTokens.Text.Secondary, TextAnchor.MiddleLeft,
                new Vector2(0.22f, 0.14f), new Vector2(0.68f, 0.52f), UIFontWeight.Regular);

            // Sag satin al butonu
            Image btnImg = UIStyleHelper.CreatePanel(
                card.transform, "Btn_Buy", btnColor, spr,
                new Vector2(0.70f, 0.22f), new Vector2(0.97f, 0.78f), true);
            btnImg.pixelsPerUnitMultiplier = 0.95f;
            UIStyleHelper.CreateLabel(
                btnImg.transform, "Lbl", btnText, 15, 20,
                ColorTokens.Text.OnDark, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), UIFontWeight.Regular);

            Button btn = btnImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            btn.interactable = interactable;
            if (onClick != null) btn.onClick.AddListener(onClick);
        }
    }
}
