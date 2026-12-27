using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Progression;

namespace CourierEmpire.UI
{
    /// <summary>
    /// 7 Gunluk Giris Serisi icin pastel ve yuvarlatilmis pop-up arayuzu.
    /// </summary>
    public class LoginStreakPopupUI : MonoBehaviour
    {
        public static LoginStreakPopupUI Instance { get; private set; }

        private GameObject _root;
        private Transform _gridParent;
        private Button _btnClaim;
        private Text _txtClaim;
        private bool _built;
        private bool _claimingLock;

        public static LoginStreakPopupUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;

            LoginStreakPopupUI ui = parent.GetComponent<LoginStreakPopupUI>();
            if (ui == null) ui = parent.gameObject.AddComponent<LoginStreakPopupUI>();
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
            if (Instance == this) Instance = null;
        }

        public void OpenPopup()
        {
            LoginStreakManager.EnsureInstance().EvaluateDateRollover();
            if (!_built) BuildUI();
            RefreshDays();
            _root.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_root, 0.16f);
        }

        public void ClosePopup()
        {
            if (_root != null && _root.activeSelf)
                UISmoothAnimator.Close(_root, 0.12f);
        }

        private void BuildUI()
        {
            _built = true;
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Login_Streak_Modal", new Color(0.05f, 0.08f, 0.14f, 0.70f), null,
                Vector2.zero, Vector2.one, true);
            Button bgBtn = scrim.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); ClosePopup(); });

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 82;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Sprite cardSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "StreakCard", ModernPalette.SurfaceBg, cardSpr,
                new Vector2(0.05f, 0.22f), new Vector2(0.95f, 0.78f), true);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            ModernUIKit.CreateModernHeader(
                card.transform, "7 GÜNLÜK GİRİŞ SERİSİ", "Her gün gir, ödülü büyüt!", "gift", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); ClosePopup(); },
                new Vector2(0f, 0.84f), new Vector2(1f, 1f));

            GameObject grid = new GameObject("DaysGrid", typeof(RectTransform));
            grid.transform.SetParent(card.transform, false);
            RectTransform grt = grid.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.04f, 0.20f);
            grt.anchorMax = new Vector2(0.96f, 0.82f);
            grt.offsetMin = Vector2.zero;
            grt.offsetMax = Vector2.zero;
            _gridParent = grid.transform;

            _btnClaim = ModernUIKit.CreateModernButton(
                card.transform, "BtnClaimStreak", "ÖDÜLÜ AL",
                ModernButtonVariant.Repair,
                new Vector2(0.14f, 0.04f), new Vector2(0.86f, 0.16f),
                out _txtClaim, "gift", true, 16, 22);
            _btnClaim.onClick.AddListener(HandleClaimClicked);

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private void RefreshDays()
        {
            for (int i = _gridParent.childCount - 1; i >= 0; i--)
                Destroy(_gridParent.GetChild(i).gameObject);

            var mgr = LoginStreakManager.EnsureInstance();
            int curDay = mgr.CurrentStreakDay;
            bool claimedToday = mgr.IsTodayClaimed;

            // Gun 1-6 (3x2 izgara)
            for (int d = 1; d <= 6; d++)
            {
                int col = (d - 1) % 3;
                int row = (d - 1) / 3;
                float xMin = col * 0.34f;
                float xMax = xMin + 0.32f;
                float yMax = 1f - row * 0.33f;
                float yMin = yMax - 0.30f;
                CreateDayTile(mgr.GetRewardForDay(d), curDay, claimedToday, new Vector2(xMin, yMin), new Vector2(xMax, yMax));
            }

            // Gun 7 (Ozel Odul genis kutu)
            CreateDayTile(mgr.GetRewardForDay(7), curDay, claimedToday, new Vector2(0f, 0f), new Vector2(1f, 0.31f));

            if (_btnClaim != null && _txtClaim != null)
            {
                _btnClaim.interactable = !claimedToday;
                _txtClaim.text = claimedToday ? "BUGÜNÜN ÖDÜLÜ ALINDI" : $"GÜN {curDay} ÖDÜLÜNÜ AL";
                Image bg = _btnClaim.GetComponent<Image>();
                if (bg != null)
                    bg.color = claimedToday ? ModernPalette.DisabledGray : ModernPalette.RepairGreen;
                _txtClaim.color = claimedToday ? ModernPalette.TextMuted : Color.white;
            }
        }

        private void CreateDayTile(StreakReward r, int curDay, bool claimedToday, Vector2 aMin, Vector2 aMax)
        {
            bool isDone = r.Day < curDay || (r.Day == curDay && claimedToday);
            bool isToday = r.Day == curDay && !claimedToday;

            Color bgCol = r.IsSpecialDay7
                ? (isToday ? new Color(0.680f, 0.470f, 0.080f, 1f) : new Color(0.450f, 0.330f, 0.090f, 1f))
                : (isDone ? new Color(0.110f, 0.460f, 0.330f, 1f) : (isToday ? ModernPalette.UpgradeBlue : ModernPalette.HeaderNavy));

            Sprite spr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : UIKenneySkin.CardSurface;
            Image tile = UIStyleHelper.CreatePanel(_gridParent, $"Day_{r.Day}", bgCol, spr, aMin, aMax, false);
            tile.pixelsPerUnitMultiplier = 2.0f;
            ModernUIKit.AddSoftShadow(tile.gameObject, -2f);

            string hdr = r.IsSpecialDay7 ? "GÜN 7 • ÖZEL ÖDÜL" : (isDone ? $"GÜN {r.Day} ✓" : $"GÜN {r.Day}");
            Color txtCol = (!isDone && !isToday) ? new Color(0.75f, 0.85f, 0.95f, 1f) : new Color(1f, 1f, 0.941f, 1f);
            UIStyleHelper.CreateLabel(
                tile.transform, "Hdr", hdr, 13, 17, txtCol, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.94f), UIFontWeight.Bold);

            UIStyleHelper.CreateLabel(
                tile.transform, "Rew", $"₺{r.Cash:N0}\n+{r.Xp} XP", 13, 17, txtCol, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.62f), UIFontWeight.SemiBold);
        }

        private void HandleClaimClicked()
        {
            if (_claimingLock) return;
            _claimingLock = true;
            try
            {
                if (LoginStreakManager.EnsureInstance().TryClaimTodayReward(out StreakReward reward))
                {
                    UIManager.Instance?.ShowInfoToast($"Gün {reward.Day} Ödülü: +₺{reward.Cash:N0} • +{reward.Xp} XP");
                    UIManager.Instance?.RefreshAllUI();
                    RefreshDays();
                }
            }
            finally
            {
                _claimingLock = false;
            }
        }
    }
}
