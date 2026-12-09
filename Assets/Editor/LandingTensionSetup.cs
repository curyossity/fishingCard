using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Authors LandingTension on the Landing prefab:
/// - the fiery overkill plaque over the creature card's Resistance bar (on the shared haul-plaque art);
/// - the gold "+N" value numbers that rise off the plaque as the catch's length adds value;
/// - the STREAK chip on the bottom edge of the player's strike card;
/// - the red last-cast vignette over the whole stage (Tools/Art/make_landing_tension_art.py).
/// Idempotent; retained by score-rush and combat-card regeneration after the cards are placed, so it measures their final
/// positions.
/// </summary>
public static class LandingTensionSetup
{
    /// <summary>How many value numbers can rise off the plaque at once.</summary>
    public const int ValuePopPool = 4;
    public const string PlaqueName = "Overkill plaque", StreakName = "Streak chip", VignetteName = "Last cast vignette", ProjectilesName = "Lamp projectiles";
    /// <summary>Projectiles in the pool: one per attempt lamp that can be in flight.</summary>
    public const int ProjectilePool = 8;
    public const string VignettePath = LandingTrackSetup.Folder + "last-cast-vignette.png", SparkPath = LandingTrackSetup.Folder + "lamp-spark.png";
    /// <summary>Fading copies following each spark.</summary>
    public const int TrailLength = 4;
    /// <summary>Reference size of a lamp spark.</summary>
    private const float SparkSize = 54;
    private const string CommonRoot = TackleDiscoverArtSetup.Root + "Art/Common/";
    private static readonly Color Cream = new Color32(233, 220, 177, 255), LastCastRed = new Color32(196, 28, 24, 255);

