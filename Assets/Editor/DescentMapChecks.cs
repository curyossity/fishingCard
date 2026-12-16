using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Node = DescentMapTemplate.Node;

/// <summary>
/// Validates the Branching Descent (Docs/Branching Descent Mechanic.md). Rules: template layout rules, map generation over many
/// seeds, map movement and the creature each guarantee selects. Assets: profile, Coastal templates and their painted maps, the
/// Navigate screen (map layers, housing, rig and console) and the comparison scene's bindings. Live (fresh comparison Play session): the Harbor leads to the map, a node chosen through the map's
/// Descend reaches Landing with a creature that keeps its promise, Build returns to the map, the Apex resists harder, and the
/// bottom of the last biome ends the expedition successfully. The progression save is backed up and restored.
/// </summary>
public static class DescentMapChecks
{
    public const string Output = "Docs/Validation/BranchingDescent/";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic, Fixture = BindingFlags.Static | BindingFlags.NonPublic;
    public static string Result { get; private set; } = "Not run";
    private static int checks;

    // ------------------------------------------------------------------------------------------------------------- rules
    /// <summary>Pure rules: layouts, generation, movement and selection. Returns the assertion count.</summary>
    [MenuItem("Fishing Cards/Validation/Branching Descent (Rules)")]
    public static int ValidateRules()
    {
        checks = 0;
        var profile = AssetDatabase.LoadAssetAtPath<DescentMapProfile>(DescentMapSetup.ProfilePath);
        var settings = profile.CreateSettings();
        var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(DescentMapSetup.CoastalBiomePath);
        Check(settings.MinimumEncounters == 10, "The minimum encounters per biome is not 10.");
        foreach (var template in biome.DescentMaps)
            Check(template != null && template.Validate(10) == null, "Template is invalid: " + template?.Validate(10));

        // Layout rules reject broken templates.
        Check(Bad(Rows(9)).Contains("fewer than"), "A nine-depth map was accepted.");
        var wide = Rows(10).ToList(); wide.Insert(1, new Node("W1", 0, .1f, false, "R1")); wide.Insert(2, new Node("W2", 0, .2f, false, "R1")); wide.Insert(3, new Node("W3", 0, .3f, false, "R1"));
        Check(Bad(wide.ToArray()).Contains("choices"), "A depth with four choices was accepted.");
        var orphan = Rows(10).ToList(); orphan.Add(new Node("X", 5, .9f, false, "R6"));
        Check(Bad(orphan.ToArray()).Contains("cannot be reached"), "An unreachable node was accepted.");
        var skip = Rows(10).ToList(); skip[0] = new Node("R0", 0, .5f, false, "R2");
        Check(Bad(skip.ToArray()) != null, "A link skipping a depth was accepted.");
        Check(Bad(Rows(10, apexRow: 3)).Contains("last three"), "An early Apex was accepted.");
        Check(Bad(Rows(10, apexRow: 8, apexAlone: true)).Contains("optional"), "An Apex with no alternative was accepted.");

        // Generation: fixed per seed, Apex where authored, only tags (different ones) on the first depth, no treasure, only offered
        // tags/rarities.
        var eligible = CreaturePool.EligiblePool(biome.GetStandardCreaturePool(), biome.BiomeId, null);
        var tags = CreatureTagVocabulary.All.Where(t => eligible.Any(c => CreaturePool.HasTag(c, t))).ToList();
        var rarities = new bool[4]; foreach (var card in eligible) rarities[(int)card.Rarity] = true;
        foreach (var template in biome.DescentMaps)
            for (int seed = 0; seed < 200; seed++)
            {
                var map = DescentMapRuntime.Generate(template, biome.BiomeId, settings, tags, rarities, new System.Random(seed));
                var again = DescentMapRuntime.Generate(template, biome.BiomeId, settings, tags, rarities, new System.Random(seed));
                if (seed == 0) Check(map.Nodes.Select(n => n.Guarantee).SequenceEqual(again.Nodes.Select(n => n.Guarantee)), "Generation is not reproducible from its seed.");
                foreach (var node in map.Nodes)
                {
                    var authored = template.Nodes[node.Index];
                    var g = node.Guarantee;
                    if ((g.Kind == DescentEncounterKind.Apex) != authored.Apex) Fail("The Apex moved off its authored node.");
                    if (node.Row == 0 && g.Kind != DescentEncounterKind.Tag) Fail("The first depth offered something other than a tag.");
                    if (g.Kind == DescentEncounterKind.Treasure) Fail("A treasure node was placed before its reward is designed.");
                    if (g.Kind == DescentEncounterKind.Tag && !tags.Contains(g.Tag)) Fail("A tag node promises a tag the biome lacks.");
                    if (g.Kind == DescentEncounterKind.Rarity && !rarities[(int)g.Rarity]) Fail("A rarity node promises a rarity the biome lacks.");
                }
                var opening = map.Nodes.Where(n => n.Row == 0).Select(n => n.Guarantee.Tag).ToList();
                if (opening.Distinct().Count() < Math.Min(opening.Count, tags.Count))
                    Fail("The first depth repeated a tag although the biome has enough tags (seed " + seed + ").");
            }
        checks++;

        // Movement: first depth first, then only linked nodes; stale or unreachable input changes nothing; no backtracking.
        var walk = DescentMapRuntime.Generate(biome.DescentMaps[0], biome.BiomeId, settings, tags, rarities, new System.Random(7));
        Check(walk.Current == null && walk.Reachable().All(n => n.Row == 0), "The map does not start on its first depth.");
        var first = walk.Reachable()[0]; long revision = walk.Revision;
        var notReachable = walk.Nodes.First(n => n.Row == 1);
        Check(!walk.TryMove(revision, notReachable.Index), "A second-depth node was reachable before the first choice.");
        Check(walk.TryMove(revision, first.Index) && walk.Current == first && first.Visited, "A first-depth node could not be chosen.");
        Check(!walk.TryMove(revision, walk.Reachable()[0].Index), "A stale revision moved the map.");
        Check(walk.Reachable().All(n => first.Next.Contains(n.Index)), "Reachable nodes are not the current node's links.");
        int moves = 1;
        while (!walk.AtBottom)
        {
            int row = walk.Current.Row;
            Check(walk.TryMove(walk.Revision, walk.Reachable()[0].Index) && walk.Current.Row == row + 1, "A move did not go one depth down.");
            Check(!walk.Nodes.Where(n => n.Row <= row).Any(n => walk.CanChoose(walk.Revision, n.Index)), "A shallower node stayed reachable (backtracking).");
            moves++;
        }
        Check(moves == walk.RowCount && moves >= 10 && walk.Reachable().Count == 0, "A route to the bottom did not take every depth (at least 10).");

        // Selection keeps each node's promise; impossible duplicate/new-species promises fall back to an unknown creature with a notice.
        var random = new System.Random(3);
        foreach (string tag in tags)
        {
            Check(DescentCreatureSelector.TrySelect(eligible, new DescentGuarantee(DescentEncounterKind.Tag, tag), new HashSet<string>(), settings, random, out var c, out _, out _)
                && CreaturePool.HasTag(c, tag), "A tag node did not give a " + tag + " creature.");
        }
        for (int r = 0; r < 4; r++)
        {
            if (!rarities[r]) continue;
            Check(DescentCreatureSelector.TrySelect(eligible, new DescentGuarantee(DescentEncounterKind.Rarity, null, (CardRarity)r), null, settings, random, out var c, out _, out _)
                && (int)c.Rarity == r, "A " + (CardRarity)r + " node gave another rarity.");
        }
        var rig = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { eligible[0].UniqueId, eligible[1].UniqueId };
        Check(DescentCreatureSelector.TrySelect(eligible, new DescentGuarantee(DescentEncounterKind.DuplicateSpecies), rig, settings, random, out var dup, out string n1, out _)
            && rig.Contains(dup.UniqueId) && n1 == null, "A duplicate node did not give a rig species.");
        Check(DescentCreatureSelector.TrySelect(eligible, new DescentGuarantee(DescentEncounterKind.DuplicateSpecies), new HashSet<string>(), settings, random, out var dupFallback, out string n2, out _)
            && dupFallback != null && n2 != null, "A duplicate node with an empty rig did not fall back with a notice.");
        Check(DescentCreatureSelector.TrySelect(eligible, new DescentGuarantee(DescentEncounterKind.NewSpecies), rig, settings, random, out var fresh, out _, out _)
            && !rig.Contains(fresh.UniqueId), "A new-species node gave a rig species.");
        var all = new HashSet<string>(eligible.Select(c => c.UniqueId), StringComparer.OrdinalIgnoreCase);
        Check(DescentCreatureSelector.TrySelect(eligible, new DescentGuarantee(DescentEncounterKind.NewSpecies), all, settings, random, out var newFallback, out string n3, out _)
            && newFallback != null && n3 != null, "A new-species node with every species owned did not fall back with a notice.");
        // A Big Haul offers only the biome's Trophies (never an ordinary creature with an ability), and every one of them in turn;
        // ordinary pools never contain a Trophy, and waters without a Trophy fail the node instead of falling back.
        var trophies = CreaturePool.TrophyPool(biome.TrophyCreatures, biome.BiomeId, null);
        Check(trophies.Length == 5 && trophies.All(c => c.IsTrophy && c.Artwork != null && c.Artwork == c.EncounterArtwork
            && AssetDatabase.GetAssetPath(c.Artwork).EndsWith("/" + c.UniqueId + ".png"))
            && !eligible.Any(c => c.IsTrophy), "Coastal Waters does not keep its five illustrated Trophies apart from its ordinary creatures.");
        var offered = new HashSet<CardDefinition>();
        for (int i = 0; i < 60; i++)
        {
            Check(DescentCreatureSelector.TrySelect(eligible, new DescentGuarantee(DescentEncounterKind.HighValue), null, settings, random, out var rich, out _, out _, trophies)
                && rich.IsTrophy && trophies.Contains(rich), "A Big Haul node gave a creature that is not one of the biome's Trophies.");
            offered.Add(rich);
        }
        Check(offered.Count == trophies.Length, "A Big Haul node never offered some of the biome's Trophies.");
        Check(!DescentCreatureSelector.TrySelect(eligible, new DescentGuarantee(DescentEncounterKind.HighValue), null, settings, random, out var none, out _, out string noTrophy)
            && none == null && noTrophy != null, "A Big Haul node without Trophies fell back to an ordinary creature.");
        Check(!DescentCreatureSelector.TrySelect(eligible, new DescentGuarantee(DescentEncounterKind.Apex), null, settings, random, out _, out _, out _),
            "The creature selector resolved an Apex node (the controller owns it).");
        Check(settings.ApexResistanceMultiplier > 1, "The Apex is not harder than a normal creature.");
        return checks;
    }

