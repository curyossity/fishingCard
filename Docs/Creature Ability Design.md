# Deepwater — Creature Ability Authoring

Current baseline: Rig Building and Creature Upgrades, 15 November 2026; five-tag authoring rules updated 18 November and implemented 19 November 2026. The [GDD](Fishing_Card_Roguelike_GDD_with_image/Fishing_Card_Roguelike_GDD.md) and [Rig Building specification](Rig%20Building%20Mechanic.md) govern mechanics. This document specifies shared authoring contracts, not a species catalog. See [current validation](Validation/FiveTagAbilities/README.md).

## Content authority and tag identity

Each creature species, including Apex, has exactly one gameplay tag: Schooling, Predator, Anchored, Armored or Elusive. Its single primary ability expresses that tag's philosophy as defined in the [GDD](Fishing_Card_Roguelike_GDD_with_image/Fishing_Card_Roguelike_GDD.md#tags-and-properties). Tags identify a build role, not every biological trait; there is no separate lead-theme field or automatic tag power.

Author species identities, tag assignments, abilities, short descriptions, tuning and level progressions in editable game content definitions. Do not duplicate that roster or its per-species rules in Markdown. Documentation governs common mechanics and contracts; historical content and conversational proposals must not be treated as installed data. Tentative assignments and unresolved scaling/stacking must be resolved before the affected content is committed.

Abilities may share outcomes while using different conditions and decisions. Support same-tag relationships, cross-tag support and independently useful creatures. Schooling may support mixed groups; Armored should offer proactive dependability as well as recovery; Elusive includes timing assistance as well as precision rewards. Do not restrict any tag to only sale value, multipliers or another single output. Technique interactions still depend on their separate unresolved rules.

## One primary ability

Each species has one `CardDefinition.primaryAbility`: name, description and related data-driven components. Components specify operation, trigger, accuracy filter, positional count, tag filter, whether to count each qualifying position and value recipients. A related benefit/restriction can belong to one ability. No Catch/Bait choice or sale-value sacrifice exists.

`CreatureAbilityDefinition.Snapshot()` validates and freezes the blueprint when a species joins the rig. Its runtime level and copy count live on the member. Levels are what let a run's rig snowball, so the two scoring families share fixed level curves (`RigAbilityEffect.LevelCurve` / `MultiplierCurve`) instead of per-species increments:

- **Landing Point bonuses** scale by `(L² + 1) / 2`, rounded up to whole points: ×1, ×2.5, ×5, ×8.5, ×13, ×18.5 at Levels 1–6. Each level-up adds `base × (L − ½)`, so every level is worth more than the last (a +2 bonus grows +2, +5, +10, +17, +26).
- **Multipliers** scale their extra part by the level, to two decimals: ×1.3 becomes ×1.6, ×1.9, ×2.2. The curve is gentler because multipliers compound with each other and with the already-growing bonuses.
- An authored Line Tip amount follows the same curve as the base amount it replaces.

Scoring effects must leave the per-level increment at 0 and the interval at 1 (validation rejects anything else), so the authored base amount is the only scoring tuning. Utility effects (attempts, Miss protection, zone and critical width, slowing, sale value, level aura) keep linear growth: `initial + increment × floor((level - 1) / levelsPerIncrement)`, with an optional authored maximum amount. A missing serialized interval defaults to one for existing definitions. These parameters are editable tuning; an effect's coefficient cap is not a creature level cap. Encounter/card descriptions resolve amount, multiplier, percentage and attempt-pluralization tokens from the same current-level data as gameplay.

## Positional semantics

Index zero is nearest the Rod. Before/after are directional; adjacency has at most two positions. Contiguous-other counting excludes the source and stops at the first nonmatching position in each direction. A contiguous-tag source must itself carry that tag. A Level 5 neighbor still counts once. A condition may activate once rather than scale per qualifying position.

The Line Tip is the final occupied position. Exactly at the center means equal numbers of occupied positions before and after the source; a qualifying center ability requires at least one on each side, so a creature alone does not qualify. Distinct-tag counts count each qualifying tag once, not once per creature. Bounded directional effects must name their stopping condition and whether the boundary member is included. Insertion and authorized removal recalculate these relationships without rearranging existing members.

## Shared encounter and trigger contracts

