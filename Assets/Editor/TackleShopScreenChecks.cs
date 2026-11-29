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
/// first, renders the controller's catalogue and wallet, switches categories, purchases or reports the shortfall, opens
/// Prepare the Reels on Space without stacking steps, returns to the shop on Back and closes when the expedition starts. The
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
        foreach (string field in new[] { "categoryLabel", "goldLabel", "previewArt", "previewCoin", "previewName", "previewAbility", "previewPrice",
                     "previewState", "action", "setOut", "actionPlank", "actionLit", "actionDim", "actionLabel" })
            Check(view.FindProperty(field).objectReferenceValue != null, "Shop field is unbound: " + field);
        Check(view.FindProperty("tabs").arraySize == 3 && view.FindProperty("cards").arraySize == 6, "The board needs three tabs and six item places.");
        var catalog = AssetDatabase.FindAssets("t:TackleShopCatalog").Select(g => AssetDatabase.LoadAssetAtPath<TackleShopCatalog>(AssetDatabase.GUIDToAssetPath(g))).Single();
        var art = view.FindProperty("itemArt");
        foreach (var item in catalog.Items)
        {
            bool found = false;
            for (int i = 0; i < art.arraySize; i++)
            {
                var entry = art.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("id").stringValue != item.Id) continue;
                found = entry.FindPropertyRelative("card").objectReferenceValue != null && entry.FindPropertyRelative("preview").objectReferenceValue != null;
            }
            Check(found, "No shop art for catalogue item " + item.Id);
        }
        foreach (var slot in Enum.GetValues(typeof(EquipmentSlot)).Cast<EquipmentSlot>())
            Check(catalog.Items.Count(i => i.Slot == slot) <= 6, "More " + slot + " items than the board has places.");
        foreach (string file in Directory.GetFiles(TackleShopSetup.ArtRoot, "*.png", SearchOption.AllDirectories))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            Check(importer.textureType == TextureImporterType.Sprite && importer.filterMode == FilterMode.Point && !importer.mipmapEnabled
                && importer.textureCompression == TextureImporterCompression.Uncompressed, "Shop art is not imported as crisp pixel art: " + file);
        }
        var idle = prefab.GetComponentInChildren<ShopKeeperIdle>(true);
        var idleData = new SerializedObject(idle);
        Check(idle != null && idle.FrameCount == 115 && idleData.FindProperty("lampDim").arraySize == idle.FrameCount
            && Enumerable.Range(0, idle.FrameCount).All(i => idleData.FindProperty("frames").GetArrayElementAtIndex(i).objectReferenceValue != null),
            "The keeper idle loop is missing frames or lamp states.");
        foreach (string field in new[] { "keeper", "room", "counter", "roomLit", "roomDim", "counterLit", "counterDim" })
            Check(idleData.FindProperty(field).objectReferenceValue != null, "Keeper idle field is unbound: " + field);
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
        // Categories render the catalogue's items in order, selecting the equipped one or the first.
        var catalog = owner.TackleShop.Catalog.Items;
        foreach (var slot in Enum.GetValues(typeof(EquipmentSlot)).Cast<EquipmentSlot>())
        {
            shop.ShowCategory(slot);
            var expected = catalog.Where(i => i.Slot == slot).ToArray(); var equipped = owner.TackleShop.GetEquipped(slot);
            Check(shop.Category == slot && shop.SelectedItem?.Id == (equipped ?? expected[0]).Id,
                "Opening " + slot + " did not select its equipped or first item.");
            var cards = view.FindProperty("cards");
            for (int i = 0; i < cards.arraySize; i++)
            {
                var button = (UnityEngine.UI.Button)cards.GetArrayElementAtIndex(i).FindPropertyRelative("button").objectReferenceValue;
                var pin = (GameObject)cards.GetArrayElementAtIndex(i).FindPropertyRelative("pin").objectReferenceValue;
                Check(button.gameObject.activeSelf == i < expected.Length && pin.activeSelf == i >= expected.Length, slot + " place " + i + " shows the wrong card or pin.");
            }
        }
        // Selecting a card changes only the inspection.
        shop.ShowCategory(EquipmentSlot.Reel);
        int gold = owner.TotalGold; var ownedBefore = catalog.Count(i => owner.TackleShop.Owns(i.Id));
        shop.Select(1);
        Check(shop.SelectedItem.Id == catalog.Where(i => i.Slot == EquipmentSlot.Reel).ElementAt(1).Id && owner.TotalGold == gold
            && catalog.Count(i => owner.TackleShop.Owns(i.Id)) == ownedBefore, "Selecting a card bought or changed something.");
        // Hovering or clicking a card never frames it; navigating to it with the keyboard does.
        var card1 = (UnityEngine.UI.Button)view.FindProperty("cards").GetArrayElementAtIndex(1).FindPropertyRelative("button").objectReferenceValue;
        var frame1 = (GameObject)new SerializedObject(card1.GetComponent<TackleButtonFeedback>()).FindProperty("focusCorners").objectReferenceValue;
        var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        card1.GetComponent<TackleButtonFeedback>().OnPointerEnter(pointer);
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(card1.gameObject, pointer);
        Check(!frame1.activeSelf, "Hovering or clicking a card drew a frame.");
        card1.GetComponent<TackleButtonFeedback>().OnPointerExit(pointer); UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
        var keys = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.RightArrow)); InputSystem.Update();
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(card1.gameObject);
        InputSystem.QueueStateEvent(keys, new KeyboardState()); InputSystem.Update();
        Check(frame1.activeSelf, "Keyboard navigation to a card shows no focus frame.");
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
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
                shop.Action.onClick.Invoke();
                Check(owner.TackleShop.Owns(target.Id) && owner.TotalGold == gold - target.Price && shop.ActionText == "EQUIP", "Purchasing did not spend Gold and offer EQUIP.");
                shop.Action.onClick.Invoke();
                Check(owner.TackleShop.IsEquipped(target.Id) && shop.ActionText == "EQUIPPED" && !shop.Action.interactable, "Equipping did not mark the item EQUIPPED.");
                purchase = "bought and equipped " + target.Id;
            }
            else
            {
                Check(!shop.Action.interactable && shop.ActionText == "NEED " + (target.Price - owner.TotalGold) + " MORE", "An unaffordable item is not reported.");
                shop.Action.onClick.Invoke(); Check(!owner.TackleShop.Owns(target.Id), "An unaffordable item was bought.");
                purchase = "short of Gold for " + target.Id;
            }
            yield return new WaitForEndOfFrame(); Capture("Purchase");
        }
        // Space opens Prepare the Reels over the shop; pressing it again does not stack steps.
        var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        yield return Press(keyboard, Key.Space);
        Check(harbor.SlotPreparation.gameObject.activeSelf && shop.IsOpen && !owner.RunActive, "Space did not open Prepare the Reels.");
        yield return Press(keyboard, Key.Space);
        Check(harbor.SlotPreparation.gameObject.activeSelf && !harbor.BlackMarket.IsOpen && !owner.RunActive, "A second Space stacked another step.");
        yield return new WaitForEndOfFrame(); Capture("PrepareTheReels");
        // Back returns to the shop; the shop's prompt opens preparation again.
        harbor.SlotPreparation.Close(); yield return null;
        Check(!harbor.SlotPreparation.gameObject.activeSelf && shop.IsOpen, "Backing out of preparation did not return to the shop.");
        ((UnityEngine.UI.Button)view.FindProperty("setOut").objectReferenceValue).onClick.Invoke(); yield return null;
        Check(harbor.SlotPreparation.gameObject.activeSelf, "The Set Out prompt did not open Prepare the Reels.");
        // Setting sail closes the shop.
        owner.TryPrepareSlotTags(new[] { "Schooling", "Predator", "Anchored", "Elusive" });
        var prep = new SerializedObject(harbor.SlotPreparation);
        harbor.SlotPreparation.Close(); harbor.TryStartNewRun(); yield return null;
        ((UnityEngine.UI.Button)prep.FindProperty("confirm").objectReferenceValue).onClick.Invoke(); yield return null;
        BlackMarketChecks.SetSailThroughMarket(); yield return null;
        Check(owner.RunActive && !shop.IsOpen && !harbor.HubVisible, "Setting sail did not close the shop.");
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
