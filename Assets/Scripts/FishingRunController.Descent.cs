using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Branching Descent: the Navigate phase of every expedition. Each biome is a map read top
/// to bottom; between encounters the run waits for the player to choose one reachable node, whose fixed guarantee decides the
/// next creature before the usual Landing Challenge and Build. The bottom of a biome leads straight into the next biome's map, or
/// ends the expedition successfully when there is none. See Docs/Branching Descent Mechanic.md.
/// </summary>
public sealed partial class FishingRunController
{
    [Header("Branching Descent")]
    [Tooltip("The Branching Descent tuning; assigning it runs expeditions on the Navigate map with Landing and Build.")]
    [SerializeField] private DescentMapProfile descentMapProfile;
    private DescentSettings descentSettings;
    private DescentMapRuntime descentMap;
    private bool awaitingRouteChoice, descentBiomeEndPending, descentApexEncounter, descentCommandInProgress;
    private int descentBiomeStartDepth;
    private string expeditionFailure;

    /// <summary>True when expeditions run on the Branching Descent map (Navigate, Land, Build).</summary>
    public bool UsesDescentMap => descentMapProfile != null;
    public bool AwaitingLandingChallenge => encounterRuntime.AwaitingLandingChallenge;
    /// <summary>Why the expedition or its map could not be prepared (also a Landing configuration error), or null.</summary>
    public string ExpeditionFailure => expeditionFailure ?? landingConfigurationError;
    /// <summary>Raised once a node's creature is revealed and ready for its Landing Challenge.</summary>
    public event Action<CardDefinition, int> CreatureReadyForLanding;
    // Progression supplies unlock evidence; an authored requirement is never granted by default.
    public Func<string, bool> CreatureUnlockIsGranted { get; set; }
    public DescentMapRuntime DescentMap => descentMap;
    /// <summary>True while the run waits on the map for the player's next node.</summary>
    public bool AwaitingRouteChoice => runActive && UsesDescentMap && awaitingRouteChoice;
    /// <summary>Explains a fallback (for example a duplicate node with no rig species in these waters); cleared on the next choice.</summary>
    public string DescentNotice { get; private set; }
    /// <summary>Raised after a node is chosen and its creature is ready for the Landing Challenge.</summary>
    public event Action<DescentMapRuntime.Node> DescentNodeChosen;

#if UNITY_EDITOR
    /// <summary>Editor validation only: the tuning frozen for the current expedition.</summary>
    public DescentSettings DescentSettingsForValidation() => descentSettings;

    private CardDefinition forcedCreatureForValidation;
    /// <summary>
    /// Editor validation only: the next ordinary node chosen reveals this creature instead of drawing one from its guarantee, so live
    /// checks can land a known species. It is used once; Apex nodes ignore it.
    /// </summary>
    public void ForceNextCreatureForValidation(CardDefinition creature) { forcedCreatureForValidation = creature; }
#endif

    /// <summary>Freezes the tuning, with the worn Reel's map effects, and checks every biome's templates before any run state is
    /// cleared. The loadout cannot change during the expedition, so every biome's map uses the same Reel.</summary>
    private bool PrepareDescentExpedition()
    {
        if (runActive) return false;
        EnsureTackleShop();
        try { descentSettings = EquipmentPassiveRuntime.ApplyToDescent(descentMapProfile.CreateSettings(), tackleShop?.EquippedItems); }
        catch (ArgumentException error) { expeditionFailure = error.Message; return false; }
        catch (OverflowException error) { expeditionFailure = error.Message; return false; }
        for (var biome = startingBiome; biome != null; biome = biome.NextBiome == startingBiome ? null : biome.NextBiome)
        {
            if (biome.DescentMaps.Length == 0) { expeditionFailure = biome.DisplayName + " has no descent maps."; return false; }
            foreach (var template in biome.DescentMaps)
            {
                string error = template == null ? biome.DisplayName + " has an empty descent map entry." : template.Validate(descentSettings.MinimumEncounters);
                if (error != null) { expeditionFailure = error; return false; }
            }
        }
        descentMap = null; awaitingRouteChoice = descentBiomeEndPending = descentApexEncounter = false; DescentNotice = null;
        expeditionFailure = null;
        return true;
    }

    /// <summary>Preserves explicit creature unlock requirements: an authored requirement is never granted by default.</summary>
    private bool IsCreatureUnlocked(CardDefinition card)
    {
        return string.IsNullOrWhiteSpace(card.RequiredCreatureUnlockId)
            || CreatureUnlockIsGranted?.Invoke(card.RequiredCreatureUnlockId) == true;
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
        if (templates.Length == 0) { expeditionFailure = (currentBiome?.DisplayName ?? "This biome") + " has no descent maps."; descentMap = null; return; }
        CardDefinition[] eligible = CreaturePool.EligiblePool(currentBiome.GetStandardCreaturePool(), CurrentBiomeId, IsCreatureUnlocked);
        var tags = new List<string>();
        var rarities = new bool[4];
        foreach (var card in eligible)
        {
            rarities[(int)card.Rarity] = true;
            foreach (string tag in CreatureTagVocabulary.All) if (CreaturePool.HasTag(card, tag) && !tags.Contains(tag)) tags.Add(tag);
        }
        try
        {
            descentMap = DescentMapRuntime.Generate(templates[random.Next(templates.Length)], CurrentBiomeId, descentSettings, tags, rarities, random);
            descentBiomeStartDepth = currentDepth;
            expeditionFailure = null;
        }
        catch (ArgumentException error) { expeditionFailure = error.Message; descentMap = null; }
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
                    card => card != null && card.CardType == CardType.ApexEncounter && IsCreatureUnlocked(card));
                if (candidates.Length == 0) { DescentNotice = "No Apex lives in these waters."; return false; }
                revealed = encounterRuntime.RevealApex(candidates[random.Next(candidates.Length)])
                    && UsesLandingChallenge && encounterRuntime.BeginSpecialLanding(CurrentEncounterRevision);
            }
            else
            {
                CardDefinition[] eligible = CreaturePool.EligiblePool(currentBiome?.GetStandardCreaturePool(), CurrentBiomeId, IsCreatureUnlocked);
                var rigSpecies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var member in rig.Members) if (member?.Definition != null) rigSpecies.Add(member.Definition.UniqueId);
                CardDefinition[] trophies = CreaturePool.TrophyPool(currentBiome?.TrophyCreatures, CurrentBiomeId, IsCreatureUnlocked);
                CardDefinition creature;
#if UNITY_EDITOR
                if (forcedCreatureForValidation != null) { creature = forcedCreatureForValidation; forcedCreatureForValidation = null; }
                else
#endif
                if (!DescentCreatureSelector.TrySelect(eligible, node.Guarantee, rigSpecies, descentSettings, random,
                    out creature, out notice, out string failure, trophies))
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
