# Deepwater — Creature Roster Revision (Proposal)

**Status:** proposal for review, 5 December 2026. Nothing here is implemented, and nothing in it is approved GDD content until accepted. It covers creature abilities, sale values, depth scaling, vanilla "Trophy" creatures and the Build phase. It changes one scoring rule (the Line order) and one GDD rule (every species has an ability), both called out below.

## 1. What makes roguelike synergy fun (research summary)

| Game | What it does | Lesson for Deepwater |
| --- | --- | --- |
| **Balatro** | Jokers modify a few shared numbers (Chips, +Mult, ×Mult). The designer's own guideline is to make effects augment the core keywords and numbers, so Jokers combine with Jokers they were never designed for, and to avoid Jokers that only work with one partner. Jokers trigger left to right, so ×Mult belongs to the right of +Chips/+Mult. Blueprint copies the Joker to its right, so its position decides what it copies. | Speak a small shared vocabulary (Points, ×Multiplier, Attempts, Zone, Value, Level, Neighbours). Make order matter. Add a copy effect. |
| **Luck be a Landlord** | Most symbols have a gimmick that reacts to other symbols, often to adjacent ones (the Chef makes fruit more valuable; the Monkey eats Bananas). | Adjacency plus "eats/boosts" effects make placement a puzzle every turn. |
| **Backpack Battles / The Bazaar** | Items affect the slots next to them. Bazaar items haste or charge their neighbours (Water Wheel, Rowboat). Strong boards are focused: partners go next to each other first. | Auras that affect neighbours, even when the placed item gains nothing itself, are what makes placement interesting. |
| **Super Auto Pets** | Team order matters (front pets, summons appear at the front), and wins come from synergy between two or three pets. | A line with a front and a back gives every position a meaning. |
| **Vampire Survivors / Vampire Crawlers** | The appeal is numbers going up. Players are allowed to break the game, and in single-player an overpowered run harms nobody. A cost system keeps things mostly balanced while luck can still produce wildly overpowered builds. | Embrace broken runs. Keep a few soft costs (Resistance, risk) instead of hard caps. |
| **Slay the Spire** | Designed to reward clever combinations; balanced with play metrics rather than by removing combos. | Ship combos, then tune with playtest data. |

**Principles for this proposal:**
1. **Shared numbers.** Every ability touches the same few quantities, so any two creatures can combine.
2. **Engines plus payoffs.** Some creatures generate (Points, levels, value) and others multiply. Broken runs come from stacking an engine with a payoff.
3. **Position is a resource.** Most abilities care where they sit or affect who sits next to them. Placing a creature can matter only for its neighbours.
4. **Greed versus survival.** Haul value and Landing power compete for rig space. Trophies (section 4) make that choice explicit.
5. **Allow overpowered runs.** No hard caps on stacking. Difficulty comes from Resistance growing with depth, not from limiting combos.

## 2. Core rule changes

### 2.1 The Line resolves from the Rod to the Tip (recommended)

**Today:** all flat bonuses add first, then all multipliers apply, so order barely matters.

**Proposed:** a strike starts at its accuracy base. Then each rig creature, from the Rod end to the Line Tip, applies its contribution in turn, and a critical hit's ×1.5 applies last.

> Example: accuracy 12, a +4 creature and a ×2 creature.
> - **+4 nearer the Rod:** (12 + 4) × 2 = **32**.
> - **×2 nearer the Rod:** 12 × 2 + 4 = **28**.

**Why it helps:**
- Every scoring creature gets a natural best spot: adders toward the Rod, multipliers toward the Tip. That makes the Build phase meaningful even for abilities that never mention position.
- The Landing score rush already animates rig creatures ramming in sequence, so the presentation would follow the real order.

This changes the GDD formula: `Strike Points = (Accuracy + Bonuses) × Multipliers × Critical`. It is the single most effective fix for "placement is dull".

### 2.2 Sale value grows with depth

**Implemented 5 December 2026** as proposed below (`CatchDepth`). Players see only the resulting values, never the factors. The GDD's scoring section holds the rule.

