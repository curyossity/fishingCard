# Black Market validation

28 November 2026. Covers the [Black Market](../../Black%20Market%20Mechanic.md):
- three achievable contract offers after Prepare the Reels, one signed;
- unique-species counting and non-cumulative tiers;
- the rounded-up bonus, settled on the rig at expedition end and paid with the haul;
- the contract drawer on the right edge (the bookmark ear slides in with the whole contract), and the Black Market step under HAUL PAID.

## Painted title and buyer footer (20 December 2026)

The screen follows the buyer preview ([source](../../UIThemes/BlackMarketConcept/BuyerFooter/README.md)): the painted title with its hook flourishes and rope-knot rule replaces the title plate; Back is painted lettering (gold under the pointer or keyboard focus) over its hidden plate, at (205, 942); the footer is empty until a buyer is chosen, then names it over "+N% TOTAL HAUL"; Set Sail takes its lit face and a brighter caption once a buyer is chosen.
- **`ValidateAssets`:** passed 85 assertions, adding the title placement (no plate), Back's arrow and lettering over the disabled plate, Set Sail's resting and lit faces, and the empty footer.
- **`ValidateRules`:** passed 27.
- **`Begin` (live):** passed 45 assertions, adding: an empty footer and resting Set Sail before a choice; Back's lettering gold under the pointer and under keyboard focus, white again after; choosing one buyer, then another, updates the footer (name, "+N% TOTAL HAUL") and lights Set Sail; Back and reopening clears the footer and rests Set Sail.
- **`TackleTopBarChecks.Validate`:** passed 33; it now requires that the Black Market shows no title plate.

This run's captures were not kept. Unchosen offers stay dimmed (decided earlier), unlike the preview.

Later the same day the painted wordmark gave way to live text in Alfa Slab One. `ValidateAssets` (85) now requires the live title in the bundled static font asset at the wordmark's place, over its shadow copy, with the painted wordmark removed; `TackleTopBarChecks` passed 33; `Begin` passed 44 (both runs after the font change).

## Stamp on Set Sail (4 December 2026)

Choosing a contract no longer stamps it. The chosen contract lifts and is outlined in yellow, the others dim, and the status reads CONTRACT CHOSEN.

**What Set Sail does now:**
1. **Stamp:** the SIGNED stamp falls onto the contract over 0.18 s, from 2.4× size with a −16° twist, fading in. It lands with the stamp sound and a 6 px jolt of the card that dies away over 0.2 s.
2. **Hold:** the result holds for 0.75 s.
3. **Expedition:** only then does the expedition start.

**During the stamp:** the contracts and Back are locked, and pressing Set Sail again skips the wait (`CompleteSigning`). Under reduced motion the stamp appears at once and holds for 0.45 s. `BlackMarketChecks.SetSailThroughMarket`, which the other live checks use, skips the wait the same way.

**Checks:**
- **`ValidateAssets`:** passed 43 assertions.
- **`ValidateRules`:** passed 16 assertions.
- **`Begin` (live):** passed 30 assertions. It now checks four things:
  - Choosing shows no stamp.
  - Set Sail starts the stamp before the expedition.
  - The choice cannot change while stamping.
  - The expedition starts only after the fall and the hold.
- **`TackleShopScreenChecks.Begin`:** passed 65 assertions. It sets sail through the market helper.
- **Evidence:** the captures and `LiveVerification.json` were restored after the runs.

## Signed contract outline (4 December 2026)

The signed contract's warm glow was replaced by the tackle shop's selection outline: a thin yellow ring (244, 198, 90), 1.5 px wide, traced around the bill's deckled edge (`contract-outline` from `make_black_market_art.py`). It rides on the bill.

**`ValidateAssets`:** passed 43 assertions. It gained a check that each contract's signed outline uses the shop's selection yellow and the outline sprite, sits just above the bill and starts hidden.

**Other runs:**
- **`ValidateRules`:** passed 16 assertions.
- **`Begin` (live):** passed 28 assertions. The count follows the species that the drawn contract needs.

The captures and `LiveVerification.json` below were restored after the run, so they still show the earlier glow, and a contract stamped on choosing.

## `BlackMarketChecks`

- **Rules (16):**
  - Counting: duplicates of a species count once; distinct tags and tag combinations count correctly.
  - Tiers: none, partial, full, not cumulative; a contract without a partial threshold never pays one.
  - Rounding: 30% of 101 pays 31; zero haul or zero percent pays nothing; the bonus saturates instead of overflowing.
  - Settlement on a haul; eligibility against the available species; authoring validation (equal thresholds, a retired tag, an incomplete combination).
  - Offers: three distinct eligible contracts, reproducible for a seed.
  - Payout: the run result keeps the normal haul and pays haul + bonus as Gold.
  - The Escaped schedule's contract step (only Escaped, after the haul punch, ends on haul + bonus).
  - The ear's count and the contract's progress line; the drawer's easing; requirement wording in unique species.
