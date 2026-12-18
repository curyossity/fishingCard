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
    [Tooltip("The contract's painted bill, shown in place of the native face when the contract has one.")]
    [SerializeField] private Image paintedBill;
    [Tooltip("The native bill frame and its text, emblem and seal.")]
    [SerializeField] private GameObject nativeFace;
    [SerializeField] private TMP_Text title, buyer, wanted, counting, need, reward, progress;
    [SerializeField] private Image emblem;
    [Tooltip("The mark in the box beside the progress line once the requirement is met.")]
    [SerializeField] private Image metMark;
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

    /// <summary>The ear's progress count: the bonus once the requirement is met, else the count toward it.</summary>
    public static string NoteFor(BlackMarketProgress progress) => progress.Complete
        ? "+" + progress.BonusPercent + "%" : progress.Count + "/" + progress.Target;

    /// <summary>The contract's progress line: the count toward the requirement, and the bonus once it is met.</summary>
    public static string ProgressFor(BlackMarketProgress progress) => progress.Count + " / " + progress.Target
        + (progress.Complete ? "  ·  MET +" + progress.BonusPercent + "%" : "");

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

    /// <summary>Shows the running expedition's contract in the drawer (its painted bill, or the native face for a contract without
    /// one, with the live progress written in the bill's empty strip), or hides the drawer when there is none.</summary>
    public void Present(FishingRunController controller)
    {
        Capture();
        var contract = controller != null ? controller.ActiveContract : null;
        if (contract == null) { Hide(); return; }
        if (!drawer.gameObject.activeSelf) { drawer.gameObject.SetActive(true); Render(); }
        var state = controller.ActiveContractProgress;
        earCount.text = NoteFor(state);
        bool painted = contract.Bill != null;
        paintedBill.sprite = contract.Bill; paintedBill.enabled = painted; nativeFace.SetActive(!painted);
        title.text = contract.DisplayName.ToUpperInvariant();
        buyer.text = contract.Buyer; wanted.text = contract.Wanted; counting.text = TackleBlackMarketView.Counting(contract);
        emblem.sprite = contract.Emblem; emblem.enabled = contract.Emblem != null;
        need.text = TackleBlackMarketView.Need(contract); reward.text = "+" + contract.BonusPercent + "%";
        metMark.enabled = state.Complete;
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
