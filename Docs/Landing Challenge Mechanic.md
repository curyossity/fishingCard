# Deepwater — Landing Challenge

Agreed direction supplied 13 November 2026; precision scoring (gradient zone, critical core) agreed 28 November 2026; the fish indicator, best-point grading and underwater window bar agreed the same day. Focus: Landing motion, strikes, attempts, scoring and terminal outcomes. Numeric defaults are prototype balancing values. Build/Upgrade is specified separately in Rig Building Mechanic.md; species assignments, Techniques and equipment tuning remain open. The approved Landing artwork was integrated on 13 November 2026.

## Encounter flow

Navigate selects and reveals an eligible creature. Land tests that creature against the **already attached rig**. The encountered creature contributes nothing toward landing itself.

Reach the creature's **Resistance** with accumulated **Landing Points** within limited attempts. Success immediately completes Land and supplies a creature/occurrence-bound handoff to Build. Success does not grant the encountered creature power toward its own Landing. Build then previews/commits a new species at Level 1 or automatically upgrades an existing species in place, preserving relative order. The updated rig affects later encounters.

Failure immediately ends the expedition. The failed creature is not acquired. Award the full accumulated sale value of all previously landed creatures, including duplicates and applicable value bonuses. Snapshot that value before removing every attachment. Permanent progression is preserved; the next expedition starts with an empty rig. There is no voluntary Surface, capacity check, overload or line-break penalty.

## Track and strikes

- A horizontal track contains a moving **fish** and an independently moving **zone**.
- There are no separate Good and Perfect regions. The zone is one gradient: a strike scores less near its edges and more toward its center.
- A hidden **critical core**, the centered 10% of the zone's width, scores a **critical hit**. It is not drawn; a critical hit shows a marker where the fish struck.
- The player controls neither moving element. Press **Space** or **STRIKE** to act.
- Evaluate the fish's covered interval against the zone at the exact strike timestamp, by its **best point**: the part of the fish closest to the zone's center decides the score.
- Grades: **Critical** when any part of the fish reaches the core, **Hit** when it overlaps the zone anywhere else, **Miss** when it does not overlap the zone. Touching the zone's or the core's edge counts as inside. Widths and motion are configured in normalized track units, independent of screen resolution.

Every accepted strike consumes one attempt, including Miss. Initially use **four attempts**, subject to balancing. Show attempts remaining at all times. Reaching Resistance succeeds immediately, including on the final attempt; otherwise exhausting attempts fails immediately. No challenge timer, automatic strike, held-key repetition or extra tactical decision is introduced.

**Streak.** The run of successful strikes in a row (any Miss, protected or not, resets it) matters only through the Stormjaw Tuna's Frenzy, whose multiplier grows with each successful strike in the run; it rewards steady play and works against holding back for one huge final strike. While the encounter's rig holds a streak ability, a chip on the Strike card counts the run ("STREAK 1", "STREAK 2", …); without one the chip never appears. The Strike card's caption names what it rams with: "HIT" for the strike itself (even a critical one) and "CRITICAL" for the critical multiplier. The profile can also apply a global streak multiplier to every successful strike (`streakBonus` in `LandingChallenge.asset`, each earlier success adding that fraction after the critical ×1.3, delivered as a final "STREAK" ram); it is 0 (off) because it made every rig too strong.

## Motion

The zone follows a predictable oscillation while remaining entirely on the track. The fish also stays on the track. **The encounter creature's tag sets its pattern** (decided 9 December 2026), so a player can learn each tag's movement from the reveal. Every rarity of a tag moves the same way.

| Tag | Pattern | Behavior |
| --- | --- | --- |
| Schooling | Steady | Consistent travel reflected at track endpoints |
| Predator | Burst | Normal travel, visibly telegraphed slowdown, then a short burst |
| Elusive | Erratic | A repeatable closed sequence of direction changes and pauses |
| Anchored | Tethered | Sways around an anchor point, holds there, then glides to the next anchor of a closed loop |
| Armored | Plodding | Slow, heavy, equal steps: an eased push, then a rest, reflected at track endpoints |