- **Assets (28):**
  - The pool offers three; all five contracts are valid, have an emblem, and can be completed with the creatures available in Shallows.
  - Every card and control on the screen is bound.
  - The art is point-filtered and uncompressed; the glow and the vignette are smooth.
  - Discover, Landing and Build each have the drawer as the stage's top layer, clipped to the stage, bound to the phase view and hidden at rest. The ear and the contract share the drawer, with the contract drawn over the ear's fold. Closed, the ear reaches the right edge with its seal showing and the contract is entirely off-screen. Slid in, the contract sits against the right edge with its border just past it. The old rig tab is gone.
  - The HAUL PAID readout has a hidden Black Market line.
  - The comparison scene binds the screen (blocking the Harbor) and the controller's pool.
- **[Live](LiveVerification.json) (28–30, depending on which contract is signed; the latest run passed 29):** a fresh comparison Play session with persistence disabled.
  1. Set Sail opens Prepare the Reels; confirming opens the Black Market with three distinct achievable offers, and Set Sail stays disabled until a contract is signed.
  2. Back returns to the reels; confirming again draws fresh offers, and a stale offer cannot be signed.
  3. Signing stamps the chosen contract and dims the others; Set Sail starts the expedition with it.
  4. Seeding the rig with qualifying species (plus a duplicate, which upgrades in place without counting again) reaches the full tier. The ear shows the secured share.
  5. Pressing the ear starts the slide. Held mid-slide, the ear and the contract have moved by exactly the same amount, straight in from the edge (no scale or tilt). The drawer then rests slid in by exactly its travel, and the contract shows its progress. Pressing the contract slides the drawer back to its closed pose.
  6. On the Landing screen, its own drawer slides in and back out during the challenge.
  7. A real failed Landing ends the expedition. The settlement pays the rounded-up bonus; Gold rises by haul + bonus; the bookmark disappears.
  8. The Escaped beat includes the Black Market step, and HAUL PAID ends on haul + bonus under the visible "BLACK MARKET +N%" line.

**Captures:**
- [Offers](Offers.png): three offers, none signed.
- [Signed](Signed.png): one signed, the others passed over.
- [Bookmark](Bookmark.png): the closed drawer, the ear on the right edge at full progress.
- [Bookmark-Sliding](Bookmark-Sliding.png): the ear and contract halfway in.
- [Bookmark-Open](Bookmark-Open.png): slid in on Discover.
- [Bookmark-Landing](Bookmark-Landing.png): slid in during the Landing challenge.
- [Payout](Payout.png): HAUL PAID with the Black Market line.

## Other suites after the change

Every live check that starts an expedition by confirming Prepare the Reels now signs the first offer and sets sail through `BlackMarketChecks.SetSailThroughMarket`.

| Suite | Result |
| --- | --- |
| `TackleTagPreparationChecks` | assets 116, live 71 |
| `TackleDiscoverArtChecks.ValidateAssets` | 164; its art count now excludes `Art/BlackMarket/`, like the other feature folders |
| `RigBuildingArtChecks.ValidateAssets` | 107 |
| `RigBuildPolishChecks.Validate` | 21 |
| `TackleCardTooltipChecks.ValidateAssets` | 45 |
| `RigCombinationPreviewChecks.Validate` | 23 |
| `TackleSlotAudioChecks.ValidateAssets` | 38 |
| `TacklePhaseTransitionChecks.ValidateAssets` | 18 |
| `LandingTrackChecks` | rules 18, assets 14 |
| `LandingScoreRushChecks` | rules 233, assets 84 |
| `LandingOutcomeChecks.ValidateTiming` | 14 |
| `LandingDamageNumbersChecks.ValidateTiming` | 11 |
| `LandingDamageFeedbackChecks.ValidateTiming` | 12 |
| `LandingStrikeFeedbackChecks.ValidateAssets` | 27 |
| `RigBuildingChecks` | rules 76, assets 33 |
| `DeepwaterAudioChecks.ValidateAssets` | 409 |
| `LandingChallengeChecks.ValidateRules` | 73 |
| `FiveTagAbilityChecks.Validate` | 374 |

## One requirement, twelve contracts (18 December 2026)

Each contract now has one requirement and one bonus; the partial tier is gone. The pool grew to twelve, adding Reef Cuttings, Ghost Catch, Hunter and Prey, Full Ledger, Prize Specimen, Rare Haul and Tight School. Each bill now shows a NEED row and a BONUS row, and the drawer marks the NEED box once the requirement is met.

