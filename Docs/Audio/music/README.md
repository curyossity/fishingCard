# Background music

9 December 2026. Deepwater has no music (`Docs/Sound Style.md` rules it out). This page collects references and free, commercially usable sources. Nothing is downloaded or installed; every candidate still needs a human listen and a licence check on its own page.

## References (principles only)

- **Balatro** (card roguelike, music by LouisF / Luis Clemente): a few long, continuous loops with repetitive but slowly evolving motifs, so hours of play don't grate; the music never stops between screens. [Wikipedia](https://www.wikipedia.org/wiki/Balatro_(video_game)), [Ludomusicology 2025 paper on its easy-listening score](https://www.ludomusicology.org/ludo2025/ludo-2025-programme-and-schedule/easy-listening-and-the-musical-imagery-of-gambling-in-balatro-2024/).
- **Dredge** (fishing game in Unity, music by David Mason, also its audio lead): calm, sparse and melancholy with unease underneath; the world's sound does most of the work. [MobyGames credits](https://www.mobygames.com/game/201121/dredge/credits/), [soundtrack on SteamDB](https://steamdb.info/app/2198580).
- For Deepwater: one calm, warm theme for the Harbor and one sparse, low, slowly evolving loop for the expedition, both well under the Charged Cabinet cues. Deeper zones could thin or darken the same loop instead of switching tracks.

## Free sources

| Source | Licence | Credit | Notes |
| --- | --- | --- | --- |
| [Tallbeard "Abstraction" Music Loop Bundle](https://tallbeard.itch.io/music-loop-bundle) | CC0 since January 2024 ([devlog](https://tallbeard.itch.io/music-loop-bundle/devlog/672532/more-songs-better-license)) | Optional | 150+ seamless loops, name-your-price (0 is allowed). Best first stop. |
| [Scott Buckley library](https://www.scottbuckley.com.au/library/using-this-music/) | CC BY 4.0 | Required | Cinematic orchestral and ambient; e.g. [The Great Sea](https://scottbuckley.com.au/library/the-great-sea), [Undertow](https://www.scottbuckley.com.au/library/undertow). |
| [cynicmusic CC0 collection](https://opengameart.org/content/cc0-audio-uploader-cynicmusic) | CC0 per track (check each) | No | Includes [Mysterious Ambience (song21)](https://opengameart.org/content/mysterious-ambience-song21), piano textures and arpeggios. The [stitched seamless loop](https://opengameart.org/content/crystal-cave-mysterious-ambience-seamless-loop) is CC BY / GPL, not CC0. |
| OpenGameArt underwater tracks | CC0 (check each) | No | [Underwater Ambient Pad](https://opengameart.org/content/underwater-ambient-pad), [Aquaria](https://opengameart.org/content/aquaria), [Underwater Theme II](https://opengameart.org/content/underwater-theme-ii). [Eyes of the Ocean](https://opengameart.org/content/eyes-of-the-ocean) is CC BY 4.0 with two looping variations. |
| Komiku on Free Music Archive | CC0 | No | e.g. [A calm moment to remember before taking the dangerous road](https://freemusicarchive.org/music/Komiku/Helice_Awesome_Dance_Adventure_/a-calm-moment-to-remember-before-taking-the-dangerous-road). Some of Komiku's tracks have drawn YouTube claims. |
| [Pixabay Music](https://pixabay.com/service/license/) | Pixabay Content License | No | Allowed inside a game; some tracks are registered with Content ID, which matters for trailers and streams. |

Earshot can only make single instrument notes, pads and three short 15–23 s beds, so it is not a source for a soundtrack.

## Installed track

The user chose **"Troubadeck 28 Quaint Questions"** by Abstraction, from the CC0 Tallbeard bundle (`source/`, provenance and credit line in `Provenance.json`). It plays as one continuous loop under every screen: shop, Black Market, map, Landing and Build. It is installed by **Fishing Cards → Audio → Install Background Music** (`DeepwaterMusicSetup`) and checked by `DeepwaterMusicChecks`.

- Level: -14 dB on the Music mixer group, about -32 LUFS, roughly 7 LU under a Landing strike's phrase. The track is very bass-heavy (centroid 121 Hz), so listen for it masking the slam's low end.
- Behaviour: a 2 s fade-in when the session opens. The sound toggle pauses it at once, and it resumes where it stopped with a 0.5 s fade.
- Checks: measurements and live state checks only. No human has judged the level or fit in the game yet.