Choose the fish's starting phase once, from a separate expedition stream from creature selection; the pattern itself uses no randomness. Do not reroll motion on strikes or use fresh frame-by-frame randomness. Analytical motion should give the same result at the same time across frame rates.

Prototype motion tuning is authored in `LandingChallengeProfile`: zone period, fish speed, Burst stage lengths/speed factors, an Erratic key sequence, Tethered anchors/hold/shift/sway and Plodding step length/push/rest. The pattern must remain understandable and learnable, and the five should stay close in difficulty, because choosing a tag on the descent map also chooses the landing's movement. Feints and rare-creature behavior remain possible additions. Simpler zone motion is preferable to extra complexity if the two moving elements prove frustrating.

## Landing Points and scoring

Landing Points are encounter-local. They reset for the next creature and are distinct from sale value, Gold and permanent progression.

Accuracy base (prototype tuning in `LandingChallengeProfile`):

| Result | Accuracy base |
| --- | --- |
| Miss | 0 |
| Hit or Critical | 1 at the zone's edge, rising linearly to 20 at its exact center, rounded to whole points |

Precision is 1 at the zone's center and 0 at its edge: `base = 1 + 19 × precision`. A critical hit also multiplies the whole strike by **×1.3**, applied last.

Model:

`Strike Points = Line(Accuracy Base) × Critical (1.3 on a critical hit, otherwise 1)`, where Line resolves the rig in order: starting from the Accuracy Base, each rig creature from the Rod end to the Line Tip applies its eligible contributions in turn, adding a bonus to, or multiplying, everything before it.

Position therefore matters for every scoring creature: adders are worth most toward the Rod, multipliers toward the Tip. A creature with several rules applies them in authored order. Retain fractional points rather than inventing a final integer-rounding rule. Example: a dead-center critical (base 20) with a +5 creature nearer the Rod and a ×2 creature nearer the Tip gives (20 + 5) × 2 × 1.3 = **65**; swapped, it gives (20 × 2 + 5) × 1.3 = **58.5**. The Strike card's HIT is always the first ram and the critical the last; the rig creatures ram in between in Line order. A score is computed once and added once; animation and UI refresh must not rerun effects.

A normal Miss receives no ordinary successful-strike bonuses or multipliers and scores zero. Only an explicitly authored Miss scoring rule may change that behavior. Ability conditions must be deterministic and understandable. Reject invalid/nonfinite/negative authoring before entering Land; reject arithmetic overflow without consuming an attempt or selecting an unrelated outcome.

## Equipped Rod

The Rod is the equipment category that shapes Land ([Equipment Passive Rules](Equipment%20Passive%20Rules.md)). Its effects are frozen into the expedition's Landing tuning when the expedition starts, because the loadout cannot change until it ends:

| Rod | Price | Effect |
| --- | --- | --- |
| Driftwood Rod | 300 Gold | The hidden critical core is 50% wider (10% → 15% of the zone). |
| Ironback Rod | 450 Gold | Each successful strike in a row slows the creature by 10%, up to 30% after three. Any Miss, protected or not, resets it. The slowing is on every movement pattern; it combines with a rig's in-zone slowing, never beyond the profile's fish-slow limit. While it is worn the Strike card's streak chip shows. |
| Stormbent Rod | 650 Gold | A critical hit's multiplier is 30% stronger (×1.3 → ×1.69), but the hidden critical core is 20% narrower (10% → 8% of the zone). |

Rod effects never change attempts, Resistance, the zone's width or the accuracy base. A rig's critical-width assistance still grows the Rod's core, within the same limits.

## Rig scoring boundaries

Capture committed species, stable IDs, effective tags, levels and primary abilities. Never include the encountered creature or a placement preview. Each species counts once for adjacency and contiguous groups, regardless of upgrade level or collected copies.

