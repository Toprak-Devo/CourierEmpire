# Courier Empire — UI/UX Audit

## Key Improvements Applied
- **Bottom Navigation:** Balanced 5-tab layout — `Ana Sayfa | Araçlar | Şoförler | Depolar | Haritalar` (active highlight synced with `MapManager.IsMapOpen`, mini red dot for claimable/pending region quests).
- **Right Side Menu:** Simplified to 2 buttons (`ŞİRKET`, `GÖREVLER`). Left-bottom pop-out menu removed.
- **Full-Height Modals:** `modalBackdrop` extended to `y: 0.095..0.818` right below the Top HUD.
- **Vehicles (`Araçlar`) & Purchase (`Araç Satın Al`):**
  - Speed/Income upgrade buttons removed (driven by vehicles, managers, regions).
  - Fixed `VerticalLayoutGroup.childControlHeight = true` (`220f` cards) to stop card clipping.
  - Added collapsible `Filtre: Tümü ▾` Logistics Company dropdown and gallery company selector.
  - Unified card & button anchors across all 15 tiers (`Hyper Volt Kargo (Elmas)` fixed).
  - Removed `Kapasite` and `Ömür` clutter from vehicle cards.
- **Depots (`Depolar`):** Legacy overlapping texts/city buttons hidden; added standard `Btn_UpgradeWarehouse_Modern`, `FİLO YÜKSELT`, capacity bars, loading speed card, and installed company rows.
- **Quests (`Görev Merkezi`):** Added bulk `TÜMÜNÜ AL (X)` button when ≥2 ready goals exist.
- **Visual System:** Switched to warm **Pampas `#F4F2EE`** main background with `#FFFFFF` cards, `#3282F6` primary blue, `#1F2937` primary text, `#64748B` secondary text.
