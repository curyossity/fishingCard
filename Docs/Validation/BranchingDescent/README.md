# Branching Descent validation

1 December 2026. Validation of the Navigate phase: the [Branching Descent](../../Branching%20Descent%20Mechanic.md) that replaces the slot machine. Code and assets:
- `DescentMapTemplate`, `DescentMapProfile`, `DescentMapRuntime` and `DescentCreatureSelector`;
- `EncounterRuntime.Descent`, `FishingRunController.Descent` and `DescentMapView`;
- `DescentMapSetup`, which authors `Assets/Descent/` and `DescentMap.prefab`.

## Completed ending on the Landing machine (5 December 2026)

Reaching the bottom of the last biome no longer opens the RUN COMPLETE page. The Landing machine stamps NEW BIOME UNLOCKED in the empty frame, then cashes the haul out into HAUL PAID with the Black Market bonus, like an escape. Return to Harbor follows.

**`DescentMapChecks.Begin` (live):** passed 34 assertions. Its end now checks five things:
- The completion starts the Completed outcome on the Landing machine, with the full paid haul to cash out.
- Return to Harbor waits for the payout.
- The NEW BIOME UNLOCKED stamp appears.
- The payout ends on the paid haul plus the Black Market bonus, and the legacy result page stays closed.
- Return to Harbor reaches the Harbor.

In that run, the Coastal Waters haul of 46 paid 69 with Ocean's Extremes (+50%). The captures and `LiveVerification.json` below were restored after the run.

**Other checks:**
- **`LandingOutcomeChecks.ValidateTiming`:** passed 18 assertions. They include the Completed schedule: an empty, still frame, a stamp held at least a second and clear of the payout, an exact payout with the bonus, and the stamp text.
- **`DescentMapChecks.ValidateRules`:** passed 74 assertions.

## Tags only at the first depth (4 December 2026)

Every biome map now begins with tag encounters only. `DescentSettings.RollKind` returns Tag for the first depth, and a tag node takes a tag its depth has not offered yet while one remains, so the first choice is between different tags.
- **`ValidateRules`:** passed 74 assertions. It checks 200 seeds per template: the first depth offers only tags, and they are all different while the biome has enough tags. This replaced the old check that only kept duplicate-species nodes off the first depth.
- **`ValidateAssets`:** passed 19 assertions.
- **`Begin` (live):** passed 30 assertions. Its map opened on Schooling, Predator and Armored.
- **Evidence:** the captures and `LiveVerification.json` below were restored after the run, so they show the earlier first depth.

## Checks

**`DescentMapChecks.ValidateRules`** (Fishing Cards → Validation → Branching Descent (Rules)) passed 74 assertions. It covers:
- **Template layouts:** every Coastal template passes the layout rules, and broken layouts are rejected:
  - fewer than 10 depths;
  - a depth with four choices;
  - an unreachable node;
  - a link that skips a depth;
  - an Apex outside the last three depths;
  - an Apex with no alternative on its depth.
- **Generation** (200 seeds per template):
  - it is reproducible from its seed;
  - the Apex stays on its authored node;
  - no upgrade (duplicate-species) node is placed on the first depth, and no treasure is placed;
  - tags and rarities are only those the biome offers.
- **Movement:**
  - the map starts on its first depth;
  - only the current node's links are reachable, and stale revisions and unreachable nodes are rejected;
  - every move goes one depth down, with no backtracking;
  - a full route takes every depth (at least 10).
- **Selection:**
  - tag and rarity nodes keep their promise;
  - an upgrade node gives a rig species, and a new-species node gives one not in the rig;
  - both fall back to an unknown creature with a notice when the rig makes them impossible;
  - high-value nodes stay within the most valuable third;
  - the Apex is resolved by the controller, not the creature selector.

**`DescentMapChecks.ValidateAssets`** (… (Assets)) passed 18 assertions:
- the profile exists, and Coastal Waters has three distinct templates;
- the map prefab is hidden by default and layered like the Discover canvas;
- every view field is bound, and the node template is complete;
- the comparison scene's controller uses the descent profile, and its run view is bound to the map instance.

**`DescentMapChecks.Begin`** (… (Live)) ran in a fresh Play session of the comparison scene and passed 26 assertions on the Trench Spiral template (10 depths). Result: [LiveVerification.json](LiveVerification.json).
- **Harbor:** setting out goes straight to the Black Market (no tag preparation), and Set Sail opens the expedition on the biome's map, with the slot machine hidden.
- **Input:** stale and unreachable choices are rejected.
- **First encounter:** a node chosen through the map's own Descend reaches Landing with a creature that keeps the node's promise. It is landed and placed, and Build returns to the map.
- **Apex:** its node reveals the biome's Apex with Resistance raised by the profile's multiplier over a normal creature at that depth. It is landed and placed.
- **Biome end:** the last depth's encounter, landed and placed, reaches the bottom of the map. Coastal Waters has no next biome, so the expedition ends successfully.