    private static string Bad(Node[] nodes)
    {
        var template = ScriptableObject.CreateInstance<DescentMapTemplate>();
        try { template.Author("t", "Test", nodes); return template.Validate(10) ?? ""; }
        finally { UnityEngine.Object.DestroyImmediate(template); }
    }

    /// <summary>A straight test layout: one node per depth, plus an Apex beside the chosen depth.</summary>
    private static Node[] Rows(int rows, int apexRow = -1, bool apexAlone = false)
    {
        if (apexRow < 0) apexRow = rows - 2;
        var list = new List<Node>();
        for (int r = 0; r < rows; r++)
        {
            string[] next = r < rows - 1 ? new[] { "R" + (r + 1) } : new string[0];
            if (r == apexRow && apexAlone) { list.Add(new Node("R" + r, r, .5f, true, next)); continue; }
            list.Add(new Node("R" + r, r, .5f, false, next));
            if (r == apexRow) list.Add(new Node("APEX", r, .8f, true, next));
            if (r == apexRow - 1 && !apexAlone) list[list.Count - 1] = new Node("R" + r, r, .5f, false, "R" + (r + 1), "APEX");
        }
        return list.ToArray();
    }

    // ------------------------------------------------------------------------------------------------------------- assets
    /// <summary>
    /// The marker lights the chosen node and no other: the glow showing on it, the chosen stone at full brightness and
    /// every other open choice dimmed. Nodes off the reachable set keep their own tint.
    /// </summary>
    private static bool Lit(DescentMapView view, List<UnityEngine.UI.Button> spots, DescentMapRuntime map)
    {
        var marker = view.SelectionMarker; int chosen = view.SelectedNode;
        if (marker == null || chosen < 0 || marker.Target != (RectTransform)spots[chosen].transform) return false;
        var data = new SerializedObject(marker);
        if (!((UnityEngine.UI.Image)data.FindProperty("glow").objectReferenceValue).enabled) return false;
        var open = new HashSet<int>(map.Reachable().Select(n => n.Index));
        return open.All(i =>
        {
            var tint = i == chosen ? Color.white : DescentMapView.DimmedChoice;
            return spots[i].transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().color == tint && view.NodeRune(i).color == tint;
        });
    }

