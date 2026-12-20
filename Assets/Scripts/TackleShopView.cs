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
/// Hooks rail with its raised active tab, the category's items hanging by their eyes on nails, and the brass purchase
/// button. The board has two arrangements. The hooks hang in one row exactly as the pack lays them out, with the EQUIPPED cloth under the equipped item, the gold marker under the selected one and the
/// parchment tooltip pointing at the inspected one. The rods and reels (and any category of more than three items) use the
/// compact six-slot board: a
/// tighter header, two rows of three, a small status under each item (its price, OWNED or EQUIPPED), gold triangles around
/// the selected item's status, and a fixed details panel below both rows naming the inspected item (or the
/// selected one). Pointing at an item, or reaching it with keyboard/gamepad navigation, inspects it; clicking (or
/// submitting) selects it for the button. The items swing on their nails (HangingItemSwing, tuned per arrangement) when
/// brushed, bought or equipped and pop when selected; buying and equipping play their flourishes (ShopStockEffects) and the
/// Gold count rolls down to a purchase's new balance. All of that is presentation only. It renders the controller's
/// TackleShopRuntime and forwards purchase and equip commands to the controller; it never decides prices, ownership or
/// affordability. Space (or the on-screen prompt) hands off to the Harbor's next step (the Black Market, then setting sail).
/// </summary>
public sealed class TackleShopView : MonoBehaviour
{
    /// <summary>One category tab: its hit area over the painted lettering on the rail.</summary>
    [Serializable]
    public sealed class Tab
    {
        public Button button;
    }

    /// <summary>One slot on the board: its stable hit area, the swing pivoted on the item's eye with the item on it, the nail
    /// (stem and head) drawn over the item, and the six-slot board's status under it (price, OWNED or EQUIPPED, and the
    /// selection triangles), which never rotates with the item.</summary>
    [Serializable]
    public sealed class Peg
    {
        public Button button;
        public TackleButtonFeedback feedback;
        public HangingItemSwing swing;
        public Image art, stem, nail;
        public Shadow artShadow, nailShadow;
        [Tooltip("The six-slot status, centred under the item; its parts are drawn about that centre.")]
        public RectTransform status;
        public GameObject owned;
        public CanvasGroup equipped;
        public RectTransform price, priceCoin;
        public TMP_Text priceAmount, priceShadow;
        public RectTransform selectLeft, selectRight;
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

    /// <summary>
    /// One arrangement of the board (board pixels, from the top left): where the tabs and slots are, how the nails and their
    /// hit areas sit, how far items may reach below their eyes (longer ones are scaled down), the nail head and shadows, how
    /// far items may swing, the details' highlight colour and the purchase caption's spans.
    /// </summary>
    [Serializable]
    public sealed class Arrangement
    {
        public float[] tabCenters = { 233, 524, 817 };
        [Tooltip("The tab centre the active tab is drawn at; it moves by the open tab's centre minus this.")]
        public float activeTabCenter = 817;
        public float[] slotCenters = { 187, 515, 861 };
        [Tooltip("Board y of the first row's nails, and how far below it the second row hangs.")]
        public float nailRow = 372, rowPitch = 430;
        [Tooltip("The furthest an item may reach below its eye; longer items are scaled down.")]
        public float reach = 360;
        [Tooltip("A slot's hit area: its width, its top's height above the nail and its height.")]
        public float slotWidth = 316, slotTopAboveNail = 32, slotHeight = 417;
        public Sprite nail;
        [Tooltip("The nail head's size; its top sits nailRise above the nail row.")]
        public Vector2 nailSize = new Vector2(40, 42);
        public float nailRise = 21;
        [Tooltip("The stem's width, and how far it runs past the item's eye.")]
        public float stemWidth = 22, stemPastEye = 12;
        [Tooltip("Drop shadows (right, down, black opacity) of the nail head and of the hanging item.")]
        public Vector3 nailShadow = new Vector3(3, 4, .6f), itemShadow = new Vector3(7, 10, .8f);
        [Tooltip("The largest swing (degrees), the draught's sway (degrees) and the selection pop's swell.")]
        public float maxAngle = 11, idleDegrees = .35f, popScale = .1f;
        public Color emphasis = new Color32(46, 98, 44, 255);
        [Tooltip("The purchase caption's span (button x) beside the price, and alone when the action has no price.")]
        public Vector2 labelSpan = new Vector2(62, 676), labelAloneSpan = new Vector2(86, 915);
    }

