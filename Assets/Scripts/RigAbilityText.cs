using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>Describes the authored current-level rules without substituting printed Level 1 numbers.</summary>
public static class RigAbilityText
{
    /// <summary>Formats supported effect components at their resolved level; unassigned species gain no invented ability.</summary>
    public static string Describe(RigAbilitySpec ability, int level, bool richText = true)
    {
        if (ability == null || ability.Effects.Count == 0)
            return string.IsNullOrWhiteSpace(ability?.Description) ? "No active ability." : ability.Description;
        if (ability.Description.Contains("{"))
        {
            // {amount}, {multiplier}, {percent} and {tipamount}/{tipmultiplier} (the Line Tip numbers) read the first component;
            // a trailing index ({amount1}, {multiplier1}) reads a later one.
            string text = ability.Description;
            for (int i = ability.Effects.Count - 1; i >= 0; i--)
            {
                var effect = ability.Effects[i];
                decimal value = effect.Amount(level), tip = effect.Amount(level, true);
                foreach (string suffix in i == 0 ? new[] { "0", "" } : new[] { i.ToString(CultureInfo.InvariantCulture) })
                    text = text.Replace("{tipamount" + suffix + "}", Highlight(Number(tip), richText))
                        .Replace("{tipmultiplier" + suffix + "}", Highlight(Number(1 + tip), richText))
                        .Replace("{amount" + suffix + "}", Highlight(Number(value), richText))
                        .Replace("{multiplier" + suffix + "}", Highlight(Number(1 + value), richText))
                        .Replace("{percent" + suffix + "}", Highlight(Number(value * 100), richText));
            }
            decimal first = ability.Effects[0].Amount(level);
            return text.Replace("{attempts}", first == 1 ? "attempt" : "attempts");
        }
        var lines = new List<string>();
        foreach (var effect in ability.Effects)
        {
            string number = Number(effect.Amount(level)), amount = Highlight("+" + number, richText);
            string count = Count(effect), sentence;
            string strikes = effect.Accuracy == LandingAccuracyFilter.Successful ? "Successful strikes" : effect.Accuracy == LandingAccuracyFilter.Critical ? "Critical hits"
                : effect.Accuracy == LandingAccuracyFilter.Hit ? "Non-critical hits" : "Misses";
            switch (effect.Kind)
            {
                case RigAbilityKind.LandingMultiplier:
                    sentence = strikes + " gain " + Highlight("+" + number + "x", richText) + count + "."; break;
                case RigAbilityKind.LandingBonus:
                    sentence = strikes + " gain " + amount + " Landing Points" + count + "."; break;
                case RigAbilityKind.ValueBonus:
                    sentence = Target(effect) + (effect.ValueTarget==RigValueTarget.Self ? " gains " : " gain ") + amount + " sale value" + count + "."; break;
                case RigAbilityKind.ValueMultiplier:
                    sentence = Target(effect) + (effect.ValueTarget==RigValueTarget.Self ? " gains " : " gain ") + Highlight("+"+number+"x",richText) + " sale multiplier" + count + "."; break;
                case RigAbilityKind.ExtraAttempts:
                    sentence = "Gain " + amount + " landing attempts" + count + "."; break;
                case RigAbilityKind.MissProtection:
                    sentence = "Protect " + Highlight(number, richText) + " Miss attempts each encounter" + count + "."; break;
                case RigAbilityKind.BlockInsertionBefore:
                    sentence = "Prevents insertion before this creature" + Condition(effect) + "."; break;
                case RigAbilityKind.BlockInsertionAfter:
                    sentence = "Prevents insertion after this creature" + Condition(effect) + "."; break;
                case RigAbilityKind.PeakBase:
                    sentence = strikes + " use " + number + "× the top accuracy base."; break;
                case RigAbilityKind.ZoneWidth:
                    sentence = "Widen the zone by " + Number(effect.Amount(level) * 100) + "%."; break;
                case RigAbilityKind.CriticalWidth:
                    sentence = "Widen the critical core by " + Number(effect.Amount(level) * 100) + "%, within the zone."; break;
                case RigAbilityKind.SlowInZone:
                    sentence = "The fish moves " + Number(effect.Amount(level) * 100) + "% slower inside the zone."; break;
                case RigAbilityKind.CountsAsTag:
                    sentence = (effect.ValueTarget == RigValueTarget.Self ? "This creature counts" : "Creatures within two positions count") + " as " + effect.Tag + "."; break;
                case RigAbilityKind.CopyUpstreamTag:
                    sentence = "Also counts as its upstream neighbour's tag."; break;
                case RigAbilityKind.CopyDownstreamAbility:
                    sentence = "Copies the ability and level of the creature immediately downstream."; break;
                case RigAbilityKind.LevelAura:
                    sentence = "Every creature in the rig acts " + Highlight(number, richText) + " level" + (effect.Amount(level) == 1 ? "" : "s") + " higher."; break;
                case RigAbilityKind.Devour:
                    sentence = "When placed, eats one neighbour of your choice."; break;
                default: throw new ArgumentOutOfRangeException();
            }
            if (effect.Trigger != RigAbilityTrigger.Continuous && effect.Kind != RigAbilityKind.Devour) sentence = "On " + (effect.Trigger == RigAbilityTrigger.Acquired ? "acquisition: " : effect.Trigger == RigAbilityTrigger.Upgraded ? "upgrade: " : "strike: ") + sentence;
            lines.Add(sentence);
        }
        return string.Join("\n", lines);
    }

