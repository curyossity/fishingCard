using System;
using UnityEngine;

public sealed partial class FishingRunController
{
    private readonly RigRuntime rig = new RigRuntime();
    private bool rigResolutionInProgress;
    private long buildOccurrence;
    private CardDefinition pendingRigCreature;
    private int pendingRigEncounterRevision;
    private decimal pendingCatchSize = 1, pendingCatchDepthFactor = 1;
    /// <summary>Biomes passed this expedition (0 in the first); deeper biomes make catches worth more (CatchDepth).</summary>
    private int expeditionBiomeOrdinal;
    /// <summary>How much the landed creature's catch depth multiplies its value (CatchDepth); never shown, only its result.</summary>
    public decimal PendingCatchDepthFactor => pendingCatchDepthFactor;
    /// <summary>The trophy size the landed creature came out at (CatchSize, from the Landing's overkill and attempts left); its
    /// copy is valued at it.</summary>
    public decimal PendingCatchSize => pendingCatchSize;
    public RigRuntime Rig => rig;
    public long BuildOccurrence => buildOccurrence;
    public CardDefinition PendingRigCreature => pendingRigCreature;
    public string BuildFailure { get; private set; }
    public string RigNotice { get; private set; }
    public RigAcquisitionReceipt LastRigAcquisition { get; private set; }
    public bool RigUpgradeFeedbackVisible { get; private set; }
    public bool RigPlacementFeedbackVisible { get; private set; }
    public bool RigAcquisitionFeedbackVisible => RigUpgradeFeedbackVisible || RigPlacementFeedbackVisible;
    private double rigFeedbackUntil;
    public event Action<CardDefinition, bool> RigAcquisitionCompleted;

    /// <summary>Clears all temporary upgrades and invalidates pending placement commands at expedition boundaries.</summary>
    private void ResetRigExpedition()
    {
        rig.Reset(); pendingRigCreature = null; pendingCatchSize = pendingCatchDepthFactor = 1; expeditionBiomeOrdinal = 0;
        buildOccurrence++; BuildFailure = RigNotice = null;
        LastRigAcquisition = null; RigUpgradeFeedbackVisible = RigPlacementFeedbackVisible = false; rigFeedbackUntil = 0;
    }

    /// <summary>
    /// Reserves a landed occurrence. An existing species later upgrades automatically without placement controls, once the
    /// Landing score feedback and outcome beat have been shown (see ContinueAfterLandingOutcome).
    /// </summary>
    private void BeginRigAcquisition()
    {
        pendingRigCreature = CurrentEncounter; pendingRigEncounterRevision = CurrentEncounterRevision;
        pendingCatchSize = CatchSize.Factor(landing.Points, landing.Resistance, landing.AttemptsRemaining, landing.InitialAttempts);
        pendingCatchDepthFactor = CatchDepth.Factor(DepthInBiome, expeditionBiomeOrdinal);
        buildOccurrence++; BuildFailure = null;
    }

    /// <summary>Commits a single legal placement (with the neighbour a devouring species eats) or automatic duplicate upgrade, then
    /// continues without legacy Descend/overload effects.</summary>
    public bool TryCommitRigPlacement(long occurrence, long revision, int position, int devourTargetId = -1)
    {
        if (!UsesLandingChallenge || !CoreActionInputReady || rigResolutionInProgress || !awaitingRigPlacement
            || occurrence != buildOccurrence || revision != rig.Revision || pendingRigCreature == null
            || CurrentEncounterRevision != pendingRigEncounterRevision || HookedEncounter != pendingRigCreature) return false;
        rigResolutionInProgress = true;
        try
        {
            var creature = pendingRigCreature;
            int previousHaul = rig.HaulValue, previousLevel = rig.FindSpecies(creature.UniqueId)?.Level ?? 0;
            var previousMembers = Array.ConvertAll(rig.Members, item => item.CreateSnapshot());
            string biomeName = CurrentBiome?.GetDepthTier(CurrentDepth)?.DisplayName ?? CurrentBiome?.DisplayName ?? "Waters";
            if (!rig.TryAcquire(revision, creature, position, out bool upgraded, out string error, pendingCatchSize, pendingCatchDepthFactor, devourTargetId))
            { BuildFailure = error; return false; }
            encounterRuntime.TakeHookedEncounter();
            var member = rig.FindSpecies(creature.UniqueId);
            RigNotice = creature.DisplayName + (upgraded ? " UPGRADED" : " PLACED") + " / LV " + member.Level;
            LastRigAcquisition = new RigAcquisitionReceipt(buildOccurrence, member, rig.Members, previousLevel, previousHaul, rig.HaulValue, biomeName, previousMembers);
            RigUpgradeFeedbackVisible = upgraded && fishingRunView != null && fishingRunView.HasRigBuildingPresentation;
            RigPlacementFeedbackVisible = !upgraded && fishingRunView != null && fishingRunView.HasRigBuildingPresentation;
            rigFeedbackUntil = Time.realtimeSinceStartupAsDouble + 4;
            pendingRigCreature = null; awaitingRigPlacement = false; BuildFailure = null; buildOccurrence++;
            biomeApexRuntime.RecordCommittedApex(creature);
            ContinueAfterRigAcquisition();
            RigAcquisitionCompleted?.Invoke(creature, upgraded);
            return true;
        }
        finally { rigResolutionInProgress = false; RefreshViews(); }
    }

    /// <summary>How deep the current encounter is within its biome: its map depth (1 = the first), or, without the map, the
    /// depths descended since the biome's start.</summary>
    private int DepthInBiome => descentMap?.Current != null ? descentMap.Current.Row + 1
        : Math.Max(1, currentDepth - (currentBiome != null ? currentBiome.StartingDepth : currentDepth) + 1);

    /// <summary>Dismisses only the completed upgrade's cosmetic display; acquisition and continuation have already resolved.</summary>
    public bool CompleteRigUpgradeFeedback(long occurrence)
    {
        if (!RunActive || !RigUpgradeFeedbackVisible || LastRigAcquisition?.Occurrence != occurrence) return false;
        return CompleteRigAcquisitionFeedback(occurrence);
    }

    /// <summary>Releases only the matching committed receipt; animation never acquires or continues a second time.</summary>
    public bool CompleteRigAcquisitionFeedback(long occurrence)
    {
        if(!RunActive||!RigAcquisitionFeedbackVisible||LastRigAcquisition?.Occurrence!=occurrence)return false;
        RigUpgradeFeedbackVisible=RigPlacementFeedbackVisible=false;rigFeedbackUntil=0;
        // A biome end reached by this placement runs once its receipt has been seen.
        CompletePendingDescentBiomeEnd();
        RefreshViews();return true;
    }
    /// <summary>Bounds interrupted presentation so a disabled view cannot retain the action gate indefinitely.</summary>
    private void AdvanceRigFeedback()
    {
        if(RigAcquisitionFeedbackVisible&&(Time.realtimeSinceStartupAsDouble>=rigFeedbackUntil||fishingRunView==null||!fishingRunView.HasRigBuildingPresentation))
            CompleteRigAcquisitionFeedback(LastRigAcquisition.Occurrence);
    }

    /// <summary>Advances one ordinary encounter using existing authored depth/biome ownership, retaining the entire rig.</summary>
    private void ContinueAfterRigAcquisition()
    {
        selectedCatchIndex = -1;
        currentDepth = checked(currentDepth + Mathf.Max(1, depthStepPerDescend));
        landing.Reset();
        RevealEncounterAtCurrentDepth();
    }
}
