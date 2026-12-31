using System.Collections.Generic;
using CourierEmpire.Audio;
using CourierEmpire.Social;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Modern mavi temali, 4 sekmeli Klan / Ittifak ekrani.
    /// - Klan yoksa: Klan Kur veya Hazir Klanlara Katil
    /// - Klan varsa: GENEL • UYELER • GOREV • SOHBET
    /// </summary>
    public class ClanModalUI : MonoBehaviour
    {
        public static ClanModalUI Instance { get; private set; }

        private GameObject _root;
        private GameObject _joinView;
        private GameObject _clanView;
        private RectTransform _joinScroll;
        private RectTransform _clanScroll;
        private readonly Button[] _tabs = new Button[4];
        private readonly Image[] _tabBgs = new Image[4];
        private readonly List<GameObject> _dynamic = new List<GameObject>(24);
        private InputField _inputClanName;
        private InputField _inputClanTag;
        private InputField _inputChat;
        private int _activeTab; // 0=Genel, 1=Uyeler, 2=Gorev, 3=Sohbet
        private bool _built;
        private bool _subscribed;

        public static ClanModalUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;
            ClanModalUI ui = parent.GetComponent<ClanModalUI>();
            if (ui == null) ui = parent.gameObject.AddComponent<ClanModalUI>();
            Instance = ui;
            return ui;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (_subscribed && ClanManager.Instance != null)
                ClanManager.Instance.OnClanStateChanged -= RefreshIfOpen;
            if (Instance == this) Instance = null;
        }

        public void OpenClan()
        {
            var mgr = ClanManager.EnsureInstance();
            if (!_subscribed)
            {
                mgr.OnClanStateChanged += RefreshIfOpen;
                _subscribed = true;
            }
            if (!_built) BuildUI();
            RefreshView();
            _root.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_root, 0.20f);
        }

        public void CloseClan()
        {
            if (_root != null && _root.activeSelf)
                UISmoothAnimator.Close(_root, 0.14f);
        }

        private void RefreshIfOpen()
        {
            if (_root != null && _root.activeInHierarchy) RefreshView();
        }

        private void BuildUI()
        {
            _built = true;
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;
            Sprite smoothSpr = UIKenneySkin.ButtonFlat != null ? UIKenneySkin.ButtonFlat : UIKenneySkin.CardSurface;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Clan_Modal", new Color(0.04f, 0.07f, 0.13f, 0.74f), null,
                Vector2.zero, Vector2.one, true);
            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 82;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Image dismiss = UIStyleHelper.CreatePanel(scrim.transform, "Dismiss", new Color(0f, 0f, 0f, 0f), null, Vector2.zero, Vector2.one, true);
            Button dBtn = dismiss.gameObject.AddComponent<Button>();
            dBtn.transition = Selectable.Transition.None;
            dBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); CloseClan(); });

            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "ClanCard", ModernPalette.SurfaceBg, smoothSpr,
                new Vector2(0.025f, 0.05f), new Vector2(0.975f, 0.95f), true);
            card.pixelsPerUnitMultiplier = 0.90f;
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            KeyboardShiftHelper kb = card.gameObject.AddComponent<KeyboardShiftHelper>();
            kb.Configure(card.rectTransform, 0.10f);

            ModernUIKit.CreateModernHeader(
                card.transform, "KLANLAR", "Birlik • Avantajlar • Haftalık Görev", "users", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); CloseClan(); },
                new Vector2(0.02f, 0.89f), new Vector2(0.98f, 0.985f));

            // 1. KLAN YOKSA: Kur & Katil Ekrani
            _joinView = new GameObject("JoinView", typeof(RectTransform));
            _joinView.transform.SetParent(card.transform, false);
            UIStyleHelper.SetAnchors(_joinView.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0.88f));

            Image createBox = UIStyleHelper.CreatePanel(
                _joinView.transform, "CreateBox", ModernPalette.HeaderNavy, smoothSpr,
                new Vector2(0.03f, 0.72f), new Vector2(0.97f, 0.97f), false);
            createBox.pixelsPerUnitMultiplier = 0.95f;

            UIStyleHelper.CreateLabel(createBox.transform, "Hdr", $"YENİ KLAN KUR (₺{ClanManager.CreateClanCost:N0})",
                16, 21, ModernPalette.AmberGold, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.68f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);

            _inputClanName = MakeInput(createBox.transform, "ClanName", "Klan adı...", new Vector2(0.04f, 0.36f), new Vector2(0.68f, 0.64f));
            _inputClanTag = MakeInput(createBox.transform, "ClanTag", "TAG", new Vector2(0.70f, 0.36f), new Vector2(0.96f, 0.64f), 4);

            Button btnCreate = ModernUIKit.CreateModernButton(
                createBox.transform, "BtnCreate", "KLAN KUR",
                ModernButtonVariant.Repair, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.32f),
                out _, "plus", true, 15, 20);
            btnCreate.onClick.AddListener(() =>
            {
                if (ClanManager.EnsureInstance().TryCreateClan(_inputClanName.text, _inputClanTag.text, out string err))
                    UIManager.Instance?.ShowToast("Klanın kuruldu! Tebrikler Lider.", isWarning: false);
                else
                    UIManager.Instance?.ShowToast(err, isWarning: true);
            });

            _joinScroll = UIStyleHelper.CreateScrollView(
                _joinView.transform, "PresetScroll",
                new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.70f),
                new Color(0f, 0f, 0f, 0f));

            // 2. KLAN VARSA: 4 Sekmeli Yonetim Ekrani
            _clanView = new GameObject("ClanView", typeof(RectTransform));
            _clanView.transform.SetParent(card.transform, false);
            UIStyleHelper.SetAnchors(_clanView.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0.88f));

            string[] tabTitles = { "GENEL", "ÜYELER", "GÖREV", "SOHBET" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float x0 = 0.03f + i * 0.238f;
                _tabs[i] = ModernUIKit.CreateModernButton(
                    _clanView.transform, $"ClanTab_{i}", tabTitles[i],
                    i == 0 ? ModernButtonVariant.Upgrade : ModernButtonVariant.Secondary,
                    new Vector2(x0, 0.90f), new Vector2(x0 + 0.226f, 0.985f),
                    out _, null, true, 13, 17);
                _tabBgs[i] = _tabs[i].GetComponent<Image>();
                _tabs[i].onClick.AddListener(() =>
                {
                    AudioManager.Instance?.PlayClick();
                    _activeTab = idx;
                    RefreshView();
                });
            }

            _clanScroll = UIStyleHelper.CreateScrollView(
                _clanView.transform, "ClanScroll",
                new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.88f),
                new Color(0f, 0f, 0f, 0f));

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private InputField MakeInput(Transform parent, string name, string placeholder, Vector2 min, Vector2 max, int maxLen = 22)
        {
            Image bg = UIStyleHelper.CreatePanel(parent, name, Color.white, UIKenneySkin.PillSprite, min, max, true);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 1.0f;
            Outline outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.561f, 0.651f, 0.749f, 0.85f);
            outline.effectDistance = new Vector2(1.25f, -1.25f);

            Text ph = UIStyleHelper.CreateLabel(bg.transform, "Ph", placeholder, 13, 18, new Color(0.392f, 0.455f, 0.545f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), UIFontWeight.Regular);
            ph.raycastTarget = false;
            Text tx = UIStyleHelper.CreateLabel(bg.transform, "Tx", "", 13, 18, new Color(0.078f, 0.153f, 0.243f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), UIFontWeight.SemiBold);
            tx.raycastTarget = false;
            InputField inf = bg.gameObject.AddComponent<InputField>();
            inf.targetGraphic = bg;
            inf.placeholder = ph;
            inf.textComponent = tx;
            inf.characterLimit = maxLen;
            return inf;
        }

        private void ClearDynamic()
        {
            for (int i = 0; i < _dynamic.Count; i++)
                if (_dynamic[i] != null) Destroy(_dynamic[i]);
            _dynamic.Clear();
        }

        private void RefreshView()
        {
            ClearDynamic();
            var mgr = ClanManager.EnsureInstance();
            bool inClan = mgr.IsInClan;
            _joinView.SetActive(!inClan);
            _clanView.SetActive(inClan);

            if (!inClan)
            {
                BuildPresetList(mgr);
                return;
            }

            for (int i = 0; i < 4; i++)
                if (_tabBgs[i] != null)
                    _tabBgs[i].color = i == _activeTab ? ModernPalette.UpgradeBlue : ModernPalette.SecondaryGray;

            float y = -10f;
            switch (_activeTab)
            {
                case 0: y = BuildOverviewTab(mgr, y); break;
                case 1: y = BuildMembersTab(mgr, y); break;
                case 2: y = BuildMissionTab(mgr, y); break;
                case 3: y = BuildChatTab(mgr, y); break;
            }
            _clanScroll.sizeDelta = new Vector2(0f, Mathf.Max(280f, Mathf.Abs(y) + 20f));
        }

        private void BuildPresetList(ClanManager mgr)
        {
            float y = -8f;
            const float rowH = 148f;
            const float gap = 12f;
            for (int i = 0; i < mgr.PresetClans.Count; i++)
            {
                var p = mgr.PresetClans[i];
                string cid = p.clanId;
                GameObject row = ModernUIKit.CreateModernCard(_joinScroll, $"Preset_{i}", y, rowH, ModernPalette.CardWhite);
                UIStyleHelper.CreateLabel(row.transform, "Title", $"[{p.tag}] {p.clanName}", 16, 21, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.03f, 0.56f), new Vector2(0.68f, 0.92f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(row.transform, "Sub", $"Sv.{p.level}  •  Üye: {p.memberCount}/{p.maxMembers}  •  Gerekli: Sv.{p.minLevelReq}",
                    13, 17, new Color(0.627f, 0.878f, 0.937f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.03f, 0.14f), new Vector2(0.68f, 0.54f), UIFontWeight.Regular);

                Button btnJoin = ModernUIKit.CreateModernButton(row.transform, "BtnJoin", "KATIL",
                    ModernButtonVariant.Upgrade, new Vector2(0.70f, 0.18f), new Vector2(0.97f, 0.82f),
                    out _, null, true, 14, 18);
                btnJoin.onClick.AddListener(() =>
                {
                    if (mgr.TryJoinPreset(cid, out string err))
                        UIManager.Instance?.ShowToast($"{p.clanName} klanına katıldın!", isWarning: false);
                    else
                        UIManager.Instance?.ShowToast(err, isWarning: true);
                });
                _dynamic.Add(row);
                y -= (rowH + gap);
            }
            _joinScroll.sizeDelta = new Vector2(0f, Mathf.Abs(y) + 16f);
        }

        private float BuildOverviewTab(ClanManager mgr, float y)
        {
            var s = mgr.State;
            GameObject hero = ModernUIKit.CreateModernCard(_clanScroll, "ClanHero", y, 210f, ModernPalette.HeaderNavy);
            UIStyleHelper.CreateLabel(hero.transform, "Name", $"[{s.tag}] {s.clanName}", 20, 26, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.66f), new Vector2(0.72f, 0.92f), UIFontWeight.Bold);
            UIStyleHelper.CreateLabel(hero.transform, "Lvl", $"Klan Sv.{s.clanLevel}", 15, 20, ModernPalette.AmberGold, TextAnchor.MiddleRight,
                new Vector2(0.72f, 0.66f), new Vector2(0.96f, 0.92f), UIFontWeight.Regular);
            UIStyleHelper.CreateLabel(hero.transform, "Motto", $"Hazine: ₺{s.treasury:N0}  •  Üye: {s.members.Count}/{ClanManager.MaxMembers}",
                14, 18, new Color(0.627f, 0.878f, 0.937f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.40f), new Vector2(0.96f, 0.64f), UIFontWeight.Regular);
            float xpNorm = Mathf.Clamp01(mgr.XpToNextLevel > 0 ? (float)s.clanXp / mgr.XpToNextLevel : 1f);
            ModernUIKit.CreateModernProgressBar(hero.transform, "ClanXpBar", xpNorm, ModernPalette.UpgradeBlue,
                new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.34f), false);
            _dynamic.Add(hero);
            y -= 224f;

            // Avantajlar
            GameObject perks = ModernUIKit.CreateModernCard(_clanScroll, "ClanPerks", y, 180f, ModernPalette.CardWhite);
            UIStyleHelper.CreateLabel(perks.transform, "Hdr", "KLAN AVANTAJLARI", 15, 20, ModernPalette.AmberGold, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);
            string perkText =
                $"• Gelir Bonusu: +%{mgr.IncomeBonusPercent:0}\n" +
                $"• Yakıt İndirimi: -%{mgr.FuelDiscountPercent:0} (Sv.2+)   •   Bakım: -%{mgr.MaintenanceDiscountPercent:0} (Sv.4+)\n" +
                $"• XP Bonusu: +%{mgr.XpBonusPercent:0} (Sv.8+)";
            UIStyleHelper.CreateLabel(perks.transform, "Body", perkText, 14, 18, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.70f), UIFontWeight.Regular);
            _dynamic.Add(perks);
            y -= 194f;

            // Bagis & Ayril butonlari
            GameObject actions = ModernUIKit.CreateModernCard(_clanScroll, "ClanActions", y, 120f, ModernPalette.HeaderNavy);
            Button btnDonate = ModernUIKit.CreateModernButton(actions.transform, "BtnDonate", $"BAĞIŞ (₺{ClanManager.DonateAmount:N0})",
                ModernButtonVariant.Repair, new Vector2(0.03f, 0.16f), new Vector2(0.58f, 0.84f), out _, "coin", true, 14, 18);
            btnDonate.onClick.AddListener(() =>
            {
                if (mgr.TryDonate(out string err))
                    UIManager.Instance?.ShowToast("Bağış yapıldı! +120 Klan XP", isWarning: false);
                else
                    UIManager.Instance?.ShowToast(err, isWarning: true);
            });

            Button btnLeave = ModernUIKit.CreateModernButton(actions.transform, "BtnLeave", "AYRIL",
                ModernButtonVariant.Danger, new Vector2(0.61f, 0.16f), new Vector2(0.97f, 0.84f), out _, null, true, 14, 18);
            btnLeave.onClick.AddListener(() =>
            {
                mgr.LeaveClan();
                UIManager.Instance?.ShowToast("Klandan ayrıldın.", isWarning: false);
            });
            _dynamic.Add(actions);
            return y - 134f;
        }

        private float BuildMembersTab(ClanManager mgr, float y)
        {
            var me = mgr.GetPlayerMember();
            bool isLeader = me != null && me.role == ClanRole.Leader;
            for (int i = 0; i < mgr.State.members.Count; i++)
            {
                var m = mgr.State.members[i];
                string roleStr = m.role == ClanRole.Leader ? "LİDER" : (m.role == ClanRole.Officer ? "YARDIMCI" : "ÜYE");
                Color bg = m.isPlayer ? new Color(0.000f, 0.353f, 0.612f, 1f) : ModernPalette.CardWhite;
                GameObject row = ModernUIKit.CreateModernCard(_clanScroll, $"Mem_{i}", y, 118f, bg);
                UIStyleHelper.CreateLabel(row.transform, "Name", $"{m.name}  ({roleStr})", 16, 20, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.04f, 0.52f), new Vector2(0.64f, 0.92f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(row.transform, "Sub", $"Sv.{m.level}  •  Katkı: {m.contribution:N0}", 13, 17,
                    new Color(0.627f, 0.878f, 0.937f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.04f, 0.12f), new Vector2(0.64f, 0.50f), UIFontWeight.Regular);

                if (isLeader && !m.isPlayer)
                {
                    string mid = m.memberId;
                    Button btnRole = ModernUIKit.CreateModernButton(row.transform, "BtnRole", "YETKİ",
                        ModernButtonVariant.Upgrade, new Vector2(0.66f, 0.18f), new Vector2(0.81f, 0.82f), out _, null, true, 11, 14);
                    btnRole.onClick.AddListener(() => mgr.TryToggleOfficerRole(mid));
                    Button btnKick = ModernUIKit.CreateModernButton(row.transform, "BtnKick", "AT",
                        ModernButtonVariant.Danger, new Vector2(0.83f, 0.18f), new Vector2(0.97f, 0.82f), out _, null, true, 11, 14);
                    btnKick.onClick.AddListener(() => mgr.TryKickMember(mid));
                }
                _dynamic.Add(row);
                y -= 130f;
            }
            return y;
        }

        private float BuildMissionTab(ClanManager mgr, float y)
        {
            var s = mgr.State;
            float norm = Mathf.Clamp01(s.weeklyMissionTarget > 0 ? (float)s.weeklyMissionProgress / s.weeklyMissionTarget : 0f);
            GameObject card = ModernUIKit.CreateModernCard(_clanScroll, "WeeklyMission", y, 240f, ModernPalette.HeaderNavy);
            UIStyleHelper.CreateLabel(card.transform, "Hdr", "HAFTALIK KLAN GÖREVİ", 17, 22, ModernPalette.AmberGold, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.74f), new Vector2(0.96f, 0.94f), UIFontWeight.Bold);
            UIStyleHelper.CreateLabel(card.transform, "Desc", $"Klan Teslimat & Bağış Hedefi: {s.weeklyMissionProgress:N0} / {s.weeklyMissionTarget:N0}",
                15, 19, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.50f), new Vector2(0.96f, 0.72f), UIFontWeight.Regular);
            ModernUIKit.CreateModernProgressBar(card.transform, "MBar", norm, ModernPalette.RepairGreen,
                new Vector2(0.04f, 0.34f), new Vector2(0.96f, 0.48f), false);

            bool canClaim = mgr.CanClaimWeeklyMission;
            string btnLbl = s.weeklyMissionClaimed ? "ÖDÜL ALINDI" : (canClaim ? "ÖDÜLÜ AL!" : "DEVAM EDİYOR");
            Button btn = ModernUIKit.CreateModernButton(card.transform, "BtnClaimMission", btnLbl,
                canClaim ? ModernButtonVariant.Repair : ModernButtonVariant.Disabled,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.28f), out _, canClaim ? "trophy" : null, canClaim, 15, 20);
            if (canClaim)
            {
                btn.onClick.AddListener(() =>
                {
                    if (mgr.TryClaimWeeklyMission(out double cash, out int gems, out int xp))
                        UIManager.Instance?.ShowInfoToast($"Klan Ödülü: +₺{cash:N0}, +{gems} Elmas, +{xp} XP!");
                });
            }
            _dynamic.Add(card);
            return y - 254f;
        }

        private float BuildChatTab(ClanManager mgr, float y)
        {
            GameObject sendRow = ModernUIKit.CreateModernCard(_clanScroll, "ChatInputRow", y, 104f, ModernPalette.HeaderNavy);
            _inputChat = MakeInput(sendRow.transform, "ChatInput", "Klan sohbetine yaz...", new Vector2(0.03f, 0.16f), new Vector2(0.73f, 0.84f), 90);
            Button btnSend = ModernUIKit.CreateModernButton(sendRow.transform, "BtnSend", "GÖNDER",
                ModernButtonVariant.Upgrade, new Vector2(0.75f, 0.16f), new Vector2(0.97f, 0.84f), out _, null, true, 13, 17);
            btnSend.onClick.AddListener(() =>
            {
                if (_inputChat != null && !string.IsNullOrWhiteSpace(_inputChat.text))
                {
                    mgr.SendChatMessage(_inputChat.text);
                    _inputChat.text = "";
                }
            });
            _dynamic.Add(sendRow);
            y -= 118f;

            for (int i = mgr.State.chat.Count - 1; i >= 0; i--)
            {
                var msg = mgr.State.chat[i];
                Color bg = msg.isSystem ? ModernPalette.HeaderNavy : ModernPalette.CardWhite;
                GameObject bubble = ModernUIKit.CreateModernCard(_clanScroll, $"Msg_{i}", y, 96f, bg);
                UIStyleHelper.CreateLabel(bubble.transform, "Meta", $"{msg.sender}  •  {msg.timeLabel}", 11, 14,
                    msg.isSystem ? ModernPalette.AmberGold : new Color(0.627f, 0.878f, 0.937f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.04f, 0.58f), new Vector2(0.96f, 0.92f), UIFontWeight.Bold);
                UIStyleHelper.CreateLabel(bubble.transform, "Body", msg.message, 14, 18,
                    new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                    new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.56f), UIFontWeight.Regular);
                _dynamic.Add(bubble);
                y -= 106f;
            }
            return y;
        }
    }
}
