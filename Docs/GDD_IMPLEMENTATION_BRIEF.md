# Deepwater — Implementation Brief

Working title; agreed direction dated 6 November 2026, with the five-tag design updated 18 November 2026, subject to refinement and playtesting. The [full GDD](Fishing_Card_Roguelike_GDD_with_image/Fishing_Card_Roguelike_GDD.md) is authoritative. This is design, not a claim of implementation. See [document status](README.md).

## Core loop

**Navigate → Land → Build**, in Unity 2D with illustrated cards as the world.

1. **Navigate:** each biome is a branching map read top to bottom; at each depth choose one of 1–3 connected nodes, each guaranteeing a characteristic (tag, rarity, duplicate or new species, high value, unknown, or the optional Apex near the end) while the creature stays unknown. Every route has at least 10 encounters, no backtracking; guarantees are fixed once the map is generated. The bottom leads to the next biome, or ends the expedition successfully when there is none. See [Branching Descent](Branching%20Descent%20Mechanic.md).

   *Retired backup, kept disabled:* the slot machine. Choose four of five tags in the Harbor; keep those equally likely symbols for the expedition. Three independent reels initially spin, then accept or lock exactly one and respin the other two once. Keep the fixed respin result visible until explicit Accept Tags; no further lock/respin or timed continuation is allowed. Different symbols allow any eligible biome creature; a pair guarantees its repeated tag, with no preference from the unmatched symbol; a triple guarantees its tag. Pair/triple rarity chances progressively improve. Roll rarity separately and fall back to the nearest suitable tier, breaking ties toward the lower tier without abandoning the guaranteed tag. Normal creatures are biome-wide, not depth-limited; preserve unlocks and exclude separately gated Apex. Rarity probabilities remain tunable. See [slot specification](Slot%20Machine%20Mechanic.md).
2. **Land:** generate Landing Points to reach the creature's Resistance within limited attempts. Skill determines action quality; the existing rig, creature abilities, Techniques and equipment may enhance it. Every creature encounter can be won or lost.
3. **Build / Upgrade:** a new species is previewed and inserted into a permitted gap at Level 1; a duplicate automatically upgrades the existing position. Every landed copy adds full base sale value. Recalculate primary abilities and continue automatically. No Catch/Bait choice or manual rearrangement. See [Rig Building](Rig%20Building%20Mechanic.md).

Failing a Landing Challenge immediately ends the expedition; the failed creature is not acquired. Both failure and successful completion award the full accumulated sale value of all previously landed creatures, including duplicates and applicable value bonuses. Failure never reduces accumulated creature value.

Every expedition starts with an empty rig. Collected creatures are temporary: all attachments are removed at expedition end on either outcome and never carry over to future expeditions. Preserve the resolved haul value before clearing the rig. Permanent unlocks and progression persist.

## Landing and scoring

Landing uses a horizontal track with an independently moving fish and zone. Strike with **Space** or the UI button. The zone is one gradient: the closer the fish's best point (the part of it nearest the zone's center) is to the center, the higher the accuracy base. A hidden centered critical core (10% of the zone) scores a critical hit when any part of the fish reaches it; a fish that does not overlap the zone is a Miss.

The encounter creature's tag sets its movement, the same for every rarity: Schooling Steady, Predator telegraphed Burst, Elusive learnable Erratic, Anchored Tethered (sway around an anchor, then shift), Armored Plodding (heavy steps and rests). Only the start phase is random. The zone oscillates predictably. Every strike consumes an attempt, including Miss; **four attempts is prototype tuning**. Reaching Resistance succeeds immediately, including on the final attempt; otherwise exhausting attempts fails immediately. Brief feedback freezes both indicators without delaying the outcome or allowing another strike.

Model: `Strike Points = Line(Accuracy Base) × Critical × Streak`: from the Accuracy Base, each rig creature from the Rod end to the Line Tip applies its contributions in turn (a bonus adds to, a multiplier multiplies, everything before it). The prototype accuracy base runs from **1** at the zone's edge to **20** at its center (whole points, 0 on a Miss); a critical hit's **×1.3** applies (lowered from ×1.5 with a gentler Resistance curve so wins do not depend on near-constant criticals). The global Streak multiplier is off (×1); successful strikes in a row matter only through the Stormjaw Tuna's Frenzy. These values remain configurable. Ordinary bonuses do not score on Miss unless an explicit Miss rule changes that. Capture only committed species, levels and primary abilities; attribute each bonus/multiplier. Current prototype retains fractional points without finalizing integer rounding. Existing species receive no illustrative abilities automatically.

The [Landing specification](Landing%20Challenge%20Mechanic.md) records the implementation, prototype tuning, scoring boundaries and open questions. Success currently supplies a Build handoff without attachment; failure pays full accumulated creature value and clears the rig. Approved Landing artwork is integrated; Build placement and automatic duplicate upgrades are implemented in a separate Tackle canvas.