    /// <summary>A board element that sits differently in the two arrangements (its top-left anchored position and size in its
    /// parent, and its drop shadow: right, down, black opacity, none when the opacity is zero).</summary>
    [Serializable]
    public sealed class Placement
    {
        public RectTransform rect;
        public Vector2 oneRowPosition, oneRowSize, sixPosition, sixSize;
        public Shadow shadow;
        public Vector3 oneRowShadow, sixShadow;

        /// <summary>Moves the element to its place in an arrangement.</summary>
        public void Apply(bool six)
        {
            if (rect == null) return;
            rect.anchoredPosition = six ? sixPosition : oneRowPosition;
            rect.sizeDelta = six ? sixSize : oneRowSize;
            if (shadow != null) SetShadow(shadow, six ? sixShadow : oneRowShadow);
        }
    }

    [SerializeField] private Tab[] tabs = Array.Empty<Tab>();
    [SerializeField] private Peg[] pegs = Array.Empty<Peg>();
    [SerializeField] private ItemArt[] itemArt = Array.Empty<ItemArt>();
    [SerializeField] private TMP_Text goldLabel, goldShadow;
    [Header("Arrangements")]
    [SerializeField] private Arrangement oneRow = new Arrangement();
    [SerializeField] private Arrangement sixSlots = new Arrangement();
    [Tooltip("Categories laid out on the six-slot board whatever their size; any category of more than three items uses it too.")]
    [SerializeField] private EquipmentSlot[] sixSlotCategories = { EquipmentSlot.Rod, EquipmentSlot.Reel };
    [Tooltip("Everything that sits differently on the six-slot board (header, tabs, Gold, details and button).")]
    [SerializeField] private Placement[] placements = Array.Empty<Placement>();
    [SerializeField] private RectTransform activeTab;
    [Header("One row: moving marks (each drawn at the slot the pack shows it at)")]
    [SerializeField] private RectTransform equippedBadge;
    [SerializeField] private CanvasGroup equippedBadgeGroup;
    [SerializeField] private float equippedCenter = 187;
    [SerializeField] private RectTransform selectedMarker;
    [SerializeField] private float selectedCenter = 515;
    [Header("One row: tooltip")]
    [SerializeField] private RectTransform tip, tipPointer;
    [SerializeField] private float tipPointerCenter = 861;
    [Tooltip("The pointer's centre (board pixels, y up from the top) under the row.")]
    [SerializeField] private Vector2 tipPointerBelow = new Vector2(861.5f, -863);
    [Tooltip("How far the tooltip drops when the equipped item is inspected, so its pointer clears the cloth.")]
    [SerializeField] private float tipEquippedDrop = 26;
    [SerializeField] private TMP_Text tipName, tipPrice, tipDescription;
    [SerializeField] private Image tipCoin;
    [Tooltip("The price's span (board x) beside the coin, and alone when the item is owned.")]
    [SerializeField] private Vector2 tipPriceSpan = new Vector2(864, 985), tipStatusSpan = new Vector2(770, 985);
    [Header("Six slots: statuses and selection")]
    [Tooltip("Each slot's status centre, from its nail (x right, y down).")]
    [SerializeField] private Vector2[] statusOffsets = Array.Empty<Vector2>();
    [Tooltip("Widths of the OWNED and EQUIPPED statuses; the price's width follows its digits.")]
    [SerializeField] private float ownedWidth = 144, equippedWidth = 219;
    [Tooltip("The gap between a price's coin and its amount, and between a status and the selection triangles.")]
    [SerializeField] private float priceGap = 4, triangleGap = 5;
    [Tooltip("The selection triangles' top at rest, above the status centre (board px).")]
    [SerializeField] private float triangleTop = 19;
    [Tooltip("How far the selection triangles bob up and down (board px) and how long one bob takes (seconds).")]
    [SerializeField, Min(0)] private float triangleBob = 3, triangleBobSeconds = 1.1f;
    [Header("Purchase")]
    [SerializeField] private Button action, setOut;
    [SerializeField] private CanvasGroup actionFace;
    [SerializeField] private TMP_Text actionLabel, actionPrice;
    [SerializeField] private GameObject actionPriceGroup;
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
    /// <summary>The arrangement the board is laid out in: -1 before the first, 0 one row, 1 six slots.</summary>
    private int arranged = -1;
    private readonly List<TackleShopCatalog.Item> shown = new List<TackleShopCatalog.Item>();
    private readonly List<string> hung = new List<string>();