    [MenuItem("Fishing Cards/Landing Feedback/Install Landing Tension")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play Mode.");
        var root = PrefabUtility.LoadPrefabContents(LandingChallengeSetup.PrefabPath);
        try { Configure(root); PrefabUtility.SaveAsPrefabAsset(root, LandingChallengeSetup.PrefabPath); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Binds the tension layers to the installed collision stage, creature card, strike card and presentation; reuses named layers.</summary>
    public static void Configure(GameObject root)
    {
        var collision = root.GetComponent<LandingCardCollision>(); var rush = root.GetComponent<LandingScoreRush>();
        var view = root.GetComponent<TackleLandingPresentation>();
        if (collision == null || rush == null || view == null) throw new InvalidOperationException("Landing tension requires the installed Landing collision, score rush and presentation.");
        var stage = (RectTransform)new SerializedObject(collision).FindProperty("stage").objectReferenceValue;
        var viewData = new SerializedObject(view);
        var font = ((TMP_Text)viewData.FindProperty("points").objectReferenceValue).font;
        var card = LandingCombatCardsSetup.CreatureCard(root);
        var tension = root.GetComponent<LandingTension>(); if (tension == null) tension = root.AddComponent<LandingTension>();
        var data = new SerializedObject(tension);

        // The overkill plaque sits over the lower part of the creature card, where the drained Resistance bar was. The cards
        // are laid out on the stage with their own anchors, so each layer copies its host's anchors and offsets from its position.
        var plaque = Layer(stage, PlaqueName, card, Offset(card, new Vector2(.5f, 0)) + new Vector2(0, 14), new Vector2(280, 106));
        var plaqueGroup = Group(plaque); plaqueGroup.alpha = 0;
        var face = Child(plaque, "Face", Vector2.zero, plaque.sizeDelta);
        var back = Image(face, "Plaque", AssetDatabase.LoadAssetAtPath<Sprite>(CommonRoot + "haul-plaque.png"), Vector2.zero, plaque.sizeDelta);
        back.preserveAspect = true;
        var caption = Text(face, "Caption", font, "OVERKILL", 13, Cream, new Vector2(0, 25), new Vector2(220, 20));
        var size = Text(face, "Size", font, "×1.00", 29, new Color32(255, 214, 102, 255), new Vector2(0, -2), new Vector2(240, 36));
        // The length line also carries the value the length adds, so it shrinks to stay inside the plaque's dark window.
        var length = Text(face, "Length", font, "TROPHY SIZE", 10, Cream, new Vector2(0, -27), new Vector2(186, 16));
        length.enableAutoSizing = true; length.fontSizeMin = 7; length.fontSizeMax = 10;
        data.FindProperty("plaque").objectReferenceValue = plaqueGroup; data.FindProperty("plaqueFace").objectReferenceValue = face;
        data.FindProperty("plaqueCaption").objectReferenceValue = caption; data.FindProperty("plaqueSize").objectReferenceValue = size;
        data.FindProperty("plaqueLength").objectReferenceValue = length;
        // The gold "+N" numbers that rise off the plaque as the length adds value: pooled, hidden, drawn above the face and
        // staggered so consecutive numbers do not sit on top of each other.
        // They share the floating damage numbers' dark outline, so gold stays readable over the parchment portrait.
        var outline = AssetDatabase.LoadAssetAtPath<Material>(LandingDamageNumbersSetup.OutlinePath);
        if (outline == null) throw new InvalidOperationException("Install the Landing damage numbers first (their outline material).");
        var pops = data.FindProperty("valuePops"); pops.arraySize = ValuePopPool;
        for (int i = 0; i < ValuePopPool; i++)
        {
            var pop = Text(plaque, "Value " + i, font, "+0", 20, new Color32(255, 214, 102, 255), new Vector2(i % 2 == 0 ? 84 : 60, 40), new Vector2(110, 30));
            pop.fontSharedMaterial = outline; pop.enabled = false; pops.GetArrayElementAtIndex(i).objectReferenceValue = pop;
        }

        // The streak chip sits on the bottom edge of the player's strike card: the streak belongs to your strikes.
        var strikeCard = (RectTransform)new SerializedObject(collision).FindProperty("creatureCard").objectReferenceValue;
        var streak = Layer(stage, StreakName, strikeCard, Offset(strikeCard, new Vector2(.5f, 0)) + new Vector2(0, -6), new Vector2(220, 40));
        var streakGroup = Group(streak); streakGroup.alpha = 0;
        var strip = Image(streak, "Strip", AssetDatabase.LoadAssetAtPath<Sprite>(CommonRoot + "message-strip.png"), Vector2.zero, streak.sizeDelta);
        strip.type = UnityEngine.UI.Image.Type.Sliced; strip.pixelsPerUnitMultiplier = 2;
        var label = Text(streak, "Label", font, "STREAK 2", 14, new Color32(255, 214, 102, 255), Vector2.zero, new Vector2(200, 30));
        data.FindProperty("streak").objectReferenceValue = streakGroup; data.FindProperty("streakLabel").objectReferenceValue = label;

        // Lamp sparks: each unused attempt lamp fires a glowing spark in its own colours into the trophy plaque after a landing
        // (the lamp itself stays put and goes dark). Drawn additively, with a short fading trail.
        var projectileLayer = stage.Find(ProjectilesName) as RectTransform;
        if (projectileLayer == null) projectileLayer = (RectTransform)new GameObject(ProjectilesName, typeof(RectTransform), typeof(CanvasGroup)).transform;
        projectileLayer.SetParent(stage, false); projectileLayer.SetAsLastSibling();
        projectileLayer.anchorMin = Vector2.zero; projectileLayer.anchorMax = Vector2.one; projectileLayer.pivot = new Vector2(.5f, .5f);
        projectileLayer.offsetMin = projectileLayer.offsetMax = Vector2.zero; projectileLayer.localScale = Vector3.one;
        var layerGroup = projectileLayer.GetComponent<CanvasGroup>(); layerGroup.blocksRaycasts = false; layerGroup.interactable = false;
        for (int i = projectileLayer.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(projectileLayer.GetChild(i).gameObject);
        var spark = ImportSmooth(SparkPath, "Generate the lamp spark first (Tools/Art/make_landing_tension_art.py).");
        var glow = TackleBlackMarketSetup.CandleLightMaterial();
        var pool = data.FindProperty("projectiles"); pool.arraySize = ProjectilePool;
        var trail = data.FindProperty("trail"); trail.arraySize = ProjectilePool * TrailLength;
        for (int i = 0; i < ProjectilePool; i++)
        {
            // The trail is drawn first so the spark sits on top of it.
            for (int j = 0; j < TrailLength; j++)
            {
                var ghost = Image(projectileLayer, "Spark " + i + " trail " + j, spark, Vector2.zero, Vector2.one * SparkSize); ghost.material = glow; ghost.enabled = false;
                trail.GetArrayElementAtIndex(i * TrailLength + j).objectReferenceValue = ghost;
            }
            var projectile = Image(projectileLayer, "Spark " + i, spark, Vector2.zero, Vector2.one * SparkSize); projectile.material = glow; projectile.enabled = false;
            pool.GetArrayElementAtIndex(i).objectReferenceValue = projectile;
        }
        data.FindProperty("sound").objectReferenceValue = viewData.FindProperty("sound").objectReferenceValue;

        // The last-cast vignette covers the whole stage, above everything, and never takes the pointer.
        var vignetteRect = stage.Find(VignetteName) as RectTransform;
        if (vignetteRect == null) vignetteRect = (RectTransform)new GameObject(VignetteName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).transform;
        vignetteRect.SetParent(stage, false); vignetteRect.SetAsLastSibling();
        vignetteRect.anchorMin = Vector2.zero; vignetteRect.anchorMax = Vector2.one; vignetteRect.pivot = new Vector2(.5f, .5f);
        vignetteRect.offsetMin = vignetteRect.offsetMax = Vector2.zero; vignetteRect.localScale = Vector3.one; vignetteRect.localRotation = Quaternion.identity;
        var vignette = vignetteRect.GetComponent<Image>(); vignette.sprite = ImportSmooth(VignettePath, "Generate the vignette first (Tools/Art/make_landing_tension_art.py)."); vignette.raycastTarget = false;
        var red = LastCastRed; red.a = 0; vignette.color = red;
        data.FindProperty("vignette").objectReferenceValue = vignette;
        data.FindProperty("preferences").objectReferenceValue = rush;
        data.ApplyModifiedPropertiesWithoutUndo();
        viewData.FindProperty("tension").objectReferenceValue = tension; viewData.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>A soft sprite (the vignette, the lamp spark) imported smoothly, since it is scaled on screen.</summary>
    private static Sprite ImportSmooth(string path, string missing)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new InvalidOperationException(missing);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single; importer.spritePixelsPerUnit = 100;
        importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>The anchored position of a point on a host (normalized within its rect), in the host's own anchor space.</summary>
    private static Vector2 Offset(RectTransform host, Vector2 normalized)
        => host.anchoredPosition + Vector2.Scale(normalized - host.pivot, Vector2.Scale(host.rect.size, (Vector2)host.localScale));

    /// <summary>A named layer on the stage, drawn last, sharing its host's anchors and centred on the given anchored position.</summary>
    private static RectTransform Layer(RectTransform stage, string name, RectTransform host, Vector2 position, Vector2 size)
    {
        if (host.parent != stage) throw new InvalidOperationException(host.name + " is expected directly on the Landing stage.");
        var rect = stage.Find(name) as RectTransform;
        if (rect == null) rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(stage, false); rect.SetAsLastSibling();
        rect.anchorMin = host.anchorMin; rect.anchorMax = host.anchorMax; rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
        for (int i = rect.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(rect.GetChild(i).gameObject);
        return rect;
    }

    private static CanvasGroup Group(RectTransform rect)
    {
        var group = rect.GetComponent<CanvasGroup>(); if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false; group.interactable = false; return group;
    }

    private static RectTransform Child(RectTransform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        return rect;
    }

    private static Image Image(RectTransform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
    {
        var image = Child(parent, name, position, size).gameObject.AddComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Text(RectTransform parent, string name, TMP_FontAsset font, string content, float sizePoints, Color color, Vector2 position, Vector2 size)
    {
        var text = Child(parent, name, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.text = content; text.fontSize = sizePoints; text.color = color; text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap; text.raycastTarget = false; return text;
    }
}
