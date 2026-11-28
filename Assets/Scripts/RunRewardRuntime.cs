using System;
using UnityEngine;

[Serializable]
public sealed class RunRewardRuntime
{
    [Min(0)]
    [SerializeField] private int goldPerHaulValue = 1;
    [SerializeField] private int totalGold;
    [SerializeField] private int lastGoldAwarded;

    public int GoldPerHaulValue => goldPerHaulValue;
    public int TotalGold => totalGold;
    public int LastGoldAwarded => lastGoldAwarded;

    /// <summary>Restores the authoritative balance after loading or committing a progression transaction.</summary>
    public void RestoreBalance(int amount) { totalGold = Math.Max(0, amount); }

    /// <summary>
    /// Converts a completed result's payout (the resolved haul plus any Black Market bonus) into Gold and adds it to the wallet.
    /// </summary>
    public int AwardGold(FishingRunResult result)
    {
        if (result != null && result.RewardClaimed) return 0;
        if (result == null || !result.HasResult)
        {
            lastGoldAwarded = 0;
            return 0;
        }

        lastGoldAwarded = Mathf.Max(0, result.Payout * goldPerHaulValue);
        totalGold += lastGoldAwarded;
        result.RecordGoldAward(lastGoldAwarded);
        return lastGoldAwarded;
    }

    /// <summary>
    /// Spends Gold when the wallet can cover the requested non-negative amount.
    /// </summary>
    public bool TrySpendGold(int amount)
    {
        int safeAmount = Mathf.Max(0, amount);

        if (totalGold < safeAmount)
        {
            return false;
        }

        totalGold -= safeAmount;
        return true;
    }

    /// <summary>
    /// Clears the previous run's award while preserving accumulated Gold.
    /// </summary>
    public void BeginRun()
    {
        lastGoldAwarded = 0;
    }
}
