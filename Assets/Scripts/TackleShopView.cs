using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The walrus's tackle shop, the first screen of the Harbor: the animated shop scene, with the stock hanging on nails on the
/// shop's wooden wall (Rods / Reels / Hooks categories, Gold, the category's items, an inspection card and the Purchase /
/// Equip button). Pointing at an item, or reaching it with keyboard/gamepad navigation, shows its inspection card;
/// clicking (or submitting) selects it for the button. Items not yet bought hang in a darker, locked shade; owned items
/// show their own colours, and the equipped one is ringed in deep red. The items swing on their nails (HangingItemSwing) when brushed, bought or equipped and pop when selected;
/// buying and equipping play their flourishes (ShopStockEffects) and the Gold count rolls down to a purchase's new
/// balance. All of that is presentation only. It renders the controller's TackleShopRuntime and forwards purchase
/// and equip commands to the controller; it never decides prices, ownership or affordability. Space (or the on-screen
/// prompt) hands off to the Harbor's next step (the Black Market, then setting sail).
/// </summary>
public sealed class TackleShopView : MonoBehaviour
{
    /// <summary>One category tab: a text label, underlined while its category is open.</summary>
    [Serializable]
    public sealed class Tab
    {
        public Button button;
        public TMP_Text label;
        public Image underline;
    }

    /// <summary>One nail on the wall and the item hanging from it, with its equipped outline (deep red), its selection outline
    /// (warm yellow, drawn over the equipped one) and its keyboard focus outline (pale cream, shown by TackleButtonFeedback for
    /// navigation only).</summary>
    [Serializable]
    public sealed class Peg
    {
        public Button button;
        public TackleButtonFeedback feedback;
        public HangingItemSwing swing;
        public Image art, equippedOutline, outline, focusOutline, nail;
    }

    /// <summary>The hanging art for one catalogue item, matched by its stable id: the item, its thin outline ring, its size in
    /// reference pixels, and its eye (fractions of the sprite, from its top-left) that rests on the nail.</summary>
    [Serializable]
    public sealed class ItemArt
    {
        public string id;
        public Sprite sprite, outline;
        public Vector2 size, eye;
    }

    [SerializeField] private Tab[] tabs = Array.Empty<Tab>();
    [SerializeField] private Peg[] pegs = Array.Empty<Peg>();
    [SerializeField] private ItemArt[] itemArt = Array.Empty<ItemArt>();
    [SerializeField] private Sprite nailRest, nailLit;
    [SerializeField] private TMP_Text goldLabel;
    [Header("Inspection card")]
    [SerializeField] private RectTransform tip, tipPoint;
    [Tooltip("Nails per row; the first row's items show their card below the row, later rows above theirs.")]
    [SerializeField, Min(1)] private int pegsPerRow = 3;
    [Tooltip("Stage y (reference px, from the top) of the card's top under the first row, and of its bottom above the second.")]
    [SerializeField] private float tipTopBelowFirstRow = 536, tipBottomAboveSecondRow = 548;
    [SerializeField] private TMP_Text tipName, tipRole, tipDescription, tipPrice;
    [SerializeField] private Image tipCoin;
    [Header("Purchase")]
    [SerializeField] private TMP_Text selectedCaption, selectedName;
    [SerializeField] private Button action, setOut;
    [SerializeField] private CanvasGroup actionFace;
    [SerializeField] private TMP_Text actionLabel, actionLabelShadow, actionPrice;
    [SerializeField] private GameObject actionPriceGroup;
    [SerializeField] private Color tabRest = new Color32(212, 186, 151, 255), tabOpen = new Color32(246, 206, 135, 255);
    [Header("Ownership marks and flourishes")]
    [Tooltip("The shade an item not yet bought hangs in: darker, as if locked, but never black.")]
    [SerializeField] private Color lockedShade = new Color(.42f, .4f, .44f, 1);
    [SerializeField] private ShopStockEffects effects;
    [Header("Motion")]
    [Tooltip("Angular speed (degrees per second) given to an item when it is bought and equipped.")]
    [SerializeField] private float purchaseSwing = 130, equipSwing = 70;
    [Tooltip("Seconds the Gold count takes to roll down to a purchase's new balance.")]
    [SerializeField, Min(0)] private float goldRollSeconds = .6f;

