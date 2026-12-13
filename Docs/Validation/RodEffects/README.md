# Rod Effects Validation

`RodEffectChecks.ValidateRules()` (**Fishing Cards → Validation → Rod Effects**) is an edit-mode check. It runs against the authored shop catalog and `LandingChallenge.asset`, uses no player saves, and writes `RodEffectRules.json`.

Coverage:
- **Prices.** The Driftwood, Ironback and Stormbent Rods cost 300, 450 and 650 Gold and sit in the Rod category.
- **No Landing effect.** Wearing nothing, or an item with no Landing effect, returns the same tuning object.
- **Driftwood Rod.** Only the critical share changes, and it is 50% wider. The started landing's critical core is 50% wider and the zone is unchanged.
- **Stormbent Rod.** The critical multiplier is ×1.3 of the profile's and the core is 20% narrower. Only critical strikes score more.
- **Ironback Rod:**
  - It sets 10% slowing per strike, up to 30%, and turns on the streak chip.
  - The fish's own clock runs at 100% before any strike, then at 90%, 80%, 70% and 70% after one to four successful strikes in a row.
  - A real Miss restores full speed.
  - The next landing starts unslowed.
- **Controller.** `FishingRunController.PrepareLandingSettings` freezes the worn Stormbent Rod into the expedition's tuning and drops it once unequipped.
