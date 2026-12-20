using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Validates the walrus's tackle shop, the Harbor's first screen. Edit mode: the generated prefab (the hanging shop board laid
/// out from the Hanging Shop Pack's layout.json, with every element that moves on the six-slot board placed where
/// layout.six.json puts it), its art imports, bindings, per-slot statuses, keeper animation data and the comparison scene's
/// Harbor binding. Live (fresh comparison Play session): the shop opens first, renders the controller's catalogue and
/// wallet, hangs each category's items by their eyes on the nails (the hooks exactly where the pack places them in one row,
/// six-item categories on the six-slot board at layout.six.json's nails, hit areas and statuses), moves the active tab, shows
/// each slot's price, OWNED or EQUIPPED, marks the selection (one row: marker and light; six slots: triangles and the light
/// group), keeps the details on the inspected item while the button stays on the selected one, opens details on hover or
/// keyboard navigation (never on a click alone), purchases and equips or reports the shortfall, holds still with reduced
/// motion, opens the Black Market on Space without stacking steps, returns to the shop on Back and closes when the expedition
/// starts. The progression save and the reduced-motion preference are backed up first and restored afterwards, so the check
/// never changes the player's save.
/// </summary>
public static class TackleShopScreenChecks
{
    public const string Output = "Docs/Validation/FishingShop/";
    public static string Result { get; private set; } = "Not run";
    private static int checks;
    private const string MotionKey = "Deepwater.Landing.ReducedMotion";

    /// <summary>Edit-mode prefab, art and binding checks; returns the assertion count.</summary>
    [MenuItem("Fishing Cards/Validation/Tackle Shop (Assets)")]
    public static int ValidateAssets()
    {
        checks = 0;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TackleShopSetup.PrefabPath);
        Check(prefab != null && !prefab.activeSelf, "The shop prefab is missing or not hidden by default.");
        var canvas = prefab.GetComponent<Canvas>();
        Check(canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.sortingOrder > 80 && canvas.sortingOrder < 400,
            "The shop canvas must sit above the Harbor and phase canvases and below the transition and preparation layers.");
        var view = new SerializedObject(prefab.GetComponent<TackleShopView>());
        foreach (string field in new[] { "goldLabel", "goldShadow", "activeTab", "equippedBadge", "equippedBadgeGroup", "selectedMarker", "selectionLight",
                     "tip", "tipPointer", "tipName", "tipPrice", "tipDescription", "tipCoin", "sixLight", "action", "setOut", "actionFace", "actionLabel",
                     "actionPrice", "actionPriceGroup", "effects" })
            Check(view.FindProperty(field).objectReferenceValue != null, "Shop field is unbound: " + field);
        // The board: the pack's 1060 x 1484 board scaled uniformly onto its place beside the walrus.
        var board = prefab.transform.Find("1920x1080 Stage/Stock/Board") as RectTransform;
        Check(board != null && board.sizeDelta == TackleShopSetup.BoardSize && Mathf.Approximately(board.localScale.x, board.localScale.y)
            && Mathf.Abs(board.localScale.x * TackleShopSetup.BoardSize.x - TackleShopSetup.BoardOnStage.width) < .01f
            && board.anchoredPosition == new Vector2(TackleShopSetup.BoardOnStage.x, -TackleShopSetup.BoardOnStage.y),
            "The shop board is not the pack's board scaled uniformly onto its place beside the walrus.");
        // Every fixed layer of layout.json is drawn at its rectangle (the prefab rests in the one-row arrangement), with its
        // shadow and 9-slicing; sample text and the optional cursor are not drawn, and the hooks and nails hang from the slots.
        var layout = LoadLayout();
        var six = LoadSix();
        var images = board.GetComponentsInChildren<UnityEngine.UI.Image>(true);
        Check(!images.Any(i => i.sprite != null && (i.sprite.name.StartsWith("cursor") || AssetDatabase.GetAssetPath(i.sprite).Contains("Sample Text"))),
            "The board draws the pack's sample text or cursor.");
        var used = new HashSet<UnityEngine.UI.Image>();
        foreach (var layer in layout.layers)
        {
            if (layer.sprite.StartsWith("Sample Text/") || layer.sprite.StartsWith("Pointer/") || layer.sprite.StartsWith("Hooks/") || layer.sprite.StartsWith("Hardware/")) continue;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TackleShopSetup.BoardRoot + layer.sprite + ".png");
            var expected = Box(layer.rect);
            var match = images.FirstOrDefault(i => !used.Contains(i) && i.sprite == sprite && Near(LaidOutRect(board, i.rectTransform), expected));
            Check(match != null, "layout.json's " + layer.sprite + " is not drawn at " + expected);
            if (match == null) continue;
            used.Add(match);
            var shadow = match.GetComponent<UnityEngine.UI.Shadow>();
            Check(layer.shadow == null || layer.shadow.Length < 3 ? shadow == null || !shadow.enabled
                : shadow != null && shadow.enabled && shadow.effectDistance == new Vector2(layer.shadow[0], -layer.shadow[1]) && Mathf.Approximately(shadow.effectColor.a, layer.shadow[2]),
                layer.sprite + " does not cast the layout's shadow.");
            Check((match.type == UnityEngine.UI.Image.Type.Sliced) == (TackleShopSetup.BoardBorder(TackleShopSetup.BoardRoot + layer.sprite + ".png") != Vector4.zero),
                layer.sprite + " is not 9-sliced exactly when the pack gives it a border.");
            Check(!match.raycastTarget, layer.sprite + " catches the pointer.");
        }
        // The six-slot board: every header and footer layer of layout.six.json, its priced-action parts and its text
        // rectangles are where the six-slot placements put them, with that board's shadows.
        var placed = Placements(view);
        var sixUsed = new HashSet<UnityEngine.UI.Image>();
        foreach (var layer in six.header.Concat(six.footer).Concat(six.pricedAction))
        {
            if (layer.sprite == "Wall/wood-and-float") continue;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TackleShopSetup.BoardRoot + layer.sprite + ".png");
            var expected = Box(layer.rect);
            var match = images.FirstOrDefault(i => !sixUsed.Contains(i) && i.sprite == sprite && placed.ContainsKey(i.rectTransform) && Near(SixRect(board, i.rectTransform, placed), expected));
            Check(match != null, "layout.six.json's " + layer.sprite + " is not placed at " + expected + " on the six-slot board.");
            if (match == null) continue;
            sixUsed.Add(match);
            var shadow = placed[match.rectTransform].shadow;
            Check(layer.shadow == null ? shadow == null || placed[match.rectTransform].sixShadow.z == 0
                : shadow != null && placed[match.rectTransform].sixShadow == new Vector3(layer.shadow[0], layer.shadow[1], layer.shadow[2]),
                layer.sprite + " does not cast the six-slot board's shadow.");
        }
        var texts = new (string field, float[] rect)[] { ("goldLabel", six.textRects.balance), ("tipName", six.textRects.name), ("tipDescription", six.textRects.description) };
        foreach (var (field, rect) in texts)
            Check(Near(SixRect(board, ((TMPro.TMP_Text)view.FindProperty(field).objectReferenceValue).rectTransform, placed), Box(rect)),
                field + " is not at layout.six.json's text rectangle.");
        var caption = ((TMPro.TMP_Text)view.FindProperty("actionLabel").objectReferenceValue).rectTransform;
        var amount = ((TMPro.TMP_Text)view.FindProperty("actionPrice").objectReferenceValue).rectTransform;
        Check(Mathf.Abs(SixRect(board, caption, placed).y - six.textRects.buttonPriced[1]) < .01f && Near(SixRect(board, amount, placed), Box(six.textRects.buttonAmount)),
            "The six-slot button's caption or price is not at its text rectangle.");
        var sixSlots = view.FindProperty("sixSlots"); var oneRow = view.FindProperty("oneRow");
        float buy = six.footer.Single(l => l.sprite == "Action/buy").rect[0];
        Check(sixSlots.FindPropertyRelative("labelSpan").vector2Value == new Vector2(six.textRects.buttonPriced[0] - buy, six.textRects.buttonPriced[0] + six.textRects.buttonPriced[2] - buy)
            && sixSlots.FindPropertyRelative("labelAloneSpan").vector2Value == new Vector2(six.textRects.buttonAlone[0] - buy, six.textRects.buttonAlone[0] + six.textRects.buttonAlone[2] - buy),
            "The six-slot caption spans are not layout.six.json's priced and alone rectangles.");
        // Both arrangements: the one-row board on the pack's nails, the six-slot board on layout.six.json's.
        Check(Floats(oneRow, "slotCenters").SequenceEqual(layout.slotCenters) && Floats(oneRow, "tabCenters").SequenceEqual(layout.tabCenters)
            && Mathf.Approximately(oneRow.FindPropertyRelative("nailRow").floatValue, 372) && Mathf.Approximately(oneRow.FindPropertyRelative("reach").floatValue, TackleShopSetup.ReachOneRow)
            && Mathf.Approximately(oneRow.FindPropertyRelative("maxAngle").floatValue, 11),
            "The one-row arrangement is not the pack's layout.");
        Check(Floats(sixSlots, "slotCenters").SequenceEqual(six.slotCenters) && Floats(sixSlots, "tabCenters").SequenceEqual(six.tabCenters)
            && sixSlots.FindPropertyRelative("activeTabCenter").floatValue == six.activeTabCenter && sixSlots.FindPropertyRelative("nailRow").floatValue == six.nailRow
            && sixSlots.FindPropertyRelative("rowPitch").floatValue == six.rowPitch && sixSlots.FindPropertyRelative("reach").floatValue == six.reachTwoRows
            && sixSlots.FindPropertyRelative("slotTopAboveNail").floatValue == six.slotTopAboveNail && sixSlots.FindPropertyRelative("slotHeight").floatValue == six.slotHeight
            && sixSlots.FindPropertyRelative("maxAngle").floatValue == six.motion.maxAngle && sixSlots.FindPropertyRelative("idleDegrees").floatValue == six.motion.idleDegrees
            && sixSlots.FindPropertyRelative("popScale").floatValue == six.motion.popScale
            && AssetDatabase.GetAssetPath(sixSlots.FindPropertyRelative("nail").objectReferenceValue) == TackleShopSetup.BoardRoot + "Hardware/reel-peg.png",
            "The six-slot arrangement is not layout.six.json's.");
        // The six-slot light group: three additive lights drawn for the first nail, right after the wall (behind the tabs
        // and every item), hidden until something is selected.
        var sixLight = (RectTransform)view.FindProperty("sixLight").objectReferenceValue;
        var lights = sixLight.GetComponentsInChildren<UnityEngine.UI.Image>(true);
        var offsets = TackleShopSetup.SixLights();
        Check(!sixLight.gameObject.activeSelf && sixLight.parent == board && sixLight.GetSiblingIndex() == 1 && lights.Length == 3 && offsets.Length == 3
            && Enumerable.Range(0, 3).All(i => lights[i].material.shader.name == "Deepwater/UI Light" && !lights[i].raycastTarget
                && Near(LaidOutRect(board, lights[i].rectTransform), new Rect(six.pegs[0].nail[0] + offsets[i].x, six.pegs[0].nail[1] + offsets[i].y, offsets[i].width, offsets[i].height))),
            "The six-slot light group is not three additive lights behind the tabs at layout.six.json's offsets.");
        var selectionLight = (RectTransform)view.FindProperty("selectionLight").objectReferenceValue;
        Check(selectionLight.GetComponentInChildren<UnityEngine.UI.Image>(true).material.shader.name == "Deepwater/UI Light" && !selectionLight.gameObject.activeSelf,
            "The selection light is not additive or shows before anything is selected.");
        var badge = (RectTransform)view.FindProperty("equippedBadge").objectReferenceValue;
        var tip = (RectTransform)view.FindProperty("tip").objectReferenceValue;
        foreach (var group in new[] { badge, tip })
            Check(!group.gameObject.activeSelf && group.GetComponent<CanvasGroup>() is var g && g != null && !g.blocksRaycasts, group.name + " shows by default or blocks the pointer.");
        Check(!((RectTransform)view.FindProperty("selectedMarker").objectReferenceValue).gameObject.activeSelf, "The selected marker shows before anything is selected.");
        var pegs = view.FindProperty("pegs");
        Check(view.FindProperty("tabs").arraySize == 3 && pegs.arraySize == TackleShopSetup.Slots && six.pegs.Length == pegs.arraySize
            && view.FindProperty("statusOffsets").arraySize == pegs.arraySize,
            "The board needs three category tabs and two rows of three slots.");
        for (int i = 0; i < pegs.arraySize; i++)
        {
            var peg = pegs.GetArrayElementAtIndex(i);
            Check(new[] { "button", "feedback", "swing", "art", "stem", "nail", "artShadow", "nailShadow", "status", "owned", "equipped", "price", "priceCoin",
                    "priceAmount", "priceShadow", "selectLeft", "selectRight" }.All(f => peg.FindPropertyRelative(f).objectReferenceValue != null),
                "Slot " + i + " is not fully bound.");
            var swingTransform = (RectTransform)new SerializedObject(peg.FindPropertyRelative("swing").objectReferenceValue).FindProperty("swing").objectReferenceValue;
            var stem = (UnityEngine.UI.Image)peg.FindPropertyRelative("stem").objectReferenceValue;
            var head = (UnityEngine.UI.Image)peg.FindPropertyRelative("nail").objectReferenceValue;
            var itemImage = (UnityEngine.UI.Image)peg.FindPropertyRelative("art").objectReferenceValue;
            Check(swingTransform != null && itemImage.transform.parent == swingTransform && stem.transform.parent == swingTransform.parent && head.transform.parent == swingTransform.parent
                && stem.transform.GetSiblingIndex() > swingTransform.GetSiblingIndex() && head.transform.GetSiblingIndex() > stem.transform.GetSiblingIndex()
                && itemImage.GetComponent<UnityEngine.UI.Shadow>() != null && !itemImage.raycastTarget,
                "Slot " + i + "'s item does not swing under its nail stem and head, or casts no shadow.");
            var feedback = (TackleButtonFeedback)peg.FindPropertyRelative("feedback").objectReferenceValue;
            var focus = (GameObject)new SerializedObject(feedback).FindProperty("focusCorners").objectReferenceValue;
            Check(focus != null && focus.GetComponent<UnityEngine.UI.Graphic>() == null && !new SerializedObject(feedback).FindProperty("pressMoves").boolValue,
                "Slot " + i + " draws its own focus frame (the details mark focus) or moves its item on a press.");
            // The status never rotates with the item, never catches the pointer, and draws its parts where layout.six.json does.
            var status = (RectTransform)peg.FindPropertyRelative("status").objectReferenceValue;
            Check(!status.gameObject.activeSelf && !status.IsChildOf(swingTransform) && status.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).All(x => !x.raycastTarget)
                && status.GetComponentsInChildren<UnityEngine.UI.Image>(true).All(x => x.GetComponent<UnityEngine.UI.Shadow>() is var s && s != null
                    && s.effectDistance == new Vector2(2, -3) && Mathf.Approximately(s.effectColor.a, .76f)),
                "Slot " + i + "'s status shows by default, swings, catches the pointer or lacks its shadow.");
            var statusOffset = view.FindProperty("statusOffsets").GetArrayElementAtIndex(i).vector2Value;
            Check(statusOffset == new Vector2(six.pegs[i].stateCenter[0] - six.pegs[i].nail[0], six.pegs[i].stateCenter[1] - six.pegs[i].nail[1]),
                "Slot " + i + "'s status centre is not layout.six.json's.");
            foreach (var (part, sprite) in new[] { ("Owned", "States/owned"), ("Equipped/Check", "States/check-mint"), ("Equipped/Lettering", "States/equipped-mint"), ("Price/Coin", "Money/slot-coin") })
            {
                var image = status.Find(part).GetComponent<UnityEngine.UI.Image>(); var want = TackleShopSetup.SixPart(sprite);
                Check(AssetDatabase.GetAssetPath(image.sprite) == TackleShopSetup.BoardRoot + sprite + ".png" && image.rectTransform.sizeDelta == want.size
                    && image.rectTransform.anchoredPosition == new Vector2(want.x, -want.y), "Slot " + i + "'s " + part + " is not layout.six.json's part.");
            }
            var equippedGroup = (CanvasGroup)peg.FindPropertyRelative("equipped").objectReferenceValue;
            Check(!equippedGroup.blocksRaycasts && ((RectTransform)peg.FindPropertyRelative("selectLeft").objectReferenceValue).sizeDelta == new Vector2(six.selection.size[0], six.selection.size[1]),
                "Slot " + i + "'s EQUIPPED group blocks the pointer or its selection triangles are the wrong size.");
        }
        var effects = (ShopStockEffects)view.FindProperty("effects").objectReferenceValue;
        var pool = effects != null ? new SerializedObject(effects).FindProperty("pool") : null;
        Check(effects != null && pool.arraySize > 0 && effects.transform.GetSiblingIndex() == effects.transform.parent.childCount - 1
            && Enumerable.Range(0, pool.arraySize).All(i => pool.GetArrayElementAtIndex(i).objectReferenceValue is UnityEngine.UI.Image img && !img.enabled && !img.raycastTarget),
            "The purchase/equip flourish layer is missing, not on top, or its particles are visible or catch the pointer.");
        // Every catalogue item hangs from stock.json; the hooks use the pack's own cutouts and the reels the Six Reel Update's.
        var catalog = AssetDatabase.FindAssets("t:TackleShopCatalog").Select(g => AssetDatabase.LoadAssetAtPath<TackleShopCatalog>(AssetDatabase.GUIDToAssetPath(g))).Single();
        var art = view.FindProperty("itemArt");
        foreach (var item in catalog.Items)
        {
            bool found = false;
            for (int i = 0; i < art.arraySize; i++)
            {
                var entry = art.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("id").stringValue != item.Id) continue;
                var pivot = entry.FindPropertyRelative("pivot").vector2Value;
                var size = entry.FindPropertyRelative("size").vector2Value;
                var sprite = (Sprite)entry.FindPropertyRelative("sprite").objectReferenceValue;
                string path = AssetDatabase.GetAssetPath(sprite);
                found = sprite != null && size.x > 0 && size.y > 0 && pivot.x > 0 && pivot.x < 1 && pivot.y > 0 && pivot.y < 1
                    && (item.Slot != EquipmentSlot.Hook || path.StartsWith(TackleShopSetup.BoardRoot + "Hooks/"))
                    && (item.Slot != EquipmentSlot.Reel || path.StartsWith(TackleShopSetup.BoardRoot + "Reels/"));
            }
            Check(found, "No board art, size or eye pivot for catalogue item " + item.Id);
        }
        foreach (var slot in Enum.GetValues(typeof(EquipmentSlot)).Cast<EquipmentSlot>())
            Check(catalog.Items.Count(i => i.Slot == slot) <= pegs.arraySize, "More " + slot + " items than the board has slots.");
        foreach (string file in Directory.GetFiles(TackleShopSetup.ArtRoot, "*.png", SearchOption.AllDirectories))
        {
            string path = file.Replace('\\', '/');
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            // The scene's renders, the hanging stock and the painted board are scaled smoothly; the small pixel-art coin stays crisp.
            var filter = TackleShopSetup.IsPixelArt(path) ? FilterMode.Point : FilterMode.Bilinear;
            Check(importer.textureType == TextureImporterType.Sprite && importer.filterMode == filter && !importer.mipmapEnabled
                && importer.textureCompression == TextureImporterCompression.Uncompressed && importer.spriteBorder == TackleShopSetup.BoardBorder(path)
                && importer.wrapMode == TextureWrapMode.Clamp && importer.alphaIsTransparency,
                "Shop art is imported with the wrong filtering, compression, wrap or border: " + file);
        }
        var idle = prefab.GetComponentInChildren<ShopKeeperIdle>(true);
        Check(idle != null, "The shop scene has no idle animation.");
        if (idle != null)
        {
            var idleData = new SerializedObject(idle);
            int frames = idle.FrameCount;
            Check(frames == 115 && new[] { "breath", "lid", "flicker" }.All(f => idleData.FindProperty(f).arraySize == frames),
                "The shop idle loop is missing per-frame states.");
            foreach (string field in new[] { "upperBody", "lids", "lidsHalf", "lidsClosed", "lamp", "flame", "glassGlow", "light" })
                Check(idleData.FindProperty(field).objectReferenceValue != null, "Shop idle field is unbound: " + field);
            var lamp = (RectTransform)idleData.FindProperty("lamp").objectReferenceValue;
            var flame = (UnityEngine.UI.Image)idleData.FindProperty("flame").objectReferenceValue;
            var flames = idleData.FindProperty("flameFrames");
            Check(lamp != null && flame != null && flame.transform.parent == lamp && Mathf.Approximately(lamp.anchoredPosition.y, 0)
                && flames.arraySize == 40 && Enumerable.Range(0, 40).All(i => flames.GetArrayElementAtIndex(i).objectReferenceValue != null)
                && flame.sprite == flames.GetArrayElementAtIndex(0).objectReferenceValue,
                "The lamp does not swing about its chain top with its 40-frame flame resting on frame 0.");
            var lids = (UnityEngine.UI.Image)idleData.FindProperty("lids").objectReferenceValue;
            var upper = (RectTransform)idleData.FindProperty("upperBody").objectReferenceValue;
            Check(lids != null && upper != null && lids.transform.parent == upper && !lids.enabled, "The blink lids do not ride on the breathing upper body.");
            var light = (CanvasGroup)idleData.FindProperty("light").objectReferenceValue;
            var glassGlow = (CanvasGroup)idleData.FindProperty("glassGlow").objectReferenceValue;
            Check(light != null && glassGlow != null && new[] { light, glassGlow }.All(g => !g.blocksRaycasts
                && g.GetComponent<UnityEngine.UI.Image>().material.shader.name == "Deepwater/UI Light"),
                "The lamp light and glass glow are not additive, non-blocking layers.");
            Check(light != null && lamp != null && light.transform.parent == lamp.parent && light.transform.GetSiblingIndex() > lamp.GetSiblingIndex()
                && glassGlow != null && glassGlow.transform.parent == lamp, "The lamp light is not in front of the lamp, or the glass glow does not ride on it.");
            Check(idleData.FindProperty("motes").arraySize > 0, "The shop has no dust motes.");
        }
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(FindObjectsInactive.Include);
        if (harbor != null)
            Check(harbor.Shop != null && !harbor.Shop.gameObject.activeSelf && harbor.Shop.transform.parent == null
                && PrefabUtility.GetCorrespondingObjectFromSource(harbor.Shop.gameObject) == prefab, "The comparison scene's Harbor is not bound to the shop.");
        return checks;
    }

    // ------------------------------------------------------------------------------------------------------------- live
    /// <summary>Runs in a fresh comparison Play session.</summary>
    [MenuItem("Fishing Cards/Validation/Tackle Shop (Live)")]
    public static void Begin()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter a fresh comparison Play session.");
        Result = "Running"; checks = 0;
        var owner = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>().Controller;
        Directory.CreateDirectory(Output); File.WriteAllText(Output + "LiveVerification.json", "{\"passed\":false,\"running\":true}");
        string key = owner.SetDebugSaveResetPending(true);
        bool hadSave = PlayerPrefs.HasKey(key); string save = hadSave ? PlayerPrefs.GetString(key) : null;
        bool hadMotion = PlayerPrefs.HasKey(MotionKey); int motion = PlayerPrefs.GetInt(MotionKey, 0);
        PlayerPrefs.SetInt(MotionKey, 0);
        Application.runInBackground = true;
        owner.StartCoroutine(Restoring(Guarded(Run()), () =>
        {
            if (hadSave) PlayerPrefs.SetString(key, save); else PlayerPrefs.DeleteKey(key);
            if (hadMotion) PlayerPrefs.SetInt(MotionKey, motion); else PlayerPrefs.DeleteKey(MotionKey);
            PlayerPrefs.Save();
        }));
    }

    private static IEnumerator Run()
    {
        var harbor = UnityEngine.Object.FindAnyObjectByType<JournalHarborFlow>(); var owner = harbor.Controller; var shop = harbor.Shop;
        // The shop is the first screen: open over the Harbor, before anything else, with the controller's wallet.
        Check(shop != null && shop.IsOpen && harbor.HubVisible && !owner.RunActive,
            "The shop is not the first screen of the Harbor.");
        var view = new SerializedObject(shop);
        Check(((TMPro.TMP_Text)view.FindProperty("goldLabel").objectReferenceValue).text == owner.TotalGold.ToString(), "The shop does not show the wallet.");
        yield return new WaitForSecondsRealtime(.3f); yield return new WaitForEndOfFrame(); Capture("FirstScreen");
        var catalog = owner.TackleShop.Catalog.Items;
        var pegs = view.FindProperty("pegs");
        TackleShopView.Peg Peg(int i) => ((TackleShopView.Peg[])typeof(TackleShopView).GetField("pegs", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shop))[i];
        var itemArt = (TackleShopView.ItemArt[])typeof(TackleShopView).GetField("itemArt", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shop);
        var board = (RectTransform)shop.transform.Find("1920x1080 Stage/Stock/Board");
        var layout = LoadLayout(); var six = LoadSix();
        var activeTab = (RectTransform)view.FindProperty("activeTab").objectReferenceValue;
        var marker = (RectTransform)view.FindProperty("selectedMarker").objectReferenceValue;
        var lightGroup = (RectTransform)view.FindProperty("selectionLight").objectReferenceValue;
        var sixLight = (RectTransform)view.FindProperty("sixLight").objectReferenceValue;
        var badge = (RectTransform)view.FindProperty("equippedBadge").objectReferenceValue;
        var tip = (RectTransform)view.FindProperty("tip").objectReferenceValue;
        var point = (RectTransform)view.FindProperty("tipPointer").objectReferenceValue;
        var paper = (RectTransform)tip.Find("Paper");
        var tipName = (TMPro.TMP_Text)view.FindProperty("tipName").objectReferenceValue;
        var tipPrice = (TMPro.TMP_Text)view.FindProperty("tipPrice").objectReferenceValue;
        var tipDescription = (TMPro.TMP_Text)view.FindProperty("tipDescription").objectReferenceValue;
        var tipCoin = (UnityEngine.UI.Image)view.FindProperty("tipCoin").objectReferenceValue;
        var priceGroup = (GameObject)view.FindProperty("actionPriceGroup").objectReferenceValue;
        string Plain(string text) => System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", "");
        // Every category hangs the catalogue's items in order with nothing selected and the active tab raised over it: the
        // hooks in one row exactly as the pack lays them out, six-item categories on the six-slot board.
        foreach (var slot in Enum.GetValues(typeof(EquipmentSlot)).Cast<EquipmentSlot>())
        {
            shop.ShowCategory(slot); yield return null;
            var expected = catalog.Where(i => i.Slot == slot).ToArray();
            bool sixSlots = expected.Length > 3;
            Check(shop.Category == slot && shop.SelectedItem == null && shop.ActionText == "CHOOSE A " + slot.ToString().ToUpperInvariant() && !shop.Action.interactable
                && !marker.gameObject.activeSelf && !lightGroup.gameObject.activeSelf && !sixLight.gameObject.activeSelf,
                "Opening " + slot + " did not start with nothing selected and the button idle.");
            Check(shop.SixSlots == sixSlots, slot + " is not on the " + (sixSlots ? "six-slot board" : "one-row board") + ".");
            float wantTab = sixSlots ? six.tabCenters[(int)slot] - six.activeTabCenter : layout.tabCenters[(int)slot] - layout.tabCenters[2];
            Check(Mathf.Approximately(activeTab.anchoredPosition.x, wantTab), "The active tab is not over " + slot + ".");
            // The header and footer sit where the open arrangement puts them.
            var header = sixSlots ? six.header.Concat(six.footer).ToArray() : layout.layers;
            Check(Near(BoardRect(board, (RectTransform)board.Find("Rail")), Box(header.First(l => l.sprite == "Tabs/rail").rect), .6f)
                && Near(BoardRect(board, (RectTransform)shop.Action.transform), Box(header.First(l => l.sprite == "Action/buy").rect), .6f)
                && Near(BoardRect(board, paper), Box(header.First(l => l.sprite == "Tooltip/paper").rect), .6f),
                slot + "'s rail, details paper or button is not where its arrangement puts it.");
            for (int i = 0; i < pegs.arraySize; i++)
            {
                var peg = Peg(i);
                Check(peg.button.gameObject.activeSelf == i < expected.Length, slot + " slot " + i + " shows the wrong item.");
                if (i >= expected.Length) continue;
                var entry = itemArt.Single(a => a.id == expected[i].Id);
                int row = i / 3, column = i % 3;
                var eye = BoardPoint(board, peg.art.rectTransform.position);
                var nail = sixSlots ? new Vector2(six.pegs[i].nail[0], six.pegs[i].nail[1]) : new Vector2(layout.slotCenters[column], 372);
                var wantEye = nail + entry.eye;
                float limit = sixSlots ? six.reachTwoRows : TackleShopSetup.ReachOneRow;
                float reach = peg.art.rectTransform.sizeDelta.y * peg.art.rectTransform.pivot.y;
                var head = BoardPoint(board, peg.nail.rectTransform.position);
                Check(peg.art.sprite == entry.sprite && peg.art.rectTransform.pivot == entry.pivot && (eye - wantEye).magnitude < .5f && reach <= limit + .01f
                    && Mathf.Abs(head.x - wantEye.x) < .5f && Mathf.Abs(head.y - (nail.y - 21)) < .5f,
                    expected[i].Id + " does not hang by its eye under its nail within its row.");
                if (!sixSlots)
                {
                    Check(!peg.status.gameObject.activeSelf && Mathf.Approximately(peg.swing.MaxAngle, 11), "A one-row slot shows a six-slot status or keeps the six-slot swing.");
                    continue;
                }
                // Six slots: the fixed hit area, the reel peg over a fixed stem, the item's shadow, the gentle swing tuning,
                // and the status for the item's state at its centre.
                var stem = BoardRect(board, peg.stem.rectTransform);
                Check(Near(BoardRect(board, (RectTransform)peg.button.transform), Box(six.pegs[i].hit), .6f)
                    && Near(stem, new Rect(nail.x - 10, nail.y + 2, 20, 32), .6f) && peg.nail.sprite.name == "reel-peg"
                    && Near(BoardRect(board, peg.nail.rectTransform), new Rect(nail.x - 21, nail.y - 21, 42, 44), .6f)
                    && peg.artShadow.effectDistance == new Vector2(6, -8) && Mathf.Approximately(peg.artShadow.effectColor.a, .63f)
                    && peg.swing.MaxAngle == six.motion.maxAngle && peg.swing.IdleDegrees == six.motion.idleDegrees && peg.swing.PopScale == six.motion.popScale,
                    expected[i].Id + "'s slot is not laid out and tuned as layout.six.json's.");
                var centre = BoardPoint(board, peg.status.position);
                bool equipped = owner.TackleShop.IsEquipped(expected[i].Id), owned = owner.TackleShop.Owns(expected[i].Id);
                Check(peg.status.gameObject.activeSelf && (centre - new Vector2(six.pegs[i].stateCenter[0], six.pegs[i].stateCenter[1])).magnitude < .5f
                    && peg.equipped.gameObject.activeSelf == equipped && peg.owned.activeSelf == (owned && !equipped) && peg.price.gameObject.activeSelf == !owned
                    && (owned || peg.priceAmount.text == expected[i].Price.ToString()) && !peg.selectLeft.gameObject.activeSelf,
                    expected[i].Id + "'s status does not show its price, OWNED or EQUIPPED under it.");
                if (!owned)
                {
                    // The coin and price are centred together as one unit.
                    var coin = BoardRect(board, peg.priceCoin); var digits = BoardRect(board, peg.priceAmount.rectTransform);
                    Check(Mathf.Abs((coin.xMin + digits.xMax) / 2 - centre.x) < .6f && Mathf.Abs(digits.xMin - coin.xMax - (TackleShopSetup.SixPart("amount").x - TackleShopSetup.SixPart("Money/slot-coin").xMax)) < .6f,
                        expected[i].Id + "'s price is not centred with its coin.");
                }
            }
            // The hooks hang exactly where the pack places them.
            if (slot == EquipmentSlot.Hook)
                foreach (var hook in layout.hooks)
                {
                    int index = Array.FindIndex(expected, e => e.Id == hook.id + "_hook");
                    // Its eye (the pivot, which the swing turns about) and its size fix its resting rectangle.
                    var art = Peg(index).art.rectTransform; var eye = BoardPoint(board, art.position);
                    Check(index >= 0 && (eye - new Vector2(hook.eyeCenter[0], hook.eyeCenter[1])).magnitude < .5f
                        && (art.sizeDelta - new Vector2(hook.bounds[2], hook.bounds[3])).magnitude < .01f,
                        "The " + hook.id + " hook is not where the pack places it.");
                }
            yield return new WaitForEndOfFrame(); Capture(slot + "s");
        }
        var reels = catalog.Where(i => i.Slot == EquipmentSlot.Reel).ToArray();
        Check(reels.Length == 6, "The Six Reel Update expects six reels.");
        var es = UnityEngine.EventSystems.EventSystem.current;
        var pointer = new UnityEngine.EventSystems.PointerEventData(es);

        // One row (hooks): selecting moves the marker and light under the item; hovering opens the tooltip pointing at it;
        // leaving closes it.
        shop.ShowCategory(EquipmentSlot.Hook);
        var hooks = catalog.Where(i => i.Slot == EquipmentSlot.Hook).ToArray();
        shop.Select(1);
        Check(lightGroup.gameObject.activeSelf && Mathf.Approximately(lightGroup.anchoredPosition.x, 0) && !sixLight.gameObject.activeSelf
            && (marker.gameObject.activeSelf || owner.TackleShop.IsEquipped(hooks[1].Id)), "Selecting a hook did not mark it with the one-row marker and light.");
        es.SetSelectedGameObject(null);
        Peg(2).feedback.OnPointerEnter(pointer); es.SetSelectedGameObject(Peg(2).button.gameObject, pointer); yield return null;
        Check(shop.InspectedItem?.Id == hooks[2].Id && tip.gameObject.activeSelf && point.gameObject.activeSelf && tipPrice.gameObject.activeSelf
            && Mathf.Abs(BoardPoint(board, point.position).x - (layout.slotCenters[2] + .5f)) < 1 && tipName.text == hooks[2].DisplayName.ToUpperInvariant(),
            "Hovering a hook does not open its tooltip pointing at it.");
        yield return new WaitForEndOfFrame(); Capture("HookInspected");
        Peg(2).feedback.OnPointerExit(pointer); es.SetSelectedGameObject(null); yield return null;
        Check(shop.InspectedItem == null && !tip.gameObject.activeSelf, "The one-row tooltip stays open after the pointer leaves.");

        // Six slots (reels): selecting an item pops it within its gentle swell and marks it with the triangles and the light
        // group; it buys nothing.
        shop.ShowCategory(EquipmentSlot.Reel);
        int gold = owner.TotalGold; var ownedBefore = catalog.Count(i => owner.TackleShop.Owns(i.Id));
        shop.Select(1);
        Check(Peg(1).swing.Popping, "Selecting an item did not pop it.");
        float swell = 1;
        for (float t = 0; t < .35f; t += Time.unscaledDeltaTime) { swell = Mathf.Max(swell, Peg(1).swing.Scale); yield return null; }
        yield return new WaitForSecondsRealtime(.1f);
        Check(swell > 1 && swell <= 1 + six.motion.popScale + .002f && Mathf.Approximately(Peg(1).swing.Scale, 1), "The reel's selection pop is not its gentle swell, or did not settle.");
        var lightAt = new Vector2(six.pegs[1].nail[0] - six.pegs[0].nail[0], -(six.pegs[1].nail[1] - six.pegs[0].nail[1]));
        Check(shop.SelectedItem.Id == reels[1].Id && owner.TotalGold == gold && catalog.Count(i => owner.TackleShop.Owns(i.Id)) == ownedBefore
            && sixLight.gameObject.activeSelf && (sixLight.anchoredPosition - lightAt).magnitude < .01f && !marker.gameObject.activeSelf && !lightGroup.gameObject.activeSelf
            && Peg(1).selectLeft.gameObject.activeSelf && Peg(1).selectRight.gameObject.activeSelf && !Peg(0).selectLeft.gameObject.activeSelf,
            "Selecting a reel bought something or did not mark it with the triangles and light group.");
        // The triangles point in at the status from just outside it.
        var status = BoardPoint(board, Peg(1).status.position);
        var leftMark = BoardRect(board, Peg(1).selectLeft); var rightMark = BoardRect(board, Peg(1).selectRight);
        Check(Mathf.Abs((leftMark.xMax + rightMark.xMin) / 2 - status.x) < .6f && Mathf.Abs(leftMark.y - (status.y + six.selection.offsetY)) < .6f
            && rightMark.xMin - leftMark.xMax >= six.statuses.owned.width - .5f, "The selection triangles do not frame the status.");
        Check(owner.TackleShop.Owns(reels[1].Id) || shop.ActionText == (owner.TotalGold >= reels[1].Price ? "BUY " + reels[1].DisplayName.ToUpperInvariant() : "NEED MORE GOLD"),
            "The purchase button does not name the selected reel.");
        // The details fall back to the selected item, in the fixed panel below both rows, without a pointer or a price.
        yield return null;
        Check(shop.InspectedItem == null && shop.DetailedItem?.Id == reels[1].Id && tip.gameObject.activeSelf && tipName.text == reels[1].DisplayName.ToUpperInvariant()
            && !point.gameObject.activeSelf && !tipPrice.gameObject.activeSelf && !tipCoin.gameObject.activeSelf && Near(BoardRect(board, paper), Box(six.footer[0].rect), .6f),
            "The six-slot details do not show the selected reel in the fixed panel.");
        // Inspecting another reel shows its details while the button stays on the selected one; the brush stays within the
        // reel's swing limit.
        es.SetSelectedGameObject(null);
        string buttonText = shop.ActionText;
        Peg(2).feedback.OnPointerEnter(pointer); Peg(2).swing.OnPointerEnter(pointer); es.SetSelectedGameObject(Peg(2).button.gameObject, pointer); yield return null;
        Check(shop.InspectedItem?.Id == reels[2].Id && shop.SelectedItem.Id == reels[1].Id && tipName.text == reels[2].DisplayName.ToUpperInvariant()
            && Plain(tipDescription.text) == reels[2].Description && Near(BoardRect(board, paper), Box(six.footer[0].rect), .6f) && shop.ActionText == buttonText,
            "Inspecting a reel moved the details or rebound the button.");
        float peak = 0;
        for (float t = 0; t < .5f; t += Time.unscaledDeltaTime) { peak = Mathf.Max(peak, Mathf.Abs(Peg(2).swing.SwingAngle)); yield return null; }
        Check(peak > .3f && peak <= six.motion.maxAngle + .001f, "Brushing a reel did not rock it within its swing limit (" + peak + ").");
        yield return new WaitForEndOfFrame(); Capture("Inspected");
        Peg(2).feedback.OnPointerExit(pointer); es.SetSelectedGameObject(null); yield return null;
        Check(shop.DetailedItem?.Id == reels[1].Id && tipName.text == reels[1].DisplayName.ToUpperInvariant(), "Leaving a reel does not fall back to the selected one.");
        // Keyboard navigation onto a reel inspects it; down from the first row reaches the second; Down from the second
        // row reaches the button.
        var keys = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.RightArrow)); InputSystem.Update();
        es.SetSelectedGameObject(Peg(0).button.gameObject);
        InputSystem.QueueStateEvent(keys, new KeyboardState()); InputSystem.Update(); yield return null;
        Check(Peg(0).feedback.NavigationFocused && shop.InspectedItem?.Id == reels[0].Id && tipName.text == reels[0].DisplayName.ToUpperInvariant(),
            "Keyboard navigation to a reel does not show its details.");
        Check(Peg(0).button.navigation.selectOnDown == Peg(3).button && Peg(3).button.navigation.selectOnUp == Peg(0).button
            && Peg(4).button.navigation.selectOnDown == shop.Action && Peg(5).button.navigation.selectOnLeft == Peg(4).button,
            "Controller navigation does not move through the two rows to the button.");
        es.SetSelectedGameObject(null); yield return null;
        Check(shop.DetailedItem?.Id == reels[1].Id, "The details do not return to the selected reel when focus leaves.");

        // An equipped reel: selecting it keeps the mint EQUIPPED status and frames it with the wider triangles.
        int equippedReel = Array.FindIndex(reels, r => owner.TackleShop.IsEquipped(r.Id));
        if (equippedReel >= 0)
        {
            shop.Select(equippedReel); yield return null;
            var peg = Peg(equippedReel);
            Check(shop.ActionText == "EQUIPPED" && !shop.Action.interactable && peg.equipped.gameObject.activeSelf && peg.selectLeft.gameObject.activeSelf
                && BoardRect(board, peg.selectRight).xMin - BoardRect(board, peg.selectLeft).xMax >= six.statuses.equipped.width - .5f && !priceGroup.activeSelf,
                "Selecting the equipped reel does not keep EQUIPPED framed by the triangles.");
            yield return new WaitForEndOfFrame(); Capture("EquippedSelected");
        }

        // Purchase the cheapest reel through the controller when affordable, then equip it: the status turns OWNED, then
        // EQUIPPED (faded in by the equip flourish), with the button following.
        var target = reels.Where(i => !owner.TackleShop.Owns(i.Id)).OrderBy(i => i.Price).FirstOrDefault();
        string purchase = "none available";
        var shopEffects = (ShopStockEffects)view.FindProperty("effects").objectReferenceValue;
        if (target != null && owner.TotalGold >= target.Price)
        {
            int index = Array.IndexOf(reels, target);
            shop.Select(index);
            string name = target.DisplayName.ToUpperInvariant();
            Check(shop.Action.interactable && shop.ActionText == "BUY " + name && priceGroup.activeSelf
                && ((TMPro.TMP_Text)view.FindProperty("actionPrice").objectReferenceValue).text == target.Price.ToString(), "An affordable reel does not offer BUY with its price.");
            var captionRect = BoardRect(board, ((TMPro.TMP_Text)view.FindProperty("actionLabel").objectReferenceValue).rectTransform);
            Check(Near(captionRect, Box(six.textRects.buttonPriced), .6f), "The priced caption is not at buttonPriced.");
            yield return new WaitForEndOfFrame(); Capture("BuySelected");
            int before = owner.TotalGold;
            shop.Action.onClick.Invoke();
            Check(shopEffects.ActiveCount > 0, "Buying did not play the purchase flourish.");
            Check(owner.TackleShop.Owns(target.Id) && owner.TotalGold == before - target.Price && shop.ActionText == "EQUIP " + name && !priceGroup.activeSelf
                && Peg(index).owned.activeSelf && !Peg(index).price.gameObject.activeSelf && Peg(index).selectLeft.gameObject.activeSelf,
                "Purchasing did not spend Gold, turn the status OWNED and offer EQUIP without a price.");
            Check(Near(BoardRect(board, ((TMPro.TMP_Text)view.FindProperty("actionLabel").objectReferenceValue).rectTransform), Box(six.textRects.buttonAlone), .6f),
                "The unpriced caption is not at buttonAlone.");
            var goldText = (TMPro.TMP_Text)view.FindProperty("goldLabel").objectReferenceValue;
            yield return new WaitForSecondsRealtime(view.FindProperty("goldRollSeconds").floatValue + .15f);
            Check(goldText.text == owner.TotalGold.ToString(), "The Gold count did not settle on the balance after a purchase.");
            yield return new WaitForSecondsRealtime(1.2f);
            Check(shopEffects.ActiveCount == 0, "The purchase flourish did not finish.");
            shop.Action.onClick.Invoke();
            Check(owner.TackleShop.IsEquipped(target.Id) && shop.ActionText == "EQUIPPED" && !shop.Action.interactable && Peg(index).equipped.gameObject.activeSelf
                && !Peg(index).owned.activeSelf && !badge.gameObject.activeSelf && shopEffects.Fading && Peg(index).equipped.alpha < 1,
                "Equipping did not turn the status EQUIPPED with the equip flourish (and never the one-row cloth).");
            Check(Enumerable.Range(0, reels.Length).Count(i => Peg(i).equipped.gameObject.activeSelf) == 1, "More than one reel shows EQUIPPED.");
            yield return new WaitForSecondsRealtime(.6f);
            Check(Mathf.Approximately(Peg(index).equipped.alpha, 1) && !shopEffects.Fading, "The EQUIPPED status did not settle fully shown.");
            yield return new WaitForEndOfFrame(); Capture("Equipped");
            purchase = "bought and equipped " + target.Id;
        }
        // Insufficient Gold: buy the cheapest reels until one is out of reach; its button reports the shortfall, stays
        // disabled, buys nothing, and its status keeps the price.
        string shortfall = "not reached";
        for (int guard = 0; guard < reels.Length; guard++)
        {
            var next = reels.Where(i => !owner.TackleShop.Owns(i.Id)).OrderBy(i => i.Price).FirstOrDefault();
            if (next == null) break;
            int index = Array.IndexOf(reels, next);
            shop.Select(index); yield return null;
            if (owner.TotalGold >= next.Price) { shop.Action.onClick.Invoke(); yield return null; continue; }
            Check(!shop.Action.interactable && shop.ActionText == "NEED MORE GOLD" && Peg(index).price.gameObject.activeSelf && Peg(index).priceAmount.text == next.Price.ToString(),
                "An unaffordable reel is not reported with its price kept.");
            int goldNow = owner.TotalGold; shop.Action.onClick.Invoke(); yield return null;
            Check(!owner.TackleShop.Owns(next.Id) && owner.TotalGold == goldNow, "An unaffordable reel was bought.");
            yield return new WaitForEndOfFrame(); Capture("NeedMoreGold");
            shortfall = "short of Gold for " + next.Id;
            break;
        }

        // Reduced motion: selecting and brushing leave the reels hanging still, and the EQUIPPED status shows at once.
        PlayerPrefs.SetInt(MotionKey, 1);
        shop.ShowCategory(EquipmentSlot.Hook); shop.ShowCategory(EquipmentSlot.Reel);
        shop.Select(3); Peg(4).swing.OnPointerEnter(pointer); Peg(4).swing.Kick(200);
        // Long enough for the purchases' flourishes above to finish too.
        yield return new WaitForSecondsRealtime(1.5f);
        Check(!Peg(3).swing.Popping && Mathf.Approximately(Peg(3).swing.Scale, 1) && Peg(4).swing.Angle == 0 && Enumerable.Range(0, reels.Length).All(i => Peg(i).swing.Angle == 0),
            "With reduced motion a reel still pops, sways or swings.");
        int ownedUnequipped = Array.FindIndex(reels, r => owner.TackleShop.Owns(r.Id) && !owner.TackleShop.IsEquipped(r.Id));
        if (ownedUnequipped >= 0)
        {
            shop.Select(ownedUnequipped); shop.Action.onClick.Invoke(); yield return null;
            Check(Peg(ownedUnequipped).equipped.gameObject.activeSelf && Mathf.Approximately(Peg(ownedUnequipped).equipped.alpha, 1) && shopEffects.ActiveCount == 0,
                "With reduced motion, equipping still fades the status or plays the flourish.");
        }
        PlayerPrefs.SetInt(MotionKey, 0);

        // Each item's motion is its own: switching category hangs still items, never the swing of the one that hung there.
        shop.ShowCategory(EquipmentSlot.Reel); Peg(1).swing.Kick(120); yield return new WaitForSecondsRealtime(.1f);
        shop.ShowCategory(EquipmentSlot.Hook);
        Check(Enumerable.Range(0, pegs.arraySize).All(i => Peg(i).swing.SwingAngle == 0) && Mathf.Approximately(Peg(0).swing.MaxAngle, 11),
            "Switching category carried an item's swing over, or kept the six-slot tuning on the hooks.");
        shop.ShowCategory(EquipmentSlot.Reel);
        yield return new WaitForEndOfFrame(); Capture("Reels");
        // Space opens the Black Market over the shop; pressing it again stacks nothing.
        var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        yield return Press(keyboard, Key.Space);
        Check(harbor.BlackMarket.IsOpen && shop.IsOpen && !owner.RunActive, "Space did not open the Black Market.");
        yield return Press(keyboard, Key.Space);
        Check(harbor.BlackMarket.IsOpen && !owner.RunActive, "A second Space stacked another step.");
        yield return new WaitForEndOfFrame(); Capture("BlackMarket");
        // Back returns to the shop; the shop's prompt opens the Black Market again.
        ((UnityEngine.UI.Button)new SerializedObject(harbor.BlackMarket).FindProperty("back").objectReferenceValue).onClick.Invoke(); yield return null;
        Check(!harbor.BlackMarket.IsOpen && shop.IsOpen, "Backing out of the Black Market did not return to the shop.");
        ((UnityEngine.UI.Button)view.FindProperty("setOut").objectReferenceValue).onClick.Invoke(); yield return null;
        Check(harbor.BlackMarket.IsOpen, "The Set Out prompt did not open the Black Market.");
        // Setting sail closes the shop and opens the first biome's map.
        BlackMarketChecks.SetSailThroughMarket(); yield return null;
        Check(owner.RunActive && !shop.IsOpen && !harbor.HubVisible && owner.AwaitingRouteChoice, "Setting sail did not close the shop and open the map.");
        Check(Enumerable.Range(0, pegs.arraySize).All(i => Peg(i).swing.Angle == 0), "A hidden shop left an item swung.");
        Result = "PASSED " + checks + " checks"; File.WriteAllText(Output + "LiveVerification.json",
            "{\"passed\":true,\"checks\":" + checks + ",\"purchase\":\"" + purchase + "\",\"shortfall\":\"" + shortfall + "\",\"timeUtc\":\"" + DateTime.UtcNow.ToString("o") + "\"}");
        Debug.Log("Tackle Shop live check " + Result + " (" + purchase + "; " + shortfall + ")");
    }

    /// <summary>Presses and releases a key through the Input System, a frame apart, as a player would.</summary>
    private static IEnumerator Press(Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
    }

    private static void Capture(string name)
    {
        var shot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Output + name + ".png", shot.EncodeToPNG()); UnityEngine.Object.Destroy(shot);
    }

    /// <summary>Runs the check, then restores the progression save whether it passed or failed.</summary>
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
                Debug.LogError("Tackle Shop check failed: " + inner); yield break;
            }
            if (current is IEnumerator nested) stack.Push(nested); else yield return current;
        }
    }

