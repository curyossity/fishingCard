using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[CreateAssetMenu(fileName = "New Card", menuName = "Fishing Cards/Card Definition")]
public class CardDefinition : ScriptableObject
{
    [Header("Primary Creature Ability")]
    [SerializeField] private CreatureAbilityDefinition primaryAbility = new CreatureAbilityDefinition();
    public CreatureAbilityDefinition PrimaryAbility => primaryAbility ?? new CreatureAbilityDefinition();
    [Header("Identity")]
    [SerializeField] private string uniqueId;
    [SerializeField] private string displayName;
    [SerializeField] private CardType cardType;
    [SerializeField] private CardRarity rarity;
    [SerializeField] private bool backupTechnique;
    [SerializeField] private string techniqueRole;
    [SerializeField] private string[] tags = Array.Empty<string>();
    [Tooltip("A Trophy has no ability, a high base value and ordinary Resistance for its depth, and is found only on Big Haul (High value) nodes.")]
    [SerializeField] private bool trophy;

    [Header("Presentation")]
    [SerializeField] private Sprite artwork;
    [SerializeField] private Sprite encounterArtwork;
    [SerializeField] private CardArtworkLayout artworkLayout;
    [Min(0.1f)]
    [SerializeField] private float encounterArtworkScale = 1f;
    [SerializeField] private float encounterArtworkRotation;
    [SerializeField] private Vector2 encounterArtworkOffset;
    [SerializeField] private Sprite cardFaceArtwork;
    [SerializeField] private bool cardFaceIncludesName;
    [TextArea(2, 5)]
    [SerializeField] private string rulesText;
    [SerializeField] private CardTextHighlightDefinition[] rulesTextHighlights =
        Array.Empty<CardTextHighlightDefinition>();
    [TextArea(2, 5)]
    [SerializeField] private string baitRulesText;
    [SerializeField] private CardTextHighlightDefinition[] baitRulesTextHighlights =
        Array.Empty<CardTextHighlightDefinition>();

    [Header("Catch Stats")]
    [Min(0)]
    [SerializeField] private int weight;
    [Min(0)]
    [SerializeField] private int value;
    [Tooltip("Typical length in centimetres; a landed catch shows its length at its trophy size (see CatchSize). 0 shows the size multiplier instead.")]
    [Min(0)]
    [SerializeField] private float lengthCm;
    [SerializeField] private bool randomizeValueWhenCaught;
    [Min(0)]
    [SerializeField] private int minimumCaughtValue;
    [Min(0)]
    [SerializeField] private int maximumCaughtValue;

    [Header("Encounter Availability")]
    [Tooltip("Optional permanent unlock key. Standard slot selection excludes this creature until its owner grants the key.")]
    [SerializeField] private string requiredCreatureUnlockId;
    [SerializeField] private string[] biomeIds = Array.Empty<string>();
    [Min(0)]
    [SerializeField] private int minimumDepth;
    [SerializeField] private int maximumDepth = -1;

    [Header("Catch Effects")]
    [SerializeField] private CardEffectDefinition[] effects = Array.Empty<CardEffectDefinition>();
    [Header("Bait Effects")]
    [SerializeField] private bool hasExplicitBaitData;
    [SerializeField] private CardEffectDefinition[] baitEffects = Array.Empty<CardEffectDefinition>();

    [Header("Landing Challenge")]
    [Tooltip("Optional creature base Resistance; zero uses the expedition's landing profile. Unrelated to Weight.")]
    [SerializeField, Min(0)] private int landingResistance;
    [SerializeField] private LandingRigEffectDefinition[] landingCatchEffects = Array.Empty<LandingRigEffectDefinition>();
    [SerializeField] private LandingRigEffectDefinition[] landingBaitEffects = Array.Empty<LandingRigEffectDefinition>();
    public int LandingResistance => landingResistance;

    /// <summary>Returns explicitly authored landing effects for the stored role, with no Catch-to-Bait fallback.</summary>
    public LandingRigEffectDefinition[] GetLandingEffects(CatchAttachmentRole role)
    { return role == CatchAttachmentRole.Bait ? landingBaitEffects : landingCatchEffects; }