    public bool IsOpen => gameObject.activeSelf;
    public EquipmentSlot Category => category;
    public TackleShopCatalog.Item SelectedItem => selected >= 0 && selected < shown.Count ? shown[selected] : null;
    /// <summary>The item under the pointer or keyboard/gamepad focus, or null.</summary>
    public TackleShopCatalog.Item InspectedItem => inspected >= 0 && inspected < shown.Count ? shown[inspected] : null;
    /// <summary>The item the details describe: the inspected one, or on the six-slot board the selected one when none is.</summary>
    public TackleShopCatalog.Item DetailedItem => InspectedItem ?? (SixSlots ? SelectedItem : null);
    public Button Action => action;
    public string ActionText => actionLabel != null ? actionLabel.text : "";
    /// <summary>True while the open category is laid out on the six-slot board (the rods and reels, or more items than one
    /// row holds).</summary>
    public bool SixSlots => Array.IndexOf(sixSlotCategories, category) >= 0 || shown.Count > oneRow.slotCenters.Length;
    /// <summary>The arrangement the open category is laid out in.</summary>
    private Arrangement Current => SixSlots ? sixSlots : oneRow;
    /// <summary>Slots per row in the open arrangement.</summary>
    public int SlotsPerRow => Current.slotCenters.Length;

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
    private void OnDisable()
    {
        setOutAction?.Disable(); inspected = -1; goldRollStart = -1; if (tip != null) tip.gameObject.SetActive(false);
        BobTriangles(0);
    }

    /// <summary>Shows the shop for the controller's progression; continueTo is the Harbor's next step (the Black Market),
    /// which returns true when it took over.</summary>
    public void Open(FishingRunController owner, Func<bool> continueTo)
    {
        if (owner == null || owner.RunActive) return;
        controller = owner; continueToNextStep = continueTo; notice = null; arranged = -1;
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
    public void Close() { gameObject.SetActive(false); controller = null; continueToNextStep = null; hung.Clear(); arranged = -1; }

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
            else { Swing(selected, equipSwing); effects?.Equip(centre, SixSlots ? pegs[selected].equipped : equippedBadgeGroup); }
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
        BobTriangles(LandingScoreRush.ReducedMotionPreferred || triangleBobSeconds <= 0 ? 0
            : triangleBob * Mathf.Sin(2 * Mathf.PI * Time.unscaledTime / triangleBobSeconds));
        if (next != inspected) { inspected = next; ShowTip(); }
    }

    /// <summary>Re-reads Gold, ownership and the loadout (after a transaction or when the Harbor's wallet changes).</summary>
    public void Refresh()
    {
        var shop = controller?.TackleShop;
        if (shop == null) return;
        Collect();
        if (selected >= shown.Count) selected = -1;
        Arrange();
        if (goldRollStart < 0) SetGold(controller.TotalGold);
        else goldTo = controller.TotalGold;
        var layout = Current;
        if (activeTab != null && (int)category < layout.tabCenters.Length)
            activeTab.anchoredPosition = new Vector2(layout.tabCenters[(int)category] - layout.activeTabCenter, 0);
        for (int i = 0; i < pegs.Length; i++) RefreshPeg(pegs[i], i, shop);
        RefreshMarks(shop);
        RefreshAction(shop);
        ShowTip();
        Wire();
    }

    /// <summary>
    /// Lays the board out for the open category's arrangement when it changes: moves everything that sits differently (the
    /// header, tabs, Gold, details and button) and tunes how far the items swing, sway and pop.
    /// </summary>
    private void Arrange()
    {
        int next = SixSlots ? 1 : 0;
        if (next == arranged) return;
        arranged = next;
        foreach (var placement in placements) placement.Apply(next == 1);
        var layout = Current;
        foreach (var peg in pegs) peg.swing?.Tune(layout.maxAngle, layout.idleDegrees, layout.popScale);
    }

