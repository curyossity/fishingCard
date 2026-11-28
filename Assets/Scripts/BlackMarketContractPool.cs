using System;
using UnityEngine;

/// <summary>The contracts the Black Market can offer and how many it offers before each expedition.</summary>
[CreateAssetMenu(menuName = "Fishing Cards/Black Market Contract Pool", fileName = "BlackMarketContractPool")]
public sealed class BlackMarketContractPool : ScriptableObject
{
    [SerializeField] private BlackMarketContractDefinition[] contracts = Array.Empty<BlackMarketContractDefinition>();
    [SerializeField, Min(1)] private int offerCount = 3;
    public BlackMarketContractDefinition[] Contracts => contracts ?? Array.Empty<BlackMarketContractDefinition>();
    public int OfferCount => offerCount;

#if UNITY_EDITOR
    /// <summary>Editor authoring: replaces the pool.</summary>
    public void Author(BlackMarketContractDefinition[] pool, int offers) { contracts = pool; offerCount = offers; }
#endif
}
