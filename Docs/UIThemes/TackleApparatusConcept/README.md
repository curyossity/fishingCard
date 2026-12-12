# Tackle Apparatus concept

6 November 2026. The user approved the Tackle Apparatus Landing and Rig Placement concepts' visual direction and requested a reusable UI asset library for Unity. This approves the art direction for continued design work, not implementation or provisional mechanics. The Coastal Print direction remains rejected. Existing game code and runtime artwork assets are unchanged.

The [reusable UI kit](AssetLibrary/README.md) separates shared and phase-specific artwork, composed Penpot components, live labels, fonts and sprite metadata. Its working screen reference is the original **1920 × 1080**, with initial sprite dimensions restored. Higher-resolution work is deferred at the user's request. Source files are preserved for a possible later change. The original concept screens below remain preserved. The containing Penpot file still has its earlier Coastal Print name; each concept is on its own page.

## Reference study

The actual official gameplay screenshots were downloaded and visually inspected before composition. These observations are art-direction interpretations:

- [Balatro](https://store.steampowered.com/app/2379780/Balatro/): tactile cards, distinct silhouettes, concentrated score information and strong readable type.
- [Slots & Daggers](https://store.steampowered.com/app/3631290/Slots__Daggers/): the machine, lettering, sprites and surrounding props share one material language. Wear and lighting carry atmosphere.
- [Hull Rupture](https://store.steampowered.com/app/4358660/Hull_Rupture/): confident pixel clusters, detailed surroundings and functional frames integrated into the world.
- [Slotbound](https://store.steampowered.com/app/4459590/Slotbound/): coherent pixel treatment across symbols, illustrated pieces and surrounding controls.

The resulting direction uses dark maritime enamel, aged ivory, brass clips, pixel fish, chipped paint and warm peripheral light. It is a 2D illustrated apparatus, not an explorable environment. No third-party game art is placed in Penpot; the downloaded screenshots were research inputs only.

## Landing Challenge screen

[Open Landing in Penpot](https://design.penpot.app/?screen=workspace&team-id=9e056cfe-f83f-81f8-8008-cc4e858053b7&file-id=3681d377-bc58-8110-8008-e7a38adc2112&page-id=38e9e9ec-a6d5-8050-8008-e7a8487ae841).

Page: **03 - Tackle Apparatus - Landing**. Board: `38e9e9ec-a6d5-8050-8008-e7a8d44eb2db`. [Finished preview](Landing.png), 1920 × 1080.

The cabinet holds the rig, sale values, haul counter, materials, props and lighting. Its centre shows a Garfish portrait, Landing Points against Resistance, point progress, a horizontal timing track, remaining-attempt lamps, rig contribution, last-strike feedback and one Strike action. Motion arrows distinguish the moving fish from the moving zone. This screen has no game title. Catch/Bait choice follows successful landing and is not offered here; the encountered Garfish is not attached and does not supply its own landing bonus.

The depicted state uses 36 / 80 points, two remaining attempts from an illustrative four, Good = 12 accuracy + 6 rig, and Space input. These remain prototype choices. The +6 example refers to the existing rig and the GDD's provisional Mackerel Schooling concept; exact creature tags, values, movement, ability content and controls still require design review. Haul remains 12 and Bait remains zero. The concept grants no rearrangement, Release or voluntary surfacing control.

[LandingArtPlate.png](LandingArtPlate.png) was produced by editing an earlier Tackle Apparatus art plate (not retained) through the built-in image generation tool, with the four public screenshots above as visual references, using the preserved [landing prompt](LandingGenerationPrompt.txt). Labels, scoring segments and motion arrows are native Penpot elements. The raster art is a concept reference rather than individually editable production sprites or a validated pixel grid.

Validation: the exported landing screen was visually inspected for label fit and score readability. All 106 descendants remain inside the gameplay frame. Native labels contain no game title, capacity, overload or Surface. No gameplay code, Unity asset, scene or prefab changed.

## Rig Placement screen

[Open Rig Placement in Penpot](https://design.penpot.app/?screen=workspace&team-id=9e056cfe-f83f-81f8-8008-cc4e858053b7&file-id=3681d377-bc58-8110-8008-e7a38adc2112&page-id=38e9e9ec-a6d5-8050-8008-e7af29ab88cf).

Page: **04 - Tackle Apparatus - Rig Placement**. Board: `38e9e9ec-a6d5-8050-8008-e7afbca1154a`. [Finished preview](RigPlacement.png), 1920 × 1080.

This is the Build phase after successfully landing Garfish. The existing rig remains Sardine → Mackerel → Glass Minnow. The new Garfish is pending, with Catch explicitly selected for this illustrated state; the screen does not establish an automatic default. Bait is available and displays zero sale value. The insertion rail repeats the committed order horizontally and offers four gap controls: before the first creature, between each pair, and after the last. The after-Minnow target is selected. These are insertion gaps, not empty card slots or a maximum rig size. Existing creatures have no rearrangement handles.

Current haul stays 12; the separate haul preview shows 12 → 20 using an illustrative Garfish Catch value of 8. Confirmation commits both the selected role and insertion position, recalculates effects, then continues automatically. The pending Garfish contributes nothing before commitment. The permanent-placement wording concerns manual rearrangement within the current expedition: all attachments still clear at expedition end under the GDD. No Surface, Release or timing challenge appears here.

The Garfish value, tags, final Catch/Bait effects and preview/confirmation interaction details remain design work. This composition does not invent ability text for the pending creature. Final role selection needs the approved ability descriptions and resulting synergy feedback once those are specified; the visible role panels currently communicate selection and sale value only.

[RigPlacementArtPlate.png](RigPlacementArtPlate.png) was produced by editing the approved landing plate through the built-in image generation tool with the preserved [placement prompt](RigPlacementGenerationPrompt.txt). Native Penpot labels and plus markers remain editable; fish, frames and props belong to the raster concept plate. The Landing page is preserved.

Validation: the final export was visually inspected for style consistency, role-selection clarity, four insertion targets, preserved order, text fit and correct current-versus-preview haul. All 103 descendants fit inside the 1920 × 1080 board. Native labels contain no game title, landing score, Resistance, capacity, overload or Surface. This is a static concept, with no game implementation, scene, prefab or production-artwork changes.