    private FishingRunController controller;
    private Func<bool> continueToNextStep;
    private InputAction setOutAction;
    private EquipmentSlot category;
    private int selected = -1, inspected = -1;
    private int goldFrom, goldTo;
    private float goldRollStart = -1;
    private string notice;
    private readonly List<TackleShopCatalog.Item> shown = new List<TackleShopCatalog.Item>();
    private readonly List<string> hung = new List<string>();

    public bool IsOpen => gameObject.activeSelf;
    public EquipmentSlot Category => category;
    public TackleShopCatalog.Item SelectedItem => selected >= 0 && selected < shown.Count ? shown[selected] : null;
    /// <summary>The item whose inspection card is showing, or null.</summary>
    public TackleShopCatalog.Item InspectedItem => inspected >= 0 && inspected < shown.Count ? shown[inspected] : null;
    public Button Action => action;
    public string ActionText => actionLabel != null ? actionLabel.text : "";

    /// <summary>Space or a gamepad's Start sets out; Enter stays the UI submit key for the focused shop control.</summary>
    private void Awake()
    {
        setOutAction = new InputAction("Set Out", InputActionType.Button);
        setOutAction.AddBinding("<Keyboard>/space");
        setOutAction.AddBinding("<Gamepad>/start");
        setOutAction.performed += _ => SetOut();
    }

    /// <summary>Releases the input action with the view.</summary>
    private void OnDestroy() { setOutAction?.Dispose(); }

    /// <summary>Listens for Set Out only while the shop is visible.</summary>
    private void OnEnable() { setOutAction?.Enable(); }

    /// <summary>Stops listening and drops any inspection or Gold roll when hidden or unloaded.</summary>
    private void OnDisable() { setOutAction?.Disable(); inspected = -1; goldRollStart = -1; if (tip != null) tip.gameObject.SetActive(false); }

