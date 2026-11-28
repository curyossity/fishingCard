using System;
using UnityEngine;

[Serializable]
public sealed class FishingRunResult
{
    [SerializeField] private CardInstance[] haul = Array.Empty<CardInstance>();
    [SerializeField] private CardInstance[] releasedCatches = Array.Empty<CardInstance>();
    [SerializeField] private CardInstance[] lostCatches = Array.Empty<CardInstance>();
    [SerializeField] private int haulValue;
    [SerializeField] private int goldAwarded;
    [SerializeField] private int surfaceDepth;
    [SerializeField] private int surfaceLineLoad;
    [SerializeField] private int lineCapacity;
    [SerializeField] private bool wasOverloaded;
    [SerializeField] private bool endedByLineBreak;
    [SerializeField] private bool hasResult;
    [SerializeField] private bool endedByLandingFailure;
    [SerializeField] private bool rewardClaimed;
    [SerializeField] private string blackMarketContract = "";
    [SerializeField] private int blackMarketPercent;
    [SerializeField] private int blackMarketBonus;

    public CardInstance[] Haul => haul;
    public CardInstance[] ReleasedCatches => releasedCatches;
    public CardInstance[] LostCatches => lostCatches;
    public int HaulValue => haulValue;
    public int GoldAwarded => goldAwarded;
    public int SurfaceDepth => surfaceDepth;
    public int SurfaceLineLoad => surfaceLineLoad;
    public int LineCapacity => lineCapacity;
    public bool WasOverloaded => wasOverloaded;
    public bool EndedByLineBreak => endedByLineBreak;
    public bool HasResult => hasResult;
    public bool EndedByLandingFailure => endedByLandingFailure;
    public bool RewardClaimed => rewardClaimed;
    /// <summary>The settled Black Market contract's name (empty when none was signed), its reached percentage and rounded-up bonus.</summary>
    public string BlackMarketContract => blackMarketContract ?? "";
    public int BlackMarketPercent => blackMarketPercent;
    public int BlackMarketBonus => blackMarketBonus;
    /// <summary>Everything this result pays: the normal haul plus any Black Market bonus.</summary>
    public int Payout => (int)Math.Min(int.MaxValue, (long)haulValue + blackMarketBonus);

    /// <summary>Snapshots the full role-aware haul before rig cleanup, with no capacity, overload or failed-creature penalty.</summary>
    public void RecordLandingFailure(CardInstance[] accumulatedHaul, int depth)
    {
        Record(accumulatedHaul, Array.Empty<CardInstance>(), Array.Empty<CardInstance>(), depth, 0, 0, false);
        endedByLandingFailure = true;
    }

    /// <summary>
    /// Records the surviving haul, removal histories, and run values when a run reaches Surface or the line breaks.
    /// </summary>
    public void Record(
        CardInstance[] successfulHaul,
        CardInstance[] releasedDuringRun,
        CardInstance[] lostDuringRun,
        int depth,
        int load,
        int capacity,
        bool lineBroke)
    {
        haul = CopyCards(successfulHaul);
        endedByLandingFailure = false; rewardClaimed = false; goldAwarded = 0;
        blackMarketContract = ""; blackMarketPercent = 0; blackMarketBonus = 0;
        releasedCatches = CopyCards(releasedDuringRun);
        lostCatches = CopyCards(lostDuringRun);
        haulValue = CalculateValue(haul);
        surfaceDepth = depth;
        surfaceLineLoad = load;
        lineCapacity = capacity;
        wasOverloaded = surfaceLineLoad > lineCapacity;
        endedByLineBreak = lineBroke;
        hasResult = true;
    }

    /// <summary>Records the settled Black Market contract before the payout is awarded; the normal haul value is unchanged.</summary>
    public void RecordBlackMarket(BlackMarketSettlement settlement)
    {
        if (rewardClaimed || settlement.Contract == null) return;
        blackMarketContract = settlement.Contract.DisplayName; blackMarketPercent = settlement.Progress.BonusPercent;
        blackMarketBonus = Math.Max(0, settlement.Bonus);
    }

    /// <summary>
    /// Stores the currency granted for this completed Surface result.
    /// </summary>
    public void RecordGoldAward(int amount)
    {
        goldAwarded = Mathf.Max(0, amount);
        rewardClaimed = true;
    }

    /// <summary>
    /// Clears the previous Surface result when a new run begins.
    /// </summary>
    public void Reset()
    {
        haul = Array.Empty<CardInstance>();
        releasedCatches = Array.Empty<CardInstance>();
        lostCatches = Array.Empty<CardInstance>();
        haulValue = 0;
        goldAwarded = 0;
        surfaceDepth = 0;
        surfaceLineLoad = 0;
        lineCapacity = 0;
        wasOverloaded = false;
        endedByLineBreak = false;
        hasResult = false;
        endedByLandingFailure = rewardClaimed = false;
        blackMarketContract = ""; blackMarketPercent = 0; blackMarketBonus = 0;
    }

    /// <summary>
    /// Copies catch instances into a separate result snapshot.
    /// </summary>
    private static CardInstance[] CopyCards(CardInstance[] cards)
    {
        CardInstance[] source = cards ?? Array.Empty<CardInstance>();
        CardInstance[] result = new CardInstance[source.Length];

        for (int i = 0; i < source.Length; i++)
        {
            result[i] = source[i]?.CreateSnapshot();
        }

        return result;
    }

    /// <summary>
    /// Calculates the role-aware haul value of all non-null attachments.
    /// </summary>
    private static int CalculateValue(CardInstance[] cards)
    {
        int totalValue = 0;

        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] != null)
            {
                totalValue += cards[i].HaulValueContribution;
            }
        }

        return totalValue;
    }
}
