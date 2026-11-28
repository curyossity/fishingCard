using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The signed contract during an expedition: a leather bookmark ear on the right edge of the screen carrying the wax seal and
/// the progress count. Pressing the ear slides the contract out of it (it grows from the ear with a slight tilt that settles as
/// it eases into place); pressing the ear or the contract again tucks it back in. Reduced motion fades instead. Renders
/// controller state only, runs on unscaled time, and restores its rest pose (closed) whenever it is hidden or disabled.
/// </summary>
public sealed class BlackMarketTracker : MonoBehaviour
{
    [SerializeField] private Button ear;
    [SerializeField] private TMP_Text earCount;
    [SerializeField] private Button card;
    [SerializeField] private RectTransform cardRect;
    [SerializeField] private CanvasGroup cardGroup;
    [SerializeField] private TMP_Text title, buyer, wanted, counting, partialNeed, partialReward, fullNeed, fullReward, progress;
    [SerializeField] private Image emblem;
    [SerializeField] private GameObject partialRow, noPartial;
    [SerializeField] private Image partialMark, fullMark;
    [Tooltip("Seconds the contract takes to slide out of (or back into) the ear.")]
    [SerializeField, Min(.05f)] private float slideSeconds = .3f;
    [Tooltip("Scale and tilt (degrees) of the contract while it is still tucked in the ear.")]
    [SerializeField] private float tuckedScale = .14f, tuckedTilt = 9;
    private Vector2 openPosition, tuckedPosition;
    private bool captured, open;
    private float openness;
    public bool Showing => ear != null && ear.gameObject.activeSelf;
    public bool IsOpen => open;
    /// <summary>0 when tucked in the ear, 1 fully out (eased).</summary>
    public float Openness => openness;
    public string Note => earCount != null ? earCount.text : "";
    public Button Ear => ear;

    /// <summary>The ear's progress count: the bonus secured once a tier is reached, else the count toward the full threshold.</summary>
    public static string NoteFor(BlackMarketProgress progress) => progress.Tier != BlackMarketTier.None
        ? "+" + progress.BonusPercent + "%" : progress.Count + "/" + progress.Target;

    /// <summary>The contract's progress line: the unique-species count and what it has secured so far.</summary>
    public static string ProgressFor(BlackMarketProgress progress) => progress.Count + " / " + progress.Target
        + (progress.Tier == BlackMarketTier.Full ? "  ·  FULL +" + progress.BonusPercent + "%" : progress.Tier == BlackMarketTier.Partial ? "  ·  +" + progress.BonusPercent + "% secured" : "");

    /// <summary>Eased slide progress (ease-out cubic); exposed for the checks.</summary>
    public static float Ease(float t) { t = Mathf.Clamp01(t); return 1 - (1 - t) * (1 - t) * (1 - t); }

    private void Awake() { Capture(); }

    private void Capture()
    {
        if (captured || cardRect == null || ear == null) return;
        openPosition = cardRect.anchoredPosition;
        var earRect = (RectTransform)ear.transform;
        // The tucked pose centres the card (its pivot is its centre) on the ear, in the card's parent space; the parent's
        // top-left pivot matches the card's top-left anchor, so local coordinates are anchored positions.
        tuckedPosition = cardRect.parent.InverseTransformPoint(earRect.TransformPoint(earRect.rect.center));
        ear.onClick.RemoveAllListeners(); ear.onClick.AddListener(Toggle);
        if (card != null) { card.onClick.RemoveAllListeners(); card.onClick.AddListener(Toggle); }
        captured = true;
    }

