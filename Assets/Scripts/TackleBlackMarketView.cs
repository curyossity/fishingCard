using System;
using System.Linq;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Black Market screen between the Harbor's shop and Set Sail: three contract offers drawn by the controller, one of which
/// the player signs before setting sail. Every offer starts dimmed; the chosen contract brightens, lifts and is outlined in the
/// shop's selection yellow (the same thin outline as a selected item in the tackle shop) while the others stay dimmed. Set Sail stamps it SIGNED: the stamp slams down
/// with a thud and a jolt of the card, the result holds for a moment, and only then does the expedition start (it cannot be
/// skipped; under reduced motion the stamp simply appears). Commands go through the controller with the
/// offer revision; this view never decides eligibility or rewards.
/// </summary>
public sealed class TackleBlackMarketView : MonoBehaviour, UnityEngine.EventSystems.ICancelHandler
{
    /// <summary>One contract card: its painted bill, or the native bill and fields for a contract without one.</summary>
    [Serializable]
    public sealed class ContractCard
    {
        public Button button;
        public RectTransform lift;
        public GameObject dim, stamp, signedOutline;
        [Tooltip("The contract's painted bill, shown in place of the native face when the contract has one.")]
        public Image paintedBill;
        [Tooltip("The native bill frame and its text, emblem and seal.")]
        public GameObject nativeFace;
        public TMP_Text name, buyer, wanted, counting;
        public Image emblem;
        public TMP_Text need, reward;
    }

    [SerializeField] private ContractCard[] cards = Array.Empty<ContractCard>();
    [Tooltip("The signed contract's selection ring for the native bill and for the painted bills (traced on their shared torn " +
        "edge); both are drawn in the same rectangle.")]
    [SerializeField] private Sprite nativeOutline, paintedOutline;
    [SerializeField] private Button confirm, back;
    [Tooltip("The footer between Back and Set Sail: the chosen buyer's name, and its bonus to the total haul (empty until a buyer is chosen).")]
    [SerializeField] private TMP_Text status, statusDetail;
    [Header("Footer buttons")]
    [Tooltip("Back's painted lettering, tinted gold under the pointer or keyboard focus.")]
    [SerializeField] private Image backLabel;
    [SerializeField] private Color backHover = new Color32(255, 204, 98, 255);
    [Tooltip("Set Sail's face: its resting plate until a buyer is chosen, then its lit plate with a brighter caption.")]
    [SerializeField] private Image sailFace;
    [SerializeField] private Sprite sailRest, sailActive;
    [SerializeField] private TMP_Text sailCaption;
    [SerializeField] private Color sailCaptionRest = new Color32(233, 220, 177, 255), sailCaptionActive = new Color32(255, 240, 204, 255);
    [SerializeField] private CanvasGroup blockedHarborContent;
    [SerializeField] private DeepwaterSoundPlayer sound;
    [Tooltip("Reference pixels the signed contract rises by.")]
    [SerializeField] private float signedLift = 12;
    [Header("Signing stamp")]
    [Tooltip("Seconds the stamp takes to fall onto the contract, and seconds the stamped result holds before setting sail.")]
    [SerializeField, Min(0)] private float stampFall = .18f, stampHold = .75f;
    [Tooltip("How large the stamp starts its fall (times its size), and how far it twists as it lands, in degrees.")]
    [SerializeField, Min(1)] private float stampStartScale = 2.4f;
    [SerializeField] private float stampTwist = -16;
    [Tooltip("Reference pixels the card jolts by on impact, and seconds the jolt takes to die away.")]
    [SerializeField, Min(0)] private float joltPixels = 6, joltSeconds = .2f;
    [Tooltip("Seconds the stamped result holds under reduced motion.")]
    [SerializeField, Min(0)] private float reducedMotionHold = .45f;
    private FishingRunController controller;
    private Func<bool> start;
    private Action cancel;
    private bool inputBlocked, previousInteractable, previousRaycasts;
    private Vector2[] restPositions = Array.Empty<Vector2>();
    public int SignedIndex { get; private set; } = -1;
    /// <summary>True from Set Sail until the expedition starts: the stamp is falling or the stamped result is holding.</summary>
    public bool Stamping { get; private set; }
    /// <summary>The contract that carries the SIGNED stamp, or -1 while none has been stamped.</summary>
    public int StampedIndex { get; private set; } = -1;
    private Coroutine stamping;
    private Vector3 stampScale; private Quaternion stampRotation; private Color stampColor; private bool stampPoseCaptured;
    public bool IsOpen => gameObject.activeSelf;
    public int CardCount => cards.Length;
    public Button Confirm => confirm;

    /// <summary>Shows the controller's current offers; Set Sail starts the expedition, Back returns to the shop.</summary>
    public void Open(FishingRunController owner, Func<bool> setSail, Action backOut)
    {
        if (owner == null || owner.RunActive) return;
        controller = owner; start = setSail; cancel = backOut; SignedIndex = -1; StampedIndex = -1;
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
        if (stamping != null) { StopCoroutine(stamping); stamping = null; }
        Stamping = false; RestoreStamps();
        controller = null; start = null; cancel = null;
    }

