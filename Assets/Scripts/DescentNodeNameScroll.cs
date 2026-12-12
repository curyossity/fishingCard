using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A Navigate node's name, shown only while the pointer is over the node: a parchment strip unrolls to the icon's right, the name
/// appears once it is fully open, and on leaving the name goes and the strip rolls back up (faster than it opened). It steps the
/// authored frames on the unscaled clock, snaps open or shut under reduced motion, and rests rolled up and hidden when disabled.
/// Presentation only: it never selects the node or reads gameplay state.
/// </summary>
public sealed class DescentNodeNameScroll : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("The parchment strip; given one frame at a time.")]
    [SerializeField] private Image scroll;
    [Tooltip("The node's name, laid over the open strip.")]
    [SerializeField] private TMP_Text label;
    [Tooltip("The unroll frames, from rolled up to fully open.")]
    [SerializeField] private Sprite[] frames = System.Array.Empty<Sprite>();
    [SerializeField, Min(.01f)] private float openSeconds = .22f, closeSeconds = .12f;

    private float openness;
    private bool wanted;

    /// <summary>How far the strip has unrolled (0 rolled up and hidden, 1 fully open).</summary>
    public float Openness => openness;
    /// <summary>Whether the name itself is showing (only on the fully open strip while still wanted).</summary>
    public bool NameShown => label != null && label.enabled;
    /// <summary>The text the strip shows when open.</summary>
    public string Name => label != null ? label.text : "";

    /// <summary>Sets the name the strip shows.</summary>
    public void SetName(string name) { if (label != null) label.text = name; }

    /// <summary>Unrolls the strip, in front of the other nodes.</summary>
    public void Open()
    {
        wanted = true;
        transform.SetAsLastSibling();
        if (LandingScoreRush.ReducedMotionPreferred) openness = 1;
        Render();
    }

    /// <summary>Hides the name and rolls the strip back up.</summary>
    public void Close()
    {
        wanted = false;
        if (LandingScoreRush.ReducedMotionPreferred) openness = 0;
        Render();
    }

    /// <summary>The pointer entering the node opens its name.</summary>
    public void OnPointerEnter(PointerEventData eventData) => Open();
    /// <summary>The pointer leaving the node rolls its name away.</summary>
    public void OnPointerExit(PointerEventData eventData) => Close();

    /// <summary>Starts rolled up and hidden.</summary>
    private void Awake() => Render();

    /// <summary>Rests rolled up and hidden, so a node shown again never opens with a stale name.</summary>
    private void OnDisable() { wanted = false; openness = 0; Render(); }

    /// <summary>Advances the strip toward open or shut on the unscaled clock.</summary>
    private void Update()
    {
        float target = wanted ? 1 : 0;
        if (openness == target) return;
        openness = LandingScoreRush.ReducedMotionPreferred ? target
            : Mathf.MoveTowards(openness, target, Time.unscaledDeltaTime / (wanted ? openSeconds : closeSeconds));
        Render();
    }

    /// <summary>Shows the frame for the current openness, and the name only on the fully open strip.</summary>
    private void Render()
    {
        if (scroll != null)
        {
            scroll.enabled = openness > 0 && frames.Length > 0;
            if (scroll.enabled) scroll.sprite = frames[Mathf.Min(frames.Length - 1, Mathf.FloorToInt(openness * (frames.Length - 1) + .0001f))];
        }
        if (label != null) label.enabled = wanted && openness >= 1;
    }
}
