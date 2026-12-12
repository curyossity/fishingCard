# Combo bubbles: sound options

12 December 2026. While a big strike keeps the Landing timing tank full (at least a third of the creature's Resistance
delivered), bubbles stream up out of the tank (`LandingTankBubbles`). This audition gives that moment a sound, the way a
strong scoring combo is heard as well as seen.

The user chose **C: Rising glugs**. It is installed as the `BubbleStream` cue by `Tools/Audio/build_landing_revision_audio.py`
and played by `LandingBubbleStreamAudio`.

| Option | Character | Local listening model (Earshot describe) |
| --- | --- | --- |
| A: Boiling tank | Dense bubbling and pops over a low pressure rumble | "bubbles underwater" z 3.9, a faint "boiling" reading |
| B: Charged fizz | Fine high fizz with a faint electric sparkle | Read mostly as chimes or rain (z 2.9), weakly as bubbles |
| **C: Rising glugs** (chosen) | Fewer, bigger, deeper bubbles over a low hum | "bubbles underwater" z 4.4, "a bubble pop" z 3.3 |

`audition/X.wav` is the seamless 3.7 s loop. `audition/X - in a strike.wav` is the same loop as it was proposed in a strike:
silent until the tank fills, swelling to full, then a 0.25 s fade at the drain. That preview used a 12 dB swell; the game uses
6 dB so the start of the stream stays audible under the music.

## Source and processing

Each option was made with Earshot's free local `make` tool (recipes over its catalogue parts, rendered from models learned from
public-domain recordings and code; no hosted service, upload or API key). The recipes, as rendered:

- **A**: `bubble/rise` scattered 14/s (pitch ±4 st, gain ±5 dB, -4 dB); `pop/bubble` scattered 18/s (±5 st, ±6 dB, -9 dB, highpass
  300 Hz); brown noise lowpassed at 160 Hz (-20 dB). Room space, ambience kind, 4 s.
- **B**: `drip/tiny` +7 st scattered 40/s (±6 st, ±8 dB, -10 dB); `pop/bubble` +3 st scattered 10/s (-8 dB); white noise
  band-passed 4-9 kHz (-30 dB); brown noise lowpassed at 120 Hz (-24 dB). Room space, ambience kind, 4 s.
- **C**: `bubble/rise` -5 st scattered 7/s (±3 st, ±4 dB, -3 dB); `drip/bloop` -3 st scattered 6/s (±4 st, ±5 dB, -8 dB); a 55 Hz
  sine (-24 dB); brown noise lowpassed at 200 Hz (-22 dB). Room space, ambience kind, 4 s.

The installed take is option C, mixed to mono, peak-normalized to the bank's 0.639 and written as 48 kHz PCM 16; its loop seam
is kept. Its cue gain puts its full level about 10 dB (RMS) under a rig ram's contact.

Checks run: signal measurements and model readings above, and the project's audio asset and live schedule checks
(`DeepwaterAudioChecks`). No human has listened to it in the game yet.
