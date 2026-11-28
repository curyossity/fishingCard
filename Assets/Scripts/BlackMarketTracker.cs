using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The signed contract during an expedition, as a drawer on the right edge of the screen: a leather bookmark ear (wax seal and
/// progress count) attached to the contract's left edge, with the contract waiting just off-screen behind it. Pressing the ear
/// slides the ear and the whole contract in together, just far enough for the contract to sit fully on screen; pressing the
/// ear or the contract slides them back out. Eased on unscaled time; reduced motion snaps. Renders controller state only and
/// restores its rest pose (closed) whenever it is hidden or disabled.
/// </summary>
public sealed class BlackMarketTracker : MonoBehaviour
{
    [SerializeField] private RectTransform drawer;
    [SerializeField] private Button ear;
    [SerializeField] private TMP_Text earCount;
    [SerializeField] private Button card;
    [SerializeField] private RectTransform cardRect;
    [SerializeField] private CanvasGroup cardGroup;
    [SerializeField] private Image shadow;
    [SerializeField] private TMP_Text title, buyer, wanted, counting, partialNeed, partialReward, fullNeed, fullReward, progress;
    [SerializeField] private Image emblem;
    [SerializeField] private GameObject partialRow, noPartial;
    [SerializeField] private Image partialMark, fullMark;
    [Tooltip("Reference pixels the drawer travels left to bring the whole contract on screen.")]
    [SerializeField, Min(0)] private float travel = 458;
    [Tooltip("Seconds the drawer takes to slide in or out.")]
    [SerializeField, Min(.05f)] private float slideSeconds = .34f;
    private Vector2 closedPosition;
    private float shadowAlpha;
    private bool captured, open;
    private float openness;
    public bool Showing => drawer != null && drawer.gameObject.activeSelf;
    public bool IsOpen => open;
    /// <summary>0 closed (contract off-screen), 1 fully slid in.</summary>
    public float Openness => openness;
    public float Travel => travel;
    public string Note => earCount != null ? earCount.text : "";
    public Button Ear => ear;
    public RectTransform Drawer => drawer;
    public RectTransform Contract => cardRect;

    /// <summary>The ear's progress count: the bonus secured once a tier is reached, else the count toward the full threshold.</summary>
    public static string NoteFor(BlackMarketProgress progress) => progress.Tier != BlackMarketTier.None
        ? "+" + progress.BonusPercent + "%" : progress.Count + "/" + progress.Target;

    /// <summary>The contract's progress line: the unique-species count and what it has secured so far.</summary>
    public static string ProgressFor(BlackMarketProgress progress) => progress.Count + " / " + progress.Target
        + (progress.Tier == BlackMarketTier.Full ? "  ·  FULL +" + progress.BonusPercent + "%" : progress.Tier == BlackMarketTier.Partial ? "  ·  +" + progress.BonusPercent + "% secured" : "");

    /// <summary>Drawer easing (smooth start and settle, like a drawer on runners).</summary>
    public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

    private void Awake() { Capture(); }

    private void Capture()
    {
        if (captured || drawer == null || ear == null) return;
        closedPosition = drawer.anchoredPosition;
        if (shadow != null) shadowAlpha = shadow.color.a;
        ear.onClick.RemoveAllListeners(); ear.onClick.AddListener(Toggle);
        if (card != null) { card.onClick.RemoveAllListeners(); card.onClick.AddListener(Toggle); }
        captured = true;
        Render();
    }

    /// <summary>Shows the running expedition's contract in the drawer, or hides the drawer when there is none.</summary>
    public void Present(FishingRunController controller)
    {
        Capture();
        var contract = controller != null ? controller.ActiveContract : null;
        if (contract == null) { Hide(); return; }
        if (!drawer.gameObject.activeSelf) { drawer.gameObject.SetActive(true); Render(); }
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

    /// <summary>Slides the drawer in, or back out.</summary>
    public void Toggle()
    {
        if (!Showing) return;
        open = !open;
        if (LandingScoreRush.ReducedMotionPreferred) { openness = open ? 1 : 0; Render(); }
    }

    private void Update()
    {
        if (!captured || !Showing) return;
#if UNITY_EDITOR
        if (held) return;
#endif
        float target = open ? 1 : 0;
        if (Mathf.Approximately(openness, target)) return;
        openness = Mathf.MoveTowards(openness, target, Time.unscaledDeltaTime / slideSeconds);
        Render();
    }

    /// <summary>Places the drawer for the current openness: the ear and contract move together; the shadow grows as it opens.</summary>
    private void Render()
    {
        if (!captured) return;
        float e = Ease(openness);
        drawer.anchoredPosition = closedPosition + Vector2.left * travel * e;
        if (shadow != null) { var c = shadow.color; c.a = shadowAlpha * e; shadow.color = c; }
        if (cardGroup != null) cardGroup.blocksRaycasts = cardGroup.interactable = open && openness >= 1;
    }

    /// <summary>Closes immediately and hides the drawer.</summary>
    private void Hide()
    {
        Rest();
        if (drawer != null && drawer.gameObject.activeSelf) drawer.gameObject.SetActive(false);
    }

    /// <summary>Snaps the drawer closed at its authored position.</summary>
    private void Rest()
    {
        open = false; openness = 0;
#if UNITY_EDITOR
        held = false;
#endif
        Render();
    }

    /// <summary>A hidden phase drops its drawer; the next Present shows it again if a contract is active.</summary>
    private void OnDisable() { Hide(); }

#if UNITY_EDITOR
    private bool held;
    /// <summary>Editor review only: holds the slide at an exact openness so a capture samples the intended pose.</summary>
    public void HoldAt(float value) { held = true; openness = Mathf.Clamp01(value); Render(); }
    /// <summary>Editor review only: resumes the slide.</summary>
    public void Release() { held = false; }
#endif
}
