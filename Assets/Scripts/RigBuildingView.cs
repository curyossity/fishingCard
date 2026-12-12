using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>Projects new-species placement and automatic upgrade receipts into the approved independent Build screen.</summary>
public sealed class RigBuildingView : MonoBehaviour
{
    /// <summary>The signed Black Market contract's tab in the YOUR RIG cabinet.</summary>
    [SerializeField] private BlackMarketTracker contractTracker;
    [SerializeField] private TMP_Text heading, haul, details, message, previewLabel, emptyRig;
    [SerializeField] private TMP_Text creatureName, tags, levelLabel, levelDelta, saleLabel, previewCaption, railHeading;
    [SerializeField] private UnityEngine.UI.Image portrait, ropeTemplate;
    [SerializeField] private TMP_FontAsset displayFont;
    [SerializeField] private TackleRigCardView cardPrefab, railCardPrefab;
    [SerializeField] private RectTransform rigContent, railContent, selectionCaret;
    [SerializeField] private UnityEngine.UI.ScrollRect rigScroll, railScroll, detailsScroll;
    [SerializeField] private UnityEngine.UI.Button gapTemplate, commit;
    [SerializeField] private GameObject upgradeStatus;
    [SerializeField] private LandingStrikeFeedback strikeFeedback;
    [SerializeField] private RigCombinationPreview combinations;
    [SerializeField] private RigBuildPresentation buildFeedback;
    [SerializeField] private TMP_Text acquisitionStatus;
    [SerializeField] private Sprite socketIdle, socketSelected, socketBlocked;
    [Tooltip("Scale of the whole insertion rail (cards, ropes, sockets) inside the wooden recess, so each card and its clip fit below the recess's top edge.")]
    [SerializeField, Range(.5f, 1)] private float railScale = .85f;
    [Tooltip("How far (stage pixels) the scaled rail sits below the top of its viewport, clearing the recess's brass top edge.")]
    [SerializeField, Min(0)] private float railTop = 25;
    /// <summary>The rail ropes' drawn height and top (rail units): squashed from the art's 48 to thin the rope, and lowered so
    /// its ends still meet the clips.</summary>
    private const float RopeHeight = 38, RopeTop = -10;
    [SerializeField, Min(.1f)] private float upgradeFeedbackSeconds = 1.8f;
    /// <summary>Placement receipt length: card flight, then the haul counting up to its new value.</summary>
    [SerializeField, Min(.1f)] private float placementFeedbackSeconds = 1.05f;
    /// <summary>Haul count-up: delay after the receipt starts (placement waits for the card to land) and roll length.</summary>
    public const float PlacementCountAt = .34f, PlacementCountSeconds = .44f, UpgradeCountAt = .15f, UpgradeCountSeconds = .75f;
    private Coroutine haulCount;
    private Vector3 haulRestScale = Vector3.one;
    private readonly List<TackleRigCardView> rigCards = new List<TackleRigCardView>(), railCards = new List<TackleRigCardView>();
    private readonly List<UnityEngine.UI.Button> gaps = new List<UnityEngine.UI.Button>();
    private readonly List<UnityEngine.UI.Image> ropes = new List<UnityEngine.UI.Image>();
    private FishingRunController controller;
    private long occurrence = -1, revision = -1;
    private int selected = -1;
    /// <summary>The neighbour a devouring creature would eat at the selected gap (instance id), or -1.</summary>
    private int devourTarget = -1;
    private int[] devourCandidates = Array.Empty<int>();
    private bool upgrading;
    private bool placing, hasRailLayout;
    private Vector2 ghostDestination;
    private bool ShowingReceipt => upgrading || placing;
    private Coroutine feedback;
    private readonly InputAction move = new InputAction("Build position", InputActionType.Value, expectedControlType: "Axis");
    private readonly InputAction submit = new InputAction("Build commit", InputActionType.Button, "<Keyboard>/enter");
    private readonly InputAction switchPrey = new InputAction("Build switch prey", InputActionType.Button, "<Keyboard>/tab");

