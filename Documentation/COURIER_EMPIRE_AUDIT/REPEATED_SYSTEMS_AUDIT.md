# Courier Empire — Repeated Systems Audit

## Centralized in This Audit
- **Colors:** `Assets/Scripts/UI/DesignSystem/ColorTokens.cs` + `Assets/UI/CourierEmpire/DesignTokens.uss` now act as the single source of truth; `ModernPalette`, `UIPalette`, and `ModernModalTheme` bridge directly to `ColorTokens`.
- **Modal Chrome:** `ModernModalTheme.ApplyUniformShell(...)` handles header layout & close button placement across sub-menus.
- **Notification Dots:** `ProfileShortcutsUI.SetMiniRedDot(...)` reused for `Profil`, `SERİ`, and `Haritalar`.
- **Building Focus:** `MapManager.FocusAndAnimateBusinessInWorld(...)` centralized via `BuildingVisualStageController`.

## Remaining Duplication (Low-Risk Future Cleanup)
- `FinancePanelUI`, `ClanModalUI`, `LeaderboardUI`, and `UsedVehicleTradeUI` still hold some local `new Color(...)` calls that can be migrated incrementally to `ColorTokens`.