`RigRuntime.SnapshotForLanding` resolves current positional conditions and level amounts into immutable source-attributed flat bonuses and multipliers. Contributions keep Line order (Rod end first), the order they resolve in. Successful/Hit/Critical/explicit-Miss conditions remain distinct (Hit means a non-critical hit; abilities written for the former Good and Perfect grades now mean a non-critical hit and a critical hit). Extra attempts and protected Misses are captured as encounter-local allowances; a protected Miss does not consume an attempt. Ordinary bonuses still do not score on Miss.

The [Rig Building specification](Rig%20Building%20Mechanic.md) owns unique species, upgrades, ability authoring and sale-value derivation. Examples there are not automatically assigned to actual species. Techniques, physical accuracy assistance and other effect families need approved content/handlers.

## Resistance and difficulty

Every challenge resolves a positive Resistance target. It may use an explicitly authored creature base or a profile default. **Never derive Resistance from Weight.**

Resistance grows with the depths descended this expedition and compounds, so the gap between one depth and the next keeps widening while the rig's score multiplies: `Resistance = (base + step × depth) × growth^depth`, rounded up. Prototype tuning (`LandingChallenge.asset`): base 35, step 8, growth ×1.09, giving 35 at the first depth, 116 by depth 5 and 273 by depth 10. (It was base 40, step 10, ×1.12 — 159 by depth 5, 435 by depth 10 — which in play needed an almost unbroken run of critical hits; the gentler curve lets a good rig win with mostly ordinary hits.) The Apex multiplies its depth's Resistance (×1.5); a Trophy keeps its depth's ordinary Resistance.

Difficulty should grow primarily through Resistance and player power primarily through scoring growth, combinations and multipliers. Do not mainly increase fish speed/shrink zones and then make upgrades reverse those same changes. Creature motion complexity can vary without becoming the sole progression axis.

The 40 / 150 / 600 early/middle/late targets and the Lionfish 120 / 125-point example are illustrative. They are not final creature data or a progression curve. For a runnable prototype, the editable default is **base 40 + 10 per progressed depth**; an authored positive creature base replaces the default base. This is explicitly provisional and must be playtested/replaced as encounter pacing is designed. It grants no biome completion rule or expedition endpoint.

## Feedback and presentation

Show the current creature, Resistance/progress, attempts, moving track and committed rig order. Keep the rig immutable during Land. Every strike immediately shows its grade in words only (HIT, CRITICAL or MISS); the points are revealed by the rams and the final slam, and the attribution display keeps the base, bonuses, multipliers, critical multiplier and total. A critical hit drops a fishing float onto the water where the fish struck, which is pulled under and bobs back up in spreading ripples under a CRITICAL label, and the Strike card delivers the critical multiplier (×1.3) as the last ram before the slam. Briefly freeze the two indicators and highlight contributing sources, then resume if the challenge remains active.

Authoritative scoring and terminal decisions happen immediately. The approved score-rush presentation builds the actual accuracy base through each addition and then each multiplier, synchronizing source-card kicks, outlines, light trails and rising musical cues. A named portrait represents an offscreen contributor without moving the cabinet. The final value transfers into accumulated Landing Points and progress, with stronger impact for larger amplification. Ordinary hits and zero-point Misses receive shorter, quieter feedback; ordinary Misses never receive a positive-score celebration. Exact fractional operations remain in the persistent attribution display.

`LandingFeedbackPending` holds motion and blocks a second strike or Build command during the count-up. It lasts less than 3.1 seconds even for a long rig, and the player cannot skip it, nor the creature's entrance or the Landed/Escaped beat (decided 9 December 2026; nothing in the game can be skipped): Space and the Strike button do nothing until the attack sequence has played out, and input during it does not queue the next strike. New-species Build and automatic duplicate acquisition follow the score presentation. Failure still ends, pays the full haul and clears the live rig immediately; frozen source cards remain visible until feedback completes. Without an enabled score presentation the controller does not wait. The configurable 0.22-second freeze remains the fallback. Sound and reduced-motion preferences are independently available; reduced motion removes card movement, machine shake, trails and bursts while retaining the numerical sequence.

This phase uses the approved independent Tackle Apparatus Penpot exports: shared desk/cabinet/machine, creature panel, scoreboard, timing track, attempt lamps and controls. Runtime labels remain native text. Long rig and contribution lists scroll without a rig cap. Navigate and Land remain separate screens. The plain colored rectangles and their generation path have been removed.

