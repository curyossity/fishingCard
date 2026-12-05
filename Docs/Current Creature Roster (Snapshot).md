# Deepwater — Current Creature Roster (Snapshot)

**Status:** a read-only snapshot of the creatures as they are in the game on 5 December 2026, for comparison with the [Creature Roster Revision Proposal](Creature%20Roster%20Revision%20Proposal.md). The creature assets in `Assets/Cards/` are the source of truth. If they change, this page goes stale and is not updated automatically.

## How values work today

- **Base value:** the number in the tables. It is never shown on its own once a creature is caught.
- **Caught value:** each landed copy is worth `base value × trophy size × depth factor`, in whole units. Players see only the result.
  - **Trophy size:** ×1 to ×3, from overkill and attempts left. See `CatchSize`.
  - **Depth factor:** ×1.08 at a biome's first depth, rising 8% per depth; each further biome multiplies it by 1.5. See `CatchDepth`.
- **Duplicates:** a duplicate adds a level and its own caught value.
- **Length:** the creature's typical length. A catch shows it scaled by its trophy size.
- **Abilities:** each creature has one ability, listed at level 1. The growth column shows how the number rises with each extra copy.

**Category tags** (as in the proposal):
- **[Self-position]:** depends on where the creature sits.
- **[Aura]:** affects other creatures by position.
- **[Chain]:** grows with a same-tag chain.
- **[Independent]:** works anywhere.

## Schooling

| Creature | Rarity, base value | Length | Ability (level 1) | Growth | Category |
| --- | --- | --- | --- | --- | --- |
| **Glass Minnow** | Common, 5 | 5 cm | **Diverse Company:** successful strikes score **×1.25** with two adjacent neighbours of different tags. | +×0.05 per level | [Self-position] |
| **Sardine** | Common, 7 | 18 cm | **Together:** successful strikes gain **+3 Landing Points** per other contiguous Schooling creature. | +1 per level | [Chain] |
| **Mackerel** | Common, 10 | 35 cm | **Shared Fortune:** gains **+5 sale value** per other contiguous Schooling creature. | +1 per level | [Chain] |

## Predator

| Creature | Rarity, base value | Length | Ability (level 1) | Growth | Category |
| --- | --- | --- | --- | --- | --- |
| **Cod** | Common, 12 | 80 cm | **Bigger Prey:** successful strikes gain **+8 Landing Points** against higher-rarity creatures. | +2 per level | [Independent] |
| **Garfish** | Common, 9 | 70 cm | **Ambush:** the first successful strike gains **+15 Landing Points** if critical. | +3 per level | [Independent] |
| **Jellyfish** | Common, 8 | 30 cm | **Drifting Trap:** successful strikes gain **+8 Landing Points** against Schooling creatures. | +2 per level | [Independent] |
| **Sea Bass** | Uncommon, 16 | 65 cm | **Closing In:** successful strikes score **×1.4** once points already meet half the Resistance. | +×0.1 per level | [Independent] |
| **Lionfish** | Rare, 30 | 35 cm | **Last Opening:** successful strikes on the final available attempt score **×1.5**. | +×0.1 per level | [Independent] |

## Anchored

| Creature | Rarity, base value | Length | Ability (level 1) | Growth | Category |
| --- | --- | --- | --- | --- | --- |
| **Acorn Barnacle** | Common, 6 | 3 cm | **Balance Point:** gain **+1 attempt** when exactly at the centre of your rig, with creatures on both sides. | +1 every 3 levels, at most +3 | [Self-position] |
| **Sea Anemone** | Uncommon, 8 | 10 cm | **Firm Foundation:** successful strikes gain **+2 Landing Points** per distinct tag before this creature. | +1 per level | [Self-position] |
| **Sea Sponge** | Uncommon, 10 | 30 cm | **Downstream Haven:** creatures after this one gain **+5 sale value**, stopping before the next Anchored. | +1 per level | [Aura] |
| **Peacock Worm** | Rare, 18 | 25 cm | **Firm Footing:** successful strikes gain **+8 Landing Points** while this creature is at the Line Tip. | +2 per level | [Self-position] |

