using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Branching Descent: the Navigate phase that replaces the slot machine (kept as a disabled backup). Each biome is a map read top
/// to bottom; between encounters the run waits for the player to choose one reachable node, whose fixed guarantee decides the
/// next creature before the usual Landing Challenge and Build. The bottom of a biome leads straight into the next biome's map, or
/// ends the expedition successfully when there is none. See Docs/Branching Descent Mechanic.md.
/// </summary>
public sealed partial class FishingRunController
{
    [Header("Branching Descent")]
    [Tooltip("Assigning a profile replaces the slot machine with the Branching Descent map; the slot machine stays as a backup.")]
    [SerializeField] private DescentMapProfile descentMapProfile;
    private DescentSettings descentSettings;
    private DescentMapRuntime descentMap;
    private bool awaitingRouteChoice, descentBiomeEndPending, descentApexEncounter, descentCommandInProgress;
    private int descentBiomeStartDepth;
#if UNITY_EDITOR
    private bool descentDisabledForValidation;
#endif

    /// <summary>True when Navigate (the map) supplies encounters instead of the slot machine.</summary>
    public bool UsesDescentMap => UsesSlotMachine && descentMapProfile != null
#if UNITY_EDITOR
        && !descentDisabledForValidation
#endif
        ;
    public DescentMapRuntime DescentMap => descentMap;
    /// <summary>True while the run waits on the map for the player's next node.</summary>
    public bool AwaitingRouteChoice => runActive && UsesDescentMap && awaitingRouteChoice;
    /// <summary>Explains a fallback (for example a duplicate node with no rig species in these waters); cleared on the next choice.</summary>
    public string DescentNotice { get; private set; }
    /// <summary>Raised after a node is chosen and its creature is ready for the Landing Challenge.</summary>
    public event Action<DescentMapRuntime.Node> DescentNodeChosen;

#if UNITY_EDITOR
    /// <summary>
    /// Editor validation only: runs this Play session with the slot machine backup instead of the map, so the slot machine's own
    /// checks (and the Landing/Build checks that reach those phases through it) keep validating the backup. Call before a run starts.
    /// </summary>
    public void UseSlotMachineDiscoverForValidation() { if (!runActive) descentDisabledForValidation = true; }

    /// <summary>Editor validation only: the tuning frozen for the current expedition.</summary>
    public DescentSettings DescentSettingsForValidation() => descentSettings;
#endif

    /// <summary>Freezes the tuning and checks every biome's templates before any run state is cleared.</summary>
    private bool PrepareDescentExpedition()
    {
        if (runActive) return false;
        try { descentSettings = descentMapProfile.CreateSettings(); }
        catch (ArgumentException error) { slotPreparationFailure = error.Message; return false; }
        catch (OverflowException error) { slotPreparationFailure = error.Message; return false; }
        for (var biome = startingBiome; biome != null; biome = biome.NextBiome == startingBiome ? null : biome.NextBiome)
        {
            if (biome.DescentMaps.Length == 0) { slotPreparationFailure = biome.DisplayName + " has no descent maps."; return false; }
            foreach (var template in biome.DescentMaps)
            {
                string error = template == null ? biome.DisplayName + " has an empty descent map entry." : template.Validate(descentSettings.MinimumEncounters);
                if (error != null) { slotPreparationFailure = error; return false; }
            }
        }
        descentMap = null; awaitingRouteChoice = descentBiomeEndPending = descentApexEncounter = false; DescentNotice = null;
        slotPreparationFailure = null;
        return true;
    }

    /// <summary>
    /// Called wherever the run would reveal its next encounter: generates the biome's map on entry, then waits for a route choice.
    /// At the bottom of the map it moves to the next biome or ends the expedition, after any Build receipt has been shown.
    /// </summary>
    private void PresentRouteChoice()
    {
        landing.Reset();
        if (descentMap == null || descentMap.BiomeId != CurrentBiomeId) GenerateDescentMap();
        if (descentMap == null) { awaitingRouteChoice = false; return; }
        if (descentMap.AtBottom)
        {
            awaitingRouteChoice = false;
            if (RigAcquisitionFeedbackVisible) descentBiomeEndPending = true; else FinishDescentBiome();
            return;
        }
        awaitingRouteChoice = true;
    }

    /// <summary>Picks one of the current biome's templates at random and assigns its guarantees for this expedition.</summary>
    private void GenerateDescentMap()
    {
        var templates = currentBiome?.DescentMaps ?? Array.Empty<DescentMapTemplate>();
        if (templates.Length == 0) { slotPreparationFailure = (currentBiome?.DisplayName ?? "This biome") + " has no descent maps."; descentMap = null; return; }
        CardDefinition[] eligible = SlotCreatureSelector.EligiblePool(currentBiome.GetStandardCreaturePool(), CurrentBiomeId, IsSlotCreatureUnlocked);
        var tags = new List<string>();
        var rarities = new bool[4];
        foreach (var card in eligible)
        {
            rarities[(int)card.Rarity] = true;
            foreach (string tag in CreatureTagVocabulary.All) if (SlotCreatureSelector.HasTag(card, tag) && !tags.Contains(tag)) tags.Add(tag);
        }
        try
        {
            descentMap = DescentMapRuntime.Generate(templates[random.Next(templates.Length)], CurrentBiomeId, descentSettings, tags, rarities, random);
            descentBiomeStartDepth = currentDepth;
            slotPreparationFailure = null;
        }
        catch (ArgumentException error) { slotPreparationFailure = error.Message; descentMap = null; }
    }

