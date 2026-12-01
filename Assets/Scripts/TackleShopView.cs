using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The walrus's tackle shop, the first screen of the Harbor: the animated shop scene on the left and the pinned equipment
/// board on the right (Rod / Reel / Hook category tabs, Gold, the selected item's sheet, the category's item cards and the
/// Purchase / Equip plank). It renders the controller's TackleShopRuntime and forwards purchase and equip commands to the
/// controller; it never decides prices, ownership or affordability. Space (or the on-screen prompt) hands off to the Harbor's
/// next step (the Black Market, then setting sail).
/// </summary>
public sealed class TackleShopView : MonoBehaviour
{
    /// <summary>One category tab: its resting and lifted paper, and the icon face that lifts with it.</summary>
    [Serializable]
    public sealed class Tab
    {
        public Button button;
        public GameObject restPaper, openPaper;
        public RectTransform face;
        public Image icon;
        public Sprite iconLit, iconDim;
    }

    /// <summary>One item card place on the board: the resting and lifted paper, the item face, and the lone pin shown when empty.</summary>
    [Serializable]
    public sealed class Card
    {
        public Button button;
        public GameObject restPaper, liftedPaper, pin;
        public RectTransform face;
        public Image art, coin;
        public TMP_Text price, state;
    }

    /// <summary>The pixel art for one catalogue item, matched by its stable id.</summary>
    [Serializable]
    public sealed class ItemArt
    {
        public string id;
        public Sprite card, preview;
    }

    [SerializeField] private Tab[] tabs = Array.Empty<Tab>();
    [SerializeField] private Card[] cards = Array.Empty<Card>();
    [SerializeField] private ItemArt[] itemArt = Array.Empty<ItemArt>();
    [SerializeField] private TMP_Text categoryLabel, goldLabel;
    [SerializeField] private Image previewArt, previewCoin;
    [SerializeField] private TMP_Text previewName, previewAbility, previewPrice, previewState;
    [SerializeField] private Button action, setOut;
    [SerializeField] private Image actionPlank;
    [SerializeField] private Sprite actionLit, actionDim;
    [SerializeField] private TMP_Text actionLabel;
    [Tooltip("Reference pixels a selected card or open tab lifts up and left off the board.")]
    [SerializeField] private float lift = 12;
    [SerializeField] private Color cream = new Color32(222, 211, 165, 255), brass = new Color32(238, 196, 102, 255), dimText = new Color32(150, 138, 122, 255);

    private FishingRunController controller;
    private Func<bool> continueToNextStep;
    private InputAction setOutAction;
    private EquipmentSlot category;
    private int selected;
    private string notice;
    private readonly List<TackleShopCatalog.Item> shown = new List<TackleShopCatalog.Item>();

    public bool IsOpen => gameObject.activeSelf;
    public EquipmentSlot Category => category;
    public TackleShopCatalog.Item SelectedItem => selected < shown.Count ? shown[selected] : null;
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

