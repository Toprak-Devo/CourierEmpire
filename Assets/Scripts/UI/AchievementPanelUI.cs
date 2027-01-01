using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Progression;

namespace CourierEmpire.UI
{
    /// <summary>
    /// MainUITheme (#0E1F2F backdrop, #1A2F42 kart, #4A7491 border) uyumlu
    /// Basarim / Koleksiyon Rozetleri ekrani.
    /// </summary>
    public class AchievementPanelUI : MonoBehaviour
    {
        public static AchievementPanelUI Instance { get; private set; }

        private sealed class CardView
        {
            public GameObject Root;
            public RectTransform Rect;
            public Text Title;
            public Text Desc;
            public Image ProgFill;
            public Text ProgLabel;
            public Button ActionBtn;
            public Image ActionBg;
            public Text ActionLabel;
            public Image BadgeBg;
        }

        private static readonly Color ColBackdrop = new Color(0.055f, 0.122f, 0.184f, 1f);    // #0E1F2F
        private static readonly Color ColHeader = new Color(0.078f, 0.157f, 0.231f, 1f);      // #14283B
        private static readonly Color ColCardBg = new Color(0.102f, 0.184f, 0.259f, 0.96f);   // #1A2F42
        private static readonly Color ColBorder = new Color(0.290f, 0.455f, 0.569f, 0.55f);   // #4A7491
        private static readonly Color ColPillBg = new Color(0.071f, 0.137f, 0.200f, 0.96f);   // #122333
        private static readonly Color ColClaimGreen = new Color(0.063f, 0.725f, 0.506f, 1f);  // #10B981
        private static readonly Color ColDoneSlate = new Color(0.165f, 0.278f, 0.349f, 1f);
        private static readonly Color ColLockedSlate = new Color(0.149f, 0.204f, 0.259f, 1f); // #263442
        private static readonly Color ColSub = new Color(0.749f, 0.831f, 0.902f, 1f);         // #BFD4E6

        private GameObject _root;
        private RectTransform _content;
        private readonly List<CardView> _pool = new List<CardView>(8);
        private bool _built;

        public static AchievementPanelUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;

            var existing = parent.GetComponent<AchievementPanelUI>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            Instance = parent.gameObject.AddComponent<AchievementPanelUI>();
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

        private void OnEnable()
        {
            if (AchievementManager.EnsureInstance() != null)
                AchievementManager.Instance.OnAchievementsChanged += HandleAchievementsChanged;
        }

        private void OnDisable()
        {
            if (AchievementManager.Instance != null)
                AchievementManager.Instance.OnAchievementsChanged -= HandleAchievementsChanged;
        }

        private void HandleAchievementsChanged()
        {
            if (_root != null && _root.activeInHierarchy)
                RefreshCards();
        }

        public void OpenPanel()
        {
            AchievementManager.EnsureInstance()?.RefreshProgress();
            if (!_built) BuildUI();
            if (_root != null)
            {
                _root.SetActive(true);
                _root.transform.SetAsLastSibling();
            }
            RefreshCards();
        }

        public void ClosePanel()
        {
            AudioManager.Instance?.PlayClick();
            if (_root != null) _root.SetActive(false);
        }

