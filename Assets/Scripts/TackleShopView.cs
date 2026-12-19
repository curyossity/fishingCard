using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The walrus's tackle shop, the first screen of the Harbor: the animated shop scene beside the hanging shop board (the
/// painted wall from the Hanging Shop Pack, laid out in its 1060 x 1484 board pixels): title and Gold, the Rods / Reels /
/// Hooks rail with its raised active tab, the category's items hanging by their eyes on nails, the EQUIPPED cloth under the
/// equipped item, the gold marker and warm light under the selected one, the parchment tooltip for the inspected one, and
/// the brass purchase button. A category with up to three items hangs them in one row exactly as the pack lays them out; a
/// larger category hangs a second row below the first, its items shortened to fit, with the badges, marker and tooltip
/// following each row. Pointing at an item, or reaching it with keyboard/gamepad navigation, inspects it; clicking (or
/// submitting) selects it for the button. The items swing on their nails (HangingItemSwing) when brushed, bought or
/// equipped and pop when selected; buying and equipping play their flourishes (ShopStockEffects) and the Gold count rolls
/// down to a purchase's new balance. All of that is presentation only. It renders the controller's TackleShopRuntime and
/// forwards purchase and equip commands to the controller; it never decides prices, ownership or affordability. Space (or
/// the on-screen prompt) hands off to the Harbor's next step (the Black Market, then setting sail).
/// </summary>
public sealed class TackleShopView : MonoBehaviour
{
    /// <summary>One category tab: its hit area over the painted lettering on the rail.</summary>
    [Serializable]
    public sealed class Tab
    {
        public Button button;
    }

    /// <summary>One slot on the board: its stable hit area, the swing pivoted on the item's eye with the item on it, and the
    /// nail (stem and head) drawn over the item.</summary>
    [Serializable]
    public sealed class Peg
    {
        public Button button;
        public TackleButtonFeedback feedback;
        public HangingItemSwing swing;
        public Image art, stem, nail;
    }

    /// <summary>How one catalogue item hangs, matched by its stable id: its sprite, its size in board pixels, its pivot (the
    /// eye that rests on the nail, in Unity's bottom-left fractions), and that eye's offset from its slot (x from the slot
    /// centre, y below the nail row).</summary>
    [Serializable]
    public sealed class ItemArt
    {
        public string id;
        public Sprite sprite;
        public Vector2 size, pivot, eye;
    }

    [SerializeField] private Tab[] tabs = Array.Empty<Tab>();
    [SerializeField] private Peg[] pegs = Array.Empty<Peg>();
    [SerializeField] private ItemArt[] itemArt = Array.Empty<ItemArt>();
    [SerializeField] private TMP_Text goldLabel, goldShadow;
    [Header("Board layout (board pixels, from the top left)")]
    [SerializeField] private float[] tabCenters = { 233, 524, 817 };
    [SerializeField] private float[] slotCenters = { 187, 515, 861 };
    [Tooltip("Board y of the first row's nails, and how far below it the second row hangs.")]
    [SerializeField] private float nailRow = 372, rowPitch = 430;
    [Tooltip("How far the badges, marker and tooltip rise when two rows hang (the second row's items are shorter).")]
    [SerializeField] private float twoRowRise = 89;
    [Tooltip("The furthest an item may reach below its eye with one row, and with two rows; longer items are scaled down.")]
    [SerializeField] private float reachOneRow = 360, reachTwoRows = 250;
    [Tooltip("Hit area of a slot: its width, and the top's height above the nail row.")]
    [SerializeField] private float slotWidth = 316, slotTopAboveNail = 32;
    [Tooltip("Board y where the EQUIPPED cloth starts with one row; a slot's hit area stops above it.")]
    [SerializeField] private float badgeTop = 757;
    [Header("Moving marks (each drawn at the slot or tab the pack shows it at)")]
    [SerializeField] private RectTransform activeTab;
    [SerializeField] private float activeTabCenter = 817;
    [SerializeField] private RectTransform equippedBadge;
    [SerializeField] private CanvasGroup equippedBadgeGroup;
    [SerializeField] private float equippedCenter = 187;
    [SerializeField] private RectTransform selectedMarker, selectionLight;
    [SerializeField] private float selectedCenter = 515;
    [Header("Tooltip")]
    [SerializeField] private RectTransform tip, tipPointer;
    [SerializeField] private float tipPointerCenter = 861;
    [Tooltip("The pointer's centre (board pixels, y up from the top) under the first row and, flipped, above the second.")]
    [SerializeField] private Vector2 tipPointerBelow = new Vector2(861.5f, -863), tipPointerAbove = new Vector2(861.5f, -1222);
    [Tooltip("How far the tooltip drops when the equipped item is inspected (so its pointer clears the cloth), and how far it rises to sit above the second row.")]
    [SerializeField] private float tipEquippedDrop = 26, tipSecondRowLift = 478;
    [SerializeField] private TMP_Text tipName, tipPrice, tipDescription;
    [SerializeField] private Image tipCoin;
    [Tooltip("The price's span (board x) beside the coin, and alone when the item is owned.")]
    [SerializeField] private Vector2 tipPriceSpan = new Vector2(864, 985), tipStatusSpan = new Vector2(770, 985);
    [SerializeField] private Color emphasis = new Color32(46, 98, 44, 255);
    [Header("Purchase")]
    [SerializeField] private Button action, setOut;
    [SerializeField] private CanvasGroup actionFace;
    [SerializeField] private TMP_Text actionLabel, actionPrice;
    [SerializeField] private GameObject actionPriceGroup;
    [Tooltip("The caption's span (button x) beside the price, and alone when the action has no price.")]
    [SerializeField] private Vector2 actionLabelSpan = new Vector2(62, 676), actionLabelAloneSpan = new Vector2(86, 915);
    [Header("Flourishes")]
    [SerializeField] private ShopStockEffects effects;
    [Header("Motion")]
    [Tooltip("Angular speed (degrees per second) given to an item when it is bought and equipped.")]
    [SerializeField] private float purchaseSwing = 130, equipSwing = 70;
    [Tooltip("Seconds the Gold count takes to roll down to a purchase's new balance.")]
    [SerializeField, Min(0)] private float goldRollSeconds = .6f;

