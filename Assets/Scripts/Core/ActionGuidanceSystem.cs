using System;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Regions;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;

namespace CourierEmpire.UI
{
    public enum ActionBlockerType
    {
        None = 0,
        InsufficientLevel = 1,
        FeatureLocked = 2,
        CapacityFull = 3,
        NoAvailableVehicle = 4,
        NoDirtyVehicle = 5,
        NoWashWorker = 6,
        InsufficientMoney = 7,
        AlreadyMaxLevel = 8,
        AlreadyOwned = 9
    }

    public enum ActionRedirectTarget
    {
        None = 0,
        VehicleGallery = 1,
        FleetPanel = 2,
        WarehouseUpgrade = 3,
        DriversPanel = 4,
        CarWashPanel = 5,
        CarWashWorkers = 6,
        MapQuests = 7,
        FinanceOrProfile = 8
    }

    public struct ActionCheckResult
    {
        public bool Allowed;
        public ActionBlockerType Blocker;
        public string Title;
        public string Message;
        public ActionRedirectTarget RedirectTarget;
        public string RedirectButtonLabel;

        public static ActionCheckResult Ok() => new ActionCheckResult { Allowed = true, Blocker = ActionBlockerType.None };
    }

    /// <summary>
    /// Tum aksiyon butonlari icin merkezi kosul denetleyicisi.
    /// Birden fazla engel varsa oyuncuya once en kritik engeli ve uygun yonlendirmeyi dondurur.
    /// </summary>
    public static class ActionRequirementChecker
    {
        public static ActionCheckResult CheckOpenGallery()
        {
            var fleet = FleetManager.Instance;
            if (fleet == null) return ActionCheckResult.Ok();

            if (!fleet.IsGalleryAccessible(out int reqLvl, out int rem))
            {
                int curLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientLevel,
                    Title = "Araç Galerisi Kilitli",
                    Message = $"Araç Galerisi Oyuncu Sv.{reqLvl} seviyesinde açılır.\nMevcut Seviye: Sv.{curLvl} ({rem} seviye kaldı)\n\nTeslimat ve bölge görevleriyle hızlıca XP kazanabilirsin!",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "GÖREVLER & HARİTA >"
                };
            }

            return ActionCheckResult.Ok();
        }

        public static ActionCheckResult CheckBuyVehicle(int tierIndex)
        {
            var fleet = FleetManager.Instance;
            var eco = EconomyManager.Instance;
            if (fleet == null || eco == null) return ActionCheckResult.Ok();

            ActionCheckResult galCheck = CheckOpenGallery();
            if (!galCheck.Allowed) return galCheck;

            int curLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            int reqPlayerLvl = fleet.GetRequiredPlayerLevelForTier(tierIndex);
            if (curLvl < reqPlayerLvl)
            {
                int rem = Mathf.Max(1, reqPlayerLvl - curLvl);
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientLevel,
                    Title = "Seviye Yetersiz",
                    Message = $"Bu araç sınıfı için Oyuncu Sv.{reqPlayerLvl} gerekiyor.\nMevcut Seviye: Sv.{curLvl} ({rem} seviye kaldı)",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "GÖREVLERE GİT >"
                };
            }