    /// <summary>Chooses one offer through the controller (stale offers are rejected there); it is stamped on Set Sail.</summary>
    public void Sign(int index)
    {
        if (Stamping || controller == null || !controller.TrySignBlackMarketContract(controller.BlackMarketOfferRevision, index)) return;
        SignedIndex = index;
        Refresh();
    }

    /// <summary>Stamps the chosen contract, then sets sail once the stamp has landed and held. Pressed again while stamping, it
    /// does nothing: the stamp cannot be skipped.</summary>
    private void SetSail()
    {
        if (Stamping) return;
        if (controller == null || controller.SignedContract == null || SignedIndex < 0) return;
        Stamping = true;
        stamping = StartCoroutine(StampThenSail());
    }

#if UNITY_EDITOR
    /// <summary>Validation only: finishes the signing at once (the stamp lands, the jolt ends) and sets sail. Players cannot.</summary>
    public void CompleteSigning()
    {
        if (!Stamping) return;
        if (stamping != null) StopCoroutine(stamping);
        stamping = null; Stamping = false;
        RestoreStamps(); cards[StampedIndex].lift.anchoredPosition = restPositions[StampedIndex] + Vector2.up * signedLift;
        Embark();
    }
#endif

    /// <summary>The stamp falls onto the chosen contract (large, faint and twisted to its resting pose), thuds and jolts the
    /// card, then the stamped result holds before setting sail. Runs on the unscaled clock.</summary>
    private IEnumerator StampThenSail()
    {
        StampedIndex = SignedIndex; Refresh();
        var card = cards[StampedIndex]; var stamp = (RectTransform)card.stamp.transform; var image = card.stamp.GetComponent<Image>();
        CaptureStampPose(stamp, image);
        bool reduced = LandingScoreRush.ReducedMotionPreferred;
        if (!reduced)
        {
            for (float t = 0; t < stampFall; t += Time.unscaledDeltaTime)
            {
                float u = t / stampFall, fall = u * u * u;                                  // accelerating into the paper
                stamp.localScale = stampScale * Mathf.Lerp(stampStartScale, 1, fall);
                stamp.localRotation = stampRotation * Quaternion.Euler(0, 0, Mathf.Lerp(stampTwist, 0, fall));
                image.color = new Color(stampColor.r, stampColor.g, stampColor.b, stampColor.a * Mathf.Clamp01(u * 2.5f));
                yield return null;
            }
        }
        RestoreStamps();
        if (sound != null) sound.Play(DeepwaterSoundCue.Stamp, 1.1f, -6);
        var rest = restPositions[StampedIndex] + Vector2.up * signedLift;
        if (!reduced)
        {
            for (float t = 0; t < joltSeconds; t += Time.unscaledDeltaTime)
            {
                float fade = 1 - t / joltSeconds;
                card.lift.anchoredPosition = rest + new Vector2(Mathf.Sin(t * 95) * .5f, -Mathf.Abs(Mathf.Cos(t * 70))) * joltPixels * fade * fade;
                yield return null;
            }
        }
        card.lift.anchoredPosition = rest;
        for (float t = 0, hold = reduced ? reducedMotionHold : stampHold; t < hold; t += Time.unscaledDeltaTime) yield return null;
        stamping = null; Stamping = false;
        Embark();
    }

    /// <summary>Starts the expedition with the signed contract; closes only when it actually starts, otherwise the stamp is
    /// lifted again and the choice stays open.</summary>
    private void Embark()
    {
        var begin = start;
        if (begin != null && begin()) { gameObject.SetActive(false); return; }
        StampedIndex = -1; Refresh();
    }

    /// <summary>Remembers the stamp's authored pose once, so every animation returns it exactly there.</summary>
    private void CaptureStampPose(RectTransform stamp, Image image)
    {
        if (stampPoseCaptured) return;
        stampScale = stamp.localScale; stampRotation = stamp.localRotation; stampColor = image.color; stampPoseCaptured = true;
    }

    /// <summary>Puts every card's stamp back in its authored pose.</summary>
    private void RestoreStamps()
    {
        if (!stampPoseCaptured) return;
        foreach (var card in cards)
        {
            var stamp = (RectTransform)card.stamp.transform;
            stamp.localScale = stampScale; stamp.localRotation = stampRotation; card.stamp.GetComponent<Image>().color = stampColor;
        }
    }

    /// <summary>Returns to the shop without starting anything; the offers are redrawn next time. Ignored while
    /// the chosen contract is being stamped.</summary>
    private void Back()
    {
        if (Stamping) return;
        var backOut = cancel; gameObject.SetActive(false); backOut?.Invoke();
    }