    /// <summary>Shows the running expedition's contract on the ear (and in the card), or hides both when there is none.</summary>
    public void Present(FishingRunController controller)
    {
        Capture();
        var contract = controller != null ? controller.ActiveContract : null;
        if (contract == null) { Hide(); return; }
        if (!ear.gameObject.activeSelf) ear.gameObject.SetActive(true);
        var state = controller.ActiveContractProgress;
        earCount.text = NoteFor(state);
        title.text = contract.DisplayName.ToUpperInvariant();
        buyer.text = contract.Buyer; wanted.text = contract.Wanted; counting.text = "COUNTS UNIQUE SPECIES";
        emblem.sprite = contract.Emblem; emblem.enabled = contract.Emblem != null;
        partialRow.SetActive(contract.HasPartial); noPartial.SetActive(!contract.HasPartial);
        if (contract.HasPartial) { partialNeed.text = TackleBlackMarketView.Need(contract, contract.PartialThreshold); partialReward.text = "+" + contract.PartialBonusPercent + "%"; }
        fullNeed.text = TackleBlackMarketView.Need(contract, contract.FullThreshold); fullReward.text = "+" + contract.FullBonusPercent + "%";
        partialMark.enabled = state.Tier != BlackMarketTier.None; fullMark.enabled = state.Tier == BlackMarketTier.Full;
        progress.text = ProgressFor(state);
    }

    /// <summary>Slides the contract out of the ear, or tucks it back in.</summary>
    public void Toggle()
    {
        if (!Showing) return;
        open = !open;
        if (open && !cardRect.gameObject.activeSelf) cardRect.gameObject.SetActive(true);
    }

    private void Update()
    {
        if (!captured || cardRect == null || !cardRect.gameObject.activeSelf) return;
#if UNITY_EDITOR
        if (held) return;
#endif
        float step = Time.unscaledDeltaTime / slideSeconds;
        openness = Mathf.MoveTowards(openness, open ? 1 : 0, step);
        Render();
        if (!open && openness <= 0) Rest(); // Fully tucked away: hide the card and restore its authored transform.
    }

    /// <summary>Poses the card for the current openness: from the ear (small, tilted, transparent) to its open place.</summary>
    private void Render()
    {
        float e = Ease(openness);
        bool reduced = LandingScoreRush.ReducedMotionPreferred;
        cardGroup.alpha = reduced ? openness : Mathf.Clamp01(e * 1.6f);
        cardGroup.blocksRaycasts = cardGroup.interactable = open;
        if (reduced) { cardRect.anchoredPosition = openPosition; cardRect.localScale = Vector3.one; cardRect.localRotation = Quaternion.identity; return; }
        cardRect.anchoredPosition = Vector2.LerpUnclamped(tuckedPosition, openPosition, e);
        cardRect.localScale = Vector3.one * Mathf.LerpUnclamped(tuckedScale, 1, e);
        cardRect.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(tuckedTilt, 0, e));
    }

    /// <summary>Snaps to the rest pose (tucked in, card hidden) and hides the ear.</summary>
    private void Hide()
    {
        if (ear != null && ear.gameObject.activeSelf) ear.gameObject.SetActive(false);
        Rest();
    }

    /// <summary>Tucks the contract in immediately and restores its authored transform.</summary>
    private void Rest()
    {
        open = false; openness = 0;
        if (!captured || cardRect == null) return;
        cardRect.anchoredPosition = openPosition; cardRect.localScale = Vector3.one; cardRect.localRotation = Quaternion.identity;
        if (cardGroup != null) { cardGroup.alpha = 0; cardGroup.blocksRaycasts = cardGroup.interactable = false; }
        cardRect.gameObject.SetActive(false);
    }

    /// <summary>A hidden phase drops its ear and tucks the contract away; the next Present shows it again if a contract is active.</summary>
    private void OnDisable() { Hide(); }

#if UNITY_EDITOR
    private bool held;
    /// <summary>Editor review only: holds the slide at an exact openness so a capture samples the intended pose.</summary>
    public void HoldAt(float value) { held = true; openness = Mathf.Clamp01(value); Render(); }
    /// <summary>Editor review only: resumes the slide.</summary>
    public void Release() { held = false; }
#endif
}
