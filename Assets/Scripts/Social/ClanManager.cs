using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;

namespace CourierEmpire.Social
{
    public enum ClanRole
    {
        Member = 0,
        Officer = 1,
        Leader = 2
    }

    [Serializable]
    public class ClanMemberData
    {
        public string memberId;
        public string name;
        public int level;
        public ClanRole role;
        public int contribution;
        public bool isPlayer;
    }

    [Serializable]
    public class ClanChatEntry
    {
        public string sender;
        public string message;
        public string timeLabel;
        public bool isSystem;
    }

    [Serializable]
    public class ClanPresetInfo
    {
        public string clanId;
        public string clanName;
        public string tag;
        public int level;
        public int memberCount;
        public int maxMembers;
        public int minLevelReq;
        public string motto;
    }

    [Serializable]
    public class ClanSaveState
    {
        public bool inClan;
        public string clanId;
        public string clanName;
        public string tag;
        public string motto;
        public int clanLevel = 1;
        public int clanXp;
        public double treasury;
        public int weeklyMissionProgress;
        public int weeklyMissionTarget = 250;
        public bool weeklyMissionClaimed;
        public List<ClanMemberData> members = new List<ClanMemberData>();
        public List<ClanChatEntry> chat = new List<ClanChatEntry>();
    }

    /// <summary>
    /// Tam kapsamli, offline-first Klan / Ittifak yoneticisi.
    /// Klan kurma/katilma, roller, seviye avantajlari, bagis, haftalik gorev ve sohbet icerir.
    /// </summary>
    public class ClanManager : MonoBehaviour
    {
        public static ClanManager Instance { get; private set; }
        public const double CreateClanCost = 5000;
        public const double DonateAmount = 2500;
        public const int MaxClanLevel = 10;
        public const int MaxMembers = 20;
        private const string PREF_CLAN_STATE = "CE_ClanState_V1";

        private ClanSaveState _state = new ClanSaveState();
        private readonly List<ClanPresetInfo> _presets = new List<ClanPresetInfo>();

        public bool IsInClan => _state != null && _state.inClan;
        public ClanSaveState State => _state;
        public IReadOnlyList<ClanPresetInfo> PresetClans => _presets;

        public int XpToNextLevel => 400 + Mathf.Max(0, _state.clanLevel - 1) * 320;
        public float IncomeBonusPercent => !IsInClan ? 0f : (_state.clanLevel >= 6 ? 8f : 3f);
        public float FuelDiscountPercent => !IsInClan || _state.clanLevel < 2 ? 0f : 5f;
        public float MaintenanceDiscountPercent => !IsInClan || _state.clanLevel < 4 ? 0f : 6f;
        public float XpBonusPercent => !IsInClan || _state.clanLevel < 8 ? 0f : 10f;

        public event Action OnClanStateChanged;

        public static ClanManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("ClanManager");
            Instance = go.AddComponent<ClanManager>();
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
            InitPresets();
            LoadState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitPresets()
        {
            _presets.Clear();
            _presets.Add(new ClanPresetInfo { clanId = "cln_anadolu", clanName = "Anadolu Lojistik Birliği", tag = "ANL", level = 4, memberCount = 14, maxMembers = 20, minLevelReq = 1, motto = "Hızlı, güvenilir ve güçlü filo." });
            _presets.Add(new ClanPresetInfo { clanId = "cln_mavihat", clanName = "Mavi Hat İttifakı", tag = "MHT", level = 6, memberCount = 17, maxMembers = 20, minLevelReq = 3, motto = "Şehrin her sokağı bizim hattımız." });
            _presets.Add(new ClanPresetInfo { clanId = "cln_yildiz", clanName = "Yıldız Ekspres Filo", tag = "YLD", level = 3, memberCount = 10, maxMembers = 20, minLevelReq = 1, motto = "Zamanında teslimat, yüksek kazanç." });
            _presets.Add(new ClanPresetInfo { clanId = "cln_ege", clanName = "Ege Kargo Karteli", tag = "EGE", level = 5, memberCount = 12, maxMembers = 20, minLevelReq = 2, motto = "Birlikte büyüyen kuryeler." });
            _presets.Add(new ClanPresetInfo { clanId = "cln_kuzey", clanName = "Kuzey Rüzgarı Kurye", tag = "KZY", level = 2, memberCount = 7, maxMembers = 20, minLevelReq = 1, motto = "Yeni başlayanlara açık dayanışma." });
            _presets.Add(new ClanPresetInfo { clanId = "cln_mega", clanName = "Mega Transfer Ağı", tag = "MTA", level = 8, memberCount = 18, maxMembers = 20, minLevelReq = 5, motto = "Elit kaptanlar, dev ödüller." });
        }

        public bool TryCreateClan(string clanName, string tag, out string err)
        {
            err = "";
            if (IsInClan)
            {
                err = "Önce mevcut klandan ayrılmalısın.";
                return false;
            }
            string cleanName = string.IsNullOrWhiteSpace(clanName) ? "" : clanName.Trim();
            string cleanTag = string.IsNullOrWhiteSpace(tag) ? "KLN" : tag.Trim().ToUpperInvariant();
            if (cleanTag.Length > 4) cleanTag = cleanTag.Substring(0, 4);

            if (cleanName.Length < 3)
            {
                err = "Klan adı en az 3 karakter olmalı.";
                return false;
            }
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(CreateClanCost))
            {
                err = $"Klan kurmak için ₺{CreateClanCost:N0} gerekli.";
                return false;
            }