    /// <summary>
    /// Chooses a reachable node with the map revision the view showed: selects the creature its guarantee promises (or the Apex),
    /// moves down to that depth and hands off to the Landing Challenge. Stale or illegal input changes nothing.
    /// </summary>
    public bool TryChooseDescentNode(long mapRevision, int nodeIndex)
    {
        if (!AwaitingRouteChoice || !CoreActionInputReady || descentCommandInProgress || descentMap == null
            || !descentMap.CanChoose(mapRevision, nodeIndex)) return false;
        descentCommandInProgress = true;
        try
        {
            var node = descentMap.Nodes[nodeIndex];
            if (!PrepareLandingRig()) return false;
            creatureEffectRuntime.BeginEncounter();
            runEquipment.BeginEncounter();
            currentDepth = descentBiomeStartDepth + node.Row;
            string notice = null;
            bool revealed;
            if (node.Guarantee.Kind == DescentEncounterKind.Apex)
            {
                var candidates = Array.FindAll(currentBiome.ApexEncounters ?? Array.Empty<CardDefinition>(),
                    card => card != null && card.CardType == CardType.ApexEncounter && IsSlotCreatureUnlocked(card));
                if (candidates.Length == 0) { DescentNotice = "No Apex lives in these waters."; return false; }
                revealed = encounterRuntime.RevealApex(candidates[random.Next(candidates.Length)])
                    && UsesLandingChallenge && encounterRuntime.BeginSpecialLanding(CurrentEncounterRevision);
            }
            else
            {
                CardDefinition[] eligible = SlotCreatureSelector.EligiblePool(currentBiome?.GetStandardCreaturePool(), CurrentBiomeId, IsSlotCreatureUnlocked);
                var rigSpecies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var member in rig.Members) if (member?.Definition != null) rigSpecies.Add(member.Definition.UniqueId);
                CardDefinition[] trophies = SlotCreatureSelector.TrophyPool(currentBiome?.TrophyCreatures, CurrentBiomeId, IsSlotCreatureUnlocked);
                if (!DescentCreatureSelector.TrySelect(eligible, node.Guarantee, rigSpecies, descentSettings, random,
                    out CardDefinition creature, out notice, out string failure, trophies))
                { DescentNotice = failure; return false; }
                revealed = encounterRuntime.BeginDescentEncounter(creature, "Descent " + node.Guarantee.Label + ": " + creature.DisplayName);
            }
            if (!revealed || CurrentEncounter == null) { DescentNotice = "This encounter could not be revealed."; return false; }
            descentMap.TryMove(mapRevision, nodeIndex);
            descentApexEncounter = node.Guarantee.Kind == DescentEncounterKind.Apex;
            DescentNotice = notice;
            awaitingRouteChoice = false;
            techniqueEffectRuntime.CompleteEncounterReveal();
            BeginSelectedLanding();
            DescentNodeChosen?.Invoke(node);
            CreatureReadyForLanding?.Invoke(CurrentEncounter, CurrentEncounterRevision);
            return true;
        }
        finally { descentCommandInProgress = false; RefreshViews(); }
    }

    /// <summary>The Apex node's creature resists harder than a normal creature at the same depth (tunable multiplier).</summary>
    private decimal DescentResistance(decimal resistance)
    {
        if (!UsesDescentMap || !descentApexEncounter || descentSettings == null) return resistance;
        return Math.Ceiling(resistance * descentSettings.ApexResistanceMultiplier);
    }

    /// <summary>Runs a biome end that waited for the Build receipt to finish.</summary>
    private void CompletePendingDescentBiomeEnd()
    {
        if (!descentBiomeEndPending || !runActive) return;
        descentBiomeEndPending = false;
        FinishDescentBiome();
    }

    /// <summary>
    /// The bottom of a biome: moves straight into the next biome's map with the whole rig and haul, or, when there is no next
    /// biome, ends the expedition successfully (the same ending as surfacing; the haul and any Black Market bonus are paid) and
    /// presents it on the Landing machine: a NEW BIOME UNLOCKED stamp, then the haul payout.
    /// </summary>
    private void FinishDescentBiome()
    {
        BiomeDefinition next = currentBiome?.NextBiome;
        if (next != null && next.DescentMaps.Length > 0)
        {
            EndBiomeEventEffects();
            currentBiome = next; expeditionBiomeOrdinal++;
            currentDepth = next.StartingDepth;
            encounterRuntime.Reset(true);
            biomeApexRuntime.Reset();
            runEquipment.BeginBiome(techniqueDeckRuntime, random);
            creatureEffectRuntime.BeginBiome(catchChainRuntime.Catches);
            descentMap = null;
            PresentRouteChoice();
            RefreshViews();
            return;
        }
        awaitingRouteChoice = false;
        CompleteRun(catchChainRuntime.CurrentLineLoad, lineCapacity, false);
        BeginDescentCompletion();
        RefreshViews();
    }
}