    /// <summary>Uses the same level precision as scoring rather than a fixed number of decimal places.</summary>
    private static string Number(decimal value) => value.ToString("0.############################", CultureInfo.InvariantCulture);
    /// <summary>Accents the live coefficient, leaving all conditions readable in the body font.</summary>
    private static string Highlight(string value, bool rich) => rich ? "<color=#E9BC63>" + value + "</color>" : value;
    /// <summary>Distinguishes a per-position amount from a binary positional activation condition.</summary>
    private static string Count(RigAbilityEffect effect)
    {
        if (effect.Count == RigPositionCount.Once) return "";
        if (!effect.PerPosition) return Condition(effect);
        string species = string.IsNullOrEmpty(effect.Tag) ? "creature" : effect.Tag + " creature";
        switch (effect.Count)
        {
            case RigPositionCount.Adjacent: return " per adjacent " + species;
            case RigPositionCount.ContiguousOther: return " per other contiguous " + species;
            case RigPositionCount.Before: return " per " + species + " before it";
            case RigPositionCount.After: return " per " + species + " after it";
            default: return " per other " + species;
        }
    }
    /// <summary>Describes the same counted condition used by binary assistance and restriction rules.</summary>
    private static string Condition(RigAbilityEffect effect)
    {
        if (effect.Count == RigPositionCount.Once) return "";
        string species = string.IsNullOrEmpty(effect.Tag) ? "creature" : effect.Tag + " creature";
        switch (effect.Count)
        {
            case RigPositionCount.Adjacent: return " while adjacent to another " + species;
            case RigPositionCount.ContiguousOther: return " while connected to another contiguous " + species;
            case RigPositionCount.Before: return " while a " + species + " is before it";
            case RigPositionCount.After: return " while a " + species + " is after it";
            default: return " while another " + species + " is attached";
        }
    }
    /// <summary>Preserves authored value recipients without implying that only the source gains value.</summary>
    private static string Target(RigAbilityEffect effect)
    {
        string tag = string.IsNullOrEmpty(effect.TargetTag) ? "creatures" : effect.TargetTag + " creatures";
        switch (effect.ValueTarget)
        {
            case RigValueTarget.Adjacent: return "Adjacent " + tag;
            case RigValueTarget.Before: return tag + " before it";
            case RigValueTarget.After: return tag + " after it";
            case RigValueTarget.All: return "All " + tag;
            default: return "This creature";
        }
    }
}
