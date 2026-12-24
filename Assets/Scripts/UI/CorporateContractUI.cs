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
                scrim.transform, "ContractsCard", new Color(0.985f, 0.988f, 0.996f, 1f), cardSpr,
                new Vector2(0.04f, 0.13f), new Vector2(0.96f, 0.87f), true);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            ModernUIKit.CreateModernHeader(
                card.transform, "KURUMSAL İLANLAR", "10 araç • 7 gün • Toplu B2B ödül", "briefcase", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); CloseContracts(); },
                new Vector2(0f, 0.89f), new Vector2(1f, 1f));

            _content = UIStyleHelper.CreateScrollView(
                card.transform, "Contracts_Scroll",
                new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.87f),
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
            Sprite cardSpr = UIKenneySkin.CardOutline != null ? UIKenneySkin.CardOutline : UIKenneySkin.CardSurface;

            float y = -8f;
            float gap = 12f;

            // Aktif sozlesme karti (varsa en ustte)
            if (mgr.HasActiveContract)
            {
                var act = mgr.ActiveContract;
                bool completed = mgr.IsActiveContractCompleted();
                float h = 198f;

                Image box = CreateCardRect(_content, "ActiveContractCard", new Color(0.90f, 0.96f, 1f, 1f), cardSpr, ref y, h, gap);
                UIStyleHelper.CreateLabel(
                    box.transform, "StatusBadge", completed ? "TAMAMLANDI • ÖDÜL HAZIR" : "AKTİF SÖZLEŞME",
                    11, 14, completed ? ModernPalette.RepairGreen : ModernPalette.UpgradeBlue,
                    TextAnchor.MiddleLeft, new Vector2(0.04f, 0.78f), new Vector2(0.65f, 0.94f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(
                    box.transform, "Timer", mgr.GetRemainingTimeLabel(),
                    11, 14, ModernPalette.HeaderNavy,
                    TextAnchor.MiddleRight, new Vector2(0.55f, 0.78f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);

                UIStyleHelper.CreateLabel(
                    box.transform, "Title", $"{act.companyName} — {act.jobTitle}",
                    14, 18, ModernPalette.HeaderNavy,
                    TextAnchor.MiddleLeft, new Vector2(0.04f, 0.56f), new Vector2(0.96f, 0.76f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(
                    box.transform, "Req", $"{act.requiredVehicles}x Lv.{act.requiredVehicleLevel} Araç  •  7 Gün  •  Ödül: ₺{act.rewardCash:N0} + {act.rewardXp} XP",
                    12, 15, ModernPalette.TextMuted,
                    TextAnchor.MiddleLeft, new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.55f), UIFontWeight.SemiBold);

                if (completed)
                {
                    Button claimBtn = ModernUIKit.CreateModernButton(
                        box.transform, "Btn_ClaimContract", $"ÖDÜLÜ AL (₺{act.rewardCash:N0})",
                        ModernButtonVariant.Repair,
                        new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.32f),
                        out _, "coin", true, 13, 17);
                    claimBtn.onClick.AddListener(() =>
                    {
                        if (mgr.TryClaimCompletedContract(out double cash, out int xp))
                            UIManager.Instance?.ShowInfoToast($"Kurumsal ödül alındı: +₺{cash:N0}, +{xp} XP!");
                    });
                }
                else
                {
                    Button cancelBtn = ModernUIKit.CreateModernButton(
                        box.transform, "Btn_CancelContract", "SÖZLEŞMEYİ İPTAL ET (Araçları Serbest Bırak)",
                        ModernButtonVariant.Danger,
                        new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.32f),
                        out _, null, true, 11, 14);
                    cancelBtn.onClick.AddListener(() =>
                    {
                        mgr.CancelActiveContract();
                        UIManager.Instance?.ShowInfoToast("Kurumsal sözleşme iptal edildi; araçlar serbest.");
                    });
                }
            }

            // Mevcut ilan havuzu
            var postings = mgr.Postings;
            for (int i = 0; i < postings.Count; i++)
            {
                CorporateContractPosting p = postings[i];
                string cid = p.contractId;
                float h = 166f;

                Image box = CreateCardRect(_content, $"Posting_{i}", Color.white, cardSpr, ref y, h, gap);
                UIStyleHelper.CreateLabel(
                    box.transform, "Title", $"{p.companyName} — {p.jobTitle}",
                    14, 18, ModernPalette.HeaderNavy,
                    TextAnchor.MiddleLeft, new Vector2(0.04f, 0.70f), new Vector2(0.96f, 0.92f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(
                    box.transform, "Req", $"{p.requiredVehicles}x Lv.{p.requiredVehicleLevel} Araç  •  {p.durationDays} Gün",
                    12, 15, ModernPalette.UpgradeBlue,
                    TextAnchor.MiddleLeft, new Vector2(0.04f, 0.48f), new Vector2(0.96f, 0.68f), UIFontWeight.SemiBold);
                UIStyleHelper.CreateLabel(
                    box.transform, "Reward", $"Toplu Ödül: ₺{p.rewardCash:N0}  +  {p.rewardXp} XP",
                    12, 16, ModernPalette.RepairGreen,
                    TextAnchor.MiddleLeft, new Vector2(0.04f, 0.28f), new Vector2(0.62f, 0.48f), UIFontWeight.Bold);

                Button acceptBtn = ModernUIKit.CreateModernButton(
                    box.transform, "Btn_Accept", "KABUL ET",
                    ModernButtonVariant.Upgrade,
                    new Vector2(0.64f, 0.12f), new Vector2(0.96f, 0.46f),
                    out _, null, true, 12, 16);
                acceptBtn.interactable = !mgr.HasActiveContract;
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
