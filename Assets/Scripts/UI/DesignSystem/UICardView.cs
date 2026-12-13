using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Tum ekranlarda (Filo, Soforler, Oto Yikama, Yoneticiler, Sehir, Finans, Modallar)
    /// kullanilan tek ortak, havuzlanabilir (pooled) modern mobil kart bileseni.
    /// </summary>
    public sealed class UICardView
    {
        public GameObject Root;
        public RectTransform Rect;
        public Image Background;
        public GameObject IconFrame;
        public Image IconFrameBg;
        public Image IconImage;
        public UITextHandle Title;
        public UITextHandle Subtitle;
        public GameObject BadgeRoot;
        public Image BadgeBg;
        public UITextHandle BadgeLabel;
        public GameObject ProgressRoot;
        public Image ProgressFill;
        public UITextHandle ProgressLabel;
        public Button PrimaryButton;
        public Image PrimaryButtonBg;
        public UITextHandle PrimaryButtonLabel;
        public Button SecondaryButton;
        public Image SecondaryButtonBg;
        public UITextHandle SecondaryButtonLabel;

        // Para degisimi gibi sik olaylarda 0-GC hizli durum guncellemesi icin meta veri
        public bool IsPurchaseRow;
        public double RequiredCost;
        public UIButtonVariant ActivePurchaseVariant = UIButtonVariant.Purchase;

        public static UICardView GetOrCreate(List<UICardView> pool, RectTransform parent, int index, string prefix = "UI_Card")
        {
            if (index < pool.Count) return pool[index];

            var theme = UITheme.Current;
            GameObject go = new GameObject($"{prefix}_{index}");
            go.transform.SetParent(parent, false);

            Image bg = go.AddComponent<Image>();
            bg.sprite = UISpriteKit.Card;
            bg.type = Image.Type.Sliced;
            bg.color = theme.cardBackground;
            bg.raycastTarget = false;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.01f, 1f);
            rt.anchorMax = new Vector2(0.99f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);

            // Ikon cercevesi (yumusak yuvarlak rozet)
            Image iconFrameBg = UIStyleHelper.CreatePanel(
                go.transform, "IconFrame", theme.cardMuted, UISpriteKit.CardFlat,
                new Vector2(0.025f, 0.16f), new Vector2(0.155f, 0.84f), false);

            Image iconImg = UIStyleHelper.CreatePanel(
                iconFrameBg.transform, "Icon", Color.white, null,
                new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.90f), false);
            iconImg.preserveAspect = true;

            // Baslik & Alt Metin
            UITextHandle title = UIStyleHelper.CreateText(
                go.transform, "Title", "", UITextRole.H3, theme.textHeading,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.54f), new Vector2(0.60f, 0.92f));

            UITextHandle sub = UIStyleHelper.CreateText(
                go.transform, "Subtitle", "", UITextRole.Caption, theme.textMuted,
                TextAnchor.MiddleLeft, new Vector2(0.03f, 0.10f), new Vector2(0.60f, 0.52f));

            // Opsiyonel durum rozeti (orn: "AKTIF", "COK KIRLI")
            Image badgeBg = UIStyleHelper.CreatePanel(
                go.transform, "Badge", theme.primary, UISpriteKit.Pill,
                new Vector2(0.46f, 0.68f), new Vector2(0.63f, 0.92f), false);
            UITextHandle badgeLbl = UIStyleHelper.CreateText(
                badgeBg.transform, "Lbl", "", UITextRole.Micro, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.96f));
            badgeBg.gameObject.SetActive(false);

            // Opsiyonel ilerleme cubugu
            Image progBg = UIStyleHelper.CreatePanel(
                go.transform, "ProgressBg", theme.cardMuted, UISpriteKit.Pill,
                new Vector2(0.03f, 0.10f), new Vector2(0.58f, 0.32f), false);
            Image progFill = UIStyleHelper.CreatePanel(
                progBg.transform, "ProgressFill", theme.primaryLight, UISpriteKit.Pill,
                Vector2.zero, new Vector2(0.25f, 1f), false);
            UITextHandle progLbl = UIStyleHelper.CreateText(
                progBg.transform, "ProgressLbl", "", UITextRole.Micro, theme.textHeading,
                TextAnchor.MiddleCenter, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
            progBg.gameObject.SetActive(false);

            // Birincil & Ikincil dokunsal butonlar
            Button pBtn = UIStyleHelper.CreateStyledButton(
                go.transform, "Btn_Primary", "", UIButtonVariant.Primary,
                new Vector2(0.62f, 0.14f), new Vector2(0.80f, 0.86f), out UITextHandle pLbl, UITextRole.Caption);

            Button sBtn = UIStyleHelper.CreateStyledButton(
                go.transform, "Btn_Secondary", "", UIButtonVariant.Secondary,
                new Vector2(0.815f, 0.14f), new Vector2(0.975f, 0.86f), out UITextHandle sLbl, UITextRole.Caption);

            var card = new UICardView
            {
                Root = go,
                Rect = rt,
                Background = bg,
                IconFrame = iconFrameBg.gameObject,
                IconFrameBg = iconFrameBg,
                IconImage = iconImg,
                Title = title,
                Subtitle = sub,
                BadgeRoot = badgeBg.gameObject,
                BadgeBg = badgeBg,
                BadgeLabel = badgeLbl,
                ProgressRoot = progBg.gameObject,
                ProgressFill = progFill,
                ProgressLabel = progLbl,
                PrimaryButton = pBtn,
                PrimaryButtonBg = pBtn.GetComponent<Image>(),
                PrimaryButtonLabel = pLbl,
                SecondaryButton = sBtn,
                SecondaryButtonBg = sBtn.GetComponent<Image>(),
                SecondaryButtonLabel = sLbl
            };

            pool.Add(card);
            return card;
        }

        public void Configure(
            int index,
            float height,
            float spacing,
            Color cardBgColor,
            Sprite icon,
            string title,
            string subtitle,
            bool showProgress = false,
            float progressValue = 0f,
            string progressText = "",
            Color? progressColor = null,
            string primaryText = "",
            UIButtonVariant primaryVariant = UIButtonVariant.Primary,
            bool primaryInteractable = true,
            UnityAction onPrimary = null,
            string secondaryText = "",
            UIButtonVariant secondaryVariant = UIButtonVariant.Secondary,
            bool secondaryInteractable = true,
            UnityAction onSecondary = null,
            string badgeText = "",
            Color? badgeColor = null)
        {
            float yTop = -index * (height + spacing) - 8f;
            Root.SetActive(true);
            Rect.anchoredPosition = new Vector2(0f, yTop);
            Rect.sizeDelta = new Vector2(0f, height);
            Background.color = cardBgColor;

            bool hasIcon = icon != null;
            IconFrame.SetActive(hasIcon);
            if (hasIcon) IconImage.sprite = icon;

            bool hasPrimary = !string.IsNullOrEmpty(primaryText);
            bool hasSecondary = !string.IsNullOrEmpty(secondaryText);

            float leftX = hasIcon ? 0.175f : 0.035f;
            float rightX = hasSecondary ? 0.565f : (hasPrimary ? 0.705f : 0.965f);

            bool hasBadge = !string.IsNullOrEmpty(badgeText);
            BadgeRoot.SetActive(hasBadge);
            if (hasBadge)
            {
                UIStyleHelper.SetAnchors(BadgeBg.rectTransform, new Vector2(rightX - 0.17f, 0.68f), new Vector2(rightX, 0.90f));
                BadgeBg.color = badgeColor ?? UITheme.Current.primary;
                BadgeLabel.Text = badgeText;
            }

            float titleRight = hasBadge ? (rightX - 0.18f) : rightX;
            UIStyleHelper.SetAnchors(Title.RectTransform, new Vector2(leftX, showProgress ? 0.62f : 0.52f), new Vector2(titleRight, 0.92f));
            UIStyleHelper.SetAnchors(Subtitle.RectTransform, new Vector2(leftX, showProgress ? 0.35f : 0.10f), new Vector2(rightX, showProgress ? 0.61f : 0.50f));

            Title.Text = title;
            Subtitle.Text = subtitle;

            ProgressRoot.SetActive(showProgress);
            if (showProgress)
            {
                UIStyleHelper.SetAnchors(ProgressRoot.GetComponent<RectTransform>(), new Vector2(leftX, 0.10f), new Vector2(rightX, 0.32f));
                UIStyleHelper.SetAnchors(ProgressFill.rectTransform, Vector2.zero, new Vector2(Mathf.Clamp(progressValue, 0.03f, 1f), 1f));
                ProgressFill.color = progressColor ?? UITheme.Current.primaryLight;
                ProgressLabel.Text = progressText;
            }

            if (hasPrimary && hasSecondary)
            {
                PrimaryButton.gameObject.SetActive(true);
                SecondaryButton.gameObject.SetActive(true);
                UIStyleHelper.SetAnchors(PrimaryButton.GetComponent<RectTransform>(), new Vector2(0.585f, 0.15f), new Vector2(0.775f, 0.85f));
                UIStyleHelper.SetAnchors(SecondaryButton.GetComponent<RectTransform>(), new Vector2(0.790f, 0.15f), new Vector2(0.970f, 0.85f));
            }
            else if (hasPrimary)
            {
                PrimaryButton.gameObject.SetActive(true);
                SecondaryButton.gameObject.SetActive(false);
                UIStyleHelper.SetAnchors(PrimaryButton.GetComponent<RectTransform>(), new Vector2(0.725f, 0.15f), new Vector2(0.970f, 0.85f));
            }
            else
            {
                PrimaryButton.gameObject.SetActive(false);
                SecondaryButton.gameObject.SetActive(false);
            }

            if (hasPrimary)
            {
                UIStyleHelper.ApplyButtonStyle(PrimaryButton, PrimaryButtonBg, PrimaryButtonLabel, primaryInteractable ? primaryVariant : UIButtonVariant.Disabled);
                PrimaryButton.interactable = primaryInteractable;
                PrimaryButtonLabel.Text = primaryText;
                PrimaryButton.onClick.RemoveAllListeners();
                if (onPrimary != null) PrimaryButton.onClick.AddListener(onPrimary);
            }

            if (hasSecondary)
            {
                UIStyleHelper.ApplyButtonStyle(SecondaryButton, SecondaryButtonBg, SecondaryButtonLabel, secondaryInteractable ? secondaryVariant : UIButtonVariant.Disabled);
                SecondaryButton.interactable = secondaryInteractable;
                SecondaryButtonLabel.Text = secondaryText;
                SecondaryButton.onClick.RemoveAllListeners();
                if (onSecondary != null) SecondaryButton.onClick.AddListener(onSecondary);
            }

            IsPurchaseRow = false;
            RequiredCost = 0;
        }
    }
}
