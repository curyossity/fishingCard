# Deepwater — Equipment Design Direction

Design baseline: 6 November 2026; category roles and the per-expedition loadout decided 29 November 2026. Equipment effects and meta-progression require redesign against the [GDD](Fishing_Card_Roguelike_GDD_with_image/Fishing_Card_Roguelike_GDD.md). No replacement effects or prices are finalized.

## Direction

Equipment should support the challenge and rig-building systems. Rod, Reel and Hook remain the categories, and each has one role (below). Acquisition rules need reconsideration.

Review all existing equipment, including Driftwood Rod, Ironback Rod, Stormbent Rod, Tideglass Reel, Clockwork Reel, Pearlwind Reel, Barbed Hook, Living Hook and Twinfang Hook. These names identify the review inventory, not approved Deepwater effects or a fixed final roster. Capacity-, weight- and overload-related effects require redesign; value and Technique effects also need compatibility and timing review.

Gold purchases are not guaranteed to remain the primary progression system. Achievement-based unlocks are considered. Permanent equipment purchases, fixed prices, prerequisites, default ownership and save migration are not finalized by this baseline.

## Category roles

Each category owns one phase of the expedition loop, Navigate → Land → Build. A category's effects work only on its own phase. Three items therefore never stack on the same number, and a loadout reads as a playstyle: what you find, how you fight, what you keep.

| Category | Phase | Role | What its effects may touch |
| --- | --- | --- | --- |
| Reel | Navigate | What you find | The descent map: node guarantees, choices and rarity odds |
| Rod | Land | How you fight | The landing challenge: the zone and its critical core, fish movement, attempts, Misses and the critical hit |
| Hook | Build | What you keep | The rig and the haul: sale value, upgrades and placement |

**Loadout.** For an expedition the player equips at most one Rod, one Reel and one Hook. The loadout is set before setting sail and does not change during the expedition.

**Limits for every category:**
- No effect may skip or shorten the landing challenge, or grant a creature that was not landed.
- No effect may restore manual reordering, a universal Release, or capacity, weight or overload rules.
- Reel effects must not choose the creature directly or remove a node's Landing Challenge ([Branching Descent](Branching%20Descent%20Mechanic.md)).
- Rod effects support skill rather than replace it. They complement score growth and do not cancel Resistance escalation.
- Hook effects follow the rig rules: legal placement, automatic duplicate upgrades and derived sale values ([Rig Building Mechanic](Rig%20Building%20Mechanic.md)).

**Rod effects** (decided 13 December 2026; details in [Landing Challenge](Landing%20Challenge%20Mechanic.md#equipped-rod)):

| Rod | Price | Effect |
| --- | --- | --- |
| Driftwood Rod | 300 Gold | The hidden critical core is 50% wider. |
| Ironback Rod | 450 Gold | Each successful strike in a row slows the creature by 10%, up to 30%. A Miss resets it. |
| Stormbent Rod | 650 Gold | Critical hits are 30% stronger, but the hidden critical core is 20% narrower. |

**Reel effects** (decided 13 December 2026; details in [Branching Descent](Branching%20Descent%20Mechanic.md#equipped-reel)):

| Reel | Price | Effect |
| --- | --- | --- |
| Tideglass Reel | 300 Gold | No Unknown nodes appear on the descent map. |
| Clockwork Reel | 450 Gold | Upgrade nodes appear twice as often. |
| Pearlwind Reel | 650 Gold | Rarer creatures: nodes that do not promise a rarity roll Common 45%, Uncommon 35%, Rare 17%, Legendary 3% (default 60 / 28 / 10 / 2). |

Hook effects are not designed yet. The three original Hooks' effect texts use the retired weight, Bait and Technique rules and do not follow these roles; they will be replaced.

## Effect authoring requirements

For each proposed effect, define its purpose, trigger/window, target, amount, limits, stacking, source attribution and lifetime. Explain its interaction with scoring, attempts, accuracy, rig roles and positioning where applicable. Do not resolve an open scoring formula or Technique window indirectly through equipment text.

Some upgrades may widen the landing zone or slow the fish; these complement score growth rather than canceling Resistance escalation. This is a possible effect direction, not approval of particular items.

Keep authored effects reusable and runtime state separate from shared assets. Views present equipment and forward commands; runtime owners validate effects and grants. Exact ownership boundaries follow the final progression decision.

## Decisions needed

- Individual effects within each category's role, and their tuning; scoring/Technique ordering.
- Acquisition, permanent ownership and whether Gold is retained.
- Achievement objectives/rewards if adopted; do not treat examples as an unlock table.
- Persistence and migration of existing saves once the new rules are approved.

Player saves remain unchanged: item identities are stable, so a player who owns one of the redesigned Rods or Reels keeps it with its new effect. On 4 December 2026 six art-led items were added to the shop with no effects and the description "TBD", each at a placeholder 300 Gold: Bonecarve, Vermilion and Brassbound Rods, and Oakspool, Silverwake and Emberline Reels. Their effects are to be designed within these roles. Existing implementation details and verification are historical references in [Architecture Implementation Reference](Architecture%20Implementation%20Reference.md) and [equipment validation](Validation/EquipmentPassives/README.md).