    /// <summary>
    /// One slot: the item hanging by its eye from the slot's nail (hidden when the category has no item here), shortened
    /// uniformly when it would reach past the arrangement's limit, its fixed hit area, the nail over it, and on the six-slot
    /// board its status underneath.
    /// </summary>
    private void RefreshPeg(Peg peg, int index, TackleShopRuntime shop)
    {
        bool has = index < shown.Count;
        peg.button.gameObject.SetActive(has);
        if (!has) return;
        var layout = Current;
        int perRow = layout.slotCenters.Length, row = index / perRow, column = index % perRow;
        var root = (RectTransform)peg.button.transform;
        float nail = layout.nailRow + row * layout.rowPitch;
        root.anchoredPosition = new Vector2(layout.slotCenters[column], -(nail - layout.slotTopAboveNail));
        root.sizeDelta = new Vector2(layout.slotWidth, layout.slotHeight);
        var art = Art(shown[index].Id);
        Vector2 size = art != null ? art.size : Vector2.zero, eye = art != null ? art.eye : Vector2.zero;
        float reach = size.y * (art != null ? art.pivot.y : 0);
        float scale = reach > layout.reach ? layout.reach / reach : 1;
        while (hung.Count <= index) hung.Add(null);
        if (hung[index] != shown[index].Id)
        {
            // A different item now hangs here (another category): it starts still, with its own pendulum pace.
            hung[index] = shown[index].Id;
            peg.swing?.Rehang(reach * scale);
        }
        peg.art.sprite = art?.sprite; peg.art.enabled = art?.sprite != null;
        if (peg.artShadow != null) SetShadow(peg.artShadow, layout.itemShadow);
        var swing = (RectTransform)peg.art.rectTransform.parent;
        swing.anchoredPosition = new Vector2(eye.x, -(layout.slotTopAboveNail + eye.y));
        peg.art.rectTransform.pivot = art != null ? art.pivot : new Vector2(.5f, .5f);
        peg.art.rectTransform.anchoredPosition = Vector2.zero;
        peg.art.rectTransform.sizeDelta = size * scale;
        // The stem runs from just under the nail head to just below the eye; the head sits on the nail row. Neither swings.
        var stem = peg.stem.rectTransform;
        stem.anchoredPosition = new Vector2(eye.x, -(layout.slotTopAboveNail + 2));
        stem.sizeDelta = new Vector2(layout.stemWidth, Mathf.Max(0, eye.y + layout.stemPastEye));
        var head = peg.nail.rectTransform;
        if (layout.nail != null) peg.nail.sprite = layout.nail;
        head.anchoredPosition = new Vector2(eye.x, -(layout.slotTopAboveNail - layout.nailRise));
        head.sizeDelta = layout.nailSize;
        if (peg.nailShadow != null) SetShadow(peg.nailShadow, layout.nailShadow);
        RefreshStatus(peg, index, shop);
    }

    /// <summary>
    /// The six-slot status under an item (hidden on the one-row board): EQUIPPED (the mint check and lettering, which take
    /// precedence), OWNED, or the coin and the live price centred together as one unit. The gold triangles point in at it
    /// from just outside, over any status, while the item is selected.
    /// </summary>
    private void RefreshStatus(Peg peg, int index, TackleShopRuntime shop)
    {
        if (peg.status == null) return;
        bool show = SixSlots && index < statusOffsets.Length;
        peg.status.gameObject.SetActive(show);
        if (!show) return;
        var offset = statusOffsets[index];
        peg.status.anchoredPosition = new Vector2(offset.x, -(Current.slotTopAboveNail + offset.y));
        var item = shown[index];
        bool equipped = shop.IsEquipped(item.Id), owned = shop.Owns(item.Id);
        peg.equipped.gameObject.SetActive(equipped);
        peg.owned.SetActive(owned && !equipped);
        peg.price.gameObject.SetActive(!owned);
        float width = equipped ? equippedWidth : ownedWidth;
        if (!owned)
        {
            string amount = item.Price.ToString();
            peg.priceAmount.text = amount; if (peg.priceShadow != null) peg.priceShadow.text = amount;
            float digits = Mathf.Ceil(peg.priceAmount.GetPreferredValues(amount).x), coin = peg.priceCoin.sizeDelta.x;
            width = coin + priceGap + digits;
            float left = -width / 2;
            peg.priceCoin.anchoredPosition = new Vector2(left, peg.priceCoin.anchoredPosition.y);
            foreach (var text in new[] { peg.priceAmount, peg.priceShadow })
            {
                if (text == null) continue;
                var rect = text.rectTransform; float shift = text == peg.priceShadow ? 2 : 0;
                rect.anchoredPosition = new Vector2(left + coin + priceGap + shift, rect.anchoredPosition.y);
                rect.sizeDelta = new Vector2(digits, rect.sizeDelta.y);
            }
        }
        bool chosen = index == selected;
        peg.selectLeft.gameObject.SetActive(chosen); peg.selectRight.gameObject.SetActive(chosen);
        if (chosen)
        {
            peg.selectLeft.anchoredPosition = new Vector2(-width / 2 - triangleGap - peg.selectLeft.sizeDelta.x, triangleTop);
            peg.selectRight.anchoredPosition = new Vector2(width / 2 + triangleGap, triangleTop);
        }
    }