    /// <summary>Stops listening and drops the controller binding when hidden or unloaded.</summary>
    private void OnDisable() { setOutAction?.Disable(); }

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
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].button.onClick.RemoveAllListeners(); cards[i].button.onClick.AddListener(() => Select(index));
        }
        action.onClick.RemoveAllListeners(); action.onClick.AddListener(Activate);
        if (setOut != null) { setOut.onClick.RemoveAllListeners(); setOut.onClick.AddListener(SetOut); }
        ShowCategory(category);
    }

    /// <summary>Hides the shop (the expedition started); the next Harbor visit reopens it.</summary>
    public void Close() { gameObject.SetActive(false); controller = null; continueToNextStep = null; }

    /// <summary>Opens a category, selecting its equipped item when there is one, otherwise its first item.</summary>
    public void ShowCategory(EquipmentSlot slot)
    {
        if (controller?.TackleShop == null) return;
        category = slot; notice = null;
        Collect();
        var equipped = controller.TackleShop.GetEquipped(slot);
        selected = equipped != null ? Math.Max(0, shown.FindIndex(item => item.Id == equipped.Id)) : 0;
        Refresh();
        Focus(cards.Length > selected && selected < shown.Count ? cards[selected].button : tabs[(int)slot].button);
    }

    /// <summary>Selects an item card for inspection; nothing is bought or equipped.</summary>
    public void Select(int index)
    {
        if (index < 0 || index >= shown.Count || index == selected) return;
        selected = index; notice = null; Refresh();
    }

    /// <summary>Buys the selected item, or equips it when owned, through the controller's validated commands.</summary>
    public void Activate()
    {
        var shop = controller?.TackleShop; var item = SelectedItem;
        if (shop == null || item == null) return;
        if (!shop.Owns(item.Id)) controller.TryPurchaseEquipment(item.Id, out notice);
        else if (!shop.IsEquipped(item.Id)) controller.TryEquipEquipment(item.Id, out notice);
        Refresh();
    }

    /// <summary>Hands off to the Harbor's next step; the Harbor ignores it while another step is already open.</summary>
    public void SetOut()
    {
        if (!IsOpen || controller == null || controller.RunActive) return;
        continueToNextStep?.Invoke();
    }

    /// <summary>Re-reads Gold, ownership and the loadout (after a transaction or when the Harbor's wallet changes).</summary>
    public void Refresh()
    {
        var shop = controller?.TackleShop;
        if (shop == null) return;
        Collect();
        selected = Mathf.Clamp(selected, 0, Math.Max(0, shown.Count - 1));
        categoryLabel.text = Plural(category);
        goldLabel.text = controller.TotalGold.ToString();
        for (int i = 0; i < tabs.Length; i++)
        {
            bool open = i == (int)category;
            tabs[i].restPaper.SetActive(!open); tabs[i].openPaper.SetActive(open);
            tabs[i].face.anchoredPosition = open ? new Vector2(-lift, lift) : Vector2.zero;
            tabs[i].icon.sprite = open ? tabs[i].iconLit : tabs[i].iconDim;
        }
        for (int i = 0; i < cards.Length; i++) RefreshCard(cards[i], i, shop);
        var item = SelectedItem;
        bool has = item != null, owned = has && shop.Owns(item.Id), equipped = has && shop.IsEquipped(item.Id);
        previewArt.enabled = has; previewArt.sprite = has ? Art(item.Id)?.preview : null;
        previewName.text = has ? item.DisplayName.ToUpperInvariant() : "";
        previewAbility.text = has ? item.Description : "";
        previewCoin.enabled = has && !owned; previewPrice.gameObject.SetActive(has && !owned); previewState.gameObject.SetActive(owned);
        if (has) { previewPrice.text = item.Price.ToString(); previewState.text = equipped ? "EQUIPPED" : "OWNED"; }
        string reason = "";
        bool canAct = has && !controller.RunActive && (owned ? !equipped && shop.CanEdit : shop.CanPurchase(item.Id, controller.TotalGold, controller.RunActive, out reason));
        action.interactable = canAct;
        actionPlank.sprite = canAct ? actionLit : actionDim;
        actionLabel.color = canAct ? cream : dimText;
        actionLabel.text = !has ? "" : !shop.CanEdit ? "PROGRESS UNAVAILABLE" : equipped ? "EQUIPPED" : owned ? "EQUIP"
            : controller.TotalGold < item.Price ? "NEED " + (item.Price - controller.TotalGold) + " MORE" : "PURCHASE";
        if (!string.IsNullOrEmpty(notice) && !canAct && !equipped && !owned) actionLabel.text = notice.ToUpperInvariant();
        Wire();
    }

    /// <summary>
    /// Explicit keyboard/gamepad navigation over the visible board: tabs in a row, then the item cards in three columns, then
    /// the action plank; left from the board's first column reaches the Set Out prompt. Focus never leaves the shop.
    /// </summary>
    private void Wire()
    {
        var grid = new List<Selectable>();
        for (int i = 0; i < cards.Length && i < shown.Count; i++) grid.Add(cards[i].button);
        Selectable Card(int i) => i >= 0 && i < grid.Count ? grid[i] : null;
        Selectable openTab = tabs[(int)category].button, firstCard = Card(0), down = firstCard != null ? (Selectable)firstCard : action;
        for (int i = 0; i < tabs.Length; i++)
            Set(tabs[i].button, i > 0 ? tabs[i - 1].button : setOut, i < tabs.Length - 1 ? tabs[i + 1].button : null, null, down);
        for (int i = 0; i < grid.Count; i++)
        {
            int column = i % 3;
            Set(grid[i], column > 0 ? Card(i - 1) : setOut, column < 2 ? Card(i + 1) : null, i >= 3 ? Card(i - 3) : openTab, Card(i + 3) ?? action);
        }
        Set(action, setOut, null, grid.Count > 0 ? grid[Math.Min(grid.Count - 1, selected)] : openTab, null);
        if (setOut != null) Set(setOut, null, firstCard ?? openTab, null, null);
    }

    private static void Set(Selectable control, Selectable left, Selectable right, Selectable up, Selectable down)
    {
        if (control == null) return;
        control.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right, selectOnUp = up, selectOnDown = down };
    }

    /// <summary>One board place: the item's card (lifted when selected) with its price or ownership, or a bare pin.</summary>
    private void RefreshCard(Card card, int index, TackleShopRuntime shop)
    {
        bool has = index < shown.Count, lifted = has && index == selected;
        card.button.gameObject.SetActive(has); card.pin.SetActive(!has);
        if (!has) return;
        var item = shown[index]; bool owned = shop.Owns(item.Id), equipped = shop.IsEquipped(item.Id);
        card.restPaper.SetActive(!lifted); card.liftedPaper.SetActive(lifted);
        card.face.anchoredPosition = lifted ? new Vector2(-lift, lift) : Vector2.zero;
        card.art.sprite = Art(item.Id)?.card;
        card.coin.enabled = !owned; card.price.gameObject.SetActive(!owned); card.state.gameObject.SetActive(owned);
        card.price.text = item.Price.ToString();
        card.state.text = equipped ? "EQUIPPED" : "OWNED"; card.state.color = equipped ? brass : cream;
    }

    /// <summary>The current category's items in catalogue order.</summary>
    private void Collect()
    {
        shown.Clear();
        foreach (var item in controller.TackleShop.Catalog.Items) if (item.Slot == category && shown.Count < cards.Length) shown.Add(item);
    }

    private ItemArt Art(string id) => Array.Find(itemArt, art => art.id == id);

    private static string Plural(EquipmentSlot slot) => slot == EquipmentSlot.Rod ? "RODS" : slot == EquipmentSlot.Reel ? "REELS" : "HOOKS";

    /// <summary>Moves keyboard/gamepad focus to a shop control; explicit navigation keeps focus on the board.</summary>
    private static void Focus(Selectable target)
    {
        if (target != null && target.gameObject.activeInHierarchy && EventSystem.current != null) target.Select();
    }
}
