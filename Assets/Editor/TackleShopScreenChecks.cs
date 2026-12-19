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
/// out from the Hanging Shop Pack's layout.json), its art imports, bindings, keeper animation data and the comparison scene's
/// Harbor binding. Live (fresh comparison Play session): the shop opens first, renders the controller's catalogue and
/// wallet, hangs each category's items by their eyes on the nails (the hooks exactly where the pack places them, six-item
/// categories in two rows), moves the active tab, EQUIPPED cloth, selected marker and light, opens the tooltip on hover or
/// keyboard navigation (never on a click alone) pointing at the item, purchases or reports the shortfall, opens the Black
/// Market on Space without stacking steps, returns to the shop on Back and closes when the expedition starts. The
/// progression save is backed up first and restored afterwards, so the check never changes the player's save.
/// </summary>
public static class TackleShopScreenChecks
{
    public const string Output = "Docs/Validation/FishingShop/";
    public static string Result { get; private set; } = "Not run";
    private static int checks;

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
                     "tip", "tipPointer", "tipName", "tipPrice", "tipDescription", "tipCoin", "action", "setOut", "actionFace", "actionLabel",
                     "actionPrice", "actionPriceGroup", "effects" })
            Check(view.FindProperty(field).objectReferenceValue != null, "Shop field is unbound: " + field);
        // The board: the pack's 1060 x 1484 board scaled uniformly onto its place beside the walrus.
        var board = prefab.transform.Find("1920x1080 Stage/Stock/Board") as RectTransform;
        Check(board != null && board.sizeDelta == TackleShopSetup.BoardSize && Mathf.Approximately(board.localScale.x, board.localScale.y)
            && Mathf.Abs(board.localScale.x * TackleShopSetup.BoardSize.x - TackleShopSetup.BoardOnStage.width) < .01f
            && board.anchoredPosition == new Vector2(TackleShopSetup.BoardOnStage.x, -TackleShopSetup.BoardOnStage.y),
            "The shop board is not the pack's board scaled uniformly onto its place beside the walrus.");
        // Every fixed layer of layout.json is drawn at its rectangle, with its shadow and 9-slicing; sample text and the
        // optional cursor are not drawn, and the hooks and nails hang from the slots instead.
        var layout = JsonUtility.FromJson<Layout>(AssetDatabase.LoadAssetAtPath<TextAsset>(TackleShopSetup.BoardRoot + "layout.json").text);
        var images = board.GetComponentsInChildren<UnityEngine.UI.Image>(true);
        Check(!images.Any(i => i.sprite != null && (i.sprite.name.StartsWith("cursor") || AssetDatabase.GetAssetPath(i.sprite).Contains("Sample Text"))),
            "The board draws the pack's sample text or cursor.");
        var used = new HashSet<UnityEngine.UI.Image>();
        foreach (var layer in layout.layers)
        {
            if (layer.sprite.StartsWith("Sample Text/") || layer.sprite.StartsWith("Pointer/") || layer.sprite.StartsWith("Hooks/") || layer.sprite.StartsWith("Hardware/")) continue;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(TackleShopSetup.BoardRoot + layer.sprite + ".png");
            var expected = new Rect(layer.rect[0], layer.rect[1], layer.rect[2], layer.rect[3]);
            var match = images.FirstOrDefault(i => !used.Contains(i) && i.sprite == sprite && (LaidOutRect(board, i.rectTransform).position - expected.position).sqrMagnitude < .01f
                && (LaidOutRect(board, i.rectTransform).size - expected.size).sqrMagnitude < .01f);
            Check(match != null, "layout.json's " + layer.sprite + " is not drawn at " + expected);
            if (match == null) continue;
            used.Add(match);
            var shadow = match.GetComponent<UnityEngine.UI.Shadow>();
            Check(layer.shadow == null || layer.shadow.Length < 3 ? shadow == null
                : shadow != null && shadow.effectDistance == new Vector2(layer.shadow[0], -layer.shadow[1]) && Mathf.Approximately(shadow.effectColor.a, layer.shadow[2]),
                layer.sprite + " does not cast the layout's shadow.");
            Check((match.type == UnityEngine.UI.Image.Type.Sliced) == (TackleShopSetup.BoardBorder(TackleShopSetup.BoardRoot + layer.sprite + ".png") != Vector4.zero),
                layer.sprite + " is not 9-sliced exactly when the pack gives it a border.");
            Check(!match.raycastTarget, layer.sprite + " catches the pointer.");
        }
        var selectionLight = (RectTransform)view.FindProperty("selectionLight").objectReferenceValue;
        Check(selectionLight.GetComponentInChildren<UnityEngine.UI.Image>(true).material.shader.name == "Deepwater/UI Light" && !selectionLight.gameObject.activeSelf,
            "The selection light is not additive or shows before anything is selected.");
        var badge = (RectTransform)view.FindProperty("equippedBadge").objectReferenceValue;
        var tip = (RectTransform)view.FindProperty("tip").objectReferenceValue;
        foreach (var group in new[] { badge, tip })
            Check(!group.gameObject.activeSelf && group.GetComponent<CanvasGroup>() is var g && g != null && !g.blocksRaycasts, group.name + " shows by default or blocks the pointer.");
        Check(!((RectTransform)view.FindProperty("selectedMarker").objectReferenceValue).gameObject.activeSelf, "The selected marker shows before anything is selected.");
        var pegs = view.FindProperty("pegs");
        Check(view.FindProperty("tabs").arraySize == 3 && pegs.arraySize == 6 && view.FindProperty("slotCenters").arraySize == 3,
            "The board needs three category tabs and two rows of three slots.");
        for (int i = 0; i < pegs.arraySize; i++)
        {
            var peg = pegs.GetArrayElementAtIndex(i);
            Check(new[] { "button", "feedback", "swing", "art", "stem", "nail" }.All(f => peg.FindPropertyRelative(f).objectReferenceValue != null),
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
                "Slot " + i + " draws its own focus frame (the tooltip marks focus) or moves its item on a press.");
        }
        var effects = (ShopStockEffects)view.FindProperty("effects").objectReferenceValue;
        var pool = effects != null ? new SerializedObject(effects).FindProperty("pool") : null;
        Check(effects != null && pool.arraySize > 0 && effects.transform.GetSiblingIndex() == effects.transform.parent.childCount - 1
            && Enumerable.Range(0, pool.arraySize).All(i => pool.GetArrayElementAtIndex(i).objectReferenceValue is UnityEngine.UI.Image img && !img.enabled && !img.raycastTarget),
            "The purchase/equip flourish layer is missing, not on top, or its particles are visible or catch the pointer.");
        // Every catalogue item hangs from stock.json; the hooks use the pack's own cutouts.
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
                found = sprite != null && size.x > 0 && size.y > 0 && pivot.x > 0 && pivot.x < 1 && pivot.y > 0 && pivot.y < 1
                    && (item.Slot != EquipmentSlot.Hook || AssetDatabase.GetAssetPath(sprite).StartsWith(TackleShopSetup.BoardRoot + "Hooks/"));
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
                && importer.textureCompression == TextureImporterCompression.Uncompressed && importer.spriteBorder == TackleShopSetup.BoardBorder(path),
                "Shop art is imported with the wrong filtering, compression or border: " + file);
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
        Application.runInBackground = true;
        owner.StartCoroutine(Restoring(Guarded(Run()), () =>
        {
            if (hadSave) PlayerPrefs.SetString(key, save); else PlayerPrefs.DeleteKey(key);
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
        // Categories hang the catalogue's items in order, by their eyes under the nails, with nothing selected yet and the
        // active tab raised over the open category.
        var catalog = owner.TackleShop.Catalog.Items;
        var pegs = view.FindProperty("pegs");
        TackleShopView.Peg Peg(int i) => ((TackleShopView.Peg[])typeof(TackleShopView).GetField("pegs", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shop))[i];
        var itemArt = (TackleShopView.ItemArt[])typeof(TackleShopView).GetField("itemArt", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shop);
        var board = (RectTransform)shop.transform.Find("1920x1080 Stage/Stock/Board");
        var layout = JsonUtility.FromJson<Layout>(AssetDatabase.LoadAssetAtPath<TextAsset>(TackleShopSetup.BoardRoot + "layout.json").text);
        var activeTab = (RectTransform)view.FindProperty("activeTab").objectReferenceValue;
        foreach (var slot in Enum.GetValues(typeof(EquipmentSlot)).Cast<EquipmentSlot>())
        {
            shop.ShowCategory(slot);
            var expected = catalog.Where(i => i.Slot == slot).ToArray();
            Check(shop.Category == slot && shop.SelectedItem == null && shop.ActionText == "CHOOSE A " + slot.ToString().ToUpperInvariant() && !shop.Action.interactable
                && !((RectTransform)view.FindProperty("selectedMarker").objectReferenceValue).gameObject.activeSelf
                && !((RectTransform)view.FindProperty("selectionLight").objectReferenceValue).gameObject.activeSelf,
                "Opening " + slot + " did not start with nothing selected and the button idle.");
            Check(Mathf.Approximately(activeTab.anchoredPosition.x, layout.tabCenters[(int)slot] - layout.tabCenters[2]), "The active tab is not over " + slot + ".");
            Check(shop.TwoRows == expected.Length > 3, slot + " does not hang in " + (expected.Length > 3 ? "two rows" : "one row") + ".");
            for (int i = 0; i < pegs.arraySize; i++)
            {
                var peg = Peg(i);
                Check(peg.button.gameObject.activeSelf == i < expected.Length, slot + " slot " + i + " shows the wrong item.");
                if (i >= expected.Length) continue;
                var entry = itemArt.Single(a => a.id == expected[i].Id);
                int row = i / 3;
                var eye = BoardPoint(board, peg.art.rectTransform.position);
                var wantEye = new Vector2(layout.slotCenters[i % 3] + entry.eye.x, 372 + row * TackleShopSetup.RowPitch + entry.eye.y);
                float limit = shop.TwoRows ? TackleShopSetup.ReachTwoRows : TackleShopSetup.ReachOneRow;
                float reach = peg.art.rectTransform.sizeDelta.y * peg.art.rectTransform.pivot.y;
                var head = BoardPoint(board, peg.nail.rectTransform.position);
                Check(peg.art.sprite == entry.sprite && peg.art.rectTransform.pivot == entry.pivot && (eye - wantEye).magnitude < .5f && reach <= limit + .01f
                    && Mathf.Abs(head.x - wantEye.x) < .5f && Mathf.Abs(head.y - (351 + row * TackleShopSetup.RowPitch)) < .5f,
                    expected[i].Id + " does not hang by its eye under its nail within its row.");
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
        }
        // Selecting an item changes only the selection: it pops, the marker and light move under it, the button offers to buy it.
        shop.ShowCategory(EquipmentSlot.Reel);
        int gold = owner.TotalGold; var ownedBefore = catalog.Count(i => owner.TackleShop.Owns(i.Id));
        shop.Select(1);
        Check(LandingScoreRush.ReducedMotionPreferred || Peg(1).swing.Popping, "Selecting an item did not pop it.");
        yield return new WaitForSecondsRealtime(.4f); yield return null;
        Check(Mathf.Approximately(Peg(1).swing.Scale, 1), "The selection pop did not settle back to rest.");
        var reels = catalog.Where(i => i.Slot == EquipmentSlot.Reel).ToArray();
        var marker = (RectTransform)view.FindProperty("selectedMarker").objectReferenceValue;
        var lightGroup = (RectTransform)view.FindProperty("selectionLight").objectReferenceValue;
        Check(shop.SelectedItem.Id == reels[1].Id && owner.TotalGold == gold && catalog.Count(i => owner.TackleShop.Owns(i.Id)) == ownedBefore
            && lightGroup.gameObject.activeSelf && Mathf.Approximately(lightGroup.anchoredPosition.x, 0)
            && (marker.gameObject.activeSelf || owner.TackleShop.IsEquipped(reels[1].Id)),
            "Selecting an item bought something or did not mark it.");
        bool reelOwned = owner.TackleShop.Owns(reels[1].Id);
        Check(reelOwned || shop.ActionText == (owner.TotalGold >= reels[1].Price ? "BUY " + reels[1].DisplayName.ToUpperInvariant() : "NEED MORE GOLD"),
            "The purchase button does not name the selected item.");
        // Hovering an item opens its tooltip (its name, price and ability), its pointer at the item; leaving closes it.
        var es = UnityEngine.EventSystems.EventSystem.current;
        var pointer = new UnityEngine.EventSystems.PointerEventData(es);
        var tip = (RectTransform)view.FindProperty("tip").objectReferenceValue;
        var point = (RectTransform)view.FindProperty("tipPointer").objectReferenceValue;
        es.SetSelectedGameObject(null);
        Peg(2).feedback.OnPointerEnter(pointer); Peg(2).swing.OnPointerEnter(pointer); es.SetSelectedGameObject(Peg(2).button.gameObject, pointer); yield return null;
        float pointX = BoardPoint(board, point.position).x;
        Check(shop.InspectedItem?.Id == reels[2].Id && tip.gameObject.activeSelf
            && ((TMPro.TMP_Text)view.FindProperty("tipName").objectReferenceValue).text == reels[2].DisplayName.ToUpperInvariant()
            && System.Text.RegularExpressions.Regex.Replace(((TMPro.TMP_Text)view.FindProperty("tipDescription").objectReferenceValue).text, "<.*?>", "") == reels[2].Description
            && Mathf.Abs(pointX - (layout.slotCenters[2] + .5f)) < 1 && point.localScale.y > 0, "Hovering an item does not open its tooltip pointing at it.");
        // The brushed item rocks on its nail, then settles back to the draught's faint sway.
        yield return new WaitForSecondsRealtime(.15f);
        Check(LandingScoreRush.ReducedMotionPreferred || Mathf.Abs(Peg(2).swing.SwingAngle) > 1, "Brushing an item did not set it swinging.");
        yield return new WaitForEndOfFrame(); Capture("Inspected");
        Peg(2).feedback.OnPointerExit(pointer); yield return null;
        Check(shop.InspectedItem == null && !tip.gameObject.activeSelf, "The tooltip stays open after the pointer leaves.");
        es.SetSelectedGameObject(null);
        // Keyboard navigation onto an item opens its tooltip.
        var keys = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.RightArrow)); InputSystem.Update();
        es.SetSelectedGameObject(Peg(0).button.gameObject);
        InputSystem.QueueStateEvent(keys, new KeyboardState()); InputSystem.Update(); yield return null;
        Check(Peg(0).feedback.NavigationFocused && shop.InspectedItem?.Id == reels[0].Id && tip.gameObject.activeSelf,
            "Keyboard navigation to an item does not open its tooltip.");
        Check(reels.Length <= 3 || Peg(0).button.navigation.selectOnDown == Peg(3).button, "Down from the first row does not reach the second.");
        es.SetSelectedGameObject(null); yield return null;
        Check(!tip.gameObject.activeSelf, "The tooltip stays open after focus leaves.");
        // A second-row item's tooltip opens above it, pointing down at it, clear of the purchase button.
        if (reels.Length > 3)
        {
            Peg(4).feedback.OnPointerEnter(pointer); yield return null;
            var paper = tip.Find("Paper") as RectTransform;
            var paperRect = BoardRect(board, paper);
            var button = BoardRect(board, (RectTransform)shop.Action.transform);
            var headY = BoardPoint(board, Peg(4).nail.rectTransform.position).y;
            Check(shop.InspectedItem?.Id == reels[4].Id && tip.gameObject.activeSelf && point.localScale.y < 0 && paperRect.yMax < button.y
                && paperRect.yMax < headY && Mathf.Abs(BoardPoint(board, point.position).x - (layout.slotCenters[1] + .5f)) < 1,
                "A second-row item's tooltip does not open above it, pointing down, clear of the purchase button.");
            yield return new WaitForEndOfFrame(); Capture("SecondRow");
            Peg(4).feedback.OnPointerExit(pointer); yield return null;
        }
        // Each item's motion is its own: switching category hangs still items, never the swing of the one that hung there.
        Peg(1).swing.Kick(120); yield return new WaitForSecondsRealtime(.1f);
        shop.ShowCategory(EquipmentSlot.Hook);
        Check(Enumerable.Range(0, pegs.arraySize).All(i => Peg(i).swing.SwingAngle == 0), "Switching category carried an item's swing over to another item.");
        yield return new WaitForEndOfFrame(); Capture("Hooks");
        shop.ShowCategory(EquipmentSlot.Reel);
        yield return new WaitForEndOfFrame(); Capture("Reels");
        // Purchase through the controller when affordable; otherwise the button reports the shortfall and stays disabled.
        var target = catalog.Where(i => !owner.TackleShop.Owns(i.Id)).OrderBy(i => i.Price).FirstOrDefault();
        string purchase = "none available";
        var badge = (RectTransform)view.FindProperty("equippedBadge").objectReferenceValue;
        var badgeGroup = (CanvasGroup)view.FindProperty("equippedBadgeGroup").objectReferenceValue;
        if (target != null)
        {
            var sameSlot = catalog.Where(i => i.Slot == target.Slot).ToList();
            int targetPeg = sameSlot.FindIndex(i => i.Id == target.Id);
            shop.ShowCategory(target.Slot); shop.Select(targetPeg);
            string name = target.DisplayName.ToUpperInvariant();
            if (owner.TotalGold >= target.Price)
            {
                var priceGroup = (GameObject)view.FindProperty("actionPriceGroup").objectReferenceValue;
                Check(shop.Action.interactable && shop.ActionText == "BUY " + name && priceGroup.activeSelf
                    && ((TMPro.TMP_Text)view.FindProperty("actionPrice").objectReferenceValue).text == target.Price.ToString(), "An affordable item does not offer BUY with its price.");
                var shopEffects = (ShopStockEffects)view.FindProperty("effects").objectReferenceValue;
                Check(Peg(targetPeg).art.color == Color.white, "An unowned item does not hang in its own colours.");
                shop.Action.onClick.Invoke();
                Check(LandingScoreRush.ReducedMotionPreferred || shopEffects.ActiveCount > 0, "Buying did not play the purchase flourish.");
                yield return new WaitForSecondsRealtime(.12f); yield return new WaitForEndOfFrame(); Capture("Bought");
                Check(owner.TackleShop.Owns(target.Id) && owner.TotalGold == gold - target.Price && shop.ActionText == "EQUIP " + name && !priceGroup.activeSelf,
                    "Purchasing did not spend Gold and offer EQUIP without a price.");
                var goldText = (TMPro.TMP_Text)view.FindProperty("goldLabel").objectReferenceValue;
                yield return new WaitForSecondsRealtime(view.FindProperty("goldRollSeconds").floatValue + .15f);
                Check(goldText.text == owner.TotalGold.ToString(), "The Gold count did not settle on the balance after a purchase.");
                yield return new WaitForSecondsRealtime(1.2f);
                Check(shopEffects.ActiveCount == 0, "The purchase flourish did not finish.");
                shop.Action.onClick.Invoke();
                Check(owner.TackleShop.IsEquipped(target.Id) && shop.ActionText == "EQUIPPED" && !shop.Action.interactable, "Equipping did not mark the item EQUIPPED.");
                // Equipping moves the cloth under the item (the marker hides there; the light stays) and plays the equip flourish.
                var wantBadge = new Vector2(layout.slotCenters[targetPeg % 3] - layout.slotCenters[0], 0);
                int row = targetPeg / 3; bool two = sameSlot.Count > 3;
                wantBadge.y = -(two ? row * TackleShopSetup.RowPitch - TackleShopSetup.TwoRowRise : 0);
                Check(badge.gameObject.activeSelf && (badge.anchoredPosition - wantBadge).magnitude < .01f && !marker.gameObject.activeSelf && lightGroup.gameObject.activeSelf
                    && (LandingScoreRush.ReducedMotionPreferred || shopEffects.ActiveCount > 0 && shopEffects.Fading),
                    "Equipping did not move the EQUIPPED cloth under the item or play the equip flourish.");
                yield return new WaitForSecondsRealtime(.6f);
                Check(Mathf.Approximately(badgeGroup.alpha, 1) && !shopEffects.Fading, "The EQUIPPED cloth did not settle fully shown.");
                // Inspecting the equipped item drops the tooltip so its pointer clears the cloth.
                Peg(targetPeg).feedback.OnPointerEnter(pointer); yield return null;
                Check(two && row > 0 || Mathf.Abs(tip.anchoredPosition.y - (-(two ? -TackleShopSetup.TwoRowRise : 0) - 26)) < .01f
                    && ((TMPro.TMP_Text)view.FindProperty("tipPrice").objectReferenceValue).text == "EQUIPPED" && !((UnityEngine.UI.Image)view.FindProperty("tipCoin").objectReferenceValue).gameObject.activeSelf,
                    "Inspecting the equipped item does not drop the tooltip or show it as equipped.");
                yield return new WaitForEndOfFrame(); Capture("Equipped");
                Peg(targetPeg).feedback.OnPointerExit(pointer); yield return null;
                purchase = "bought and equipped " + target.Id;
            }
            else
            {
                Check(!shop.Action.interactable && shop.ActionText == "NEED MORE GOLD", "An unaffordable item is not reported.");
                shop.Action.onClick.Invoke(); Check(!owner.TackleShop.Owns(target.Id), "An unaffordable item was bought.");
                purchase = "short of Gold for " + target.Id;
            }
            yield return new WaitForEndOfFrame(); Capture("Purchase");
        }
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
            "{\"passed\":true,\"checks\":" + checks + ",\"purchase\":\"" + purchase + "\",\"timeUtc\":\"" + DateTime.UtcNow.ToString("o") + "\"}");
        Debug.Log("Tackle Shop live check " + Result + " (" + purchase + ")");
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
#pragma warning restore 0649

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
    private static Rect LaidOutRect(RectTransform board, RectTransform rect)
    {
        var size = rect.sizeDelta; var corner = Vector2.zero;
        for (var r = rect; r != null && r != board; r = r.parent as RectTransform)
        {
            if (r.anchorMin != new Vector2(0, 1) || r.anchorMax != new Vector2(0, 1)) return new Rect(float.NaN, float.NaN, 0, 0);
            corner += r.anchoredPosition + new Vector2(-r.pivot.x * r.sizeDelta.x, (1 - r.pivot.y) * r.sizeDelta.y);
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