## Armored

| Creature | Rarity, base value | Length | Ability (level 1) | Growth | Category |
| --- | --- | --- | --- | --- | --- |
| **Mussel** | Common, 6 | 8 cm | **Reliable Grip:** non-critical hits gain **+6 Landing Points**. | +2 per level | [Independent] |
| **Sea Urchin** | Common, 9 | 9 cm | **Hold Fast:** successful strikes immediately following a Miss gain **+12 Landing Points**. | +2 per level | [Independent] |
| **Cleaner Shrimp** | Uncommon, 8 | 6 cm | **Fresh Start:** your first Miss grants **+1 attempt**, once per encounter. | +1 every 3 levels, at most +3 | [Independent] |
| **Clinging Crab** | Uncommon, 14 | 12 cm | **Sure Grip:** your first non-critical hit each encounter uses **1×** the top accuracy base. | +0.1× per level | [Independent] |
| **Spiny Lobster** | Rare, 24 | 45 cm | **Build Endurance:** gain **+1 attempt** after two consecutive successful strikes, once per encounter. | +1 every 3 levels, at most +3 | [Independent] |

## Elusive

| Creature | Rarity, base value | Length | Ability (level 1) | Growth | Category |
| --- | --- | --- | --- | --- | --- |
| **Flounder** | Common, 12 | 40 cm | **Hidden Opening:** widens the critical core by **20%**, within the zone. | +2% per level, at most 75% | [Independent] |
| **Small Octopus** | Uncommon, 9 | 40 cm | **Measured Rhythm:** critical hits gain **+15 Landing Points** if the previous strike was also critical. | +3 per level | [Independent] |
| **Tidepool Eel** | Uncommon, 14 | 60 cm | **Narrow Escape:** critical hits on the final available attempt gain **+20 Landing Points**. | +4 per level | [Independent] |
| **Cuttlefish** | Uncommon, 16 | 35 cm | **Thread the Needle:** critical hits score **×1.3**. | +×0.05 per level | [Independent] |
| **Moonlit Ray** | Rare, 24 | 120 cm | **Graceful Glide:** widens the zone by **15%**, without changing the critical core. | +2% per level, at most 75% | [Independent] |
| **Squid** | Rare, 20 | 50 cm | **Patient Window:** the fish moves **20% slower** inside the zone. | +2% per level, at most 60% | [Independent] |

## Apex (Legendary, appear only on the Apex node)

| Creature | Tag, base value | Length | Ability (level 1) | Growth | Category |
| --- | --- | --- | --- | --- | --- |
| **Stormjaw Tuna** | Predator, 16 | 220 cm | **Lightning Strike:** your first critical hit each encounter scores **×1.5**. | +×0.1 per level | [Independent] |
| **Harbor Leviathan** | Predator, 18 | 600 cm | **Apex Presence:** successful strikes gain **+3 Landing Points** per distinct non-Predator tag in your rig. | +1 per level | [Independent] |

## Observations

- **Position matters for 7 of 25.** Those are Glass Minnow, Sardine, Mackerel, Acorn Barnacle, Sea Anemone, Sea Sponge and Peacock Worm. Only Sea Sponge (sale value) and Mackerel (its Schooling chain) change other creatures' value through their position; no ability boosts its neighbours' Landing Points.
- **Weak Apex values.** Both Apex creatures are worth less than the Rare Lionfish (30), although they are the hardest catches.
- **Schooling is shallow.** Schooling has only Common creatures.
- **Stale wording.** Squid's in-game text still says "the needle"; the indicator is now the fish.
- **Missing pieces.** There are no creatures without an ability, and no copy, conversion or growth effects. The [proposal](Creature%20Roster%20Revision%20Proposal.md) covers these.
