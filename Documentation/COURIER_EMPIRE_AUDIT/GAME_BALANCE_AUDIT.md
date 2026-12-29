# Courier Empire — Game Balance Audit

## Recent Balance Changes
- **Regions (Logistics Companies):** Raised from trivial costs to meaningful milestones (`₺75.000`, `₺220.000`, `₺550.000`, and `₺45.000 + Sv² × ₺2.200` scaling for Map regions). Auto-unlock removed.
- **Cargo Matching Multipliers:** `Express` (`1.35x` / `0.85x`), `Fragile` (`1.30x` / `0.82x`), `ColdChain` (`1.45x` / `0.78x`), `Heavy` (`1.50x` / `0.75x`).
- **Premium Gem Content:**
  - `Hyper Volt Kargo (Elmas)`: `180 Elmas`, `2.05x` speed, `4.95x` reward, electric.
  - VIP Elmaslı Şoför: `45 Elmas`, `+18%` speed, `+22%` reward (note: stats still apply under the hood even though driver card UI is simplified to name-only).
- **Driver Pool Refresh:** Reduced from `5` → `4 Elmas`, capped at `10` gem refreshes (`PlayerPrefs`), plus free Rewarded Ad refresh.

## Balance Recommendation
- Monitor gem income vs. `45 Elmas` VIP driver / `180 Elmas` vehicle pricing after 1 week of real playtesting.
