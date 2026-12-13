using System;
using UnityEngine;

/// <summary>Reusable passive behavior, independent of an equipment item's identity or artwork.</summary>
public enum EquipmentPassiveKind
{
    ReduceFirstAttachmentWeights,
    ReduceHeaviestWeight,
    CatchValueWhileOverloaded,
    DrawAtBiomeStart,
    DrawAfterEmptyHandTechnique,
    FilterAfterBaitAttachment,
    ValueEveryNthCatch,
    ReduceBaitWeightsWithMinimumCount,
    CatchValueWithMinimumBaitCount,
    /// <summary>Rod: each successful strike in a row slows the fish by Amount percent, counting at most Threshold strikes; a Miss resets it.</summary>
    StreakSlowsFish,
    /// <summary>Rod: the hidden critical core is Amount percent wider.</summary>
    WidenCriticalCore,
    /// <summary>Rod: the hidden critical core is Amount percent narrower.</summary>
    NarrowCriticalCore,
    /// <summary>Rod: a critical hit's multiplier is Amount percent stronger.</summary>
    StrongerCritical,
    /// <summary>Reel: nodes that do not fix a rarity roll it from the profile's rarer table.</summary>
    RarerCreatures,
    /// <summary>Reel: no Unknown nodes are placed on the descent map.</summary>
    NoUnknownNodes,
    /// <summary>Reel: Upgrade (duplicate species) nodes are placed Amount percent more often.</summary>
    MoreUpgradeNodes
}

/// <summary>Authors a passive's magnitude and attachment/count threshold without runtime counters.</summary>
[Serializable]
public sealed class EquipmentPassiveEffect
{
    [SerializeField] private EquipmentPassiveKind kind;
    [SerializeField] private int amount = 1;
    [SerializeField] private int threshold = 1;
    public EquipmentPassiveKind Kind => kind;
    public int Amount => amount;
    public int Threshold => threshold;
}
