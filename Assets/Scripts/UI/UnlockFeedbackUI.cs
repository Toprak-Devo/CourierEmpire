using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Progression;
using CourierEmpire.Progression.Unlocks;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;
using CourierEmpire.World;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Event-driven kilit geri bildirimi: kilitli hedeflerde siluet+"?", ana ekranda sonraki hedef ve acilma kutlamasi.
    /// </summary>
    public class UnlockFeedbackUI : MonoBehaviour
    {
        public static UnlockFeedbackUI Instance { get; private set; }

        private struct BoundTarget
        {
            public string UnlockId;
            public RectTransform TargetRect;
            public GameObject SilhouetteOverlay;
        }

        private readonly List<BoundTarget> _targets = new List<BoundTarget>(8);
        private UnlockLockedPopupUI _popup;

        private GameObject _goalPill;
        private RectTransform _goalPillRt;
        private Text _txtGoalHeader;
        private Text _txtGoalProgress;
        private ModernProgressBarHandle _goalBar;
        private GameObject _goalBadgeGo;
        private Text _txtCollapseArrow;
        private bool _isGoalCollapsed;
        private CompiledUnlockEntry _currentGoal;

        private bool _homeVisible = true;
        private bool _subscribed;
        private bool _eventsSubscribed;
        private bool _hasDynamicGoal;
        private Action _dynamicGoalAction;
        private float _dynamicRefreshTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        public void Initialize(Sprite closeIcon)
        {
            if (_popup == null)
            {
                _popup = gameObject.GetComponent<UnlockLockedPopupUI>();
                if (_popup == null) _popup = gameObject.AddComponent<UnlockLockedPopupUI>();
                _popup.Initialize(closeIcon);
            }

            if (_goalPill == null) BuildNextGoalPill();
            Subscribe();
            RefreshAllVisuals();
        }

        private void OnDestroy()
        {
            if (_subscribed && UnlockService.Instance != null)
            {
                UnlockService.Instance.OnUnlockProgressChanged -= RefreshAllVisuals;
                UnlockService.Instance.OnFeatureUnlocked -= HandleFeatureUnlocked;
            }
            if (_eventsSubscribed)
            {
                if (FleetManager.Instance != null) FleetManager.Instance.OnFleetChanged -= RefreshAllVisuals;
                if (WarehouseManager.Instance != null) WarehouseManager.Instance.OnWarehouseUpgraded -= HandleWarehouseChanged;
                if (PlayerLevelSystem.Instance != null) PlayerLevelSystem.Instance.OnLevelUp -= HandlePlayerLevelUp;
                _eventsSubscribed = false;
            }
            _subscribed = false;
            if (Instance == this) Instance = null;
        }

        private void HandleWarehouseChanged(int _) => RefreshAllVisuals();
        private void HandlePlayerLevelUp(LevelUpEventArgs _) => RefreshAllVisuals();

        private void Update()
        {
            if (!_homeVisible || _goalPill == null) return;
            _dynamicRefreshTimer += Time.unscaledDeltaTime;
            if (_dynamicRefreshTimer >= 0.75f)
            {
                _dynamicRefreshTimer = 0f;
                RefreshDynamicGoalCard();
                UpdateGoalPillVisibility();
            }
        }

        public void RegisterTarget(string unlockId, RectTransform targetRect)
        {
            if (string.IsNullOrEmpty(unlockId) || targetRect == null) return;

            for (int i = 0; i < _targets.Count; i++)
            {
                if (_targets[i].TargetRect == targetRect && _targets[i].UnlockId == unlockId)
                    return;
            }

            GameObject overlay = CreateSilhouetteOverlay(targetRect);
            _targets.Add(new BoundTarget
            {
                UnlockId = unlockId,
                TargetRect = targetRect,
                SilhouetteOverlay = overlay
            });

            bool unlocked = UnlockService.Instance == null || UnlockService.Instance.IsUnlocked(unlockId);
            overlay.SetActive(!unlocked);
        }

        public void SetHomeVisible(bool visible)
        {
            _homeVisible = visible;
            UpdateGoalPillVisibility();
        }

        public void ShowLockedDetail(string unlockId)
        {
            if (_popup == null || UnlockService.Instance == null) return;
            if (UnlockService.Instance.TryGetEntry(unlockId, out CompiledUnlockEntry entry))
            {
                _popup.Show(entry);
            }
        }

        private void Subscribe()
        {
            if (!_subscribed && UnlockService.Instance != null)
            {
                _subscribed = true;
                UnlockService.Instance.OnUnlockProgressChanged += RefreshAllVisuals;
                UnlockService.Instance.OnFeatureUnlocked += HandleFeatureUnlocked;
            }
            if (!_eventsSubscribed)
            {
                _eventsSubscribed = true;
                if (FleetManager.Instance != null) FleetManager.Instance.OnFleetChanged += RefreshAllVisuals;
                if (WarehouseManager.Instance != null) WarehouseManager.Instance.OnWarehouseUpgraded += HandleWarehouseChanged;
                if (PlayerLevelSystem.Instance != null) PlayerLevelSystem.Instance.OnLevelUp += HandlePlayerLevelUp;
            }
        }

        private void RefreshAllVisuals()
        {
            var svc = UnlockService.Instance;
            if (svc != null)
            {
                for (int i = 0; i < _targets.Count; i++)
                {
                    var t = _targets[i];
                    if (t.SilhouetteOverlay == null) continue;
                    bool unlocked = svc.IsUnlocked(t.UnlockId);
                    t.SilhouetteOverlay.SetActive(!unlocked);
                }

                _currentGoal = svc.GetClosestLockedEntry();
            }

            if (!RefreshDynamicGoalCard() && _currentGoal != null && _goalPill != null)
            {
                if (_txtGoalHeader != null)
                    _txtGoalHeader.text = UnlockLocalization.Get("ui.next_goal");

                if (_txtGoalProgress != null)
                {
                    if (_currentGoal.Conditions.Length > 0)
                    {
                        UnlockConditionProgress p = _currentGoal.Conditions[0].GetProgress();
                        _txtGoalProgress.text = UnlockLocalization.FormatProgress(p);
                    }
                    else
                    {
                        _txtGoalProgress.text = UnlockLocalization.Get("ui.locked_unknown");
                    }
                }

                if (_goalBar.FillRect != null)
                    _goalBar.FillRect.anchorMax = new Vector2(Mathf.Clamp01(_currentGoal.GetOverallNormalizedProgress()), 1f);
            }

            UpdateGoalPillVisibility();
        }

        /// <summary>
        /// Oyuncu ilerlemesine gore "Sonraki Hedef" kartini oncelik sirasiyla gunceller.
        /// </summary>
        private bool RefreshDynamicGoalCard()
        {
            _hasDynamicGoal = false;
            _dynamicGoalAction = null;
            if (_goalPill == null) return false;

            int totalVehicles = FleetManager.Instance != null ? FleetManager.Instance.OwnedVehicles.Count : 1;
            int totalDrivers = FleetManager.Instance != null ? FleetManager.Instance.HiredDrivers.Count : 1;
            int depotLevel = WarehouseManager.Instance != null ? WarehouseManager.Instance.WarehouseLevel : 1;
            int playerLevel = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
            bool fuelBuilt = BuildingConstructionManager.Instance == null
                || BuildingConstructionManager.Instance.IsConstructed(WorldBuildingKind.FuelStation);

            string title = null;
            float norm = 0f;
            Action onClick = null;

            if (totalVehicles < 2)
            {
                title = "2. Aracını Satın Al";
                norm = Mathf.Clamp01(totalVehicles / 2f);
                onClick = OpenVehicleGalleryOrTab;
            }
            else if (totalDrivers < totalVehicles)
            {
                title = "Boştaki Araca Şoför Ata";
                norm = Mathf.Clamp01(totalDrivers / (float)Mathf.Max(1, totalVehicles));
                onClick = () => UIManager.Instance?.SwitchTab(GameTab.Drivers);
            }
            else if (depotLevel < 2)
            {
                title = "Depoyu Seviye 2'ye Yükselt";
                norm = Mathf.Clamp01(depotLevel / 2f);
                onClick = () => UIManager.Instance?.SwitchTab(GameTab.Warehouses);
            }
            else if (playerLevel < 3)
            {
                title = "Oyuncu Seviyesi 3'e Ulaş (Benzinlik Açılır)";
                norm = Mathf.Clamp01(playerLevel / 3f);
                onClick = () => UIManager.Instance?.SwitchTab(GameTab.Profile);
            }
            else if (!fuelBuilt)
            {
                title = "Benzin İstasyonunu İnşa Et";
                norm = 0f;
                onClick = () => FuelStationPanelUI.EnsureInstance()?.OpenFuelStation();
            }
            else if (playerLevel < 5)
            {
                title = "Oyuncu Seviyesi 5'e Ulaş (Yıkama Açılır)";
                norm = Mathf.Clamp01(playerLevel / 5f);
                onClick = () => UIManager.Instance?.SwitchTab(GameTab.CarWash);
            }
            else if (playerLevel < 8)
            {
                title = "Oyuncu Seviyesi 8'e Ulaş (Atölye Açılır)";
                norm = Mathf.Clamp01(playerLevel / 8f);
                onClick = () => UIManager.Instance?.OpenRepairShop();
            }
            else if (playerLevel < 12)
            {
                title = "Oyuncu Seviyesi 12'ye Ulaş (Şehir Merkezi Açılır)";
                norm = Mathf.Clamp01(playerLevel / 12f);
                onClick = () => UIManager.Instance?.SwitchTab(GameTab.Profile);
            }

            if (title == null) return false;

            _hasDynamicGoal = true;
            _dynamicGoalAction = onClick;

            if (_txtGoalHeader != null)
                _txtGoalHeader.text = "SONRAKİ HEDEF";
            if (_txtGoalProgress != null)
                _txtGoalProgress.text = title;
            if (_goalBar.FillRect != null)
                _goalBar.FillRect.anchorMax = new Vector2(norm, 1f);
            return true;
        }

        private static void OpenVehicleGalleryOrTab()
        {
            if (VehicleGalleryModal.Instance != null)
            {
                VehicleGalleryModal.Instance.OpenGallery();
                return;
            }
            UIManager.Instance?.SwitchTab(GameTab.Vehicles);
        }

        private void UpdateGoalPillVisibility()
        {
            if (_goalPill != null)
                _goalPill.SetActive(_homeVisible && (_hasDynamicGoal || _currentGoal != null));
        }

        private void HandleFeatureUnlocked(UnlockDefinitionSO def)
        {
            RefreshAllVisuals();
            if (def == null) return;

            AudioManager.Instance?.PlayUpgrade();
            string title = UnlockLocalization.Get(def.titleLocKey);
            string toast = string.Format(UnlockLocalization.Get("ui.unlocked_toast"), title);
            UIManager.Instance?.ShowInfoToast(toast);

            for (int i = 0; i < _targets.Count; i++)
            {
                if (_targets[i].UnlockId == def.unlockId && _targets[i].TargetRect != null)
                {
                    StartCoroutine(PlayUnlockPunch(_targets[i].TargetRect));
                }
            }
        }

        private IEnumerator PlayUnlockPunch(RectTransform target)
        {
            if (target == null) yield break;
            Vector3 baseScale = target.localScale;
            float elapsed = 0f;
            const float dur = 0.35f;

            while (elapsed < dur && target != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float bump = Mathf.Sin(t * Mathf.PI) * 0.14f;
                target.localScale = baseScale * (1f + bump);
                yield return null;
            }

            if (target != null) target.localScale = baseScale;
        }

        private static GameObject CreateSilhouetteOverlay(RectTransform parent)
        {
            Image bg = UIStyleHelper.CreatePanel(
                parent, "Unlock_Silhouette", new Color(0.08f, 0.11f, 0.17f, 0.90f), UIKenneySkin.ButtonFlat,
                Vector2.zero, Vector2.one, false);

            UIStyleHelper.CreateLabel(
                bg.transform, "QMark", UnlockLocalization.Get("ui.locked_unknown"),
                18, 28, new Color(0.88f, 0.93f, 1f, 1f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, UIFontWeight.Bold);

            bg.transform.SetAsLastSibling();
            return bg.gameObject;
        }

        private void BuildNextGoalPill()
        {
            Sprite cardSpr = UIKenneySkin.RoundedRectSprite != null ? UIKenneySkin.RoundedRectSprite : UIKenneySkin.ButtonFlat;
            // Ust HUD'un (0.825-1.000) hemen altinda, SafeArea uyumlu konum
            Image pill = UIStyleHelper.CreatePanel(
                transform, "Next_Unlock_Goal_Pill", new Color(0.055f, 0.105f, 0.185f, 0.96f), cardSpr,
                new Vector2(0.03f, 0.770f), new Vector2(0.680f, 0.818f), true);
            pill.type = Image.Type.Sliced;
            pill.pixelsPerUnitMultiplier = 1f;
            _goalPillRt = pill.rectTransform;

            SafeAreaFitter safe = pill.gameObject.AddComponent<SafeAreaFitter>();
            safe.Configure(top: true, bottom: false);

            Outline pillOut = pill.gameObject.AddComponent<Outline>();
            pillOut.effectColor = new Color(0.376f, 0.757f, 0.898f, 0.48f); // #60C1E5 yumusak parlak cerceve
            pillOut.effectDistance = new Vector2(1.25f, -1.25f);

            Shadow pillSh = pill.gameObject.AddComponent<Shadow>();
            pillSh.effectColor = new Color(0.01f, 0.03f, 0.06f, 0.48f);
            pillSh.effectDistance = new Vector2(0f, -4f);

            Button btn = pill.gameObject.AddComponent<Button>();
            btn.targetGraphic = pill;
            pill.gameObject.AddComponent<UIButtonFeedback>();
            btn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (_isGoalCollapsed)
                {
                    SetGoalCollapsed(false);
                    return;
                }
                if (_hasDynamicGoal && _dynamicGoalAction != null)
                {
                    _dynamicGoalAction.Invoke();
                    return;
                }
                if (_currentGoal != null) _popup?.Show(_currentGoal);
            });

            // Hedef / yildiz rozeti
            Image badge = UIStyleHelper.CreatePanel(
                pill.transform, "GoalIconBadge", new Color(0.129f, 0.588f, 0.953f, 1f), UIKenneySkin.PillSprite,
                new Vector2(0.025f, 0.14f), new Vector2(0.135f, 0.86f), false);
            badge.type = Image.Type.Sliced;
            UIKenneyIcons.PlaceIcon(
                badge.transform, "star", Color.white,
                new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), "GoalIco");
            _goalBadgeGo = badge.gameObject;

            _txtGoalHeader = UIStyleHelper.CreateLabel(
                pill.transform, "Header", UnlockLocalization.Get("ui.next_goal"),
                11, 14, new Color(0.65f, 0.84f, 0.98f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.155f, 0.56f), new Vector2(0.855f, 0.92f), UIFontWeight.Bold);

            _txtGoalProgress = UIStyleHelper.CreateLabel(
                pill.transform, "Progress", string.Empty,
                12, 16, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.155f, 0.27f), new Vector2(0.855f, 0.60f), UIFontWeight.SemiBold);

            _goalBar = ModernUIKit.CreateModernProgressBar(
                pill.transform, "GoalBar", 0f, new Color(0.376f, 0.757f, 0.898f, 1f),
                new Vector2(0.155f, 0.08f), new Vector2(0.855f, 0.23f), false);

            // Gizlenebilir / daraltilabilir ok butonu (▲ / ▼)
            Image toggleBg = UIStyleHelper.CreatePanel(
                pill.transform, "Btn_ToggleCollapse", new Color(0.14f, 0.24f, 0.36f, 0.92f), UIKenneySkin.PillSprite,
                new Vector2(0.875f, 0.20f), new Vector2(0.975f, 0.80f), true);
            toggleBg.type = Image.Type.Sliced;
            _txtCollapseArrow = UIStyleHelper.CreateLabel(
                toggleBg.transform, "Arrow", "▲",
                12, 16, new Color(0.85f, 0.94f, 1f, 1f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, UIFontWeight.Bold);
            Button toggleBtn = toggleBg.gameObject.AddComponent<Button>();
            toggleBtn.targetGraphic = toggleBg;
            toggleBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                SetGoalCollapsed(!_isGoalCollapsed);
            });

            _goalPill = pill.gameObject;
            _goalPill.SetActive(false);
        }

        private void SetGoalCollapsed(bool collapsed)
        {
            _isGoalCollapsed = collapsed;
            if (_goalPillRt != null)
            {
                _goalPillRt.anchorMin = new Vector2(0.03f, 0.770f);
                _goalPillRt.anchorMax = new Vector2(collapsed ? 0.165f : 0.680f, 0.818f);
                _goalPillRt.offsetMin = Vector2.zero;
                _goalPillRt.offsetMax = Vector2.zero;
            }
            if (_txtGoalHeader != null) _txtGoalHeader.gameObject.SetActive(!collapsed);
            if (_txtGoalProgress != null) _txtGoalProgress.gameObject.SetActive(!collapsed);
            if (_goalBar.FillRect != null && _goalBar.FillRect.parent != null && _goalBar.FillRect.parent.parent != null)
                _goalBar.FillRect.parent.parent.gameObject.SetActive(!collapsed);
            if (_goalBadgeGo != null)
            {
                RectTransform bRt = _goalBadgeGo.GetComponent<RectTransform>();
                if (bRt != null)
                {
                    bRt.anchorMin = new Vector2(collapsed ? 0.08f : 0.025f, 0.14f);
                    bRt.anchorMax = new Vector2(collapsed ? 0.48f : 0.135f, 0.86f);
                }
            }
            if (_txtCollapseArrow != null)
            {
                _txtCollapseArrow.text = collapsed ? "▼" : "▲";
                RectTransform tRt = _txtCollapseArrow.transform.parent.GetComponent<RectTransform>();
                if (tRt != null)
                {
                    tRt.anchorMin = new Vector2(collapsed ? 0.54f : 0.875f, 0.20f);
                    tRt.anchorMax = new Vector2(collapsed ? 0.94f : 0.975f, 0.80f);
                }
            }
        }
    }
}
