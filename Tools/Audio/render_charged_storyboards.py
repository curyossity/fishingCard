"""Render whole Build phrases with the installed bank, preserving its mix."""
import json

from scipy import signal
import soundfile as sf

from render_sound_revision import ROOT, RATE, compose, db, meter

OUTPUT = ROOT / "Docs/Validation/ChargedCabinet"


def main():
    rows = json.loads((ROOT / "Assets/Audio/Deepwater/manifest.json").read_text(encoding="utf-8"))["cues"]
    selected = {name: next(row for row in rows if row["cue"] == name) for name in {row["cue"] for row in rows}}
    report = {}
    for name in ["BuildAndUpgrade"]:
        reference = json.loads((ROOT / "Docs/Validation/AudioDirection" / (name + ".json")).read_text(encoding="utf-8"))
        layers = []
        for event in reference["events"]:
            cue = selected[event["cue"]]
            audio, _ = sf.read(ROOT / cue["file"])
            if event["pitch"] != 1:
                audio = signal.resample(audio, round(len(audio) / event["pitch"]))
            layers.append((event["time"], audio * db(cue["gainDb"])))
        length = {"BuildAndUpgrade": 2.8}[name]
        path = OUTPUT / (name + ".wav")
        sf.write(path, compose(length, layers), RATE, subtype="PCM_16")
        report[name] = meter(path)
        assert report[name]["truePeak"] < -1, "Storyboard exceeds output headroom: " + name
        reference["note"] = "Authored interaction storyboard with the installed calibrated bank; not device loopback."
        (OUTPUT / (name + ".json")).write_text(json.dumps(reference, indent=2) + "\n", encoding="utf-8")
    (OUTPUT / "StoryboardLevels.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report))


if __name__ == "__main__":
    main()
