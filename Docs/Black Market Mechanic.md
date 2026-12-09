# Deepwater — Black Market

Status: design supplied 28 November 2026; decisions the same day: no biome contracts, every contract counts unique species, and the bonus is rounded up. **Implemented** the same day (see [validation](Validation/BlackMarket/README.md)). Thresholds, reward percentages and the contract pool are prototype values for balancing, authored in editable game data, not final content. The [GDD](Fishing_Card_Roguelike_GDD_with_image/Fishing_Card_Roguelike_GDD.md#black-market-contracts) summarizes this system; this supplement holds the detail. [Alignment with the current GDD](#17-alignment-with-the-current-gdd) lists where the supplied text was adapted to current rules, and [open design questions](#15-open-design-questions) lists what remains undecided. Concept artwork: [Black Market concept](UIThemes/BlackMarketConcept/README.md).

## 1. Overview

The Black Market is a pre-expedition system. Before an expedition, the player is offered three randomly selected contracts from buyers who want particular kinds of sea creatures, and accepts one.

Each contract is an optional objective. It rewards the player for finishing the expedition with a rig that contains particular tags, a variety of tags, or a combination of tags. Fulfilling it adds a percentage to the expedition's final haul value.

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

Selection takes place in the Harbor just before setting sail. Since 1 December 2026 the [Branching Descent](Branching%20Descent%20Mechanic.md) replaces the Slot Machine, so there is no tag preparation step: from the shop, Space opens the Black Market, and the expedition starts after the contract is chosen. With the retired slot machine backup, selection followed the four tag choices (Prepare the Reels).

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
- Completion requirement(s). Every contract counts unique species (see [section 7](#7-interaction-with-duplicate-creatures)).
- Partial completion requirement, when applicable.
- Reward percentage for each threshold.
- Current completion progress.

Contracts generally ask for broad characteristics rather than specific creatures. Requirement categories:

| Category | Requirement | Status |
| --- | --- | --- |
| Tag | Creatures with a particular tag, such as Schooling, Predator or Armored. | Initial pool |
| Diversity | A variety of different tags or species. | Initial pool |
| Combination | Several tag requirements satisfied at the same time. Every species has exactly one tag, so a combination is met by the rig as a whole (for example, at least one Anchored and at least one Elusive creature), never by one creature carrying several tags. | Initial pool |
| Positional | Specific rig arrangements, such as a contiguous group of Schooling creatures. | Possible extension |
| Upgrade | Creatures reaching particular levels through duplicate captures. | Possible extension |

Positional and upgrade contracts are possible extensions made available by the redesigned rig system. They are not part of the agreed initial pool.

## 4. Contract completion

Contracts are optional. The player never has to complete one to progress.

Failing to complete a contract:

- Does not end the expedition.
- Does not reduce the normal haul value.
- Does not remove creatures.
- Imposes no other penalty.

Only creatures attached to the rig when the expedition ends count toward completion. Creatures removed from the rig before the end (only an explicit ability can remove one) do not count.

The contract is evaluated when the expedition ends, whether the player completes the expedition or fails a Landing Challenge. Completing the expedition is not required for a Black Market reward. This replaces the earlier design, which evaluated contracts when the player voluntarily surfaced; voluntary surfacing is not part of the current design.

## 5. Partial and full completion

A contract may have two thresholds: a smaller reward for partial completion and a larger one for full completion. Partial completion keeps a contract worthwhile when the player cannot fully achieve the intended build.

**Example — Predator's Feast.** Requirement: unique Predator species.

| Predator species at expedition end | Reward |
| --- | --- |
| 0–1 | None |
| 2 (partial) | +30% total haul value |
| 3 or more (full) | +70% total haul value |

Rewards are not cumulative: full completion grants +70%, not +100%. Thresholds and percentages are subject to balancing.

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

**Example.** Normal haul value 200 Gold; full completion bonus +70%; Black Market reward 140 Gold; final haul value 340 Gold. An unfulfilled contract pays the normal 200 Gold, with no deduction.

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

## 8. Contract pool

The implemented prototype pool. All counts are unique species; values are balancing placeholders sized so every contract can be completed in Shallows (3 Schooling, 4 Anchored, 5 Predator, 5 Armored and 6 Elusive species). Predator's Feast and The Collector use the supplied values.

| Contract | Buyer | Requirement | Partial | Full |
| --- | --- | --- | --- | --- |
| The Collector | A private collector of unusual and diverse marine life. | Different tags among the rig's species | — | 4 tags, +60% |
| Predator's Feast | A merchant of dangerous marine creatures. | Predator species | 2, +30% | 3, +70% |
| Schooling Shipment | A merchant who buys schooling fish by the crate. | Schooling species | 2, +25% | 3, +60% |
| Armored Collection | A specialist in shells and armored marine creatures. | Armored species | 3, +35% | 4, +80% |
| Ocean's Extremes | A collector of contrasting marine characteristics. | Anchored and Elusive species together | — | both, +50% |

Deep Sea Research (creatures from three biomes) was removed with the biome category. Ocean's Extremes uses Anchored and Elusive as a placeholder pair.

## 9. Interaction with the Slot Machine (retired backup)

The map's guarantees now give the player the means to pursue a contract: tag, new-species and duplicate nodes steer the rig toward its requirements. The rest of this section describes the retired slot machine. The Black Market and Slot Machine complement each other. The four active tags decide which symbols the reels show; the contract adds a reason to pursue particular tags.

**Example.** The player chooses Schooling, Predator, Anchored and Elusive. The Black Market offers Predator's Feast, Schooling Shipment and Armored Collection. The player may choose Predator's Feast because Predator is already on the reels, or Armored Collection for a less predictable objective (Armored creatures can still appear without their symbol, because active symbols never restrict the whole biome pool).

A contract never modifies:

- Reel probabilities.
- Available symbols.
- Creature rarity probabilities.
- Creature eligibility.
- Landing Challenge difficulty.

The player influences completion through the existing encounter selection and rig-building systems. Further Slot Machine interactions may be considered later; they are not part of the baseline.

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

A contract is offered only when its full threshold can be reached with the species currently available (unlocked creatures in the starting biome's standard pool).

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

- A pool of about six contracts.
- Three random offers before each expedition.
- Selection of one active contract.
- Tag, diversity and combination requirements.
- Partial and full thresholds where appropriate.
- Contract progress tracking during the expedition.
- Eligibility based on unlocked content.
- Evaluation at expedition completion or failure.
- Percentage haul bonuses.
- Unique-species counting.

Not required initially:

- Positional contracts.
- Upgrade (level) contracts.
- Multiple simultaneous contracts.
- Contracts that change during an expedition.
- Separate Black Market currencies.
- Permanent buyer reputation.
- Direct modifications to the Slot Machine or Landing Challenge.

These may be considered later if the baseline proves valuable.

## 15. Open design questions

- Final contract pool, completion requirements and reward percentages.
- Whether every contract has a partial threshold.
- Whether positional and upgrade contracts are introduced.
- How availability changes as creatures and later biomes unlock, and whether the player can unlock more contracts (for example through the Discovery Journal).
- The tag pair for Ocean's Extremes.
- How the Black Market evolves if Gold is replaced or reduced as the primary meta-progression resource. The design assumes accumulated haul value remains a meaningful expedition reward; if the economy moves toward achievement-based progression, the reward structure must be reconsidered.

## 16. Core design goal

The Black Market gives each expedition an additional strategic identity. A player pursuing a Predator contract evaluates creatures differently from one pursuing a diversity or Schooling contract, even when both meet the same creatures.

The contract influences decisions without dictating them. The player remains free to abandon the intended strategy when the expedition offers a more promising build.

It is not a mandatory challenge, a failure condition or a separate progression currency. It is an optional economic objective connecting expedition preparation, encounter selection, creature collection and rig development.

- The Slot Machine influences what the player encounters.
- The Landing Challenge determines what the player acquires.
- The rig determines how powerful the player becomes.
- The Black Market gives an additional reason to pursue particular creatures and build strategies.

## 17. Alignment with the current GDD

The supplied text was adapted in these places; the intent is unchanged.

- **Retired tags.** The supplied examples named Fish, Small and Heavy, which are retired; the current tags are Schooling, Predator, Anchored, Armored and Elusive. The Slot Machine example now uses four current tags, and Ocean's Extremes keeps its "two contrasting tags" intent with an open tag pair.
- **One tag per species.** Every species has exactly one tag, so combination contracts are satisfied by the rig as a whole, never by a creature carrying several tags.
- **Counting.** For ability conditions, the GDD counts an upgraded member as one position; contracts count unique species, which gives the same result because a species occupies one position.
- **Removal.** Creatures leave the rig only through an explicit ability; there is no manual removal.
- **Upgrade contracts.** The supplied scope list called them evolution-based contracts; they are the same possible extension.
- **Flow.** Contract choice follows the shop in the Harbor and precedes setting sail (with the retired slot machine backup, it followed Prepare the Reels).
- **Decisions (28 November 2026).** Biome contracts are removed; every contract counts unique species; the bonus is rounded up.

## 18. Implementation

- **Content:** `BlackMarketContractDefinition` assets in `Assets/BlackMarket/` (requirement, tags, partial and full thresholds and percentages, buyer, emblem) and a `BlackMarketContractPool` offering three. Each contract validates itself.
- **Rules:** `BlackMarketRuntime` counts unique species, picks the tier (not cumulative), rounds the bonus up, checks eligibility against the available species and draws seeded offers from a dedicated random stream, never the expedition's.
- **Controller:** `FishingRunController` (Black Market partial) draws offers in the Harbor, signs one with the offer revision (stale offers are rejected), carries it into the expedition, exposes live progress, and settles it on the rig as it stands on both expedition endings before the payout. `FishingRunResult` records the contract, percentage and bonus; the Gold payout is the haul plus the bonus; the normal haul value is unchanged.
- **Screens:**
  - The Black Market screen opens from the shop: Back returns to the shop, and the offers are redrawn next time (with the retired slot machine backup, Back returned to Prepare the Reels).
  - **Choosing and signing:** choosing a contract lifts it and outlines it in the shop's selection yellow. It is stamped SIGNED only when the player sets sail. The stamp falls, thuds and jolts the card, the stamped contract holds for a moment, and then the expedition starts. The stamp cannot be skipped (pressing Set Sail again does nothing), and under reduced motion the stamp simply appears.
  - During the expedition, a teal leather bookmark ear on the right edge of the screen (every phase) carries the wax seal and the progress (the secured share, or the count toward the full threshold). The ear is attached to the contract's left edge, with the contract waiting just off-screen behind it, like a drawer. Pressing the ear slides the ear and the whole contract in together, until the contract sits against the right edge of the screen with its right border just past it, showing its requirements, the reached tiers and its progress. Pressing the ear or the contract slides them back out. Reduced motion snaps open and closed.
  - The Escaped beat stamps the Black Market line under HAUL PAID and rolls the bonus into the total.
- **Successful ending:** a completed expedition (the bottom of the last biome) stamps NEW BIOME UNLOCKED on the Landing machine, then pays out like the Escaped beat, including the Black Market line.
- **Not yet:** a reduced-motion variant of the signed card's lift on the Black Market screen, and sound beyond reused stamp and payout cues.