#pragma warning disable 0649
    [Serializable] private sealed class Layout { public float[] tabCenters, slotCenters; public Layer[] layers; public Hook[] hooks; }
    [Serializable] private sealed class Layer { public string sprite; public float[] rect, shadow; }
    [Serializable] private sealed class Hook { public string id; public float[] eyeCenter, bounds; }
    [Serializable] private sealed class SixLayout
    {
        public float[] tabCenters, slotCenters;
        public float activeTabCenter, nailRow, rowPitch, reachTwoRows, slotTopAboveNail, slotHeight;
        public SixPeg[] pegs; public SixMotion motion; public SixStatuses statuses; public SixSelection selection; public SixText textRects;
        public Layer[] header, footer, pricedAction;
    }
    [Serializable] private sealed class SixPeg { public string id; public float[] nail, eye, stateCenter, hit; }
    [Serializable] private sealed class SixMotion { public float maxAngle, idleDegrees, popScale; }
    [Serializable] private sealed class SixStatuses { public SixStatus owned, equipped, price; }
    [Serializable] private sealed class SixStatus { public float width; }
    [Serializable] private sealed class SixSelection { public float[] size; public float gap, offsetY; }
    [Serializable] private sealed class SixText { public float[] balance, name, description, buttonAlone, buttonPriced, buttonAmount; }
    /// <summary>A view placement as serialized (both arrangements' rectangles and shadows).</summary>
    private sealed class Placed { public Vector2 sixPosition, sixSize; public Vector3 sixShadow; public UnityEngine.UI.Shadow shadow; }
