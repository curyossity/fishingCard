# Reel Effects Validation

`ReelEffectChecks.ValidateRules()` (**Fishing Cards → Validation → Reel Effects**) is an edit-mode check. It runs against the authored shop catalog, `DescentMapProfile.asset` and the Coastal Waters map templates, uses no player saves, and writes `ReelEffectRules.json`.

Coverage:
- **Prices.** The Tideglass, Clockwork and Pearlwind Reels cost 300, 450 and 650 Gold and sit in the Reel category.
- **No Navigate effect.** Wearing nothing, or items with no Navigate effect, returns the same tuning object.
- **Tideglass Reel.** Only the Unknown weight drops, to 0. Across 200 seeded maps per template, Unknown nodes appear without it and never with it.
- **Clockwork Reel.** Only the Upgrade weight doubles. Across the same maps, Upgrade nodes appear 1.5–2.2 times as often, which allows for the generator's re-rolls to avoid repeated promises at one depth.
- **Pearlwind Reel:**
  - The roll for nodes that don't fix a rarity is 45 / 35 / 17 / 3, against the default 60 / 28 / 10 / 2.
  - 20,000 rolls follow that table within 1.5 points.
  - Node kinds are unchanged.
  - Rarity nodes give the same guarantees as without the Reel for the same seed.
- **Controller.** `FishingRunController.PrepareDescentExpedition` freezes the worn Tideglass Reel into the expedition's descent tuning and drops it once unequipped.