Each creature keeps its **base value**. When caught, a copy is stamped with its **catch value**:

`Catch value = Base value × Depth factor`, where `Depth factor = Biome factor × (1 + 0.08 × depth reached in that biome)`.

| Where caught | Depth factor |
| --- | --- |
| Coastal Waters, depth 1 | ×1.08 |
| Coastal Waters, depth 12 | ×1.96 |
| Next biome (biome factor ×1.5), depth 1 | ×1.62 |
| Next biome, depth 12 | ×2.94 |

**How it works:**
- **Duplicates:** each copy keeps its own catch value, so a duplicate caught deeper adds more.
- **Card face:** the card shows the base value and "caught at depth N".
- **Value effects:** flat value bonuses are added to the stamped value, then value multipliers apply.
- **Resistance:** Resistance already grows with depth, so diving deeper is both richer and riskier.

**Tuning:** the 0.08 per depth and the ×1.5 per biome are starting numbers.

### 2.3 Trophy creatures (vanilla, high value)

Trophies have **no ability**, but their base value is about **3 to 4 times** that of other creatures of their rarity. They still carry one tag, so tag counts, chains and Black Market contracts include them.

**Where they appear:** they are found on **High-value** map nodes, which draw from the Trophy pool, with a small chance on Unknown nodes.

**Cost:** each Trophy has **×1.3 Resistance**, so the greedy route is harder to land.

**Why they matter:** they are dead weight for Landing but the best receivers of value auras (Sea Sponge, Mackerel, Cleaner Shrimp). That creates a deliberate "trophy wall" greed build.

This changes the GDD rule that every species has exactly one primary ability: Trophies would be the stated exception.

## 3. Vocabulary (shown as icons on cards and in the Build preview)

| Word | Meaning |
| --- | --- |
| **Rod End / Line Tip** | The first and the last position. |
| **Upstream / Downstream** | Toward the Rod / toward the Tip. |
| **Neighbours** | The positions immediately before and after. |
| **Chain** | The unbroken run of same-tag creatures that includes this one. |
| **Aura** | Changes other creatures; works even if the holder itself gains nothing. |
| **Acts one level higher** | The creature's ability uses the next level's numbers (stacks). |
| **Growth** | A permanent gain for the rest of the expedition when something happens. |
| **Copy** | Uses another creature's ability as its own. |
| **Counts as** | Treated as another tag for abilities (not for Black Market contracts; see section 7). |

**Category tags used in section 5:**
- **[Self-position]:** depends on where this creature sits.
- **[Aura]:** affects other creatures by position.
- **[Chain]:** grows with a same-tag chain.
- **[Growth]:** gets stronger over the expedition.
- **[Rule-bender]:** changes how other rules apply.
- **[Independent]:** works anywhere.

## 4. Value bands

| Rarity | Normal creatures | Trophies |
| --- | --- | --- |
| Common | 5–9 | — |
| Uncommon | 10–15 | 40–50 |
| Rare | 18–26 | 70–90 |
| Apex (Legendary) | 50–70 | — |

Creatures with strong value auras sit at the low end of their band: their worth is in what they give.

## 5. The revised roster

Names, tags and rarities are kept, so all existing art still applies. "Lv" says how the number grows with each copy.

### Schooling — cooperation and shared strength

| Creature | Rarity, base value | Ability | Category |
| --- | --- | --- | --- |
| **Glass Minnow** | Common, 5 | **Shimmer:** neighbours gain **+2 Points** on successful strikes. Doubled if both neighbours are Schooling. Lv: +1 per level. | [Aura] |
| **Sardine** | Common, 7 | **Bait Ball:** successful strikes gain **+2 Points per creature in its Schooling chain** (itself included). **Growth:** +1 Point permanently each time you land a Schooling creature. | [Chain] [Growth] |
| **Mackerel** | Common, 9 | **Shared Fortune:** every creature in its Schooling chain gains **+3 sale value**. Lv: +1 per level. | [Chain] [Aura] |

