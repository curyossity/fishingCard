using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Routes the journal hub's presentation pages and delegates expedition lifecycle to the existing controller.</summary>
public sealed class JournalHarborFlow : MonoBehaviour
{
    [SerializeField] private GameObject hubContent;
    [SerializeField] private GameObject[] pages = Array.Empty<GameObject>();
    [SerializeField] private TMP_Text[] goldLabels = Array.Empty<TMP_Text>();
    [SerializeField] private FishingRunController controller;
    [SerializeField] private GameObject runCanvas;
    [SerializeField] private JournalResultModal resultModal;
    [SerializeField] private SlotTagPreparationView slotPreparation;
    [SerializeField] private TackleBlackMarketView blackMarket;
    [SerializeField] private TackleShopView shop;

    public bool HubVisible => hubContent != null && hubContent.activeSelf;
    public int CurrentPage { get; private set; }
    public FishingRunController Controller => controller;
    public SlotTagPreparationView SlotPreparation => slotPreparation;
    public TackleBlackMarketView BlackMarket => blackMarket;
    public TackleShopView Shop => shop;

    /// <summary>Opens the Harbor (and its first screen, the walrus's shop) before a run and opts the result modal into the hub
    /// return route.</summary>
    private void Awake()
    {
        if (controller == null || runCanvas == null || hubContent == null || pages.Length != 4)
            throw new InvalidOperationException("Journal Harbor requires its controller, run canvas and four authored pages.");
        if (resultModal != null) resultModal.BindHarborReturn(ReturnToHarbor);
        ReturnToHarbor();
    }

    /// <summary>Releases only this flow's optional result callback when its scene is unloaded.</summary>
    private void OnDestroy()
    {
        if (resultModal != null) resultModal.BindHarborReturn(null);
    }

    /// <summary>Moves between authored hub pages without purchasing equipment or changing the saved deck.</summary>
    public void Navigate(int page)
    {
        if (!HubVisible || page < 0 || page >= pages.Length) return;
        CurrentPage = page;
        for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == page);
        RefreshEconomy();
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            foreach (UnityEngine.UI.Button button in pages[page].GetComponentsInChildren<UnityEngine.UI.Button>())
                if (button.IsInteractable()) { button.Select(); break; }
        }
    }

    /// <summary>Refreshes the shared wallet and loadout captions after a shop transaction or page change.</summary>
    public void RefreshEconomy()
    {
        foreach (TMP_Text label in goldLabels) if (label != null) label.text = controller.TotalGold.ToString();
        GetComponentInChildren<JournalTackleShopView>(true)?.Refresh();
        if (shop != null && shop.IsOpen) shop.Refresh();
    }

    /// <summary>Returns from completed-run results to the shop, the Harbor's first screen; an active expedition cannot be
    /// silently abandoned.</summary>
    public void ReturnToHarbor()
    {
        if (controller == null || controller.RunActive) return;
        if (resultModal != null) resultModal.Hide();
        runCanvas.SetActive(false);
        hubContent.SetActive(true);
        Navigate(0);
        if (shop != null) shop.Open(controller, SetOutFromShop);
    }

    /// <summary>
    /// The shop's Set Out: opens the Black Market and through it Set Sail (with the slot machine backup, Prepare the Reels comes
    /// first). Ignored while preparation or the Black Market is already open, so a repeated key press cannot stack steps. The
    /// shop stays beneath them, so backing out returns to it.
    /// </summary>
    private bool SetOutFromShop()
    {
        if ((slotPreparation != null && slotPreparation.gameObject.activeInHierarchy) || (blackMarket != null && blackMarket.IsOpen)) return false;
        TryStartNewRun();
        return true;
    }

    /// <summary>Starts a fresh expedition from the Harbor's Set Sail button.</summary>
    public void StartNewRun() { TryStartNewRun(); }

    /// <summary>Starts exactly one run through the shared controller; duplicate clicks cannot reset an expedition.</summary>
    public bool TryStartNewRun()
    {
        if (!HubVisible || controller == null || controller.RunActive) return false;
        // With the Branching Descent there are no reel tags to prepare (Prepare the Reels stays as the slot machine's backup).
        if (controller.UsesDescentMap) { ContinueAfterPreparation(); return controller.RunActive; }
        if (controller.UsesSlotMachine && slotPreparation != null)
        {
            slotPreparation.Open(controller, ContinueAfterPreparation);
            return false;
        }
        return TryStartPreparedRun();
    }

    /// <summary>
    /// After the reels are prepared: opens the Black Market when it has offers (its Set Sail starts the expedition, its Back
    /// returns to the reels), otherwise sets sail directly. Returns true when it took over.
    /// </summary>
    private bool ContinueAfterPreparation()
    {
        if (!HubVisible || controller == null || controller.RunActive) return false;
        if (blackMarket != null && controller.TryOpenBlackMarket())
        {
            // Back returns to the step before: the shop with the Branching Descent, Prepare the Reels with the slot machine backup.
            blackMarket.Open(controller, TryStartPreparedRun, () => { if (!controller.UsesDescentMap) slotPreparation.Open(controller, ContinueAfterPreparation); });
            return true;
        }
        return TryStartPreparedRun();
    }

    /// <summary>Starts after an explicit Harbor tag-preparation confirmation, without reopening the preparation panel.</summary>
    private bool TryStartPreparedRun()
    {
        if (!HubVisible || controller == null || controller.RunActive) return false;
        runCanvas.SetActive(true);
        controller.StartRun();
        if (!controller.RunActive) { runCanvas.SetActive(false); return false; }
        hubContent.SetActive(false);
        if (shop != null) shop.Close();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        return true;
    }
}
