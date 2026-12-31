using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Simulation.Contracts;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Toplu Kurumsal Is Ilanlari (B2B Haftalik Sozlesme) icin pastel kart arayuzu.
    /// Update() icinde dongu kullanmaz; event tabanli guncellenir.
    /// </summary>
    public class CorporateContractUI : MonoBehaviour
    {
        public static CorporateContractUI Instance { get; private set; }

        private GameObject _root;
        private RectTransform _content;
        private readonly List<GameObject> _cards = new List<GameObject>(6);
        private bool _built;
        private bool _subscribed;

        public static CorporateContractUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;

            CorporateContractUI ui = parent.GetComponent<CorporateContractUI>();
            if (ui == null) ui = parent.gameObject.AddComponent<CorporateContractUI>();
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
            if (_subscribed && CorporateContractManager.Instance != null)
                CorporateContractManager.Instance.OnContractsChanged -= RefreshIfOpen;
            _subscribed = false;
            if (Instance == this) Instance = null;
        }

        public void OpenContracts()
        {
            var mgr = CorporateContractManager.EnsureInstance();
            mgr.EvaluateStatus();
            if (!_subscribed)
            {
                mgr.OnContractsChanged += RefreshIfOpen;
                _subscribed = true;
            }
            if (!_built) BuildUI();
            RefreshView();
            _root.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_root, 0.16f);
        }

        public void CloseContracts()
        {
            if (_root != null && _root.activeSelf)
                UISmoothAnimator.Close(_root, 0.12f);
        }

        private void RefreshIfOpen()
        {
            if (_root != null && _root.activeInHierarchy) RefreshView();
        }

        private void BuildUI()
        {
            _built = true;
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "CorporateContract_Modal", new Color(0.05f, 0.08f, 0.14f, 0.72f), null,
                Vector2.zero, Vector2.one, true);
            Button bgBtn = scrim.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); CloseContracts(); });

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 85;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Sprite cardSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "ContractsCard", ModernPalette.SurfaceBg, cardSpr,
                new Vector2(0.03f, 0.15f), new Vector2(0.97f, 0.85f), true);
            card.pixelsPerUnitMultiplier = 0.92f;
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            ModernUIKit.CreateModernHeader(
                card.transform, "KURUMSAL İLANLAR", "Toplu B2B sözleşmeleri • 7 gün", "company", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); CloseContracts(); },
                new Vector2(0.02f, 0.875f), new Vector2(0.98f, 0.982f));

            _content = UIStyleHelper.CreateScrollView(
                card.transform, "Contracts_Scroll",
                new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.855f),
                new Color(0f, 0f, 0f, 0f));

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private void ClearCards()
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i] != null) Destroy(_cards[i]);
            }
            _cards.Clear();
        }

        private void RefreshView()
        {
            ClearCards();
            var mgr = CorporateContractManager.EnsureInstance();
            Sprite cardSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : UIKenneySkin.CardSurface;

            float y = -8f;
            float gap = 14f;

            // Aktif sozlesme karti (varsa en ustte, genis & okunakli)
            if (mgr.HasActiveContract)
            {
                var act = mgr.ActiveContract;
                bool completed = mgr.IsActiveContractCompleted();
                float h = 290f;

                Image box = CreateCardRect(_content, "ActiveContractCard", ModernPalette.HeaderNavy, cardSpr, ref y, h, gap);
                box.pixelsPerUnitMultiplier = 0.92f;
                UIStyleHelper.CreateLabel(
                    box.transform, "StatusBadge", completed ? "TAMAMLANDI • ÖDÜL HAZIR" : "AKTİF SÖZLEŞME",
                    16, 21, DesignSystem.ColorTokens.Text.OnDark,
                    TextAnchor.MiddleLeft, new Vector2(0.045f, 0.78f), new Vector2(0.62f, 0.94f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(
                    box.transform, "Timer", mgr.GetRemainingTimeLabel(),
                    16, 21, ModernPalette.AmberGold,
                    TextAnchor.MiddleRight, new Vector2(0.58f, 0.78f), new Vector2(0.955f, 0.94f), UIFontWeight.Regular);

                UIStyleHelper.CreateLabel(
                    box.transform, "Title", $"{act.companyName} — {act.jobTitle}",
                    21, 27, new Color(1f, 1f, 0.941f, 1f),
                    TextAnchor.MiddleLeft, new Vector2(0.045f, 0.56f), new Vector2(0.955f, 0.77f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(
                    box.transform, "Req", $"{act.requiredVehicles}x Lv.{act.requiredVehicleLevel} Araç  •  7 Gün  •  ₺{act.rewardCash:N0} + {act.rewardXp:N0} XP",
                    17, 22, DesignSystem.ColorTokens.Text.OnDark,
                    TextAnchor.MiddleLeft, new Vector2(0.045f, 0.34f), new Vector2(0.955f, 0.55f), UIFontWeight.Regular);

                if (completed)
                {
                    Button claimBtn = ModernUIKit.CreateModernButton(
                        box.transform, "Btn_ClaimContract", $"ÖDÜLÜ AL (₺{act.rewardCash:N0})",
                        ModernButtonVariant.Repair,
                        new Vector2(0.045f, 0.08f), new Vector2(0.955f, 0.30f),
                        out _, "coin", true, 18, 24);
                    claimBtn.onClick.AddListener(() =>
                    {
                        if (mgr.TryClaimCompletedContract(out double cash, out int xp))
                            UIManager.Instance?.ShowInfoToast($"Kurumsal ödül alındı: +₺{cash:N0}, +{xp} XP!");
                    });
                }
                else
                {
                    Button cancelBtn = ModernUIKit.CreateModernButton(
                        box.transform, "Btn_CancelContract", "SÖZLEŞMEYİ İPTAL ET",
                        ModernButtonVariant.Danger,
                        new Vector2(0.045f, 0.08f), new Vector2(0.955f, 0.30f),
                        out _, null, true, 16, 21);
                    cancelBtn.onClick.AddListener(() =>
                    {
                        mgr.CancelActiveContract();
                        UIManager.Instance?.ShowInfoToast("Kurumsal sözleşme iptal edildi; araçlar serbest.");
                    });
                }
            }

            // Mevcut ilan havuzu (modern, ferah, buyuk yazili kartlar)
            var postings = mgr.Postings;
            for (int i = 0; i < postings.Count; i++)
            {
                CorporateContractPosting p = postings[i];
                string cid = p.contractId;
                float h = 258f;

                Image box = CreateCardRect(_content, $"Posting_{i}", ModernModalTheme.UnifiedCardBg, cardSpr, ref y, h, gap);
                box.pixelsPerUnitMultiplier = 0.92f;
                Outline boxOut = box.gameObject.AddComponent<Outline>();
                boxOut.effectColor = ModernModalTheme.UnifiedCardBorder;
                boxOut.effectDistance = new Vector2(1.25f, -1.25f);

                Text titleLbl = UIStyleHelper.CreateLabel(
                    box.transform, "Title", $"{p.companyName} — {p.jobTitle}",
                    22, 28, ModernModalTheme.UnifiedTitleInk,
                    TextAnchor.MiddleLeft, new Vector2(0.045f, 0.69f), new Vector2(0.955f, 0.93f), UIFontWeight.Bold);
                titleLbl.fontStyle = FontStyle.Bold;

                // Yuksek kontrastli sart rozeti (#DCE6F2 zemin + koyu lacivert kalin yazi)
                Image reqPill = UIStyleHelper.CreatePanel(
                    box.transform, "ReqPill", new Color(0.863f, 0.902f, 0.949f, 1f), UIKenneySkin.ButtonFlat,
                    new Vector2(0.045f, 0.44f), new Vector2(0.58f, 0.64f), false);
                reqPill.pixelsPerUnitMultiplier = 1.25f;
                Outline reqOut = reqPill.gameObject.AddComponent<Outline>();
                reqOut.effectColor = new Color(0.561f, 0.651f, 0.749f, 0.85f);
                reqOut.effectDistance = new Vector2(1f, -1f);
                Text reqLbl = UIStyleHelper.CreateLabel(
                    reqPill.transform, "Req", $"{p.requiredVehicles}x Lv.{p.requiredVehicleLevel} Araç  •  {p.durationDays} Gün",
                    17, 22, ModernModalTheme.UnifiedTitleInk,
                    TextAnchor.MiddleCenter, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);
                reqLbl.fontStyle = FontStyle.Bold;

                // Yuksek kontrastli odul satiri (koyu lacivert + zumrut yesil + kraliyet mavisi)
                Text rewLbl = UIStyleHelper.CreateLabel(
                    box.transform, "Reward",
                    $"<color=#14273E>Ödül:</color> <b><color=#047857>₺{p.rewardCash:N0}</color></b>  <color=#4B5F75>+</color>  <b><color=#1D4ED8>{p.rewardXp:N0} XP</color></b>",
                    20, 27, ModernModalTheme.UnifiedTitleInk,
                    TextAnchor.MiddleLeft, new Vector2(0.045f, 0.10f), new Vector2(0.62f, 0.36f), UIFontWeight.Bold);
                rewLbl.supportRichText = true;
                rewLbl.fontStyle = FontStyle.Bold;

                Button acceptBtn = ModernUIKit.CreateModernButton(
                    box.transform, "Btn_Accept", "KABUL ET",
                    mgr.HasActiveContract ? ModernButtonVariant.Disabled : ModernButtonVariant.Repair,
                    new Vector2(0.64f, 0.12f), new Vector2(0.955f, 0.42f),
                    out _, null, !mgr.HasActiveContract, 18, 24);
                acceptBtn.onClick.AddListener(() =>
                {
                    if (mgr.TryAcceptContract(cid, out string title, out string msg))
                        UIManager.Instance?.ShowInfoToast($"{p.companyName} sözleşmesi başladı! 10 araç tahsis edildi.");
                    else
                        WarningPopupUI.ShowWarning(title, msg);
                });
            }

            _content.sizeDelta = new Vector2(0f, Mathf.Abs(y) + 16f);
        }

        private Image CreateCardRect(Transform parent, string name, Color color, Sprite sprite, ref float yCursor, float height, float gap)
        {
            Image img = UIStyleHelper.CreatePanel(
                parent, name, color, sprite,
                new Vector2(0.01f, 1f), new Vector2(0.99f, 1f), false);
            RectTransform rt = img.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, yCursor);
            rt.sizeDelta = new Vector2(0f, height);
            ModernUIKit.AddSoftShadow(img.gameObject, -2f);
            yCursor -= (height + gap);
            _cards.Add(img.gameObject);
            return img;
        }
    }
}