### Predator — exploitation and decisive payoff

| Creature | Rarity, base value | Ability | Category |
| --- | --- | --- | --- |
| **Cod** | Common, 9 | **Bigger Prey:** successful strikes gain **+5 Points** against Uncommon creatures and **+10** against Rare or better. | [Independent] |
| **Garfish** | Common, 8 | **Spearhead:** at the Line Tip, the first successful strike of each encounter scores **×2**. Lv: +×0.25. | [Self-position] |
| **Jellyfish** | Common, 7 | **Stinging Trail:** every creature **downstream** of it, until the next Predator, gains **+1 Point** per successful strike. Lv: +1 per two levels. | [Aura] |
| **Sea Bass** | Uncommon, 13 | **Closing In:** once the creature's Resistance is half gone, strikes score **×1.5**, or **×2** if Sea Bass is the Line Tip. | [Self-position] |
| **Lionfish** | Rare, 22 | **Devour:** when placed, it eats one neighbour (your choice). That creature leaves the rig. Lionfish keeps its sale value and gains **+×0.25 per level** the eaten creature had, on every strike. | [Rule-bender] [Growth] |

### Anchored — structure and foundations

| Creature | Rarity, base value | Ability | Category |
| --- | --- | --- | --- |
| **Acorn Barnacle** | Common, 5 | **Hull Fouling:** both neighbours **act one level higher**. It does nothing for itself. | [Aura] [Rule-bender] |
| **Sea Anemone** | Uncommon, 11 | **Host:** neighbouring Schooling or Elusive creatures gain **+3 Points** per successful strike and **+3 sale value**. | [Aura] |
| **Sea Sponge** | Uncommon, 10 | **Filter Feeder:** creatures **downstream**, until the next Anchored, gain **+2 sale value**. Lv: +1 per level. | [Aura] |
| **Peacock Worm** | Rare, 20 | **Bedrock:** at the Rod End, every other creature gains **+1 Point per Anchored creature** in the rig on successful strikes. Elsewhere it does nothing. | [Self-position] [Aura] |

### Armored — dependability and resilience

| Creature | Rarity, base value | Ability | Category |
| --- | --- | --- | --- |
| **Mussel** | Common, 6 | **Cluster:** non-critical hits gain **+3 Points**, **+2 more per neighbouring Armored**. | [Self-position] |
| **Sea Urchin** | Common, 7 | **Spine Wall:** the first Miss of each encounter is protected (no attempt used). **+1 protected Miss** per two Armored creatures in its chain. | [Chain] |
| **Cleaner Shrimp** | Uncommon, 10 | **Cleaning Station:** each time you land any creature, both neighbours permanently gain **+1 sale value** (Lv: +1 per two levels). | [Aura] [Growth] |
| **Clinging Crab** | Uncommon, 12 | **Sure Grip:** the first non-critical hit each encounter uses the top accuracy base. **Every** non-critical hit does if the Crab is next to an Anchored creature. | [Self-position] |
| **Spiny Lobster** | Rare, 22 | **Bulwark:** **+1 attempt** each encounter, and each neighbour grants **+1 protected Miss**. | [Aura] |

### Elusive — finesse and mastery

| Creature | Rarity, base value | Ability | Category |
| --- | --- | --- | --- |
| **Flounder** | Common, 8 | **Camouflage:** counts as the tag of its **upstream** neighbour, and widens the critical core **+15%**. | [Rule-bender] [Self-position] |
| **Small Octopus** | Uncommon, 10 | **Mimic:** copies the ability of the creature **immediately downstream**, at the Octopus's own level. | [Rule-bender] [Self-position] |
| **Tidepool Eel** | Uncommon, 12 | **Narrow Escape:** the strike on your final attempt scores **×2**, or **×3** if the Eel is the Line Tip. | [Self-position] |
| **Cuttlefish** | Uncommon, 14 | **Hypnotic Display:** critical hits score **×1.5**. Each neighbouring Elusive widens the critical core **+10%**. | [Aura] |
| **Moonlit Ray** | Rare, 20 | **Graceful Glide:** widens the zone **25%**. Creatures **downstream** of the Ray gain **+2 Points** on any hit. | [Aura] |
| **Squid** | Rare, 20 | **Ink Cloud:** the fish moves **25% slower** inside the zone. After a critical hit, the next strike's zone is **twice as wide**. | [Independent] |