    private static readonly Regex Amount = new Regex(@"(?<![\w.])(?:[+\-]\d+(?:\.\d+)?%?|\d+(?:\.\d+)?%)(?:\s+sale value)?(?![\w])");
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
    /// <summary>The item whose tooltip is showing, or null.</summary>
    public TackleShopCatalog.Item InspectedItem => inspected >= 0 && inspected < shown.Count ? shown[inspected] : null;
    public Button Action => action;
    public string ActionText => actionLabel != null ? actionLabel.text : "";
    /// <summary>Slots per row on the board.</summary>
    public int SlotsPerRow => slotCenters.Length;
    /// <summary>True while the open category hangs a second row.</summary>
    public bool TwoRows => shown.Count > SlotsPerRow;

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

    /// <summary>Opens a category with nothing selected; focus rests on its first item without inspecting it.</summary>
    public void ShowCategory(EquipmentSlot slot)
    {
        if (controller?.TackleShop == null) return;
        category = slot; notice = null; selected = -1;
        Collect();
        Refresh();
        Focus(shown.Count > 0 ? pegs[0].button : tabs[(int)slot].button);
    }

    /// <summary>Selects a hanging item for the purchase button (the item pops on its nail); nothing is bought or equipped.</summary>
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
            var art = pegs[selected].art.rectTransform;
            var centre = art.TransformPoint(art.rect.center);
            if (bought) { Swing(selected, purchaseSwing); RollGold(before); effects?.Purchase(centre); }
            else { Swing(selected, equipSwing); effects?.Equip(centre, equippedBadgeGroup); }
        }
        if (!action.interactable) Focus(pegs[selected].button);
    }

    /// <summary>Hands off to the Harbor's next step; the Harbor ignores it while another step is already open.</summary>
    public void SetOut()
    {
        if (!IsOpen || controller == null || controller.RunActive) return;
        continueToNextStep?.Invoke();
    }

    /// <summary>Inspects the item under the pointer, or else the one reached by navigation, and rolls the Gold count.</summary>
    private void Update()
    {
        if (controller == null) return;
        if (goldRollStart >= 0)
        {
            float t = goldRollSeconds > 0 ? (Time.unscaledTime - goldRollStart) / goldRollSeconds : 1;
            if (t >= 1 || LandingScoreRush.ReducedMotionPreferred) { goldRollStart = -1; SetGold(controller.TotalGold); }
            else SetGold(Mathf.RoundToInt(Mathf.Lerp(goldFrom, goldTo, 1 - (1 - t) * (1 - t))));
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
        if (goldRollStart < 0) SetGold(controller.TotalGold);
        else goldTo = controller.TotalGold;
        if (activeTab != null && (int)category < tabCenters.Length)
            activeTab.anchoredPosition = new Vector2(tabCenters[(int)category] - activeTabCenter, 0);
        for (int i = 0; i < pegs.Length; i++) RefreshPeg(pegs[i], i);
        RefreshMarks(shop);
        RefreshAction(shop);
        ShowTip();
        Wire();
    }

    /// <summary>
    /// One slot: the item hanging by its eye from the slot's nail (hidden when the category has no item here), shortened
    /// uniformly when it would reach past its row, and its hit area covering the slot from the nail down to the badges.
    /// </summary>
    private void RefreshPeg(Peg peg, int index)
    {
        bool has = index < shown.Count;
        peg.button.gameObject.SetActive(has);
        if (!has) return;
        int row = index / SlotsPerRow, column = index % SlotsPerRow;
        bool twoRows = TwoRows;
        var root = (RectTransform)peg.button.transform;
        float nail = nailRow + row * rowPitch;
        float bottom = twoRows ? badgeTop - twoRowRise + row * rowPitch : badgeTop;
        root.anchoredPosition = new Vector2(slotCenters[column], -(nail - slotTopAboveNail));
        root.sizeDelta = new Vector2(slotWidth, bottom - nail + slotTopAboveNail);
        var art = Art(shown[index].Id);
        Vector2 size = art != null ? art.size : Vector2.zero, eye = art != null ? art.eye : Vector2.zero;
        float reach = size.y * (art != null ? art.pivot.y : 0), limit = twoRows ? reachTwoRows : reachOneRow;
        float scale = reach > limit ? limit / reach : 1;
        while (hung.Count <= index) hung.Add(null);
        if (hung[index] != shown[index].Id)
        {
            // A different item now hangs here (another category): it starts still, with its own pendulum pace.
            hung[index] = shown[index].Id;
            peg.swing?.Rehang(reach * scale);
        }
        peg.art.sprite = art?.sprite; peg.art.enabled = art?.sprite != null;
        var swing = (RectTransform)peg.art.rectTransform.parent;
        swing.anchoredPosition = new Vector2(eye.x, -(slotTopAboveNail + eye.y));
        peg.art.rectTransform.pivot = art != null ? art.pivot : new Vector2(.5f, .5f);
        peg.art.rectTransform.anchoredPosition = Vector2.zero;
        peg.art.rectTransform.sizeDelta = size * scale;
        // The stem runs from just under the nail head to just below the eye; the head sits on the nail row.
        var stem = peg.stem.rectTransform; stem.anchoredPosition = new Vector2(eye.x, stem.anchoredPosition.y);
        stem.sizeDelta = new Vector2(stem.sizeDelta.x, Mathf.Max(0, eye.y + 12));
        var head = peg.nail.rectTransform; head.anchoredPosition = new Vector2(eye.x, head.anchoredPosition.y);
    }

    /// <summary>
    /// The board's moving marks: the active tab over the open category, the EQUIPPED cloth under the equipped item, and the
    /// gold marker and warm light under the selected one (the light stays and the marker hides when the selected item is
    /// the equipped one, so it never overlaps the cloth).
    /// </summary>
    private void RefreshMarks(TackleShopRuntime shop)
    {
        int equipped = shown.FindIndex(item => shop.IsEquipped(item.Id));
        equippedBadge.gameObject.SetActive(equipped >= 0);
        if (equipped >= 0) equippedBadge.anchoredPosition = Mark(equipped, equippedCenter);
        bool chosen = selected >= 0;
        selectionLight.gameObject.SetActive(chosen);
        selectedMarker.gameObject.SetActive(chosen && selected != equipped);
        if (chosen) selectionLight.anchoredPosition = selectedMarker.anchoredPosition = Mark(selected, selectedCenter);
    }

    /// <summary>Where a mark drawn at a reference slot moves to for an item: across to its slot, down to its row.</summary>
    private Vector2 Mark(int index, float referenceCenter)
    {
        int row = index / SlotsPerRow;
        float drop = TwoRows ? row * rowPitch - twoRowRise : 0;
        return new Vector2(slotCenters[index % SlotsPerRow] - referenceCenter, -drop);
    }

    /// <summary>
    /// The purchase button, bound to the selected item: BUY with its price, EQUIP when owned, EQUIPPED, the Gold shortfall,
    /// or a prompt to choose; an action without a price hides the divider, coin and price and centres its caption.
    /// </summary>
    private void RefreshAction(TackleShopRuntime shop)
    {
        var item = SelectedItem;
        bool has = item != null, owned = has && shop.Owns(item.Id), equipped = has && shop.IsEquipped(item.Id);
        bool affordable = has && controller.TotalGold >= item.Price;
        bool canAct = has && !controller.RunActive && (owned ? !equipped && shop.CanEdit : shop.CanPurchase(item.Id, controller.TotalGold, controller.RunActive, out _));
        action.interactable = canAct;
        actionFace.alpha = canAct ? 1 : .64f;
        string name = has ? item.DisplayName.ToUpperInvariant() : "";
        string label = !has ? "CHOOSE A " + Singular(category).ToUpperInvariant() : !shop.CanEdit ? "PROGRESS UNAVAILABLE"
            : equipped ? "EQUIPPED" : owned ? "EQUIP " + name : !affordable ? "NEED MORE GOLD" : "BUY " + name;
        if (!string.IsNullOrEmpty(notice) && !canAct && !equipped && !owned) label = notice.ToUpperInvariant();
        actionLabel.text = label;
        bool priced = has && !owned && shop.CanEdit;
        actionPriceGroup.SetActive(priced);
        actionPrice.text = has ? item.Price.ToString() : "";
        Span(actionLabel.rectTransform, priced ? actionLabelSpan : actionLabelAloneSpan);
    }

    /// <summary>
    /// The parchment tooltip for the inspected item: its name, price (or whether it is owned or equipped) and ability, the
    /// amounts picked out in green. Its body stays put while its pointer moves to the item; with two rows it hangs under
    /// the first row's items and, flipped, above the second row's. It drops a little for the equipped item so its pointer
    /// clears the cloth.
    /// </summary>
    private void ShowTip()
    {
        var item = InspectedItem; var shop = controller?.TackleShop;
        tip.gameObject.SetActive(item != null && shop != null);
        if (item == null || shop == null) return;
        bool owned = shop.Owns(item.Id), equipped = shop.IsEquipped(item.Id);
        tipName.text = item.DisplayName.ToUpperInvariant();
        tipDescription.text = Emphasize(item.Description);
        tipCoin.gameObject.SetActive(!owned);
        tipPrice.text = equipped ? "EQUIPPED" : owned ? "OWNED" : item.Price.ToString();
        Span(tipPrice.rectTransform, owned ? tipStatusSpan : tipPriceSpan);
        int row = inspected / SlotsPerRow;
        bool above = row > 0;
        float drop = above ? -tipSecondRowLift : (TwoRows ? -twoRowRise : 0) + (equipped ? tipEquippedDrop : 0);
        tip.anchoredPosition = new Vector2(0, -drop);
        float x = slotCenters[inspected % SlotsPerRow] - tipPointerCenter;
        var rest = above ? tipPointerAbove : tipPointerBelow;
        tipPointer.anchoredPosition = new Vector2(rest.x + x, rest.y);
        tipPointer.localScale = new Vector3(1, above ? -1 : 1, 1);
    }

    /// <summary>Picks out an ability's signed amounts and percentages (+1, 50%, with "sale value" after them) in the tooltip's green.</summary>
    private string Emphasize(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string hex = ColorUtility.ToHtmlStringRGB(emphasis);
        return Amount.Replace(text, match => "<color=#" + hex + ">" + match.Value + "</color>");
    }

    /// <summary>Sets a top-left anchored text's horizontal span, in its parent's units.</summary>
    private static void Span(RectTransform rect, Vector2 span)
    {
        rect.anchoredPosition = new Vector2(span.x, rect.anchoredPosition.y);
        rect.sizeDelta = new Vector2(span.y - span.x, rect.sizeDelta.y);
    }

    /// <summary>Shows a Gold amount on the balance and its shadow.</summary>
    private void SetGold(int gold)
    {
        goldLabel.text = gold.ToString();
        if (goldShadow != null) goldShadow.text = goldLabel.text;
    }

    /// <summary>
    /// Explicit keyboard/gamepad navigation: the tabs in a row, then the hanging items as a grid (rows of three), then the
    /// purchase button; left from the first tab or a row's first item reaches the Set Out prompt. Focus never leaves the shop.
    /// </summary>
    private void Wire()
    {
        int perRow = SlotsPerRow;
        var grid = new List<Selectable>();
        for (int i = 0; i < pegs.Length && i < shown.Count; i++) grid.Add(pegs[i].button);
        Selectable Item(int i) => i >= 0 && i < grid.Count ? grid[i] : null;
        Selectable openTab = tabs[(int)category].button, first = Item(0), down = first != null ? first : action;
        for (int i = 0; i < tabs.Length; i++)
            Set(tabs[i].button, i > 0 ? tabs[i - 1].button : setOut, i < tabs.Length - 1 ? tabs[i + 1].button : null, null, down);
        for (int i = 0; i < grid.Count; i++)
        {
            int column = i % perRow;
            Set(grid[i], column > 0 ? Item(i - 1) : setOut, column < perRow - 1 ? Item(i + 1) : null,
                i >= perRow ? Item(i - perRow) : openTab, Item(i + perRow) ?? action);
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

    /// <summary>Moves keyboard/gamepad focus to a shop control; explicit navigation keeps focus on the shop.</summary>
    private static void Focus(Selectable target)
    {
        if (target != null && target.gameObject.activeInHierarchy && EventSystem.current != null) target.Select();
    }
}