            string playerName = PlayerPrefs.GetString("CE_CompanyName_V1", "CourierBoss");
            int playerLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;

            _state = new ClanSaveState
            {
                inClan = true,
                clanId = "cln_" + Guid.NewGuid().ToString("N").Substring(0, 8),
                clanName = cleanName,
                tag = cleanTag,
                motto = "Yeni kurulan güçlü kurye ittifakı.",
                clanLevel = 1,
                clanXp = 0,
                treasury = CreateClanCost * 0.5,
                weeklyMissionProgress = 0,
                weeklyMissionTarget = 250,
                weeklyMissionClaimed = false
            };

            _state.members.Add(new ClanMemberData
            {
                memberId = "player",
                name = playerName,
                level = playerLvl,
                role = ClanRole.Leader,
                contribution = 50,
                isPlayer = true
            });
            SeedBotMembers(3, playerLvl, isFounder: true);
            AddSystemChat($"[{cleanTag}] {cleanName} kuruldu! Hoş geldin Lider.");
            SaveState();
            AudioManager.Instance?.PlayUpgrade();
            OnClanStateChanged?.Invoke();
            return true;
        }

        public bool TryJoinPreset(string clanId, out string err)
        {
            err = "";
            if (IsInClan)
            {
                err = "Önce mevcut klandan ayrılmalısın.";
                return false;
            }
            ClanPresetInfo info = _presets.Find(p => p.clanId == clanId);
            if (info == null)
            {
                err = "Klan bulunamadı.";
                return false;
            }
            int playerLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (playerLvl < info.minLevelReq)
            {
                err = $"Bu klan için Sv.{info.minLevelReq} gerekli.";
                return false;
            }

            string playerName = PlayerPrefs.GetString("CE_CompanyName_V1", "CourierBoss");
            _state = new ClanSaveState
            {
                inClan = true,
                clanId = info.clanId,
                clanName = info.clanName,
                tag = info.tag,
                motto = info.motto,
                clanLevel = info.level,
                clanXp = Mathf.RoundToInt((info.level * 140)),
                treasury = info.level * 12500,
                weeklyMissionProgress = Mathf.RoundToInt(info.level * 22),
                weeklyMissionTarget = 250,
                weeklyMissionClaimed = false
            };

            _state.members.Add(new ClanMemberData
            {
                memberId = "player",
                name = playerName,
                level = playerLvl,
                role = ClanRole.Member,
                contribution = 0,
                isPlayer = true
            });
            SeedBotMembers(Mathf.Clamp(info.memberCount - 1, 3, 9), playerLvl, isFounder: false);
            AddSystemChat($"{playerName} klana katıldı! Birlikte büyüyelim.");
            SaveState();
            AudioManager.Instance?.PlayCoin();
            OnClanStateChanged?.Invoke();
            return true;
        }

        public void LeaveClan()
        {
            if (!IsInClan) return;
            _state = new ClanSaveState { inClan = false };
            SaveState();
            AudioManager.Instance?.PlayClick();
            OnClanStateChanged?.Invoke();
        }

        public bool TryDonate(out string err)
        {
            err = "";
            if (!IsInClan)
            {
                err = "Önce bir klana katılmalısın.";
                return false;
            }
            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendMoney(DonateAmount))
            {
                err = $"Bağış için ₺{DonateAmount:N0} gerekli.";
                return false;
            }