        private void BuildUI()
        {
            _built = true;
            _root = new GameObject("Achievement_Panel_Overlay", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
            _root.transform.SetParent(transform, false);
            UIStyleHelper.SetAnchors(_root.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

            Canvas c = _root.GetComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 62;

            Image bg = _root.GetComponent<Image>();
            bg.color = ColBackdrop;

            // Header (#14283B + #4A7491 alt cizgi)
            Image header = UIStyleHelper.CreatePanel(_root.transform, "Header", ColHeader, null,
                new Vector2(0f, 0.89f), new Vector2(1f, 1f), false);
            header.raycastTarget = false;
            UIStyleHelper.CreatePanel(header.transform, "Divider", ColBorder, null,
                new Vector2(0f, 0f), new Vector2(1f, 0.03f), false);

            Image iconChip = UIStyleHelper.CreatePanel(header.transform, "IconChip", new Color(0.169f, 0.612f, 0.949f, 0.22f),
                UIKenneySkin.RoundedRectSprite, new Vector2(0.035f, 0.20f), new Vector2(0.145f, 0.80f), false);
            iconChip.type = Image.Type.Sliced;
            iconChip.raycastTarget = false;
            Image ico = UIKenneyIcons.PlaceIcon(iconChip.transform, "trophy", new Color(0.965f, 0.725f, 0.231f, 1f),
                new Vector2(0.16f, 0.16f), new Vector2(0.84f, 0.84f), "TrophyIcon");
            if (ico != null) ico.raycastTarget = false;

            Text title = UIStyleHelper.CreateLabel(header.transform, "Title", "BAŞARIMLAR", 24, 32,
                Color.white, TextAnchor.MiddleLeft, new Vector2(0.17f, 0.45f), new Vector2(0.82f, 0.86f), UIFontWeight.Bold);
            title.raycastTarget = false;

            Text sub = UIStyleHelper.CreateLabel(header.transform, "Subtitle", "Koleksiyon Rozetleri & Elmas Ödülleri", 15, 22,
                ColSub, TextAnchor.MiddleLeft, new Vector2(0.17f, 0.14f), new Vector2(0.82f, 0.46f), UIFontWeight.Regular);
            sub.raycastTarget = false;

            Button btnClose = UIStyleHelper.CreateButton(header.transform, "Btn_Close", "X",
                new Color(0.910f, 0.298f, 0.298f, 1f), UIKenneySkin.RoundedRectSprite,
                new Vector2(0.855f, 0.24f), new Vector2(0.965f, 0.76f), out Text closeLbl, 20, 26);
            if (closeLbl != null) { closeLbl.color = Color.white; closeLbl.font = UITheme.FontBold; }
            btnClose.onClick.AddListener(ClosePanel);

            _content = UIStyleHelper.CreateScrollView(_root.transform, "Achievement_Scroll",
                new Vector2(0.025f, 0.025f), new Vector2(0.975f, 0.875f), ColBackdrop);
        }

        private void RefreshCards()
        {
            var mgr = AchievementManager.EnsureInstance();
            if (mgr == null || _content == null) return;

            var list = mgr.GetAll();
            const float cardH = 148f;
            const float gap = 14f;

            for (int i = 0; i < list.Count; i++)
            {
                AchievementEntry e = list[i];
                CardView v = GetOrCreateCard(i);
                v.Root.SetActive(true);
                v.Rect.anchoredPosition = new Vector2(0f, -i * (cardH + gap) - 8f);
                v.Rect.sizeDelta = new Vector2(0f, cardH);

                v.Title.text = e.title;
                v.Desc.text = e.description;

                float ratio = e.target > 0 ? Mathf.Clamp01((float)e.progress / e.target) : 0f;
                UIStyleHelper.SetAnchors(v.ProgFill.rectTransform, Vector2.zero, new Vector2(ratio, 1f));
                v.ProgFill.color = e.isCompleted ? ColClaimGreen : new Color(0.169f, 0.612f, 0.949f, 1f);
                v.ProgLabel.text = $"{e.progress} / {e.target}";

                v.BadgeBg.color = e.isCompleted
                    ? new Color(0.965f, 0.725f, 0.231f, 0.92f)
                    : new Color(0.149f, 0.204f, 0.259f, 0.95f);

                v.ActionBtn.onClick.RemoveAllListeners();
                if (e.isClaimed)
                {
                    v.ActionBg.color = ColDoneSlate;
                    v.ActionLabel.text = "ALINDI";
                    v.ActionLabel.color = ColSub;
                    v.ActionBtn.interactable = false;
                }
                else if (e.isCompleted)
                {
                    string capturedId = e.id;
                    v.ActionBg.color = ColClaimGreen;
                    v.ActionLabel.text = $"ÖDÜL AL\n+{e.gemReward} Elmas";
                    v.ActionLabel.color = Color.white;
                    v.ActionBtn.interactable = true;
                    v.ActionBtn.onClick.AddListener(() =>
                    {
                        AchievementManager.Instance?.ClaimAchievement(capturedId);
                        RefreshCards();
                    });
                }
                else
                {
                    v.ActionBg.color = ColLockedSlate;
                    v.ActionLabel.text = $"KİLİTLİ\n+{e.gemReward} Elmas";
                    v.ActionLabel.color = ColSub;
                    v.ActionBtn.interactable = false;
                }
            }

            for (int i = list.Count; i < _pool.Count; i++)
                _pool[i].Root.SetActive(false);

            _content.sizeDelta = new Vector2(0f, Mathf.Max(400f, list.Count * (cardH + gap) + 24f));
        }

        private CardView GetOrCreateCard(int index)
        {
            if (index < _pool.Count) return _pool[index];

            GameObject go = new GameObject($"AchCard_{index}", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_content, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);

            Image bg = go.GetComponent<Image>();
            bg.sprite = UIKenneySkin.RoundedRectSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ColCardBg;
            bg.raycastTarget = false;
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = ColBorder;
            ol.effectDistance = new Vector2(1.2f, -1.2f);

            Image badgeBg = UIStyleHelper.CreatePanel(go.transform, "Badge", ColLockedSlate, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.025f, 0.22f), new Vector2(0.145f, 0.78f), false);
            badgeBg.type = Image.Type.Sliced;
            badgeBg.raycastTarget = false;
            Image bIco = UIKenneyIcons.PlaceIcon(badgeBg.transform, "star", Color.white,
                new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.8f), "StarIco");
            if (bIco != null) bIco.raycastTarget = false;

            Text title = UIStyleHelper.CreateLabel(go.transform, "Title", "", 19, 25, Color.white,
                TextAnchor.MiddleLeft, new Vector2(0.165f, 0.62f), new Vector2(0.70f, 0.90f), UIFontWeight.Bold);
            title.raycastTarget = false;

            Text desc = UIStyleHelper.CreateLabel(go.transform, "Desc", "", 14, 18, ColSub,
                TextAnchor.MiddleLeft, new Vector2(0.165f, 0.36f), new Vector2(0.70f, 0.62f), UIFontWeight.Regular);
            desc.raycastTarget = false;

            Image barBg = UIStyleHelper.CreatePanel(go.transform, "ProgBg", ColPillBg, UIKenneySkin.PillSprite,
                new Vector2(0.165f, 0.12f), new Vector2(0.70f, 0.33f), false);
            barBg.type = Image.Type.Sliced;
            barBg.raycastTarget = false;
            Image barFill = UIStyleHelper.CreatePanel(barBg.transform, "ProgFill", ColClaimGreen, UIKenneySkin.PillSprite,
                Vector2.zero, new Vector2(0.5f, 1f), false);
            barFill.type = Image.Type.Sliced;
            barFill.raycastTarget = false;
            Text barLbl = UIStyleHelper.CreateLabel(barBg.transform, "ProgLbl", "0 / 100", 13, 16, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, UIFontWeight.Bold);
            barLbl.raycastTarget = false;

            Button btn = UIStyleHelper.CreateButton(go.transform, "Btn_Claim", "KİLİTLİ", ColLockedSlate, UIKenneySkin.PillSprite,
                new Vector2(0.725f, 0.22f), new Vector2(0.975f, 0.78f), out Text btnLbl, 14, 19);
            if (btnLbl != null) { btnLbl.color = Color.white; btnLbl.font = UITheme.FontBold; }
            btn.gameObject.AddComponent<UIButtonFeedback>();

            var v = new CardView
            {
                Root = go, Rect = rt, Title = title, Desc = desc,
                ProgFill = barFill, ProgLabel = barLbl,
                ActionBtn = btn, ActionBg = btn.GetComponent<Image>(), ActionLabel = btnLbl,
                BadgeBg = badgeBg
            };
            _pool.Add(v);
            return v;
        }
    }
}