Difficulty rises mainly through Resistance. Characteristics/rarity may influence it. Faster fish and smaller zones should not be the primary escalation; widening/slowing upgrades may complement scoring growth.

## Rig and abilities

- Each species occupies at most one ordered position. New species enter at Level 1; duplicates add one level and one collected copy automatically.
- Choose a legal insertion gap for a new species, preview without mutation, then commit once. Existing members retain relative order; no manual rearrangement.
- Every copy contributes full base sale value. Value effects modify accumulated species value unless explicitly scoped otherwise.
- Exactly one gameplay tag and one primary ability per species, including Apex. Upgrades strengthen the ability's identity; level scaling and caps require explicit authoring.
- Count positions, not copies, for adjacency, contiguous groups and tag counts. Before is nearer the Rod; after is nearer the Line Tip.
- Recalculate continuous effects on insertion, upgrade and authorized removal. Acquired and Upgraded triggers are separate.
- Only committed current-level abilities assist the next Landing. The encountered creature and previews cannot assist their own acquisition.
- No rig capacity or replacement slot cap is introduced. No-legal-position handling must be designed before assigning a restriction combination that can cause it.

Species tags, primary abilities, descriptions, tuning and level progressions belong in editable game content definitions, not a duplicate Markdown roster. Shared rules remain governed by the GDD. Historical test examples are not species assignments. The current schema supports conditional scoring, strike sequences, attempt grants, scoring-base substitutions, positional value, zone/motion assistance and placement restrictions. Other effect families require explicit handlers and content. See [ability authoring](Creature%20Ability%20Design.md) for shared timing, stacking, coefficient caps and level scaling (scoring effects follow shared growing level curves; utility effects scale in steps).

The approved Penpot Build/Upgrade artwork is integrated as a separate live-data canvas. New placements retain legal-gap selection and confirmation; duplicates show a brief automatic result with their current level, value and effect before the map becomes visible. No extra upgrade decision or gameplay reward is introduced. See [artwork validation](Validation/TackleBuildArt/README.md).

Tags describe build identity: **Schooling** — cooperation and shared strength; **Predator** — exploitation and decisive payoff; **Anchored** — structure and foundations; **Armored** — dependability and resilience; **Elusive** — finesse and mastery. Each may affect multiple outcomes; support same-tag, cross-tag and independent abilities. Tags grant no automatic powers. Fish, Small and Heavy are retired gameplay tags. Weight remains undecided and does not imply Resistance or capacity.

The five-tag vocabulary, one-tag content and revised Discover pair rule were implemented on 19 November 2026. [Current validation](Validation/FiveTagAbilities/README.md) covers the installed definitions and live phase flow; earlier artwork and tests remain historical evidence. Content tuning is provisional, and new creature portraits still require supplied artwork.

## Expedition and progression

Only **Shallows** is initially unlocked. Every expedition starts there with an empty rig and traverses earlier biomes to reach later ones. Completing a biome permanently unlocks the following biome. Failure preserves permanent progression and pays full accumulated creature value. Success pays that same full value and may additionally grant permanent completion rewards.

Completion criteria, transition timing, length, endpoint and additional reward tables remain open. Equipment/upgrades, creature availability, extra options and special unlocks are possible completion rewards. Creature unlocks make creatures available in future expeditions; they do not preserve attachments. Gold and conversion details remain open; the full creature-value payout on both outcomes is decided. Achievement unlocks are considered; sample objectives are not finalized quests.

[Black Market contracts](Black%20Market%20Mechanic.md) are implemented: before setting sail, accept one of three random achievable contracts. At expedition end (success or failure) the rig as it stands may fulfil a partial or full threshold, counted in unique species; the bonus percentage of the resolved haul is rounded up and added to the payout. Contracts never affect map guarantees, rarity, Landing or success; there are no biome contracts.

## Review scope and boundaries

Redesign creature abilities. Design equipment effects within the decided roles (Reel: Navigate, Rod: Land, Hook: Build; one of each per expedition). Review Techniques and deck configuration, Release, events, treasure, Apex, chains, concealment and replacements. Exact Technique windows/effects remain open. No universal free Release, manual reorder or challenge skip is granted.

Voluntary surfacing, Line Capacity, overload and line-break failure are excluded. Traditional combat and extra tactical landing systems are not planned. Do not import historical controls, prices, quests, decks or effects as current design.

Validate repetition, skill/build balance, Resistance scaling, creature variety, readable rig complexity, earlier-biome replay, completion rewards and powerful combinations. Consult the GDD's open decision register before implementing unresolved rules.

Navigate (branching descent, with mockup map visuals), Landing and Build/Upgrade have runtime implementations; the slot machine Discover remains as a disabled backup; completion predicates, permanent reward grants and the finalized species catalog remain separate design work. [Architecture](Architecture.md) defines intended ownership; [README](README.md) identifies historical records.
