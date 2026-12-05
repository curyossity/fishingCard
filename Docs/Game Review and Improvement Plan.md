# Deepwater — Game Review and Improvement Plan

**Status:** review and proposals, 5 December 2026. Nothing here is implemented or approved GDD content. It complements the [Creature Roster Revision Proposal](Creature%20Roster%20Revision%20Proposal.md), which covers abilities, values and the Build phase; this document covers the rest of the game.

**"Addictive" here** means the healthy "one more run" pull of Balatro, Slay the Spire and Hades: mastery, variety, collection and visible progress. It does not mean timers, fear of missing out or paid randomness.

## 1. Verdict

**What already works:**
- **Presentation:** the tactile machine, the painted walrus shop and the Black Market back room.
- **Landing:** a strike that feels physical, with score rush, rams, damage slam and a draining Resistance bar.
- **Map:** routes with fixed guarantees.
- **Contracts:** Black Market contracts give each run a goal.
- **No feel-bad losses:** the full haul is always paid. There are no "you lost everything" moments.

**Where the fun leaks:**

| Leak | Why it matters |
| --- | --- |
| **Landing repeats** | Every encounter is the same task: four timing presses at a random pattern, around 12 times a biome, with no decision inside it. This is the biggest repetition risk. DREDGE's critics make the same point: angling feels the same at hour one and hour ten. |
| **Few decisions per run** | The run has roughly 12 route choices and some placements. Everything else is execution. Balatro and Slay the Spire ask for a decision every few seconds. |
| **Power has no outlet** | Once a rig can land everything, extra power does nothing. Balatro rewards overshoot with fire and bigger numbers; Deepwater stops at the Resistance target. |
| **Little to chase** | Meta-progression is Gold for equipment plus contracts. There is nothing to collect, no records, no ladder after a win. |
| **No risk choices** | Losing always pays the full haul, so dying costs only the future. The player rarely chooses to take a risk for a reward. |

## 2. Landing: make each encounter different and make power visible

### 2.1 Trophy size from overkill (highest-impact single idea)

Landing Points beyond the creature's Resistance become its **size**: `Size bonus = overkill ÷ Resistance`.
- **Value:** the creature's catch value is multiplied by `1 + 0.5 × size bonus`, capped at ×3 so it stays readable.
- **Card:** the card shows the size in cm, plus a "record" badge when it beats your best for that species.
- **Why:** a powerful rig now earns more, not just faster wins. That gives broken runs a reward, the way Balatro's oversized scores do. It also fits the fishing fantasy: "a 2-metre Garfish!"
- **Presentation:** while the strike total passes Resistance, the tank overflows and the number catches fire, the payoff for a big hit.
- **Rules check:** this uses points the GDD already computes and changes no failure rule.

### 2.2 Creature behaviour by tag

Today the movement pattern is uniformly random. Each tag (and later each species) should give the fight a recognisable personality, telegraphed so the player learns it:

| Tag | Behaviour on the track |
| --- | --- |
| Schooling | Two or three small fish markers. A strike scores the best one in the zone; the rest scatter. |
| Predator | Lunges in telegraphed bursts toward the zone's edge, with big rewards for catching the lunge. |
| Anchored | Tugs back: the zone drifts slowly away between strikes. |
| Armored | Slow and steady, but the first hit is half-blocked ("plate"); later hits score normally. |
| Elusive | Darts and briefly fades. Crits are worth more against it. |

This adds variety without touching the "speed and zone size are not the main escalation" rule.

### 2.3 Apex fights in phases

At 66% and 33% of Resistance the Apex changes pattern, the machine shudders and the music shifts. It's the boss moment the run builds toward, like Slay the Spire's act bosses.

### 2.4 Tension on the last attempt

On the final attempt:
- **Sound:** the music drops to a heartbeat.
- **Light:** the lamp flickers, and the zone glows faintly.
- **Strike:** the strike gets a slightly longer hit-stop.

Near misses on the last attempt are what players remember.

### 2.5 Lures: small decisions during the fight

The GDD leaves Techniques open. A minimal, Balatro-tarot-style design:
- **Slots:** carry up to **3 lure cards**, found on map nodes or bought in the Harbor.
- **Use:** play one before any strike. It's consumed.
- **Effects:** "Chum: next strike's zone ×2", "Spinner: repeat your last strike's points", "Net: your next Miss is protected", "Glowbait: reveal the critical core for one strike".
- **Why:** this gives the fight a choice ("do I spend my Net now?") without adding a turn system or mandatory card play.

