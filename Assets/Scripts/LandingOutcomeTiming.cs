using UnityEngine;

/// <summary>How a Landing challenge ended, as presented after its score feedback; Completed closes an expedition that reached the
/// bottom of its last biome.</summary>
public enum LandingOutcomeKind { Landed, Escaped, Completed }

/// <summary>
/// Pure schedule for the beat that closes a Landing challenge. Landed: any attempt lamps still lit fly into the trophy size first;
/// then the creature card is yanked up out of the water and slams back into its frame under a LANDED stamp. Escaped: the creature wriggles and sinks away under an ESCAPED stamp, then every
/// previously landed creature in the haul is cashed out one by one into the full haul payout; a settled Black Market bonus then
/// stamps in and adds to it. Completed (the expedition reached the bottom of its last biome): the empty frame takes a NEW BIOME
/// UNLOCKED stamp, held long enough to read, then the whole haul cashes out the same way. Presentation only: the outcome, the
/// payout and the rig cleanup have already resolved when this plays.
/// </summary>
public readonly struct LandingOutcomeTiming
{
    // Landed: dip, yank, hang, drop, slam (measured from YankAt, after any lamps have flown).
    public const float DipEnd = .08f, YankEnd = .2f, HangEnd = .28f, LandAt = .38f, LandedSettleEnd = .58f, LandedDuration = .95f;
    public const float DipDepth = 10, YankHeight = 46;
    // Escaped: wriggle, sink, stamp, then the payout tally.
    public const float WriggleEnd = .34f, SinkEnd = .66f, PayoutAt = 1.5f, SinkDepth = 96;
    /// <summary>
    /// Landed with attempts left: before the yank, each remaining attempt lamp fires a projectile into the trophy-size plaque, one
    /// after another, and its share of the quick-catch bonus joins the size on arrival; the yank starts LampHold after the last.
    /// </summary>
    public const float LampsLead = .15f, LampStep = .22f, LampFlight = .3f, LampHold = .4f;
    /// <summary>Completed: the stamp lands on the empty frame, then holds until the payout takes over.</summary>
    public const float CompletedStampAt = .2f, CompletedPayoutAt = 1.9f;
    public const float TallyBudget = 1.6f, MinStep = .03f, MaxStep = .22f, PunchSeconds = .26f, CardFadeSeconds = .3f, EndHold = .2f;
    /// <summary>Black Market step after the haul punch: the seal and line stamp in, the bonus rolls in, then the total punches.</summary>
    public const float ContractStampSeconds = .12f, ContractRollSeconds = .32f, ContractSeconds = ContractStampSeconds + ContractRollSeconds + PunchSeconds;
    /// <summary>Upper bound for an ordinary escape; very long hauls add at most MinStep per extra creature.</summary>
    public const float TypicalMaximum = PayoutAt + TallyBudget + PunchSeconds + ContractSeconds + CardFadeSeconds + EndHold;
    /// <summary>Upper bound for an ordinary completed expedition (its stamp holds a little longer before the payout).</summary>
    public const float TypicalCompletedMaximum = CompletedPayoutAt + TallyBudget + PunchSeconds + ContractSeconds + CardFadeSeconds + EndHold;
    /// <summary>Message-band text while the beat plays: empty, since it cannot be skipped.</summary>
    public const string Caption = "";

    public readonly LandingOutcomeKind Kind;
    /// <summary>Creatures cashed out in the payout tally (Escaped and Completed).</summary>
    public readonly int Cards;
    /// <summary>Whether a Black Market bonus is added after the haul tally (Escaped and Completed).</summary>
    public readonly bool Contract;
    /// <summary>Attempt lamps still lit when the creature was landed; each flies into the trophy size (Landed only).</summary>
    public readonly int Lamps;

    private LandingOutcomeTiming(LandingOutcomeKind kind, int cards, bool contract, int lamps)
    { Kind = kind; Cards = Mathf.Max(0, cards); Contract = contract; Lamps = Mathf.Max(0, lamps); }
    public static LandingOutcomeTiming For(LandingOutcomeKind kind, int cards = 0, bool contract = false, int lamps = 0)
        => new LandingOutcomeTiming(kind, kind != LandingOutcomeKind.Landed ? cards : 0, kind != LandingOutcomeKind.Landed && contract,
            kind == LandingOutcomeKind.Landed ? lamps : 0);

    /// <summary>When the k-th lamp's projectile leaves (k = 0 is the first to fly).</summary>
    public float LampLaunchAt(int k) => LampsLead + k * LampStep;
    /// <summary>When the k-th lamp's projectile reaches the plaque and its share joins the size.</summary>
    public float LampArriveAt(int k) => LampLaunchAt(k) + LampFlight;
    /// <summary>How many lamp projectiles have arrived by an age (all of them once the schedule is over).</summary>
    public int LampsArrived(float age)
    {
        int arrived = 0;
        for (int k = 0; k < Lamps; k++) if (age >= LampArriveAt(k)) arrived++;
        return arrived;
    }

    /// <summary>When the Landed yank begins: at once, or LampHold after the last lamp has reached the size.</summary>
    public float YankAt => Kind == LandingOutcomeKind.Landed && Lamps > 0 ? LampArriveAt(Lamps - 1) + LampHold : 0;
    /// <summary>When the landed card slams home under its LANDED stamp.</summary>
    public float SlamAt => YankAt + LandAt;

    /// <summary>True for the endings that pay the haul out in the frame (Escaped and Completed).</summary>
    public bool PaysOut => Kind != LandingOutcomeKind.Landed;
    /// <summary>When the payout readout takes the frame.</summary>
    public float PayoutStart => Kind == LandingOutcomeKind.Completed ? CompletedPayoutAt : PayoutAt;

    /// <summary>Seconds between consecutive cash-outs: generous for small hauls, compressed so long hauls stay brisk.</summary>
    public float Step => Cards == 0 ? 0 : Mathf.Clamp(TallyBudget / Cards, MinStep, MaxStep);
    public float CardAt(int index) => PayoutStart + index * Step;
    public float PayoutEnd => PayoutStart + Cards * Step;
    /// <summary>When the Black Market line stamps in, right after the haul total's punch.</summary>
    public float ContractAt => PayoutEnd + PunchSeconds;
    /// <summary>When the bonus has rolled into the total (its punch starts here).</summary>
    public float ContractRollEnd => ContractAt + ContractStampSeconds + ContractRollSeconds;
    /// <summary>When the cashed-out cards leave the rig column.</summary>
    public float ClearAt => ContractAt + (Contract ? ContractSeconds : 0);
    public float Duration => Kind == LandingOutcomeKind.Landed ? YankAt + LandedDuration
        : ClearAt + CardFadeSeconds + EndHold;
    /// <summary>When the outcome stamp lands: on the slam (Landed), once the creature has sunk out of sight (Escaped), or soon after
    /// the empty frame appears (Completed).</summary>
    public float StampAt => Kind == LandingOutcomeKind.Landed ? SlamAt : Kind == LandingOutcomeKind.Completed ? CompletedStampAt : SinkEnd;
    /// <summary>The ESCAPED and NEW BIOME UNLOCKED stamps fold away just before the payout takes the empty frame; LANDED stays until
    /// the shutter covers it.</summary>
    public float StampHold => Kind == LandingOutcomeKind.Landed ? float.PositiveInfinity : PayoutStart - LandingRarityBanner.FoldSeconds - StampAt;
    /// <summary>The header names the escaped creature (or the completed biome), then states that the expedition is over once the
    /// payout begins.</summary>
    public bool ShowsExpeditionOver(float age) => PaysOut && age >= PayoutStart - .1f;

    /// <summary>Vertical card offset in reference pixels (up is positive).</summary>
    public float Lift(float age)
    {
        if (Kind == LandingOutcomeKind.Completed) return 0;
        if (Kind == LandingOutcomeKind.Escaped)
        {
            if (age < WriggleEnd) return 0;
            float u = Mathf.Clamp01((age - WriggleEnd) / (SinkEnd - WriggleEnd));
            return -SinkDepth * u * u;
        }
        age -= YankAt;
        if (age <= 0 || age >= LandedSettleEnd) return 0;
        if (age < DipEnd) return -DipDepth * Mathf.Sin(age / DipEnd * Mathf.PI * .5f);
        if (age < YankEnd) { float u = (age - DipEnd) / (YankEnd - DipEnd); return Mathf.Lerp(-DipDepth, YankHeight, 1 - (1 - u) * (1 - u) * (1 - u)); }
        if (age < HangEnd) return YankHeight + 4 * Mathf.Sin((age - YankEnd) / (HangEnd - YankEnd) * Mathf.PI * .5f);
        if (age < LandAt) { float u = (age - HangEnd) / (LandAt - HangEnd); return Mathf.Lerp(YankHeight + 4, 0, u * u); }
        float b = (age - LandAt) / (LandedSettleEnd - LandAt);
        return 7 * Mathf.Sin(b * Mathf.PI) * (1 - b);
    }

    /// <summary>Horizontal card offset: the escaping creature thrashes side to side before it sinks.</summary>
    public float Sway(float age)
    {
        if (Kind != LandingOutcomeKind.Escaped || age <= 0 || age >= SinkEnd) return 0;
        float envelope = age < WriggleEnd ? Mathf.Sqrt(age / WriggleEnd) : 1 - (age - WriggleEnd) / (SinkEnd - WriggleEnd);
        return 6 * envelope * Mathf.Sin(age * Mathf.PI * 2 * 7.5f + .6f);
    }

    /// <summary>Card rotation in degrees: thrash while wriggling, then a slow roll as it sinks.</summary>
    public float Rotation(float age)
    {
        if (Kind != LandingOutcomeKind.Escaped || age <= 0) return 0;
        if (age < WriggleEnd) return 7 * Mathf.Sqrt(age / WriggleEnd) * Mathf.Sin(age * Mathf.PI * 2 * 7.5f);
        return -8 * Mathf.Clamp01((age - WriggleEnd) / (SinkEnd - WriggleEnd));
    }

    /// <summary>Card scale multipliers (x, y): squash and stretch through the yank and slam, shrinking as an escaping creature sinks.</summary>
    public Vector2 Scale(float age)
    {
        if (Kind == LandingOutcomeKind.Completed) return Vector2.one;
        if (Kind == LandingOutcomeKind.Escaped)
        {
            float u = Mathf.Clamp01((age - WriggleEnd) / (SinkEnd - WriggleEnd));
            return Vector2.one * (1 - .16f * u);
        }
        age -= YankAt;
        if (age <= 0 || age >= LandedSettleEnd) return Vector2.one;
        if (age < DipEnd) { float s = Mathf.Sin(age / DipEnd * Mathf.PI * .5f); return new Vector2(1 + .03f * s, 1 - .05f * s); }
        if (age < YankEnd) { float s = Mathf.Sin((age - DipEnd) / (YankEnd - DipEnd) * Mathf.PI); return new Vector2(1 - .05f * s, 1 + .09f * s); }
        if (age < HangEnd) return Vector2.one;
        if (age < LandAt) { float u = (age - HangEnd) / (LandAt - HangEnd); return new Vector2(1 - .03f * u, 1 + .05f * u); }
        float a = age - LandAt, k = Mathf.Exp(-a * 16) * Mathf.Cos(a * 28);
        return new Vector2(1 + .06f * k, 1 - .1f * k);
    }

    /// <summary>Opacity of the creature card: Landed stays visible; Escaped fades as it sinks (a stationary fade with reduced motion);
    /// Completed has no creature, so the frame is empty from the start.</summary>
    public float FaceOpacity(float age, bool reduced)
    {
        if (Kind == LandingOutcomeKind.Landed) return 1;
        if (Kind == LandingOutcomeKind.Completed) return 0;
        if (reduced) return 1 - Mathf.Clamp01((age - .1f) / .3f);
        return 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(((age - WriggleEnd) / (SinkEnd - WriggleEnd) - .2f) / .8f));
    }

    /// <summary>White contact flash as the landed card slams home.</summary>
    public float Flash(float age)
    {
        if (Kind != LandingOutcomeKind.Landed) return 0;
        float a = age - SlamAt;
        if (a < 0 || a > .2f) return 0;
        return a < .012f ? a / .012f * .7f : .7f * Mathf.Exp(-(a - .012f) * 26);
    }

    /// <summary>Downward stage impulse from the slam, decaying within a quarter second.</summary>
    public Vector2 StageOffset(float age)
    {
        if (Kind != LandingOutcomeKind.Landed) return Vector2.zero;
        float a = age - SlamAt;
        if (a < 0 || a > .25f) return Vector2.zero;
        return new Vector2(0, -6 * Mathf.Exp(-a * 22) * Mathf.Cos(a * 40));
    }

    /// <summary>Running payout shown while cards cash out: each card's value rolls in during its step; exactly the total at the end.</summary>
    public int Payout(float age, int[] values, int total)
    {
        if (!PaysOut || age < PayoutStart || Cards == 0) return 0;
        if (age >= PayoutEnd || values == null) return total;
        long running = 0;
        for (int i = 0; i < Cards && i < values.Length; i++)
        {
            float u = Mathf.Clamp01((age - CardAt(i)) / Step);
            if (u <= 0) break;
            running += u >= 1 ? values[i] : Mathf.FloorToInt(values[i] * (1 - (1 - u) * (1 - u)));
        }
        return (int)Mathf.Clamp(running, 0, total);
    }

    /// <summary>The whole payout shown: the haul tally, then (with a contract) the bonus rolling in after its stamp; exact at the end.</summary>
    public int Payout(float age, int[] values, int haul, int bonus)
    {
        int shown = Payout(age, values, haul);
        if (!Contract || bonus <= 0 || age < ContractAt + ContractStampSeconds) return shown;
        float u = Mathf.Clamp01((age - ContractAt - ContractStampSeconds) / ContractRollSeconds);
        return u >= 1 ? haul + bonus : TackleHaulCount.Value(haul, haul + bonus, u);
    }

    /// <summary>Opacity of the Black Market line under the payout: stamps in at ContractAt and stays.</summary>
    public float ContractOpacity(float age) => !Contract ? 0 : Mathf.Clamp01((age - ContractAt) / ContractStampSeconds);

    /// <summary>Scale of the Black Market seal as it stamps: oversized, then pressed down to exactly 1.</summary>
    public float ContractStamp(float age)
    {
        float a = age - ContractAt;
        if (!Contract || a < 0) return 1.6f;
        return a >= ContractStampSeconds ? 1 : Mathf.Lerp(1.6f, 1, a / ContractStampSeconds);
    }

    /// <summary>Index of the card currently cashing out, or -1 outside the tally.</summary>
    public int ActiveCard(float age) => !PaysOut || Cards == 0 || age < PayoutStart || age >= PayoutEnd ? -1 : Mathf.Min(Cards - 1, Mathf.FloorToInt((age - PayoutStart) / Step));

    /// <summary>Card pop as it is cashed out: a quick swell that settles on exactly 1.</summary>
    public float CardPop(int index, float age)
    {
        float a = age - CardAt(index);
        if (a < 0 || a > .3f) return 1;
        return 1 + .08f * Mathf.Exp(-a * 14) * Mathf.Sin(Mathf.Min(a * 22, Mathf.PI));
    }

    /// <summary>Opacity of a card in the rig column: full until cashed out, dimmed after, gone once the rig clears.</summary>
    public float CardOpacity(int index, float age)
    {
        if (!PaysOut) return 1;
        float clear = 1 - Mathf.Clamp01((age - ClearAt) / CardFadeSeconds);
        return (age >= CardAt(index) + Step * .6f ? .4f : 1) * clear;
    }

    /// <summary>Scale punch of the payout number when the tally completes, and again when a Black Market bonus has rolled in.</summary>
    public float PayoutPunch(float age)
    {
        float a = Contract && age >= ContractRollEnd ? age - ContractRollEnd : age - PayoutEnd;
        if (!PaysOut || a < 0 || a > PunchSeconds) return 1;
        return 1 + .22f * Mathf.Exp(-a * 12) * Mathf.Cos(a * 18) * (1 - a / PunchSeconds);
    }

    /// <summary>Opacity of the payout readout that takes the empty frame.</summary>
    public float PayoutOpacity(float age) => !PaysOut ? 0 : Mathf.Clamp01((age - (PayoutStart - .08f)) / .12f);
}

/// <summary>Shared count-up curve for haul readouts: an ease-out roll that lands exactly on the target.</summary>
public static class TackleHaulCount
{
    /// <summary>Value between from and to at normalized progress u (0..1).</summary>
    public static int Value(int from, int to, float u)
    {
        if (u <= 0) return from;
        if (u >= 1) return to;
        float eased = 1 - (1 - u) * (1 - u) * (1 - u);
        return from + Mathf.FloorToInt((to - from) * eased);
    }

    /// <summary>Label scale punch after a count lands: swells and settles on exactly 1 within the given seconds.</summary>
    public static float Punch(float age, float seconds = .24f, float strength = .16f)
    {
        if (age < 0 || age > seconds) return 1;
        return 1 + strength * Mathf.Exp(-age * 12) * Mathf.Cos(age * 18) * (1 - age / seconds);
    }
}
