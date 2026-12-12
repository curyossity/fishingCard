# Landing winch validation

The Landing machine's lower row (`LandingWinchSetup`) and its motion (`LandingWinch`), from the owner's winch paintings and motion study (`Docs/UIThemes/TackleApparatusConcept/LandingWinch/`).

## Checks

- **Assets** (`LandingWinchChecks.ValidateAssets`, **Fishing Cards → Validation → Landing Winch (Assets)**):
  - no attempts or movement captions;
  - the parts drawn at half their pixels under the attempt lamps, never taking the pointer;
  - the machine drawn from the cleared lower row, and the attempt-grant line hidden;
  - four lamps centred in the bank's seats, and six still inside the bank;
  - the motion bound to the presentation and its parts, and every beat of the pose curve;
  - applying a whip pose moves the spring, arm, line and drum, and clearing restores rest.
- **Live** (`LandingWinchChecks.Begin`, **Fishing Cards → Validation → Landing Winch (Live)**, in a fresh Play session of `MidnightFieldJournalComparison.unity`): a real hit, miss and landing strike each draw the winch taut while the drum turns, then resolve at the damage slam (whip, slack, haul and hold), and settle back at rest. Under reduced motion the winch never leaves rest. The player's save is never changed.

## Captures

`Hit-`, `Miss-` and `Landed-` `Taut.png` (before the slam) and `Resolved.png` (the result's pose), with `LiveVerification.json` from the run that produced them.
