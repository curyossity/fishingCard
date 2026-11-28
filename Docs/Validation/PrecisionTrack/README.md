# Precision track validation

28 November 2026. The Landing track has no Good/Perfect regions anymore:
- A narrow needle replaces the fish marker.
- The zone is one gradient: the accuracy base runs from 1 at its edge to 20 at its center.
- A hidden critical core (the centered 10% of the zone) scores a critical hit, which multiplies the whole strike by ×1.5 as its final step.

See the [Landing specification](../../Landing%20Challenge%20Mechanic.md#track-and-strikes) for the rules.

## `LandingTrackChecks`

- **Rules (9 assertions):**
  - A critical's ×1.5 is the last step and its value is the strike's points.
  - Hits and Misses get no critical step.
  - The step floats "×1.5" in its own colour.
  - The Strike card does not turn between its own base and critical rams.
  - With contributors, the panel turns into the rig, between contributors and back for the critical, never after it.
  - The marker pops and settles (not under reduced motion), then fades.
- **Assets (10):**
  - The zone is a `LandingZoneGraphic` on the track whose bands brighten toward the center.
  - The needle is the point-filtered `strike-needle.png`, at most 16 px wide, drawn above the zone.
  - The critical marker is bound, sits outside the track's mask, and is hidden at rest.
  - The retired fish and Good/Perfect layers are gone.
- **[Live](LiveVerification.json) (12):** run in a fresh comparison Play session with persistence disabled, using a Sardine + Cuttlefish rig against Cod.
  - The zone's drawn width equals its scoring width, and the needle sits on its scoring line.
  - A real strike in the core resolves as critical, with a final ×1.5 step.
  - The marker shows exactly where the needle struck, fades, and is gone after a skip.
  - A real off-center hit scores 1–19 with no marker and no ×1.5.

**Captures:**
- [Track](Track.png): idle, with the stepped zone and the needle.
- [Critical-Marker](Critical-Marker.png): the burst and CRITICAL label at the struck point.
- [Critical-Step](Critical-Step.png): the Strike card's ×1.5 ram.
- [Critical-Slam](Critical-Slam.png).
- [Hit](Hit.png).

## Other suites run after the change

Rules and timing:

| Suite | Result |
| --- | --- |
| `LandingChallengeChecks.ValidateRules` | 73: grading, precision, the 1–20 base, ×1.5, and real hit/critical strikes |
| `FiveTagAbilityChecks.Validate` | 374 |
| `RigBuildingChecks.ValidateRules` | 76 |
| `RigBuildingChecks.ValidateAssets` | 33 |
| `LandingScoreRushChecks.ValidateRules` | 232 |
| `LandingScoreRushChecks.ValidateAssets` | 83 |
| `LandingDamageNumbersChecks.ValidateTiming` | 11 |
| `LandingDamageFeedbackChecks.ValidateTiming` | 12 |
| `LandingOutcomeChecks.ValidateTiming` | 14 |
| `LandingStrikeFeedbackChecks.ValidateAssets` | 27 |
| `DeepwaterAudioChecks.ValidateAssets` | 409 |

Live:

| Suite | Result |
| --- | --- |
| `DeepwaterAudioChecks` | 183, including the critical step's accented ram |
| `LandingDamageNumbersChecks` | 26 |
| `LandingDamageFeedbackChecks` | 16 |
| `LandingOutcomeChecks` | 34 |
| `LandingScoreRushChecks` | 143 |
| `TackleLandingArtChecks.ValidateLiveArtwork` | 64 |

Those suites' own evidence folders were restored to their committed captures afterwards.

**Not passing, unrelated to this change:**
- `TackleLandingArtChecks.ValidateAssets` still expects the original machine art; the empty-machine art replaced it in an earlier commit.
- `LandingCreatureRevealChecks.ValidateRules` and `ValidateAssets`: banner window and creature-card binding.
- `LandingStrikeFeedbackChecks` live: the ongoing-assistance readout is hidden behind the creature card, a known deferred issue.

**Not yet verified:** human play feel; whether ten percent is the right critical share; retuning of abilities that now trigger only on critical hits.
