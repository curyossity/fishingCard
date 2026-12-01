public sealed partial class EncounterRuntime
{
    /// <summary>
    /// Reveals the creature chosen for a Branching Descent node and exposes it as a pending Landing Challenge, exactly as an accepted
    /// slot result does: selection never acquires the creature; only a successful landing and Build placement do.
    /// </summary>
    public bool BeginDescentEncounter(CardDefinition creature, string summary)
    {
        if (creature == null || creature.CardType != CardType.Creature) return false;
        EnsureEncounterCanBeRevealed();
        SetCurrentEncounter(null);
        CancelActiveEncounterChain();
        TagTiming.ResetRun(); RarityTiming.Reset();
        SlotFailure = null;
        LastSlotSelection = default;
        EnsureEncounterVarietyRuntime();
        encounterVarietyRuntime.BeginSelection();
        encounterVarietyRuntime.RecordSelectedEncounter(creature);
        lastSelectedEncounterWeight = 1;
        lastTotalEncounterWeight = 1;
        lastCandidateWeightSummary = summary;
        // Mark the gate before reveal callbacks: selection never authorizes acquiring this creature.
        AwaitingLandingChallenge = true;
        activeRevealCallbackDepth++;
        try { ApplyRevealedEncounter(creature, true); }
        finally { activeRevealCallbackDepth--; }
        return true;
    }
}
