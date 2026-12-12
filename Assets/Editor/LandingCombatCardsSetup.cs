using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Authors the Landing combat layout: the left mover becomes the player's Strike gauge and the right receiver becomes the encounter
/// creature's card with a draining Resistance gauge. Both frames are the supplied painted cards prepared by Tools/Art/make_ram_cards.py
/// (textures at twice their display size, see Tools/Art/ram-cards-layout.json). Collision roles are unchanged (left rams right); only what each card shows moves. Idempotent and chained into
/// Landing regeneration right after the collision groups are authored, so every later layer measures the new cards.
/// </summary>
public static class LandingCombatCardsSetup
{
    public const string Folder = "Assets/UIThemes/TackleApparatus/Art/Landing/Combat/";
    public const string StrikeArt = Folder + "strike-panel.png", CreatureArt = Folder + "creature-card.png", HookArt = Folder + "hook-icon.png", BarArt = Folder + "bar-fill.png";
    public const string StrikeAsset = Folder + "strike-panel.asset", CreatureAsset = Folder + "creature-card.asset";
    /// <summary>The Landing machine with its two original painted panels erased (Tools/Art/make_empty_landing_machine.py).</summary>
    public const string EmptyMachine = Folder + "landing-machine-empty.png";
    /// <summary>Card sizes in stage pixels (each texture is twice this) and centers in the shared recess (stage top-left origin).</summary>
    public static readonly Vector2 StrikeSize = new Vector2(448, 201), CreatureSize = new Vector2(436, 219);
    public static readonly Vector2 StrikeCenter = new Vector2(881, 426), CreatureCenter = new Vector2(1405, 426);
    // Live regions in card pixels from the card's top-left (Tools/Art/ram-cards-layout.json).
    static readonly Rect Display = Rect(18, 18, 422, 179), Caption = Rect(50, 22, 330, 42);
    static readonly Rect Portrait = Rect(40, 32, 396, 156), TagSlot = Rect(302, 11, 407, 29), Trough = Rect(42, 178, 394, 196);
    // Convex silhouettes, normalized with y down (Tools/Art/ram-cards-layout.json).
    static readonly Vector2[] StrikeOutline = { new Vector2(0, .11612f), new Vector2(.05086f, 0), new Vector2(.90012f, 0), new Vector2(.93995f, .09563f), new Vector2(1, .2582f),
        new Vector2(1, .72541f), new Vector2(.93995f, .89344f), new Vector2(.89645f, 1), new Vector2(.04657f, 1), new Vector2(0, .89481f) };
    static readonly Vector2[] CreatureOutline = { new Vector2(0, .11983f), new Vector2(.05544f, .00826f), new Vector2(.93763f, 0), new Vector2(.94941f, .01653f), new Vector2(1, .11983f),
        new Vector2(1, .89807f), new Vector2(.94802f, 1), new Vector2(.05405f, 1), new Vector2(0, .89945f) };
    static readonly Color Cream = new Color32(242, 230, 200, 255), Tan = new Color32(235, 217, 168, 255), Dim = new Color32(143, 131, 110, 255);

    static Rect Rect(float x0, float y0, float x1, float y1) => new Rect(x0, y0, x1 - x0, y1 - y0);
    // Idle and strike faces share the hook (drawn at 3x its native pixels) and the headline (READY, or what the card rams with).
    static readonly Rect Hook = new Rect(71, 64, 48, 78), Headline = new Rect(146, 66, 262, 50);

