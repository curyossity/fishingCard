using System;
using UnityEngine;

/// <summary>What a Black Market contract counts in the rig at expedition end. Every requirement counts unique species.</summary>
public enum BlackMarketRequirement
{
    /// <summary>Unique attached species carrying the contract's tag.</summary>
    SpeciesWithTag,
    /// <summary>Distinct tags among the unique attached species.</summary>
    DistinctTags,
    /// <summary>How many of the contract's tags are represented by at least one unique attached species.</summary>
    EachTag,
}

/// <summary>
/// One Black Market contract: a buyer's optional objective on the rig at expedition end, with an optional partial threshold
/// and a full threshold, each paying a percentage of the resolved haul. Authored content; thresholds and percentages are
/// balancing values.
/// </summary>
[CreateAssetMenu(menuName = "Fishing Cards/Black Market Contract", fileName = "BlackMarketContract")]
public sealed class BlackMarketContractDefinition : ScriptableObject
{
    [SerializeField] private string contractId;
    [SerializeField] private string displayName;
    [Tooltip("Who is buying, as a short description.")]
    [SerializeField, TextArea] private string buyer;
    [Tooltip("The objective in a few words, as shown on the contract.")]
    [SerializeField] private string wanted;
    [SerializeField] private Sprite emblem;
    [SerializeField] private BlackMarketRequirement requirement;
    [SerializeField] private string[] tags = Array.Empty<string>();
    [Tooltip("0 for no partial reward.")]
    [SerializeField, Min(0)] private int partialThreshold;
    [SerializeField, Min(0)] private int partialBonusPercent;
    [SerializeField, Min(1)] private int fullThreshold = 1;
    [SerializeField, Min(0)] private int fullBonusPercent;

    public string ContractId => contractId;
    public string DisplayName => displayName;
    public string Buyer => buyer;
    public string Wanted => wanted;
    public Sprite Emblem => emblem;
    public BlackMarketRequirement Requirement => requirement;
    public string[] Tags => tags ?? Array.Empty<string>();
    public int PartialThreshold => partialThreshold;
    public int PartialBonusPercent => partialBonusPercent;
    public int FullThreshold => fullThreshold;
    public int FullBonusPercent => fullBonusPercent;
    public bool HasPartial => partialThreshold > 0;

    /// <summary>Describes the first authoring error, or returns null for a playable contract.</summary>
    public string Validate()
    {
        if (string.IsNullOrWhiteSpace(contractId) || string.IsNullOrWhiteSpace(displayName)) return name + ": needs an id and a name.";
        foreach (string tag in Tags)
            if (!Array.Exists(CreatureTagVocabulary.All, t => string.Equals(t, tag, StringComparison.Ordinal))) return displayName + ": unknown tag " + tag + ".";
        switch (requirement)
        {
            case BlackMarketRequirement.SpeciesWithTag:
                if (Tags.Length != 1) return displayName + ": a tag contract names exactly one tag."; break;
            case BlackMarketRequirement.DistinctTags:
                if (Tags.Length != 0) return displayName + ": a distinct-tags contract names no tag.";
                if (fullThreshold > CreatureTagVocabulary.All.Length) return displayName + ": asks for more tags than exist."; break;
            case BlackMarketRequirement.EachTag:
                if (Tags.Length < 2 || fullThreshold != Tags.Length) return displayName + ": a combination names two or more tags and needs all of them."; break;
        }
        if (fullThreshold < 1 || fullBonusPercent <= 0) return displayName + ": the full threshold and reward must be positive.";
        if (HasPartial && (partialThreshold >= fullThreshold || partialBonusPercent <= 0 || partialBonusPercent >= fullBonusPercent))
            return displayName + ": a partial threshold and reward must be positive and below the full ones.";
        if (!HasPartial && partialBonusPercent != 0) return displayName + ": a partial reward needs a partial threshold.";
        return null;
    }

#if UNITY_EDITOR
    /// <summary>Editor authoring: writes every field at once (used by the content setup).</summary>
    public void Author(string id, string title, string buyerText, string wantedText, Sprite stamp, BlackMarketRequirement kind, string[] requiredTags,
        int partial, int partialPercent, int full, int fullPercent)
    {
        contractId = id; displayName = title; buyer = buyerText; wanted = wantedText; emblem = stamp; requirement = kind;
        tags = requiredTags ?? Array.Empty<string>(); partialThreshold = partial; partialBonusPercent = partialPercent;
        fullThreshold = full; fullBonusPercent = fullPercent;
    }
#endif
}