    /// <summary>Shows the shop for the controller's progression; continueTo is the Harbor's next step (the Black Market),
    /// which returns true when it took over.</summary>
    public void Open(FishingRunController owner, Func<bool> continueTo)
    {
        if (owner == null || owner.RunActive) return;
        controller = owner; continueToNextStep = continueTo; notice = null;
        gameObject.SetActive(true);
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].button.onClick.RemoveAllListeners(); tabs[i].button.onClick.AddListener(() => ShowCategory((EquipmentSlot)index));
        }
        for (int i = 0; i < pegs.Length; i++)
        {
            int index = i;
            pegs[i].button.onClick.RemoveAllListeners(); pegs[i].button.onClick.AddListener(() => Select(index));
        }
        action.onClick.RemoveAllListeners(); action.onClick.AddListener(Activate);
        if (setOut != null) { setOut.onClick.RemoveAllListeners(); setOut.onClick.AddListener(SetOut); }
        ShowCategory(category);
    }

    /// <summary>Hides the shop (the expedition started); the next Harbor visit reopens it.</summary>
    public void Close() { gameObject.SetActive(false); controller = null; continueToNextStep = null; hung.Clear(); }

    /// <summary>Opens a category with nothing selected; focus rests on its first item without opening its card.</summary>
    public void ShowCategory(EquipmentSlot slot)
    {
        if (controller?.TackleShop == null) return;
        category = slot; notice = null; selected = -1;
        Collect();
        Refresh();
        Focus(shown.Count > 0 ? pegs[0].button : tabs[(int)slot].button);
    }

    /// <summary>Selects a hanging item for the Purchase / Equip button (the item pops on its nail); nothing is bought or
    /// equipped.</summary>
    public void Select(int index)
    {
        if (index < 0 || index >= shown.Count || index == selected) return;
        selected = index; notice = null; Refresh();
        pegs[index].swing?.Pop();
    }

    /// <summary>Buys the selected item, or equips it when owned, through the controller's validated commands.</summary>
    public void Activate()
    {
        var shop = controller?.TackleShop; var item = SelectedItem;
        if (shop == null || item == null) return;
        int before = controller.TotalGold;
        bool bought = false, equippedNow = false;
        if (!shop.Owns(item.Id)) bought = controller.TryPurchaseEquipment(item.Id, out notice);
        else if (!shop.IsEquipped(item.Id)) equippedNow = controller.TryEquipEquipment(item.Id, out notice);
        Refresh();
        if (bought || equippedNow)
        {
            var peg = pegs[selected]; var art = peg.art.rectTransform;
            var centre = art.TransformPoint(art.rect.center);
            if (bought) { Swing(selected, purchaseSwing); RollGold(before); effects?.Purchase(centre, peg.art, lockedShade); }
            else { Swing(selected, equipSwing); effects?.Equip(centre, peg.equippedOutline); }
        }
        if (!action.interactable) Focus(pegs[selected].button);
    }

    /// <summary>Hands off to the Harbor's next step; the Harbor ignores it while another step is already open.</summary>
    public void SetOut()
    {
        if (!IsOpen || controller == null || controller.RunActive) return;
        continueToNextStep?.Invoke();
    }

    /// <summary>Opens the inspection card for the item under the pointer, or else the one reached by navigation, and rolls
    /// the Gold count.</summary>
    private void Update()
    {
        if (controller == null) return;
        if (goldRollStart >= 0)
        {
            float t = goldRollSeconds > 0 ? (Time.unscaledTime - goldRollStart) / goldRollSeconds : 1;
            if (t >= 1 || LandingScoreRush.ReducedMotionPreferred) { goldRollStart = -1; goldLabel.text = controller.TotalGold.ToString(); }
            else goldLabel.text = Mathf.RoundToInt(Mathf.Lerp(goldFrom, goldTo, 1 - (1 - t) * (1 - t))).ToString();
        }
        int pointed = -1, navigated = -1;
        for (int i = 0; i < pegs.Length && i < shown.Count; i++)
        {
            if (pegs[i].feedback == null) continue;
            if (pegs[i].feedback.Hovered) pointed = i;
            if (pegs[i].feedback.NavigationFocused) navigated = i;
        }
        int next = pointed >= 0 ? pointed : navigated;
        if (next != inspected) { inspected = next; ShowTip(); }
    }

    /// <summary>Re-reads Gold, ownership and the loadout (after a transaction or when the Harbor's wallet changes).</summary>
    public void Refresh()
    {
        var shop = controller?.TackleShop;
        if (shop == null) return;
        Collect();
        if (selected >= shown.Count) selected = -1;
        if (goldRollStart < 0) goldLabel.text = controller.TotalGold.ToString();
        else goldTo = controller.TotalGold;
        for (int i = 0; i < tabs.Length; i++)
        {
            bool open = i == (int)category;
            tabs[i].label.color = open ? tabOpen : tabRest;
            tabs[i].underline.enabled = open;
            tabs[i].underline.rectTransform.sizeDelta = new Vector2(tabs[i].label.preferredWidth, tabs[i].underline.rectTransform.sizeDelta.y);
        }
        for (int i = 0; i < pegs.Length; i++) RefreshPeg(pegs[i], i);
        var item = SelectedItem;
        bool has = item != null, owned = has && shop.Owns(item.Id), equipped = has && shop.IsEquipped(item.Id);
        bool affordable = has && controller.TotalGold >= item.Price;
        selectedCaption.text = "Selected " + Singular(category);
        selectedName.text = has ? item.DisplayName.ToUpperInvariant() : "Choose a " + Singular(category);
        bool canAct = has && !controller.RunActive && (owned ? !equipped && shop.CanEdit : shop.CanPurchase(item.Id, controller.TotalGold, controller.RunActive, out _));
        action.interactable = canAct;
        actionFace.alpha = canAct ? 1 : .64f;
        string label = !shop.CanEdit ? "PROGRESS UNAVAILABLE" : equipped ? "EQUIPPED" : owned ? "EQUIP" : has && !affordable ? "NEED MORE GOLD" : "PURCHASE";
        if (!string.IsNullOrEmpty(notice) && !canAct && !equipped && !owned) label = notice.ToUpperInvariant();
        actionLabel.text = actionLabelShadow.text = label;
        actionPriceGroup.SetActive(has && !owned && affordable && shop.CanEdit);
        actionPrice.text = has ? item.Price.ToString() : "";
        ShowTip();
        Wire();
    }

    /// <summary>
    /// One nail: the item hanging by its eye (hidden when the category has no item here), outlined and its nail lit when
    /// selected. The sprite's corner is kept on whole reference pixels, so the art is never resampled at a half-pixel offset.
    /// </summary>
    private void RefreshPeg(Peg peg, int index)
    {
        bool has = index < shown.Count, chosen = has && index == selected;
        peg.button.gameObject.SetActive(has);
        if (!has) return;
        var art = Art(shown[index].Id);
        while (hung.Count <= index) hung.Add(null);
        if (hung[index] != shown[index].Id)
        {
            // A different item now hangs here (another category): it starts still, with its own pendulum pace.
            hung[index] = shown[index].Id;
            peg.swing?.Rehang(art != null ? (1 - art.eye.y) * art.size.y : 0);
        }
        peg.art.sprite = art?.sprite; peg.art.enabled = art?.sprite != null;
        peg.outline.sprite = peg.focusOutline.sprite = peg.equippedOutline.sprite = art?.outline;
        if (art != null)
        {
            var corner = peg.nail.rectTransform.anchoredPosition + new Vector2(-art.eye.x * art.size.x, art.eye.y * art.size.y);
            corner = new Vector2(Mathf.Round(corner.x), Mathf.Round(corner.y));
            foreach (var image in new[] { peg.art, peg.equippedOutline, peg.outline, peg.focusOutline })
            {
                image.rectTransform.anchoredPosition = corner; image.rectTransform.sizeDelta = art.size;
            }
        }
        peg.nail.sprite = chosen ? nailLit : nailRest;
        var shop = controller.TackleShop; string id = shown[index].Id;
        peg.art.color = shop.Owns(id) ? Color.white : lockedShade;
        peg.equippedOutline.enabled = shop.IsEquipped(id) && art?.outline != null;
        peg.outline.enabled = chosen && art?.outline != null;
    }

    /// <summary>The inspection card: name, the phase the category shapes, the item's ability, and its price or ownership,
    /// pointing at the inspected item: under the first row's items, or above a later row's (so it never meets the
    /// Purchase rail), with its pointer on the edge facing the item.</summary>
    private void ShowTip()
    {
        var item = InspectedItem; var shop = controller?.TackleShop;
        tip.gameObject.SetActive(item != null && shop != null);
        if (item == null || shop == null) return;
        bool owned = shop.Owns(item.Id), equipped = shop.IsEquipped(item.Id);
        tipName.text = item.DisplayName.ToUpperInvariant();
        tipRole.text = Role(item.Slot);
        tipDescription.text = item.Description;
        tipCoin.gameObject.SetActive(!owned);
        tipPrice.text = equipped ? "Equipped" : owned ? "Owned" : item.Price + " gold";
        bool below = inspected < pegsPerRow;
        tip.pivot = new Vector2(0, below ? 1 : 0);
        tip.anchoredPosition = new Vector2(tip.anchoredPosition.x, -(below ? tipTopBelowFirstRow : tipBottomAboveSecondRow));
        tipPoint.anchorMin = tipPoint.anchorMax = new Vector2(0, below ? 1 : 0);
        tipPoint.localRotation = below ? Quaternion.identity : Quaternion.Euler(0, 0, 180);
        var peg = (RectTransform)pegs[inspected].button.transform;
        float x = tip.InverseTransformPoint(peg.TransformPoint(peg.rect.center)).x;
        tipPoint.anchoredPosition = new Vector2(Mathf.Clamp(x - tip.rect.xMin, 28, tip.rect.width - 28), below ? -2 : 2);
    }

    /// <summary>
    /// Explicit keyboard/gamepad navigation: the tabs in a row, then the hanging items as a grid (rows of pegsPerRow), then
    /// the Purchase button; left from the first tab or a row's first item reaches the Set Out prompt. Focus never leaves the shop.
    /// </summary>
    private void Wire()
    {
        var grid = new List<Selectable>();
        for (int i = 0; i < pegs.Length && i < shown.Count; i++) grid.Add(pegs[i].button);
        Selectable Item(int i) => i >= 0 && i < grid.Count ? grid[i] : null;
        Selectable openTab = tabs[(int)category].button, first = Item(0), down = first != null ? first : action;
        for (int i = 0; i < tabs.Length; i++)
            Set(tabs[i].button, i > 0 ? tabs[i - 1].button : setOut, i < tabs.Length - 1 ? tabs[i + 1].button : null, null, down);
        for (int i = 0; i < grid.Count; i++)
        {
            int column = i % pegsPerRow;
            Set(grid[i], column > 0 ? Item(i - 1) : setOut, column < pegsPerRow - 1 ? Item(i + 1) : null,
                i >= pegsPerRow ? Item(i - pegsPerRow) : openTab, Item(i + pegsPerRow) ?? action);
        }
        Set(action, setOut, null, Item(selected) ?? first ?? openTab, null);
        if (setOut != null) Set(setOut, null, first ?? openTab, null, null);
    }

    private static void Set(Selectable control, Selectable left, Selectable right, Selectable up, Selectable down)
    {
        if (control == null) return;
        control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right, selectOnUp = up, selectOnDown = down };
    }

    /// <summary>Sets an item swinging; alternate nails swing opposite ways so a row never moves in lockstep.</summary>
    private void Swing(int index, float degreesPerSecond)
    {
        if (index >= 0 && index < pegs.Length && pegs[index].swing != null) pegs[index].swing.Kick(index % 2 == 0 ? degreesPerSecond : -degreesPerSecond);
    }

    /// <summary>Rolls the shown Gold down from the balance before a purchase to the controller's new balance.</summary>
    private void RollGold(int from)
    {
        if (LandingScoreRush.ReducedMotionPreferred || goldRollSeconds <= 0) return;
        goldFrom = from; goldTo = controller.TotalGold; goldRollStart = Time.unscaledTime;
    }

    /// <summary>The current category's items in catalogue order.</summary>
    private void Collect()
    {
        shown.Clear();
        foreach (var item in controller.TackleShop.Catalog.Items) if (item.Slot == category && shown.Count < pegs.Length) shown.Add(item);
    }

    private ItemArt Art(string id) => Array.Find(itemArt, art => art.id == id);

    private static string Singular(EquipmentSlot slot) => slot == EquipmentSlot.Rod ? "rod" : slot == EquipmentSlot.Reel ? "reel" : "hook";

    /// <summary>The phase of the loop each category shapes (GDD: the Reel Navigate, the Rod Land, the Hook Build).</summary>
    private static string Role(EquipmentSlot slot) => slot == EquipmentSlot.Rod ? "LAND - HOW YOU FIGHT"
        : slot == EquipmentSlot.Reel ? "NAVIGATE - WHAT YOU FIND" : "BUILD - WHAT YOU KEEP";

    /// <summary>Moves keyboard/gamepad focus to a shop control; explicit navigation keeps focus on the shop.</summary>
    private static void Focus(Selectable target)
    {
        if (target != null && target.gameObject.activeInHierarchy && EventSystem.current != null) target.Select();
    }
}