Test fixtures:
- **Map walk:** to reach the Apex and the last depth quickly, the check moves the map's own state down without playing the encounters in between.
- **Resistance:** before landing the Apex and the last creature, it lowers only that challenge's Resistance, so a deep landing is deterministic.
- **Save:** it backs up the progression save and restores it afterwards.

## Captures

| File | Shows |
| --- | --- |
| [Map.png](Map.png) | The first biome's map on setting sail |
| [Landing.png](Landing.png) | The phase transition from the map to Landing after Descend |
| [AfterFirstEncounter.png](AfterFirstEncounter.png) | The Build receipt for the first creature, just before returning to the map |
| [Apex.png](Apex.png) | The map at the Apex choice (depth 8 of 10), with the walked path |
| [BiomeEnd.png](BiomeEnd.png) | The run result after reaching the bottom of the last biome |

## The slot machine backup

The slot machine stays in the project as a disabled backup. Checks that validate it, or that reach Landing and Build through it, call the editor-only `FishingRunController.UseSlotMachineDiscoverForValidation()` at the start of their Play session.

With that switch, `RigBuildingSceneChecks.Begin` passed 121 assertions, run to a scratch folder so its recorded evidence was untouched.

`SlotMachineSceneChecks.ValidateLive` fails at its first assertion ("Run started without four player-selected tags"). The comparison scene committed before this change already stores four prepared tags, so this failure predates the Branching Descent.

## Not covered

- **Final art:** the map is a mockup until the final art is decided.
- **Contract bookmark:** the Black Market bookmark is not shown on the map screen.
- **Not run with this change:** the other slot-path live checks.
- **Human checks:** a person still needs to play a full biome, try gamepad navigation of the map, and judge the pacing of 10 or more encounters per biome.

## Chosen-node marker (14 December 2026)

The chosen node is now lit by `DescentNodeSelectionMarker`, replacing a 15% grow that was hard to see:
- A warm lamp glow lights the water behind the stone.
- The stone bobs.
- Light drifts along the link toward it.
- The other open choices dim.

Brass corner brackets were tried the same day and removed at the owner's request.

**`DescentSelectionMarkerChecks.ValidateBehaviour`** (Fishing Cards → Validation → Branching Descent (Selection Marker)) is an edit-mode check on disposable objects. It covers:
- **Glow:** it starts small, centred on the node, grows to full size and sits just behind the chosen node, also after the choice moves.
- **Stone:** the chosen stone bobs, and returns to rest when the choice moves or the marker hides.
- **Link:** the chosen link drifts toward the node on its own copy of `RouteFlow.mat`, and returns to plain when the choice moves.
- **Reduced motion:** nothing moves and the link does not drift, but the glow still shows.

**`DescentMapChecks.ValidateAssets`** also checks that the marker is authored:
- a hidden additive glow in the icon layer, and no brackets;
- the drifting-light material on its shader.

**`DescentMapChecks.Begin` (live)** checks the marker in play:
- It lights the chosen first node and the other open choices dim.
- After the first encounter the chosen link drifts.
- Choosing another node moves the marker and leaves no stone lifted or link drifting behind.

Results after the brackets were removed (14 December 2026):
- Selection marker: 11 assertions passed.
- `ValidateAssets`: 42 passed.
- `ValidateRules`: 115 passed.
- Live check: 48 passed on Kelp Fork, 12 depths.

The two live runs before that stopped at the opening "no name shows without hovering" step. That step depends on the real pointer over the Game view. The same step passed on the rerun, and the scrolls were rolled up when inspected by hand.

## Layered node stones (15 December 2026)

Each node is now one of five carved stones with its rune laid on the flat face, from the owner's Layered Reef Runes set.
- **`ValidateAssets`** checks every stone is bound in the art script's order and imported without loss. It checks each rune carries its face fit for every stone, and that the template's rune sits hidden on the stone image. 45 assertions passed.
- **The live check** checks that the stones along a depth differ and all five appear. Each node must show its reading-order stone with its rune at that rune's fit, and a dimmed choice must dim its rune too. 48 checks passed on Kelp Fork, 12 depths.
- `ValidateRules` (115) and the selection marker check (11) still pass.

## Kelp Fork at 15 depths (15 December 2026)

The owner redrew Kelp Fork's routes for 15 depths: 37 nodes, 56 links, and the Apex at B13 among three choices on the second-to-last depth. The painting is unchanged.
- **The art script** reproduced the composite exactly from the two layers. It traced all 390 dashes into the 56 link chains (most uneven step 1.14x).
- **`ValidateAssets`** now expects 37 icons, 56 links and 15 depths, with A0 at its new centre. 45 assertions passed.
- **`ValidateRules`**: 121 passed.
- **Selection marker check**: 11 passed.
- **The live check** passed 51 checks on Kelp Fork, 15 depths.
