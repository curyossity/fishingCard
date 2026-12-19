# Precision track validation

28 November 2026. The Landing track has no Good/Perfect regions anymore:
- The moving indicator is the original pixel fish, drawn at exactly its scoring width. A strike counts the fish's **best point**: the part of it closest to the zone's center.
- The zone is one gradient: the accuracy base runs from 1 at its edge to 20 at its center.
- A hidden critical core (the centered 10% of the zone) scores a critical hit when any part of the fish reaches it. A critical hit multiplies the whole strike by ×1.5 as its final step.
- The timing bar is a glass tank set into the machine: empty at rest, filling with water as strike damage lands. The zone is a smooth shaft of light, brightest at its center, with no visible bands.

The same day, a narrow needle with center-line grading was tried and replaced. Earlier captures in this folder's history show it.

See the [Landing specification](../../Landing%20Challenge%20Mechanic.md#track-and-strikes) for the rules.

## `LandingTrackChecks`

- **Rules (18 assertions):**
  - Best-point grading: a fish reaching into the core is critical, one just short of it is a Hit; a fish overlapping the zone's edge is a Hit, one clear of it is a Miss; precision follows the fish's nearest point.
  - A critical's ×1.5 is the last step and its value is the strike's points.
  - Hits and Misses get no critical step.
  - The step floats "×1.5" in the same colour as other multipliers.
  - The Strike card does not turn between its own base and critical rams.
  - With contributors, the panel turns into the rig, between contributors and back for the critical, never after it.
  - The marker pops and settles (not under reduced motion), then fades.
  - Bubbles: none below a full tank (a third of the Resistance), a rate rising with the delivered share, more bubbles for a larger share, only between the tank filling and the slam, the same stream for the same strike, none under reduced motion, at most 160; they appear at the surface, accelerate upward and fade at the top.
- **Assets (14):**
  - The zone is a `LandingZoneGraphic` on the track whose light rises toward the center in small continuous steps (no step over 3%).
  - The fish is `generic-fish.png`, drawn above the zone.
  - The window bar (`track-window.png`) sits directly beneath the track at its exported size, offset so its opening is the track.
  - The fish, window and burst art are point-filtered and uncompressed.
  - The critical marker is bound, sits outside the track's mask, and is hidden at rest.
  - The needle and the retired Good/Perfect layers are gone.
  - The bubble layer spans the stage, uses `tank-bubbles.png`, and sits above the combat cards and below the banners and damage numbers.
- **[Live](LiveVerification.json) (15):** run in a fresh comparison Play session with persistence disabled, using a Sardine + Cuttlefish rig against Cod.
  - The zone and the fish are drawn at their scoring widths, and the fish sits where it scores.
  - A real strike in the core resolves as critical, with a final ×1.5 step.
  - The marker shows where the fish struck, fades, and is gone after a skip.
  - When the strike fills the tank, bubbles rise during the build-up, the tank is still full with bubbles rising just before the slam, and a skip clears them.
  - A real hit whose nearest point is outside the core scores 1–19 with no marker and no ×1.5.

**Captures:**
- [Track](Track.png): idle, with the empty tank, the light-shaft zone and the fish.
- [Critical-Marker](Critical-Marker.png): the burst and CRITICAL label at the struck point.
- [Critical-Step](Critical-Step.png): the Strike card's ×1.5 ram, with the tank full of water.
- [Bubbles](Bubbles.png): just before the slam, with the full tank releasing bubbles up the screen.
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

The strike water now fills the empty tank with the window's water art (see Critical-Step) instead of a flat teal fill. The tank is full at a third of the creature's Resistance and holds until the damage slam. While it is full, bubbles rise out of it to the top of the screen, more of them the larger the share of Resistance the strike takes ([Bubbles](Bubbles.png): 39 points against a 40-Resistance Cod, just before the slam). `LandingScoreRushChecks.ValidateAssets` checks that it fills the opening exactly, with no beveled corners, using `track-water.png` at the opening's size.

**Not yet verified:** human play feel; the critical share now that the fish's width makes critical hits easier; retuning of abilities that trigger only on critical hits.

## Fish faces the way it swims (18 December 2026)

The fish art faces right, so swimming left it looked like it was going backwards. `TackleLandingPresentation` now mirrors it to face its direction of travel. The facing is read from the scoring position, so the hurt thrash never turns the fish. It keeps its facing while it holds still, and it faces right again at each new encounter and whenever the screen is disabled.
- **`ValidateRules`**, 33 assertions passed. New check: `FishFacesLeft` turns with the direction of travel and holds while still.
- **`ValidateAssets`**, 17 assertions passed.
- **Live check**, 19 assertions passed. New check: the live fish was seen facing left while swimming left and right while swimming right.

The captures were not replaced.