### Apex — run-defining

| Creature | Rarity, base value | Ability | Category |
| --- | --- | --- | --- |
| **Stormjaw Tuna** (Predator) | Legendary, 55 | **Frenzy:** within an encounter, each consecutive successful strike adds **+×0.5** (×1.5, ×2, ×2.5…). A Miss resets it. | [Growth] |
| **Harbor Leviathan** (Predator) | Legendary, 70 | **Leviathan's Wake:** **every** creature in the rig acts **one level higher**. | [Aura] [Rule-bender] |

**Position count:** 21 of 25 abilities depend on position, adjacency, chains or direction. Today it is 7.
- **Independent:** Cod and Squid work anywhere, so a fresh rig still has anchors that need no setup.
- **Global:** the two Apex creatures act on the whole rig or encounter.

## 6. New species (need art)

### Trophies (vanilla)

| Creature | Tag | Rarity | Base value |
| --- | --- | --- | --- |
| Silver Herring Shoal | Schooling | Uncommon | 45 |
| Horseshoe Crab | Armored | Uncommon | 50 |
| Giant Clam | Anchored | Rare | 75 |
| Ocean Sunfish | Elusive | Rare | 80 |
| Giant Grouper | Predator | Rare | 85 |

### Optional rule-benders that fill gaps

Schooling has no Uncommon or Rare today.

| Creature | Tag, rarity | Ability |
| --- | --- | --- |
| **Remora** | Schooling, Uncommon | **Hitchhiker:** gains the Points ability of an adjacent Predator, as if it were its own. |
| **Lanternfish** | Schooling, Rare | **Glow:** creatures within **two positions** count as Schooling. |

## 7. Synergies this creates (examples of "broken" runs)

- **The Shoal:**
  - **Pieces:** Lanternfish turns a whole section Schooling. Sardine's Bait Ball then counts every one of them, and Mackerel gives the chain value.
  - **Result:** a long chain multiplies both Points and value.
- **Level Engine:**
  - **Pieces:** Harbor Leviathan, plus Acorn Barnacles beside your best scalers (Sardine, Glass Minnow, Mackerel, Sea Sponge), plus duplicate-species nodes on the map.
  - **Result:** levels compound into huge numbers.
- **Mimic Line:**
  - **Pieces:** Small Octopus copying Peacock Worm's Bedrock or Moonlit Ray's Glide. Under the Line-order rule, Octopus placed just upstream of a ×2 Garfish doubles the Tip.
  - **Result:** one great ability, used twice.
- **Trophy Wall:**
  - **Pieces:** Sea Sponge at the front, Trophies downstream, Cleaner Shrimp between two Trophies, Mackerel chain on a Schooling Trophy.
  - **Result:** the rig barely lands anything, but the haul is enormous.
- **Glass Cannon Tip:**
  - **Pieces:** Jellyfish trail and Moonlit Ray feeding Points downstream, Sea Bass or Tidepool Eel at the Tip multiplying it all, Stormjaw Tuna Frenzy on top.
  - **Result:** one-strike landings.
- **Fortress:**
  - **Pieces:** Spiny Lobster flanked by Sea Urchin and Mussel in an Armored chain, Clinging Crab beside an Anchored.
  - **Result:** almost never fails, with modest numbers. The safe path to the deep, high-value depths.
- **Devour Snowball:**
  - **Pieces:** Lionfish eats a levelled Sardine and grows a permanent multiplier, leaving its old neighbours with new adjacencies.
  - **Result:** a rig that reshapes itself.

**Black Market:** "counts as" effects should **not** count for contracts, so contracts stay a real goal. If you prefer the chaos, letting them count is an easy switch.