    /// <summary>Whether a node's rune shows its label's sprite at that rune's fit on the node's stone.</summary>
    private static bool RuneFitted(DescentMapView view, DescentMapRuntime.Node node, int stone, Sprite painted)
    {
        var rune = view.NodeRune(node.Index); var fit = view.FitFor(node.Guarantee, stone);
        return rune.enabled && rune.sprite == painted && rune.rectTransform.rect.width == DescentMapView.IconSize
            && rune.rectTransform.anchoredPosition == fit.Offset * DescentMapView.IconSize && rune.rectTransform.localScale == new Vector3(fit.Scale, fit.Scale, 1);
    }

    /// <summary>Profile, templates, map screen and the comparison scene's bindings. Returns the assertion count.</summary>
    [MenuItem("Fishing Cards/Validation/Branching Descent (Assets)")]
    public static int ValidateAssets()
    {
        checks = 0;
        var profile = AssetDatabase.LoadAssetAtPath<DescentMapProfile>(DescentMapSetup.ProfilePath);
        Check(profile != null, "The descent profile is missing.");
        var biome = AssetDatabase.LoadAssetAtPath<BiomeDefinition>(DescentMapSetup.CoastalBiomePath);
        Check(biome.DescentMaps.Length >= 1 && biome.DescentMaps.Select(t => t.TemplateId).Distinct().Count() == biome.DescentMaps.Length,
            "Coastal Waters has no map templates or repeats one.");
        // Only painted layouts are offered, each painting matching its layout node for node and link for link.
        foreach (var template in biome.DescentMaps)
            Check(template.Art != null && template.Art.Validate(template) == null, "A map in the pool has no matching painted map: " + template.name + " " + template.Art?.Validate(template));
        var kelp = AssetDatabase.LoadAssetAtPath<DescentMapTemplate>(DescentMapSetup.CoastalRoot + "KelpFork.asset");
        Check(biome.DescentMaps.Contains(kelp) && kelp.Art.ContentSize == DescentMapSetup.ContentSize && kelp.Art.Nodes.Count == 37 && kelp.Art.Routes.Count == 56 && kelp.RowCount == 15,
            "Kelp Fork's painted map is not in the pool or has the wrong size, icon positions or links.");
        Check(kelp.Art.TryGetCenter("A0", out var a0) && a0 == new Vector2(804, 334) * .4f, "Kelp Fork's icons are not at their authored centres (x 0.4).");
        foreach (var sprite in new[] { kelp.Art.Background, kelp.Art.Connections })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
            Check(sprite.texture.width == 2000 && sprite.texture.height == 7675 && importer.maxTextureSize >= 8192 && !importer.mipmapEnabled
                && importer.textureCompression == TextureImporterCompression.Uncompressed, "A map layer is not imported at its full 2000 x 7675 resolution, uncompressed.");
        }
        Check(kelp.Art.Routes.All(r => r.Sprite != null && AssetDatabase.GetAssetPath(r.Sprite).StartsWith(DescentMapSetup.KelpForkArtRoot + "Routes/")),
            "A link's highlight layer is missing.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DescentMapSetup.PrefabPath);
        Check(prefab != null && !prefab.activeSelf && prefab.GetComponent<Canvas>().sortingOrder == DescentMapSetup.SortingOrder
            && prefab.transform.Find("1920x1080 Stage") != null, "The map screen prefab is missing, visible by default or unlayered.");
        var view = new SerializedObject(prefab.GetComponent<DescentMapView>());
        foreach (string field in new[] { "scroll", "content", "mapBackground", "mapConnections", "routeLayer", "nodeLayer", "routeTemplate", "nodeTemplate",
                     "title", "haul", "notice", "routesOpen", "detail", "descend", "descendLabel", "rigScroll", "rigContent", "rigCardPrefab", "emptyRig", "contractTracker" })
            Check(view.FindProperty(field).objectReferenceValue != null, "Map field is unbound: " + field);
        // The phases' world: desk, rig cabinet, top bar and console around the Navigate machine; no legend.
        var stage = prefab.transform.Find("1920x1080 Stage");
        Check(new[] { "Desk", "Rig cabinet", "Rig Scroll", "Map window", "Navigate machine", "Console", "Descend" }.All(n => stage.Find(n) != null) && stage.Find("Legend") == null,
            "The Navigate screen lacks the desk, rig, machine or console, or still has the legend.");
        // The map fills the machine's window and scrolls under the housing, whose frame covers its edge.
        var scroll = (UnityEngine.UI.ScrollRect)view.FindProperty("scroll").objectReferenceValue;
        var content = (RectTransform)view.FindProperty("content").objectReferenceValue;
        var housing = stage.Find("Navigate machine").GetComponent<UnityEngine.UI.Image>();
        Check(scroll.viewport.GetComponent<UnityEngine.UI.RectMask2D>() != null && scroll.vertical && !scroll.horizontal && scroll.content == content
            && housing.transform.GetSiblingIndex() > scroll.transform.GetSiblingIndex() && AssetDatabase.GetAssetPath(housing.sprite) == DescentMapSetup.MachinePath,
            "The map is not a clipped vertical scroll under the Navigate housing.");
        Check(content.sizeDelta == DescentMapSetup.ContentSize && Mathf.Approximately(content.localScale.x, scroll.viewport.rect.width / DescentMapSetup.ContentSize.x)
            && Mathf.Approximately(content.localScale.x, content.localScale.y), "The map content is not the 800 x 3070 map scaled uniformly to the window's width.");
        // Painting, quiet routes, lit links and icons are separate layers in that order, the two paintings sharing size, position and pivot.
        var layers = new[] { "mapBackground", "mapConnections", "routeLayer", "nodeLayer" }.Select(f => (Component)view.FindProperty(f).objectReferenceValue).Select(c => (RectTransform)c.transform).ToArray();
        Check(layers.All(l => l.parent == content) && layers.Select(l => l.GetSiblingIndex()).SequenceEqual(layers.Select(l => l.GetSiblingIndex()).OrderBy(i => i))
            && layers.All(l => l.anchorMin == Vector2.zero && l.anchorMax == Vector2.one && l.offsetMin == Vector2.zero && l.offsetMax == Vector2.zero && l.pivot == layers[0].pivot),
            "The map's layers are not stacked painting, routes, lit links, icons over the whole content.");
        var routeTemplate = (UnityEngine.UI.Image)view.FindProperty("routeTemplate").objectReferenceValue;
        Check(!routeTemplate.gameObject.activeSelf && routeTemplate.transform.parent == layers[2] && !routeTemplate.raycastTarget, "The lit-link template is visible or misplaced.");
        // The chosen node's marker: a hidden additive glow in the icon layer, with the drifting-light material for the chosen link.
        var selection = (DescentNodeSelectionMarker)view.FindProperty("selectionMarker").objectReferenceValue;
        var selectionData = selection != null ? new SerializedObject(selection) : null;
        var glowImage = (UnityEngine.UI.Image)selectionData?.FindProperty("glow").objectReferenceValue;
        var flowMaterial = (Material)selectionData?.FindProperty("routeFlow").objectReferenceValue;
        Check(selection != null && glowImage != null && flowMaterial != null && glowImage.transform.parent == layers[3] && !glowImage.enabled
            && !glowImage.raycastTarget && layers[3].Find("Selection brackets") == null
            && AssetDatabase.GetAssetPath(glowImage.sprite) == DescentMapSetup.SelectionRoot + "selection-glow.png"
            && glowImage.material != null && glowImage.material.shader.name == "Deepwater/UI Light"
            && flowMaterial.shader.name == "Deepwater/UI Route Flow",
            "The chosen node's marker is missing, visible, misplaced or misbound.");
        var node = (UnityEngine.UI.Button)view.FindProperty("nodeTemplate").objectReferenceValue;
        Check(!node.gameObject.activeSelf && node.transform.Find("Marker") && node.transform.Find("Ring") && node.GetComponent<CanvasGroup>(),
            "The node template is incomplete or visible.");
        // Names show only on hover: the template's scroll starts rolled up and hidden, bound to every unroll frame in order (the
        // component hides the name's letters itself when it starts; the live check confirms no name shows unhovered).
        var names = node.GetComponent<DescentNodeNameScroll>(); var namesData = names != null ? new SerializedObject(names) : null;
        var scrollFrames = namesData?.FindProperty("frames"); var frameFiles = DescentMapSetup.NameScrollFrames();
        Check(names != null && node.transform.Find("Label") == null && node.transform.Find("Label tab") == null
            && !((UnityEngine.UI.Image)namesData.FindProperty("scroll").objectReferenceValue).enabled && ((TMPro.TMP_Text)namesData.FindProperty("label").objectReferenceValue) != null
            && namesData.FindProperty("revealEdges").arraySize == frameFiles.Length
            && frameFiles.Length == 12 && scrollFrames.arraySize == frameFiles.Length
            && Enumerable.Range(0, frameFiles.Length).All(i => AssetDatabase.GetAssetPath(scrollFrames.GetArrayElementAtIndex(i).objectReferenceValue) == frameFiles[i]),
            "The node template still shows a permanent label, or its name scroll is visible or misbound.");
        // Painted icons: one per icon tag, smoothly filtered, uncompressed and without mipmaps; the template's icon starts hidden.
        var iconImage = node.transform.Find("Icon")?.GetComponent<UnityEngine.UI.Image>();
        Check(iconImage != null && !iconImage.enabled && !iconImage.raycastTarget, "The node template has no hidden icon image.");
        var nodeIcons = view.FindProperty("nodeIcons");
        Check(nodeIcons.arraySize == DescentMapSetup.IconLabels.Length && Enumerable.Range(0, nodeIcons.arraySize).All(i =>
        {
            var entry = nodeIcons.GetArrayElementAtIndex(i); var sprite = (Sprite)entry.FindPropertyRelative("Icon").objectReferenceValue;
            string path = DescentMapSetup.NodeIconPath(DescentMapSetup.IconLabels[i]);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            return entry.FindPropertyRelative("Label").stringValue == DescentMapSetup.IconLabels[i] && sprite != null && AssetDatabase.GetAssetPath(sprite) == path
                && importer.filterMode == FilterMode.Bilinear && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed;
        }), "A painted node icon is missing, misbound or imported lossy.");
        // The stones: every one the art script lists, bound in its order and imported like the runes; each rune has a positive
        // fit on every stone, and the template's rune sits hidden on the stone image so it grows and bobs with it.
        var fitFile = DescentMapSetup.NodeFit(); var stonePaths = DescentMapSetup.NodeStonePaths(); var stoneList = view.FindProperty("nodeStones");
        Check(stonePaths.Length == 5 && stoneList.arraySize == stonePaths.Length && Enumerable.Range(0, stonePaths.Length).All(i =>
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(stonePaths[i]);
            return AssetDatabase.GetAssetPath(stoneList.GetArrayElementAtIndex(i).objectReferenceValue) == stonePaths[i]
                && importer.filterMode == FilterMode.Bilinear && !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed;
        }), "A node stone is missing, misbound or imported lossy.");
        Check(Enumerable.Range(0, nodeIcons.arraySize).All(i =>
        {
            var fits = nodeIcons.GetArrayElementAtIndex(i).FindPropertyRelative("Fits");
            var source = fitFile.runes.FirstOrDefault(r => string.Equals(r.label, DescentMapSetup.IconLabels[i], StringComparison.OrdinalIgnoreCase));
            return source != null && fits.arraySize == stonePaths.Length && Enumerable.Range(0, fits.arraySize).All(k =>
            {
                var fit = fits.GetArrayElementAtIndex(k); var want = source.fits.First(f => f.stone == fitFile.stones[k]);
                return fit.FindPropertyRelative("Scale").floatValue == want.scale && want.scale > 0
                    && fit.FindPropertyRelative("Offset").vector2Value == new Vector2(want.x, want.y);
            });
        }), "A rune has no fit, or the wrong fit, for a stone.");
        var runeImage = iconImage != null ? iconImage.transform.Find("Rune")?.GetComponent<UnityEngine.UI.Image>() : null;
        Check(runeImage != null && !runeImage.enabled && !runeImage.raycastTarget, "The node template's stone has no hidden rune image.");
        var hit = node.GetComponent<UnityEngine.UI.Image>(); var halo = node.transform.Find("Selection");
        Check(hit != null && hit.raycastTarget && halo != null && !halo.GetComponent<UnityEngine.UI.Image>().enabled,
            "The node template has no pointer hit area or no hidden selection halo.");
        var controller = UnityEngine.Object.FindAnyObjectByType<FishingRunController>(FindObjectsInactive.Include);
        if (controller != null)
        {
            var data = new SerializedObject(controller);
            Check(data.FindProperty("descentMapProfile").objectReferenceValue == profile && controller.UsesDescentMap, "The scene's controller does not use the descent map.");
            var runView = (FishingRunView)data.FindProperty("fishingRunView").objectReferenceValue;
            var bound = (DescentMapView)new SerializedObject(runView).FindProperty("descentMapView").objectReferenceValue;
            Check(bound != null && !bound.gameObject.activeSelf && PrefabUtility.GetCorrespondingObjectFromSource(bound.gameObject) == prefab,
                "The scene's run view is not bound to the map screen.");
        }
        return checks;
    }

    // ------------------------------------------------------------------------------------------------------------- live
    /// <summary>Runs in a fresh comparison Play session.</summary>
    [MenuItem("Fishing Cards/Validation/Branching Descent (Live)")]
    public static void Begin()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter a fresh comparison Play session.");
        Result = "Running"; checks = 0;
        var owner = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>().Controller;
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false,\"running\":true}");
        string key = owner.SetDebugSaveResetPending(true);
        bool hadSave = PlayerPrefs.HasKey(key); string save = hadSave ? PlayerPrefs.GetString(key) : null;
        Application.runInBackground = true;
        owner.StartCoroutine(Restoring(Guarded(Run()), () => { if (hadSave) PlayerPrefs.SetString(key, save); else PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }));
    }

    private static IEnumerator Run()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var owner = harbor.Controller;
        var mapView = UnityEngine.Object.FindAnyObjectByType<DescentMapView>(FindObjectsInactive.Include);
        Check(owner.UsesDescentMap && !owner.RunActive, "Expected a fresh Harbor with the descent map.");
        // The Harbor: the Black Market, then Set Sail opens the first biome's map.
        Check(!harbor.TryStartNewRun() && harbor.BlackMarket.IsOpen, "Setting out did not go straight to the Black Market.");
        BlackMarketChecks.SetSailThroughMarket(); yield return null;
        var map = owner.DescentMap;
        Check(owner.RunActive && owner.AwaitingRouteChoice && map != null && map.Current == null && mapView.gameObject.activeInHierarchy,
            "The expedition did not open on the map.");
        Check(map.RowCount >= 10 && owner.CurrentBiome.DescentMaps.Any(t => t.TemplateId == map.TemplateId), "The map is not one of the biome's templates.");
        // Each icon sits at its authored centre on the painted map; nothing is lit before the first choice.
        var spots = (List<UnityEngine.UI.Button>)typeof(DescentMapView).GetField("nodeButtons", Private).GetValue(mapView);
        Check(map.Art != null && map.Nodes.All(n => map.Art.TryGetCenter(n.Id, out var c) && ((RectTransform)spots[n.Index].transform).anchoredPosition == new Vector2(c.x, -c.y)),
            "An encounter icon is not at its authored position.");
        Check(mapView.LitRouteCount == 0, "A link is lit before the first choice.");
        Check(Lit(mapView, spots, map), "The chosen first node is not lit, or the other choices are not dimmed.");
        // Every placed kind has a painted stone; only a label without one (Treasure, never placed) would keep its coloured dot.
        Check(map.Nodes.All(n => DescentMapSetup.IconLabels.Contains(n.Guarantee.Label, StringComparer.OrdinalIgnoreCase)), "A placed node's label has no painted icon.");
        // Each stone is the one its reading-order place gives it (neighbours along a depth differ, and all five appear), with the
        // node's rune on it at that rune's fit for that stone.
        var stones = DescentMapView.StoneOrder(map, mapView.NodeStones.Count);
        Check(map.Nodes.GroupBy(n => n.Row).All(row => row.Select(n => stones[n.Index]).Distinct().Count() == row.Count())
            && stones.Distinct().Count() == mapView.NodeStones.Count, "The node stones repeat along a depth, or a stone never appears.");
        Check(map.Nodes.All(n =>
        {
            var face = mapView.NodeFace(n.Index); var marker = spots[n.Index].transform.Find("Marker").GetComponent<UnityEngine.UI.Image>();
            var painted = mapView.IconFor(n.Guarantee);
            bool iconTag = DescentMapSetup.IconLabels.Contains(n.Guarantee.Label, StringComparer.OrdinalIgnoreCase);
            return iconTag == (painted != null) && (painted != null
                ? face.name == "Icon" && face.sprite == mapView.NodeStones[stones[n.Index]] && !marker.enabled && ((RectTransform)face.transform).rect.width == DescentMapView.IconSize
                  && RuneFitted(mapView, n, stones[n.Index], painted)
                  && !spots[n.Index].transform.Find("Ring").GetComponent<UnityEngine.UI.Image>().enabled
                  && !spots[n.Index].transform.Find("Selection").GetComponent<UnityEngine.UI.Image>().enabled
                : face == marker && marker.enabled);
        }), "A node shows the wrong face (a painted icon on an unpainted kind, a dot on a painted one) or an icon keeps its circles.");
        // No name shows until the pointer is over a node; then its scroll unrolls and writes the name letter by letter behind the
        // roll (never a letter past the open parchment, the first ones well before the strip is fully open), and rolls away on leaving.
        var scrolls = map.Nodes.Select(n => spots[n.Index].GetComponent<DescentNodeNameScroll>()).ToArray();
        Check(scrolls.All(s => s != null && s.Openness == 0 && !s.NameShown) && map.Nodes.All(n => scrolls[n.Index].Name == n.Guarantee.Label.ToUpperInvariant()),
            "A node's name shows without hovering, or a scroll carries the wrong name.");
        var hovered = map.Reachable()[0]; var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        UnityEngine.EventSystems.ExecuteEvents.Execute(spots[hovered.Index].gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
        var hover = scrolls[hovered.Index]; bool outside = false, early = false, captured = false; int lastShown = 0; bool grows = true;
        for (float t = 0; t < .4f && hover.Openness < 1; t += Time.unscaledDeltaTime)
        {
            yield return null;
            int shown = hover.LettersShown;
            for (int i = 0; i < shown; i++) if (hover.LetterRight(i) > hover.RevealEdge(hover.Frame)) outside = true;
            if (shown > 0 && hover.Openness < .75f) early = true;
            if (shown < lastShown) grows = false; lastShown = shown;
            if (!captured && shown > 0 && shown < hover.Name.Length) { yield return new WaitForEndOfFrame(); Capture("NodeNameOpening"); captured = true; }
        }
        Check(!outside && early && grows, "The name's letters showed past the open parchment, only once the strip had fully opened, or not in order.");
        yield return new WaitForSecondsRealtime(.2f); yield return new WaitForEndOfFrame(); Capture("NodeName");
        Check(scrolls[hovered.Index].Openness == 1 && scrolls[hovered.Index].NameShown && spots[hovered.Index].transform.GetSiblingIndex() == spots[hovered.Index].transform.parent.childCount - 1
            && scrolls.Where(s => s != scrolls[hovered.Index]).All(s => !s.NameShown), "Hovering a node did not unroll its name in front of the others.");
        UnityEngine.EventSystems.ExecuteEvents.Execute(spots[hovered.Index].gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerExitHandler);
        bool closingOutside = false;
        for (float t = 0; t < .3f && hover.Openness > 0; t += Time.unscaledDeltaTime)
        {
            yield return null;
            for (int i = 0; i < hover.LettersShown; i++) if (hover.LetterRight(i) > hover.RevealEdge(hover.Frame)) closingOutside = true;
        }
        Check(!closingOutside && hover.Openness == 0 && hover.LettersShown == 0, "Leaving the node did not roll its name away, or a letter outlived its parchment.");
        yield return new WaitForSecondsRealtime(.4f); yield return new WaitForEndOfFrame(); Capture("Map");

        yield return Ready(owner);
        // A pointer can reach every open node, and choosing another one moves the halo and the bright path onto it.
        var es = UnityEngine.EventSystems.EventSystem.current;
        var buttons = (List<UnityEngine.UI.Button>)typeof(DescentMapView).GetField("nodeButtons", Private).GetValue(mapView);
        Check(map.Reachable().All(n =>
        {
            var b = buttons[n.Index];
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = RectTransformUtility.WorldToScreenPoint(null, b.transform.position) }, hits);
            return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() == b;
        }), "A pointer click on an open node does not reach it.");
        var other = map.Reachable().Last();
        buttons[other.Index].onClick.Invoke();
        // The selected node shows its halo, or, for a painted icon (which has no circles), grows; no other open node does.
        bool Marked(DescentMapRuntime.Node n) => mapView.IconFor(n.Guarantee) != null
            ? buttons[n.Index].transform.Find("Icon").localScale.x > 1 && !buttons[n.Index].transform.Find("Selection").GetComponent<UnityEngine.UI.Image>().enabled
            : buttons[n.Index].transform.Find("Selection").GetComponent<UnityEngine.UI.Image>().enabled;
        bool Unmarked(DescentMapRuntime.Node n) => !buttons[n.Index].transform.Find("Selection").GetComponent<UnityEngine.UI.Image>().enabled
            && buttons[n.Index].transform.Find("Icon").localScale.x == 1;
        Check(mapView.SelectedNode == other.Index && Marked(other) && map.Reachable().Where(n => n != other).All(Unmarked) && Lit(mapView, buttons, map),
            "Choosing another open node does not move the selection mark onto it.");

        // Stale or unreachable choices change nothing.
        var rowOne = map.Nodes.First(n => n.Row == 1);
        Check(!owner.TryChooseDescentNode(map.Revision - 1, map.Reachable()[0].Index) && !owner.TryChooseDescentNode(map.Revision, rowOne.Index) && owner.AwaitingRouteChoice,
            "A stale or unreachable choice was accepted.");

        // One real encounter through the map's own Descend: the creature keeps the node's promise, then Build returns to the map.
        var node = map.Reachable().First(n => n.Guarantee.Kind != DescentEncounterKind.Apex);
        typeof(DescentMapView).GetMethod("Select").Invoke(mapView, new object[] { node.Index });
        typeof(DescentMapView).GetMethod("Descend").Invoke(mapView, null); yield return null;
        Check(!owner.AwaitingRouteChoice && map.Current == node && owner.CurrentEncounter != null && LandingChallengeView.WouldShow(owner) && !mapView.gameObject.activeInHierarchy,
            "Descend did not reach the Landing Challenge.");
        Check(Keeps(node.Guarantee, owner.CurrentEncounter, new HashSet<string>(), owner.DescentNotice), "The first creature broke its node's promise: " + node.Guarantee.Label);
        owner.CompleteLandingReveal(); yield return new WaitForEndOfFrame(); Capture("Landing");
        yield return Land(owner, true);
        yield return Place(owner);
        Check(owner.AwaitingRouteChoice && mapView.gameObject.activeInHierarchy && map.Current == node && owner.Rig.Members.Length == 1, "Build did not return to the map.");
        // Only the link from the current node to the selected one lights; choosing another node moves the light to its link.
        yield return null;
        var connections = (UnityEngine.UI.Image)new SerializedObject(mapView).FindProperty("mapConnections").objectReferenceValue;
        Check(mapView.LitRouteCount == 1 && mapView.LitRoute(node.Index, mapView.SelectedNode) != null && connections.color == Color.white,
            "The selected link is not the only lit link, or the whole route layer lit up.");
        Check(Lit(mapView, spots, map) && mapView.SelectionMarker.RouteFlowing == !LandingScoreRush.ReducedMotionPreferred
            && (!mapView.SelectionMarker.RouteFlowing || mapView.LitRoute(node.Index, mapView.SelectedNode).material.shader.name == "Deepwater/UI Route Flow"),
            "The chosen node is not lit, or light does not drift along its link.");
        var alternative = map.Reachable().FirstOrDefault(n => n.Index != mapView.SelectedNode);
        if (alternative != null)
        {
            mapView.Select(alternative.Index);
            Check(mapView.LitRouteCount == 1 && mapView.LitRoute(node.Index, alternative.Index) != null, "Choosing another node did not move the lit link to it.");
            Check(Lit(mapView, spots, map) && spots.Where((s, i) => i != alternative.Index).All(s => s.transform.Find("Icon").GetComponent<RectTransform>().anchoredPosition == Vector2.zero)
                && map.Nodes.Where(n => n.Index != alternative.Index).All(n => mapView.LitRoute(node.Index, n.Index) == null || mapView.LitRoute(node.Index, n.Index).material.shader.name != "Deepwater/UI Route Flow"),
                "The marker did not move to the newly chosen node, or left a stone or link behind.");
            mapView.Select(map.Reachable()[0].Index);
        }
        yield return new WaitForEndOfFrame(); Capture("AfterFirstEncounter");

        // Down to the depth above the Apex, then face it: it resists harder than a normal creature at that depth.
        var apex = map.Nodes.Single(n => n.Guarantee.Kind == DescentEncounterKind.Apex);
        var parent = map.Nodes.First(n => n.Row == apex.Row - 1 && n.Next.Contains(apex.Index));
        MoveToward(map, parent); yield return Ready(owner); yield return null;
        // Deeper: every travelled link stays lit along its own bubble trail, dimmed, plus the selected link at full strength.
        int visited = map.Nodes.Count(n => n.Visited);
        Check(mapView.LitRouteCount == visited - 1 + (mapView.SelectedNode >= 0 ? 1 : 0)
            && map.Nodes.Where(n => n.Visited && n.Row > 0).All(n => mapView.LitRoute(map.Nodes.Single(p => p.Visited && p.Row == n.Row - 1).Index, n.Index) != null),
            "The travelled links are not lit.");
        Check(map.Nodes.Where(n => n.Visited && n.Row > 0).All(n => mapView.LitRoute(map.Nodes.Single(p => p.Visited && p.Row == n.Row - 1).Index, n.Index).color.a < 1)
            && (mapView.SelectedNode < 0 || mapView.LitRoute(map.CurrentIndex, mapView.SelectedNode).color == Color.white),
            "A travelled link is as bright as the selected one, or the selected link is tinted.");
        yield return new WaitForEndOfFrame(); Capture("Deeper");
        Check(owner.TryChooseDescentNode(map.Revision, apex.Index) && owner.CurrentEncounter.CardType == CardType.ApexEncounter, "The Apex node did not reveal the biome's Apex.");
        var settings = typeof(FishingRunController).GetField("landingSettings", Private).GetValue(owner);
        int progressed = Math.Max(0, owner.CurrentDepth - (int)typeof(FishingRunController).GetField("startingDepth", Private).GetValue(owner));
        decimal normal = (decimal)settings.GetType().GetMethod("Resistance").Invoke(settings, new object[] { owner.CurrentEncounter.LandingResistance, progressed });
        Check(owner.Landing.Resistance == Math.Ceiling(normal * owner.DescentSettingsForValidation().ApexResistanceMultiplier) && owner.Landing.Resistance > normal,
            "The Apex does not have the boosted Resistance.");
        owner.CompleteLandingReveal(); yield return new WaitForEndOfFrame(); Capture("Apex");
        EaseResistance(owner); yield return Land(owner, true); yield return Place(owner);
        Check(owner.AwaitingRouteChoice, "Landing the Apex did not return to the map.");

        // The bottom: the last encounter ends the expedition successfully (Coastal Waters has no next biome).
        var last = map.Nodes.First(n => n.Row == map.RowCount - 1 && map.Nodes.Any(p => p.Row == map.RowCount - 2 && p.Next.Contains(n.Index)));
        var beforeLast = map.Nodes.First(n => n.Row == map.RowCount - 2 && n.Next.Contains(last.Index) && n.Guarantee.Kind != DescentEncounterKind.Apex);
        MoveToward(map, beforeLast); yield return Ready(owner);
        Check(owner.TryChooseDescentNode(map.Revision, last.Index), "The last depth could not be chosen.");
        owner.CompleteLandingReveal(); EaseResistance(owner); yield return Land(owner, true); yield return Place(owner);
        Check(!owner.RunActive && map.AtBottom, "Reaching the bottom of the last biome did not end the expedition.");
        // The ending plays on the Landing machine: a NEW BIOME UNLOCKED stamp, then the haul cashes out into HAUL PAID (with any
        // Black Market bonus); the legacy result page never opens, and Return to Harbor waits for the payout.
        var landingView = UnityEngine.Object.FindAnyObjectByType<LandingChallengeView>(FindObjectsInactive.Include);
        var presentation = landingView.GetComponentInChildren<TackleLandingPresentation>(true);
        var resultPage = UnityEngine.Object.FindAnyObjectByType<JournalResultModal>(FindObjectsInactive.Include);
        Check(owner.DescentCompletionVisible && owner.ExpeditionEndVisible && !owner.LandingFailureVisible && owner.LandingOutcomePending
            && owner.LandingOutcome == LandingOutcomeKind.Completed && owner.LandingOutcomeTiming.Cards == owner.LastHaul.Length && landingView.gameObject.activeInHierarchy,
            "Completing the expedition did not start the NEW BIOME UNLOCKED ending on the Landing machine.");
        var returnButton = (UnityEngine.UI.Button)new SerializedObject(landingView).FindProperty("returnToHarbor").objectReferenceValue;
        Check(!returnButton.gameObject.activeSelf, "Return to Harbor is offered before the completion payout.");
        var outcome = presentation.Outcome; var banner = (LandingRarityBanner)new SerializedObject(outcome).FindProperty("banner").objectReferenceValue;
        double bannerDeadline = Time.realtimeSinceStartupAsDouble + 4;
        while (!(banner.IsShowing && banner.IsOutcome) && Time.realtimeSinceStartupAsDouble < bannerDeadline) yield return null;
        Check(outcome.IsPlaying && outcome.Timing.Kind == LandingOutcomeKind.Completed && banner.IsShowing && banner.Outcome == LandingOutcomeKind.Completed,
            "The NEW BIOME UNLOCKED stamp did not appear.");
        yield return new WaitForSecondsRealtime(.3f); yield return new WaitForEndOfFrame(); Capture("BiomeEnd");
        double payoutDeadline = Time.realtimeSinceStartupAsDouble + 12;
        while (owner.LandingOutcomePending && Time.realtimeSinceStartupAsDouble < payoutDeadline) yield return null;
        yield return null;
        Check(!owner.LandingOutcomePending && outcome.DisplayedPayout == owner.LastHaulValue + owner.LastBlackMarketSettlement.Bonus
            && returnButton.gameObject.activeSelf && returnButton.interactable && (resultPage == null || !resultPage.IsVisible),
            "The completion payout did not end on the paid haul with Return to Harbor ready, or the legacy result page opened.");
        yield return new WaitForEndOfFrame(); Capture("BiomePaid");
        returnButton.onClick.Invoke(); yield return null;
        Check(!owner.ExpeditionEndVisible && !landingView.gameObject.activeInHierarchy && UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>().HubVisible,
            "Return to Harbor did not leave the completed expedition.");
        Result = "PASSED " + checks + " checks";
        File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":true,\"checks\":" + checks + ",\"template\":\"" + map.TemplateName
            + "\",\"depths\":" + map.RowCount + ",\"timeUtc\":\"" + DateTime.UtcNow.ToString("o") + "\"}");
        Debug.Log("Branching Descent live check " + Result);
    }

    /// <summary>Waits for the controller's input gate (phase transitions block commands while they play).</summary>
    private static IEnumerator Ready(FishingRunController owner)
    {
        var ready = typeof(FishingRunController).GetProperty("CoreActionInputReady", Private);
        double deadline = Time.realtimeSinceStartupAsDouble + 15;
        while (!(bool)ready.GetValue(owner) && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
        Check((bool)ready.GetValue(owner), "The map never became ready for input.");
    }

    /// <summary>Whether a creature keeps a node's promise (a fallback is allowed only with a notice).</summary>
    private static bool Keeps(DescentGuarantee g, CardDefinition creature, HashSet<string> rigBefore, string notice) => g.Kind switch
    {
        DescentEncounterKind.Tag => CreaturePool.HasTag(creature, g.Tag),
        DescentEncounterKind.Rarity => creature.Rarity == g.Rarity,
        DescentEncounterKind.DuplicateSpecies => rigBefore.Contains(creature.UniqueId) || notice != null,
        DescentEncounterKind.NewSpecies => !rigBefore.Contains(creature.UniqueId) || notice != null,
        _ => creature != null
    };

    /// <summary>Test fixture: walks the map's own state down to a node without playing the intermediate encounters.</summary>
    private static void MoveToward(DescentMapRuntime map, DescentMapRuntime.Node target)
    {
        while (map.Current == null || map.Current.Row < target.Row)
        {
            int nextRow = map.Current == null ? 0 : map.Current.Row + 1;
            var options = map.Reachable();
            var step = nextRow == target.Row ? options.FirstOrDefault(n => n == target)
                : options.FirstOrDefault(n => n.Guarantee.Kind != DescentEncounterKind.Apex && Leads(map, n, target)) ;
            Check(step != null && map.TryMove(map.Revision, step.Index), "Could not walk the map toward depth " + (target.Row + 1) + ".");
        }
    }

    private static bool Leads(DescentMapRuntime map, DescentMapRuntime.Node from, DescentMapRuntime.Node target)
    {
        if (from == target) return true;
        if (from.Row >= target.Row) return false;
        return from.Next.Any(i => Leads(map, map.Nodes[i], target));
    }

    /// <summary>Test fixture: lowers only this challenge's Resistance so a deep landing is deterministic; scoring is untouched.</summary>
    private static void EaseResistance(FishingRunController owner)
    {
        var property = typeof(LandingChallengeRuntime).GetProperty("Resistance");
        property.SetValue(owner.Landing, 1m);
    }

    private static IEnumerator Land(FishingRunController owner, bool success)
        => RigBuildingSceneChecks.Land(owner, success);

    /// <summary>Commits a landed creature at the first legal gap (a duplicate upgrades automatically), then releases the receipt.</summary>
    private static IEnumerator Place(FishingRunController owner)
    {
        if (owner.AwaitingRigPlacement)
        {
            bool placed = false;
            for (int gap = 0; gap <= owner.Rig.Members.Length && !placed; gap++)
                placed = owner.TryCommitRigPlacement(owner.BuildOccurrence, owner.Rig.Revision, gap);
            Check(placed, "The landed creature could not be placed.");
        }
        yield return null;
        if (owner.RigAcquisitionFeedbackVisible) owner.CompleteRigAcquisitionFeedback(owner.LastRigAcquisition.Occurrence);
        yield return null;
    }

    private static void Capture(string name)
    {
        var shot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Output + name + ".png", shot.EncodeToPNG()); UnityEngine.Object.Destroy(shot);
    }

    private static IEnumerator Restoring(IEnumerator body, Action restore)
    {
        try { while (body.MoveNext()) yield return body.Current; }
        finally { restore(); }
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
                Debug.LogError("Branching Descent check failed: " + inner); yield break;
            }
            if (current is IEnumerator nested) stack.Push(nested); else yield return current;
        }
    }

    private static void Fail(string message) => throw new InvalidOperationException(message);
    private static void Check(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); checks++; }
}
