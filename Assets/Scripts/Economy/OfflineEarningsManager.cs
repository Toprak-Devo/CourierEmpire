using System;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Save;
using CourierEmpire.UI;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Economy
{
    /// <summary>
    /// Oyuncu oyunu kapatip geri actiginda calisan Offline Kazanc / Hos Geldin Ozeti yoneticisi.
    /// Min 2 dakika, max 4 saat (14400 sn) limitli; tarih geri alma guvenlikli ve 2x Reklam secenekli.
    /// </summary>
    public class OfflineEarningsManager : MonoBehaviour
    {
        public static OfflineEarningsManager Instance { get; private set; }

        private const string PREF_LAST_EXIT_UTC = "CE_OfflineEarnings_LastExitUtc_V1";
        public const double MIN_OFFLINE_SECONDS = 120.0;      // 2 dakika
        public const double MAX_OFFLINE_SECONDS = 14400.0;    // 4 saat
        public const double OFFLINE_EFFICIENCY_RATE = 0.45;   // Aktif kazancin %45'i

        private GameObject _modalRoot;
        private Text _txtDuration;
        private Text _txtAmount;
        private double _pendingReward;
        private bool _hasClaimedOrDismissed;
        private bool _checkedThisSession;

        public static OfflineEarningsManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("OfflineEarningsManager");
            Instance = go.AddComponent<OfflineEarningsManager>();
            return Instance;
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

        private void Start()
        {
            EvaluateOfflineEarnings();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveCurrentTimestamp();
            }
            else
            {
                _checkedThisSession = false;
                EvaluateOfflineEarnings();
            }
        }

        private void OnApplicationQuit()
        {
            SaveCurrentTimestamp();
        }

        private void SaveCurrentTimestamp()
        {
            long nowUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            PlayerPrefs.SetString(PREF_LAST_EXIT_UTC, nowUtc.ToString());
            PlayerPrefs.Save();
        }

        private bool TryLoadLastExitTimestamp(out long lastUtc)
        {
            lastUtc = 0;
            string raw = PlayerPrefs.GetString(PREF_LAST_EXIT_UTC, string.Empty);
            return !string.IsNullOrEmpty(raw) && long.TryParse(raw, out lastUtc) && lastUtc > 0;
        }

        public void EvaluateOfflineEarnings()
        {
            if (_checkedThisSession) return;
            _checkedThisSession = true;

            long nowUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!TryLoadLastExitTimestamp(out long lastUtc))
            {
                SaveCurrentTimestamp();
                return;
            }

            long elapsedRaw = nowUtc - lastUtc;
            // Guvenlik: Saat geri alindiysa 0 kabul et ve timestamp'i hemen guncelle
            if (elapsedRaw < 0)
            {
                SaveCurrentTimestamp();
                return;
            }

            if (elapsedRaw < MIN_OFFLINE_SECONDS)
                return;

            double clampedSeconds = Math.Min(elapsedRaw, MAX_OFFLINE_SECONDS);
            double reward = CalculateOfflineReward(clampedSeconds);

            // Odul sadece 1 kez verilebilsin diye timestamp'i hemen guncelle
            SaveCurrentTimestamp();

            if (reward <= 0) return;

            _pendingReward = Math.Round(reward);
            _hasClaimedOrDismissed = false;
            ShowWelcomeModal(clampedSeconds, _pendingReward);
        }

        private double CalculateOfflineReward(double elapsedSeconds)
        {
            int activeVehicles = 1;
            double avgHourlyPerVehicle = 2200.0;

            if (FleetManager.Instance != null)
            {
                int owned = FleetManager.Instance.TotalOwnedVehicles;
                int drivers = FleetManager.Instance.HiredDrivers != null ? FleetManager.Instance.HiredDrivers.Count : 0;
                activeVehicles = Mathf.Max(1, drivers > 0 ? Mathf.Min(owned, drivers) : Mathf.Min(owned, 1));
                avgHourlyPerVehicle = 1800.0 + FleetManager.Instance.FleetLevel * 450.0;
            }

            double hours = elapsedSeconds / 3600.0;
            return activeVehicles * avgHourlyPerVehicle * hours * OFFLINE_EFFICIENCY_RATE;
        }

        private static string FormatDurationTR(double totalSeconds)
        {
            int secs = Mathf.Max(0, Mathf.FloorToInt((float)totalSeconds));
            int h = secs / 3600;
            int m = (secs % 3600) / 60;
            if (h > 0 && m > 0) return $"{h} sa {m} dk";
            if (h > 0) return $"{h} sa";
            return $"{Mathf.Max(1, m)} dk";
        }

        private void ShowWelcomeModal(double elapsedSeconds, double reward)
        {
            if (_modalRoot == null) BuildModal();
            if (_modalRoot == null) return;

            _txtDuration.text = $"Sen yokken filon {FormatDurationTR(elapsedSeconds)} çalıştı";
            _txtAmount.text = $"+₺{reward:N0}";
            _modalRoot.SetActive(true);
            _modalRoot.transform.SetAsLastSibling();
        }

        private void ClaimReward(bool doubleWithAd)
        {
            if (_hasClaimedOrDismissed) return;
            _hasClaimedOrDismissed = true;

            double amount = doubleWithAd ? _pendingReward * 2.0 : _pendingReward;
            if (doubleWithAd)
                Debug.Log($"[OfflineEarnings][MockAd] 2x reklam ödülü uygulandı: +₺{amount:N0}");

            EconomyManager.Instance?.AddMoney(amount);
            SaveManager.Instance?.SaveGame();
            AudioManager.Instance?.PlayCoin();
            UIManager.Instance?.ShowToast(
                doubleWithAd ? $"2x Offline Kazanç alındı: +₺{amount:N0}" : $"Offline Kazanç alındı: +₺{amount:N0}",
                isWarning: false);
            UIManager.Instance?.RefreshAllUI();

            _pendingReward = 0;
            if (_modalRoot != null) _modalRoot.SetActive(false);
        }

        private void BuildModal()
        {
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return;

            _modalRoot = new GameObject("OfflineEarnings_Welcome_Modal", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
            _modalRoot.transform.SetParent(parent, false);
            UIStyleHelper.SetAnchors(_modalRoot.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

            Canvas c = _modalRoot.GetComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 75;

            Image scrim = _modalRoot.GetComponent<Image>();
            scrim.color = new Color(0.02f, 0.05f, 0.09f, 0.78f);

            Color cardBg = new Color(0.102f, 0.184f, 0.259f, 0.98f);   // #1A2F42
            Color borderCol = new Color(0.290f, 0.455f, 0.569f, 0.65f);// #4A7491
            Color subCol = new Color(0.749f, 0.831f, 0.902f, 1f);      // #BFD4E6
            Color goldCol = new Color(0.965f, 0.725f, 0.231f, 1f);     // #F6B93B
            Color blueCol = new Color(0.169f, 0.612f, 0.949f, 1f);     // #2B9CF2
            Color greenCol = new Color(0.063f, 0.725f, 0.506f, 1f);    // #10B981

            Image card = UIStyleHelper.CreatePanel(_modalRoot.transform, "Card", cardBg, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.07f, 0.34f), new Vector2(0.93f, 0.66f), true);
            card.type = Image.Type.Sliced;
            Outline ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = borderCol;
            ol.effectDistance = new Vector2(1.5f, -1.5f);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            Text title = UIStyleHelper.CreateLabel(card.transform, "Title", "HOŞ GELDİN!", 26, 36,
                Color.white, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.92f), UIFontWeight.Bold);
            title.raycastTarget = false;

            _txtDuration = UIStyleHelper.CreateLabel(card.transform, "Duration", "Sen yokken filon çalıştı", 16, 22,
                subCol, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.54f), new Vector2(0.94f, 0.72f), UIFontWeight.Regular);
            _txtDuration.raycastTarget = false;

            _txtAmount = UIStyleHelper.CreateLabel(card.transform, "Amount", "+₺0", 34, 48,
                goldCol, TextAnchor.MiddleCenter, new Vector2(0.06f, 0.30f), new Vector2(0.94f, 0.54f), UIFontWeight.Bold);
            _txtAmount.raycastTarget = false;

            Button btnCollect = UIStyleHelper.CreateButton(card.transform, "Btn_Collect", "TOPLA",
                blueCol, UIKenneySkin.PillSprite, new Vector2(0.06f, 0.08f), new Vector2(0.47f, 0.26f), out Text colLbl, 17, 23);
            if (colLbl != null) { colLbl.color = Color.white; colLbl.font = UITheme.FontBold; }
            btnCollect.gameObject.AddComponent<UIButtonFeedback>();
            btnCollect.onClick.AddListener(() => ClaimReward(doubleWithAd: false));

            Button btnDouble = UIStyleHelper.CreateButton(card.transform, "Btn_DoubleAd", "2x AL (Reklam)",
                greenCol, UIKenneySkin.PillSprite, new Vector2(0.53f, 0.08f), new Vector2(0.94f, 0.26f), out Text dblLbl, 16, 22);
            if (dblLbl != null) { dblLbl.color = Color.white; dblLbl.font = UITheme.FontBold; }
            btnDouble.gameObject.AddComponent<UIButtonFeedback>();
            btnDouble.onClick.AddListener(() => ClaimReward(doubleWithAd: true));

            _modalRoot.SetActive(false);
        }
    }
}