## 8. Making the Build phase feel good

- **Show the web:** while previewing a gap, draw aura arrows and chain brackets, and float green and red deltas on every affected card (Backpack Battles' stars).
- **Card icons:** small reach markers on each card (← → ↔, Rod, Tip, chain) so the shape of an ability is readable without text.
- **Sparks:** when a placement completes a chain or an aura, play a short spark and sound on the linked cards. Placement should feel like a combo, not bookkeeping.
- **Recommended gap:** leave it unmarked. Discovering the best spot is the fun.
- **Hook equipment:** the Hook shapes Build, which opens equipment such as "once per biome, swap two neighbours" or "your first placement each biome acts one level higher".

## 9. Effort (what the current code supports)

| Already supported (data only) | Needs new rules handlers |
| --- | --- |
| Flat Points and multipliers with accuracy conditions | Line-order resolution (2.1) |
| Attempts and protected Misses | Depth-stamped catch value (2.2) and Trophy pool / High-value nodes (2.3) |
| Value bonuses to self, neighbours, before/after, chains | "Acts one level higher" auras (Barnacle, Leviathan) |
| Zone, critical-core width and slowing | Copy (Octopus), "counts as" (Flounder, Lanternfish), Hitchhiker (Remora) |
| Line Tip, center, neighbour and chain conditions | Growth (Sardine, Cleaner Shrimp, Stormjaw Frenzy) |
| — | Devour / removal on placement (Lionfish) |

**Suggested order:**
1. **Value economy:** depth value, Trophies and the revised numbers.
2. **The Line:** Line-order resolution and auras.
3. **Rule-benders:** copy, counts-as and growth.
4. **Devour:** the removal rules need their own specification.

**Decisions needed:**
- Adopt Line order (2.1)?
- Trophies as the exception to "every species has an ability" (2.3)?
- Do "counts as" effects count for Black Market contracts?
- The removal rules for Devour.
- Depth factor numbers.

## Sources

- [LocalThunk — Guidelines for Joker design (r/balatro)](https://lr.sudovanilla.org/r/balatro/comments/1czo9g0/guidelines_for_joker_design)
- [Destructoid — How to order Jokers in Balatro](https://www.destructoid.com/how-to-order-jokers-in-balatro/)
- [games.gg — Blueprint / Brainstorm copy guide](https://games.gg/ur/balatro/guides/balatro-blueprint-brainstorm-joker-copy-combo-guide/)
- [Indie Hell Zone — Luck be a Landlord](https://indiehellzone.com/2021/03/01/luck-be-a-landlord)
- [Trampoline Tales — Making rules and breaking rules](https://blog.trampolinetales.com/making-rules-and-breaking-rules/)
- [PC Gamer — Backpack Battles](https://pcgamer.com/games/arrange-your-items-to-optimize-your-fights-in-asynchronous-autobattler-backpack-battles)
- [Casual Game Guides — Backpack Battles positioning](https://casualgameguides.com/walkthroughs/backpack-battles/backpack-layout-item-positioning)
- [BazaarDB — Water Wheel](https://bazaardb.gg/card/csht3nbd63zaed2ayhb15vgc6/Water-Wheel)
- [Super Auto Pets wiki — Strategies](https://superautopets.wiki.gg/wiki/List_of_Strategies)
- [The Escapist — Roguelite items and power scale](https://www.escapistmagazine.com/roguelites-items-power-scale-game-development-vampire-survivors/)
- [PC Gamer — Reaching the DPS singularity in Vampire Survivors](https://www.pcgamer.com/great-moments-in-pc-gaming-reaching-the-dps-singularity-in-vampire-survivors)
- [Game Developer — Road to the IGF: Slay the Spire](https://www.gamedeveloper.com/disciplines/road-to-the-igf-mega-crit-games-i-slay-the-spire-i-)
- [GDC — Slay the Spire: Metrics Driven Design and Balance](https://gdconf.com/news/learn-slay-spires-successful-metrics-driven-approach-game-balancing-gdc-2019)