    /// <summary>Owns only Build input and fonts; the controller retains acquisition and progression ownership.</summary>
    private void Awake()
    {
        if (displayFont != null) MaterialReferenceManager.AddFontAsset(displayFont);
        move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
        move.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/dpad/left").With("Positive", "<Gamepad>/dpad/right");
        switchPrey.AddBinding("<Gamepad>/buttonNorth");
        move.performed += Move; submit.performed += Submit; switchPrey.performed += SwitchPrey; commit.onClick.AddListener(Commit);
    }
    /// <summary>Enables phase-local actions; upgrade feedback still rejects all placement commands.</summary>
    private void OnEnable() { move.Enable(); submit.Enable(); switchPrey.Enable(); }
    /// <summary>Stops cosmetic work and releases its input gate if a screen owner interrupts the display.</summary>
    private void OnDisable()
    {
        move.Disable(); submit.Disable(); switchPrey.Disable();
        if (feedback != null) { StopCoroutine(feedback); feedback = null; }
        StopHaulCount();
        long shown = occurrence; occurrence = revision = -1;
        if (ShowingReceipt && controller != null) controller.CompleteRigAcquisitionFeedback(shown);
        upgrading = placing = hasRailLayout = false;
        if(buildFeedback!=null)buildFeedback.Finish();
    }
    /// <summary>Releases the native input actions owned by this view.</summary>
    private void OnDestroy() { move.performed -= Move; submit.performed -= Submit; switchPrey.performed -= SwitchPrey; move.Dispose(); submit.Dispose(); switchPrey.Dispose(); }

    /// <summary>Whether Present would show Build for this state; lets the phase transition act before the switch.</summary>
    public static bool WouldShow(FishingRunController owner) => owner != null && owner.RunActive && !owner.LandingFeedbackPending && !owner.LandingOutcomePending
        && ((owner.RigUpgradeFeedbackVisible || owner.RigPlacementFeedbackVisible) && owner.LastRigAcquisition != null
            || owner.AwaitingRigPlacement && owner.PendingRigCreature != null);

