using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Validates the Black Market: how each requirement reads the rig, meeting it, the rounded-up bonus, eligibility and seeded offers (rules);
/// the contract pool, screen, phase tabs and scene bindings (assets); and a real expedition in a fresh comparison Play session
/// (persistence disabled) from setting out through signing, the rig tab, a failed Landing and the paid bonus (live).
/// Also provides the helper other live checks use to set sail through the Black Market.
/// </summary>
public static class BlackMarketChecks
{
    public const string Output = "Docs/Validation/BlackMarket/";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic, Hidden = BindingFlags.Static | BindingFlags.NonPublic;
    public static string Result { get; private set; } = "Not run";
    private static int checks;

    /// <summary>
    /// For live checks that start an expedition by setting out from the Harbor: when the Black Market opened, chooses its first
    /// offer and sets sail as a player would, fast-forwarding the signing stamp's wait (players cannot; validation only). Does nothing
    /// when no Black Market is shown.
    /// </summary>
    public static void SetSailThroughMarket()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>();
        var market = harbor != null ? harbor.BlackMarket : null;
        if (market == null || !market.IsOpen) return;
        market.Sign(0);
        market.Confirm.onClick.Invoke();
        market.CompleteSigning();
    }

    // ------------------------------------------------------------------------------------------------------------- rules
    /// <summary>Pure rules: counting each requirement, meeting it, rounding, eligibility, offers, payout, outcome schedule and tab text.</summary>
    [MenuItem("Fishing Cards/Validation/Black Market (Rules)")]
    public static int ValidateRules()
    {
        checks = 0;
        CardDefinition sardine = Card("Sardine"), mackerel = Card("Mackerel"), minnow = Card("Glass Minnow"), cod = Card("Cod"), bass = Card("Sea Bass");
        CardDefinition garfish = Card("Garfish"), mussel = Card("Mussel"), barnacle = Card("Acorn Barnacle"), flounder = Card("Flounder");
        CardDefinition lionfish = Card("Lionfish"), lanternfish = Card("Lanternfish"), octopus = Card("Small Octopus");
        var predators = Make("p", BlackMarketRequirement.SpeciesWithTag, new[] { "Predator" }, 3, 70);
        var distinct = Make("d", BlackMarketRequirement.DistinctTags, new string[0], 4, 60);
        var pair = Make("e", BlackMarketRequirement.EachTag, new[] { "Anchored", "Elusive" }, 2, 50);
        var ledger = Make("l", BlackMarketRequirement.DistinctSpecies, new string[0], 3, 65);
        var rare = Make("r", BlackMarketRequirement.SpeciesOfRarity, new string[0], 2, 65, CardRarity.Rare);
        var prize = Make("z", BlackMarketRequirement.SpeciesAtLevel, new string[0], 3, 60);
        var school = Make("t", BlackMarketRequirement.AdjacentTag, new[] { "Schooling" }, 3, 65);
        var made = new[] { predators, distinct, pair, ledger, rare, prize, school };
        try
        {
            // Unique species: duplicates of one species (several copies or the same definition twice) count once.
            Check(BlackMarketRuntime.Count(predators, new[] { cod, cod, bass }) == 2 && BlackMarketRuntime.Count(predators, new[] { cod, sardine }) == 1,
                "Predator species are not counted once each.");
            Check(BlackMarketRuntime.Count(distinct, new[] { sardine, mackerel, cod, mussel }) == 3 && BlackMarketRuntime.Count(distinct, new[] { sardine, cod, mussel, barnacle }) == 4,
                "Distinct tags are miscounted.");
            // A combination counts each tag's species up to the threshold: 2 Anchored + 2 Elusive is 4 / 4; extra species of one tag do not cover the other.
            Check(pair.Target == 4 && BlackMarketRuntime.Count(pair, new[] { barnacle, flounder, flounder }) == 2
                && BlackMarketRuntime.Count(pair, new[] { barnacle, Card("Sea Anemone"), Card("Sea Sponge"), flounder }) == 3
                && BlackMarketRuntime.Evaluate(pair, new[] { barnacle, Card("Sea Anemone"), flounder, octopus }).Complete, "A tag combination is miscounted.");
            Check(BlackMarketRuntime.Count(ledger, new[] { sardine, sardine, cod, mussel }) == 3, "Different species are miscounted.");
            Check(BlackMarketRuntime.Count(rare, new[] { lionfish, lanternfish, cod }) == 2 && BlackMarketRuntime.Count(rare, new[] { cod, bass }) == 0
                && BlackMarketRuntime.Count(rare, new[] { Card("Harbor Leviathan") }) == 1, "Rare-or-rarer species are miscounted.");
            // Levels come from duplicate captures in the rig; side by side reads the rig's order.
            var rig = new RigRuntime();
            foreach (var c in new[] { sardine, mackerel, cod, minnow, sardine, sardine })
                Check(rig.TryAcquire(rig.Revision, c, rig.Members.Length, out _, out string error), "Could not build the level fixture: " + error);
            Check(BlackMarketRuntime.Count(prize, rig.Members) == 3 && BlackMarketRuntime.Evaluate(prize, rig.Members).Complete
                && BlackMarketRuntime.Count(prize, new[] { sardine, sardine }) == 1, "A species' upgrade level is not read from the rig.");
            Check(BlackMarketRuntime.Count(school, rig.Members) == 2 && BlackMarketRuntime.Count(school, new[] { sardine, mackerel, minnow, cod }) == 3
                && BlackMarketRuntime.Count(school, new[] { sardine, cod, mackerel, minnow }) == 2, "Side-by-side species are miscounted.");
            // One requirement: met pays its bonus, short of it pays nothing.
            Check(!BlackMarketRuntime.Evaluate(predators, new[] { cod, bass }).Complete && BlackMarketRuntime.Evaluate(predators, new[] { cod, bass }).BonusPercent == 0
                && BlackMarketRuntime.Evaluate(predators, new[] { cod, bass, garfish, lionfish }).BonusPercent == 70, "Meeting the requirement does not pay its bonus alone.");
            // Rounded up, never negative, saturating.
            Check(BlackMarketRuntime.Bonus(200, 70) == 140 && BlackMarketRuntime.Bonus(101, 30) == 31 && BlackMarketRuntime.Bonus(1, 1) == 1 && BlackMarketRuntime.Bonus(0, 70) == 0
                && BlackMarketRuntime.Bonus(57, 0) == 0 && BlackMarketRuntime.Bonus(int.MaxValue, 100) == int.MaxValue, "The bonus is not rounded up (or overflows).");
            var settled = BlackMarketRuntime.Settle(predators, new[] { cod, bass, garfish, sardine }, 101);
            Check(settled.Progress.Complete && settled.Bonus == 71 && settled.Total == 172, "Settlement does not apply the met contract to the normal haul.");
            Check(BlackMarketRuntime.Settle(predators, new[] { cod, bass }, 101).Bonus == 0, "An unmet contract paid a bonus.");
            // Eligibility against available species, and offers.
            var schoolingFour = Make("s4", BlackMarketRequirement.SpeciesWithTag, new[] { "Schooling" }, 4, 50);
            Check(!BlackMarketRuntime.IsEligible(schoolingFour, new[] { sardine, mackerel, minnow }) && BlackMarketRuntime.IsEligible(predators, new[] { cod, bass, garfish })
                && BlackMarketRuntime.IsEligible(prize, new[] { cod }) && !BlackMarketRuntime.IsEligible(prize, new CardDefinition[0])
                && BlackMarketRuntime.IsEligible(school, new[] { cod, sardine, mussel, mackerel, minnow }) && !BlackMarketRuntime.IsEligible(school, new[] { sardine, mackerel })
                && !BlackMarketRuntime.IsEligible(rare, new[] { lionfish, cod }), "Eligibility ignores what the player can find.");
            Check(Make("bad", BlackMarketRequirement.SpeciesWithTag, new[] { "Predator" }, 3, 0).Validate() != null
                && Make("bad2", BlackMarketRequirement.SpeciesWithTag, new[] { "Small" }, 2, 40).Validate() != null
                && Make("bad3", BlackMarketRequirement.EachTag, new[] { "Anchored" }, 1, 40).Validate() != null
                && Make("bad4", BlackMarketRequirement.SpeciesAtLevel, new string[0], 1, 40).Validate() != null
                && Make("bad5", BlackMarketRequirement.AdjacentTag, new string[0], 3, 40).Validate() != null
                && made.All(c => c.Validate() == null), "Authoring validation accepts broken contracts or rejects a good one.");
            var pool = ScriptableObject.CreateInstance<BlackMarketContractPool>();
            pool.Author(new[] { predators, distinct, pair, schoolingFour }, 3);
            var available = new[] { sardine, mackerel, minnow, cod, bass, garfish, mussel, barnacle, flounder, Card("Sea Anemone"), octopus };
            var offers = BlackMarketRuntime.Offer(pool, available, new System.Random(5));
            var again = BlackMarketRuntime.Offer(pool, available, new System.Random(5));
            Check(offers.Length == 3 && offers.Distinct().Count() == 3 && !offers.Contains(schoolingFour) && offers.SequenceEqual(again),
                "Offers are not three distinct eligible contracts, or not reproducible for a seed.");
            UnityEngine.Object.DestroyImmediate(pool); UnityEngine.Object.DestroyImmediate(schoolingFour);
            // The payout carries the bonus; the normal haul is unchanged.
            var result = new FishingRunResult(); var haul = new[] { new CardInstance(1, cod), new CardInstance(2, bass), new CardInstance(3, garfish) };
            result.RecordLandingFailure(haul, 0); int normal = result.HaulValue;
            result.RecordBlackMarket(BlackMarketRuntime.Settle(predators, new[] { cod, bass, garfish }, normal));
            var rewards = new RunRewardRuntime(); int gold = rewards.AwardGold(result);
            Check(result.HaulValue == normal && result.BlackMarketBonus == BlackMarketRuntime.Bonus(normal, 70) && result.Payout == normal + result.BlackMarketBonus && gold == result.Payout
                && result.BlackMarketContract == predators.DisplayName && result.BlackMarketPercent == 70, "The payout does not add the rounded-up bonus to the normal haul.");
            // The Escaped beat adds a contract step after the haul tally and ends on haul + bonus.
            var plain = LandingOutcomeTiming.For(LandingOutcomeKind.Escaped, 3); var withBonus = LandingOutcomeTiming.For(LandingOutcomeKind.Escaped, 3, true);
            int[] values = { 10, 20, 30 };
            Check(Mathf.Approximately(withBonus.Duration - plain.Duration, LandingOutcomeTiming.ContractSeconds) && !LandingOutcomeTiming.For(LandingOutcomeKind.Landed, 3, true).Contract,
                "The contract step does not extend only the Escaped beat.");
            Check(withBonus.Payout(withBonus.ContractAt - .01f, values, 60, 42) == 60 && withBonus.Payout(withBonus.ContractRollEnd + .01f, values, 60, 42) == 102
                && withBonus.ContractOpacity(withBonus.ContractAt - .01f) == 0 && withBonus.ContractOpacity(withBonus.ContractRollEnd) == 1 && withBonus.ContractStamp(withBonus.ContractAt + 1) == 1,
                "The bonus does not stamp in after the haul and roll into the total.");
            Check(BlackMarketTracker.NoteFor(BlackMarketRuntime.Evaluate(predators, new[] { cod, bass })) == "2/3"
                && BlackMarketTracker.NoteFor(BlackMarketRuntime.Evaluate(predators, new[] { cod, bass, garfish })) == "+70%"
                && BlackMarketTracker.ProgressFor(BlackMarketRuntime.Evaluate(predators, new[] { cod, bass, garfish })) == "3 / 3  \u00b7  MET +70%"
                && BlackMarketTracker.ProgressFor(BlackMarketRuntime.Evaluate(predators, new[] { cod })) == "1 / 3",
                "The ear's count or the contract's progress line is wrong.");
            Check(BlackMarketTracker.Ease(0) == 0 && BlackMarketTracker.Ease(1) == 1 && Mathf.Approximately(BlackMarketTracker.Ease(.5f), .5f) && BlackMarketTracker.Ease(.1f) < .1f,
                "The drawer does not ease in and settle.");
            Check(TackleBlackMarketView.Need(predators) == "3 Predator species" && TackleBlackMarketView.Need(distinct) == "4 different tags"
                && TackleBlackMarketView.Need(pair) == "2 Anchored + 2 Elusive" && TackleBlackMarketView.Need(ledger) == "3 different species"
                && TackleBlackMarketView.Need(rare) == "2 Rare species" && TackleBlackMarketView.Need(prize) == "1 species at Lv 3"
                && TackleBlackMarketView.Need(school) == "3 Schooling side by side", "Contract requirements are not phrased plainly.");
            Check(TackleBlackMarketView.Counting(predators) == "COUNTS UNIQUE SPECIES" && TackleBlackMarketView.Counting(rare) == "COUNTS RARE OR RARER"
                && TackleBlackMarketView.Counting(prize) == "COUNTS UPGRADE LEVELS" && TackleBlackMarketView.Counting(school) == "COUNTS RIG POSITIONS",
                "A contract's counting chip does not say how it reads the rig.");
        }
        finally { foreach (var c in made) UnityEngine.Object.DestroyImmediate(c); }
        return checks;
    }

    // ------------------------------------------------------------------------------------------------------------- assets
    /// <summary>The pool content, the screen prefab, the tab on every phase prefab and (in the comparison scene) the bindings.</summary>
    [MenuItem("Fishing Cards/Validation/Black Market (Assets)")]
    public static int ValidateAssets()
    {
        checks = 0;
        var pool = AssetDatabase.LoadAssetAtPath<BlackMarketContractPool>(TackleBlackMarketSetup.PoolPath);
        Check(pool != null && pool.OfferCount == 3 && pool.Contracts.Length == 12 && pool.Contracts.All(c => c != null && c.Validate() == null && c.Emblem != null)
            && pool.Contracts.Select(c => c.ContractId).Distinct().Count() == 12 && pool.Contracts.Select(c => c.Emblem).Distinct().Count() == 12,
            "The contract pool is missing, invalid, offers other than three, or is not the twelve contracts with their own emblems.");
        // Painted bills: each listed contract shows its own bill, and every bill's lettering matches its contract's values.
        Check(TackleBlackMarketSetup.PaintedBills.All(b => pool.Contracts.Any(c => c.ContractId == b.id && c.Bill != null && c.Bill == TackleBlackMarketSetup.Bill(b.id)))
            && pool.Contracts.Where(c => c.Bill != null).Select(c => c.Bill).Distinct().Count() == TackleBlackMarketSetup.PaintedBills.Length,
            "A contract with a painted bill does not show its own bill.");
        foreach (var contract in pool.Contracts) Check(contract.BillMismatch() == null, contract.BillMismatch());
        foreach (string path in Directory.GetFiles(TackleBlackMarketSetup.BillRoot, "bill-*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            Check(importer.filterMode == FilterMode.Bilinear && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.CompressedHQ,
                "A painted bill is not filtered smoothly and compressed at high quality: " + path);
        }
        var available = AvailableShallows();
        Check(pool.Contracts.All(c => BlackMarketRuntime.IsEligible(c, available)), "A pooled contract cannot be completed with the creatures in Shallows.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TackleBlackMarketSetup.PrefabPath);
        var view = new SerializedObject(prefab.GetComponent<TackleBlackMarketView>());
        var cards = view.FindProperty("cards");
        Check(cards.arraySize == 3 && Enumerable.Range(0, 3).All(i => new[] { "button", "lift", "dim", "stamp", "signedOutline", "name", "buyer", "wanted",
            "counting", "emblem", "need", "reward", "paintedBill", "nativeFace" }.All(f => cards.GetArrayElementAtIndex(i).FindPropertyRelative(f).objectReferenceValue != null)),
            "A contract card is missing a binding.");
        // The signed contract is outlined exactly like a selected item in the tackle shop: the same yellow, a thin ring around
        // the bill, riding on the bill and hidden until signed.
        Check(Enumerable.Range(0, 3).All(i =>
        {
            var outline = ((GameObject)cards.GetArrayElementAtIndex(i).FindPropertyRelative("signedOutline").objectReferenceValue).GetComponent<UnityEngine.UI.Image>();
            var painted = outline.transform.parent.Find("Painted bill");
            return !outline.gameObject.activeSelf && outline.color == TackleShopSetup.SelectionOutline && outline.sprite != null
                && outline.sprite.name == "contract-outline" && outline.transform.parent.Find("Native face/Bill") != null && painted != null
                && outline.transform.GetSiblingIndex() == painted.GetSiblingIndex() + 1;
        }), "The signed contract is not outlined like a selected shop item.");
        Check(Enumerable.Range(0, 3).All(i =>
        {
            var button = (UnityEngine.UI.Button)cards.GetArrayElementAtIndex(i).FindPropertyRelative("button").objectReferenceValue;
            var hover = button.GetComponent<TackleHoverLift>(); if (hover == null) return false;
            var data = new SerializedObject(hover); var face = (RectTransform)data.FindProperty("face").objectReferenceValue;
            var shadow = (CanvasGroup)data.FindProperty("shadow").objectReferenceValue;
            return face != null && face.parent == (RectTransform)cards.GetArrayElementAtIndex(i).FindPropertyRelative("lift").objectReferenceValue
                && face.Find("Press") != null && shadow != null && shadow.alpha == 0 && !shadow.blocksRaycasts;
        }), "A contract does not rise over a hidden shadow on hover.");
        var candle = prefab.GetComponentInChildren<CandleFlicker>(true);
        Check(candle != null && candle.transform.GetSiblingIndex() == prefab.transform.Find("1920x1080 Stage/Desk").GetSiblingIndex() + 1,
            "The candle's flame layer is missing or not drawn just above the background.");
        if (candle != null)
        {
            var flicker = new SerializedObject(candle); var frames = flicker.FindProperty("frames");
            Check(frames.arraySize == 8 && Enumerable.Range(0, 8).All(i => frames.GetArrayElementAtIndex(i).objectReferenceValue != null)
                && flicker.FindProperty("flame").objectReferenceValue is UnityEngine.UI.Image flame && flame.sprite == frames.GetArrayElementAtIndex(0).objectReferenceValue
                && flicker.FindProperty("glow").objectReferenceValue is CanvasGroup glow && !glow.blocksRaycasts
                && flicker.FindProperty("core").objectReferenceValue is CanvasGroup core && !core.blocksRaycasts
                && new[] { glow, core }.All(g => g.GetComponent<UnityEngine.UI.Image>().material.shader.name == "Deepwater/UI Light"),
                "The candle does not have its eight flame frames, rest frame and both additive lights bound.");
        }
        Check(view.FindProperty("nativeOutline").objectReferenceValue == AssetDatabase.LoadAssetAtPath<Sprite>(TackleBlackMarketSetup.ArtRoot + "contract-outline.png")
            && view.FindProperty("paintedOutline").objectReferenceValue == TackleBlackMarketSetup.BillOutline(),
            "The screen does not have both selection rings (native and painted bill) bound.");
        Check(new[] { "confirm", "back", "status", "statusDetail", "sound", "backLabel", "sailFace", "sailRest", "sailActive", "sailCaption" }
            .All(f => view.FindProperty(f).objectReferenceValue != null), "The screen's controls are unbound.");
        // The painted title stands on the desk without a plate; Back is painted lettering over a hidden plate; the footer starts empty.
        var marketStage = prefab.transform.Find("1920x1080 Stage");
        Sprite MarketArt(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(TackleBlackMarketSetup.ArtRoot + name + ".png");
        bool Placed(string child, string sprite, Rect bounds)
        {
            var image = marketStage.Find(child)?.GetComponent<UnityEngine.UI.Image>();
            return image != null && image.sprite == MarketArt(sprite) && !image.raycastTarget
                && image.rectTransform.anchoredPosition == new Vector2(bounds.x, -bounds.y) && image.rectTransform.sizeDelta == bounds.size;
        }
        // The title is live lettering in the bundled title font (Alfa Slab One), fitted to the painted wordmark's place, over its shadow copy.
        TMPro.TMP_Text TitleText(string child) => marketStage.Find(child)?.GetComponent<TMPro.TMP_Text>();
        var heading = TitleText("Heading"); var headingShadow = TitleText("Heading shadow");
        var bounds = TackleBlackMarketSetup.TitleBounds;
        Check(heading != null && headingShadow != null && heading.font == TackleBlackMarketSetup.TitleFont() && headingShadow.font == heading.font
            && heading.font.atlasPopulationMode == TMPro.AtlasPopulationMode.Static && heading.font.HasCharacters(TackleBlackMarketSetup.TitleText)
            && heading.text == TackleBlackMarketSetup.TitleText && headingShadow.text == heading.text && !heading.raycastTarget && !headingShadow.raycastTarget
            && heading.rectTransform.anchoredPosition == new Vector2(bounds.x, -bounds.y) && heading.rectTransform.sizeDelta == bounds.size
            && headingShadow.rectTransform.anchoredPosition == new Vector2(bounds.x + 3, -bounds.y - 4)
            && headingShadow.transform.GetSiblingIndex() < heading.transform.GetSiblingIndex() && AssetDatabase.LoadAssetAtPath<Sprite>(TackleBlackMarketSetup.ArtRoot + "market-title.png") == null,
            "The title is not live Alfa Slab One lettering over its shadow at the wordmark's place, or the painted wordmark remains.");
        Check(Placed("Title flourishes", "market-title-flourishes", new Rect(478, 57, 964, 44)) && Placed("Title divider", "market-title-divider", new Rect(639, 109, 642, 37))
            && marketStage.Find("Title plate") == null, "The title's flourishes and rule are not placed, or the title plate remains.");
        var backButton = (UnityEngine.UI.Button)view.FindProperty("back").objectReferenceValue; var backRect = (RectTransform)backButton.transform;
        var backLabel = (UnityEngine.UI.Image)view.FindProperty("backLabel").objectReferenceValue;
        var backVisual = backRect.Find("Visual");
        Check(backRect.anchoredPosition == new Vector2(205, -942) && backRect.sizeDelta == new Vector2(320, 92) && !backVisual.GetComponent<UnityEngine.UI.Image>().enabled
            && backVisual.Find("Arrow")?.GetComponent<UnityEngine.UI.Image>().sprite == MarketArt("market-back-arrow") && backLabel.sprite == MarketArt("market-back-label")
            && backLabel.transform.parent == backVisual && !backLabel.raycastTarget && backLabel.color == Color.white && backRect.Find("Visual/Back caption") == null,
            "Back is not the painted arrow and lettering over its hidden plate.");
        var sailFace = (UnityEngine.UI.Image)view.FindProperty("sailFace").objectReferenceValue;
        Check(sailFace.sprite == MarketArt(TackleBlackMarketSetup.SailPlate) && view.FindProperty("sailActive").objectReferenceValue == MarketArt(TackleBlackMarketSetup.SailActivePlate)
            && ((TMPro.TMP_Text)view.FindProperty("status").objectReferenceValue).text == "" && ((TMPro.TMP_Text)view.FindProperty("statusDetail").objectReferenceValue).text == "",
            "Set Sail does not rest on its plate with its lit face bound, or the footer does not start empty.");
        foreach (string path in Directory.GetFiles(TackleBlackMarketSetup.ArtRoot, "*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
            bool soft = TackleBlackMarketSetup.IsSoft(path);
            Check(importer.filterMode == (soft ? FilterMode.Bilinear : FilterMode.Point) && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed,
                "Black Market art is filtered or compressed: " + path);
        }
        foreach (string path in new[] { LandingChallengeSetup.PrefabPath, RigBuildingSetup.PrefabPath })
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path); var stage = root.transform.Find("1920x1080 Stage");
            var tracker = stage.Find(TackleBlackMarketSetup.TrackerName)?.GetComponent<BlackMarketTracker>();
            var data = tracker != null ? new SerializedObject(tracker) : null;
            var ear = data != null ? (UnityEngine.UI.Button)data.FindProperty("ear").objectReferenceValue : null;
            var card = data != null ? (RectTransform)data.FindProperty("cardRect").objectReferenceValue : null;
            var drawer = data != null ? (RectTransform)data.FindProperty("drawer").objectReferenceValue : null;
            var host = (MonoBehaviour)root.GetComponentInChildren<LandingChallengeView>(true) ?? root.GetComponentInChildren<RigBuildingView>(true);
            var earRect = ear != null ? (RectTransform)ear.transform : null;
            Check(tracker != null && tracker.transform.GetSiblingIndex() == stage.childCount - 1 && stage.Find("Contract Tracker") == null && drawer != null && !drawer.gameObject.activeSelf
                && ear != null && ear.transform.parent == drawer && card != null && card.parent == drawer && card.GetSiblingIndex() > ear.transform.GetSiblingIndex()
                && data.FindProperty("shadow").objectReferenceValue != null && tracker.GetComponent<UnityEngine.UI.RectMask2D>() != null
                && new[] { "earCount", "card", "cardGroup", "title", "buyer", "wanted", "counting", "need", "reward", "progress", "emblem",
                    "metMark", "paintedBill", "nativeFace" }.All(f => data.FindProperty(f).objectReferenceValue != null)
                && new SerializedObject(host).FindProperty("contractTracker").objectReferenceValue == tracker, "The contract bookmark is missing, unbound or showing at rest on " + path);
            var earArt = earRect.Find("Visual").GetComponent<UnityEngine.UI.Image>();
            float drawerX = drawer.anchoredPosition.x, travel = data.FindProperty("travel").floatValue;
            Check(AssetDatabase.GetAssetPath(earArt.sprite) == TackleBlackMarketSetup.ArtRoot + "contract-bookmark.png" && earRect.Find("Visual/Seal") != null
                && drawerX + earRect.anchoredPosition.x + earRect.sizeDelta.x >= 1920 && drawerX + earRect.anchoredPosition.x <= 1920 - 56,
                "The closed bookmark ear does not reach the right screen edge with its seal showing, on " + path);
            float openRight = drawerX - travel + card.anchoredPosition.x + card.sizeDelta.x;
            Check(drawerX + card.anchoredPosition.x >= 1920 && openRight > 1920 && openRight <= 1920 + 24 && drawerX - travel + card.anchoredPosition.x >= 0,
                "Closed, the contract shows on screen, or slid in it is not glued to the right edge with its border just past it, on " + path);
        }
        var outcomeData = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>(LandingChallengeSetup.PrefabPath).GetComponent<LandingOutcome>());
        var line = (CanvasGroup)outcomeData.FindProperty("contractLine").objectReferenceValue;
        Check(line != null && line.alpha == 0 && outcomeData.FindProperty("contractSeal").objectReferenceValue != null && outcomeData.FindProperty("contractLabel").objectReferenceValue != null
            && line.transform.parent == ((CanvasGroup)outcomeData.FindProperty("payout").objectReferenceValue).transform, "The HAUL PAID readout has no hidden Black Market line.");
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(FindObjectsInactive.Include);
        if (harbor != null)
        {
            Check(harbor.BlackMarket != null && !harbor.BlackMarket.gameObject.activeSelf && harbor.Controller.BlackMarketPool == pool
                && new SerializedObject(harbor.BlackMarket).FindProperty("blockedHarborContent").objectReferenceValue != null, "The comparison scene's Black Market is not bound.");
        }
        return checks;
    }

    // ------------------------------------------------------------------------------------------------------------- live
    /// <summary>Runs in a fresh comparison Play session.</summary>
    [MenuItem("Fishing Cards/Validation/Black Market (Live)")]
    public static void Begin()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter a fresh comparison Play session.");
        Result = "Running"; checks = 0; var owner = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>().Controller;
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false,\"running\":true}");
        owner.SetDebugSaveResetPending(true); Application.runInBackground = true; owner.StartCoroutine(Guarded(Run()));
    }

    private static IEnumerator Run()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var owner = harbor.Controller; var market = harbor.BlackMarket;

        Check(!harbor.TryStartNewRun() && !owner.RunActive, "Setting out started the expedition before the Black Market.");
        yield return null;
        Check(market.IsOpen && !owner.RunActive, "Setting out did not open the Black Market.");
        var offers = owner.BlackMarketOffers.ToArray(); long revision = owner.BlackMarketOfferRevision;
        Check(offers.Length == 3 && offers.Distinct().Count() == 3 && offers.All(c => BlackMarketRuntime.IsEligible(c, owner.BlackMarketAvailableSpecies())),
            "The Black Market did not offer three distinct achievable contracts.");
        Check(!market.Confirm.interactable && owner.SignedContract == null, "Set Sail is available before a contract is signed.");
        market.Confirm.onClick.Invoke(); Check(!owner.RunActive, "An expedition started without a signed contract.");
        var marketData = new SerializedObject(market);
        TMPro.TMP_Text Field(string f) => (TMPro.TMP_Text)marketData.FindProperty(f).objectReferenceValue;
        var sailFace = (UnityEngine.UI.Image)marketData.FindProperty("sailFace").objectReferenceValue;
        Check(Field("status").text == "" && Field("statusDetail").text == "" && sailFace.sprite == (Sprite)marketData.FindProperty("sailRest").objectReferenceValue,
            "Before a buyer is chosen the footer is not empty, or Set Sail is not on its resting plate.");
        // Back's lettering turns gold under the pointer and white again when it leaves.
        var backButton = (UnityEngine.UI.Button)marketData.FindProperty("back").objectReferenceValue;
        var backFeedback = backButton.GetComponent<TackleButtonFeedback>(); var backLabel = (UnityEngine.UI.Image)marketData.FindProperty("backLabel").objectReferenceValue;
        var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        backFeedback.OnPointerEnter(pointer); yield return null;
        Check(backLabel.color == marketData.FindProperty("backHover").colorValue, "Back's lettering does not turn gold under the pointer.");
        backFeedback.OnPointerExit(pointer); yield return null;
        Check(backLabel.color == Color.white, "Back's lettering does not return to white when the pointer leaves.");
        // ...and under keyboard navigation focus.
        var keys = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.LeftArrow)); UnityEngine.InputSystem.InputSystem.Update();
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(backButton.gameObject);
        UnityEngine.InputSystem.InputSystem.QueueStateEvent(keys, new UnityEngine.InputSystem.LowLevel.KeyboardState()); UnityEngine.InputSystem.InputSystem.Update(); yield return null;
        Check(backLabel.color == marketData.FindProperty("backHover").colorValue, "Back's lettering does not turn gold under keyboard focus.");
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null); yield return null;
        Check(backLabel.color == Color.white, "Back's lettering does not return to white when focus leaves.");
        // Each offer shows its painted bill, or the native bill for a contract that has none yet.
        var offerCards = new SerializedObject(market).FindProperty("cards");
        Check(Enumerable.Range(0, 3).All(i =>
        {
            var element = offerCards.GetArrayElementAtIndex(i);
            var bill = (UnityEngine.UI.Image)element.FindPropertyRelative("paintedBill").objectReferenceValue;
            var face = (GameObject)element.FindPropertyRelative("nativeFace").objectReferenceValue;
            bool painted = offers[i].Bill != null;
            return bill.enabled == painted && bill.sprite == offers[i].Bill && face.activeSelf == !painted;
        }), "An offer does not show its painted bill (or the native bill when it has none).");
        Check(Enumerable.Range(0, 3).All(i => ((GameObject)offerCards.GetArrayElementAtIndex(i).FindPropertyRelative("dim").objectReferenceValue).activeSelf),
            "The offers are not all dimmed before one is chosen.");
        yield return new WaitForEndOfFrame(); Capture("Offers");
        // Choosing a buyer names it and its bonus in the footer and lights Set Sail; choosing another updates both.
        for (int i = 0; i < 2; i++)
        {
            market.Sign(i);
            Check(Field("status").text == offers[i].DisplayName.ToUpperInvariant() && Field("statusDetail").text == "+" + offers[i].BonusPercent + "% TOTAL HAUL"
                && sailFace.sprite == (Sprite)marketData.FindProperty("sailActive").objectReferenceValue
                && Field("sailCaption").color == marketData.FindProperty("sailCaptionActive").colorValue,
                "Choosing " + offers[i].DisplayName + " did not show it and its bonus in the footer, or did not light Set Sail.");
        }
        yield return new WaitForEndOfFrame(); Capture("BuyerChosen");
        // Back returns to the Harbor's shop; setting out again draws fresh offers with the footer cleared.
        backButton.onClick.Invoke(); yield return null;
        Check(!market.IsOpen && harbor.HubVisible && !owner.RunActive, "Back did not return to the Harbor.");
        harbor.TryStartNewRun(); yield return null;
        Check(market.IsOpen && owner.BlackMarketOfferRevision != revision, "Reopening the Black Market did not draw fresh offers.");
        Check(owner.SignedContract == null && Field("status").text == "" && Field("statusDetail").text == "" && sailFace.sprite == (Sprite)marketData.FindProperty("sailRest").objectReferenceValue,
            "Reopening the Black Market did not clear the footer and rest Set Sail.");
        Check(!owner.TrySignBlackMarketContract(revision, 0), "A stale offer could be signed.");
        market.Sign(1);
        var signed = owner.SignedContract; var cardData = new SerializedObject(market).FindProperty("cards");
        GameObject State(int i, string f) => (GameObject)cardData.GetArrayElementAtIndex(i).FindPropertyRelative(f).objectReferenceValue;
        var ringSprite = State(1, "signedOutline").GetComponent<UnityEngine.UI.Image>().sprite;
        Check(ringSprite == (Sprite)new SerializedObject(market).FindProperty(signed.Bill != null ? "paintedOutline" : "nativeOutline").objectReferenceValue,
            "The signed contract's ring does not follow its bill's edge.");
        Check(signed == owner.BlackMarketOffers[1] && market.Confirm.interactable && !State(1, "stamp").activeSelf && State(1, "signedOutline").activeSelf && !State(1, "dim").activeSelf
            && State(0, "dim").activeSelf && State(2, "dim").activeSelf, "Choosing did not outline the chosen contract (unstamped) and pass over the others.");
        // Set Sail stamps the contract first; the expedition starts only after the stamp has landed and held.
        float sailPressed = Time.unscaledTime;
        market.Confirm.onClick.Invoke(); yield return null;
        Check(market.Stamping && market.StampedIndex == 1 && State(1, "stamp").activeSelf && !owner.RunActive && market.IsOpen,
            "Set Sail did not start stamping the chosen contract before setting sail.");
        market.Sign(0);
        Check(owner.SignedContract == signed, "The choice could change while the contract was being stamped.");
        market.Confirm.onClick.Invoke(); yield return null;
        Check(market.Stamping && !owner.RunActive && market.IsOpen, "Pressing Set Sail again skipped the signing stamp.");
        yield return new WaitForSecondsRealtime(.35f); yield return new WaitForEndOfFrame(); Capture("Signed");
        while (!owner.RunActive && Time.unscaledTime - sailPressed < 5) yield return null;
        var fields = new SerializedObject(market);
        float minimum = LandingScoreRush.ReducedMotionPreferred ? fields.FindProperty("reducedMotionHold").floatValue
            : fields.FindProperty("stampFall").floatValue + fields.FindProperty("stampHold").floatValue;
        Check(owner.RunActive && !market.IsOpen && owner.ActiveContract == signed && owner.BlackMarketOffers.Count == 0 && Time.unscaledTime - sailPressed >= minimum,
            "Set Sail did not start the expedition with the signed contract after the stamp landed and held.");
        // Seed the rig with species that meet the contract (the rig is the only thing it is judged on): a level contract catches
        // its one species again until it reaches the level.
        var species = Satisfying(signed, owner.BlackMarketAvailableSpecies());
        foreach (var card in species) Check(owner.Rig.TryAcquire(owner.Rig.Revision, card, owner.Rig.Members.Length, out _, out _), "Could not seed the rig fixture.");
        if (signed.Requirement == BlackMarketRequirement.SpeciesAtLevel)
            for (int level = 1; level < signed.Threshold; level++)
                Check(owner.Rig.TryAcquire(owner.Rig.Revision, species[0], owner.Rig.Members.Length, out _, out _), "Could not upgrade the rig fixture.");
        // A duplicate copy upgrades its species in place; unique-species counting must not count it again.
        Check(owner.Rig.TryAcquire(owner.Rig.Revision, species[0], owner.Rig.Members.Length, out bool upgraded, out _) && upgraded && owner.Rig.Members.Length == species.Length,
            "A duplicate did not upgrade its species in place."); 
        typeof(FishingRunController).GetMethod("RefreshViews", Private).Invoke(owner, null); yield return null;
        var progress = owner.ActiveContractProgress;
        Check(progress.Complete && (signed.Requirement == BlackMarketRequirement.SpeciesAtLevel ? progress.Count == signed.Threshold + 1 : progress.Count == signed.Target),
            "Duplicate copies or the seeded species did not meet the contract (each species read once).");
        var tracker = UnityEngine.Object.FindObjectsByType<BlackMarketTracker>(FindObjectsSortMode.None).FirstOrDefault(t => t.isActiveAndEnabled);
        Check(tracker != null && tracker.Showing && !tracker.IsOpen && tracker.Note == "+" + signed.BonusPercent + "%",
            "The bookmark ear does not show the contract's secured share.");
        yield return new WaitForEndOfFrame(); Capture("Bookmark");
        // Pressing the ear slides the contract out of it: mid-way it is still small, tilted and on its way; then it rests open.
        var cardRect = tracker.Contract; var drawer = tracker.Drawer;
        Vector2 closed = drawer.anchoredPosition; Vector3 earStart = tracker.Ear.transform.position, cardStart = cardRect.position;
        tracker.Ear.onClick.Invoke(); yield return null;
        Check(tracker.IsOpen && tracker.Openness > 0, "Pressing the ear did not start sliding the drawer in.");
        tracker.HoldAt(.5f);
        Vector3 earMoved = tracker.Ear.transform.position - earStart, cardMoved = cardRect.position - cardStart;
        Check(drawer.anchoredPosition.x < closed.x && drawer.anchoredPosition.x > closed.x - tracker.Travel && Mathf.Approximately(drawer.anchoredPosition.y, closed.y)
            && Vector3.Distance(earMoved, cardMoved) < .01f && cardRect.localScale == Vector3.one && cardRect.localRotation == Quaternion.identity,
            "Mid-slide, the ear and the contract do not travel together straight in from the edge.");
        yield return new WaitForEndOfFrame(); Capture("Bookmark-Sliding");
        tracker.Release();
        double settled = Time.realtimeSinceStartupAsDouble + .6;
        while (Time.realtimeSinceStartupAsDouble < settled) yield return null;
        var group = (CanvasGroup)new SerializedObject(tracker).FindProperty("cardGroup").objectReferenceValue;
        Check(tracker.Openness == 1 && Mathf.Approximately(drawer.anchoredPosition.x, closed.x - tracker.Travel) && group.blocksRaycasts,
            "The drawer did not come to rest slid in by exactly its travel.");
        var progressText = (TMPro.TMP_Text)new SerializedObject(tracker).FindProperty("progress").objectReferenceValue;
        Check(progressText.text == BlackMarketTracker.ProgressFor(progress), "The open contract does not show its progress.");
        var trackerFields = new SerializedObject(tracker);
        var drawerBill = (UnityEngine.UI.Image)trackerFields.FindProperty("paintedBill").objectReferenceValue;
        Check(drawerBill.enabled == (signed.Bill != null) && drawerBill.sprite == signed.Bill
            && ((GameObject)trackerFields.FindProperty("nativeFace").objectReferenceValue).activeSelf == (signed.Bill == null)
            && ((UnityEngine.UI.Image)trackerFields.FindProperty("metMark").objectReferenceValue).enabled,
            "The open contract does not show its painted bill (or the native bill) with the met mark.");
        yield return new WaitForEndOfFrame(); Capture("Bookmark-Open");
        ((UnityEngine.UI.Button)new SerializedObject(tracker).FindProperty("card").objectReferenceValue).onClick.Invoke();
        settled = Time.realtimeSinceStartupAsDouble + .5;
        while (Time.realtimeSinceStartupAsDouble < settled) yield return null;
        Check(!tracker.IsOpen && tracker.Openness == 0 && drawer.anchoredPosition == closed && !group.blocksRaycasts, "Pressing the contract did not slide the drawer back out.");
        // End the expedition with a failed Landing: the contract is settled on the rig as it stands and paid with the haul.
        RigBuildingSceneChecks.ForceNextCreature(owner, Card("Cod"));
        yield return RigBuildingSceneChecks.Enter(owner);
        owner.CompleteLandingReveal(); TacklePhaseTransitionChecks.Settle(); yield return null; yield return null;
        // The Landing screen has its own drawer: slide it in and out during the challenge.
        var landingDrawer = UnityEngine.Object.FindObjectsByType<BlackMarketTracker>(FindObjectsSortMode.None).FirstOrDefault(t => t.isActiveAndEnabled && t.Showing
            && t.GetComponentInParent<LandingChallengeView>(true) != null);
        Check(landingDrawer != null && !landingDrawer.IsOpen, "The Landing screen has no closed contract drawer.");
        Vector2 landingClosed = landingDrawer.Drawer.anchoredPosition;
        landingDrawer.Ear.onClick.Invoke();
        double landingSettle = Time.realtimeSinceStartupAsDouble + .6; while (Time.realtimeSinceStartupAsDouble < landingSettle) yield return null;
        Check(landingDrawer.Openness == 1 && Mathf.Approximately(landingDrawer.Drawer.anchoredPosition.x, landingClosed.x - landingDrawer.Travel), "The Landing drawer did not slide in.");
        yield return new WaitForEndOfFrame(); Capture("Bookmark-Landing");
        landingDrawer.Ear.onClick.Invoke();
        landingSettle = Time.realtimeSinceStartupAsDouble + .6; while (Time.realtimeSinceStartupAsDouble < landingSettle) yield return null;
        Check(landingDrawer.Openness == 0 && landingDrawer.Drawer.anchoredPosition == landingClosed, "The Landing drawer did not slide back out.");
        int goldBefore = owner.TotalGold;
        yield return Fail(owner);
        double wait = Time.realtimeSinceStartupAsDouble + 5;
        var outcome = UnityEngine.Object.FindAnyObjectByType<TackleLandingPresentation>().Outcome;
        while (!outcome.IsPlaying && Time.realtimeSinceStartupAsDouble < wait) yield return null;
        var settlement = owner.LastBlackMarketSettlement;
        Check(!owner.RunActive && settlement.Contract == signed && settlement.Progress.Complete
            && settlement.Bonus == BlackMarketRuntime.Bonus(owner.LastHaulValue, signed.BonusPercent) && owner.LastPayout == owner.LastHaulValue + settlement.Bonus
            && owner.LastGoldAwarded == owner.LastPayout && owner.TotalGold == goldBefore + owner.LastPayout, "The failed expedition did not pay the contract's rounded-up bonus with the haul.");
        Check(owner.ActiveContract == null && !tracker.Showing, "The bookmark outlived the expedition.");
        Check(owner.LandingOutcomePending && owner.LandingOutcomeTiming.Contract && outcome.IsPlaying, "The Escaped beat has no Black Market step.");
        owner.HoldLandingOutcomeForReview();
        TacklePhaseTransitionChecks.Settle();
        outcome.Seek(owner.LandingOutcomeTiming.ContractRollEnd + LandingOutcomeTiming.PunchSeconds);
        yield return null; yield return new WaitForEndOfFrame();
        var outcomeFields = new SerializedObject(outcome);
        var contractLine = (CanvasGroup)outcomeFields.FindProperty("contractLine").objectReferenceValue;
        var contractLabel = (TMPro.TMP_Text)outcomeFields.FindProperty("contractLabel").objectReferenceValue;
        Check(outcome.DisplayedPayout == owner.LastPayout && contractLine.alpha > .99f && contractLabel.text.Contains("+" + settlement.Progress.BonusPercent + "%")
            && contractLabel.text.Contains(signed.DisplayName), "The HAUL PAID readout did not end on the haul plus the bonus under a visible Black Market line.");
        Capture("Payout");
        outcome.Release(); owner.CompleteLandingOutcome(); yield return null;
        Result = "Passed " + checks + " live Black Market checks";
        File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":true,\"assertions\":" + checks + "}");
        Debug.Log(Result);
    }

    /// <summary>Misses until the Landing fails, then waits for its score feedback so the Escaped beat begins.</summary>
    private static IEnumerator Fail(FishingRunController owner)
    {
        var model = owner.Landing; double until = Time.realtimeSinceStartupAsDouble + 60;
        while (model.State == LandingChallengeState.Active && Time.realtimeSinceStartupAsDouble < until)
        {
            if (!owner.LandingFeedbackPending) model.AdvanceTo(Time.realtimeSinceStartupAsDouble);
            if (!owner.LandingFeedbackPending && model.CanStrike && LandingChallengeRuntime.Grade(model.FishPosition, model.FishWidth, model.ZonePosition, model.ZoneWidth, model.CriticalWidth) == LandingAccuracy.Miss)
                owner.TryStrikeLanding(model.Occurrence, model.Revision);
            else if (owner.LandingFeedbackPending) owner.CompleteLandingFeedback();
            yield return null;
        }
        while (owner.LandingFeedbackPending && Time.realtimeSinceStartupAsDouble < until) { owner.CompleteLandingFeedback(); yield return null; }
        Check(model.State == LandingChallengeState.Failed, "The Landing fixture did not fail.");
    }

    /// <summary>Species from the available pool that meet a contract, each once, in the order to attach them.</summary>
    private static CardDefinition[] Satisfying(BlackMarketContractDefinition contract, CardDefinition[] available)
    {
        int n = contract.Threshold;
        switch (contract.Requirement)
        {
            case BlackMarketRequirement.SpeciesWithTag:
            case BlackMarketRequirement.AdjacentTag: return available.Where(c => CreaturePool.HasTag(c, contract.Tags[0])).Take(n).ToArray();
            case BlackMarketRequirement.DistinctTags:
                return CreatureTagVocabulary.All.Select(t => available.FirstOrDefault(c => CreaturePool.HasTag(c, t))).Where(c => c != null).Take(n).ToArray();
            case BlackMarketRequirement.EachTag: return contract.Tags.SelectMany(t => available.Where(c => CreaturePool.HasTag(c, t)).Take(n)).ToArray();
            case BlackMarketRequirement.DistinctSpecies: return available.Take(n).ToArray();
            case BlackMarketRequirement.SpeciesOfRarity: return available.Where(c => c.Rarity >= contract.Rarity).Take(n).ToArray();
            default: return available.Take(1).ToArray();
        }
    }

    private static CardDefinition[] AvailableShallows()
    {
        var biome = AssetDatabase.FindAssets("t:BiomeDefinition").Select(id => AssetDatabase.LoadAssetAtPath<BiomeDefinition>(AssetDatabase.GUIDToAssetPath(id)))
            .First(b => b.BiomeId == "Coastal");
        return CreaturePool.EligiblePool(biome.GetStandardCreaturePool(), biome.BiomeId, null);
    }

    private static BlackMarketContractDefinition Make(string id, BlackMarketRequirement kind, string[] tags, int need, int percent, CardRarity rarity = CardRarity.Common)
    {
        var c = ScriptableObject.CreateInstance<BlackMarketContractDefinition>();
        c.Author(id, "Contract " + id, "Buyer", "Wanted", null, kind, tags, rarity, need, percent);
        return c;
    }

    private static CardDefinition Card(string name) => AssetDatabase.FindAssets("t:CardDefinition").Select(id => AssetDatabase.LoadAssetAtPath<CardDefinition>(AssetDatabase.GUIDToAssetPath(id)))
        .First(c => c.DisplayName == name);

    private static void Capture(string name)
    {
        var shot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Output + name + ".png", shot.EncodeToPNG()); UnityEngine.Object.Destroy(shot);
    }

    private static IEnumerator Guarded(IEnumerator body)
    {
        var stack = new Stack<IEnumerator>(); stack.Push(body);
        while (stack.Count > 0)
        {
            object current;
            try
            {
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                current = stack.Peek().Current;
            }
            catch (Exception error)
            {
                var inner = error is TargetInvocationException && error.InnerException != null ? error.InnerException : error;
                Result = "FAILED: " + inner.Message; File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false}");
                Debug.LogError("Black Market check failed: " + inner); yield break;
            }
            if (current is IEnumerator nested) stack.Push(nested); else yield return current;
        }
    }

    private static void Check(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); checks++; }
}
