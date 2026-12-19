using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>Renders live Landing indicators, the current rig and attributed scoring inside the integrated housing without resolving gameplay.</summary>
public sealed class TackleLandingPresentation : MonoBehaviour
{
    [SerializeField] private DeepwaterSoundPlayer sound;
    [SerializeField] private TMP_Text phase, haul, creature, tags, points, resistance, message, grade, breakdown, emptyRig;
    [SerializeField] private UnityEngine.UI.Image portrait;
    /// <summary>The moving fish (drawn at exactly its scoring width) and the zone it is graded against.</summary>
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("needleMarker")] private UnityEngine.UI.Image fishMarker;
    [SerializeField] private RectTransform track, progressFill, lampContent, rigContent;
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("needle")] private RectTransform fish;
    [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("goodZone")] private RectTransform zone;
    [SerializeField] private UnityEngine.UI.Image lampTemplate;
    [SerializeField] private Sprite lampOn, lampOff;
    [SerializeField] private TackleRigCardView rigCardPrefab;
    [SerializeField] private UnityEngine.UI.ScrollRect rigScroll, scoreScroll;
    [SerializeField] private TackleButtonFeedback[] buttons;
    [SerializeField] private LandingStrikeFeedback strikeFeedback;
    [SerializeField] private LandingScoreRush scoreRush;
    [SerializeField] private LandingCreatureReveal reveal;
    [SerializeField] private LandingOutcome outcome;
    [SerializeField] private LandingStrikePanel strikePanel;
    [SerializeField] private LandingTension tension;
    [Tooltip("The lower row's winch, moved by each strike (LandingWinchSetup).")]
    [SerializeField] private LandingWinch winch;
    private readonly List<TackleRigCardView> cards = new List<TackleRigCardView>();
    private readonly List<UnityEngine.UI.Image> lamps = new List<UnityEngine.UI.Image>();
    private long occurrence = -1, revision = -1, outcomeOccurrence = -1;
    /// <summary>The controller's start time of the outcome beat this view began (each ended challenge and a completed descent has its own).</summary>
    private double outcomeStartedAt = double.NaN;
    private bool failed;
    /// <summary>The fish's last scoring position and whether it faces left (the art faces right), so it always swims head first.</summary>
    private double lastFishPosition = double.NaN;
    private bool fishFacesLeft;
    private bool failureSounded;
    private bool feedbackPending, revealPending, outcomePending;
    private CardDefinition selectedCreature;
    private string biomeName;
    public bool HasRushPresentation => scoreRush != null && scoreRush.enabled;
    public bool HasRevealPresentation => reveal != null && reveal.enabled;
    public bool HasOutcomePresentation => outcome != null && outcome.enabled;
    public LandingOutcome Outcome => outcome;

    /// <summary>Resets only visual identities so future encounters cannot reuse stale labels or highlights.</summary>
    private void OnDisable()
    {
        occurrence = revision = outcomeOccurrence = -1; outcomeStartedAt = double.NaN; selectedCreature = null;
        lastFishPosition = double.NaN; fishFacesLeft = false;
        if (fish != null) fish.localScale = Vector3.one;
    }

    /// <summary>Projects normalized model coordinates into the supplied track and refreshes labels once per accepted strike.</summary>
    public void Present(FishingRunController controller)
    {
        var model = controller.Landing;
        bool fresh = occurrence != model.Occurrence;
        // An ended expedition: the creature escaped, or the descent reached the bottom of its last biome.
        bool failure = controller.ExpeditionEndVisible;
        if (fresh)
        {
            selectedCreature = controller.CurrentEncounter;
            biomeName = controller.CurrentBiome?.GetDepthTier(controller.CurrentDepth)?.DisplayName ?? controller.CurrentBiome?.DisplayName ?? "Waters";
            occurrence = model.Occurrence; revision = -1; failed = false; failureSounded = false;
            lastFishPosition = double.NaN; fishFacesLeft = false;
            PrepareLamps(model.AttemptsRemaining);
            BindCreature();
            rigScroll.verticalNormalizedPosition = 1;
            if (outcome != null) outcome.Clear();
            if (reveal != null && reveal.Banner != null) reveal.Banner.Clear();
            if (!failure && controller.LandingRevealPending && HasRevealPresentation)
                reveal.Begin(selectedCreature != null ? selectedCreature.Rarity : CardRarity.Common, controller.LandingRevealStartedAt);
            else if (!failure && sound != null) sound.Play(DeepwaterSoundCue.Reveal);
        }
        if (reveal != null && reveal.IsPlaying) { if (controller.LandingRevealPending) reveal.Tick(); else reveal.Finish(); }
        // The banner may linger briefly into play, but a strike's scoring motion or an ended expedition takes the card back.
        if (reveal != null && reveal.Banner != null && reveal.Banner.IsShowing)
        { if (controller.LandingFeedbackPending || failure) reveal.Banner.Clear(); else reveal.Banner.Tick(); }
        PositionFish(model.FishPosition, model.FishWidth);
        PositionZone(model.ZonePosition, model.ZoneWidth);
        fishMarker.color = model.IsTelegraphingBurst ? new Color32(255, 169, 76, 255) : Color.white;
        if (revision != model.Revision || failed != failure || feedbackPending != controller.LandingFeedbackPending || revealPending != controller.LandingRevealPending
            || outcomePending != controller.LandingOutcomePending)
        {
            revision = model.Revision; failed = failure; feedbackPending = controller.LandingFeedbackPending; revealPending = controller.LandingRevealPending;
            outcomePending = controller.LandingOutcomePending;
            phase.text = biomeName.ToUpperInvariant() + " / LAND";
            // The failing strike's feedback still names the creature; the outcome beat then tells the player it escaped.
            creature.text = failure && !feedbackPending ? "EXPEDITION OVER" : (selectedCreature?.DisplayName ?? "Landing").ToUpperInvariant();
            haul.text = "HAUL " + (failure ? controller.LastHaulValue.ToString() : controller.UsesLandingChallenge ? controller.Rig.HaulValue.ToString() : VisibleHaul(controller.CatchChain));
            points.text = LandingScoreRush.Format(model.Points); resistance.text = LandingScoreRush.Format(model.Resistance);
            if (model.AttemptsRemaining > lamps.Count) PrepareLamps(model.AttemptsRemaining);
            for (int i = 0; i < lamps.Count; i++) lamps[i].sprite = i < model.AttemptsRemaining ? lampOn : lampOff;
            message.text = model.Error ?? (failure ? "Full haul paid: " + controller.LastHaulValue + ". Rig and upgrades cleared."
                : controller.AwaitingRigPlacement ? "LANDED! Ready for rig placement."
                : "Strike while the fish is in the zone: the closer to its center, the more it scores.  SPACE / STRIKE");
            grade.text = model.LastScore == null ? "READY TO LAND" : model.LastScore.Accuracy.ToString().ToUpperInvariant()
                + (model.LastMissProtected ? " / PROTECTED" : "");
            breakdown.text = Breakdown(model.LastScore, failure);
            scoreScroll.verticalNormalizedPosition = 1;
            var receipt = controller.LastLandingStrike?.Occurrence == model.Occurrence ? controller.LastLandingStrike : null;
            // An escaped creature's haul stays in the column until it has been cashed out, then the cleared rig shows.
            RefreshRig(feedbackPending && receipt != null ? receipt.Members.ToArray() : failure && outcomePending ? controller.LastHaul : controller.CatchChain, model.LastScore, false);
            if (strikeFeedback != null) strikeFeedback.Present(receipt, cards, true, HasRushPresentation);
            if (strikePanel != null && feedbackPending) strikePanel.BeginStrike();
            if (scoreRush != null) { scoreRush.Present(receipt, cards, feedbackPending); if (!feedbackPending) scoreRush.Finish(); }
            // The winch pulls with the strike the score rush is playing, and resolves on its damage slam.
            if (winch != null && scoreRush != null && scoreRush.IsPlaying && receipt?.Score != null)
                winch.Begin(receipt, WinchResult(receipt), scoreRush.StartedAt, scoreRush.PayoutSeconds, scoreRush.ReducedMotion);
        }
        if (scoreRush != null) scoreRush.Tick();
        if (winch != null) winch.Tick();
        PresentOutcome(controller, model, failure);
        // Only an escape sounds the failure; a completed descent has its own stamp.
        if (controller.LandingFailureVisible && !controller.LandingFeedbackPending && !failureSounded)
        {
            failureSounded = true;
            if(sound!=null)sound.Play(DeepwaterSoundCue.Failure);
        }
        decimal displayed = feedbackPending && scoreRush != null ? scoreRush.DisplayedTotal : model.Points;
        if (tension != null) tension.Present(controller, displayed, lamps);
        // On the final attempt the last lit lamp pulses with the red edges; a lamp that has fired into the trophy size goes dark.
        bool lastCast = tension != null && tension.LastCast;
        for (int i = 0; i < lamps.Count; i++)
        {
            var color = lamps[i].color;
            color.a = lastCast && i == 0 && !(scoreRush != null && scoreRush.ReducedMotion) ? .55f + .45f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 3.2f) : 1;
            lamps[i].color = color;
            var sprite = tension != null && tension.LampSpent(i) || i >= model.AttemptsRemaining ? lampOff : lampOn;
            if (lamps[i].sprite != sprite) lamps[i].sprite = sprite;
        }
        points.text = LandingScoreRush.Format(displayed);
        // The creature's Resistance reads as health: the bar and number show what is left, draining as Landing Points land.
        decimal remaining = Math.Max(0, model.Resistance - displayed);
        resistance.text = LandingScoreRush.Format(remaining) + " / " + LandingScoreRush.Format(model.Resistance);
        progressFill.anchorMax = new Vector2(model.Resistance > 0 ? Mathf.Clamp01((float)(remaining / model.Resistance)) : 0, 1);
        if (strikePanel != null) strikePanel.Refresh(model, scoreRush != null ? scoreRush.CurrentStrikeCaption : null);
        if (model.Error != null) message.text = model.Error;
        else if (feedbackPending) message.text = "RIG ACTIVATING";
        else if (controller.LandingRevealPending && reveal != null && reveal.IsPlaying) message.text = reveal.Caption;
        else if (outcome != null && outcome.IsPlaying) message.text = outcome.Caption;
        else if (lastCast) message.text = "LAST CAST  ·  MAKE IT COUNT";
        foreach (var button in buttons) button.RefreshAvailability();
    }

    /// <summary>Starts the Landed/Escaped/Completed beat once per gate (each has its own start time) and keeps the header on its
    /// current moment. A completed descent names the finished biome instead of a creature.</summary>
    private void PresentOutcome(FishingRunController controller, LandingChallengeRuntime model, bool failure)
    {
        if (outcome == null) return;
        if (controller.LandingOutcomePending && outcomeStartedAt != controller.LandingOutcomeStartedAt)
        {
            outcomeStartedAt = controller.LandingOutcomeStartedAt; outcomeOccurrence = model.Occurrence;
            var haul = failure ? controller.LastHaul : Array.Empty<CardInstance>();
            string name = controller.DescentCompletionVisible ? controller.CurrentBiome?.DisplayName ?? "Waters" : selectedCreature?.DisplayName ?? "Creature";
            // A landed creature's header length follows the trophy plaque as the attempt lamps fly in (see below).
            string landedDetail = null;
            outcome.Begin(controller.LandingOutcomeTiming, controller.LandingOutcomeStartedAt, name, cards,
                haul.Select(card => card.HaulValueContribution).ToArray(), failure ? controller.LastHaulValue : 0, rigScroll, false,
                controller.LastBlackMarketSettlement.Contract?.DisplayName, controller.LastBlackMarketSettlement.Progress.BonusPercent,
                failure ? controller.LastBlackMarketSettlement.Bonus : 0, landedDetail);
        }
        if (outcome.IsPlaying) { if (controller.LandingOutcomePending) outcome.Tick(); else outcome.Finish(); }
        if (outcomeOccurrence == model.Occurrence)
        {
            creature.text = outcome.Header;
            // A landed creature's header also tells how big it came out, growing with the plaque as the lamps fly in.
            if (outcome.Timing.Kind == LandingOutcomeKind.Landed && creature.text.EndsWith(" LANDED") && tension != null)
                creature.text += "  ·  " + CatchSize.Describe(selectedCreature, tension.PlaqueShowing ? tension.ShownSize : 1);
        }
    }

    /// <summary>How a strike resolves on the winch: the strike that reaches Resistance lands, a Miss lets the line go slack.</summary>
    private static LandingWinch.Result WinchResult(LandingStrikeReceipt receipt)
    {
        if (receipt.PointsAfter >= receipt.Resistance) return LandingWinch.Result.Landed;
        return receipt.Score.Accuracy == LandingAccuracy.Miss ? LandingWinch.Result.Miss : LandingWinch.Result.Hit;
    }
    /// <summary>
    /// Whether the fish faces left after moving from one scoring position to the next: it turns with its direction of travel
    /// and keeps its facing while it holds still (a strike's frozen clock, a pause at a turn).
    /// </summary>
    public static bool FishFacesLeft(double previous, double current, bool facedLeft)
    {
        if (double.IsNaN(previous) || Math.Abs(current - previous) < 1e-9) return facedLeft;
        return current < previous;
    }

    /// <summary>Sizes the fish to exactly its scoring interval, preserving the art's pixel aspect ratio, and mirrors it to face
    /// the way it swims (the art faces right). Its facing follows the scoring position, not the drawn one, so the hurt thrash
    /// never turns it.</summary>
    private void PositionFish(double center, double width)
    {
        fishFacesLeft = FishFacesLeft(lastFishPosition, center, fishFacesLeft); lastFishPosition = center;
        fish.localScale = new Vector3(fishFacesLeft ? -1 : 1, 1, 1);
        float pixels = (float)width * track.rect.width;
        float height = fishMarker.sprite == null ? fish.sizeDelta.y : pixels * fishMarker.sprite.rect.height / fishMarker.sprite.rect.width;
        fish.sizeDelta = new Vector2(pixels, height);
        fish.anchoredPosition = new Vector2(((float)center - .5f) * track.rect.width, 0);
    }
    /// <summary>Sizes the zone to exactly its scoring width on the track.</summary>
    private void PositionZone(double center, double width)
    {
        zone.sizeDelta = new Vector2((float)width * track.rect.width, zone.sizeDelta.y);
        zone.anchoredPosition = new Vector2(((float)center - .5f) * track.rect.width, 0);
    }
    /// <summary>Displays the definition's species portrait independently of the generic moving fish marker.</summary>
    private void BindCreature()
    {
        Sprite image = selectedCreature != null ? selectedCreature.EncounterArtwork ?? selectedCreature.Artwork : null;
        portrait.sprite = image; portrait.enabled = image != null;
        tags.text = selectedCreature == null ? "" : string.Join(" / ", selectedCreature.Tags).ToUpperInvariant();
    }
    /// <summary>Fits the model's variable starting allowance into the lamp bank without baking an attempt count into its artwork:
    /// the bank is spaced for four lamps, more share its width, and each lamp sits centred in its seat.</summary>
    private void PrepareLamps(int count)
    {
        while (lamps.Count < count) { var lamp = Instantiate(lampTemplate, lampContent); lamp.gameObject.SetActive(true); lamps.Add(lamp); }
        float step = lampContent.rect.width / Mathf.Max(4, count);
        float size = Mathf.Min(lampContent.rect.height, step - 4);
        for (int i = 0; i < lamps.Count; i++)
        {
            lamps[i].gameObject.SetActive(i < count);
            var rect = lamps[i].rectTransform; rect.sizeDelta = new Vector2(size, lampContent.rect.height);
            rect.anchoredPosition = new Vector2(i * step + (step - size) / 2, 0);
        }
    }
    /// <summary>Reuses the shared card prefab in committed order and highlights only contributing stable identities.</summary>
    private void RefreshRig(CardInstance[] rig, LandingScore score, bool highlight)
    {
        while (cards.Count < rig.Length) cards.Add(Instantiate(rigCardPrefab, rigContent));
        var tags = RigRuntime.ReadTags(rig);
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i]; card.gameObject.SetActive(i < rig.Length);
            if (i >= rig.Length) continue;
            card.Bind(rig[i], false, tags[i]); card.transform.SetSiblingIndex(i);
            ((RectTransform)card.transform).anchoredPosition = new Vector2(0, -20 - i * TackleRigCardView.ColumnPitch); card.SetColumnLink(i == 0);
            bool contributes = false;
            if (highlight && score != null) foreach (var item in score.Contributions) contributes |= item.SourceId == rig[i].InstanceId;
            card.SetContributing(contributes);
        }
        rigContent.sizeDelta = new Vector2(315, Mathf.Max(825, 20 + rig.Length * TackleRigCardView.ColumnPitch));
        emptyRig.text = failed ? "RIG CLEARED\n\nPermanent progression preserved" : "NO CREATURES\nATTACHED";
        emptyRig.gameObject.SetActive(rig.Length == 0);
    }
    /// <summary>Retains legacy concealment only for other presentation callers; redesigned runs use the rig owner's full haul.</summary>
    private static string VisibleHaul(CardInstance[] rig)
    {
        int total = 0;
        foreach (var card in rig) { if (!card.IsBait && card.HidesOwnValueDuringRun) return "?"; total += card.HaulValueContribution; }
        return total.ToString();
    }
    /// <summary>Provides a short scrollable attribution sequence, retaining every source without truncating scoring data.</summary>
    private static string Breakdown(LandingScore score, bool failure)
    {
        if (score == null) return "Closer to the center scores more\nCurrent rig amplifies each strike";
        var text = new StringBuilder("BASE ").Append(Number(score.Base));
        foreach (var item in score.Contributions)
        {
            text.Append('\n').Append(item.Label);
            if (item.Bonus != 0) text.Append(" +").Append(Number(item.Bonus));
            if (item.Multiplier != 1) text.Append(" x").Append(Number(item.Multiplier));
            if (item.Attempts > 0) text.Append(" +").Append(item.Attempts).Append(" attempts");
        }
        if (score.Critical != 1) text.Append("\nCRITICAL x").Append(Number(score.Critical));
        if (score.Streak != 1) text.Append("\nSTREAK x").Append(Number(score.Streak));
        text.Append("\nTOTAL +").Append(LandingScoreRush.Format(score.Points));
        if (failure) text.Append("\nFailed creature not acquired");
        return text.ToString();
    }
    /// <summary>Retains exact coefficients in the inspectable arithmetic breakdown.</summary>
    private static string Number(decimal value) { return value.ToString("0.############################", System.Globalization.CultureInfo.InvariantCulture); }
}