#pragma warning restore 0649

    private static Layout LoadLayout() => JsonUtility.FromJson<Layout>(AssetDatabase.LoadAssetAtPath<TextAsset>(TackleShopSetup.BoardRoot + "layout.json").text);
    private static SixLayout LoadSix() => JsonUtility.FromJson<SixLayout>(AssetDatabase.LoadAssetAtPath<TextAsset>(TackleShopSetup.SixLayoutPath).text);
    private static Rect Box(float[] r) => new Rect(r[0], r[1], r[2], r[3]);
    private static bool Near(Rect a, Rect b, float tolerance = .01f) =>
        Mathf.Abs(a.x - b.x) <= tolerance && Mathf.Abs(a.y - b.y) <= tolerance && Mathf.Abs(a.width - b.width) <= tolerance && Mathf.Abs(a.height - b.height) <= tolerance;
    private static float[] Floats(SerializedProperty arrangement, string field)
    {
        var array = arrangement.FindPropertyRelative(field);
        return Enumerable.Range(0, array.arraySize).Select(i => array.GetArrayElementAtIndex(i).floatValue).ToArray();
    }

    /// <summary>The view's six-slot placements by rectangle.</summary>
    private static Dictionary<RectTransform, Placed> Placements(SerializedObject view)
    {
        var list = view.FindProperty("placements"); var placed = new Dictionary<RectTransform, Placed>();
        for (int i = 0; i < list.arraySize; i++)
        {
            var entry = list.GetArrayElementAtIndex(i);
            var rect = (RectTransform)entry.FindPropertyRelative("rect").objectReferenceValue;
            if (rect == null) continue;
            placed[rect] = new Placed
            {
                sixPosition = entry.FindPropertyRelative("sixPosition").vector2Value, sixSize = entry.FindPropertyRelative("sixSize").vector2Value,
                sixShadow = entry.FindPropertyRelative("sixShadow").vector3Value, shadow = (UnityEngine.UI.Shadow)entry.FindPropertyRelative("shadow").objectReferenceValue,
            };
        }
        return placed;
    }

    /// <summary>A world point in board pixels from the board's top left (y down).</summary>
    private static Vector2 BoardPoint(RectTransform board, Vector3 world)
    {
        var local = board.InverseTransformPoint(world);
        return new Vector2(local.x, -local.y);
    }

    /// <summary>
    /// A rectangle's bounds in board pixels from the board's top left (y down), from the authored layout alone (a prefab asset
    /// is never laid out): every rectangle from it up to the board is anchored to its parent's top left.
    /// </summary>
    private static Rect LaidOutRect(RectTransform board, RectTransform rect) => SixRect(board, rect, null);

    /// <summary>As LaidOutRect, with each rectangle the six-slot placements move taken at its six-slot place.</summary>
    private static Rect SixRect(RectTransform board, RectTransform rect, Dictionary<RectTransform, Placed> placed)
    {
        Placed own = null;
        var size = placed != null && placed.TryGetValue(rect, out own) ? own.sixSize : rect.sizeDelta; var corner = Vector2.zero;
        for (var r = rect; r != null && r != board; r = r.parent as RectTransform)
        {
            if (r.anchorMin != new Vector2(0, 1) || r.anchorMax != new Vector2(0, 1)) return new Rect(float.NaN, float.NaN, 0, 0);
            Placed at = null; bool moved = placed != null && placed.TryGetValue(r, out at);
            var position = moved ? at.sixPosition : r.anchoredPosition; var extent = moved ? at.sixSize : r.sizeDelta;
            corner += position + new Vector2(-r.pivot.x * extent.x, (1 - r.pivot.y) * extent.y);
        }
        return new Rect(corner.x, -corner.y, size.x, size.y);
    }

    /// <summary>A rectangle's bounds in board pixels from the board's top left (y down).</summary>
    private static Rect BoardRect(RectTransform board, RectTransform rect)
    {
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        var a = BoardPoint(board, corners[1]); var b = BoardPoint(board, corners[3]);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    private static void Check(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); checks++; }
}
