using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A Navigate node's name, shown only while the pointer is over the node: a parchment strip unrolls to the icon's right and each
/// letter of the name appears as soon as the flat parchment under it has opened, so the name is written out behind the moving
/// roll and no letter is ever drawn outside the parchment; on leaving, the strip rolls back up (faster than it opened) and the
/// letters go as the roll passes them. It steps the authored frames on the unscaled clock, snaps open or shut under reduced
/// motion, and rests rolled up and hidden when disabled. Presentation only: it never selects the node or reads gameplay state.
/// </summary>
public sealed class DescentNodeNameScroll : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("The parchment strip; given one frame at a time.")]
    [SerializeField] private Image scroll;
    [Tooltip("The node's name, laid over the open strip.")]
    [SerializeField] private TMP_Text label;
    [Tooltip("The unroll frames, from rolled up to fully open.")]
    [SerializeField] private Sprite[] frames = System.Array.Empty<Sprite>();
    [Tooltip("Per frame, how far across the strip's image (0 left edge .. 1 right edge) the flat parchment reaches before the roll; 0 while rolled up.")]
    [SerializeField] private float[] revealEdges = System.Array.Empty<float>();
    [Tooltip("How far inside the reveal edge a letter must end, in content units.")]
    [SerializeField, Min(0)] private float letterMargin = 1;
    [SerializeField, Min(.01f)] private float openSeconds = .22f, closeSeconds = .12f;

    private float openness;
    private bool wanted;
    private float[] letterRights;

    /// <summary>How far the strip has unrolled (0 rolled up and hidden, 1 fully open).</summary>
    public float Openness => openness;
    /// <summary>How many of the name's letters are showing.</summary>
    public int LettersShown => label != null ? label.maxVisibleCharacters : 0;
    /// <summary>Whether the whole name is showing.</summary>
    public bool NameShown => label != null && label.text.Length > 0 && LettersShown >= label.text.Length && openness > 0;
    /// <summary>The text the strip shows when open.</summary>
    public string Name => label != null ? label.text : "";

    /// <summary>Sets the name the strip shows; its letters are measured again on the next frame drawn.</summary>
    public void SetName(string name) { if (label != null) { label.text = name; letterRights = null; Render(); } }

    /// <summary>Unrolls the strip, in front of the other nodes.</summary>
    public void Open()
    {
        wanted = true;
        transform.SetAsLastSibling();
        if (LandingScoreRush.ReducedMotionPreferred) openness = 1;
        Render();
    }

    /// <summary>Rolls the strip back up; the letters go as the roll passes them.</summary>
    public void Close()
    {
        wanted = false;
        if (LandingScoreRush.ReducedMotionPreferred) openness = 0;
        Render();
    }

    /// <summary>Where a letter of the name ends, in the strip image's local space; it shows once that lies within the frame's
    /// reveal edge by the margin.</summary>
    public float LetterRight(int index) { Measure(); return letterRights != null && index < letterRights.Length ? letterRights[index] : float.MaxValue; }

    /// <summary>The flat parchment's right edge for a frame, in the strip image's local space.</summary>
    public float RevealEdge(int frame)
    {
        if (scroll == null || frame < 0 || frame >= revealEdges.Length || revealEdges[frame] <= 0) return float.MinValue;
        var rect = scroll.rectTransform.rect; return rect.xMin + revealEdges[frame] * rect.width;
    }

    /// <summary>The frame shown for the current openness.</summary>
    public int Frame => frames.Length == 0 ? -1 : Mathf.Min(frames.Length - 1, Mathf.FloorToInt(openness * (frames.Length - 1) + .0001f));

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

    /// <summary>Shows the frame for the current openness and every leading letter whose parchment has opened.</summary>
    private void Render()
    {
        int frame = Frame;
        if (scroll != null)
        {
            scroll.enabled = openness > 0 && frame >= 0;
            if (scroll.enabled) scroll.sprite = frames[frame];
        }
        if (label == null) return;
        int shown = 0;
        if (openness > 0)
        {
            Measure();
            float edge = RevealEdge(frame) - letterMargin;
            while (letterRights != null && shown < letterRights.Length && letterRights[shown] <= edge) shown++;
        }
        label.maxVisibleCharacters = shown;
    }

    /// <summary>Lays the name out once (auto-sized) and records where each letter ends in the strip image's local space.</summary>
    private void Measure()
    {
        if (letterRights != null || label == null || scroll == null || !label.isActiveAndEnabled) return;
        label.maxVisibleCharacters = int.MaxValue; label.ForceMeshUpdate();
        var info = label.textInfo; letterRights = new float[info.characterCount];
        for (int i = 0; i < info.characterCount; i++)
        {
            var c = info.characterInfo[i];
            // A space has no glyph: it counts as shown as soon as the letter before it is.
            var right = new Vector3(c.isVisible ? c.topRight.x : c.origin, c.baseLine, 0);
            letterRights[i] = scroll.rectTransform.InverseTransformPoint(label.rectTransform.TransformPoint(right)).x;
        }
    }
}