## 3. Navigate: more node types, visible danger

The map is the run's main choice point, so give it more to choose between:

| Node | What it offers |
| --- | --- |
| **Elite ("Monster")** | About 1.5× Resistance. Lands a guaranteed Rare and a lure or relic. The risk the player chooses. |
| **Treasure** | A lure or a small relic (a permanent passive for this expedition). Fills the existing undesigned Treasure type. |
| **Tackle Bench** | Swap two neighbouring rig creatures, or upgrade one. A rare chance to fix the line. |
| **Event** | A short illustrated choice with risk, such as "a strange light below: dive toward it?" |
| **High value** | Draws Trophy creatures (see the creature proposal). |

**Danger on the map:** each node shows its Resistance band as pips. Deeper rows get darker, the lamp's reach shrinks, and a sonar ping reveals rows as you descend.

**Aberrant creatures:** about 3–4% of catches arrive as a mutated variant (DREDGE's aberrations: worth roughly four times as much and counted in its encyclopedia). Give them ×3 value, a twisted look (tint or palette shift) and their own journal entry. They are a collecting hook and a "did you see that?!" moment.

## 4. Build: see the creature proposal

The Line resolving from Rod to Tip, neighbour auras, chains, copy effects and Trophies turn placement into the central decision. Presentation matters as much as rules:
- **Aura lines:** draw them while previewing a gap.
- **Deltas:** float green and red changes on every affected card.
- **Spark:** play a spark and a chime when a chain or aura connects.

## 5. The run arc

- **Length:** aim for 20–30 minutes per biome, with a new player's first loss within 5–15 minutes.
- **Escalation:** depth raises both value (creature proposal, 2.2) and Resistance. The deeper rows of a biome should feel visibly richer and darker.
- **A run-start choice:** before setting sail, pick one of three starting creatures, or later one of several boats or captains. Slay the Spire's characters show how much replay a different starting point buys. It also means the first encounter already has a build question.
- **Biome-end cash-out (needs a GDD decision):** at the bottom of a biome, choose between surfacing (bank the haul plus a completion bonus) and diving on. Today the GDD rules out voluntary surfacing, and failure always pays the full haul, so continuing carries no risk. This is the strongest available push-your-luck lever if you want one. A softer version: the completion bonus is paid only on surfacing.

## 6. Meta-progression: things to chase

Mega Crit's view (Slay the Spire) is that meta-progression should add **variety, not raw power**, because permanent stat boosts hollow out runs. Plan unlocks accordingly:

| System | What it adds | Inspiration |
| --- | --- | --- |
| **Bestiary** | Silhouettes of every creature until caught; size records; aberrant variants; the biggest catch shown on a trophy wall in the Harbor that the walrus comments on. | DREDGE's encyclopedia, collection games |
| **Unlocks by milestone** | New creatures, contracts, lures and equipment enter the pool through feats ("land a Legendary", "a 10-creature rig"), not only through Gold. | Balatro and Slay the Spire unlocks |
| **"Tides" difficulty ladder** | After the first full clear, stackable modifiers (+Resistance, fewer attempts, harsher contracts), each raising the payout. | Slay the Spire's Ascension, Hades' Heat (Supergiant credits Ascension as its inspiration) |
| **Daily Tide** | One shared map seed per day with a haul leaderboard. | Daily runs in Slay the Spire, Balatro challenges |
| **Run highlights** | The ending on the machine stamps records broken: "NEW RECORD: 214 cm Garfish", "Best strike: 1,240". | Balatro's end-of-run stats |
| **Harbor that grows** | The shop gains shelves, the walrus new lines, the Harbor new rooms as you progress. | Hades' House of Hades |

## 7. Game feel, by phase

**Landing:**
- **Rising tally:** each rig ram raises the pitch of the tally sound. Balatro's scoring chirps accelerate as each card and Joker steps in, and its creator credits the small sounds and jiggles for its feel.
- **Hit-stop on crits:** 60–90 ms, with a brief white rim on the fish.
- **Line tension:** draw a line from the rod to the fish that tightens, vibrates and creaks when a big hit lands.
- **Overkill fire:** the number catches fire and the tank overflows when a strike passes Resistance (2.1).
- **Momentum meter:** consecutive successful strikes grow a small combo light, which also feeds Stormjaw Tuna's Frenzy.

**Build:**
- **Card weight:** the new card is pulled along the line on its hook, then clicks into place.
- **Linking sounds:** connecting auras chime, rising as more links form.

**Navigate:**
- **Descent:** the camera sinks as you descend, light fades and the ambience shifts.
- **Choosing a node:** a soft sonar ping.

**Harbor:**
- **Walrus:** reacts to purchases (a nod), big hauls (a grin) and records (a whistle).
- **Sounds:** coins clink into a jar.

**Accessibility:** everything new respects reduced motion and the sound toggle, like the current presentation.

## 8. Priority plan

| # | Change | Impact | Effort | GDD change? |
| --- | --- | --- | --- | --- |
| 1 | **Line order + neighbour auras + revised roster** (creature proposal) | Very high: fixes dull placement, enables broken runs | High | Yes (score formula) |
| 2 | **Trophy size from overkill** | Very high: rewards power, adds records | Medium | No (new rule) |
| 3 | **Depth-scaled value + Trophies** (creature proposal) | High: makes diving deeper exciting | Medium | Yes (Trophy exception) |
| 4 | **Tag behaviours on the track** | High: fixes Landing repetition | Medium | No |
| 5 | **Elite, Treasure, Bench and Event nodes** | High: more decisions per run | Medium–high | Fills open decisions |
| 6 | **Bestiary with records and aberrant variants** | High: long-term chase | Medium | No |
| 7 | **Lures (Technique redesign)** | Medium–high: decisions inside Landing | Medium | Fills an open decision |
| 8 | **Juice pass** (rising pitch, hit-stop, line tension, overkill fire) | Medium–high: feel | Low–medium | No |
| 9 | **"Tides" ladder + Daily Tide** | Medium: long-term retention | Medium | No |
| 10 | **Run-start creature choice, biome-end cash-out** | Medium: replay and risk | Low / medium | Cash-out conflicts with the no-surfacing rule |

**Suggested first slice:**
1. **Points and value:** items 2 and 8, the overkill size with its fire and the rising-pitch tally. They are cheap, entirely about how points feel, and make the current game more fun immediately.
2. **The rig:** item 1, the core rework of the rig.
3. **Variety:** item 4, so encounters stop feeling the same.

## 9. Decisions for you

1. **Line order:** adopt Line-order scoring? (creature proposal 2.1)
2. **Trophies:** make vanilla Trophy creatures the exception to "every species has an ability"?
3. **Overkill size:** adopt it? Cap at ×3?
4. **Push-your-luck:** do you want a real risk lever at biome end? It conflicts with the current no-surfacing rule.
5. **Lures:** should Techniques become a small consumable hand?
6. **Black Market:** should "counts as" effects count toward contracts?

## Sources

- [PC Gamer — DREDGE review](https://www.pcgamer.com/dredge-review/)
- [Gameranx — How to catch aberrant fish in DREDGE](https://gameranx.com/features/id/458521/article/dredge-how-to-catch-aberrant-fish-tips-tricks/)
- [Slant Magazine — DREDGE review](https://www.slantmagazine.com/games/dredge-review-stuck-in-the-shallow-end/)
- [Tom's Guide — Supergiant on Hades and roguelikes](https://www.tomsguide.com/features/hades-exclusive-interview-supergiant)
- [Mega Crit's design view on Ascension and meta-progression (design notes)](https://saschb2b.github.io/game-mechanics/games/slay-the-spire/ascension)
- [AV Club — Balatro hones the art of making numbers go up](https://www.avclub.com/balatro-hones-the-art-of-making-numbers-go-up)
- [GamesRadar — Balatro creator on its most satisfying features](https://www.gamesradar.com/games/roguelike/after-winning-big-at-the-game-awards-and-taking-hours-of-our-time-in-2024-balatro-creator-reveals-their-most-productive-night-resulted-in-one-of-the-games-most-satisfying-features)
- [PSU — Reward design from arcades to Balatro](https://www.psu.com/news/why-winning-feels-so-good-reward-design-from-arcades-to-balatro/)
- Further sources on synergy design are listed in the [Creature Roster Revision Proposal](Creature%20Roster%20Revision%20Proposal.md#sources).