            _state.treasury += DonateAmount;
            _state.weeklyMissionProgress = Mathf.Min(_state.weeklyMissionTarget, _state.weeklyMissionProgress + 12);
            AddClanXp(120);
            ClanMemberData me = GetPlayerMember();
            if (me != null) me.contribution += 25;
            PlayerLevelSystem.Instance?.AddXp(35, "Klan Bağışı");
            AddSystemChat($"{GetPlayerDisplayName()} hazineye ₺{DonateAmount:N0} bağış yaptı!");
            SaveState();
            AudioManager.Instance?.PlayCoin();
            OnClanStateChanged?.Invoke();
            return true;
        }

        public void RecordDeliveryContribution()
        {
            if (!IsInClan) return;
            _state.weeklyMissionProgress = Mathf.Min(_state.weeklyMissionTarget, _state.weeklyMissionProgress + 1);
            ClanMemberData me = GetPlayerMember();
            if (me != null) me.contribution += 2;
            AddClanXp(4);
            SaveState();
        }

        public bool CanClaimWeeklyMission =>
            IsInClan && !_state.weeklyMissionClaimed && _state.weeklyMissionProgress >= _state.weeklyMissionTarget;

        public bool TryClaimWeeklyMission(out double cashReward, out int gemReward, out int xpReward)
        {
            cashReward = 0;
            gemReward = 0;
            xpReward = 0;
            if (!CanClaimWeeklyMission) return false;

            _state.weeklyMissionClaimed = true;
            cashReward = Math.Round((6500 + _state.clanLevel * 2400) / 100.0) * 100.0;
            gemReward = 8 + _state.clanLevel * 2;
            xpReward = 140 + _state.clanLevel * 35;

            EconomyManager.Instance?.AddMoney(cashReward);
            EconomyManager.Instance?.AddGems(gemReward);
            PlayerLevelSystem.Instance?.AddXp(xpReward, "Klan Haftalık Görevi");
            AddSystemChat($"Haftalık klan görevi tamamlandı! Ödüller dağıtıldı.");
            SaveState();
            AudioManager.Instance?.PlayApplause();
            OnClanStateChanged?.Invoke();
            return true;
        }

        public void SendChatMessage(string text)
        {
            if (!IsInClan || string.IsNullOrWhiteSpace(text)) return;
            string clean = text.Trim();
            if (clean.Length > 100) clean = clean.Substring(0, 100);
            _state.chat.Add(new ClanChatEntry
            {
                sender = GetPlayerDisplayName(),
                message = clean,
                timeLabel = DateTime.Now.ToString("HH:mm"),
                isSystem = false
            });
            TrimChat();
            SaveState();
            OnClanStateChanged?.Invoke();
        }

        public bool TryToggleOfficerRole(string memberId)
        {
            ClanMemberData me = GetPlayerMember();
            if (me == null || me.role != ClanRole.Leader) return false;
            ClanMemberData target = _state.members.Find(m => m.memberId == memberId && !m.isPlayer);
            if (target == null) return false;

            target.role = target.role == ClanRole.Officer ? ClanRole.Member : ClanRole.Officer;
            AddSystemChat($"{target.name} artık {(target.role == ClanRole.Officer ? "Yardımcı" : "Üye")}.");
            SaveState();
            OnClanStateChanged?.Invoke();
            return true;
        }

        public bool TryKickMember(string memberId)
        {
            ClanMemberData me = GetPlayerMember();
            if (me == null || me.role != ClanRole.Leader) return false;
            ClanMemberData target = _state.members.Find(m => m.memberId == memberId && !m.isPlayer);
            if (target == null) return false;

            _state.members.Remove(target);
            AddSystemChat($"{target.name} klandan çıkarıldı.");
            SaveState();
            OnClanStateChanged?.Invoke();
            return true;
        }

        public ClanMemberData GetPlayerMember() => _state.members.Find(m => m.isPlayer);

        private string GetPlayerDisplayName() => PlayerPrefs.GetString("CE_CompanyName_V1", "CourierBoss");

        private void AddClanXp(int amount)
        {
            if (_state.clanLevel >= MaxClanLevel) return;
            _state.clanXp += amount;
            while (_state.clanLevel < MaxClanLevel && _state.clanXp >= XpToNextLevel)
            {
                _state.clanXp -= XpToNextLevel;
                _state.clanLevel++;
                AddSystemChat($"Klan Seviye {_state.clanLevel} oldu! Yeni avantajlar aktif.");
            }
        }

        private void SeedBotMembers(int count, int refLvl, bool isFounder)
        {
            string[] names = { "KuzeyKargo", "EgeEkspres", "MarmaraFilo", "AtlasKurye", "YıldızLojistik", "BosphorusVan", "RüzgarExpress", "AnadoluHat", "HızlıRota" };
            for (int i = 0; i < count && i < names.Length; i++)
            {
                ClanRole role = (!isFounder && i == 0) ? ClanRole.Leader : (i == 1 ? ClanRole.Officer : ClanRole.Member);
                _state.members.Add(new ClanMemberData
                {
                    memberId = $"bot_{i}",
                    name = names[i],
                    level = Mathf.Max(1, refLvl + (i % 4) - 1),
                    role = role,
                    contribution = UnityEngine.Random.Range(40, 360),
                    isPlayer = false
                });
            }
        }

        private void AddSystemChat(string msg)
        {
            _state.chat.Add(new ClanChatEntry
            {
                sender = "SİSTEM",
                message = msg,
                timeLabel = DateTime.Now.ToString("HH:mm"),
                isSystem = true
            });
            TrimChat();
        }

        private void TrimChat()
        {
            while (_state.chat.Count > 24)
                _state.chat.RemoveAt(0);
        }

        public void SaveState()
        {
            try
            {
                string json = JsonUtility.ToJson(_state);
                PlayerPrefs.SetString(PREF_CLAN_STATE, json);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ClanManager] Kayit hatasi: {ex.Message}");
            }
        }

        private void LoadState()
        {
            try
            {
                string raw = PlayerPrefs.GetString(PREF_CLAN_STATE, string.Empty);
                if (!string.IsNullOrEmpty(raw))
                {
                    ClanSaveState loaded = JsonUtility.FromJson<ClanSaveState>(raw);
                    if (loaded != null) _state = loaded;
                }
            }
            catch
            {
                _state = new ClanSaveState();
            }
            if (_state.members == null) _state.members = new List<ClanMemberData>();
            if (_state.chat == null) _state.chat = new List<ClanChatEntry>();
        }
    }
}
