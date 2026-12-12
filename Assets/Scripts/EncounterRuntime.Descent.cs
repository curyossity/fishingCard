public sealed partial class EncounterRuntime
{
    /// <summary>True from a node's reveal until its Landing Challenge ends; the creature is not acquired by being revealed.</summary>
    public bool AwaitingLandingChallenge { get; private set; }

    /// <summary>
    /// Reveals the creature chosen for a Branching Descent node and exposes it as a pending Landing Challenge: selection never
    /// acquires the creature; only a successful landing and Build placement do.
    /// </summary>
    public bool BeginDescentEncounter(CardDefinition creature, string summary)
    {
        if (creature == null || creature.CardType != CardType.Creature) return false;
        EnsureEncounterCanBeRevealed();
        SetCurrentEncounter(null);
        CancelActiveEncounterChain();
        TagTiming.ResetRun(); RarityTiming.Reset();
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

    /// <summary>Routes an already revealed Apex through Landing without applying the normal creature pool's rules.</summary>
    public bool BeginSpecialLanding(int encounterRevision)
    {
        if (encounterRevision != EncounterRevision || currentEncounter?.CardType != CardType.ApexEncounter || HookedEncounter != currentEncounter) return false;
        AwaitingLandingChallenge = true; return true;
    }

    /// <summary>Ends only the current landing gate, without attaching or granting role/placement effects.</summary>
    public bool TryFinishLanding(int encounterRevision)
    {
        if (!AwaitingLandingChallenge || encounterRevision != EncounterRevision || currentEncounter == null) return false;
        AwaitingLandingChallenge = false;
        return true;
    }
}
