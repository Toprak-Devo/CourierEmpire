# Courier Empire — Accessibility & Readability Audit

## Verified Improvements
- **Typography:** Soft anti-aliased `Nunito` font (`canvas.pixelPerfect = false`). Numbers rendered in `Regular` weight for clarity.
- **Contrast Fixes (Pampas `#F4F2EE` + `#FFFFFF`):** Updated unreadable `#FFFFF0` / cyan text on light backgrounds in `DriverPoolPanelUI`, `CarWashPanelUI`, `CompanyHubModalUI`, `CorporateContractUI`, `VehicleGalleryModal`, and `UIManager.Panels` to `#1F2937` / `#64748B`.
- **Card Readability:** Enlarged `Araçlar` cards (`220f`, `Title 22–30`, `Sub 16–21`, `Stats 18–24`) and `Araç Satın Al` cards (`236f`, filter chip font `17–22`).
- **Non-Color Indicators:** Locked/unlocked/status states pair colors with explicit labels (`KURULDU`, `YOLDA`, `GARAJDA`, `ARIZALI`, `TAMİRDE`, `🔒`) and icons.

## Needs Visual Device Check
- Exact font wrapping at `320×700` narrow portrait width and Android camera notch insets.
