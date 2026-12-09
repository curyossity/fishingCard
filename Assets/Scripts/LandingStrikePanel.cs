using TMPro;
using UnityEngine;

/// <summary>
/// The player's side of the Landing machine, showing only who is attacking. At rest the Strike panel shows its YOUR STRIKE label,
/// a hook, READY and how strikes score (the center scores most). During a strike it shows the hook and what it is ramming with (HIT for the strike itself, CRITICAL and STREAK for its multipliers), and each contributing rig creature alone
/// (portrait, with its name and level in the label). The numbers themselves float off the creature card at each ram
/// (LandingDamageNumbers), and the encounter creature lives on the opposite card, so the two sides never swap identities.
/// </summary>
public sealed class LandingStrikePanel : MonoBehaviour
{
    [SerializeField] private GameObject idle, face;
    [SerializeField] private TMP_Text legend, label, ready, grade;
    [SerializeField] private UnityEngine.UI.Image hook;
    [SerializeField] private CanvasGroup readout;
    [SerializeField] private LandingScoringPortrait contributors;
    public const string IdleLabel = "YOUR STRIKE", StrikeLabel = "YOUR STRIKE", Legend = "CENTER SCORES MOST";

    private void OnEnable() { if (contributors != null) contributors.Changed += Layout; }
    private void OnDisable() { if (contributors != null) contributors.Changed -= Layout; }

    /// <summary>The strike face (hook and grade) gives way to a contributor's portrait the moment one appears.</summary>
    private void Layout()
    {
        bool striking = readout != null && readout.gameObject.activeSelf;
        bool beside = contributors != null && contributors.IsShowingContributors;
        if (face != null) face.SetActive(striking && !beside);
    }

    /// <summary>Names the strike before the score presentation snapshots the panel, so restoring it never reverts to the idle prompt.</summary>
    public void BeginStrike() { if (label != null) label.text = StrikeLabel; }

    /// <summary>Called by the Landing presentation after the score readout has rendered this frame. While a strike is presented,
    /// strikeCaption names what the card is ramming with (HIT for the strike itself, then CRITICAL and STREAK for its multipliers).</summary>
    public void Refresh(LandingChallengeRuntime model, string strikeCaption = null)
    {
        bool striking = readout != null && readout.gameObject.activeSelf;
        if (idle != null) idle.SetActive(!striking);
        bool beside = contributors != null && contributors.IsShowingContributors;
        Layout();
        if (grade != null && model?.LastScore != null)
        {
            var accuracy = model.LastScore.Accuracy;
            string text = strikeCaption ?? accuracy.ToString().ToUpperInvariant();
            grade.text = text;
            grade.color = text == "HIT" ? new Color32(242, 230, 200, 255) : text == "MISS" ? new Color32(143, 131, 110, 255) : new Color32(243, 210, 126, 255);
        }
        // At rest the gauge mirrors the challenge: ready while it runs, then the line's verdict once it has ended.
        var state = model != null ? model.State : LandingChallengeState.Active;
        bool open = state == LandingChallengeState.Active;
        if (ready != null)
        {
            ready.text = open ? "READY" : state == LandingChallengeState.Succeeded ? "LANDED" : "SPENT";
            ready.color = open ? new Color32(242, 230, 200, 255) : state == LandingChallengeState.Succeeded ? new Color32(150, 220, 170, 255) : new Color32(143, 131, 110, 255);
        }
        if (hook != null) hook.color = open ? Color.white : new Color(.55f, .5f, .45f, 1);
        // The contributor's own name owns the label while it is shown; otherwise it names the panel, or the line's verdict.
        if (!beside && label != null)
            label.text = striking ? StrikeLabel : open ? IdleLabel : state == LandingChallengeState.Succeeded ? "CREATURE LANDED" : "NO ATTEMPTS LEFT";
        if (!striking && legend != null && model != null)
            legend.text = open ? Legend : "";
    }
}