    /// <summary>Supports the input module's cancel action from any focused control.</summary>
    public void OnCancel(UnityEngine.EventSystems.BaseEventData data) { Back(); data.Use(); }

    /// <summary>Tints Back's lettering gold while the pointer is over it or keyboard/gamepad navigation holds it, white otherwise.</summary>
    private void Update()
    {
        if (backLabel == null || back == null) return;
        var feedback = back.GetComponent<TackleButtonFeedback>();
        bool lit = feedback != null && back.IsInteractable() && (feedback.Hovered || feedback.NavigationFocused);
        var tint = lit ? backHover : Color.white;
        if (backLabel.color != tint) backLabel.color = tint;
    }

    /// <summary>Binds each offer's painted bill (or native text and art), and the signed, passed-over and unsigned states.</summary>
    private void Refresh()
    {
        var offers = controller.BlackMarketOffers;
        for (int i = 0; i < cards.Length; i++)
        {
            var card = cards[i]; bool shown = i < offers.Count;
            card.button.gameObject.SetActive(shown);
            if (!shown) continue;
            var contract = offers[i];
            bool painted = contract.Bill != null;
            card.paintedBill.sprite = contract.Bill; card.paintedBill.enabled = painted; card.nativeFace.SetActive(!painted);
            card.signedOutline.GetComponent<Image>().sprite = painted ? paintedOutline : nativeOutline;
            card.name.text = contract.DisplayName.ToUpperInvariant();
            card.buyer.text = contract.Buyer;
            card.wanted.text = contract.Wanted;
            card.counting.text = Counting(contract);
            card.emblem.sprite = contract.Emblem; card.emblem.enabled = contract.Emblem != null;
            card.need.text = Need(contract); card.reward.text = "+" + contract.BonusPercent + "%";
            // Only the chosen contract is lit; before a choice every offer waits dimmed.
            bool signed = i == SignedIndex;
            card.stamp.SetActive(i == StampedIndex); card.signedOutline.SetActive(signed); card.dim.SetActive(!signed);
            card.button.interactable = !Stamping;
            card.lift.anchoredPosition = restPositions[i] + (signed ? Vector2.up * signedLift : Vector2.zero);
        }
        var chosen = controller.SignedContract;
        confirm.interactable = chosen != null;
        back.interactable = !Stamping;
        // Dims the Set Sail plaque (artwork and caption together) until a contract is signed.
        var feedback = confirm.GetComponent<TackleButtonFeedback>(); if (feedback != null) feedback.RefreshAvailability();
        // Set Sail lights up once a buyer is chosen; the feedback above already dims it while it is unavailable.
        if (sailFace != null) sailFace.sprite = chosen != null && sailActive != null ? sailActive : sailRest;
        if (sailCaption != null) sailCaption.color = chosen != null ? sailCaptionActive : sailCaptionRest;
        // Between Back and Set Sail: the chosen buyer and what its contract adds to the total haul; empty until one is chosen.
        status.text = chosen != null ? chosen.DisplayName.ToUpperInvariant() : "";
        statusDetail.text = chosen != null ? "+" + chosen.BonusPercent + "% TOTAL HAUL" : "";
    }

    /// <summary>The requirement in plain words, as it reads on the bill.</summary>
    public static string Need(BlackMarketContractDefinition contract)
    {
        int n = contract.Threshold; string tag = contract.Tags.Length > 0 ? contract.Tags[0] : "";
        switch (contract.Requirement)
        {
            case BlackMarketRequirement.SpeciesWithTag: return n + " " + tag + " species";
            case BlackMarketRequirement.DistinctTags: return n >= CreatureTagVocabulary.All.Length ? "All " + n + " tags" : n + " different tags";
            case BlackMarketRequirement.EachTag: return string.Join(" + ", contract.Tags.Select(t => n + " " + t));
            case BlackMarketRequirement.DistinctSpecies: return n + " different species";
            case BlackMarketRequirement.SpeciesOfRarity: return n + " " + contract.Rarity + " species";
            case BlackMarketRequirement.SpeciesAtLevel: return "1 species at Lv " + n;
            case BlackMarketRequirement.AdjacentTag: return n + " " + tag + " side by side";
            default: return "";
        }
    }

    /// <summary>How the contract reads the rig, for the bill's counting chip.</summary>
    public static string Counting(BlackMarketContractDefinition contract)
    {
        switch (contract.Requirement)
        {
            case BlackMarketRequirement.SpeciesOfRarity: return contract.Rarity == CardRarity.Legendary ? "COUNTS LEGENDARY SPECIES" : "COUNTS " + contract.Rarity.ToString().ToUpperInvariant() + " OR RARER";
            case BlackMarketRequirement.SpeciesAtLevel: return "COUNTS UPGRADE LEVELS";
            case BlackMarketRequirement.AdjacentTag: return "COUNTS RIG POSITIONS";
            default: return "COUNTS UNIQUE SPECIES";
        }
    }
}
