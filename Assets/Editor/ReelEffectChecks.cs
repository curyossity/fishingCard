using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Verifies the Reels' Navigate effects from the authored catalog: the Tideglass Reel removes Unknown nodes, the Clockwork Reel
/// places Upgrade nodes twice as often and the Pearlwind Reel rolls rarer creatures on nodes that do not fix a rarity, through
/// the real settings, map generation and the controller's expedition tuning. Uses no player saves.
/// </summary>
public static class ReelEffectChecks
{
    private const string Output = "Docs/Validation/ReelEffects/";
    private const string DescentProfilePath = "Assets/Descent/DescentMapProfile.asset";
    private const string BiomePath = "Assets/Biomes/Coastal Waters.asset";
    private static int checks;

    /// <summary>Runs every Reel rule check and writes the result.</summary>
    [MenuItem("Fishing Cards/Validation/Reel Effects")]
    public static void RunFromMenu() { Debug.Log("Reel effect checks passed: " + ValidateRules() + " assertions."); }

    /// <summary>Returns the assertion count; throws on the first failed rule.</summary>
    public static int ValidateRules()
    {
        checks = 0;
        var catalog = AssetDatabase.LoadAssetAtPath<TackleShopCatalog>(JournalTackleShopSetup.CatalogPath); catalog.Validate();
        var profile = AssetDatabase.LoadAssetAtPath<DescentMapProfile>(DescentProfilePath);
        var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(BiomePath);
        var plain = profile.CreateSettings();
        TackleShopCatalog.Item tideglass = catalog.Find("tideglass_reel"), clockwork = catalog.Find("clockwork_reel"), pearlwind = catalog.Find("pearlwind_reel");
        Check(tideglass.Price == 300 && clockwork.Price == 450 && pearlwind.Price == 650, "The Reels' prices are not 300, 450 and 650 Gold.");
        Check(new[] { tideglass, clockwork, pearlwind }.All(reel => reel.Slot == EquipmentSlot.Reel), "A Reel effect sits on another category.");
        Check(ReferenceEquals(EquipmentPassiveRuntime.ApplyToDescent(plain, Array.Empty<TackleShopCatalog.Item>()), plain)
            && ReferenceEquals(EquipmentPassiveRuntime.ApplyToDescent(plain, new[] { catalog.Find("oakspool_reel"), catalog.Find("driftwood_rod") }), plain),
            "Equipment without a Navigate effect changed the descent tuning.");
        var kinds = new[] { DescentEncounterKind.Tag, DescentEncounterKind.Rarity, DescentEncounterKind.DuplicateSpecies,
            DescentEncounterKind.NewSpecies, DescentEncounterKind.HighValue, DescentEncounterKind.Unknown };

        // Tideglass: Unknown nodes are never placed; every other weight stays.
        var clear = EquipmentPassiveRuntime.ApplyToDescent(plain, new[] { tideglass });
        Check(plain.KindWeight(DescentEncounterKind.Unknown) > 0 && clear.KindWeight(DescentEncounterKind.Unknown) == 0
            && kinds.Where(k => k != DescentEncounterKind.Unknown).All(k => clear.KindWeight(k) == plain.KindWeight(k)),
            "The Tideglass Reel changed more than the Unknown node weight.");
        Check(Count(plain, biome, DescentEncounterKind.Unknown) > 0 && Count(clear, biome, DescentEncounterKind.Unknown) == 0,
            "Unknown nodes still appear on maps generated with the Tideglass Reel.");

        // Clockwork: Upgrade nodes are weighted twice; in generated maps they appear about twice as often.
        var familiar = EquipmentPassiveRuntime.ApplyToDescent(plain, new[] { clockwork });
        Check(familiar.KindWeight(DescentEncounterKind.DuplicateSpecies) == plain.KindWeight(DescentEncounterKind.DuplicateSpecies) * 2
            && kinds.Where(k => k != DescentEncounterKind.DuplicateSpecies).All(k => familiar.KindWeight(k) == plain.KindWeight(k)),
            "The Clockwork Reel did not only double the Upgrade node weight.");
        double ordinary = Count(plain, biome, DescentEncounterKind.DuplicateSpecies), boosted = Count(familiar, biome, DescentEncounterKind.DuplicateSpecies);
        Check(ordinary > 0 && boosted / ordinary > 1.5 && boosted / ordinary < 2.2, "Upgrade nodes are not about twice as common with the Clockwork Reel.");

        // Pearlwind: the rarer roll (45/35/17/3) replaces the ordinary one; rarity nodes and node kinds are unchanged.
        var rarer = EquipmentPassiveRuntime.ApplyToDescent(plain, new[] { pearlwind });
        int[] expected = { 45, 35, 17, 3 };
        Check(Enumerable.Range(0, 4).All(i => rarer.RarityRollWeight((CardRarity)i) == expected[i])
            && plain.RarityRollWeight(CardRarity.Common) == 60 && kinds.All(k => rarer.KindWeight(k) == plain.KindWeight(k)),
            "The Pearlwind Reel's rarity roll is not 45/35/17/3, or it changed node kinds.");
        var counts = new int[4]; var random = new System.Random(11);
        for (int i = 0; i < 20000; i++) counts[(int)rarer.RollRarity(random)]++;
        Check(Enumerable.Range(0, 4).All(i => Math.Abs(counts[i] / 200.0 - expected[i]) < 1.5), "The Pearlwind Reel's rolls do not follow its table.");
        var available = new[] { true, true, true, true };
        System.Random a = new System.Random(5), b = new System.Random(5);
        Check(Enumerable.Range(0, 200).All(_ => plain.RollGuaranteedRarity(a, available) == rarer.RollGuaranteedRarity(b, available)),
            "The Pearlwind Reel changed what a rarity node guarantees.");

        // The controller freezes the worn Reel into the expedition's descent tuning.
        var owner = new GameObject("Reel effect verification"); owner.SetActive(false);
        try
        {
            var controller = owner.AddComponent<FishingRunController>();
            Set(controller, "descentMapProfile", profile); Set(controller, "startingBiome", biome);
            string saved = null; string reason;
            var shop = new TackleShopRuntime(catalog, 10000, 0, () => saved, json => saved = json); Set(controller, "tackleShop", shop);
            Check(shop.TryPurchase("tideglass_reel", shop.Gold, 0, false, out reason) && shop.TryEquip("tideglass_reel", shop.Gold, 0, false, out reason),
                "The Tideglass Reel could not be bought and worn.");
            var prepare = typeof(FishingRunController).GetMethod("PrepareDescentExpedition", BindingFlags.Instance | BindingFlags.NonPublic);
            var frozen = typeof(FishingRunController).GetField("descentSettings", BindingFlags.Instance | BindingFlags.NonPublic);
            Check((bool)prepare.Invoke(controller, null) && ((DescentSettings)frozen.GetValue(controller)).KindWeight(DescentEncounterKind.Unknown) == 0,
                "The expedition's descent tuning does not carry the worn Reel.");
            Check(shop.TryUnequip(EquipmentSlot.Reel, shop.Gold, 0, false, out reason) && (bool)prepare.Invoke(controller, null)
                && ((DescentSettings)frozen.GetValue(controller)).KindWeight(DescentEncounterKind.Unknown) == plain.KindWeight(DescentEncounterKind.Unknown),
                "The expedition's descent tuning kept a Reel that is no longer worn.");
        }
        finally { UnityEngine.Object.DestroyImmediate(owner); }

        Directory.CreateDirectory(Output);
        File.WriteAllText(Output + "ReelEffectRules.json", "{\"passed\":true,\"assertions\":" + checks + ",\"playerSavesTouched\":false}");
        return checks;
    }

    /// <summary>Counts nodes of one kind over many maps generated from every template of the biome, with fixed seeds.</summary>
    private static int Count(DescentSettings settings, BiomeDefinition biome, DescentEncounterKind kind)
    {
        var tags = new List<string>(CreatureTagVocabulary.All); var rarities = new[] { true, true, true, true };
        int count = 0;
        for (int seed = 0; seed < 200; seed++)
            foreach (var template in biome.DescentMaps)
                count += DescentMapRuntime.Generate(template, biome.BiomeId, settings, tags, rarities, new System.Random(seed)).Nodes
                    .Count(node => node.Guarantee.Kind == kind);
        return count;
    }

    /// <summary>Sets a private controller field on a disposable fixture.</summary>
    private static void Set(object owner, string name, object value)
    { owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value); }
    /// <summary>Counts a passed assertion or stops at the first failure.</summary>
    private static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); checks++; }
}
