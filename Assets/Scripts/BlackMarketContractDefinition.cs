using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>What a Black Market contract asks of the rig at expedition end. Every requirement reads each species once.</summary>
public enum BlackMarketRequirement
{
    /// <summary>At least the threshold of unique attached species carrying the contract's tag.</summary>
    SpeciesWithTag,
    /// <summary>At least the threshold of distinct tags among the unique attached species.</summary>
    DistinctTags,
    /// <summary>At least the threshold of unique attached species for every one of the contract's tags.</summary>
    EachTag,
    /// <summary>At least the threshold of unique attached species, of any tags.</summary>
    DistinctSpecies,
    /// <summary>At least the threshold of unique attached species of the contract's rarity or rarer.</summary>
    SpeciesOfRarity,
    /// <summary>One attached species upgraded (by duplicate captures) to at least the threshold level.</summary>
    SpeciesAtLevel,
    /// <summary>At least the threshold of species carrying the contract's tag in consecutive rig positions.</summary>
    AdjacentTag,
}

/// <summary>
/// One Black Market contract: a buyer's optional objective on the rig at expedition end. It has one requirement; meeting it
/// pays one percentage of the resolved haul, and missing it pays nothing extra. Authored content; thresholds and percentages
/// are balancing values.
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
    [Tooltip("The tag a tag, combination or side-by-side contract reads; none for the others.")]
    [SerializeField] private string[] tags = Array.Empty<string>();
    [Tooltip("The lowest rarity a rarity contract counts.")]
    [SerializeField] private CardRarity rarity = CardRarity.Rare;
    [Tooltip("Species, tags or a level, by requirement.")]
    [SerializeField, Min(1), FormerlySerializedAs("fullThreshold")] private int threshold = 1;
    [SerializeField, Min(0), FormerlySerializedAs("fullBonusPercent")] private int bonusPercent;
    [Header("Painted bill")]
    [Tooltip("The painted bill drawn in place of the native one, with its name, requirement and bonus lettered in; none draws the native bill.")]
    [SerializeField] private Sprite bill;
    [Tooltip("The requirement number and the bonus the painted bill shows, so a balance change that leaves the lettering out of date is caught.")]
    [SerializeField] private int billThreshold, billBonusPercent;

    public string ContractId => contractId;
    public string DisplayName => displayName;
    public string Buyer => buyer;
    public string Wanted => wanted;
    public Sprite Emblem => emblem;
    public BlackMarketRequirement Requirement => requirement;
    public string[] Tags => tags ?? Array.Empty<string>();
    public CardRarity Rarity => rarity;
    public int Threshold => threshold;
    public int BonusPercent => bonusPercent;
    /// <summary>The painted bill, or null to draw the native bill from this contract's fields.</summary>
    public Sprite Bill => bill;

    /// <summary>The progress number that meets the contract: the threshold, or for a combination the threshold for each tag.</summary>
    public int Target => requirement == BlackMarketRequirement.EachTag ? checked(threshold * Tags.Length) : threshold;

    /// <summary>Describes the first authoring error, or returns null for a playable contract.</summary>
    public string Validate()
    {
        if (string.IsNullOrWhiteSpace(contractId) || string.IsNullOrWhiteSpace(displayName)) return name + ": needs an id and a name.";
        foreach (string tag in Tags)
            if (!Array.Exists(CreatureTagVocabulary.All, t => string.Equals(t, tag, StringComparison.Ordinal))) return displayName + ": unknown tag " + tag + ".";
        switch (requirement)
        {
            case BlackMarketRequirement.SpeciesWithTag:
            case BlackMarketRequirement.AdjacentTag:
                if (Tags.Length != 1) return displayName + ": a tag or side-by-side contract names exactly one tag."; break;
            case BlackMarketRequirement.DistinctTags:
                if (Tags.Length != 0) return displayName + ": a distinct-tags contract names no tag.";
                if (threshold > CreatureTagVocabulary.All.Length) return displayName + ": asks for more tags than exist."; break;
            case BlackMarketRequirement.EachTag:
                if (Tags.Length < 2) return displayName + ": a combination names two or more tags."; break;
            case BlackMarketRequirement.DistinctSpecies:
            case BlackMarketRequirement.SpeciesOfRarity:
            case BlackMarketRequirement.SpeciesAtLevel:
                if (Tags.Length != 0) return displayName + ": this contract names no tag."; break;
        }
        if (requirement == BlackMarketRequirement.SpeciesAtLevel && threshold < 2) return displayName + ": a level contract needs an upgrade (level 2 or more).";
        if (threshold < 1 || bonusPercent <= 0) return displayName + ": the threshold and reward must be positive.";
        return null;
    }

    /// <summary>Describes how the painted bill's lettering disagrees with the contract's values, or returns null when it matches
    /// (or there is no painted bill). A mismatch means the bill must be regenerated before it can ship.</summary>
    public string BillMismatch()
    {
        if (bill == null || (billThreshold == threshold && billBonusPercent == bonusPercent)) return null;
        return displayName + ": the painted bill shows " + billThreshold + " and +" + billBonusPercent + "% but the contract asks " + threshold
            + " and pays +" + bonusPercent + "%; regenerate the bill.";
    }

#if UNITY_EDITOR
    /// <summary>Editor authoring: writes every field at once (used by the content setup).</summary>
    public void Author(string id, string title, string buyerText, string wantedText, Sprite stamp, BlackMarketRequirement kind, string[] requiredTags,
        CardRarity lowestRarity, int need, int percent)
    {
        contractId = id; displayName = title; buyer = buyerText; wanted = wantedText; emblem = stamp; requirement = kind;
        tags = requiredTags ?? Array.Empty<string>(); rarity = lowestRarity; threshold = need; bonusPercent = percent;
    }

    /// <summary>Editor authoring: the painted bill and the requirement number and bonus lettered on it (null art clears it).</summary>
    public void AuthorBill(Sprite art, int shownThreshold, int shownBonusPercent)
    {
        bill = art; billThreshold = art != null ? shownThreshold : 0; billBonusPercent = art != null ? shownBonusPercent : 0;
    }
#endif
}
