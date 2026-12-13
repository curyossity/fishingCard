# Deepwater — Branching Descent System

Decided 1 December 2026. The Branching Descent System is the first phase of the encounter loop.

The core loop is **NAVIGATE → LAND → BUILD / UPGRADE**. The path determines the opportunity, the Landing Challenge tests the player's skill and rig strength, and rig building prepares the player for future encounters.

## Overview

Each biome contains a branching underwater map. The player influences upcoming encounters through route selection, without directly choosing which creature to face. The map is read top to bottom: the biome's start is at the top and its end is at the bottom, so choosing the next node is descending.

## Core mechanics

- **Length:** each biome requires at least 10 encounters before reaching its end. Every route from the top of the map to the bottom passes through at least 10 encounter nodes.
- **Choices per depth:** at each depth the player chooses between 1 and 3 connected encounters; most depths offer 2 or 3.
- **First depth:** every biome map begins with tag encounters only. The first choice is always between tags (Schooling, Predator, Anchored, Armored or Elusive), different ones where the biome has enough tags. This was decided on 4 December 2026.
- **Guarantees:** each encounter node guarantees a specific characteristic, while the exact creature stays unknown until the node is chosen.
- **Routes:** choosing a node determines which encounters become accessible next. The player cannot backtrack or switch to a disconnected path.
- **After each encounter:** once the encounter is resolved (the creature is placed or upgraded), the player returns to the map and continues descending.
- **Failure:** losing a Landing Challenge ends the expedition as before; the full accumulated haul is paid.

## Encounter types

| Type | Guarantee | Notes |
| --- | --- | --- |
| Tag | A creature with a specific tag (Schooling, Predator, Anchored, Armored or Elusive) | Rarity is rolled and falls back to the nearest available tier, ties toward the lower tier. |
| Rarity | A creature of a specific rarity | Falls back to the nearest available tier if none of that rarity is eligible. |
| Duplicate species | A species already in the rig, so landing it upgrades that creature | If no rig species is available in the biome when the node is chosen, an unknown creature appears instead and the player is told. |
| New species | A species not yet in the rig, so landing it expands the rig | If every eligible species is already in the rig, an unknown creature appears instead and the player is told. |
| High-value (Big Haul) | One of the biome's Trophies (`BiomeDefinition.trophyCreatures`): no ability, worth far more than others of its rarity, and exactly as hard to land as an ordinary creature at that depth. Never an ordinary creature with an ability; a biome without an eligible Trophy fails the node rather than falling back. Trophies never appear on any other node. | |
| Unknown | Any eligible biome creature | Rarity is rolled as usual. |
| Apex | The biome's Apex creature | One optional Apex node near the end of each biome map. Its Landing Resistance is higher than a normal creature at that depth (tunable multiplier). |
| Treasure | Not yet designed | The type exists in the design and data, but treasure nodes are not placed on maps until their reward is designed. |

Normal creatures are eligible throughout their biome; unlock requirements are preserved and Apex creatures appear only on the Apex node. A node never grants a creature without its Landing Challenge. The exact encounter types and their distribution will be refined later; the current weights are tunable placeholders.

## Map generation

- **Templates:** each biome has several handcrafted map templates with different layouts. A template is chosen at random when entering the biome.
- **Assigning types:** encounter types are assigned to the template's nodes at random, by tunable weights. The first depth is the exception: its nodes are always tag encounters. The Apex node's position is authored in the template.
- **Fixed guarantees:** all guarantees are revealed when the map is generated and stay fixed, so the player can plan ahead.
- **Shape:** maps use asymmetrical branching, irregular node positions and varied convergence points.
- **Layers:** environmental artwork, encounter nodes and path connections are separate layers.

## Equipped Reel

The Reel is the equipment category that shapes Navigate ([Equipment Passive Rules](Equipment%20Passive%20Rules.md)). Its effects are frozen into the expedition's descent tuning when the expedition starts and apply to every biome's map; they never choose a creature or remove a node's Landing Challenge.

| Reel | Price | Effect |
| --- | --- | --- |
| Tideglass Reel | 300 Gold | No Unknown nodes are placed; the other kinds share their weight. A node that cannot keep its promise (an Upgrade or New species node with no eligible species) still falls back to an unknown creature. |
| Clockwork Reel | 450 Gold | Upgrade (duplicate species) nodes are weighted twice, so they appear about twice as often. |
| Pearlwind Reel | 650 Gold | Nodes that do not fix a rarity (Tag, New species, Unknown and fallbacks) roll Common 45%, Uncommon 35%, Rare 17%, Legendary 3% instead of 60 / 28 / 10 / 2. Rarity nodes keep their own guarantee table. Resistance does not depend on rarity, so rarer creatures are no harder to land. |

## Biome end

Reaching the bottom of a biome's map leads directly to the next biome's map. There is no separate transition encounter. When the current biome has no next biome (today only Coastal Waters exists), reaching the bottom ends the expedition successfully and pays the haul, the same ending as surfacing.

**How the successful ending is presented** (decided 4 December 2026): it plays on the Landing machine, with no separate results page.
1. **Stamp:** the creature frame clears, and a NEW BIOME UNLOCKED stamp lands in the LANDED/ESCAPED stamp style, in deep sea blue. The header names the completed biome ("COASTAL WATERS COMPLETE").
2. **Cash-out:** the haul cashes out creature by creature into HAUL PAID, then the Black Market bonus is added, exactly as when a creature escapes. The header then reads EXPEDITION OVER.
3. **Return:** Return to Harbor appears.

The stamp is presentation only: no unlock system exists yet, and Coastal Waters is the only biome.

## Presentation and navigation

The map is presented as an immersive, vertical pixel-art underwater environment, with distinct scenery and atmosphere for each biome. The default view shows about 3–4 upcoming depths; the player can scroll through the whole biome to inspect future routes and plan the descent.

The exact visuals will be decided later. The current implementation uses a mockup presentation: a vertical, scrollable map with node markers, their guarantees, path lines, the current position and the reachable nodes highlighted.

## Harbor

From the shop, Space opens the Black Market; Set Sail starts the expedition on the first biome's map.

## Tuning (editable data)

- Encounter type weights, rarity guarantee weights, the rarity roll for non-rarity nodes and the Pearlwind Reel's rarer roll.
- The Apex Resistance multiplier.
- The minimum encounter count per biome (10), checked against every template.

## Open decisions

- Treasure node rewards.
- Final encounter type distribution and rarity weights.
- Final map artwork and presentation per biome.
