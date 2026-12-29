# Courier Empire — Unity Implementation Guide

## Architecture
- **UGUI Single Source of Truth:** `CourierEmpire.UI.DesignSystem.ColorTokens` (`Assets/Scripts/UI/DesignSystem/ColorTokens.cs`).
- **UI Toolkit Single Source of Truth:** `Assets/UI/CourierEmpire/DesignTokens.uss`, imported at the top of `HomeScreen.uss` and `ProgressionOverlay.uss`.
- **Legacy Palette Bridges (Zero Breaking Changes):**
  - `ModernPalette` (`Assets/Scripts/UI/ModernUIKit.cs`) forwards to `ColorTokens`.
  - `UIPalette` (`Assets/Scripts/UI/UIStyleHelper.cs`) forwards to `ColorTokens`.
  - `ModernModalTheme` (`Assets/Scripts/UI/ModernModalTheme.cs`) forwards to `ColorTokens`.

## Adding or Changing a Color
1. Update the HEX value in `ColorTokens.cs`.
2. Update the matching `--ce-*` variable in `DesignTokens.uss`.
3. Verify text/background contrast on all affected UGUI panels and UI Toolkit overlays.
4. Run Roslyn compile check (`verify_compile.ps1 -Editor`).