    /// <summary>Updates the existing Landing prefab in place.</summary>
    [MenuItem("Fishing Cards/Landing Feedback/Install Combat Cards")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play Mode.");
        var root = PrefabUtility.LoadPrefabContents(LandingChallengeSetup.PrefabPath);
        try
        {
            Configure(root);
            LandingCreatureRevealSetup.Configure(root); LandingOutcomeSetup.Configure(root); LandingDamageFeedbackSetup.Configure(root);
            LandingDamageNumbersSetup.Configure(root); LandingTensionSetup.Configure(root); LandingWinchSetup.Configure(root);
            PrefabUtility.SaveAsPrefabAsset(root, LandingChallengeSetup.PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>The encounter creature's card: the collision's receiving (right) card.</summary>
    public static RectTransform CreatureCard(GameObject root) => (RectTransform)new SerializedObject(root.GetComponent<LandingCardCollision>()).FindProperty("scoreCard").objectReferenceValue;
    /// <summary>The creature card's own flash silhouette.</summary>
    public static LandingPanelFlash CreatureFlash(GameObject root) => (LandingPanelFlash)new SerializedObject(root.GetComponent<LandingCardCollision>()).FindProperty("scoreFlash").objectReferenceValue;
    /// <summary>Whole-card fade used by the entrance and outcome beats.</summary>
    public static CanvasGroup CreatureFade(GameObject root)
    {
        var card = CreatureCard(root); var group = card.GetComponent<CanvasGroup>();
        if (group == null) group = card.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1; group.interactable = false; group.blocksRaycasts = false; return group;
    }

    public static void Configure(GameObject root)
    {
        var collision = new SerializedObject(root.GetComponent<LandingCardCollision>());
        var view = new SerializedObject(root.GetComponent<TackleLandingPresentation>());
        var rush = new SerializedObject(root.GetComponent<LandingScoreRush>());
        var left = (RectTransform)collision.FindProperty("creatureCard").objectReferenceValue;
        var right = (RectTransform)collision.FindProperty("scoreCard").objectReferenceValue;
        var strikeArt = Artwork(StrikeAsset, StrikeArt, StrikeOutline);
        var creatureArt = Artwork(CreatureAsset, CreatureArt, CreatureOutline);
        Card(left, strikeArt, StrikeSize, StrikeCenter); Card(right, creatureArt, CreatureSize, CreatureCenter);
        CreatureFade(root);
        Machine(rush);

        // Right: the encounter creature, its tag and a draining Resistance gauge.
        var font = ((TMP_Text)view.FindProperty("tags").objectReferenceValue).font;
        var bigFont = ((TMP_Text)view.FindProperty("points").objectReferenceValue).font;
        var portrait = (Image)view.FindProperty("portrait").objectReferenceValue;
        Place(portrait.rectTransform, right, Portrait); portrait.preserveAspect = true;
        var tags = (TMP_Text)view.FindProperty("tags").objectReferenceValue;
        Place(tags.rectTransform, right, TagSlot); Style(tags, bigFont, 10, Tan, 8);
        foreach (string name in new[] { "PointsCaption", "ResistanceCaption", "Separator" }) { var t = right.Find(name); if (t != null) t.gameObject.SetActive(false); }
        ((Component)view.FindProperty("points").objectReferenceValue).gameObject.SetActive(false);
        var fill = (RectTransform)view.FindProperty("progressFill").objectReferenceValue;
        var clip = (RectTransform)fill.parent;
        Place(clip, right, Trough);
        var fillImage = fill.GetComponent<Image>();
        fillImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BarArt); fillImage.type = Image.Type.Sliced; fillImage.color = Color.white; fillImage.pixelsPerUnitMultiplier = 1;
        fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.pivot = new Vector2(0, .5f); fill.offsetMin = fill.offsetMax = Vector2.zero;
        var plate = Child<Image>(right, "Resistance plate");
        Place(plate.rectTransform, right, new Rect(Trough.center.x - 56, Trough.center.y - 9, 112, 18));
        plate.color = new Color32(18, 12, 8, 230); plate.raycastTarget = false; plate.sprite = null;
        var resistance = (TMP_Text)view.FindProperty("resistance").objectReferenceValue;
        Place(resistance.rectTransform, right, new Rect(Trough.center.x - 56, Trough.center.y - 9, 112, 18));
        Style(resistance, bigFont, 12, Cream, 8); resistance.characterSpacing = 0;
        Order(right, clip, plate.transform, resistance.transform);

        // Left: the player's Strike gauge.
        var readout = (CanvasGroup)rush.FindProperty("readout").objectReferenceValue;
        Place((RectTransform)readout.transform, left, Display);
        var readoutImage = readout.GetComponent<Image>(); if (readoutImage != null) readoutImage.enabled = false;
        var glow = (Image)rush.FindProperty("glow").objectReferenceValue; Stretch(glow.rectTransform);
        var caption = (TMP_Text)rush.FindProperty("caption").objectReferenceValue;
        PlaceIn(caption.rectTransform, Display, Caption); Style(caption, bigFont, 9, Tan, 9);
        var value = (TMP_Text)rush.FindProperty("value").objectReferenceValue;
        Center(value.rectTransform, new Vector2(360, 70)); Style(value, bigFont, 46, new Color32(243, 210, 126, 255), 24);
        var operation = (TMP_Text)rush.FindProperty("operation").objectReferenceValue;
        Center(operation.rectTransform, new Vector2(200, 28)); Style(operation, bigFont, 18, new Color32(240, 205, 133, 255), 10);
        var source = readout.transform.Find("Active source"); if (source != null) source.gameObject.SetActive(false);
        // The panel shows only who attacks: the numbers float off the creature card instead (LandingDamageNumbers), so the
        // readout's own number, effect, grade caption and glow stay hidden. The readout remains the "strike is playing" signal.
        foreach (Component part in new Component[] { glow, caption, value, operation }) part.gameObject.SetActive(false);

        var idle = Child<RectTransform>(left, "Strike idle"); Place(idle, left, new Rect(0, 0, StrikeSize.x, StrikeSize.y));
        // The frame has no header tab or label slot: the label sits top-left on the display, underlined, as the panel's caption.
        foreach (var retired in new[] { idle.Find("Idle caption"), left.Find("Strike caption") }) if (retired != null) UnityEngine.Object.DestroyImmediate(retired.gameObject);
        var hook = Child<Image>(idle, "Hook"); hook.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(HookArt); hook.raycastTarget = false;
        Place(hook.rectTransform, idle, Hook);
        var ready = Text(idle, "Ready", Headline, bigFont, 40, Cream, 20, "READY");
        var legend = Text(idle, "Legend", new Rect(140, 128, 260, 20), bigFont, 10, Tan, 8, LandingStrikePanel.Legend);

        // Strike face: the accuracy hit's identity (hook and grade) while the strike's own base rams the creature.
        var face = Child<RectTransform>(left, "Strike face"); Place(face, left, new Rect(0, 0, StrikeSize.x, StrikeSize.y));
        var faceHook = Child<Image>(face, "Hook"); faceHook.sprite = hook.sprite; faceHook.raycastTarget = false;
        Place(faceHook.rectTransform, face, Hook);
        var grade = Text(face, "Grade", Headline, bigFont, 36, Cream, 16, "CRITICAL");
        face.gameObject.SetActive(false);

        var contributor = Child<Image>(left, "Contributor portrait");
        Place(contributor.rectTransform, left, new Rect(Display.x + 60, Caption.yMax + 4, Display.width - 120, Display.yMax - Caption.yMax - 34));
        contributor.preserveAspect = true; contributor.raycastTarget = false; contributor.enabled = false; contributor.sprite = null;
        var detail = Text((RectTransform)readout.transform, "Contributor detail", new Rect(14, Display.height - 26, Display.width - 28, 20), bigFont, 8, Dim, 8, "");
        detail.gameObject.SetActive(false);
        var label = Text(left, "Strike label", Caption, bigFont, 12, Tan, 8, LandingStrikePanel.IdleLabel);
        label.alignment = TextAlignmentOptions.MidlineLeft; label.fontStyle = FontStyles.Underline;
        Order(left, (RectTransform)readout.transform, contributor.transform, idle, face, label.transform);

        var portraitOwner = root.GetComponentInChildren<LandingScoringPortrait>(true);
        var scoring = new SerializedObject(portraitOwner);
        scoring.FindProperty("portrait").objectReferenceValue = contributor;
        scoring.FindProperty("creatureName").objectReferenceValue = label;
        scoring.FindProperty("tags").objectReferenceValue = detail;
        scoring.ApplyModifiedPropertiesWithoutUndo();

        var panel = root.GetComponent<LandingStrikePanel>(); if (panel == null) panel = root.AddComponent<LandingStrikePanel>();
        var panelData = new SerializedObject(panel);
        panelData.FindProperty("idle").objectReferenceValue = idle.gameObject;
        panelData.FindProperty("legend").objectReferenceValue = legend;
        panelData.FindProperty("label").objectReferenceValue = label;
        panelData.FindProperty("ready").objectReferenceValue = ready;
        panelData.FindProperty("hook").objectReferenceValue = hook;
        panelData.FindProperty("readout").objectReferenceValue = readout;
        panelData.FindProperty("face").objectReferenceValue = face.gameObject;
        panelData.FindProperty("grade").objectReferenceValue = grade;
        panelData.FindProperty("contributors").objectReferenceValue = portraitOwner;
        panelData.ApplyModifiedPropertiesWithoutUndo();
        view.FindProperty("strikePanel").objectReferenceValue = panel; view.ApplyModifiedPropertiesWithoutUndo();
        // The old score panel's captions no longer exist, so nothing is hidden behind the readout.
        rush.FindProperty("coveredLabels").arraySize = 0; rush.ApplyModifiedPropertiesWithoutUndo();
        Flash(left, strikeArt); Flash(right, creatureArt);
    }

    /// <summary>
    /// Draws the machine from the empty-interior variant so the combat cards sit directly on the machine's own recess. The
    /// collision housing (the original art with a flat dark block where its painted panels were) is switched off.
    /// </summary>
    static void Machine(SerializedObject rush)
    {
        var machine = (RectTransform)rush.FindProperty("machine").objectReferenceValue;
        var image = machine.GetComponent<Image>();
        string sourcePath = image.sprite != null ? AssetDatabase.GetAssetPath(image.sprite.texture) : null;
        var original = sourcePath != null && sourcePath != EmptyMachine ? AssetImporter.GetAtPath(sourcePath) as TextureImporter : null;
        var importer = AssetImporter.GetAtPath(EmptyMachine) as TextureImporter;
        if (importer == null) { AssetDatabase.ImportAsset(EmptyMachine, ImportAssetOptions.ForceSynchronousImport); importer = (TextureImporter)AssetImporter.GetAtPath(EmptyMachine); }
        if (original != null)
        {
            // Same import as the original so its pixels register exactly with the stage and the cards.
            var settings = new TextureImporterSettings(); original.ReadTextureSettings(settings); importer.SetTextureSettings(settings);
            importer.textureCompression = original.textureCompression; importer.maxTextureSize = original.maxTextureSize;
            importer.SaveAndReimport();
        }
        var empty = AssetDatabase.LoadAssetAtPath<Sprite>(EmptyMachine);
        if (empty == null) throw new InvalidOperationException("Missing " + EmptyMachine + "; run Tools/Art/make_empty_landing_machine.py.");
        image.sprite = empty; image.enabled = true;
        var housing = machine.Find("Collision housing");
        if (housing != null) { var graphic = housing.GetComponent<LandingCollisionGraphic>(); if (graphic != null) graphic.enabled = false; }
    }

    /// <summary>Imports a card frame and pairs it with its convex silhouette (flash outline and face clip), given normalized with y down.</summary>
    static LandingPanelArtwork Artwork(string assetPath, string spritePath, Vector2[] outline)
    {
        Import(spritePath);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null) throw new InvalidOperationException("Missing combat card art " + spritePath + "; run Tools/Art/make_combat_cards.py.");
        var artwork = AssetDatabase.LoadAssetAtPath<LandingPanelArtwork>(assetPath);
        if (artwork == null) { artwork = ScriptableObject.CreateInstance<LandingPanelArtwork>(); AssetDatabase.CreateAsset(artwork, assetPath); }
        var data = new SerializedObject(artwork);
        data.FindProperty("face").objectReferenceValue = sprite;
        var points = data.FindProperty("silhouette"); points.arraySize = outline.Length;
        // Points are normalized with y up, matching the face sprite's UV space.
        for (int i = 0; i < outline.Length; i++) points.GetArrayElementAtIndex(i).vector2Value = new Vector2(outline[i].x, 1 - outline[i].y);
        data.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(artwork); AssetDatabase.SaveAssetIfDirty(artwork);
        return artwork;
    }

    /// <summary>
    /// No mipmaps, no compression. The card frames are painted and stored at twice their display size, so they filter bilinearly;
    /// the procedural hook and bar fill stay point-filtered pixel art, and the bar fill nine-slices around its 2-pixel edge.
    /// </summary>
    public static void Import(string path)
    {
        foreach (var file in new[] { path, HookArt, BarArt })
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            if (importer == null) { AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceSynchronousImport); importer = (TextureImporter)AssetImporter.GetAtPath(file); }
            var filter = file == StrikeArt || file == CreatureArt ? FilterMode.Bilinear : FilterMode.Point;
            bool changed = importer.textureType != TextureImporterType.Sprite || importer.filterMode != filter || importer.mipmapEnabled
                || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.spriteImportMode != SpriteImportMode.Single;
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = filter; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
            if (file == BarArt && importer.spriteBorder != new Vector4(2, 2, 2, 2)) { importer.spriteBorder = new Vector4(2, 2, 2, 2); changed = true; }
            if (changed) importer.SaveAndReimport();
        }
    }

    /// <summary>Sizes a card around its recess center and binds its frame art.</summary>
    static void Card(RectTransform card, LandingPanelArtwork art, Vector2 size, Vector2 center)
    {
        card.anchorMin = card.anchorMax = new Vector2(0, 1); card.pivot = new Vector2(.5f, .5f);
        card.sizeDelta = size; card.localScale = Vector3.one; card.localRotation = Quaternion.identity;
        card.anchoredPosition = new Vector2(center.x, -center.y);
        var graphic = new SerializedObject(card.GetComponent<LandingCollisionGraphic>());
        graphic.FindProperty("panel").objectReferenceValue = art; graphic.FindProperty("source").objectReferenceValue = null;
        graphic.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Flash(RectTransform card, LandingPanelArtwork art)
    {
        var flash = card.GetComponentInChildren<LandingPanelFlash>(true); if (flash == null) return;
        var data = new SerializedObject(flash); data.FindProperty("panel").objectReferenceValue = art; data.ApplyModifiedPropertiesWithoutUndo();
        flash.transform.SetAsLastSibling();
    }

    /// <summary>Places a field in card pixels measured from the card's top-left corner.</summary>
    static void Place(RectTransform rect, RectTransform card, Rect area)
    {
        rect.SetParent(card, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = area.size; rect.anchoredPosition = new Vector2(area.center.x, -area.center.y);
        rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
    }

    /// <summary>Places a child of a region in card pixels, relative to that region's own top-left.</summary>
    static void PlaceIn(RectTransform rect, Rect parent, Rect area)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = area.size; rect.anchoredPosition = new Vector2(area.center.x - parent.x, -(area.center.y - parent.y));
        rect.localScale = Vector3.one;
    }

    static void Center(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = size; rect.anchoredPosition = Vector2.zero; rect.localScale = Vector3.one;
    }

    static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }

    static T Child<T>(RectTransform parent, string name) where T : Component
    {
        var existing = parent.Find(name);
        var go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false); go.SetActive(true);
        if (typeof(T) == typeof(RectTransform)) return (T)(Component)go.transform;
        var component = go.GetComponent<T>(); if (component == null) component = go.AddComponent<T>();
        return component;
    }

    static TMP_Text Text(RectTransform parent, string name, Rect area, TMP_FontAsset font, float size, Color color, float min, string text)
    {
        var label = Child<TextMeshProUGUI>(parent, name);
        Place(label.rectTransform, parent, area);
        Style(label, font, size, color, min); label.text = text; return label;
    }

    static void Style(TMP_Text text, TMP_FontAsset font, float size, Color color, float min)
    {
        if (font != null) text.font = font;
        text.enableAutoSizing = true; text.fontSizeMax = text.fontSize = size; text.fontSizeMin = min;
        text.color = color; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        text.enableWordWrapping = false; text.overflowMode = TextOverflowModes.Truncate;
    }

    /// <summary>Draw order inside a card: listed layers in sequence, after the frame and before the flash.</summary>
    static void Order(RectTransform card, params Transform[] layers) { foreach (var layer in layers) layer.SetAsLastSibling(); }
}
