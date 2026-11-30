using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Black Market screen between Prepare the Reels and Set Sail: three contract offers drawn by the controller, one of which
/// the player signs before setting sail. The signed contract lifts, gains a warm glow and is stamped SIGNED;
/// the others dim. Commands go through the controller with the offer revision; this view never decides eligibility or rewards.
/// </summary>
public sealed class TackleBlackMarketView : MonoBehaviour, UnityEngine.EventSystems.ICancelHandler
{
    /// <summary>One authored contract card's native fields.</summary>
    [Serializable]
    public sealed class ContractCard
    {
        public Button button;
        public RectTransform lift;
        public GameObject dim, stamp, glow, partialRow, noPartial;
        public TMP_Text name, buyer, wanted, counting;
        public Image emblem;
        public TMP_Text partialNeed, partialReward, fullNeed, fullReward;
    }

    [SerializeField] private ContractCard[] cards = Array.Empty<ContractCard>();
    [SerializeField] private Button confirm, back;
    [SerializeField] private TMP_Text status, statusDetail;
    [SerializeField] private CanvasGroup blockedHarborContent;
    [SerializeField] private DeepwaterSoundPlayer sound;
    [Tooltip("Reference pixels the signed contract rises by.")]
    [SerializeField] private float signedLift = 12;
    private FishingRunController controller;
    private Func<bool> start;
    private Action cancel;
    private bool inputBlocked, previousInteractable, previousRaycasts;
    private Vector2[] restPositions = Array.Empty<Vector2>();
    public int SignedIndex { get; private set; } = -1;
    public bool IsOpen => gameObject.activeSelf;
    public int CardCount => cards.Length;
    public Button Confirm => confirm;

    /// <summary>Shows the controller's current offers; Set Sail starts the expedition, Back returns to Prepare the Reels.</summary>
    public void Open(FishingRunController owner, Func<bool> setSail, Action backOut)
    {
        if (owner == null || owner.RunActive) return;
        controller = owner; start = setSail; cancel = backOut; SignedIndex = -1;
        gameObject.SetActive(true);
        if (blockedHarborContent != null && !inputBlocked)
        {
            previousInteractable = blockedHarborContent.interactable; previousRaycasts = blockedHarborContent.blocksRaycasts;
            blockedHarborContent.interactable = blockedHarborContent.blocksRaycasts = false; inputBlocked = true;
        }
        if (restPositions.Length != cards.Length)
        {
            restPositions = new Vector2[cards.Length];
            for (int i = 0; i < cards.Length; i++) restPositions[i] = cards[i].lift.anchoredPosition;
        }
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].button.onClick.RemoveAllListeners(); cards[i].button.onClick.AddListener(() => Sign(index));
        }
        confirm.onClick.RemoveAllListeners(); confirm.onClick.AddListener(SetSail);
        back.onClick.RemoveAllListeners(); back.onClick.AddListener(Back);
        Refresh();
        if (UnityEngine.EventSystems.EventSystem.current != null)
            foreach (var card in cards) if (card.button.gameObject.activeInHierarchy && card.button.IsInteractable()) { card.button.Select(); break; }
    }

    /// <summary>Restores Harbor interaction and the cards' rest poses when closed or unloaded.</summary>
    private void OnDisable()
    {
        if (inputBlocked && blockedHarborContent != null)
        {
            blockedHarborContent.interactable = previousInteractable; blockedHarborContent.blocksRaycasts = previousRaycasts; inputBlocked = false;
        }
        for (int i = 0; i < cards.Length && i < restPositions.Length; i++) cards[i].lift.anchoredPosition = restPositions[i];
        controller = null; start = null; cancel = null;
    }

    /// <summary>Signs one offer through the controller (stale offers are rejected there).</summary>
    public void Sign(int index)
    {
        if (controller == null || !controller.TrySignBlackMarketContract(controller.BlackMarketOfferRevision, index)) return;
        bool changed = SignedIndex != index; SignedIndex = index;
        if (changed && sound != null) sound.Play(DeepwaterSoundCue.Stamp, 1.1f, -6);
        Refresh();
    }

    /// <summary>Sets sail with the signed contract; closes only when the expedition actually starts.</summary>
    private void SetSail()
    {
        if (controller == null || controller.SignedContract == null) return;
        var begin = start;
        if (begin != null && begin()) gameObject.SetActive(false);
    }

    /// <summary>Returns to Prepare the Reels without starting anything; the offers are redrawn next time.</summary>
    private void Back()
    {
        var backOut = cancel; gameObject.SetActive(false); backOut?.Invoke();
    }

    /// <summary>Supports the input module's cancel action from any focused control.</summary>
    public void OnCancel(UnityEngine.EventSystems.BaseEventData data) { Back(); data.Use(); }

    /// <summary>Binds each offer's native text and art, and the signed, passed-over and unsigned states.</summary>
    private void Refresh()
    {
        var offers = controller.BlackMarketOffers;
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i]; bool shown = i < offers.Count;
            card.button.gameObject.SetActive(shown);
            if (!shown) continue;
            var contract = offers[i];
            card.name.text = contract.DisplayName.ToUpperInvariant();
            card.buyer.text = contract.Buyer;
            card.wanted.text = contract.Wanted;
            card.counting.text = "COUNTS UNIQUE SPECIES";
            card.emblem.sprite = contract.Emblem; card.emblem.enabled = contract.Emblem != null;
            card.partialRow.SetActive(contract.HasPartial); card.noPartial.SetActive(!contract.HasPartial);
            if (contract.HasPartial) { card.partialNeed.text = Need(contract, contract.PartialThreshold); card.partialReward.text = "+" + contract.PartialBonusPercent + "%"; }
            card.fullNeed.text = Need(contract, contract.FullThreshold); card.fullReward.text = "+" + contract.FullBonusPercent + "%";
            bool signed = i == SignedIndex, passed = SignedIndex >= 0 && !signed;
            card.stamp.SetActive(signed); card.glow.SetActive(signed); card.dim.SetActive(passed);
            card.lift.anchoredPosition = restPositions[i] + (signed ? Vector2.up * signedLift : Vector2.zero);
        }
        var chosen = controller.SignedContract;
        confirm.interactable = chosen != null;
        // Dims the Set Sail plaque (artwork and caption together) until a contract is signed.
        var feedback = confirm.GetComponent<TackleButtonFeedback>(); if (feedback != null) feedback.RefreshAvailability();
        status.text = chosen != null ? "CONTRACT SIGNED" : "SIGN A CONTRACT";
        statusDetail.text = chosen != null ? chosen.DisplayName + "  ·  up to +" + chosen.FullBonusPercent + "% haul" : "Choose one buyer to set sail";
    }

    /// <summary>The requirement in plain words for a threshold: unique species of a tag, different tags, or the named tags.</summary>
    public static string Need(BlackMarketContractDefinition contract, int threshold)
    {
        switch (contract.Requirement)
        {
            case BlackMarketRequirement.SpeciesWithTag: return threshold + " " + contract.Tags[0] + (threshold == 1 ? " species" : " species");
            case BlackMarketRequirement.DistinctTags: return threshold + " different tags";
            default: return threshold >= contract.Tags.Length ? string.Join(" + ", contract.Tags) : threshold + " of " + string.Join(", ", contract.Tags);
        }
    }
}