    public string UniqueId => uniqueId;
    public string DisplayName => displayName;
    public CardType CardType => cardType;
    /// <summary>Creature and Apex attachments require an explicit Catch or Bait decision before Descend.</summary>
    public bool RequiresAttachmentChoice => cardType == CardType.Creature || cardType == CardType.ApexEncounter;
    public CardRarity Rarity => rarity;
    public bool IsBackupTechnique => cardType == CardType.Technique && backupTechnique;
    public string TechniqueRole => techniqueRole;
    public string[] Tags => tags;
    /// <summary>
    /// A Trophy species has no ability but a base value several times its rarity's, and is found only on Big Haul (High value)
    /// Navigate nodes, which offer nothing else while the waters hold a Trophy. It resists exactly like an ordinary creature at the
    /// same depth: its value, not its difficulty, sets it apart. Trophies still carry one tag, so tag counts, chains and Black
    /// Market contracts include them.
    /// </summary>
    public bool IsTrophy => trophy;
    public Sprite Artwork => artwork;
    public Sprite EncounterArtwork => encounterArtwork;
    public CardArtworkLayout ArtworkLayout => artworkLayout;
    public float EncounterArtworkScale => Mathf.Max(0.1f, encounterArtworkScale);
    public float EncounterArtworkRotation => encounterArtworkRotation;
    public Vector2 EncounterArtworkOffset => encounterArtworkOffset;
    public Sprite CardFaceArtwork => cardFaceArtwork;
    public bool CardFaceIncludesName => cardFaceIncludesName;
    public string RulesText
    {
        get
        {
            if (!CreatureTagVocabulary.AppliesTo(cardType)) return rulesText;
            var ability = PrimaryAbility.Snapshot();
            return ability.Effects.Count > 0 ? ability.Name + ": " + RigAbilityText.Describe(ability, 1, false) : rulesText;
        }
    }
    public CardTextHighlightDefinition[] RulesTextHighlights => rulesTextHighlights;
    public string BaitRulesText => hasExplicitBaitData ? baitRulesText : string.IsNullOrWhiteSpace(baitRulesText) ? rulesText : baitRulesText;
    public CardTextHighlightDefinition[] BaitRulesTextHighlights =>
        hasExplicitBaitData || (baitRulesTextHighlights != null && baitRulesTextHighlights.Length > 0)
            ? baitRulesTextHighlights
            : rulesTextHighlights;
    public int Weight => weight;
    public int Value => value;
    /// <summary>Typical length in centimetres, scaled by a catch's trophy size for display.</summary>
    public float LengthCm => lengthCm;
    public bool RandomizesValueWhenCaught => randomizeValueWhenCaught;
    public int MinimumCaughtValue => minimumCaughtValue;
    public int MaximumCaughtValue => maximumCaughtValue;
    public string[] BiomeIds => biomeIds;
    public string RequiredCreatureUnlockId => requiredCreatureUnlockId;
    public int MinimumDepth => minimumDepth;
    public int MaximumDepth => maximumDepth;
    public CardEffectDefinition[] Effects => effects;
    public CardEffectDefinition[] BaitEffects =>
        hasExplicitBaitData ? baitEffects ?? Array.Empty<CardEffectDefinition>()
            : baitEffects != null && baitEffects.Length > 0 ? baitEffects : effects;

    public bool HasWeight => weight > 0;
    public bool HasValue => value > 0 || (randomizeValueWhenCaught && maximumCaughtValue > 0);
    public bool HidesOwnValueDuringRun => HasEffect(CardEffectType.HideEncounterInformation, CardEffectTarget.Self);
    public bool PreventsReleaseWhileCaught => HasEffect(CardEffectType.PreventRelease, CardEffectTarget.Self);

    public bool HidesOwnValueDuringRunForRole(CatchAttachmentRole role)
    {
        return HasEffect(GetEffects(role), CardEffectType.HideEncounterInformation, CardEffectTarget.Self);
    }

    /// <summary>Reports whether this definition contains one effect with the requested type and target.</summary>
    private bool HasEffect(CardEffectType effectType, CardEffectTarget target)
    {
        return HasEffect(effects, effectType, target);
    }

