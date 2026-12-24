using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Save;
using CourierEmpire.Simulation.League;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Simulation.Contracts
{
    [Serializable]
    public class CorporateContractPosting
    {
        public string contractId = "";
        public string companyName = "";
        public string jobTitle = "";
        public int requiredVehicles = 10;
        public int requiredVehicleLevel = 1;
        public int durationDays = 7;
        public double rewardCash = 0;
        public int rewardXp = 0;
    }

    [Serializable]
    public class ActiveCorporateContract
    {
        public string contractId = "";
        public string companyName = "";
        public string jobTitle = "";
        public int requiredVehicles = 10;
        public int requiredVehicleLevel = 1;
        public string endDateIso = "";
        public double rewardCash = 0;
        public int rewardXp = 0;
        public List<string> lockedVehicleIds = new List<string>();
        public bool isClaimed = false;
    }

    /// <summary>
    /// Toplu Kurumsal Is Ilanlari (B2B Haftalik Sozlesme) yoneticisi.
    /// 10 araci 7 gun boyunca kilitler ve sure sonunda toplu nakit + XP odulu verir.
    /// Update() icinde dongu kullanmaz; yalnizca yukleme ve panel acilisinda kontrol eder.
    /// </summary>
    public class CorporateContractManager : MonoBehaviour
    {
        public static CorporateContractManager Instance { get; private set; }

        private const int DEFAULT_REQUIRED_VEHICLES = 10;
        private const int DEFAULT_DURATION_DAYS = 7;

        private static readonly (string company, string title)[] Templates =
        {
            ("Anadolu Perakende", "Haftalık Dağıtım"),
            ("Ege Tekstil", "Seri Sevkiyat"),
            ("Marmara Lojistik", "Şehirlerarası Hat"),
            ("Kuzey Market Zinciri", "Soğuk Zincir Tedariği"),
            ("Başkent Otomotiv", "Yedek Parça Ağı"),
            ("Akdeniz Gıda", "Mağaza İkmal Operasyonu")
        };

        private readonly List<CorporateContractPosting> _postings = new List<CorporateContractPosting>();
        private ActiveCorporateContract _activeContract;
        private bool _claimLock;

        public IReadOnlyList<CorporateContractPosting> Postings => _postings;
        public ActiveCorporateContract ActiveContract => _activeContract;
        public bool HasActiveContract => _activeContract != null && !string.IsNullOrEmpty(_activeContract.contractId) && !_activeContract.isClaimed;

        public event Action OnContractsChanged;

        public static CorporateContractManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("CorporateContractManager");
            Instance = go.AddComponent<CorporateContractManager>();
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
            if (SaveManager.Instance != null && SaveManager.Instance.LoadedData != null)
            {
                var d = SaveManager.Instance.LoadedData;
                LoadFromSave(d.activeCorporateContract, d.corporateContractPostings);
            }
            else if (_postings.Count == 0)
            {
                GeneratePostings();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void LoadFromSave(ActiveCorporateContract savedActive, List<CorporateContractPosting> savedPostings)
        {
            _postings.Clear();
            if (savedPostings != null && savedPostings.Count > 0)
            {
                for (int i = 0; i < savedPostings.Count; i++)
                {
                    if (savedPostings[i] != null && !string.IsNullOrEmpty(savedPostings[i].contractId))
                        _postings.Add(savedPostings[i]);
                }
            }

            if (savedActive != null && !string.IsNullOrEmpty(savedActive.contractId) && !savedActive.isClaimed)
            {
                if (savedActive.lockedVehicleIds == null) savedActive.lockedVehicleIds = new List<string>();
                _activeContract = savedActive;
                ReapplyVehicleLocks(_activeContract.lockedVehicleIds, true);
            }
            else
            {
                _activeContract = null;
            }

            if (_postings.Count == 0)
                GeneratePostings();

            OnContractsChanged?.Invoke();
        }

        public void EvaluateStatus()
        {
            if (_postings.Count == 0)
                GeneratePostings();
            OnContractsChanged?.Invoke();
        }

        public bool IsActiveContractCompleted()
        {
            if (!HasActiveContract) return false;
            if (!DateTime.TryParse(_activeContract.endDateIso, out DateTime endDt)) return false;
            return DateTime.Now >= endDt;
        }

        public TimeSpan GetRemainingTime()
        {
            if (!HasActiveContract) return TimeSpan.Zero;
            if (!DateTime.TryParse(_activeContract.endDateIso, out DateTime endDt)) return TimeSpan.Zero;
            TimeSpan rem = endDt - DateTime.Now;
            return rem > TimeSpan.Zero ? rem : TimeSpan.Zero;
        }

        public string GetRemainingTimeLabel()
        {
            if (!HasActiveContract) return string.Empty;
            if (IsActiveContractCompleted()) return "Tamamlandı — Ödülü Al";
            TimeSpan rem = GetRemainingTime();
            return $"Kalan: {rem.Days} gün {rem.Hours} saat";
        }

        public void GeneratePostings()
        {
            _postings.Clear();
            int companyLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            int xpToNext = PlayerLevelSystem.Instance != null ? Mathf.Max(200, PlayerLevelSystem.Instance.XpToNextLevel) : 300;
            double avgTrip = EstimateAverageTripIncome();

            int count = 3;
            int baseIdx = UnityEngine.Random.Range(0, Templates.Length);
            for (int i = 0; i < count; i++)
            {
                var tpl = Templates[(baseIdx + i) % Templates.Length];
                int reqVehLvl = Mathf.Clamp(1 + (companyLvl / 5) + i, 1, 10);
                // 10 aracin ortalama 1 haftalik sefer geliri (~18 sefer/arac/hafta varsayimi) * 1.35-1.50 bonus
                double weeklyBase = avgTrip * DEFAULT_REQUIRED_VEHICLES * 18.0;
                double bonusMult = 1.30 + i * 0.10;
                double cash = Math.Max(5000, Math.Round((weeklyBase * bonusMult) / 500.0) * 500.0);
                int xp = Mathf.Max(150, Mathf.RoundToInt(xpToNext * (0.45f + i * 0.15f) / 10f) * 10);

                _postings.Add(new CorporateContractPosting
                {
                    contractId = $"B2B_{DateTime.Now:yyyyMMdd}_{i + 1}_{UnityEngine.Random.Range(10, 99)}",
                    companyName = tpl.company,
                    jobTitle = tpl.title,
                    requiredVehicles = DEFAULT_REQUIRED_VEHICLES,
                    requiredVehicleLevel = reqVehLvl,
                    durationDays = DEFAULT_DURATION_DAYS,
                    rewardCash = cash,
                    rewardXp = xp
                });
            }
        }

        public bool TryAcceptContract(string contractId, out string errorTitle, out string errorMessage)
        {
            errorTitle = string.Empty;
            errorMessage = string.Empty;

            if (HasActiveContract)
            {
                errorTitle = "Aktif Sözleşme Var";
                errorMessage = "Aynı anda yalnızca 1 kurumsal sözleşme aktif olabilir.";
                return false;
            }

            CorporateContractPosting posting = _postings.Find(p => p.contractId == contractId);
            if (posting == null)
            {
                errorTitle = "İlan Bulunamadı";
                errorMessage = "Bu iş ilanı artık geçerli değil.";
                return false;
            }

            var fleet = FleetManager.Instance;
            if (fleet == null)
            {
                errorTitle = "Filo Bulunamadı";
                errorMessage = "Filo sistemi henüz hazır değil.";
                return false;
            }

            List<OwnedVehicleUnit> eligible = CollectEligibleVehicles(fleet, posting.requiredVehicleLevel, posting.requiredVehicles);
            if (eligible.Count < posting.requiredVehicles)
            {
                errorTitle = "Yetersiz Müsait Araç";
                errorMessage = $"En az {posting.requiredVehicles} adet Seviye {posting.requiredVehicleLevel} müsait araç gerekiyor.\nMevcut uygun araç: {eligible.Count}/{posting.requiredVehicles}";
                return false;
            }

            List<string> lockedIds = new List<string>(posting.requiredVehicles);
            for (int i = 0; i < posting.requiredVehicles; i++)
            {
                var v = eligible[i];
                v.isOnCorporateContract = true;
                lockedIds.Add(v.unitId);
            }

            _activeContract = new ActiveCorporateContract
            {
                contractId = posting.contractId,
                companyName = posting.companyName,
                jobTitle = posting.jobTitle,
                requiredVehicles = posting.requiredVehicles,
                requiredVehicleLevel = posting.requiredVehicleLevel,
                endDateIso = DateTime.Now.AddDays(posting.durationDays).ToString("o"),
                rewardCash = posting.rewardCash,
                rewardXp = posting.rewardXp,
                lockedVehicleIds = lockedIds,
                isClaimed = false
            };

            _postings.Remove(posting);
            fleet.RefreshVisualRoadCap();
            AudioManager.Instance?.PlayUpgrade();
            SaveManager.Instance?.SaveGame();
            OnContractsChanged?.Invoke();
            return true;
        }

        public bool TryClaimCompletedContract(out double cashReward, out int xpReward)
        {
            cashReward = 0;
            xpReward = 0;
            if (_claimLock || !HasActiveContract || !IsActiveContractCompleted()) return false;

            _claimLock = true;
            try
            {
                cashReward = _activeContract.rewardCash;
                xpReward = _activeContract.rewardXp;
                _activeContract.isClaimed = true;

                ReapplyVehicleLocks(_activeContract.lockedVehicleIds, false);

                if (cashReward > 0)
                {
                    EconomyManager.Instance?.AddMoney(cashReward);
                    LeaderboardManager.Instance?.AddWeeklyScore(cashReward);
                }
                if (xpReward > 0)
                    PlayerLevelSystem.Instance?.AddXp(xpReward, "Kurumsal Sözleşme Ödülü");

                _activeContract = null;
                if (_postings.Count < 2)
                    GeneratePostings();

                FleetManager.Instance?.RefreshVisualRoadCap();
                AudioManager.Instance?.PlayCoin();
                SaveManager.Instance?.SaveGame();
                OnContractsChanged?.Invoke();
                return true;
            }
            finally
            {
                _claimLock = false;
            }
        }

        public bool CancelActiveContract()
        {
            if (!HasActiveContract) return false;
            ReapplyVehicleLocks(_activeContract.lockedVehicleIds, false);
            _activeContract = null;
            if (_postings.Count < 2)
                GeneratePostings();

            FleetManager.Instance?.RefreshVisualRoadCap();
            AudioManager.Instance?.PlayClick();
            SaveManager.Instance?.SaveGame();
            OnContractsChanged?.Invoke();
            return true;
        }

        private static List<OwnedVehicleUnit> CollectEligibleVehicles(FleetManager fleet, int minVehicleLevel, int needed)
        {
            List<OwnedVehicleUnit> list = new List<OwnedVehicleUnit>();
            var owned = fleet.OwnedVehicles;
            for (int i = 0; i < owned.Count; i++)
            {
                OwnedVehicleUnit v = owned[i];
                if (v == null || v.isOnCorporateContract || v.isOutOfService || v.isInMaintenance || v.isInCarWash) continue;
                if (v.assignedDriverId >= 0) continue; // Sefere / sofore atanmis araclar dahil edilmez
                int vehLvl = Mathf.Max(1, v.tierIndex + 1);
                if (vehLvl < minVehicleLevel) continue;
                list.Add(v);
                if (list.Count >= needed) break;
            }
            return list;
        }

        private static void ReapplyVehicleLocks(List<string> unitIds, bool locked)
        {
            var fleet = FleetManager.Instance;
            if (fleet == null || unitIds == null) return;
            var owned = fleet.OwnedVehicles;
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i] != null && unitIds.Contains(owned[i].unitId))
                    owned[i].isOnCorporateContract = locked;
            }
        }

        private static double EstimateAverageTripIncome()
        {
            int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            double baseTrip = 85.0 + (lvl - 1) * 32.0;
            return Math.Max(85.0, baseTrip);
        }

        public List<CorporateContractPosting> GetPostingsForSave() => new List<CorporateContractPosting>(_postings);
    }
}
