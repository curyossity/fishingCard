# Precision track validation

28 November 2026. The Landing track has no Good/Perfect regions anymore:
- The moving indicator is the original pixel fish, drawn at exactly its scoring width. A strike counts the fish's **best point**: the part of it closest to the zone's center.
- The zone is one gradient: the accuracy base runs from 1 at its edge to 20 at its center.
- A hidden critical core (the centered 10% of the zone) scores a critical hit when any part of the fish reaches it. A critical hit multiplies the whole strike by ×1.5 as its final step.
- The timing bar is an underwater window set into the machine. The zone is a smooth shaft of light, brightest at its center, with no visible bands.

The same day, a narrow needle with center-line grading was tried and replaced. Earlier captures in this folder's history show it.

See the [Landing specification](../../Landing%20Challenge%20Mechanic.md#track-and-strikes) for the rules.

## `LandingTrackChecks`

- **Rules (12 assertions):**
  - Best-point grading: a fish reaching into the core is critical, one just short of it is a Hit; a fish overlapping the zone's edge is a Hit, one clear of it is a Miss; precision follows the fish's nearest point.
  - A critical's ×1.5 is the last step and its value is the strike's points.
  - Hits and Misses get no critical step.
  - The step floats "×1.5" in its own colour.
  - The Strike card does not turn between its own base and critical rams.
  - With contributors, the panel turns into the rig, between contributors and back for the critical, never after it.
  - The marker pops and settles (not under reduced motion), then fades.
- **Assets (13):**
  - The zone is a `LandingZoneGraphic` on the track whose light rises toward the center in small continuous steps (no step over 3%).
  - The fish is `generic-fish.png`, drawn above the zone.
  - The window bar (`track-window.png`) sits directly beneath the track at its exported size, offset so its opening is the track.
  - The fish, window and burst art are point-filtered and uncompressed.
  - The critical marker is bound, sits outside the track's mask, and is hidden at rest.
  - The needle and the retired Good/Perfect layers are gone.
- **[Live](LiveVerification.json) (12):** run in a fresh comparison Play session with persistence disabled, using a Sardine + Cuttlefish rig against Cod.
  - The zone and the fish are drawn at their scoring widths, and the fish sits where it scores.
  - A real strike in the core resolves as critical, with a final ×1.5 step.
  - The marker shows where the fish struck, fades, and is gone after a skip.
  - A real hit whose nearest point is outside the core scores 1–19 with no marker and no ×1.5.

**Captures:**
- [Track](Track.png): idle, with the window, the light-shaft zone and the fish.
- [Critical-Marker](Critical-Marker.png): the burst and CRITICAL label at the struck point.
- [Critical-Step](Critical-Step.png): the Strike card's ×1.5 ram.
- [Critical-Slam](Critical-Slam.png).
- [Hit](Hit.png): the fish overlapping the zone's edge.

## Other suites run after the change

| Suite | Result |
| --- | --- |
| `LandingChallengeChecks.ValidateRules` | 73, including best-point grading |
| `FiveTagAbilityChecks.Validate` | 374 |
| `RigBuildingChecks.ValidateRules` / `ValidateAssets` | 76 / 33 |
| `LandingScoreRushChecks.ValidateRules` / `ValidateAssets` | 232 / 83 |
| `LandingStrikeFeedbackChecks.ValidateAssets` | 27 |
| `DeepwaterAudioChecks.ValidateAssets` | 409 |
| `TackleLandingArtChecks.ValidateLiveArtwork` (live) | 64 |
| `LandingScoreRushChecks` (live) | 143 |

The other live suites (audio, damage numbers, damage feedback, outcome) passed after the gradient change. They were not rerun for the fish and window change; their aiming uses margins that still hold with the fish's width. Their evidence folders were restored to their committed captures.

**Not passing, unrelated to this change:**
- `TackleLandingArtChecks.ValidateAssets` still expects the original machine art; the empty-machine art replaced it in an earlier commit.
- `LandingCreatureRevealChecks.ValidateRules` and `ValidateAssets`: banner window and creature-card binding.
- `LandingStrikeFeedbackChecks` live: the ongoing-assistance readout is hidden behind the creature card, a known deferred issue.

The SOURCES caption and its creature portraits above the track were removed from Landing (current captures): each source already shows as it rams during the score rush. Build keeps its own strip.

**Not yet reviewed:** the strike water still fills the window as a bright teal glass during scoring (see Critical-Step); it predates the window and may need restyling to suit it.

**Not yet verified:** human play feel; the critical share now that the fish's width makes critical hits easier; retuning of abilities that trigger only on critical hits.