    private static bool HasEffect(
        CardEffectDefinition[] sourceEffects,
        CardEffectType effectType,
        CardEffectTarget target)
    {
        if (sourceEffects == null)
        {
            return false;
        }

        for (int i = 0; i < sourceEffects.Length; i++)
        {
            CardEffectDefinition effect = sourceEffects[i];
            if (effect != null && effect.EffectType == effectType && effect.Target == target)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Keeps newly added rules-text highlights visible when Unity initializes array entries with zeroed values.</summary>
    private void OnValidate()
    {
        minimumCaughtValue = Mathf.Max(0, minimumCaughtValue);
        maximumCaughtValue = Mathf.Max(minimumCaughtValue, maximumCaughtValue);
        encounterArtworkScale = Mathf.Max(0.1f, encounterArtworkScale);

        if (rulesTextHighlights == null)
        {
            rulesTextHighlights = Array.Empty<CardTextHighlightDefinition>();
        }
        else
        {
            for (int i = 0; i < rulesTextHighlights.Length; i++)
            {
                rulesTextHighlights[i]?.EnsureValid();
            }
        }

        if (baitRulesTextHighlights == null)
        {
            baitRulesTextHighlights = Array.Empty<CardTextHighlightDefinition>();
        }
        else
        {
            for (int i = 0; i < baitRulesTextHighlights.Length; i++)
            {
                baitRulesTextHighlights[i]?.EnsureValid();
            }
        }
        if (CreatureTagVocabulary.AppliesTo(cardType))
        {
            tags = CreatureTagVocabulary.Normalize(tags);
        }
    }

    /// <summary>Returns the starting Value for one caught copy, including any authored random range.</summary>
    public int RollCaughtValue(System.Random random)
    {
        if (!randomizeValueWhenCaught || random == null)
        {
            return Mathf.Max(0, value);
        }

        int safeMinimum = Mathf.Max(0, minimumCaughtValue);
        int safeMaximum = Mathf.Max(safeMinimum, maximumCaughtValue);
        return random.Next(safeMinimum, safeMaximum + 1);
    }

    /// <summary>Returns exactly one authored effect set for the role selected before Descend.</summary>
    public CardEffectDefinition[] GetEffects(CatchAttachmentRole role)
    {
        return role == CatchAttachmentRole.Bait ? BaitEffects : Effects;
    }

    /// <summary>
    /// Checks whether this card can appear or be used at the given run depth.
    /// </summary>
    public bool IsAvailableAtDepth(int depth)
    {
        return depth >= minimumDepth && (maximumDepth < 0 || depth <= maximumDepth);
    }

    /// <summary>
    /// Checks whether this card belongs to the requested biome, or to all biomes when no biome IDs are set.
    /// </summary>
    public bool IsAvailableInBiome(string biomeId)
    {
        if (biomeIds == null || biomeIds.Length == 0)
        {
            return true;
        }

        for (int i = 0; i < biomeIds.Length; i++)
        {
            if (string.Equals(biomeIds[i], biomeId, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Builds a readable card summary for debug logs and editor-facing diagnostics.
    /// </summary>
    public string BuildDebugSummary()
    {
        StringBuilder summary = new StringBuilder();
        summary.Append(DisplayName);
        summary.Append(" [");
        summary.Append(CardType);
        summary.Append("] ");
        summary.Append("Weight: ");
        summary.Append(weight);
        summary.Append(", Value: ");
        summary.Append(value);

        if (effects != null && effects.Length > 0)
        {
            summary.AppendLine();
            summary.Append("Effects:");
            for (int i = 0; i < effects.Length; i++)
            {
                summary.AppendLine();
                summary.Append("- ");
                summary.Append(effects[i].BuildDebugSummary());
            }
        }

        return summary.ToString();
    }
}

/// <summary>Defines the closed gameplay vocabulary available to creature and creature-like Apex cards.</summary>
public static class CreatureTagVocabulary
{
    public const string Fish = "Fish";
    public const string Predator = "Predator";
    public const string Schooling = "Schooling";
    public const string Small = "Small";
    public const string Heavy = "Heavy";
    public const string Anchored = "Anchored";
    public const string Armored = "Armored";
    public const string Elusive = "Elusive";

    public static readonly string[] All =
    {
        Schooling,
        Predator,
        Anchored,
        Armored,
        Elusive
    };

    /// <summary>Requires exactly one canonical gameplay identity without silently repairing invalid creature content.</summary>
    public static bool IsSingleTag(string[] tags) => tags != null && tags.Length == 1 && Array.Exists(All, tag => string.Equals(tag, tags[0], StringComparison.Ordinal));

    /// <summary>Reports whether a card type uses the controlled creature-tag vocabulary.</summary>
    public static bool AppliesTo(CardType cardType)
    {
        return cardType == CardType.Creature || cardType == CardType.ApexEncounter;
    }

    /// <summary>Returns supported tags once each and in canonical display order.</summary>
    public static string[] Normalize(string[] authoredTags)
    {
        if (authoredTags == null || authoredTags.Length == 0)
        {
            return Array.Empty<string>();
        }

        List<string> normalized = new List<string>(All.Length);
        for (int allowedIndex = 0; allowedIndex < All.Length; allowedIndex++)
        {
            for (int authoredIndex = 0; authoredIndex < authoredTags.Length; authoredIndex++)
            {
                if (string.Equals(All[allowedIndex], authoredTags[authoredIndex], StringComparison.OrdinalIgnoreCase))
                {
                    normalized.Add(All[allowedIndex]);
                    break;
                }
            }
        }

        return normalized.ToArray();
    }
}

[Serializable]
public sealed class CardTextHighlightDefinition
{
    private static readonly Color DefaultColor = new Color(0.62f, 0.25f, 0.21f, 1f);
    private const int DefaultSizePercent = 120;

    [SerializeField] private string text;
    [ColorUsage(false)]
    [SerializeField] private Color color = new Color(0.62f, 0.25f, 0.21f, 1f);
    [Range(50, 200)]
    [SerializeField] private int sizePercent = DefaultSizePercent;
    [SerializeField] private bool matchWholeWord = true;

    public string Text => text;
    public Color Color => GetVisibleColor();
    public int SizePercent => sizePercent <= 0 ? DefaultSizePercent : Mathf.Clamp(sizePercent, 50, 200);
    public bool MatchWholeWord => matchWholeWord;

    /// <summary>Repairs zero-initialized serialized values created when a new catalog array entry is added.</summary>
    public void EnsureValid()
    {
        if (color == default)
        {
            color = DefaultColor;
        }
        else
        {
            color.a = 1f;
        }

        sizePercent = SizePercent;
    }

    /// <summary>Returns an opaque highlight color so matched text cannot disappear through alpha.</summary>
    private Color GetVisibleColor()
    {
        Color visibleColor = color == default ? DefaultColor : color;
        visibleColor.a = 1f;
        return visibleColor;
    }
}

public enum CardArtworkLayout
{
    MaskedRegion = 0,
    FullCardOverlay = 1
}

public enum CardType
{
    Technique = 0,
    Bait = 1,
    Equipment = 2,
    Creature = 3,
    Treasure = 4,
    Hazard = 5,
    Environment = 6,
    Opportunity = 7,
    ApexEncounter = 8,
    Encounter = 9,
    Location = 10
}

public enum CardRarity
{
    Common,
    Uncommon,
    Rare,
    Legendary
}

public enum CardEffectType
{
    AddLineLoadModifier,
    RemoveLineLoadModifier,
    ModifyCatchValue,
    ModifyFutureEncounterProperties,
    AffectCreatureTags,
    HideEncounterInformation,
    ReplaceEncounter,
    AvoidEncounter,
    ReleaseCatch,
    ModifyNextDescend,
    ModifyCaughtCard,
    RevealEncounterInformation,
    ModifyDescendDistance,
    ModifyNextEncounterDepth,
    ModifyTemporaryCapacity,
    RiskForReward,
    RewardOverloadedDescend,
    PreventRelease,
    ModifySelfValuePerOtherMatchingCatch,
    RemoveNegativeEffect,
    SwapCatchAtBiomeStart,
    RecoverDiscardedTechnique,
    ModifySelfValuePerOtherCreatureCatch,
    GrantTagToOtherCreatures,
    QueueNextCreatureCatchWeight,
    SelectAttachedWeightTargets,
    RedrawTechniqueAfterCatch,
    LoseValueOnCreatureRelease,
    SetSelfWeightZeroWithOtherCreatureCatches,
    ReduceSelfWeightWithMatchingCreatureBait,
    ReleaseCreatureAfterCatch,
    ChooseNextSchoolingEncounter,
    TransferReleasedCatchValue,
    GainSelfValueAfterCatch,
    CancelNextHazard,
    ReleaseSelfToDrawTechniques,
    PreventTechniqueTargeting,
    ExchangeTechniqueAfterCatch,
    DiscardTechniqueOnAttach,
    ReleaseSelectedCreaturesOnAttach,
    IncreaseSelfWeightWithMatchingAttachedCreature,
    GrantSelectedTechniqueRecovery,
    DrawTechniqueOnAttach,
    SwapCreatureModesOnAttach,
    GainValueOnHazardCancelled,
    ReduceOtherMatchingCreatureWeight,
    QueueCreatureEncounterConcealment,
    GrantNextCreatureSkip,
    ReleaseMatchingBaitOnAttach,
    DrawTechniqueAfterCreatureRelease,
    SnagHeaviestUnarmoredCreature,
    QueueBaitWeightReduction,
    OptionalEventCreatureRelease,
    ScheduleCreatureTrail,
    ReleaseAttachedCreature,
    SkipHookedCreature,
    ClearCreatureConcealment,
    CancelCurrentHazard,
    SwitchCreatureMode,
    GrantActionLoadRelief,
    FilterTechniqueHand,
    QueuePrizeCatchBonus
}

public enum CardEffectTrigger
{
    Manual,
    WhenCaught,
    WhileAttached,
    WhenReleased,
    OnDescend,
    WhenSurfaceBegins,
    WhenAnotherCatchReleased,
    WhenNextMatchingCatchCaught,
    UntilNextEncounterResolved,
    WhileAttachedUntilAnotherCatchReleased,
    OnLaterBiomeStart,
    AfterAnotherCatchAttached,
    AfterHazardCancelled,
    OnEventResolution
}

public enum CardEffectTarget
{
    None,
    Self,
    HookedEncounter,
    CurrentEncounter,
    CatchChain,
    SpecificCaughtCard,
    FutureEncounters,
    NextDescend,
    SurfaceAttempt
}

public enum CaughtCardTargetMode
{
    PreviousMatching,
    NextMatching,
    FirstMatching,
    LastMatching
}

public enum CardEffectTone
{
    Neutral,
    Positive,
    Negative
}

public enum EncounterState
{
    None,
    Encountered,
    Hooked,
    Caught
}

[Serializable]
public sealed class CardEffectDefinition
{
    [SerializeField] private string effectId;
    [SerializeField] private string displayName;
    [SerializeField] private CardEffectType effectType;
    [SerializeField] private CardEffectTrigger trigger;
    [SerializeField] private CardEffectTarget target;
    [SerializeField] private CardEffectTone effectTone;
    [SerializeField] private int amount;
    [SerializeField] private string[] requiredTags = Array.Empty<string>();
    [SerializeField] private string grantedTag;
    [SerializeField] private string[] targetTags = Array.Empty<string>();
    [SerializeField] private CaughtCardTargetMode caughtCardTargetMode;
    [SerializeField] private CardDefinition replacementCard;
    [SerializeField] private bool expiresAfterUse;
    [SerializeField] private bool hasEventLifetime;
    [SerializeField] private EventEffectLifetime eventLifetime = EventEffectLifetime.UntilRunEnds();
    [TextArea(1, 3)]
    [SerializeField] private string reminderText;

    public string EffectId => effectId;
    public string DisplayName => displayName;
    public CardEffectType EffectType => effectType;
    public CardEffectTrigger Trigger => trigger;
    public CardEffectTarget Target => target;
    public CardEffectTone EffectTone => effectTone;
    public int Amount => amount;
    public string[] RequiredTags => requiredTags;
    public string GrantedTag => grantedTag;
    public string[] TargetTags => targetTags;
    public CaughtCardTargetMode CaughtCardTargetMode => caughtCardTargetMode;
    public CardDefinition ReplacementCard => replacementCard;
    public bool ExpiresAfterUse => expiresAfterUse;
    public EventEffectLifetime EventLifetime => hasEventLifetime ? eventLifetime : null;
    public string ReminderText => reminderText;

    /// <summary>
    /// Builds a readable effect summary for debug logs and active-effect inspection.
    /// </summary>
    public string BuildDebugSummary()
    {
        StringBuilder summary = new StringBuilder();
        summary.Append(string.IsNullOrWhiteSpace(effectId) ? effectType.ToString() : effectId);
        summary.Append(" | ");
        summary.Append(trigger);
        summary.Append(" -> ");
        summary.Append(target);

        if (effectTone != CardEffectTone.Neutral)
        {
            summary.Append(" | ");
            summary.Append(effectTone);
        }

        if (amount != 0)
        {
            summary.Append(" | Amount: ");
            summary.Append(amount);
        }

        if (requiredTags != null && requiredTags.Length > 0)
        {
            summary.Append(" | Tags: ");
            summary.Append(string.Join(", ", requiredTags));
        }

        if (target == CardEffectTarget.SpecificCaughtCard)
        {
            summary.Append(" | Select: ");
            summary.Append(caughtCardTargetMode);
        }

        if (replacementCard != null)
        {
            summary.Append(" | Replacement: ");
            summary.Append(replacementCard.DisplayName);
        }

        if (!string.IsNullOrWhiteSpace(reminderText))
        {
            summary.Append(" | ");
            summary.Append(reminderText);
        }

        return summary.ToString();
    }
}

public enum CoreActionType
{
    Descend,
    Release,
    Surface
}
