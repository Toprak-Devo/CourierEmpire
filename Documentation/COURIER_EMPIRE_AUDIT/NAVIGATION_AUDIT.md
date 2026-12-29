# Courier Empire — Navigation Audit

## Current Navigation Structure
- **Bottom Bar (5 tabs):**
  1. `Ana Sayfa` → Closes modal overlays, shows live city
  2. `Araçlar` → Owned fleet list + company filter + `ARAÇ SATIN AL`
  3. `Şoförler` → Simplified driver roster & candidate hiring (4 Elmas / Ad refresh)
  4. `Depolar` → Direct Depot upgrade, Fleet upgrade, capacity bars, company list (`GÖR >` jumps straight to filtered `Araçlar`)
  5. `Haritalar` → Paid Logistics Company regions, Businesses, Region Quests
- **Right Side Quick Buttons:** `ŞİRKET`, `GÖREVLER` (with claimable count badge / mini red dot)
- **Top HUD Profile Avatar:** Opens `Profil` (`SIRALAMA`, `SERİ`, `HESAP` shortcuts)
- **Building Direct Entry:** Tapping 3D buildings opens `Benzinlik`, `Tamir Atölyesi`, `Oto Yıkama`, `Galeri`, `Depo`.

## Fixed Navigation Issues
- Fixed `Haritalar` tab remaining inactive/unhighlighted when open.
- Fixed `UIManager.Panels.cs` overwriting tab 5 text back to `"Ticaret"` on refresh.
- Fixed Depot upgrade requiring a secondary popup before upgrading.