            int reqGalLvl = fleet.GetRequiredGalleryLevelForTier(tierIndex);
            if (fleet.GalleryLevel < reqGalLvl)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.FeatureLocked,
                    Title = "Galeri Seviyesi Yetersiz",
                    Message = $"Bu aracı açmak için önce Araçlar sekmesinden Galeriyi Sv.{reqGalLvl} yapmalısın.",
                    RedirectTarget = ActionRedirectTarget.FleetPanel,
                    RedirectButtonLabel = "GALERİYİ YÜKSELT >"
                };
            }

            if (fleet.TotalOwnedVehicles >= fleet.MaxVehicleSlots)
            {
                int whCap = WarehouseManager.Instance != null ? WarehouseManager.Instance.MaxCourierCapacity : 2;
                bool cappedByWarehouse = fleet.FleetLevel * 2 >= whCap;
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.CapacityFull,
                    Title = "Filo Kapasitesi Dolu",
                    Message = cappedByWarehouse
                        ? $"Garaj ve depo kapasiten dolu ({fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots}).\nYeni araç eklemek için önce Deponu yükseltmelisin."
                        : $"Aktif filo slotun dolu ({fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots}).\nYeni araç almak için Filo seviyesini yükselt.",
                    RedirectTarget = cappedByWarehouse ? ActionRedirectTarget.WarehouseUpgrade : ActionRedirectTarget.FleetPanel,
                    RedirectButtonLabel = cappedByWarehouse ? "DEPO YÜKSELT >" : "FİLO YÜKSELT >"
                };
            }

            VehicleTierConfig tier = fleet.GetTierConfig(tierIndex);
            if (tier != null && tier.gemCost > 0)
            {
                if (!eco.CanAffordGems(tier.gemCost))
                {
                    int missingGems = Mathf.Max(1, tier.gemCost - eco.CurrentGems);
                    return new ActionCheckResult
                    {
                        Allowed = false,
                        Blocker = ActionBlockerType.InsufficientMoney,
                        Title = "Yetersiz Elmas",
                        Message = $"Bu aracı almak için yeterli elmasın yok.\nGerekli: {tier.gemCost} Elmas (Eksik: {missingGems})",
                        RedirectTarget = ActionRedirectTarget.MapQuests,
                        RedirectButtonLabel = "GÖREV & FİNANS >"
                    };
                }
                return ActionCheckResult.Ok();
            }

            double price = (tier != null && tier.unlockCost > 0) ? tier.unlockCost : 1200;
            if (!eco.CanAfford(price))
            {
                double missing = Math.Max(1, Math.Ceiling(price - eco.CurrentMoney));
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientMoney,
                    Title = "Yetersiz Bakiye",
                    Message = $"Araç satın almak için yeterli paran yok.\nGerekli: ₺{price:N0} (Eksik: ₺{missing:N0})",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "GÖREV & FİNANS >"
                };
            }

            return ActionCheckResult.Ok();
        }

        public static ActionCheckResult CheckUpgradeGallery()
        {
            var fleet = FleetManager.Instance;
            var eco = EconomyManager.Instance;
            if (fleet == null || eco == null) return ActionCheckResult.Ok();

            ActionCheckResult galCheck = CheckOpenGallery();
            if (!galCheck.Allowed) return galCheck;

            int maxGallery = 6;
            if (fleet.GalleryLevel >= maxGallery)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.AlreadyMaxLevel,
                    Title = "YÜKSELTMELER TAMAMLANDI",
                    Message = "Tüm araç sınıfları galeri maksimum seviyesine ulaştı.\n\nYeni araç satın almak için Araç Galerisi'ni kullanabilirsin.",
                    RedirectTarget = ActionRedirectTarget.VehicleGallery,
                    RedirectButtonLabel = "GALERİYİ AÇ >"
                };
            }

            int reqLvl = fleet.GetRequiredCompanyLevelForGalleryUpgrade();
            int curLvl = fleet.GetCompanyLevel();
            if (curLvl < reqLvl)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientLevel,
                    Title = "Oyuncu Seviyesi Yetersiz",
                    Message = $"Galeri yükseltmek için Oyuncu Sv.{reqLvl} gerekiyor.\nMevcut Seviye: Sv.{curLvl} ({reqLvl - curLvl} seviye kaldı)",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "XP GÖREVLERİ >"
                };
            }

            double cost = fleet.GetGalleryUpgradeCost();
            if (!eco.CanAfford(cost))
            {
                double missing = Math.Max(1, Math.Ceiling(cost - eco.CurrentMoney));
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientMoney,
                    Title = "Yetersiz Bakiye",
                    Message = $"Galeri yükseltmek için ₺{missing:N0} daha gerekiyor.",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "GÖREVLERDEN KAZAN >"
                };
            }

            return ActionCheckResult.Ok();
        }

        public static ActionCheckResult CheckUpgradeFleet()
        {
            var fleet = FleetManager.Instance;
            var eco = EconomyManager.Instance;
            if (fleet == null || eco == null) return ActionCheckResult.Ok();

            int whCap = WarehouseManager.Instance != null ? WarehouseManager.Instance.MaxCourierCapacity : 2;
            if (fleet.FleetLevel * 2 >= whCap)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.CapacityFull,
                    Title = "Depo Kapasitesi Sınırı",
                    Message = $"Filo kapasiten Depo sınırına ({whCap} araç) ulaştı.\nFilo büyütmek için önce Deponu yükseltmelisin.",
                    RedirectTarget = ActionRedirectTarget.WarehouseUpgrade,
                    RedirectButtonLabel = "DEPO YÜKSELT >"
                };
            }

            double cost = fleet.GetFleetUpgradeCost();
            if (!eco.CanAfford(cost))
            {
                double missing = Math.Max(1, Math.Ceiling(cost - eco.CurrentMoney));
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientMoney,
                    Title = "Yetersiz Bakiye",
                    Message = $"Filo yükseltmek için ₺{missing:N0} daha kazanmalısın.",
                    RedirectTarget = ActionRedirectTarget.FinanceOrProfile,
                    RedirectButtonLabel = "FİNANS & ŞİRKET >"
                };
            }

            return ActionCheckResult.Ok();
        }

        public static ActionCheckResult CheckHireDriver(double hireCost)
        {
            var fleet = FleetManager.Instance;
            var eco = EconomyManager.Instance;
            if (fleet == null || eco == null) return ActionCheckResult.Ok();

            if (!fleet.HasFreeDriverSlot)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.CapacityFull,
                    Title = "Personel Kapasitesi Dolu",
                    Message = $"Personel kapasiten dolu ({fleet.HiredDrivers.Count}/{fleet.MaxDriverSlots} şoför).\nÖnce Depo kapasiteni artırmalısın.",
                    RedirectTarget = ActionRedirectTarget.WarehouseUpgrade,
                    RedirectButtonLabel = "DEPO YÜKSELT >"
                };
            }

            if (!eco.CanAfford(hireCost))
            {
                double missing = Math.Max(1, Math.Ceiling(hireCost - eco.CurrentMoney));
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientMoney,
                    Title = "Yetersiz Bakiye",
                    Message = $"Şoför işe almak için ₺{missing:N0} daha gerekiyor.",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "GÖREVLERE GİT >"
                };
            }

            return ActionCheckResult.Ok();
        }

        public static ActionCheckResult CheckAssignDriverToVehicle(int driverId)
        {
            var fleet = FleetManager.Instance;
            if (fleet == null) return ActionCheckResult.Ok();

            HiredDriverUnit drv = fleet.GetDriverById(driverId);
            if (drv != null && drv.isOnLeave)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.FeatureLocked,
                    Title = "Şoför İzinli",
                    Message = $"{drv.driverName} şu an izinli olduğu için araca atanamıyor.",
                    RedirectTarget = ActionRedirectTarget.None
                };
            }

            if (fleet.GetAvailableVehicleCount() <= 0)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.NoAvailableVehicle,
                    Title = "Müsait Araç Bulunmuyor!",
                    Message = "Atama yapabilmek için garajda müsait bir araca ihtiyacın var.\nGaleriden yeni araç alabilir veya bakım/yıkamadaki araçların dönüşünü bekleyebilirsin.",
                    RedirectTarget = ActionRedirectTarget.VehicleGallery,
                    RedirectButtonLabel = "GALERİYE GİT >"
                };
            }

            return ActionCheckResult.Ok();
        }

        public static ActionCheckResult CheckCarWashAccess()
        {
            var cw = CarWashManager.Instance;
            if (cw == null) return ActionCheckResult.Ok();

            if (!cw.IsCarWashUnlocked(out int reqLvl, out int rem))
            {
                int curLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientLevel,
                    Title = "Oto Yıkama Kilitli",
                    Message = $"Araç Yıkama Merkezi Oyuncu Sv.{reqLvl} seviyesinde açılır.\nMevcut Seviye: Sv.{curLvl} ({rem} seviye kaldı)\n\nTeslimat ve bölge görevleriyle XP topla!",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "GÖREVLER & HARİTA >"
                };
            }

            return ActionCheckResult.Ok();
        }

        public static ActionCheckResult CheckSendVehicleToWash(string unitId)
        {
            ActionCheckResult access = CheckCarWashAccess();
            if (!access.Allowed) return access;

            var cw = CarWashManager.Instance;
            var fleet = FleetManager.Instance;
            if (cw == null || fleet == null) return ActionCheckResult.Ok();

            if (string.IsNullOrEmpty(unitId))
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.NoDirtyVehicle,
                    Title = "Uygun Araç Yok",
                    Message = "Yıkanabilecek uygun aracın bulunmuyor.",
                    RedirectTarget = ActionRedirectTarget.FleetPanel,
                    RedirectButtonLabel = "GARAJA GİT >"
                };
            }

            OwnedVehicleUnit veh = fleet.GetVehicleByUnitId(unitId);
            if (veh == null || veh.isInCarWash || veh.isOutOfService || veh.isInMaintenance || veh.dirtiness < 5f)
            {
                string msg = (veh != null && veh.isInMaintenance)
                    ? "Araç bakımda olduğu için yıkamaya gönderilemiyor."
                    : ((veh != null && veh.isOutOfService)
                        ? "Arızalı araç önce tamir edilmelidir."
                        : "Yıkanabilecek uygun aracın bulunmuyor.\nAraçların teslimat yaptıkça kirlenir ve yıkamaya uygun hale gelir.");

                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.NoDirtyVehicle,
                    Title = veh != null && veh.isInMaintenance ? "Araç Bakımda" : "Uygun Araç Yok",
                    Message = msg,
                    RedirectTarget = ActionRedirectTarget.FleetPanel,
                    RedirectButtonLabel = "GARAJA GİT >"
                };
            }

            if (cw.TotalWorkerCount <= 0)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.NoWashWorker,
                    Title = "Yıkama İşçisi Yok",
                    Message = "Araç yıkama işlemini başlatmak için önce Yıkama İşçisi işe almalısın.",
                    RedirectTarget = ActionRedirectTarget.CarWashWorkers,
                    RedirectButtonLabel = "İŞÇİ YÖNETİMİ >"
                };
            }

            return ActionCheckResult.Ok();
        }

        public static ActionCheckResult CheckHireWashWorker()
        {
            ActionCheckResult access = CheckCarWashAccess();
            if (!access.Allowed) return access;

            var cw = CarWashManager.Instance;
            var eco = EconomyManager.Instance;
            if (cw == null || eco == null) return ActionCheckResult.Ok();

            if (cw.TotalWorkerCount >= cw.MaxWorkerCapacity)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.CapacityFull,
                    Title = "İşçi Kapasitesi Dolu",
                    Message = $"Yıkama işçi kapasiten dolu ({cw.TotalWorkerCount}/{cw.MaxWorkerCapacity}).\nDaha fazla işçi almak için işçi kapasitesini veya yıkama binasını yükselt.",
                    RedirectTarget = ActionRedirectTarget.CarWashWorkers,
                    RedirectButtonLabel = "KAPASİTEYİ ARTIR"
                };
            }

            double cost = cw.GetNextWorkerHireCost();
            if (!eco.CanAfford(cost))
            {
                double missing = Math.Max(1, Math.Ceiling(cost - eco.CurrentMoney));
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientMoney,
                    Title = "Yetersiz Bakiye",
                    Message = $"Yıkama işçisi işe almak için ₺{missing:N0} daha gerekiyor.",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "GÖREVLERE GİT >"
                };
            }

            return ActionCheckResult.Ok();
        }

        public static ActionCheckResult CheckGenericMoneyOrLevel(string actionTitle, bool isMax, int requiredPlayerLevel, double cost, int requiredWarehouseLevel = 0)
        {
            if (isMax)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.AlreadyMaxLevel,
                    Title = "YÜKSELTMELER TAMAMLANDI",
                    Message = $"{actionTitle} zaten maksimum seviyeye ulaştı.\n\nFilon bu kategoride en yüksek performansta çalışıyor.",
                    RedirectTarget = ActionRedirectTarget.None
                };
            }

            if (requiredWarehouseLevel > 0 && WarehouseManager.Instance != null && WarehouseManager.Instance.WarehouseLevel < requiredWarehouseLevel)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.CapacityFull,
                    Title = "Depo Seviyesi Yetersiz",
                    Message = $"{actionTitle} için Depo Sv.{requiredWarehouseLevel} gerekiyor.\nÖnce Deponu yükseltmelisin.",
                    RedirectTarget = ActionRedirectTarget.WarehouseUpgrade,
                    RedirectButtonLabel = "DEPO YÜKSELT >"
                };
            }

            int curLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            if (requiredPlayerLevel > 0 && curLvl < requiredPlayerLevel)
            {
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientLevel,
                    Title = "Seviye Yetersiz",
                    Message = $"{actionTitle} için Oyuncu Sv.{requiredPlayerLevel} gerekiyor.\nMevcut Seviye: Sv.{curLvl} ({requiredPlayerLevel - curLvl} seviye kaldı)",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "XP GÖREVLERİ >"
                };
            }

            if (EconomyManager.Instance != null && !EconomyManager.Instance.CanAfford(cost))
            {
                double missing = Math.Max(1, Math.Ceiling(cost - EconomyManager.Instance.CurrentMoney));
                return new ActionCheckResult
                {
                    Allowed = false,
                    Blocker = ActionBlockerType.InsufficientMoney,
                    Title = "Yetersiz Bakiye",
                    Message = $"{actionTitle} için yeterli paran yok.\nGerekli: ₺{cost:N0} (Eksik: ₺{missing:N0})",
                    RedirectTarget = ActionRedirectTarget.MapQuests,
                    RedirectButtonLabel = "GÖREVLERDEN KAZAN >"
                };
            }

            return ActionCheckResult.Ok();
        }
    }

    /// <summary>
    /// Eksik kosul durumunda oyuncuyu dogrudan cozum ekranina goturen yonlendirme yoneticisi.
    /// </summary>
    public static class ActionNavigationManager
    {
        public static void NavigateTo(ActionRedirectTarget target)
        {
            if (target == ActionRedirectTarget.None) return;

            if (WarehouseUpgradeModalUI.Instance != null && target != ActionRedirectTarget.WarehouseUpgrade)
                WarehouseUpgradeModalUI.Instance.Close();
            if (VehicleGalleryModal.Instance != null && target != ActionRedirectTarget.VehicleGallery)
                VehicleGalleryModal.Instance.CloseGallery();

            switch (target)
            {
                case ActionRedirectTarget.VehicleGallery:
                    if (FleetManager.Instance != null && FleetManager.Instance.IsGalleryAccessible(out _, out _))
                        VehicleGalleryModal.Instance?.OpenGallery();
                    else
                        UIManager.Instance?.SwitchTab(GameTab.Vehicles);
                    break;

                case ActionRedirectTarget.FleetPanel:
                    UIManager.Instance?.OpenFleetUpgradeFromGallery();
                    break;

                case ActionRedirectTarget.WarehouseUpgrade:
                    UIManager.Instance?.OpenWarehouseUpgradeScreen();
                    break;

                case ActionRedirectTarget.DriversPanel:
                    UIManager.Instance?.SwitchTab(GameTab.Drivers);
                    break;

                case ActionRedirectTarget.CarWashPanel:
                    UIManager.Instance?.SwitchTab(GameTab.CarWash);
                    break;

                case ActionRedirectTarget.CarWashWorkers:
                    UIManager.Instance?.OpenCarWashWorkersTab();
                    break;

                case ActionRedirectTarget.MapQuests:
                    UIManager.Instance?.SwitchTab(GameTab.Home);
                    MapManager.Instance?.OpenMap(2);
                    break;

                case ActionRedirectTarget.FinanceOrProfile:
                    UIManager.Instance?.SwitchTab(GameTab.Profile);
                    break;
            }
        }
    }

    /// <summary>
    /// Kullanilamayan butonlara basildiginda Toy City tasarimina uygun aciklayici pencere + akilli yonlendirme gosterir.
    /// </summary>
    public class ActionFeedbackManager : MonoBehaviour
    {
        public static ActionFeedbackManager Instance { get; private set; }

        private GameObject _modalRoot;
        private Image _headerBg;
        private Image _headerIcon;
        private Text _txtTitle;
        private Text _txtMessage;
        private Button _btnRedirect;
        private Text _txtRedirectLabel;
        private ActionRedirectTarget _pendingRedirect;
        private Sprite _cardSprite;
        private Sprite _closeSprite;
        private bool _built;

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

        public void Initialize(Transform parentCanvas, Sprite cardSprite, Sprite closeSprite)
        {
            _cardSprite = cardSprite;
            _closeSprite = closeSprite;
            if (!_built)
            {
                BuildModal(parentCanvas);
                _built = true;
            }
        }

        public static void ShowBlockedFeedback(ActionCheckResult check)
        {
            if (check.Allowed) return;
            AudioManager.Instance?.PlayPenalty();

            if (Instance != null)
            {
                Instance.OpenModal(check);
            }
            else
            {
                UIManager.Instance?.ShowToast(check.Message, isWarning: true);
            }
        }

        private void BuildModal(Transform parentCanvas)
        {
            Image root = UIStyleHelper.CreatePanel(
                parentCanvas, "Action_Guidance_Modal", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, false);

            Canvas c = root.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 85;
            root.gameObject.AddComponent<GraphicRaycaster>();

            Image scrimClose = UIStyleHelper.CreatePanel(
                root.transform, "GuidanceScrim", UIPalette.ModalScrim, null,
                Vector2.zero, Vector2.one, true);
            Button scrimBtn = scrimClose.gameObject.AddComponent<Button>();
            scrimBtn.transition = Selectable.Transition.None;
            scrimBtn.onClick.AddListener(Close);

            Sprite sheetSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : _cardSprite;
            Image card = UIStyleHelper.CreatePanel(
                root.transform, "GuidanceCard", UIPalette.SurfaceCream, sheetSpr,
                new Vector2(0.055f, 0.24f), new Vector2(0.945f, 0.76f), true);
            UIKenneySkin.AddModalBorderOverlay(card.transform);

            _headerBg = UIStyleHelper.CreatePanel(
                card.transform, "HeaderBand", UIPalette.Secondary, _cardSprite,
                new Vector2(0.03f, 0.785f), new Vector2(0.97f, 0.965f), false);

            _headerIcon = UIKenneyIcons.PlaceIcon(
                _headerBg.transform, "warning", Color.white,
                new Vector2(0.03f, 0.18f), new Vector2(0.12f, 0.82f), "HdrIcon");

            _txtTitle = UIStyleHelper.CreateLabel(
                _headerBg.transform, "Title", "BİLGİ", 22, 29,
                Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.13f, 0.08f), new Vector2(0.85f, 0.92f));

            Button btnX = UIStyleHelper.CreateIconButton(
                _headerBg.transform, "Btn_Close", UIPalette.Danger, _cardSprite, _closeSprite,
                new Vector2(0.86f, 0.14f), new Vector2(0.97f, 0.86f), 0.25f);
            btnX.onClick.AddListener(Close);

            Image msgCard = UIStyleHelper.CreatePanel(
                card.transform, "MsgCard", Color.white, _cardSprite,
                new Vector2(0.04f, 0.265f), new Vector2(0.96f, 0.755f), false);

            _txtMessage = UIStyleHelper.CreateLabel(
                msgCard.transform, "MsgTxt", "", 21, 27,
                UIPalette.TextDark, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f));
            _txtMessage.lineSpacing = 1.26f;

            Button btnClose = UIStyleHelper.CreateButton(
                card.transform, "Btn_Dismiss", "KAPAT",
                UIPalette.SlateInactive, _cardSprite,
                new Vector2(0.04f, 0.055f), new Vector2(0.37f, 0.225f), out _, 19, 24);
            btnClose.onClick.AddListener(Close);

            _btnRedirect = UIStyleHelper.CreateButton(
                card.transform, "Btn_Redirect", "GİT >",
                UIPalette.Primary, _cardSprite,
                new Vector2(0.40f, 0.055f), new Vector2(0.96f, 0.225f), out _txtRedirectLabel, 19, 24);
            _btnRedirect.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                ActionRedirectTarget target = _pendingRedirect;
                CloseSilent();
                ActionNavigationManager.NavigateTo(target);
            });

            _modalRoot = root.gameObject;
            _modalRoot.SetActive(false);
        }

        private void OpenModal(ActionCheckResult check)
        {
            if (!_built && UIManager.Instance != null)
            {
                Initialize(UIManager.Instance.transform, null, UIManager.Instance.closeIconSprite);
            }
            if (_modalRoot == null) return;

            if (_headerBg != null)
            {
                _headerBg.color = check.Blocker == ActionBlockerType.InsufficientMoney
                    ? UIPalette.Secondary
                    : (check.Blocker == ActionBlockerType.AlreadyMaxLevel ? UIPalette.Primary : UIPalette.Danger);
            }

            if (_headerIcon != null)
            {
                Sprite icoSpr = UIKenneyIcons.Get(check.Blocker == ActionBlockerType.AlreadyMaxLevel ? "check" : "warning");
                if (icoSpr != null) _headerIcon.sprite = icoSpr;
            }

            if (_txtTitle != null) _txtTitle.text = string.IsNullOrEmpty(check.Title) ? "İŞLEM ENGELLENDİ" : check.Title;
            if (_txtMessage != null) _txtMessage.text = check.Message;

            _pendingRedirect = check.RedirectTarget;
            if (_btnRedirect != null)
            {
                bool hasRedirect = check.RedirectTarget != ActionRedirectTarget.None;
                _btnRedirect.gameObject.SetActive(hasRedirect);
                if (hasRedirect && _txtRedirectLabel != null)
                {
                    _txtRedirectLabel.text = string.IsNullOrEmpty(check.RedirectButtonLabel) ? "ÇÖZÜME GİT >" : check.RedirectButtonLabel;
                }
            }

            _modalRoot.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_modalRoot, 0.14f);
        }

        public void Close()
        {
            AudioManager.Instance?.PlayClick();
            CloseSilent();
        }

        private void CloseSilent()
        {
            if (_modalRoot != null)
                UISmoothAnimator.Close(_modalRoot, 0.11f);
        }
    }
}
