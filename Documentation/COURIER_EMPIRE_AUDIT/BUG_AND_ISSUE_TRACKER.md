# Courier Empire — Bug & Issue Tracker

| ID | Priority | Status | Issue & Fix |
|---|---|---|---|
| CE-001 | P0 | **Fixed** | `NullReferenceException` in `CourierController.CompleteCurrentOrder:936` caused by synchronous `EvaluateTripIncident → SetVehicleOutOfService` clearing `_currentOrder`. Fixed via local `order` capture. |
| CE-002 | P1 | **Fixed** | Workshop/Fuel/Depot upgrades focused wrong building. Fixed via `BuildingVisualStageController.SourceType` + `GroundCenter`. |
| CE-003 | P1 | **Fixed** | Regions auto-unlocked on level up. Fixed by enforcing `RegionManager.EnsureRegionEntry` purchase state. |
| CE-004 | P1 | **Fixed** | `Haritalar` tab reverted to `"Ticaret"` on refresh and lacked active highlight. Fixed in `UIManager.cs` & `UIManager.Panels.cs`. |
| CE-005 | P2 | **Fixed** | `Araçlar` cards clipped to ~65px due to `childControlHeight = false`. Fixed with `childControlHeight = true` and `220f` height. |
| CE-006 | P2 | **Fixed** | Cloned `Araç Satın Al` cards (`Hyper Volt Kargo`) had misaligned buttons & photo frames. Fixed via explicit unified anchors. |
| CE-007 | P2 | **Fixed** | Depot screen showed overlapping legacy texts and missing/misplaced upgrade button. Cleaned and rebuilt with `Btn_UpgradeWarehouse_Modern`. |
| CE-008 | P2 | **Fixed** | Low contrast `#FFFFF0` text on Pampas `#F4F2EE` / `#FFFFFF` surfaces. Fixed in 6 UI scripts via `ColorTokens`. |
| CE-009 | P3 | Open | Visual check of Edit Mode scene (`ModernUIEditModePreviewApplier`) & all modals on physical Android device. |
| CE-010 | P3 | Open | Remove 8 benign unused-field compiler warnings (`CS0649`/`CS0414`). |