- **`ValidateRules`**, 27 assertions passed. Each requirement kind is counted from real data:
  - A combination counts each tag up to its threshold.
  - Different species and rare-or-rarer species are counted.
  - The level is read from a real `RigRuntime` after duplicate captures.
  - Side by side follows rig order.
  - Meeting the requirement pays its bonus alone, and an unmet contract pays nothing.
  - Eligibility and validation are checked for every kind, along with the ear, progress, need and counting texts.
- **`ValidateAssets`**, 49 assertions passed. It checks the twelve contracts, each with its own id and emblem and each reachable with Coastal Waters' creatures, and the new card and drawer bindings.
- **Live check**, 32 assertions passed. The signed offer was Reef Cuttings. Prize Specimen was among the drawn offers, and its bill rendered with COUNTS UPGRADE LEVELS and "1 species at Lv 3". The level and side-by-side kinds are covered against a real rig by the rules check, not yet by a live signing.

The captures in this folder are from before this change and were not replaced.


## Painted bills (18 December 2026)

Ten contracts now show the owner's painted bills (see the [concept README](../../UIThemes/BlackMarketConcept/README.md#painted-bills-18-december-2026)). Rare Haul and Tight School keep the native bill until their art arrives. The drawer writes the live progress and a met box in the bill's empty strip below the bonus ribbon. The SIGNED stamp lands in the same strip.

- **`ValidateRules`**, 27 assertions passed (unchanged).
- **`ValidateAssets`**, 72 assertions passed. New checks:
  - Each listed contract shows its own bill.
  - Every contract's threshold and bonus match the numbers lettered on its bill (`BillMismatch`).
  - The bills are imported filtered smoothly and compressed at high quality.
  - The cards and drawers bind the painted bill and native face layers.
- **Live check**, 35 assertions passed. New checks:
  - Each offer shows its painted bill, or the native bill when it has none.
  - The open drawer shows the signed contract's bill with the met mark.

  In this run the offers were Prize Specimen, Reef Cuttings and Ghost Catch, all painted. After Back, the redrawn offers were Ocean's Extremes, Ghost Catch and Full Ledger. Ghost Catch was signed, and the drawer showed "4 / 4 · MET +55%" in the strip.
- **`DescentMapChecks.ValidateAssets`**, 45 assertions passed. The Navigate prefab's drawer was rebuilt.

The captures in this folder were not replaced. The native bill was not shown in this run, because no offer lacked a painted bill.

### Supplied wax seal

The game's wax seal is now the owner's supplied seal: it appears on Set Sail, the drawer's ear, the native bill and the HAUL PAID line. After the swap:
- **`ValidateAssets`**, 72 assertions passed. The seal is now in the smoothly filtered set.
- **Live check**, 36 assertions passed. The captures showed the new seal in all three screens. The captures were not replaced.

### Rare Haul and Tight School bills

The last two painted bills were added, so all twelve contracts now show painted bills.
- **`ValidateRules`**, 27 assertions passed.
- **`ValidateAssets`**, 74 assertions passed.
- **Live check**, 34 assertions passed. Rare Haul was among the first offers and rendered its bill. Prize Specimen was signed. The captures were not replaced.

### Bill edges and hover shadow

Two fixes for a dark band under the contracts:
- **Bill edges:** the bills are re-cut so the generator's black backdrop between the torn edge's teeth is gone.
- **Hover shadow:** it is smaller and lighter, so its flat dark core stays under the lifted bill.

Results after both fixes:
- **`ValidateRules`**, 27 assertions passed.
- **`ValidateAssets`**, 74 assertions passed.
- **Live check**, 33 assertions passed.
- **Hover capture:** a hovered offer, taken in a separate Play session, showed only a soft shadow past the torn edge.

The captures were not replaced.

### Selection ring on the painted bills

The signed contract's yellow ring was the native bill's and did not follow the painted bills' torn edge. The bills now have their own ring, traced on their shared edge, and the screen picks the ring that matches the signed bill.
- **`ValidateRules`**, 27 assertions passed.
- **`ValidateAssets`**, 76 assertions passed. New check: both rings are bound.
- **Live check**, 34 assertions passed. New check: the signed contract's ring matches its bill. The signed contract was Rare Haul, and its ring followed the torn edge in the capture.

The captures were not replaced.

### Offers start dimmed

All three offers now start dimmed. Choosing one brightens it (with its lift and yellow ring), and the others stay dimmed.
- **`ValidateAssets`**, 76 assertions passed.
- **Live check**, 35 assertions passed. New check: every offer is dimmed before one is chosen.

The captures were not replaced.
