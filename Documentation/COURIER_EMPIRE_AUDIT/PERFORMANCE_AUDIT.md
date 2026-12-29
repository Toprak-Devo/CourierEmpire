# Courier Empire — Performance & Technical Quality Audit

## Automated Metrics
- **Legacy `FindObjectOfType` / `FindFirstObjectByType`:** **`0`** occurrences across all `149` runtime scripts.
- **`Update()` loops:** `24` total across the codebase (lean for a 3D tycoon game).
- **Event Unsubscription:** Verified `OnDestroy`/`OnDisable` cleanup on `UIManager`, `ConstructionPopupUI`, `CarWashPanelUI`, `VehicleGalleryModal`.
- **Android Build Optimizations Applied:**
  - Removed unused `Inter-*.ttf` fonts from `Assets/Resources/Fonts/` (**~1.2 MB** direct build saving).
  - Enabled `StripUnusedMeshComponents: 1`.
  - Enabled `managedStrippingLevel.Android: 2` (Low).
  - Enabled `il2cppCodeGeneration.Android: 1` (`OptimizeSize`).
  - Estimated Android build size: **~45–65 MB APK** / **~35–50 MB AAB** (211 MB `Assets/Firebase/` is mostly Editor/macOS/Linux binaries excluded from Android).

## Compiler Warnings (Benign)
- `CS0649` unused legacy UI fields in `RepairShopPanelUI.cs` (3) and `UIManager.cs` (4) + `CS0414` `_wasDashboardOpen` (1).
