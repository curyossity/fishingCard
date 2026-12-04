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
/// Validates the walrus's tackle shop, the Harbor's first screen. Edit mode: the generated prefab, its art imports, bindings,
/// keeper animation data and the comparison scene's Harbor binding. Live (fresh comparison Play session): the shop opens
/// first, renders the controller's catalogue and wallet, hangs each category's items by their eyes on the nails, opens the
/// inspection card on hover or keyboard navigation (never on a click alone), selects items, purchases or reports the
/// shortfall, opens
/// the Black Market on Space without stacking steps, returns to the shop on Back and closes when the expedition starts. The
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
        foreach (string field in new[] { "goldLabel", "tip", "tipPoint", "tipName", "tipRole", "tipDescription", "tipPrice", "tipCoin",
                     "selectedCaption", "selectedName", "action", "setOut", "actionFace", "actionLabel", "actionLabelShadow", "actionPrice",
                     "actionPriceGroup", "nailRest", "nailLit" })
            Check(view.FindProperty(field).objectReferenceValue != null, "Shop field is unbound: " + field);
        var pegs = view.FindProperty("pegs");
        Check(view.FindProperty("tabs").arraySize == 3 && pegs.arraySize == 6 && view.FindProperty("pegsPerRow").intValue == 3,
            "The wall needs three category tabs and two rows of three nails.");
        for (int i = 0; i < pegs.arraySize; i++)
        {
            var peg = pegs.GetArrayElementAtIndex(i);
            Check(new[] { "button", "feedback", "swing", "art", "equippedOutline", "outline", "focusOutline", "nail" }.All(f => peg.FindPropertyRelative(f).objectReferenceValue != null),
                "Nail " + i + " is not fully bound.");
            var swingTransform = (RectTransform)new SerializedObject(peg.FindPropertyRelative("swing").objectReferenceValue).FindProperty("swing").objectReferenceValue;
            var nailImage = (UnityEngine.UI.Image)peg.FindPropertyRelative("nail").objectReferenceValue;
            var itemImage = (UnityEngine.UI.Image)peg.FindPropertyRelative("art").objectReferenceValue;
            Check(swingTransform != null && itemImage.transform.parent == swingTransform && nailImage.transform.parent == swingTransform.parent
                && nailImage.transform.GetSiblingIndex() > swingTransform.GetSiblingIndex()
                && (swingTransform.anchoredPosition - nailImage.rectTransform.anchoredPosition).sqrMagnitude < .01f
                && (swingTransform.anchoredPosition + new Vector2(-swingTransform.pivot.x * swingTransform.rect.width, (1 - swingTransform.pivot.y) * swingTransform.rect.height)).sqrMagnitude < .01f,
                "Nail " + i + "'s item does not swing about the nail, or the nail is not drawn over it.");
            var feedback = (TackleButtonFeedback)peg.FindPropertyRelative("feedback").objectReferenceValue;
            var focus = (GameObject)new SerializedObject(feedback).FindProperty("focusCorners").objectReferenceValue;
            Check(focus != null && focus == ((UnityEngine.UI.Image)peg.FindPropertyRelative("focusOutline").objectReferenceValue).gameObject && !focus.activeSelf,
                "Nail " + i + " does not mark keyboard focus with its outline.");
            Check(!((UnityEngine.UI.Image)peg.FindPropertyRelative("outline").objectReferenceValue).enabled, "Nail " + i + " starts selected.");
            Check(!new SerializedObject(feedback).FindProperty("pressMoves").boolValue && feedback.transform.Find("Selection notch") == null,
                "Nail " + i + " still moves its item down on a press or shows the old selection arrow.");
        }
        var effects = (ShopStockEffects)view.FindProperty("effects").objectReferenceValue;
        var pool = effects != null ? new SerializedObject(effects).FindProperty("pool") : null;
        Check(effects != null && pool.arraySize > 0 && effects.transform.GetSiblingIndex() == effects.transform.parent.childCount - 1
            && Enumerable.Range(0, pool.arraySize).All(i => pool.GetArrayElementAtIndex(i).objectReferenceValue is UnityEngine.UI.Image img && !img.enabled && !img.raycastTarget),
            "The purchase/equip flourish layer is missing, not on top, or its particles are visible or catch the pointer.");
        var tip = (RectTransform)view.FindProperty("tip").objectReferenceValue;
        Check(!tip.gameObject.activeSelf && tip.GetComponent<CanvasGroup>() is var tipGroup && tipGroup != null && !tipGroup.blocksRaycasts
            && tip.GetComponent<UnityEngine.UI.Image>().type == UnityEngine.UI.Image.Type.Sliced, "The inspection card is visible, blocks the pointer or is not 9-sliced.");
        var catalog = AssetDatabase.FindAssets("t:TackleShopCatalog").Select(g => AssetDatabase.LoadAssetAtPath<TackleShopCatalog>(AssetDatabase.GUIDToAssetPath(g))).Single();
        var art = view.FindProperty("itemArt");
        foreach (var item in catalog.Items)
        {
            bool found = false;
            for (int i = 0; i < art.arraySize; i++)
            {
                var entry = art.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("id").stringValue != item.Id) continue;
                var eye = entry.FindPropertyRelative("eye").vector2Value;
                var size = entry.FindPropertyRelative("size").vector2Value;
                var sprite = (Sprite)entry.FindPropertyRelative("sprite").objectReferenceValue;
                var ring = (Sprite)entry.FindPropertyRelative("outline").objectReferenceValue;
                // Drawn at twice the stage's resolution, so each texel is half a reference pixel.
                found = sprite != null && ring != null && ring.rect.size == sprite.rect.size && size == sprite.rect.size / 2
                    && eye.x > 0 && eye.x < 1 && eye.y > 0 && eye.y < 1;
            }
            Check(found, "No hanging art, matching outline, size or eye for catalogue item " + item.Id);
        }
        foreach (var slot in Enum.GetValues(typeof(EquipmentSlot)).Cast<EquipmentSlot>())
            Check(catalog.Items.Count(i => i.Slot == slot) <= pegs.arraySize, "More " + slot + " items than the wall has nails.");
        foreach (string file in Directory.GetFiles(TackleShopSetup.ArtRoot, "*.png", SearchOption.AllDirectories))
        {
            string path = file.Replace('\\', '/');
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            // The scene's renders and the hanging stock are scaled smoothly; the 6 px pixel-art coin stays crisp.
            var filter = TackleShopSetup.IsPixelArt(path) ? FilterMode.Point : FilterMode.Bilinear;
            Check(importer.textureType == TextureImporterType.Sprite && importer.filterMode == filter && !importer.mipmapEnabled
                && importer.textureCompression == TextureImporterCompression.Uncompressed, "Shop art is imported with the wrong filtering or compression: " + file);
        }
        Check(((TextureImporter)AssetImporter.GetAtPath(TackleShopSetup.HangingRoot + "tip-paper.png")).spriteBorder == Vector4.one * TackleShopSetup.TipBorder,
            "The inspection card's paper is not 9-sliced.");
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
        Check(shop != null && shop.IsOpen && harbor.HubVisible && !owner.RunActive && !harbor.SlotPreparation.gameObject.activeSelf,
            "The shop is not the first screen of the Harbor.");
        var view = new SerializedObject(shop);
        Check(((TMPro.TMP_Text)view.FindProperty("goldLabel").objectReferenceValue).text == owner.TotalGold.ToString(), "The shop does not show the wallet.");
        yield return new WaitForSecondsRealtime(.3f); yield return new WaitForEndOfFrame(); Capture("FirstScreen");
        // Categories hang the catalogue's items in order, by their eyes on the nails, with nothing selected yet.
        var catalog = owner.TackleShop.Catalog.Items;
        var pegs = view.FindProperty("pegs");
        TackleShopView.Peg Peg(int i) => ((TackleShopView.Peg[])typeof(TackleShopView).GetField("pegs", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shop))[i];
        var itemArt = (TackleShopView.ItemArt[])typeof(TackleShopView).GetField("itemArt", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(shop);
        foreach (var slot in Enum.GetValues(typeof(EquipmentSlot)).Cast<EquipmentSlot>())
        {
            shop.ShowCategory(slot);
            var expected = catalog.Where(i => i.Slot == slot).ToArray();
            Check(shop.Category == slot && shop.SelectedItem == null && shop.ActionText == "PURCHASE" && !shop.Action.interactable,
                "Opening " + slot + " did not start with nothing selected and the button idle.");
            for (int i = 0; i < pegs.arraySize; i++)
            {
                var peg = Peg(i);
                Check(peg.button.gameObject.activeSelf == i < expected.Length, slot + " nail " + i + " shows the wrong item.");
                if (i >= expected.Length) continue;
                var entry = itemArt.Single(a => a.id == expected[i].Id);
                var corner = peg.art.rectTransform.anchoredPosition;
                Vector2 eye = corner + new Vector2(entry.eye.x * entry.size.x, -entry.eye.y * entry.size.y);
                Check(peg.art.sprite == entry.sprite && peg.art.rectTransform.sizeDelta == entry.size && (eye - peg.nail.rectTransform.anchoredPosition).magnitude <= .75f
                    && corner == new Vector2(Mathf.Round(corner.x), Mathf.Round(corner.y)) && peg.outline.sprite == entry.outline
                    && peg.outline.rectTransform.anchoredPosition == corner, expected[i].Id + " does not hang by its eye on its nail on whole pixels.");
            }
        }
        // Selecting an item changes only the selection: it pops and is outlined, its nail lights; nothing is bought.
        shop.ShowCategory(EquipmentSlot.Reel);
        int gold = owner.TotalGold; var ownedBefore = catalog.Count(i => owner.TackleShop.Owns(i.Id));
        shop.Select(1);
        Check(LandingScoreRush.ReducedMotionPreferred || Peg(1).swing.Popping, "Selecting an item did not pop it.");
        yield return new WaitForSecondsRealtime(.4f); yield return null;
        Check(Mathf.Approximately(Peg(1).swing.Scale, 1), "The selection pop did not settle back to rest.");
        var reels = catalog.Where(i => i.Slot == EquipmentSlot.Reel).ToArray();
        Check(shop.SelectedItem.Id == reels[1].Id && owner.TotalGold == gold && catalog.Count(i => owner.TackleShop.Owns(i.Id)) == ownedBefore
            && Enumerable.Range(0, pegs.arraySize).All(i => Peg(i).outline.enabled == (i == 1)),
            "Selecting an item bought something or marked the wrong nail.");
        Check(((TMPro.TMP_Text)view.FindProperty("selectedName").objectReferenceValue).text == reels[1].DisplayName.ToUpperInvariant(),
            "The purchase rail does not name the selected item.");
        // Hovering an item opens its inspection card (its name, its category's phase, its ability, its price), pointing at it;
        // leaving closes it. A click alone neither frames the item nor keeps the card open.
        var es = UnityEngine.EventSystems.EventSystem.current;
        var pointer = new UnityEngine.EventSystems.PointerEventData(es);
        var tip = (RectTransform)view.FindProperty("tip").objectReferenceValue;
        var feedback2 = Peg(2).feedback; var focus2 = (GameObject)new SerializedObject(feedback2).FindProperty("focusCorners").objectReferenceValue;
        es.SetSelectedGameObject(null);
        feedback2.OnPointerEnter(pointer); Peg(2).swing.OnPointerEnter(pointer); es.SetSelectedGameObject(Peg(2).button.gameObject, pointer); yield return null;
        var point = (RectTransform)view.FindProperty("tipPoint").objectReferenceValue;
        float pointX = point.TransformPoint(Vector3.zero).x, pegX = ((RectTransform)Peg(2).button.transform).TransformPoint(((RectTransform)Peg(2).button.transform).rect.center).x;
        Check(shop.InspectedItem?.Id == reels[2].Id && tip.gameObject.activeSelf && !focus2.activeSelf
            && ((TMPro.TMP_Text)view.FindProperty("tipName").objectReferenceValue).text == reels[2].DisplayName.ToUpperInvariant()
            && ((TMPro.TMP_Text)view.FindProperty("tipDescription").objectReferenceValue).text == reels[2].Description
            && ((TMPro.TMP_Text)view.FindProperty("tipRole").objectReferenceValue).text.StartsWith("NAVIGATE")
            && Mathf.Abs(pointX - pegX) < 2, "Hovering an item does not open its inspection card pointing at it, or frames it.");
        // The brushed item rocks on its nail, then settles back to the draught's faint sway.
        yield return new WaitForSecondsRealtime(.15f);
        Check(LandingScoreRush.ReducedMotionPreferred || Mathf.Abs(Peg(2).swing.SwingAngle) > 1, "Brushing an item did not set it swinging.");
        yield return new WaitForEndOfFrame(); Capture("Inspected");
        feedback2.OnPointerExit(pointer); yield return null;
        Check(shop.InspectedItem == null && !tip.gameObject.activeSelf, "The inspection card stays open after the pointer leaves.");
        es.SetSelectedGameObject(null);
        // Keyboard navigation onto an item frames it with its focus outline and opens its card.
        var keys = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.RightArrow)); InputSystem.Update();
        es.SetSelectedGameObject(Peg(0).button.gameObject);
        InputSystem.QueueStateEvent(keys, new KeyboardState()); InputSystem.Update(); yield return null;
        Check(Peg(0).feedback.NavigationFocused && shop.InspectedItem?.Id == reels[0].Id && tip.gameObject.activeSelf,
            "Keyboard navigation to an item does not frame it and open its card.");
        // Keyboard navigation runs over the grid: down from the first row reaches the item below it.
        Check(reels.Length <= 3 || Peg(0).button.navigation.selectOnDown == Peg(3).button, "Down from the first row does not reach the second.");
        es.SetSelectedGameObject(null); yield return null;
        Check(!tip.gameObject.activeSelf, "The inspection card stays open after focus leaves.");
        // A second-row item's card opens above it, pointing down at it, clear of the Purchase rail.
        if (reels.Length > 3)
        {
            Peg(4).feedback.OnPointerEnter(pointer); yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            var rail = (RectTransform)((UnityEngine.UI.Button)view.FindProperty("action").objectReferenceValue).transform;
            var corners = new Vector3[4]; tip.GetWorldCorners(corners);
            var railCorners = new Vector3[4]; rail.GetWorldCorners(railCorners);
            var itemCorners = new Vector3[4]; Peg(4).art.rectTransform.GetWorldCorners(itemCorners);
            Check(shop.InspectedItem?.Id == reels[4].Id && tip.gameObject.activeSelf && tip.pivot.y == 0 && corners[0].y > railCorners[1].y
                && corners[0].y > itemCorners[1].y - 40 && Mathf.Abs(point.localEulerAngles.z - 180) < .1f,
                "A second-row item's card does not open above it, pointing down, clear of the Purchase rail.");
            yield return new WaitForEndOfFrame(); Capture("SecondRow");
            Peg(4).feedback.OnPointerExit(pointer); yield return null;
        }
        // Each item's motion is its own: switching category hangs still items, never the swing of the one that hung there.
        Peg(1).swing.Kick(120); yield return new WaitForSecondsRealtime(.1f);
        shop.ShowCategory(EquipmentSlot.Hook);
        Check(Enumerable.Range(0, pegs.arraySize).All(i => Peg(i).swing.SwingAngle == 0), "Switching category carried an item's swing over to another item.");
        shop.ShowCategory(EquipmentSlot.Reel);
        yield return new WaitForEndOfFrame(); Capture("Reels");
        // Purchase through the controller when affordable; otherwise the plank reports the shortfall and stays disabled.
        var target = catalog.Where(i => !owner.TackleShop.Owns(i.Id)).OrderBy(i => i.Price).FirstOrDefault();
        string purchase = "none available";
        if (target != null)
        {
            shop.ShowCategory(target.Slot); shop.Select(catalog.Where(i => i.Slot == target.Slot).ToList().FindIndex(i => i.Id == target.Id));
            if (owner.TotalGold >= target.Price)
            {
                Check(shop.Action.interactable && shop.ActionText == "PURCHASE", "An affordable item does not offer PURCHASE.");
                int targetPeg = catalog.Where(i => i.Slot == target.Slot).ToList().FindIndex(i => i.Id == target.Id);
                var shopEffects = (ShopStockEffects)view.FindProperty("effects").objectReferenceValue;
                var locked = view.FindProperty("lockedShade").colorValue;
                Check(Peg(targetPeg).art.color == locked && locked.maxColorComponent > .25f && locked.maxColorComponent < .7f && !Peg(targetPeg).equippedOutline.enabled,
                    "An unowned item does not hang in the darker locked shade (or is black, or looks equipped).");
                shop.Action.onClick.Invoke();
                // Buying unlocks the item (it brightens to its own colours) with the purchase flourish.
                Check(LandingScoreRush.ReducedMotionPreferred ? Peg(targetPeg).art.color == Color.white : shopEffects.ActiveCount > 0 && shopEffects.Fading,
                    "Buying did not unlock the item or play the purchase flourish.");
                yield return new WaitForSecondsRealtime(.12f); yield return new WaitForEndOfFrame(); Capture("Bought");
                Check(owner.TackleShop.Owns(target.Id) && owner.TotalGold == gold - target.Price && shop.ActionText == "EQUIP", "Purchasing did not spend Gold and offer EQUIP.");
                // The Gold count rolls down to the new balance and ends exactly on it.
                var goldText = (TMPro.TMP_Text)view.FindProperty("goldLabel").objectReferenceValue;
                yield return new WaitForSecondsRealtime(view.FindProperty("goldRollSeconds").floatValue + .15f);
                Check(goldText.text == owner.TotalGold.ToString(), "The Gold count did not settle on the balance after a purchase.");
                yield return new WaitForSecondsRealtime(1.2f);
                Check(shopEffects.ActiveCount == 0 && !shopEffects.Fading && Peg(targetPeg).art.color == Color.white && !Peg(targetPeg).equippedOutline.enabled,
                    "The purchase flourish did not finish with the item in its own colours.");
                shop.Action.onClick.Invoke();
                Check(owner.TackleShop.IsEquipped(target.Id) && shop.ActionText == "EQUIPPED" && !shop.Action.interactable, "Equipping did not mark the item EQUIPPED.");
                // Equipping rings the item in deep red (only it, in its category) and plays the equip flourish.
                Check(Peg(targetPeg).equippedOutline.enabled && Enumerable.Range(0, pegs.arraySize).All(i => i == targetPeg || !Peg(i).equippedOutline.enabled)
                    && (LandingScoreRush.ReducedMotionPreferred || shopEffects.ActiveCount > 0),
                    "Equipping did not ring only the equipped item in red or play the equip flourish.");
                yield return new WaitForSecondsRealtime(.6f);
                var red = Peg(targetPeg).equippedOutline.color;
                Check(red.a > .99f && red.r > .5f && red.g < .25f && red.b < .25f, "The equipped outline did not settle on deep red.");
                yield return new WaitForEndOfFrame(); Capture("Equipped");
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
        // Space opens the Black Market over the shop (the Branching Descent has no tag preparation); pressing it again stacks nothing.
        var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        yield return Press(keyboard, Key.Space);
        Check(harbor.BlackMarket.IsOpen && shop.IsOpen && !owner.RunActive && !harbor.SlotPreparation.gameObject.activeSelf, "Space did not open the Black Market.");
        yield return Press(keyboard, Key.Space);
        Check(harbor.BlackMarket.IsOpen && !harbor.SlotPreparation.gameObject.activeSelf && !owner.RunActive, "A second Space stacked another step.");
        yield return new WaitForEndOfFrame(); Capture("BlackMarket");
        // Back returns to the shop; the shop's prompt opens the Black Market again.
        ((UnityEngine.UI.Button)new SerializedObject(harbor.BlackMarket).FindProperty("back").objectReferenceValue).onClick.Invoke(); yield return null;
        Check(!harbor.BlackMarket.IsOpen && !harbor.SlotPreparation.gameObject.activeSelf && shop.IsOpen, "Backing out of the Black Market did not return to the shop.");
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

    private static void Check(bool valid, string message) { if (!valid) throw new InvalidOperationException(message); checks++; }
}