    /// <summary>Displays a pending placement or an already committed upgrade without leaking the next Navigate screen.</summary>
    public void Present(FishingRunController owner)
    {
        controller = owner;
        bool upgrade = owner != null && owner.RigUpgradeFeedbackVisible && owner.LastRigAcquisition != null;
        bool placement = owner != null && owner.RigPlacementFeedbackVisible && owner.LastRigAcquisition != null;
        bool visible = WouldShow(owner);
        gameObject.SetActive(visible);
        if (!visible) return;
        if (contractTracker != null) contractTracker.Present(owner);
        long id = upgrade || placement ? owner.LastRigAcquisition.Occurrence : owner.BuildOccurrence;
        if (occurrence != id || revision != owner.Rig.Revision || upgrading != upgrade || placing != placement)
        {
            occurrence = id; revision = owner.Rig.Revision; upgrading = upgrade; placing = placement; selected = -1; devourTarget = -1;
            if (!ShowingReceipt)
                for (int i = owner.Rig.Members.Length; i >= 0; i--)
                    if (owner.Rig.CanInsert(owner.PendingRigCreature, i, out _)) { selected = i; break; }
            Refresh();
            rigScroll.verticalNormalizedPosition = 1;
            if(!ShowingReceipt)railScroll.horizontalNormalizedPosition = selected == owner.Rig.Members.Length ? 1 : 0;
            if (ShowingReceipt)
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                var target=railCards.First(c=>c.BoundInstance.InstanceId==owner.LastRigAcquisition.Member.InstanceId);
                Canvas.ForceUpdateCanvases();RevealPosition(((RectTransform)target.transform).anchoredPosition.x,((RectTransform)target.transform).rect.width);
                if(buildFeedback!=null)buildFeedback.BeginReceipt(owner.LastRigAcquisition,target,railCardPrefab,portrait.rectTransform,ropes);
                feedback = StartCoroutine(CompleteFeedback(id));
                StopHaulCount(); haulCount = StartCoroutine(CountHaul(owner.LastRigAcquisition, upgrading));
            }
            else if (EventSystem.current != null && selected >= 0) GapFocus(selected).Select();
        }
        if (!string.IsNullOrEmpty(owner.BuildFailure)) TackleBuildTypography.SetText(message, owner.BuildFailure);
    }

    /// <summary>Leaves upgrade acquisition automatic and advances its cosmetic feedback on an unscaled clock.</summary>
    private IEnumerator CompleteFeedback(long id)
    {
        yield return new WaitForSecondsRealtime(upgrading ? upgradeFeedbackSeconds : placementFeedbackSeconds);
        feedback = null;
        StopHaulCount();
        if(buildFeedback!=null)buildFeedback.Finish();
        if (controller != null) controller.CompleteRigAcquisitionFeedback(id);
    }

    /// <summary>
    /// Rolls the haul plaque and the HAUL CHANGE readout from the receipt's previous haul to its committed haul once the creature
    /// has attached, ticking as it climbs and punching when it lands. Display only: both values come from the frozen receipt.
    /// </summary>
    private IEnumerator CountHaul(RigAcquisitionReceipt receipt, bool upgrade)
    {
        bool reduced = buildFeedback != null && buildFeedback.ReducedMotion;
        float at = upgrade || reduced ? UpgradeCountAt : PlacementCountAt, length = upgrade ? UpgradeCountSeconds : PlacementCountSeconds;
        haulRestScale = haul.rectTransform.localScale;
        double started = Time.realtimeSinceStartupAsDouble, lastTick = -1; int shown = receipt.PreviousHaul;
        ShowHaul(receipt, shown);
        while (true)
        {
            float age = (float)(Time.realtimeSinceStartupAsDouble - started), u = (age - at) / length;
            int value = TackleHaulCount.Value(receipt.PreviousHaul, receipt.Haul, u);
            if (value != shown)
            {
                shown = value; ShowHaul(receipt, value);
                if (Time.realtimeSinceStartupAsDouble - lastTick >= .05) { lastTick = Time.realtimeSinceStartupAsDouble; if (buildFeedback != null) buildFeedback.HaulTick(1 + Mathf.Clamp01(u) * .25f); }
            }
            float punch = reduced ? 1 : TackleHaulCount.Punch(age - at - length);
            haul.rectTransform.localScale = haulRestScale * punch;
            if (u >= 1 && punch == 1) break;
            yield return null;
        }
        haulCount = null;
    }

    private void ShowHaul(RigAcquisitionReceipt receipt, int value)
    {
        TackleBuildTypography.SetText(haul, "HAUL " + value);
        TackleBuildTypography.SetText(previewLabel, receipt.PreviousHaul + " > " + value);
    }

    /// <summary>Stops the count-up and leaves the plaque on the committed value at its authored scale.</summary>
    private void StopHaulCount()
    {
        if (haulCount != null) { StopCoroutine(haulCount); haulCount = null; }
        if (haul != null) haul.rectTransform.localScale = haulRestScale;
        var receipt = controller != null ? controller.LastRigAcquisition : null;
        if (receipt != null && ShowingReceipt) ShowHaul(receipt, receipt.Haul);
    }

    /// <summary>Uses actual projected sale values and current-level effects, never the example values printed in a mockup.</summary>
    private void Refresh()
    {
        var receipt = controller.LastRigAcquisition;
        var creature = ShowingReceipt ? receipt.Member.Definition : controller.PendingRigCreature;
        var members = ShowingReceipt ? receipt.Members : controller.Rig.Members;
        int projected = controller.Rig.HaulValue; string error = null; CardInstance[] preview = Array.Empty<CardInstance>();
        devourCandidates = !ShowingReceipt && selected >= 0 ? controller.Rig.DevourCandidates(creature, selected) : Array.Empty<int>();
        if (Array.IndexOf(devourCandidates, devourTarget) < 0) devourTarget = devourCandidates.Length > 0 ? devourCandidates[0] : -1;
        bool valid = !ShowingReceipt && selected >= 0 && controller.Rig.TryPreview(creature, selected, out preview, out projected, out error, controller.PendingCatchSize, controller.PendingCatchDepthFactor, devourTarget);
        var displayed = ShowingReceipt ? receipt.Member : valid ? preview.First(m => string.Equals(m.Definition.UniqueId, creature.UniqueId, StringComparison.OrdinalIgnoreCase)) : CardInstance.CreateRigCreature(-1, creature);
        string biome = ShowingReceipt ? receipt.BiomeName : controller.CurrentBiome?.GetDepthTier(controller.CurrentDepth)?.DisplayName ?? controller.CurrentBiome?.DisplayName ?? "Waters";
        TackleBuildTypography.SetText(heading, biome.ToUpperInvariant() + " / BUILD");
        TackleBuildTypography.SetText(haul, "HAUL " + (ShowingReceipt ? receipt.Haul : controller.Rig.HaulValue));
        TackleBuildTypography.SetText(creatureName, creature.DisplayName.ToUpperInvariant() + (upgrading ? " UPGRADED" : placing ? " ATTACHED" : " LANDED"));
        TackleBuildTypography.SetText(tags, string.Join(" / ", creature.Tags).ToUpperInvariant());
        TackleBuildTypography.SetText(levelLabel, upgrading ? "LV " + receipt.PreviousLevel + " > " + displayed.Level : "LV 1");
        TackleBuildTypography.SetText(levelDelta, upgrading ? "+1" : "");
        TackleBuildTypography.SetText(saleLabel, displayed.HaulValueContribution.ToString());
        string description = RigAbilityText.Describe(displayed.PrimaryAbility, displayed.Level);
        if (displayed.PrimaryAbility.Effects.Count == 1 && displayed.PrimaryAbility.Effects[0].Kind == RigAbilityKind.LandingMultiplier)
        {
            var effect = displayed.PrimaryAbility.Effects[0];
            description = description.Replace(" strikes gain ", " strikes gain\n");
            if (effect.Count == RigPositionCount.ContiguousOther && !string.IsNullOrEmpty(effect.Tag)) description = description.Replace(" " + effect.Tag + " creature.", "\n" + effect.Tag + " creature.");
            description = description.Replace("<color=", "<font=\"" + displayFont.name + "\"><size=23><color=").Replace("</color>", "</color></size></font>");
        }
        TackleBuildTypography.SetText(details, description);
        float rulesWidth = detailsScroll.viewport.rect.width;
        float rulesHeight = Mathf.Max(detailsScroll.viewport.rect.height, details.GetPreferredValues(description, rulesWidth, float.PositiveInfinity).y);
        detailsScroll.content.sizeDelta = new Vector2(rulesWidth, rulesHeight);
        ((RectTransform)details.transform.parent).sizeDelta = new Vector2(rulesWidth, rulesHeight);
        details.rectTransform.sizeDelta = new Vector2(rulesWidth, rulesHeight);
        TackleBuildTypography.SetText(details, description); detailsScroll.verticalNormalizedPosition = 1;
        portrait.sprite = creature.EncounterArtwork ?? creature.Artwork; portrait.enabled = portrait.sprite != null;
        TackleBuildTypography.SetText(previewCaption, ShowingReceipt ? "HAUL CHANGE" : "HAUL PREVIEW");
        TackleBuildTypography.SetText(previewLabel, ShowingReceipt ? receipt.PreviousHaul + " > " + receipt.Haul : controller.Rig.HaulValue + " > " + projected);
        TackleBuildTypography.SetText(railHeading, ShowingReceipt ? "YOUR RIG" : "CHOOSE INSERTION POINT");
        commit.gameObject.SetActive(!ShowingReceipt); commit.interactable = valid; upgradeStatus.SetActive(ShowingReceipt);
        if(acquisitionStatus!=null)TackleBuildTypography.SetText(acquisitionStatus,upgrading?"UPGRADED":"ATTACHED");
        message.gameObject.SetActive(!ShowingReceipt);
        emptyRig.gameObject.SetActive(members.Length == 0);
        RefreshCabinet(members);
        RefreshRail(members, creature, valid ? preview : null);
        var before=ShowingReceipt?receipt.PreviousMembers:members;var after=valid?preview:members;
        if(buildFeedback!=null)buildFeedback.ShowChanges(railCards,RigBuildChange.Compare(before,after));
        var pendingFace=buildFeedback!=null&&buildFeedback.Ghost!=null&&buildFeedback.Ghost.gameObject.activeSelf?((TackleCardTooltipSource)buildFeedback.Ghost.InspectionTarget).FaceBounds:portrait.rectTransform;
        if (combinations != null) combinations.Bind(before, after, railCards, pendingFace, !ShowingReceipt && valid ? displayed.InstanceId : -1);
        if (strikeFeedback != null) strikeFeedback.Present(controller.LastLandingStrike, rigCards, false);
        string placement = selected == 0 ? "Before " + (members.Length > 0 ? members[0].Definition.DisplayName : creature.DisplayName)
            : selected > 0 && selected <= members.Length ? "After " + members[selected - 1].Definition.DisplayName : "Choose a position";
        if (valid && devourTarget >= 0)
            placement += " · devours " + members.First(m => m.InstanceId == devourTarget).Definition.DisplayName + (devourCandidates.Length > 1 ? " (Tab or click to switch)" : "");
        TackleBuildTypography.SetText(message, upgrading ? creature.DisplayName + " +1 level" : valid ? placement : error ?? "No legal insertion position");
    }

    /// <summary>Pools the unchanged ordered rig and extends the cabinet scroll beyond three cards.</summary>
    private void RefreshCabinet(CardInstance[] members)
    {
        while (rigCards.Count < members.Length) rigCards.Add(Instantiate(cardPrefab, rigContent));
        var tags = RigRuntime.ReadTags(members);
        for (int i = 0; i < rigCards.Count; i++)
        {
            rigCards[i].gameObject.SetActive(i < members.Length);
            if (i >= members.Length) continue;
            rigCards[i].Bind(members[i], false, tags[i]); rigCards[i].SetColumnLink(i == 0);
            ((RectTransform)rigCards[i].transform).anchoredPosition = new Vector2(0, -20 - i * TackleRigCardView.ColumnPitch);
        }
        rigContent.sizeDelta = new Vector2(315, Mathf.Max(825, 40 + members.Length * TackleRigCardView.ColumnPitch));
    }

    /// <summary>
    /// Fits independent cards, ropes and insertion targets inside the housing's built-in wooden recess, scrolling longer uncapped
    /// rigs. The rail is laid out in its own units and drawn at railScale, railTop below the viewport's top, so each card's clip
    /// sits inside the recess; the ropes hang behind the cards, drawn RopeHeight tall (thinner than the art's own proportions).
    /// </summary>
    private void RefreshRail(CardInstance[] members, CardDefinition creature, CardInstance[] preview)
    {
        int count = members.Length;bool hasGhost=buildFeedback!=null&&preview!=null&&!ShowingReceipt;
        int displayedCount=count+(hasGhost?1:0);
        railContent.localScale = new Vector3(railScale, railScale, 1);
        float width = Mathf.Max(ViewportWidth, displayedCount * 304 + 106), first = (width - (displayedCount * 304 - 83)) * .5f - 3;
        while (railCards.Count < count) { var created = Instantiate(railCardPrefab, railContent); created.Clicked += ChoosePrey; railCards.Add(created); }
        while (gaps.Count <= count) gaps.Add(Instantiate(gapTemplate, railContent));
        while (ropes.Count < Mathf.Max(0, displayedCount - 1)) ropes.Add(Instantiate(ropeTemplate, railContent));
        for (int i = 0; i < ropes.Count; i++)
        {
            ropes[i].gameObject.SetActive(i < displayedCount - 1);
            if (i < displayedCount - 1) { ropes[i].rectTransform.anchoredPosition = new Vector2(first + 110 + i * 304, RopeTop); ropes[i].rectTransform.sizeDelta = new Vector2(304, RopeHeight); }
        }
        var committedTags = RigRuntime.ReadTags(members); var previewTags = preview == null ? null : RigRuntime.ReadTags(preview);
        for (int i = 0; i < railCards.Count; i++)
        {
            var card = railCards[i]; card.gameObject.SetActive(i < count); if (i >= count) continue;
            // A creature the pending placement would devour is absent from the preview: it keeps its committed face, darkened.
            var projectedMember = preview == null ? members[i] : preview.FirstOrDefault(m => m.InstanceId == members[i].InstanceId);
            int projectedIndex = preview == null ? i : Array.IndexOf(preview, projectedMember);
            card.Bind(projectedMember ?? members[i], preview != null, projectedMember == null ? committedTags[i] : (preview == null ? committedTags : previewTags)[projectedIndex]);
            card.SetDevoured(projectedMember == null);
            var targetPosition=new Vector2(first+(i+(hasGhost&&i>=selected?1:0))*304,-27);
            if(buildFeedback!=null)buildFeedback.Place((RectTransform)card.transform,targetPosition,hasRailLayout&&!ShowingReceipt);else ((RectTransform)card.transform).anchoredPosition=targetPosition;
            card.SetClipVisible(true);
            card.SetAcquiredHighlight(false);
        }
        if(hasGhost)
        {
            var pending=preview.First(m=>m.Definition.UniqueId==creature.UniqueId);var ghost=buildFeedback.ShowGhost(railCardPrefab,railContent,pending);
            ghostDestination=new Vector2(first+selected*304,-27);buildFeedback.Place((RectTransform)ghost.transform,ghostDestination,hasRailLayout);
        }
        else if(buildFeedback!=null)buildFeedback.HideGhost();
        for (int i = 0; i < gaps.Count; i++)
        {
            var gap = gaps[i]; gap.gameObject.SetActive(!ShowingReceipt && i <= count); if (ShowingReceipt || i > count) continue;
            int position = i; float x = count == 0&&!hasGhost ? (width - 70) * .5f : hasGhost&&i==selected ? first+i*304-84
                : i==count ? first+(displayedCount-1)*304+238 : first+(i+(hasGhost&&i>selected?1:0))*304-84;
            bool legal = controller.Rig.CanInsert(creature, i, out _);
            ((RectTransform)gap.transform).anchoredPosition = new Vector2(x, -85);
            bool occupied = hasGhost && i == selected;
            gap.interactable = legal && !occupied;
            var socket = gap.GetComponent<UnityEngine.UI.Image>();
            socket.enabled = !occupied;
            socket.sprite = !legal ? socketBlocked : i == selected ? socketSelected : socketIdle;
            gap.onClick.RemoveAllListeners(); gap.onClick.AddListener(() => Select(position));
            gap.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit, selectOnDown = commit,
                selectOnUp = count > 0 ? railCards[Mathf.Min(i,count-1)].InspectionTarget : null };
            if (i == selected) selectionCaret.anchoredPosition = new Vector2(x, -55);
        }
        selectionCaret.gameObject.SetActive(!ShowingReceipt && selected >= 0 && !hasGhost);
        if (!ShowingReceipt && selected >= 0) commit.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit,
            selectOnUp = gaps.Take(count + 1).Where(gap => gap.IsInteractable()).OrderBy(gap => Mathf.Abs(gaps.IndexOf(gap) - selected)).FirstOrDefault() };
        // Layering: the ropes at the back, behind the cards (and the ghost); the sockets and then the caret on top.
        foreach (var rope in ropes) rope.transform.SetAsFirstSibling();
        foreach (var gap in gaps) gap.transform.SetAsLastSibling();
        selectionCaret.SetAsLastSibling(); railContent.sizeDelta = new Vector2(width, 223);
        railContent.anchoredPosition = new Vector2(railContent.anchoredPosition.x, -railTop);
        hasRailLayout=true;
        for (int i = 0; i < count; i++)
        {
            var target = railCards[i].InspectionTarget;
            if (target != null) target.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnLeft = i > 0 ? railCards[i-1].InspectionTarget : rigCards[i].InspectionTarget,
                selectOnRight = i+1 < count ? railCards[i+1].InspectionTarget : null,
                selectOnDown = !ShowingReceipt ? GapFocus(Mathf.Min(i,count)) : null, selectOnUp = rigCards[i].InspectionTarget };
            target = rigCards[i].InspectionTarget;
            if (target != null) target.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? rigCards[i-1].InspectionTarget : null, selectOnDown = i+1 < count ? rigCards[i+1].InspectionTarget : commit,
                selectOnRight = railCards[i].InspectionTarget };
        }
    }

    /// <summary>Changes the preview only and scrolls the selected native target into view.</summary>
    private void Select(int position)
    {
        if (ShowingReceipt) return;
        bool moved = selected != position;
        if (moved && buildFeedback != null) buildFeedback.PreviewChanged();
        bool moveFocus = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gaps[position].gameObject;
        selected = position; Refresh(); Canvas.ForceUpdateCanvases();
        // The ghost moving to another gap tugs the line where it lands.
        if (moved && buildFeedback != null && buildFeedback.Ghost != null) buildFeedback.WiggleRopes(ropes, ghostDestination.x + 110.5f, .6f);
        var rect = (RectTransform)gaps[position].transform;
        if(buildFeedback!=null&&buildFeedback.Ghost!=null)
        {
            float start=ghostDestination.x-(position>0?304:84),end=ghostDestination.x+221+(position<controller.Rig.Members.Length?304:0);
            RevealPosition(start,end-start);
        }
        else RevealPosition(rect.anchoredPosition.x,rect.rect.width);
        if (moveFocus) GapFocus(position).Select();
    }
    /// <summary>Keeps native focus on a visible command when the ghost occupies and hides its insertion socket.</summary>
    private UnityEngine.UI.Selectable GapFocus(int position) => gaps[position].IsInteractable() ? gaps[position] : commit;
    /// <summary>Reveals the selected candidate and its insertion socket without scrolling the committed cabinet.</summary>
    private void RevealPosition(float x,float width)
    {
        // Positions are rail units; the content's anchored position is in viewport pixels, railScale per rail unit.
        float left=-railContent.anchoredPosition.x/railScale;
        if(x<left)left=x;
        else if(x+width>left+ViewportWidth)left=x+width-ViewportWidth;
        railContent.anchoredPosition = new Vector2(-railScale*Mathf.Clamp(left, 0, Mathf.Max(0, railContent.rect.width - ViewportWidth)), -railTop);
    }
    /// <summary>The rail viewport's width in rail units.</summary>
    private float ViewportWidth => railScroll.viewport.rect.width / railScale;
    /// <summary>Cycles only legal gaps, preserving the committed members' relative order.</summary>
    private void Move(InputAction.CallbackContext context)
    {
        if (controller == null || ShowingReceipt || !gameObject.activeInHierarchy || !OwnsInputFocus()) return;
        int step = context.ReadValue<float>() > 0 ? 1 : -1, length = controller.Rig.Members.Length + 1;
        for (int offset = 1; offset <= length; offset++)
        {
            int next = (selected + step * offset + length * 2) % length;
            if (controller.Rig.CanInsert(controller.PendingRigCreature, next, out _)) { Select(next); GapFocus(next).Select(); break; }
        }
    }
    /// <summary>Shares the guarded placement command with pointer/touch controls.</summary>
    private void Submit(InputAction.CallbackContext context) { if (!ShowingReceipt && gameObject.activeInHierarchy && OwnsInputFocus()) Commit(); }
    /// <summary>Leaves settings and unrelated native surfaces in control of keyboard focus.</summary>
    private bool OwnsInputFocus()
    {
        var focused = EventSystem.current?.currentSelectedGameObject;
        return focused == null || focused.transform.IsChildOf(transform) && focused.GetComponent<TackleCardTooltipSource>() == null && focused.GetComponent<LandingContributionView>() == null;
    }
    /// <summary>Submits only the landed occurrence and rig revision that produced this preview, with the chosen prey.</summary>
    private void Commit()
    {
        if (controller == null || ShowingReceipt || !commit.interactable) return;
        controller.TryCommitRigPlacement(occurrence, revision, selected, devourTarget);
    }

    /// <summary>Makes a clicked neighbour the devouring creature's prey; other clicks keep their inspection behaviour.</summary>
    private void ChoosePrey(TackleRigCardView card)
    {
        if (controller == null || ShowingReceipt || card.BoundInstance == null) return;
        int id = card.BoundInstance.InstanceId;
        if (Array.IndexOf(devourCandidates, id) < 0 || id == devourTarget) return;
        devourTarget = id; Refresh(); WigglePrey();
    }

    /// <summary>Choosing which neighbour the newcomer devours tugs the line at that neighbour.</summary>
    private void WigglePrey()
    {
        var prey = railCards.FirstOrDefault(c => c.gameObject.activeSelf && c.BoundInstance != null && c.BoundInstance.InstanceId == devourTarget);
        if (prey != null && buildFeedback != null) buildFeedback.WiggleRopes(ropes, ((RectTransform)prey.transform).anchoredPosition.x + 110.5f, .45f);
    }

    /// <summary>Switches the prey between the two neighbours of the selected gap.</summary>
    private void SwitchPrey(InputAction.CallbackContext context)
    {
        if (controller == null || ShowingReceipt || !gameObject.activeInHierarchy || devourCandidates.Length < 2) return;
        devourTarget = devourCandidates[(Array.IndexOf(devourCandidates, devourTarget) + 1) % devourCandidates.Length]; Refresh(); WigglePrey();
    }
}
