# Landing tension and trophy size validation

5 December 2026. Validates trophy size from overkill (`CatchSize`) and the Landing tension layers (`LandingTension`, `LandingTensionSetup`). See the [GDD scoring section](../../Fishing_Card_Roguelike_GDD_with_image/Fishing_Card_Roguelike_GDD.md#5-landing-points-and-scoring) and [Architecture](../../Architecture.md).

## Checks

**`LandingTensionChecks.ValidateRules`** (Fishing Cards → Validation → Landing Tension (Rules)) passed 13 assertions:
- **Size curve:** no overkill gives ×1; +50% of Resistance gives ×1.25; +100% gives ×1.5; the size is capped at ×3.
- **Quick catch:** attempts left unused add to the size. With four attempts, three left adds +0.375 and none adds nothing; extra attempts granted during the fight count as at most all of them. The same total landed earlier always comes out bigger.
- **Copy value:** a copy is worth base × size, rounded half away from zero, and shown as ×N.NN.
- **Lamp schedule:** the lamps fly in one after another after the LANDED slam, one arriving at a time. They lengthen only a landing with lamps left, and never an escape.
- **Catch depth:** the depth factor is ×1.08 at depth 1, ×1.96 at depth 12, ×1.62 at the next biome's first depth, and never below ×1. A copy's value multiplies its base by its size and its depth factor. Each copy keeps its own depth, and the preview matches the commit.
- **Lengths:** every creature and Apex has a typical length, and the length scales with size.
- **Rig:** the placement preview and the commit value an oversized copy the same. A normal duplicate adds its own base value and keeps the best size. Normal-size copies are still worth base × copies.

**`LandingTensionChecks.ValidateAssets`** passed 14 assertions:
- The Landing presentation is bound to its tension layer, and every field is bound.
- The plaque, the streak chip and the vignette start hidden and never take the pointer.
- The vignette is drawn on top and filtered smoothly.
- The pooled lamp sparks and their trails use the spark art (not the lamp's sprite) and glow additively. They start hidden and never take the pointer, and the attempt-lamp sound is bound.

**`LandingTensionChecks.Begin`** (live, fresh comparison Play session) passed 21 assertions. Result: [LiveVerification.json](LiveVerification.json).
1. **Streak:** two critical strikes against an out-of-reach Resistance show STREAK ×2. Capture: [Streak.png](Streak.png).
2. **Last cast:** with one attempt left, the edges pulse red and the message reads LAST CAST. Capture: [LastCast.png](LastCast.png).
3. **Overkill:**
   - A landing strike far past a tiny Resistance comes out at ×3. The plaque appears during the strike's feedback and the red edges clear.
   - The LANDED header ends with the catch's length.
   - The catch's depth factor matches the map depth it was caught at, and the placed copy is valued at base × 3 × that factor. Capture: [Overkill.png](Overkill.png).
4. **Quick catch:** a second creature is landed on the first strike, with three lamps left.
   - **Size:** its final size adds the attempts left.
   - **Plaque:** it starts at the overkill size alone. After the slam each of the three lamps fires a spark into it, one by one. Each lamp stays in its slot and is dark while its spark flies, and the plaque ends exactly on the final size. Capture: [LampsFlying.png](LampsFlying.png).

The live check backs up and restores the progression save.

## Regression checks run with the change

| Check | Result |
| --- | --- |
| `RigBuildingChecks.ValidateRules` / `ValidateAssets` | 76 / 33 |
| `FiveTagAbilityChecks.Validate` | 374 |
| `RigCombinationPreviewChecks.Validate` | 23 |
| `RigBuildPolishChecks.Validate` | 21 |
| `TackleCardTooltipChecks.ValidateAssets` | 45 |
| `LandingOutcomeChecks.ValidateTiming` | 18 |
| `LandingScoreRushChecks.ValidateRules` / `ValidateAssets` | 233 / 84 |
| `RigBuildingArtChecks.ValidateAssets` | 107 |

## Not covered

- **Human checks:** nobody has yet judged how the plaque, the streak and the last-cast pulse feel in play.
- **Sound:** the heartbeat and other last-cast audio are not added. New sounds go through the team-audio workflow.
- **Rising pitch:** the score tally's rising notes already existed and stay capped at an octave (an earlier audio decision).
- **Records:** catch-size records and the Bestiary belong to a later step.
