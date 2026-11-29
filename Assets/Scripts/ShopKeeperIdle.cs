using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Plays the walrus shopkeeper's idle loop in the shop scene: authored pixel frames (breathing, blinks and pipe smoke baked in by
/// Tools/Art/make_keeper_idle.py) and the counter lamps' irregular flicker, which swaps the room and counter between their lit
/// and slightly dimmed art on the same frames as the keeper. Runs on the unscaled clock and never touches gameplay state;
/// with reduced motion preferred it holds the first frame with the lamps lit. Disabling restores that rest pose.
/// </summary>
public sealed class ShopKeeperIdle : MonoBehaviour
{
    [SerializeField] private Image keeper, room, counter;
    [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();
    [SerializeField] private bool[] lampDim = Array.Empty<bool>();
    [SerializeField] private Sprite roomLit, roomDim, counterLit, counterDim;
    [SerializeField, Min(1)] private float framesPerSecond = 12;
    private float startTime;
    private int shown = -1;

    public int FrameCount => frames.Length;
    public int CurrentFrame => Mathf.Max(0, shown);

    /// <summary>Starts the loop from its first frame each time the shop opens.</summary>
    private void OnEnable() { startTime = Time.unscaledTime; shown = -1; Show(0); }

    /// <summary>Leaves the scene in its rest pose (first frame, lamps lit) so a hidden shop never keeps a flicker frame.</summary>
    private void OnDisable() { Show(0); shown = -1; }

    /// <summary>Advances to the frame for the elapsed unscaled time; only swaps sprites when the frame changes.</summary>
    private void Update()
    {
        if (frames.Length == 0) return;
        int frame = LandingScoreRush.ReducedMotionPreferred ? 0 : (int)((Time.unscaledTime - startTime) * framesPerSecond) % frames.Length;
        if (frame != shown) Show(frame);
    }

    /// <summary>Shows one loop frame: the keeper pose and the lamp state of that frame.</summary>
    private void Show(int frame)
    {
        if (frames.Length == 0) return;
        shown = frame;
        if (keeper != null) keeper.sprite = frames[frame];
        bool dim = !LandingScoreRush.ReducedMotionPreferred && frame < lampDim.Length && lampDim[frame];
        if (room != null) room.sprite = dim && roomDim != null ? roomDim : roomLit;
        if (counter != null) counter.sprite = dim && counterDim != null ? counterDim : counterLit;
    }
}