The moving indicator is the original generic pixel fish (`generic-fish.png`, 24 x 16 native), drawn at exactly its scoring width (48 px on the 965 px track at 1080p). The timing bar is a glass tank (`track-window.png`) set into teal-painted iron with brass trim, worn chips and rivets, covering the machine art's painted trough. At rest the tank is empty: dark glass and a sandy floor. As strike damage lands it fills with water (`track-water.png`: deep water with a rippled surface, weeds and bubbles); a strike that delivers a third of the creature's Resistance fills it. A full tank holds until the damage slam and then drains. While it is full, bubbles escape and rise to the top of the screen as the cue that a big hit is coming: the larger the share of the creature's Resistance the strike has delivered, the denser the stream (none under reduced motion). The zone is drawn by `LandingZoneGraphic` as a shaft of light falling into the tank at exactly its scoring width: cool and faint at its edges, warming and brightening continuously toward its center, fading with depth, with thin light edges where a strike would miss. It has no visible bands, and the critical core is not drawn. The critical marker (`critical-float.png`, a red and cream float at 24 x 37 native pixels drawn at two reference pixels each, reduced from the supplied illustration by `Tools/Art/make_critical_float.py`, with a brass CRITICAL plate, `critical-caption.png` prepared by `Tools/Art/make_critical_caption.py`, carrying the word in native dark lettering and hinged on the window's top edge, centred on the strike zone, where it flips up, holds and folds down) sits above the track's mask; its plunk, sink, damped bob and pixel ripples are animated in code, and under reduced motion it rests still in one ring. Track art is generated by `Tools/Art/make_landing_track_art.py` and authored by `LandingTrackSetup`. All 22 selected creature sprites supply species portraits through the creature definitions; the moving fish stays separate. Shared rig cards display level and resolved accumulated species value.

## Current implementation boundary

`LandingChallengeRuntime` owns motion/time/attempts/grade/precision/outcome. `LandingScoring` produces immutable attributed score results, including the precision-based accuracy base and the critical multiplier. `LandingChallengeProfile` supplies frozen expedition tuning. `FishingRunController` owns the Navigate handoff, strike legality, success handoff and full-value failure settlement. `LandingChallengeView` owns visibility and forwards input; `TackleLandingPresentation` renders state; `TackleLandingArtSetup` imports the original sprites and authors the reusable skinned prefab. `LandingChallengeSetup` retains profile and scene/Harbor wiring.

The success handoff opens the independent Build screen for a new species or automatically upgrades a duplicate. Legal placement and ordinary automatic continuation are implemented by the rig/controller owners. No manual rearrangement, legacy Descend or challenge bypass is granted. Failure has a skinned result/Harbor return and preserves permanent state; the existing wallet adapter remains in use without finalizing Gold as the redesigned economy.

See [original gameplay validation and historical plain UI captures](Validation/LandingChallenge/README.md) for rule and live outcome coverage.

See [current artwork validation and captures](Validation/TackleLandingArt/README.md) for the installed presentation and removal checks, and [precision track validation](Validation/PrecisionTrack/README.md) for the gradient zone, needle and critical hit.

## Open balancing and design decisions

- Playtest the gradient range (1-20), the critical core's share (10%) and multiplier (×1.3), zone width and fish speed. Best-point grading makes critical hits easier than center-line grading (the core is effectively widened by the fish's width).
- Abilities written for Perfect now trigger only on critical hits, which are much rarer than the old Perfect region (10% of the zone instead of about a third); retune them.
- Final attempts, accuracy bases, Resistance data/curve, motion tuning and encounter pacing.
- Final numeric precision/rounding and exceptional scoring interactions.
- Redesigned species abilities, effects that change attempts or physical accuracy, Techniques, and Reel and Hook effects.
- Final restriction combinations/no-legal-position handling, biome completion and permanent reward grants.
- Final economy/currency conversion and additional success rewards; full accumulated creature value on both outcomes is already decided.
