using System;
using UnityEngine;

public sealed partial class CardInstance
{
    [SerializeField] private bool isRigCreature;
    [SerializeField] private int rigLevel = 1, rigCopies = 1, rigSaleValue, rigTriggeredValue;
    /// <summary>The summed sale value of every landed copy, each at its own trophy size (CatchSize) and catch depth (CatchDepth).</summary>
    [SerializeField] private int rigCopyValue;
    [SerializeField] private float rigLastSize = 1, rigBestSize = 1;
    /// <summary>The summed levels of every creature this member has devoured (Devour); feeds its DevouredLevels growth.</summary>
    [SerializeField] private int rigDevouredLevels;
    private RigAbilitySpec rigAbility;
    public bool IsRigCreature => isRigCreature;
    public int Level => isRigCreature ? rigLevel : 1;
    public int CopiesCollected => isRigCreature ? rigCopies : 1;
    public RigAbilitySpec PrimaryAbility => rigAbility;
    /// <summary>Every landed copy's value at its own trophy size and catch depth; equals base × copies for normal-size copies
    /// valued without depth.</summary>
    public int AccumulatedBaseValue => isRigCreature ? rigCopyValue : baseValue;
    /// <summary>The trophy size of the most recently landed copy, and of the biggest one.</summary>
    public float LastCatchSize => isRigCreature ? rigLastSize : 1;
    public float BestCatchSize => isRigCreature ? rigBestSize : 1;
    internal int TriggeredRigValue => rigTriggeredValue;
    /// <summary>The summed levels of the creatures this member has devoured this expedition.</summary>
    public int DevouredLevels => isRigCreature ? rigDevouredLevels : 0;
    /// <summary>Records a devoured neighbour's levels as permanent growth for the rest of the expedition.</summary>
    internal void AddDevouredLevels(int levels) { rigDevouredLevels = checked(rigDevouredLevels + Math.Max(0, levels)); }

    /// <summary>Creates a role-free rig member from its first landed copy at its trophy size and catch depth, without legacy
    /// on-attach or randomized-value effects.</summary>
    internal static CardInstance CreateRigCreature(int id, CardDefinition card, decimal size = 1, decimal depthFactor = 1)
    {
        if (card == null || string.IsNullOrWhiteSpace(card.UniqueId)
            || card.CardType != CardType.Creature && card.CardType != CardType.ApexEncounter) throw new ArgumentException("A rig slot requires an identified creature species.");
        if (!CreatureTagVocabulary.IsSingleTag(card.Tags)) throw new ArgumentException("Each creature requires exactly one supported gameplay tag.");
        int copyValue = CatchSize.Value(card.Value, size, depthFactor);
        var member = new CardInstance { instanceId = id, definition = card, isRigCreature = true, baseValue = card.Value,
            rigLevel = 1, rigCopies = 1, rigCopyValue = copyValue, rigSaleValue = copyValue, currentValue = copyValue, currentWeight = 0,
            rigLastSize = (float)size, rigBestSize = (float)size, rigAbility = card.PrimaryAbility.Snapshot() };
        member.ResetEffectiveTags(); return member;
    }
    /// <summary>Applies one additional landed copy at its trophy size and catch depth, preserving the species' stable identity
    /// and base price.</summary>
    internal void UpgradeRigCreature(decimal size = 1, decimal depthFactor = 1)
    {
        rigLevel = checked(rigLevel + 1); rigCopies = checked(rigCopies + 1);
        rigCopyValue = checked(rigCopyValue + CatchSize.Value(baseValue, size, depthFactor));
        rigLastSize = (float)size; rigBestSize = Math.Max(rigBestSize, (float)size);
    }
    /// <summary>Stores only explicit acquisition/upgrade grants, never continuous derived bonuses.</summary>
    internal void GrantRigValue(int value) { rigTriggeredValue = checked(rigTriggeredValue + value); }
    /// <summary>Replaces the derived sale value after a complete positional recalculation.</summary>
    internal void SetRigValue(int value) { rigSaleValue = value; currentValue = value; }
    /// <summary>Adopts a validated candidate without replacing the stable member object used by pooled views.</summary>
    internal void ApplyRigCandidate(CardInstance candidate)
    {
        if (!isRigCreature || !candidate.isRigCreature || instanceId != candidate.instanceId) throw new ArgumentException("Rig candidate identity changed.");
        candidate.CopyRigStateTo(this); currentValue = candidate.currentValue;
    }
    /// <summary>Copies all expedition-only upgrade data into a preview or result without modifying the shared definition.</summary>
    private void CopyRigStateTo(CardInstance target)
    {
        target.isRigCreature = isRigCreature; target.rigLevel = rigLevel; target.rigCopies = rigCopies;
        target.rigSaleValue = rigSaleValue; target.rigTriggeredValue = rigTriggeredValue; target.rigAbility = rigAbility;
        target.rigCopyValue = rigCopyValue; target.rigLastSize = rigLastSize; target.rigBestSize = rigBestSize;
        target.rigDevouredLevels = rigDevouredLevels;
    }
}
