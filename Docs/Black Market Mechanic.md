# Deepwater — Black Market

Status: design supplied 28 November 2026; decisions the same day: no biome contracts, every contract counts unique species, and the bonus is rounded up. **Implemented** the same day (see [validation](Validation/BlackMarket/README.md)). Revised 18 December 2026: one requirement per contract (no partial and full tiers) and a pool of twelve, adding upgrade, positional and rarity contracts. Thresholds, reward percentages and the contract pool are prototype values for balancing, authored in editable game data, not final content. The [GDD](Fishing_Card_Roguelike_GDD_with_image/Fishing_Card_Roguelike_GDD.md#black-market-contracts) summarizes this system; this supplement holds the detail. [Alignment with the current GDD](#17-alignment-with-the-current-gdd) lists where the supplied text was adapted to current rules, and [open design questions](#15-open-design-questions) lists what remains undecided. Concept artwork: [Black Market concept](UIThemes/BlackMarketConcept/README.md).

## 1. Overview

The Black Market is a pre-expedition system. Before an expedition, the player is offered three randomly selected contracts from buyers who want particular kinds of sea creatures, and accepts one.

Each contract is an optional objective. It rewards the player for finishing the expedition with a rig that meets one requirement: particular tags, a variety of tags or species, a combination of tags, rarer species, a well-upgraded species, or a group placed side by side. Meeting it adds a percentage to the expedition's final haul value.

The Black Market never decides whether an expedition succeeds or fails. It adds an economic incentive and encourages different builds.

Its goals:

- Add strategic considerations before an expedition.
- Encourage different rig compositions and playstyles.
- Make certain creatures more desirable depending on the contract.
- Increase replayability with different objectives between expeditions.
- Reward players who adapt their builds successfully.
- Add economic reward without introducing another currency.

## 2. Contract selection

Before every expedition, the player receives three contracts drawn at random from the eligible contract pool (see [section 11](#11-contract-availability-and-balancing)) and chooses one.

Selection takes place in the Harbor just before setting sail: from the shop, Space opens the Black Market, and the expedition starts on the [Branching Descent](Branching%20Descent%20Mechanic.md) map after the contract is chosen.

Once selected:

- The contract remains active throughout the expedition.
- It cannot be replaced during the expedition.
- Only one contract is active at a time.
- Progress is tracked throughout the expedition.
- The contract is resolved when the expedition ends.

Contracts are temporary and do not carry over. A new selection is offered before the next expedition.

## 3. Contract structure

Each contract contains:

- Contract name.
- Buyer identity or description.
- Requested creature characteristics.
- One completion requirement. Every contract reads each species once (see [section 7](#7-interaction-with-duplicate-creatures)).
- One reward percentage, paid when the requirement is met.
- Current completion progress.

Contracts generally ask for broad characteristics rather than specific creatures. Requirement categories:

| Category | Requirement | Status |
| --- | --- | --- |
| Tag | Creatures with a particular tag, such as Schooling, Predator or Armored. | Initial pool |
| Diversity | A variety of different tags or species. | Initial pool |
| Combination | Several tag requirements satisfied at the same time. Every species has exactly one tag, so a combination is met by the rig as a whole (for example, at least one Anchored and at least one Elusive creature), never by one creature carrying several tags. | Initial pool |
| Species variety | A number of different species, of any tags. | In the pool |
| Rarity | Species of a rarity or rarer, never one specific creature. | In the pool |
| Positional | Specific rig arrangements, such as a contiguous group of Schooling creatures. | In the pool |
| Upgrade | Creatures reaching particular levels through duplicate captures. | Possible extension |

Positional and upgrade contracts, once possible extensions, joined the pool on 18 December 2026 (Tight School and Prize Specimen).

## 4. Contract completion

Contracts are optional. The player never has to complete one to progress.

Failing to complete a contract:

- Does not end the expedition.
- Does not reduce the normal haul value.
- Does not remove creatures.
- Imposes no other penalty.

Only creatures attached to the rig when the expedition ends count toward completion. Creatures removed from the rig before the end (only an explicit ability can remove one) do not count.

The contract is evaluated when the expedition ends, whether the player completes the expedition or fails a Landing Challenge. Completing the expedition is not required for a Black Market reward. This replaces the earlier design, which evaluated contracts when the player voluntarily surfaced; voluntary surfacing is not part of the current design.

## 5. One requirement

Decided 18 December 2026: every contract has **one requirement and one reward**. There is no partial threshold. When the requirement is met at expedition end, the contract pays its percentage; otherwise it pays nothing extra.

**Example: Predator's Feast.** Requirement: 4 unique Predator species.

| Predator species at expedition end | Reward |
| --- | --- |
| 0–3 | None |
| 4 or more | +60% total haul value |

Thresholds and percentages are subject to balancing.

## 6. Contract rewards

A Black Market reward increases the expedition's final haul value by a percentage.

The normal haul value is resolved first, exactly as without a contract:

- Base sale value of all attached creatures.
- Accumulated sale value of duplicate copies.
- Applicable creature abilities.
- Positional value bonuses.
- Applicable value multipliers.

The bonus then applies to that result:

`Final Haul Value = Normal Haul Value + ⌈Normal Haul Value × Black Market Bonus⌉`

The bonus is **rounded up** to a whole unit.

**Example.** Normal haul value 200 Gold; contract bonus +70%; Black Market reward 140 Gold; final haul value 340 Gold. An unfulfilled contract pays the normal 200 Gold, with no deduction.

The Black Market introduces no currency. Its reward is extra haul value paid by the selected buyer, on the same payout as the normal haul (both success and failure pay the full accumulated haul under the current GDD).

## 7. Interaction with duplicate creatures

Under the rig system, every copy of a species occupies that species' single rig position and upgrades it. **Every contract counts unique species**: each qualifying species once, whatever its level or copy count. The other two methods below are recorded for reference only; they are not used.

| Counting method | Counts |
| --- | --- |
| Total copies | Every collected copy of each qualifying species attached at the end. |
| Unique species | Each qualifying species once, whatever its level. |
| Rig positions | Qualifying occupied positions in the rig. |

**Example.** Rig: Sardine (Level 3), Mackerel (Level 2), Sea Bass (Level 1). If Sardine and Mackerel are Schooling and Sea Bass is not:

- Schooling copies: 5.
- Unique Schooling species: 2.
- Schooling rig positions: 2.

This rig counts 2 unique Schooling species, so a contract asking for three is not complete. Upgrading Sardine again would not change that count. Unique species and rig positions give the same count today, because a species occupies at most one position.

Two contracts read something other than a count, still taking each species once. **Prize Specimen** reads the highest level any one species has reached by duplicate captures. **Tight School** reads the longest run of Schooling species in consecutive rig positions.

## 8. Contract pool

The implemented prototype pool of twelve contracts. Values are balancing placeholders, sized so every contract can be met in Coastal Waters on one descent. Its standard pool has 4 Schooling, 4 Anchored, 5 Predator, 5 Armored and 6 Elusive species, 6 of them Rare. Each tag also has a Trophy from High Value nodes.

| Contract | Buyer | Requirement | Bonus |
| --- | --- | --- | --- |
| Schooling Shipment | A merchant who buys schooling fish by the crate. | 3 Schooling species | +50% |
| Reef Cuttings | An aquarium keeper who stocks living reefs. | 3 Anchored species | +50% |
| Predator's Feast | A merchant of dangerous marine creatures. | 4 Predator species | +60% |
| Armored Collection | A specialist in shells and armored marine creatures. | 4 Armored species | +60% |
| Ghost Catch | A collector of creatures that are rarely seen. | 4 Elusive species | +55% |
| The Collector | A private collector of unusual and diverse marine life. | All 5 tags among the rig's species | +70% |
| Ocean's Extremes | A collector of contrasting marine characteristics. | 2 Anchored and 2 Elusive species | +60% |
| Hunter and Prey | A naturalist studying the food chain. | 2 Predator and 2 Schooling species | +60% |
| Full Ledger | A fish market that wants a bit of everything. | 8 different species, any tags | +65% |
| Prize Specimen | A breeder who pays for well-grown stock. | One species upgraded to level 3 | +60% |
| Rare Haul | A dealer in creatures few have ever landed. | 2 Rare (or rarer) species | +65% |
| Tight School | A showman who displays schools as they swim. | 3 Schooling species in consecutive rig positions | +65% |

Deep Sea Research (creatures from three biomes) was removed with the biome category.

## 9. Interaction with the Navigate map

The map's guarantees give the player the means to pursue a contract: tag, new-species and duplicate nodes steer the rig toward its requirements, and the contract adds a reason to pursue particular tags.

**Example.** The Black Market offers Predator's Feast, Schooling Shipment and Armored Collection. The player may choose Predator's Feast and favour Predator nodes, or Armored Collection and favour Armored nodes. Other nodes can still reveal a creature that advances the contract, because node guarantees never restrict the whole biome pool.

A contract never modifies:

- The map layout or node guarantees.
- Creature rarity probabilities.
- Creature eligibility.
- Landing Challenge difficulty.

The player influences completion through the existing encounter selection and rig-building systems. Further map interactions may be considered later; they are not part of the baseline.

## 10. Interaction with rig building

An active contract adds one question to every rig decision: does this creature advance my contract?

Without a contract the player weighs Landing Points contribution, positional synergies, upgrade potential, haul value and other abilities. A Predator may offer little synergy with a Schooling rig yet advance a valuable Predator contract. An ability that removes a creature may strengthen the rig for Landing while costing contract progress.

The player balances building a powerful rig, surviving future Landing Challenges, increasing normal haul value and fulfilling the contract. The Black Market encourages alternative strategies without becoming more important than surviving the expedition.

## 11. Contract availability and balancing

Offered contracts must be realistically achievable with the content available to the player. The eligible pool accounts for:

- Available creature species (unlocked, in the biome's standard pool).
- Creature tags.
- Creature unlock requirements.
- Potential expedition length.

A contract is offered only when its requirement can be met with the species currently available (unlocked creatures in the starting biome's standard pool).

Contracts avoid requiring one specific Rare or Legendary creature, which would make completion depend on luck rather than strategy.

Difficulty reflects the effort and specialization required: easier contracts pay less, demanding contracts pay more. The reward gap should not consistently make one offer the obvious choice; the player chooses by intended build, available content and willingness to pursue the requirement.

## 12. Relationship with expedition success and failure

The Black Market is independent of the expedition's success condition.

**Failed expedition** (a Landing Challenge fails):

1. The expedition ends immediately; the failed creature is not acquired.
2. The normal accumulated haul value is resolved.
3. The active contract is evaluated against the rig as it stands.
4. Any earned contract bonus is awarded.
5. The rig and temporary levels and copies are cleared; the player returns to the Harbor.

**Successful expedition:**

1. The normal accumulated haul value is resolved.
2. The active contract is evaluated.
3. Any earned contract bonus is awarded.
4. Completion rewards and permanent unlocks are granted separately.
5. The rig and temporary levels and copies are cleared.

A completed contract never turns a failed expedition into a success, and an incomplete contract never turns a success into a failure. Expedition success represents progression; Black Market completion represents an additional economic achievement.

## 13. Black Market and Discovery Journal

The two systems stay separate.

| Black Market | Discovery Journal |
| --- | --- |
| Temporary objective | Long-term achievements and objectives |
| Chosen before an expedition | No active objective to choose |
| One active contract | Progress may accumulate across expeditions |
| Evaluated at expedition end | May unlock equipment, creatures, upgrades or other permanent content |
| Rewards extra haul value | Encourages experimentation and long-term progression |
| Short-term build strategy; resets between expeditions | Permanent |

The Black Market must not become another permanent achievement system. Its purpose is to make the current expedition more interesting and economically rewarding.

## 14. Initial implementation scope

Include:

- A pool of twelve contracts.
- Three random offers before each expedition.
- Selection of one active contract.
- Tag, diversity and combination requirements, plus species variety, rarity, upgrade and positional requirements (18 December 2026).
- One requirement and one reward per contract.
- Contract progress tracking during the expedition.
- Eligibility based on unlocked content.
- Evaluation at expedition completion or failure.
- Percentage haul bonuses.
- Unique-species counting.

Not required initially:

- Multiple simultaneous contracts.
- Contracts that change during an expedition.
- Separate Black Market currencies.
- Permanent buyer reputation.
- Direct modifications to the Navigate map or Landing Challenge.

These may be considered later if the baseline proves valuable.

## 15. Open design questions

- Final contract pool, completion requirements and reward percentages.
- How availability changes as creatures and later biomes unlock, and whether the player can unlock more contracts (for example through the Discovery Journal).
- The tag pair for Ocean's Extremes.
- How the Black Market evolves if Gold is replaced or reduced as the primary meta-progression resource. The design assumes accumulated haul value remains a meaningful expedition reward; if the economy moves toward achievement-based progression, the reward structure must be reconsidered.

## 16. Core design goal

The Black Market gives each expedition an additional strategic identity. A player pursuing a Predator contract evaluates creatures differently from one pursuing a diversity or Schooling contract, even when both meet the same creatures.

The contract influences decisions without dictating them. The player remains free to abandon the intended strategy when the expedition offers a more promising build.

It is not a mandatory challenge, a failure condition or a separate progression currency. It is an optional economic objective connecting expedition preparation, encounter selection, creature collection and rig development.

- The Navigate map influences what the player encounters.
- The Landing Challenge determines what the player acquires.
- The rig determines how powerful the player becomes.
- The Black Market gives an additional reason to pursue particular creatures and build strategies.

## 17. Alignment with the current GDD

The supplied text was adapted in these places; the intent is unchanged.

- **Retired tags.** The supplied examples named Fish, Small and Heavy, which are retired; the current tags are Schooling, Predator, Anchored, Armored and Elusive. Ocean's Extremes keeps its "two contrasting tags" intent with an open tag pair.
- **One tag per species.** Every species has exactly one tag, so combination contracts are satisfied by the rig as a whole, never by a creature carrying several tags.
- **Counting.** For ability conditions, the GDD counts an upgraded member as one position; contracts count unique species, which gives the same result because a species occupies one position.
- **Removal.** Creatures leave the rig only through an explicit ability; there is no manual removal.
- **Upgrade contracts.** The supplied scope list called them evolution-based contracts; they are the same possible extension.
- **Flow.** Contract choice follows the shop in the Harbor and precedes setting sail.
- **Decisions (28 November 2026).** Biome contracts are removed; every contract counts unique species; the bonus is rounded up.
- **Decisions (18 December 2026).** One requirement and one reward per contract, with no partial threshold; the pool grows to twelve, adding Reef Cuttings, Ghost Catch, Hunter and Prey, Full Ledger, Prize Specimen, Rare Haul and Tight School.

## 18. Implementation

- **Content:** `BlackMarketContractDefinition` assets in `Assets/BlackMarket/` (requirement kind, tags, rarity, one threshold and one percentage, buyer, emblem) and a `BlackMarketContractPool` offering three. Each contract validates itself.
- **Rules:** `BlackMarketRuntime` reads the rig species by species, in position order and at their own levels. It decides whether the requirement is met, rounds the bonus up, checks eligibility against the available species and draws seeded offers from a dedicated random stream, never the expedition's.
- **Controller:** `FishingRunController` (Black Market partial) draws offers in the Harbor, signs one with the offer revision (stale offers are rejected), carries it into the expedition, exposes live progress, and settles it on the rig as it stands on both expedition endings before the payout. `FishingRunResult` records the contract, percentage and bonus; the Gold payout is the haul plus the bonus; the normal haul value is unchanged.
- **Screens:**
  - The Black Market screen opens from the shop: Back returns to the shop, and the offers are redrawn next time.
  - **Choosing and signing:** choosing a contract lifts it and outlines it in the shop's selection yellow. It is stamped SIGNED only when the player sets sail. The stamp falls, thuds and jolts the card, the stamped contract holds for a moment, and then the expedition starts. The stamp cannot be skipped (pressing Set Sail again does nothing), and under reduced motion the stamp simply appears.
  - During the expedition, a teal leather bookmark ear on the right edge of the screen (every phase) carries the wax seal and the progress (the bonus once met, or the count toward the requirement). The ear is attached to the contract's left edge, with the contract waiting just off-screen behind it, like a drawer. Pressing the ear slides the ear and the whole contract in together, until the contract sits against the right edge of the screen with its right border just past it, showing its requirement (its box marked once met), its bonus and its progress. Pressing the ear or the contract slides them back out. Reduced motion snaps open and closed.
  - The Escaped beat stamps the Black Market line under HAUL PAID and rolls the bonus into the total.
- **Successful ending:** a completed expedition (the bottom of the last biome) stamps NEW BIOME UNLOCKED on the Landing machine, then pays out like the Escaped beat, including the Black Market line.
- **Not yet:** a reduced-motion variant of the signed card's lift on the Black Market screen, and sound beyond reused stamp and payout cues.
