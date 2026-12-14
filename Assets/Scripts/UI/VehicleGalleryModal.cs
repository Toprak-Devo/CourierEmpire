using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.UI
{
    [Serializable]
    public class VehicleSlotUI
    {
        public Image cardBackground;
        public Image vehiclePhoto;
        public Text titleText;
        public Text statsText;
        public Button actionButton;
        public Text actionButtonText;
    }

    public class VehicleGalleryModal : MonoBehaviour
    {
        public static VehicleGalleryModal Instance { get; private set; }

        [Header("Modal ve Baslik")]
        public GameObject modalOverlay;
        public Button btnCloseGallery;
        public Text txtHeaderLevelInfo;

        [Header("5 Arac Karti Slotu")]
        public List<VehicleSlotUI> vehicleSlots = new List<VehicleSlotUI>();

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
            if (btnCloseGallery != null)
                btnCloseGallery.onClick.AddListener(HandleCloseClicked);

            for (int i = 0; i < vehicleSlots.Count; i++)
            {
                int index = i;
                if (vehicleSlots[i].actionButton != null)
                {
                    vehicleSlots[i].actionButton.onClick.AddListener(() => OnSlotClicked(index));
                }
            }

            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged += HandleFleetOrMoneyChanged;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged += HandleMoneyChanged;

            if (modalOverlay != null)
                modalOverlay.SetActive(false);
        }

        private void OnDestroy()
        {
            if (FleetManager.Instance != null)
                FleetManager.Instance.OnFleetChanged -= HandleFleetOrMoneyChanged;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.OnMoneyChanged -= HandleMoneyChanged;
            if (Instance == this) Instance = null;
        }

        private void HandleCloseClicked()
        {
            AudioManager.Instance?.PlayClick();
            CloseGallery();
        }

        private void HandleMoneyChanged(double _)
        {
            if (modalOverlay != null && modalOverlay.activeInHierarchy)
                RefreshGallery();
        }

        private void HandleFleetOrMoneyChanged()
        {
            if (modalOverlay != null && modalOverlay.activeInHierarchy)
                RefreshGallery();
        }

        public void OpenGallery()
        {
            if (modalOverlay == null) return;

            modalOverlay.transform.SetAsLastSibling();

            Canvas overrideCanvas = modalOverlay.GetComponent<Canvas>();
            if (overrideCanvas == null)
                overrideCanvas = modalOverlay.AddComponent<Canvas>();
            overrideCanvas.overrideSorting = true;
            overrideCanvas.sortingOrder = 50;

            if (modalOverlay.GetComponent<GraphicRaycaster>() == null)
                modalOverlay.AddComponent<GraphicRaycaster>();

            RefreshGallery();
            UISmoothAnimator.Open(modalOverlay, 0.18f);
        }

        public void CloseGallery()
        {
            if (modalOverlay != null)
                UISmoothAnimator.Close(modalOverlay, 0.12f);
        }

        private void OnSlotClicked(int tierIndex)
        {
            var fleet = FleetManager.Instance;
            if (fleet == null) return;

            // Filo doluysa direkt Filo Yukselt ekranina yonlendir!
            if (fleet.IsTierUnlocked(tierIndex) && fleet.TotalOwnedVehicles >= fleet.MaxVehicleSlots)
            {
                AudioManager.Instance?.PlayClick();
                CloseGallery();
                UIManager.Instance?.OpenFleetUpgradeFromGallery();
                return;
            }

            if (fleet.TrySelectOrUnlockTier(tierIndex))
            {
                AudioManager.Instance?.PlayUpgrade();
                SaveManager.Instance?.SaveGame();
                RefreshGallery();
            }
        }

        public void RefreshGallery()
        {
            var fleet = FleetManager.Instance;
            if (fleet == null) return;

            if (txtHeaderLevelInfo != null)
            {
                txtHeaderLevelInfo.text =
                    $"GALERI Lv.{fleet.GalleryLevel}  |  FILO SLOTU: {fleet.TotalOwnedVehicles}/{fleet.MaxVehicleSlots}";
            }

            var tiers = fleet.VehicleTiers;
            for (int i = 0; i < vehicleSlots.Count; i++)
            {
                var slot = vehicleSlots[i];
                if (i >= tiers.Count) continue;

                VehicleTierConfig cfg = tiers[i];
                bool unlocked = fleet.IsTierUnlocked(i);
                bool canBuy = fleet.CanUnlockOrSelectTier(i, out string statusLabel);

                int ownedCount = 0;
                for (int v = 0; v < fleet.OwnedVehicles.Count; v++)
                {
                    if (fleet.OwnedVehicles[v].tierIndex == i) ownedCount++;
                }

                if (slot.vehiclePhoto != null && cfg.previewIcon != null)
                {
                    slot.vehiclePhoto.sprite = cfg.previewIcon;
                    slot.vehiclePhoto.preserveAspect = true;
                    slot.vehiclePhoto.color = unlocked ? Color.white : new Color(0.55f, 0.58f, 0.64f, 0.85f);
                }

                if (slot.titleText != null)
                {
                    slot.titleText.text = unlocked
                        ? $"{cfg.tierName}  [Garajda: {ownedCount}]"
                        : $"{cfg.tierName}  (Galeri Lv.{i + 1})";
                }

                if (slot.statsText != null)
                {
                    slot.statsText.text = $"Hız: {cfg.speedMultiplier:0.00}x  |  Kazanç: {cfg.rewardMultiplier:0.00}x";
                }

                bool isFleetFull = unlocked && fleet.TotalOwnedVehicles >= fleet.MaxVehicleSlots;

                if (slot.actionButton != null)
                {
                    slot.actionButton.interactable = canBuy || isFleetFull;
                    Image btnImg = slot.actionButton.GetComponent<Image>();
                    if (btnImg != null)
                    {
                        btnImg.color = isFleetFull
                            ? UIPalette.Secondary
                            : (canBuy ? (unlocked ? UIPalette.Primary : UIPalette.Secondary) : UIPalette.Disabled);
                    }
                }

                if (slot.actionButtonText != null)
                    slot.actionButtonText.text = isFleetFull ? "FİLO DOLU\nFİLO YÜKSELT >" : statusLabel;

                if (slot.cardBackground != null)
                {
                    slot.cardBackground.color = unlocked
                        ? UIPalette.SlateDark
                        : new Color(0.16f, 0.21f, 0.29f, 0.92f);
                }
            }
        }
    }
}
