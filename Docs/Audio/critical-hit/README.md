# Critical hit sound

9 December 2026. A critical strike had no sound of its own when it happened. The float plunked into the water and the brass CRITICAL plate flipped up under the ordinary Strike contact; the critical was heard only later, as the "Perfect" accent on its final ×1.5 ram.

## Options

Four candidates were made locally with Earshot recipes (`recipes.json`), within the Charged Cabinet palette (contact, low support, small glassy or electrical accents; no bells or jingles). [index.html](index.html) plays each one in a real critical strike and on its own, rendered by `Tools/Audio/render_critical_hit.py`.

| Option | Idea |
| --- | --- |
| A, Bobber Plunk | The float plunked hard into water, low weight under it, a glassy drip after |
| B, Brass Flip | A sprung latch clack as the plate flips up, a short metallic ring and a small spark |
| C, Charged Plunk | Latch clack and plunk releasing a short damped electrical pulse |
| D, Arcade Crack | A sharp critical crack with a deep thump and a small water tail |

The user chose **A**.

## Installed cue

- **Cue:** `DeepwaterSoundCue.Critical`, bank file `Assets/Audio/Deepwater/Critical_1.wav` (0.40 s, mono 48 kHz PCM 16, sample peak 0.639), installed by `Tools/Audio/build_landing_revision_audio.py`.
- **Placement:** `LandingScoreRush` schedules it at time zero of a critical strike, with the Strike contact, exactly as auditioned. Its loudest moment is at 0.13 s, while the float is pulled under. Hits and misses do not play it.
- **Level:** Score bus, priority 70 (the slam, 60, wins any contest). Audited 1.5 dB under the Perfect accent's contact, so the slam and payout stay the strongest moments.
- **Behaviour:** like every score cue, it is frozen with the receipt, DSP-scheduled, silenced by the sound toggle and cancelled on interruption or phase exit.

## Checks

- Signal: all four candidates measured clean (no clipped samples, true peak −1 dBTP). Earshot's local listening model read A as a liquid bloop or an object plunging into water. These are model readings, not human listening.
- `DeepwaterAudioChecks` covers the cue's import, its bus and priority, and that it plays once, at time zero, on a critical strike only.
