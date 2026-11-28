# Black Market validation

28 November 2026. Covers the [Black Market](../../Black%20Market%20Mechanic.md):
- three achievable contract offers after Prepare the Reels, one signed;
- unique-species counting and non-cumulative tiers;
- the rounded-up bonus, settled on the rig at expedition end and paid with the haul;
- the bookmark ear on the right edge that slides the contract out, and the Black Market step under HAUL PAID.

## `BlackMarketChecks`

- **Rules (16):**
  - Counting: duplicates of a species count once; distinct tags and tag combinations count correctly.
  - Tiers: none, partial, full, not cumulative; a contract without a partial threshold never pays one.
  - Rounding: 30% of 101 pays 31; zero haul or zero percent pays nothing; the bonus saturates instead of overflowing.
  - Settlement on a haul; eligibility against the available species; authoring validation (equal thresholds, a retired tag, an incomplete combination).
  - Offers: three distinct eligible contracts, reproducible for a seed.
  - Payout: the run result keeps the normal haul and pays haul + bonus as Gold.
  - The Escaped schedule's contract step (only Escaped, after the haul punch, ends on haul + bonus).
  - The ear's count and the contract's progress line; the slide's ease-out; requirement wording in unique species.
- **Assets (25):**
  - The pool offers three; all five contracts are valid, have an emblem, and can be completed with the creatures available in Shallows.
  - Every card and control on the screen is bound.
  - The art is point-filtered and uncompressed; the glow and the vignette are smooth.
  - Discover, Landing and Build each have the bookmark as the stage's top layer, bound to the phase view and hidden at rest. The ear sits flush with the right screen edge and shows the seal, and the open contract never covers it. The old rig tab is gone.
  - The HAUL PAID readout has a hidden Black Market line.
  - The comparison scene binds the screen (blocking the Harbor) and the controller's pool.
- **[Live](LiveVerification.json) (23–25, depending on which contract is signed; the latest run passed 25):** a fresh comparison Play session with persistence disabled.
  1. Set Sail opens Prepare the Reels; confirming opens the Black Market with three distinct achievable offers, and Set Sail stays disabled until a contract is signed.
  2. Back returns to the reels; confirming again draws fresh offers, and a stale offer cannot be signed.
  3. Signing stamps the chosen contract and dims the others; Set Sail starts the expedition with it.
  4. Seeding the rig with qualifying species (plus a duplicate, which upgrades in place without counting again) reaches the full tier. The ear shows the secured share.
  5. Pressing the ear starts the slide. Held mid-slide, the contract is smaller, tilted and nearer the ear. It then rests exactly in place, fully opaque and showing its progress. Pressing it tucks it back in and restores its pose.
  6. A real failed Landing ends the expedition. The settlement pays the rounded-up bonus; Gold rises by haul + bonus; the bookmark disappears.
  7. The Escaped beat includes the Black Market step, and HAUL PAID ends on haul + bonus under the visible "BLACK MARKET +N%" line.

**Captures:**
- [Offers](Offers.png): three offers, none signed.
- [Signed](Signed.png): one signed, the others passed over.
- [Bookmark](Bookmark.png): the ear on the right edge at full progress.
- [Bookmark-Sliding](Bookmark-Sliding.png): the contract sliding out of the ear.
- [Bookmark-Open](Bookmark-Open.png): the contract at rest.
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
