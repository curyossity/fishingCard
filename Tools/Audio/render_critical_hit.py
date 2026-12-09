"""Renders the critical-hit cue audition (Docs/Audio/critical-hit).

A critical strike currently has no sound of its own when it happens: the float plunks into the water and the brass CRITICAL
plate flips up under the ordinary Strike contact, and the critical is only heard later, as the "Perfect" accent on its final
x1.5 ram. Each candidate in audition/ (made locally with Earshot recipes) is placed on a real critical strike: Strike at time
zero with the candidate, the Strike card's ram (Good), the rig rams, the critical x1.5 ram (Perfect), the tiered payout and the
slam, using the installed runtime takes at their manifest gains and the game's score schedule. Candidates are level-matched to
LEVEL_UNDER_PERFECT dB below the Perfect accent's contact, so the reveal is clear without outshining the slam and payout.
Writes mono 48 kHz WAVs and a listening page; nothing under Assets changes.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Audio/render_critical_hit.py
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import render_landing_revision as base  # noqa: E402
import render_landing_round2 as round2  # noqa: E402

RATE = base.RATE
OUT = base.ROOT / "Docs/Audio/critical-hit"
AUDITION = OUT / "audition"
PHRASES = OUT / "phrases"
OPTIONS = {
    "A": "Bobber plunk: the float plunked hard into water, low weight under it, a glassy drip after.",
    "B": "Brass flip: a sprung latch clack as the plate flips up, a short metallic ring and a small spark.",
    "C": "Charged plunk: latch clack and plunk releasing a short damped electrical pulse.",
    "D": "Arcade crack: a sharp critical crack with a deep thump and a small water tail.",
}
LEVEL_UNDER_PERFECT = 1.5


def candidate(option):
    """The candidate at its audition level: its contact this many dB under the installed Perfect accent's contact."""
    audio = base.mono(AUDITION / f"Critical_{option}.wav")
    return audio * base.db(round2.hit_level(base.take("Perfect")) - LEVEL_UNDER_PERFECT - round2.hit_level(audio))


def critical_strike(option=None):
    """A critical strike: Strike (and the candidate) at zero, the Strike card's ram, three rig rams with the last the x1.5
    critical (Perfect), then the payout and the slam."""
    steps, payout = base.schedule["steps"], base.schedule["payout"]
    mix = base.Mix(base.schedule["duration"] + .3)
    mix.add(base.take("Strike"), 0)
    if option is not None:
        mix.add(candidate(option), 0)
    good = base.take("Good")
    mix.add(good, steps[0]["impact"] - round2.peak_index(good) / RATE)
    for i, step in enumerate(steps[1:]):
        mix.add(base.take("Travel", i), step["launch"])
        last = i == len(steps) - 2
        kind = "Perfect" if last else "Multiplier" if step["multiply"] else "Addition"
        audio = base.take(kind, i)
        pitch = 1.0 if last else 1 + i * .04
        mix.add(audio, step["impact"] - round2.peak_index(audio) / RATE / pitch, pitch)
    tier = ["PayoutSmall", "PayoutMedium", "PayoutBig"][base.schedule["tier"]]
    mix.add(base.take(tier), payout)
    slam = base.take("SlamImpact")
    mix.add(slam, payout - round2.peak_index(slam) / RATE)
    return mix


def write(buffer, path):
    peak = np.abs(buffer).max()
    if peak > .98:
        buffer = buffer * .98 / peak
    base.sf.write(path, buffer, RATE, subtype="PCM_16")


PAGE = """<!doctype html>
<meta charset="utf-8">
<title>Deepwater critical hit: sound options</title>
<style>
  body {{ background: #14181c; color: #e9dcb1; font: 15px system-ui, sans-serif; margin: 24px; max-width: 1100px; }}
  h1 {{ font-size: 20px; margin: 0 0 6px; }} h2 {{ font-size: 16px; margin: 26px 0 8px; }}
  p {{ color: #a9b0a8; }} .row {{ display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }}
  figure {{ margin: 0; background: #1c2226; border: 1px solid #343c42; padding: 10px; border-radius: 4px; }}
  figcaption {{ font-size: 13px; color: #cdbf95; margin-bottom: 6px; }} audio {{ width: 100%; }}
</style>
<h1>Critical hit: sound options</h1>
<p>Each phrase is a real critical strike: the strike (with the option, as the float plunks in and the CRITICAL plate flips up),
the Strike card's ram, two rig rams, the critical x1.5 ram (the existing "Perfect" accent), then the payout and the slam.
"Now" has no critical sound at the strike. Options are level-matched just under the Perfect accent and are not normalized, so keep
your volume fixed while comparing.</p>
<h2>In a critical strike</h2>
<div class="row">
  <figure><figcaption>Now (no critical sound at the strike)</figcaption><audio controls src="phrases/Critical-Now.wav"></audio></figure>
{phrases}
</div>
<h2>On their own</h2>
<div class="row">
{solos}
</div>
"""


def main():
    PHRASES.mkdir(parents=True, exist_ok=True)
    write(critical_strike().buffer, PHRASES / "Critical-Now.wav")
    phrases, solos = [], []
    for option, text in OPTIONS.items():
        write(critical_strike(option).buffer, PHRASES / f"Critical-{option}.wav")
        write(candidate(option), PHRASES / f"Solo-{option}.wav")
        phrases.append(f'  <figure><figcaption>{option}: {text}</figcaption><audio controls src="phrases/Critical-{option}.wav"></audio></figure>')
        solos.append(f'  <figure><figcaption>{option}</figcaption><audio controls src="phrases/Solo-{option}.wav"></audio></figure>')
    (OUT / "index.html").write_text(PAGE.format(phrases="\n".join(phrases), solos="\n".join(solos)), encoding="utf-8")
    print("wrote", OUT / "index.html")


if __name__ == "__main__":
    main()
