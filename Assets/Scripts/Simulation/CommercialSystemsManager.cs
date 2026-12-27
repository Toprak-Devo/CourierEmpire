using System;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.UI;
using CourierEmpire.Vehicles;

namespace CourierEmpire.Simulation
{
    public class CommercialSystemsManager : MonoBehaviour
    {
        public static CommercialSystemsManager Instance { get; private set; }

        public const int MAX_ACTIVE_CONTRACTS = 3;
        private const float SECOND_TICK = 1f;
        private const float URGENT_SPAWN_MIN_SEC = 48f;
        private const float URGENT_SPAWN_MAX_SEC = 74f;
        private const float COMPETITOR_STEP_SECONDS = 25f;

        private readonly List<DeliveryContractRecord> _availableContracts = new List<DeliveryContractRecord>(6);
        private readonly List<DeliveryContractRecord> _activeContracts = new List<DeliveryContractRecord>(3);
        private readonly List<UrgentDeliveryOffer> _urgentOffers = new List<UrgentDeliveryOffer>(3);
        private readonly List<CompetitorCompanyRecord> _competitors = new List<CompetitorCompanyRecord>(3);

        private int _completedContractsCount;
        private int _completedCorporateContractsCount;
        private int _nextContractSerial = 1;
        private int _nextUrgentSerial = 1;

        private float _secondTimer;
        private float _urgentSpawnTimer = 22f;
        private float _competitorTimer = COMPETITOR_STEP_SECONDS;
        private bool _subscribed;
        private bool _initialized;

        public IReadOnlyList<DeliveryContractRecord> AvailableContracts => _availableContracts;
        public IReadOnlyList<DeliveryContractRecord> ActiveContracts => _activeContracts;
        public IReadOnlyList<UrgentDeliveryOffer> UrgentOffers => _urgentOffers;
        public IReadOnlyList<CompetitorCompanyRecord> Competitors => _competitors;
        public int CompletedContractsCount => _completedContractsCount;
        public int CompletedCorporateContractsCount => _completedCorporateContractsCount;

        public event Action OnCommercialStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureInitialized();
        }

        private void Start()
        {
            TrySubscribeSimulation();
        }

        private void OnEnable()
        {
            TrySubscribeSimulation();
        }

        private void OnDisable()
        {
            UnsubscribeSimulation();
        }

        private void OnDestroy()
        {
            UnsubscribeSimulation();
            if (Instance == this) Instance = null;
        }

        private void TrySubscribeSimulation()
        {
            if (_subscribed || CompanySimulationManager.Instance == null) return;
            CompanySimulationManager.Instance.OnDeliveryOutcomeRecorded += HandleDeliveryOutcome;
            CompanySimulationManager.Instance.UrgentOfferConsumer = ConsumeAcceptedUrgentOffer;
            _subscribed = true;
        }

        private void UnsubscribeSimulation()
        {
            if (!_subscribed || CompanySimulationManager.Instance == null) return;
            CompanySimulationManager.Instance.OnDeliveryOutcomeRecorded -= HandleDeliveryOutcome;
            if (CompanySimulationManager.Instance.UrgentOfferConsumer == ConsumeAcceptedUrgentOffer)
                CompanySimulationManager.Instance.UrgentOfferConsumer = null;
            _subscribed = false;
        }

