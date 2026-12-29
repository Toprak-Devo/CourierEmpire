# Courier Empire — Project Overview

- **Engine:** Unity 6 (`6000.7.0f1`), URP `17.7.0`, Input System (`activeInputHandler: 1`)
- **Primary Scene:** `Assets/Scenes/02_Game/02_Game.unity`
- **Codebase Scale:** **149** runtime C# scripts (`34,285` lines) + **12** Editor scripts
- **UI Stack:** Hybrid UGUI (`Canvas` + runtime panels) + UI Toolkit (`HomeScreen.uss`, `ProgressionOverlay.uss`)
- **Typography:** `Nunito` (`Regular`, `SemiBold`, `Bold` in `Assets/Resources/Fonts/`)
- **Android Build:** ARM64 (`AndroidTargetArchitectures: 2`), IL2CPP (`OptimizeSize`), ASTC, `StripUnusedMeshComponents: 1`, `managedStrippingLevel: Low (2)`
- **Working Tree Status:** `124` pending modified/new paths; Roslyn compile passes with **0 errors**.