- Only committed members at encounter start contribute; the encountered creature and Build previews never assist their own acquisition. Capture their current-level ability rules and positional conditions for the encounter.
- Successful means a Hit or a critical hit. A "Hit" condition means a non-critical hit; abilities written for the former Good and Perfect grades read as non-critical and critical hits. Ordinary Misses still score zero and consume an attempt unless an explicitly authored rule changes that behavior.
- Consecutive-strike conditions refer to immediately successive strikes in the same encounter. An intervening nonqualifying strike breaks the sequence. First-strike flags, sequences and once-per-encounter limits reset for each encounter.
- Substituting an accuracy base changes scoring only; it does not reclassify a non-critical hit as critical for other triggers. The substituted base is a multiple of the top (center) accuracy base. It applies at the substituting creature's place in the Line.
- A condition expressed as points already accumulated is evaluated before the current strike adds its score. A final-attempt condition uses attempts available before that strike is consumed or any resulting attempt grant occurs.
- Resolve strike-triggered attempt grants once before checking exhaustion. Reaching Resistance still succeeds immediately; an extra attempt cannot revive an already failed encounter or extend a successful one.
- Acquired and Upgraded are separate events. Continuous recalculation cannot repeat a grant, and expedition cleanup cannot fire gameplay removal triggers.

Every effect must specify its trigger, recipients, condition, duration, limits and level progression. Landing Point bonuses and multipliers resolve along the Line, from the Rod end to the Line Tip, each adding to or multiplying everything before it (see the Landing specification). Multiple scoring-base substitutions use the strongest replacement, without changing the actual accuracy grade. Attempt grants add across qualifying sources, with a separate per-rule encounter limit; strike attempt grants require a finite limit. Value bonuses add before value multiplier products. Continuous value derivation never compounds on its prior result.

Zone and critical-core width-growth contributions add within each family and respect the Landing profile's maximum growth. The critical core stays centered and contained within the zone, and keeps its authored size when only the zone widens. Zone assistance respects an authored maximum width without shrinking a larger authored baseline. Fish slowing uses the strongest active source, bounded by the profile's maximum slowing; movement remains positive. Conditional slowing advances on a fixed simulation grid independent of render cadence, while the zone keeps its original clock. Assistance caps and level coefficients are initial balancing values stored in game data, not finalized balance.

## Current implementation support

- Landing bonus or additive multiplier growth above ×1, conditioned on successful/Hit/Critical/explicit-Miss accuracy.
- Additional encounter attempts or a count of protected Misses.
- Whole-unit sale-value bonuses and multipliers applied to self, adjacent, before, after or all matching positions.
- Continuous before/after insertion restrictions.
- Explicit self-value grants triggered only by Acquired or only by Upgraded.
- First-success/Hit/Critical/Miss conditions, previous-strike sequences, half-Resistance and final-attempt conditions, and encountered-tag/rarity filters.
- Per-rule limited strike-triggered attempts and scoring-base substitution, with source attribution retained for feedback.
- Center, Line Tip, different-neighbor and distinct-tag conditions; bounded downstream value recipients stop before the next member sharing the source tag.
- Zone and critical-core width assistance, and fish slowing inside the zone.

All continuous flat value bonuses resolve before multiplier products. They use accumulated base value for all copies. Completed trigger grants are stored separately. Recalculation never repeats a trigger. Landing receives immutable current-level rules and source IDs from already committed members only.

Unsupported trigger operations, invalid enum values, negative/nonfinite scaling, unsupported fractional economy authoring and arithmetic overflow are rejected before mutation. Technique manipulation and removal abilities still require precise content and supported handlers before assignment; a UI description alone never implements an effect.

## Existing validation fixtures

`RigBuildingChecks` exercises level-scaled contiguous-group multipliers and sale-value bonuses using disposable definitions. Preserve the test evidence without interpreting its historical species labels or numeric fixtures as current catalog assignments. `FiveTagAbilityChecks` validates installed content, all supported condition families, encounter resets, terminal attempt grants, transactional previews and assistance bounds/determinism. [Current evidence](Validation/FiveTagAbilities/README.md) is separate from historical captures.

The content review must select each real species' primary ability, progression, restrictions, trigger scope and readable description. Existing weight, overload, role-switch and voluntary-surfacing effects do not become primary abilities automatically. Preserve old artwork/provenance records without treating their printed rules as current behavior.
