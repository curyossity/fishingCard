using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Black Market: before an expedition the Harbor draws three eligible contract offers (a dedicated random stream, never the
/// expedition's), the player signs one, and it stays active for the whole expedition. At expedition end, on success or
/// failure, it is settled on the rig as it stands and its rounded-up bonus is added to the payout. It never changes reels,
/// rarity, Landing or the expedition's outcome.
/// </summary>
public sealed partial class FishingRunController
{
    [Header("Black Market")]
    [SerializeField] private BlackMarketContractPool blackMarketPool;
    private BlackMarketContractDefinition[] blackMarketOffers = Array.Empty<BlackMarketContractDefinition>();
    private long blackMarketOfferRevision;
    private BlackMarketContractDefinition signedContract, expeditionContract;
    private BlackMarketSettlement lastBlackMarketSettlement;
    private System.Random blackMarketRandom;

    public bool UsesBlackMarket => blackMarketPool != null && blackMarketPool.Contracts.Length > 0;
    public BlackMarketContractPool BlackMarketPool => blackMarketPool;
    /// <summary>The current offers before an expedition; empty once it starts.</summary>
    public IReadOnlyList<BlackMarketContractDefinition> BlackMarketOffers => Array.AsReadOnly(blackMarketOffers);
    public long BlackMarketOfferRevision => blackMarketOfferRevision;
    /// <summary>The offer signed for the next expedition (before it starts).</summary>
    public BlackMarketContractDefinition SignedContract => signedContract;
    /// <summary>The contract the running expedition is pursuing, or null.</summary>
    public BlackMarketContractDefinition ActiveContract => runActive ? expeditionContract : null;
    /// <summary>The active contract's standing against the creatures attached to the rig right now.</summary>
    public BlackMarketProgress ActiveContractProgress => BlackMarketRuntime.Evaluate(ActiveContract, rig.Members.Select(m => m?.Definition));
    /// <summary>The contract settled when the last expedition ended (no contract when none was signed).</summary>
    public BlackMarketSettlement LastBlackMarketSettlement => lastBlackMarketSettlement;
    /// <summary>The last expedition's whole payout: its normal haul plus any Black Market bonus.</summary>
    public int LastPayout => lastSurfaceResult.Payout;

    /// <summary>The species the player can find this expedition: the starting biome's standard pool, honouring unlocks.</summary>
    public CardDefinition[] BlackMarketAvailableSpecies() =>
        SlotCreatureSelector.EligiblePool(startingBiome?.GetStandardCreaturePool(), startingBiome?.BiomeId, IsSlotCreatureUnlocked);

    /// <summary>
    /// Draws a fresh set of offers before an expedition and clears any earlier signature. Returns false (and offers nothing)
    /// while an expedition runs, without a pool, or when no contract is achievable with the available species.
    /// </summary>
    public bool TryOpenBlackMarket()
    {
        if (runActive || !UsesBlackMarket) return false;
        foreach (var contract in blackMarketPool.Contracts)
        {
            string error = contract != null ? contract.Validate() : "Black Market pool has an empty entry.";
            if (error != null) Debug.LogWarning("Black Market contract skipped: " + error, this);
        }
        blackMarketRandom ??= new System.Random(useRandomSeed ? Environment.TickCount ^ 0x4B1D : randomSeed ^ 0x4B1D);
        blackMarketOffers = BlackMarketRuntime.Offer(blackMarketPool, BlackMarketAvailableSpecies(), blackMarketRandom);
        blackMarketOfferRevision++;
        signedContract = null;
        return blackMarketOffers.Length > 0;
    }

    /// <summary>Signs one of the current offers for the next expedition; stale or out-of-range requests are rejected.</summary>
    public bool TrySignBlackMarketContract(long offerRevision, int index)
    {
        if (runActive || offerRevision != blackMarketOfferRevision || index < 0 || index >= blackMarketOffers.Length) return false;
        signedContract = blackMarketOffers[index];
        return true;
    }

    /// <summary>Moves the signed offer onto the starting expedition and retires the offers.</summary>
    private void BeginBlackMarketExpedition()
    {
        expeditionContract = signedContract;
        signedContract = null; blackMarketOffers = Array.Empty<BlackMarketContractDefinition>(); blackMarketOfferRevision++;
        lastBlackMarketSettlement = default;
    }

    /// <summary>
    /// Settles the active contract on the rig as it stands against the resolved normal haul and records the bonus on the
    /// result, before the payout is awarded. Called on both expedition endings.
    /// </summary>
    private void SettleBlackMarket()
    {
        if (expeditionContract == null) { lastBlackMarketSettlement = default; return; }
        lastBlackMarketSettlement = BlackMarketRuntime.Settle(expeditionContract, rig.Members.Select(m => m?.Definition), lastSurfaceResult.HaulValue);
        lastSurfaceResult.RecordBlackMarket(lastBlackMarketSettlement);
        expeditionContract = null;
    }
}