    /// <summary>
    /// The one-row board's moving marks: the EQUIPPED cloth under the equipped item, and the gold marker under the selected
    /// one (hidden when the selected item is the equipped one, so it never overlaps the cloth). The six-slot board marks
    /// both in each item's status instead.
    /// </summary>
    private void RefreshMarks(TackleShopRuntime shop)
    {
        bool six = SixSlots, chosen = selected >= 0;
        int equipped = shown.FindIndex(item => shop.IsEquipped(item.Id));
        equippedBadge.gameObject.SetActive(!six && equipped >= 0);
        if (!six && equipped >= 0) equippedBadge.anchoredPosition = Mark(equipped, equippedCenter);
        selectedMarker.gameObject.SetActive(!six && chosen && selected != equipped);
        if (!six && chosen) selectedMarker.anchoredPosition = Mark(selected, selectedCenter);
    }

    /// <summary>Where a one-row mark drawn at a reference slot moves to for an item: across to its slot.</summary>
    private Vector2 Mark(int index, float referenceCenter) => new Vector2(oneRow.slotCenters[index % oneRow.slotCenters.Length] - referenceCenter, 0);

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
        Span(actionLabel.rectTransform, priced ? Current.labelSpan : Current.labelAloneSpan);
    }

    /// <summary>
    /// The item details: its name and ability, the amounts picked out in the arrangement's highlight colour. One row: the
    /// parchment tooltip for the inspected item, with its price (or whether it is owned or equipped), its body fixed while
    /// its pointer moves to the item, dropping a little for the equipped item so its pointer clears the cloth. Six slots: the
    /// fixed panel below both rows, for the inspected item or else the selected one, with no pointer and no price (each
    /// item's status shows that).
    /// </summary>
    private void ShowTip()
    {
        var item = DetailedItem; var shop = controller?.TackleShop;
        tip.gameObject.SetActive(item != null && shop != null);
        if (item == null || shop == null) return;
        bool six = SixSlots, owned = shop.Owns(item.Id), equipped = shop.IsEquipped(item.Id);
        tipName.text = item.DisplayName.ToUpperInvariant();
        tipDescription.text = Emphasize(item.Description);
        tipPointer.gameObject.SetActive(!six);
        tipPrice.gameObject.SetActive(!six);
        tipCoin.gameObject.SetActive(!six && !owned);
        if (six) { tip.anchoredPosition = Vector2.zero; return; }
        tipPrice.text = equipped ? "EQUIPPED" : owned ? "OWNED" : item.Price.ToString();
        Span(tipPrice.rectTransform, owned ? tipStatusSpan : tipPriceSpan);
        tip.anchoredPosition = new Vector2(0, -(equipped ? tipEquippedDrop : 0));
        float x = oneRow.slotCenters[inspected % oneRow.slotCenters.Length] - tipPointerCenter;
        tipPointer.anchoredPosition = new Vector2(tipPointerBelow.x + x, tipPointerBelow.y);
    }

    /// <summary>
    /// Bobs the selected item's triangles together by a vertical offset (board px, up positive) from their resting height;
    /// zero, with reduced motion or when the shop hides, leaves every slot's triangles at rest. Presentation only.
    /// </summary>
    private void BobTriangles(float offset)
    {
        foreach (var peg in pegs)
            foreach (var mark in new[] { peg.selectLeft, peg.selectRight })
                if (mark != null) mark.anchoredPosition = new Vector2(mark.anchoredPosition.x, triangleTop + (peg == SelectedPeg ? offset : 0));
    }

    /// <summary>The selected item's slot, or null.</summary>
    private Peg SelectedPeg => selected >= 0 && selected < pegs.Length ? pegs[selected] : null;

    /// <summary>Sets a drop shadow (right, down, black opacity); zero opacity turns it off.</summary>
    private static void SetShadow(Shadow shadow, Vector3 value)
    {
        shadow.enabled = value.z > 0;
        shadow.effectDistance = new Vector2(value.x, -value.y); shadow.effectColor = new Color(0, 0, 0, value.z);
    }

    /// <summary>Picks out an ability's signed amounts and percentages (+1, 50%, with "sale value" after them) in the tooltip's green.</summary>
    private string Emphasize(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string hex = ColorUtility.ToHtmlStringRGB(Current.emphasis);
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