        public void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            BuildDefaultCompetitors();
            RefillContractPool();
            TrySubscribeSimulation();
        }

        private void Update()
        {
            if (!_subscribed) TrySubscribeSimulation();
            float dt = Time.deltaTime;

            _secondTimer += dt;
            if (_secondTimer >= SECOND_TICK)
            {
                float step = _secondTimer;
                _secondTimer = 0f;
                TickContractsAndUrgentOffers(step);
            }

            _urgentSpawnTimer -= dt;
            if (_urgentSpawnTimer <= 0f)
            {
                _urgentSpawnTimer = UnityEngine.Random.Range(URGENT_SPAWN_MIN_SEC, URGENT_SPAWN_MAX_SEC);
                SpawnUrgentOfferIfNeeded();
            }

            _competitorTimer -= dt;
            if (_competitorTimer <= 0f)
            {
                _competitorTimer = COMPETITOR_STEP_SECONDS;
                StepCompetitorSimulation();
            }
        }

        private void TickContractsAndUrgentOffers(float elapsedSeconds)
        {
            bool changed = false;

            for (int i = _activeContracts.Count - 1; i >= 0; i--)
            {
                DeliveryContractRecord c = _activeContracts[i];
                c.remainingSeconds -= elapsedSeconds;
                if (c.remainingSeconds <= 0f)
                {
                    FailContractWithPenalty(c, "Süre doldu");
                    _activeContracts.RemoveAt(i);
                    changed = true;
                }
            }

            for (int i = _urgentOffers.Count - 1; i >= 0; i--)
            {
                UrgentDeliveryOffer u = _urgentOffers[i];
                if (u.isAccepted) continue;
                u.remainingSeconds -= elapsedSeconds;
                if (u.remainingSeconds <= 0f)
                {
                    _urgentOffers.RemoveAt(i);
                    changed = true;
                }
            }

            if (_availableContracts.Count < 4)
            {
                RefillContractPool();
                changed = true;
            }

            if (changed) OnCommercialStateChanged?.Invoke();
        }

        private void HandleDeliveryOutcome(DeliveryOutcomeEventArgs args)
        {
            bool changed = false;

            // Kabul edilmis ve tamamlanan acil teslimati listeden temizle
            if (args.IsUrgent)
            {
                for (int i = _urgentOffers.Count - 1; i >= 0; i--)
                {
                    if (_urgentOffers[i].isAccepted)
                    {
                        _urgentOffers.RemoveAt(i);
                        changed = true;
                        break;
                    }
                }
            }

            // Aktif sozlesmelerin ilerlemesini isle
            for (int i = _activeContracts.Count - 1; i >= 0; i--)
            {
                DeliveryContractRecord c = _activeContracts[i];
                if (!string.IsNullOrEmpty(c.regionId) && c.regionId != args.RegionId) continue;

                if (c.perDeliveryBonus > 0 && EconomyManager.Instance != null)
                {
                    EconomyManager.Instance.AddContractIncome(c.perDeliveryBonus);
                }

                c.completedDeliveries++;
                changed = true;

                if (c.completedDeliveries >= c.requiredDeliveries)
                {
                    if (args.CurrentSatisfaction + 2f >= c.minSatisfactionRequired)
                    {
                        CompleteContract(c);
                    }
                    else
                    {
                        FailContractWithPenalty(c, $"Memnuniyet %{c.minSatisfactionRequired:0} altı");
                    }
                    _activeContracts.RemoveAt(i);
                    RefillContractPool();
                }
            }

            if (changed) OnCommercialStateChanged?.Invoke();
        }

        private void CompleteContract(DeliveryContractRecord c)
        {
            _completedContractsCount++;
            if (c.isCorporate) _completedCorporateContractsCount++;

            if (EconomyManager.Instance != null && c.fixedPayout > 0)
            {
                EconomyManager.Instance.AddContractIncome(c.fixedPayout);
            }

            int xp = c.isCorporate ? 180 : 95;
            PlayerLevelSystem.Instance?.AddXp(xp, "contract_completed");
            CompanySimulationManager.Instance?.AddRegionReputation(c.regionId, c.isCorporate ? 5.5f : 3.0f);
            CompanySimulationManager.Instance?.AdjustRegionMarketShare(c.regionId, c.isCorporate ? 2.5f : 1.2f);

            UIManager.Instance?.ShowToast(
                $"Sözleşme Tamamlandı: {c.clientName} (+₺{c.fixedPayout:N0})",
                isWarning: false);
        }

        private void FailContractWithPenalty(DeliveryContractRecord c, string reason)
        {
            double charged = EconomyManager.Instance != null ? EconomyManager.Instance.ChargeContractPenalty(c.penaltyAmount) : c.penaltyAmount;
            CompanySimulationManager.Instance?.AddRegionReputation(c.regionId, -4.5f);
            CompanySimulationManager.Instance?.AdjustCustomerSatisfaction(-3.5f);

            UIManager.Instance?.ShowToast(
                $"Sözleşme İhlali ({c.clientName}): {reason} • Ceza -₺{charged:N0}",
                isWarning: true);
        }

        public bool TryAcceptContract(string contractId, out string userMessage)
        {
            if (_activeContracts.Count >= MAX_ACTIVE_CONTRACTS)
            {
                userMessage = $"En fazla {MAX_ACTIVE_CONTRACTS} aktif sözleşme yürütebilirsin.";
                return false;
            }

            int idx = _availableContracts.FindIndex(c => c.contractId == contractId);
            if (idx < 0)
            {
                userMessage = "Sözleşme teklifi artık geçerli değil.";
                return false;
            }

            DeliveryContractRecord offer = _availableContracts[idx];

            // Kurumsal / gelismis sozlesmelerde itibar & arac sinifi kontrolu
            float regRep = CompanySimulationManager.Instance != null
                ? CompanySimulationManager.Instance.GetRegionReputation(offer.regionId)
                : 55f;
            float minRep = offer.isCorporate ? 62f : (offer.tier == (int)ContractTier.MarketChain ? 54f : 40f);
            if (regRep < minRep)
            {
                userMessage = $"Bu sözleşme için bölgede {Mathf.RoundToInt(minRep * 10f):N0} itibar puanı gerekli (Mevcut: {Mathf.RoundToInt(regRep * 10f):N0}).";
                return false;
            }

            int highestTier = FleetManager.Instance != null ? FleetManager.Instance.CurrentVehicleTierIndex : 0;
            if (offer.requiredMinTierIndex > highestTier)
            {
                string tierName = FleetManager.Instance != null && FleetManager.Instance.GetTierConfig(offer.requiredMinTierIndex) != null
                    ? FleetManager.Instance.GetTierConfig(offer.requiredMinTierIndex).tierName
                    : $"Seviye {offer.requiredMinTierIndex + 1} Araç";
                userMessage = $"Bu sözleşme için en az {tierName} sahibi olmalısın.";
                return false;
            }

            _availableContracts.RemoveAt(idx);
            offer.isActive = true;
            offer.remainingSeconds = offer.totalDurationSeconds;
            offer.completedDeliveries = 0;
            _activeContracts.Add(offer);

            RefillContractPool();
            OnCommercialStateChanged?.Invoke();
            userMessage = $"{offer.clientName} sözleşmesi imzalandı!";
            return true;
        }

        public void RefillContractPool()
        {
            int targetCount = 4;
            int safety = 0;
            while (_availableContracts.Count < targetCount && safety++ < 12)
            {
                _availableContracts.Add(GenerateContractOffer(_availableContracts.Count));
            }
        }

        private DeliveryContractRecord GenerateContractOffer(int slotHint)
        {
            int playerLevel = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            string regionId = PickUnlockedRegionId();

            ContractTier tier;
            ContractDurationType duration;
            bool isCorporate = false;
            int reqMinTier = 0;

            int mod = (_nextContractSerial + slotHint) % 4;
            if (mod == 0)
            {
                tier = ContractTier.LocalShop;
                duration = ContractDurationType.Daily;
            }
            else if (mod == 1)
            {
                tier = ContractTier.MarketChain;
                duration = ContractDurationType.Weekly;
                reqMinTier = playerLevel >= 4 ? 2 : 0;
            }
            else if (mod == 2)
            {
                tier = ContractTier.CorporateEnterprise;
                duration = ContractDurationType.Monthly;
                isCorporate = true;
                reqMinTier = playerLevel >= 11 ? 3 : (playerLevel >= 4 ? 2 : 0);
            }
            else
            {
                tier = playerLevel >= 6 ? ContractTier.MarketChain : ContractTier.LocalShop;
                duration = ContractDurationType.Weekly;
            }

            string[] localNames = { "Mahalle Fırını", "Köşe Büfe", "Semt Kırtasiyesi", "Lezzet Döner" };
            string[] marketNames = { "Anadolu Market Zinciri", "TazeGıda Süpermarket", "Lezzet Restoran Grubu", "Şehir Eczane Ağı" };
            string[] corpNames = { "MegaSepet E-Ticaret", "Anka Mağazalar Grubu", "Global Tedarik A.Ş.", "Kuzey Teknoloji Dağıtım" };

            string clientName;
            int reqDel;
            double fixedPay;
            double perDel;
            double penalty;
            float durSec;
            float minSat;

            if (tier == ContractTier.LocalShop)
            {
                clientName = localNames[UnityEngine.Random.Range(0, localNames.Length)];
                reqDel = 6 + Mathf.Min(10, playerLevel / 2);
                fixedPay = Math.Round((480 + playerLevel * 95) / 10.0) * 10.0;
                perDel = 24;
                penalty = Math.Round(fixedPay * 0.45);
                durSec = 150f;
                minSat = 55f;
            }
            else if (tier == ContractTier.MarketChain)
            {
                clientName = marketNames[UnityEngine.Random.Range(0, marketNames.Length)];
                reqDel = 12 + Mathf.Min(18, playerLevel);
                fixedPay = Math.Round((1250 + playerLevel * 185) / 10.0) * 10.0;
                perDel = 42;
                penalty = Math.Round(fixedPay * 0.50);
                durSec = 260f;
                minSat = 65f;
            }
            else
            {
                clientName = corpNames[UnityEngine.Random.Range(0, corpNames.Length)];
                reqDel = 20 + Mathf.Min(30, playerLevel);
                fixedPay = Math.Round((3200 + playerLevel * 340) / 50.0) * 50.0;
                perDel = 75;
                penalty = Math.Round(fixedPay * 0.55);
                durSec = 420f;
                minSat = 72f;
            }

            bool isSeasonal = CompanySimulationManager.Instance != null && CompanySimulationManager.Instance.ActiveOrderRewardMultiplier > 1.05f && slotHint == 3;
            if (isSeasonal)
            {
                clientName = "Sezon Özel • " + clientName;
                fixedPay = Math.Round(fixedPay * 1.35);
            }

            return new DeliveryContractRecord
            {
                contractId = $"CNT_{_nextContractSerial++:0000}",
                clientName = clientName,
                regionId = regionId,
                tier = (int)tier,
                durationType = (int)duration,
                requiredDeliveries = reqDel,
                completedDeliveries = 0,
                minSatisfactionRequired = minSat,
                fixedPayout = fixedPay,
                perDeliveryBonus = perDel,
                penaltyAmount = penalty,
                totalDurationSeconds = durSec,
                remainingSeconds = durSec,
                isActive = false,
                isCorporate = isCorporate,
                isSeasonal = isSeasonal,
                requiredMinTierIndex = reqMinTier
            };
        }

        private static string PickUnlockedRegionId()
        {
            if (UnlockManager.Instance == null || UnlockManager.Instance.AllRegions == null || UnlockManager.Instance.AllRegions.Count == 0)
                return "reg_kucuk_mahalle";

            var unlocked = new List<string>(4);
            for (int i = 0; i < UnlockManager.Instance.AllRegions.Count; i++)
            {
                var r = UnlockManager.Instance.AllRegions[i];
                if (r != null && UnlockManager.Instance.IsRegionUnlocked(r.regionId))
                    unlocked.Add(r.regionId);
            }

            if (unlocked.Count == 0) return "reg_kucuk_mahalle";
            return unlocked[UnityEngine.Random.Range(0, unlocked.Count)];
        }

        public void SpawnUrgentOfferIfNeeded()
        {
            int waitingOffers = 0;
            for (int i = 0; i < _urgentOffers.Count; i++)
            {
                if (!_urgentOffers[i].isAccepted) waitingOffers++;
            }
            if (waitingOffers >= 2) return;

            int lvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            string[] urgentTitles = { "Acil Medikal Kargo", "VIP Evrak Ekspres", "Sıcak Yemek Acil", "E-Ticaret Ekspres" };
            double reward = Math.Round((220 + lvl * 55) * UnityEngine.Random.Range(1.1f, 1.45f) / 10.0) * 10.0;

            var offer = new UrgentDeliveryOffer
            {
                offerId = $"URG_{_nextUrgentSerial++:0000}",
                clientName = urgentTitles[UnityEngine.Random.Range(0, urgentTitles.Length)],
                regionId = PickUnlockedRegionId(),
                reward = reward,
                timeLimitSeconds = UnityEngine.Random.Range(38f, 62f),
                remainingSeconds = 40f,
                satisfactionBonus = 2.5f,
                penaltyOnExpire = 5.5f,
                isAccepted = false
            };

            _urgentOffers.Add(offer);
            OnCommercialStateChanged?.Invoke();
        }

        public bool TryAcceptUrgentOffer(string offerId, out string userMessage)
        {
            var fleet = FleetManager.Instance;
            if (fleet == null || fleet.ActiveCourierCount <= 0)
            {
                userMessage = "Acil teslimat için yolda aktif şoförlü bir aracın olmalı!";
                return false;
            }

            UrgentDeliveryOffer target = _urgentOffers.Find(u => u.offerId == offerId && !u.isAccepted);
            if (target == null)
            {
                userMessage = "Acil teslimat teklifi zaman aşımına uğradı.";
                return false;
            }

            target.isAccepted = true;
            OnCommercialStateChanged?.Invoke();
            userMessage = $"{target.clientName} ilk müsait kuryeye atandı! ({target.timeLimitSeconds:0}sn süre)";
            return true;
        }

        private PendingUrgentDispatch ConsumeAcceptedUrgentOffer()
        {
            for (int i = 0; i < _urgentOffers.Count; i++)
            {
                var u = _urgentOffers[i];
                if (u != null && u.isAccepted)
                {
                    _urgentOffers.RemoveAt(i);
                    OnCommercialStateChanged?.Invoke();
                    return new PendingUrgentDispatch
                    {
                        HasOffer = true,
                        OfferId = u.offerId,
                        ClientName = u.clientName,
                        RegionId = u.regionId,
                        Reward = u.reward,
                        TimeLimitSeconds = u.timeLimitSeconds
                    };
                }
            }
            return default;
        }

        private void BuildDefaultCompetitors()
        {
            _competitors.Clear();
            _competitors.Add(new CompetitorCompanyRecord
            {
                competitorId = "comp_hizkargo",
                companyName = "HızKargo A.Ş.",
                fleetSize = 4,
                serviceQuality = 74f,
                pricingIndex = 1.08f,
                deliverySpeedScore = 82f,
                cashReserve = 18000
            });
            _competitors.Add(new CompetitorCompanyRecord
            {
                competitorId = "comp_ekolojistik",
                companyName = "EkoLojistik",
                fleetSize = 3,
                serviceQuality = 68f,
                pricingIndex = 0.90f,
                deliverySpeedScore = 65f,
                cashReserve = 13500
            });
            _competitors.Add(new CompetitorCompanyRecord
            {
                competitorId = "comp_prestij",
                companyName = "Prestij Express",
                fleetSize = 5,
                serviceQuality = 86f,
                pricingIndex = 1.18f,
                deliverySpeedScore = 79f,
                cashReserve = 26000
            });

            EnsureCompetitorSharesForAllRegions();
        }

        private void EnsureCompetitorSharesForAllRegions()
        {
            var sim = CompanySimulationManager.Instance;
            if (sim == null) return;

            for (int c = 0; c < _competitors.Count; c++)
            {
                var comp = _competitors[c];
                for (int r = 0; r < sim.RegionReputations.Count; r++)
                {
                    string regId = sim.RegionReputations[r].regionId;
                    if (!comp.regionShares.Exists(s => s.regionId == regId))
                    {
                        comp.regionShares.Add(new CompetitorRegionShare
                        {
                            regionId = regId,
                            sharePercent = 16f + c * 4f
                        });
                    }
                }
            }
        }

        private void StepCompetitorSimulation()
        {
            var sim = CompanySimulationManager.Instance;
            if (sim == null) return;
            EnsureCompetitorSharesForAllRegions();

            float playerSat = sim.CustomerSatisfaction;
            int playerFleet = FleetManager.Instance != null ? FleetManager.Instance.ActiveCourierCount : 1;
            float aggMult = sim.ActiveCompetitorAggressionMultiplier;

            for (int i = 0; i < _competitors.Count; i++)
            {
                var comp = _competitors[i];
                if (comp.activeCampaignTimer > 0f)
                    comp.activeCampaignTimer = Mathf.Max(0f, comp.activeCampaignTimer - COMPETITOR_STEP_SECONDS);

                comp.cashReserve += comp.fleetSize * 380.0 * aggMult;
                if (comp.cashReserve >= 14000 && comp.fleetSize < 28)
                {
                    comp.cashReserve -= 11000;
                    comp.fleetSize++;
                }

                // Rakipler zamanla kalite ve hiz gelistirir veya kampanya baslatir
                if (UnityEngine.Random.value < 0.22f * aggMult && comp.activeCampaignTimer <= 0f)
                {
                    comp.activeCampaignTimer = 60f;
                }

                float compPower = (comp.serviceQuality + comp.deliverySpeedScore) * 0.5f * (comp.activeCampaignTimer > 0f ? 1.12f : 1.0f);
                float playerPower = playerSat * (0.90f + Mathf.Min(0.35f, playerFleet * 0.04f));

                for (int s = 0; s < comp.regionShares.Count; s++)
                {
                    var share = comp.regionShares[s];
                    float playerShare = sim.GetRegionMarketShare(share.regionId);
                    float diff = (compPower - playerPower) * 0.015f;
                    share.sharePercent = Mathf.Clamp(share.sharePercent + diff, 4f, Mathf.Max(8f, 92f - playerShare));
                }
            }

            OnCommercialStateChanged?.Invoke();
        }

        public float GetTotalCompetitorShareInRegion(string regionId)
        {
            float sum = 0f;
            for (int i = 0; i < _competitors.Count; i++)
            {
                var found = _competitors[i].regionShares.Find(s => s.regionId == regionId);
                if (found != null) sum += found.sharePercent;
            }
            return Mathf.Clamp(sum, 0f, 95f);
        }

        public void ExportToSaveData(SimulationSaveData target)
        {
            if (target == null) return;
            target.completedContractsCount = _completedContractsCount;
            target.completedCorporateContractsCount = _completedCorporateContractsCount;
            target.availableContracts = new List<DeliveryContractRecord>(_availableContracts);
            target.activeContracts = new List<DeliveryContractRecord>(_activeContracts);
            target.urgentOffers = new List<UrgentDeliveryOffer>(_urgentOffers);
            target.competitors = new List<CompetitorCompanyRecord>(_competitors);
        }

        public void LoadFromSaveData(SimulationSaveData saved)
        {
            if (saved == null || !saved.initialized)
            {
                ResetCommercialSystems();
                return;
            }

            _initialized = true;
            _completedContractsCount = Mathf.Max(0, saved.completedContractsCount);
            _completedCorporateContractsCount = Mathf.Max(0, saved.completedCorporateContractsCount);

            _availableContracts.Clear();
            if (saved.availableContracts != null) _availableContracts.AddRange(saved.availableContracts);
            _activeContracts.Clear();
            if (saved.activeContracts != null) _activeContracts.AddRange(saved.activeContracts);
            _urgentOffers.Clear();
            if (saved.urgentOffers != null) _urgentOffers.AddRange(saved.urgentOffers);

            _competitors.Clear();
            if (saved.competitors != null && saved.competitors.Count > 0)
                _competitors.AddRange(saved.competitors);
            else
                BuildDefaultCompetitors();

            RefillContractPool();
            TrySubscribeSimulation();
            OnCommercialStateChanged?.Invoke();
        }

        public void ResetCommercialSystems()
        {
            _initialized = false;
            _completedContractsCount = 0;
            _completedCorporateContractsCount = 0;
            _availableContracts.Clear();
            _activeContracts.Clear();
            _urgentOffers.Clear();
            _competitors.Clear();
            EnsureInitialized();
            OnCommercialStateChanged?.Invoke();
        }
    }
}
