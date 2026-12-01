using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Extends a standard Unity Button transition to child graphics such as an icon and runtime label.
/// </summary>
[AddComponentMenu("")]
public sealed class LinkedGraphicButton : Button
{
    private Graphic[] linkedGraphics = Array.Empty<Graphic>();
    private Color[] linkedBaseColors = Array.Empty<Color>();

    /// <summary>
    /// Registers child graphics that must follow this button's visual state.
    /// </summary>
    public void SetLinkedGraphics(params Graphic[] graphics)
    {
        linkedGraphics = graphics ?? Array.Empty<Graphic>();
        linkedBaseColors = new Color[linkedGraphics.Length];

        for (int i = 0; i < linkedGraphics.Length; i++)
        {
            linkedBaseColors[i] = linkedGraphics[i] == null ? Color.white : linkedGraphics[i].color;
        }

        DoStateTransition(currentSelectionState, true);
    }

    /// <summary>
    /// Applies the configured ColorBlock transition to both the plate and registered child graphics.
    /// </summary>
    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);

        Color stateColor = state switch
        {
            SelectionState.Normal => colors.normalColor,
            SelectionState.Highlighted => colors.highlightedColor,
            SelectionState.Pressed => colors.pressedColor,
            SelectionState.Selected => colors.selectedColor,
            SelectionState.Disabled => colors.disabledColor,
            _ => Color.white
        };
        float duration = instant ? 0f : colors.fadeDuration;

        for (int i = 0; i < linkedGraphics.Length; i++)
        {
            Graphic graphic = linkedGraphics[i];
            if (graphic == null)
            {
                continue;
            }

            Color baseColor = linkedBaseColors[i];
            Color targetColor = new Color(
                baseColor.r * stateColor.r * colors.colorMultiplier,
                baseColor.g * stateColor.g * colors.colorMultiplier,
                baseColor.b * stateColor.b * colors.colorMultiplier,
                baseColor.a * stateColor.a);
            graphic.CrossFadeColor(targetColor, duration, true, true);
        }
    }
}

public enum FishingRunSection
{
    Background,
    TopNavigation,
    MainContent,
    TechniqueHand
}

/// <summary>Provides the actual animated wavy stencil used by the encounter-card transition.</summary>
[AddComponentMenu("")]
[RequireComponent(typeof(Mask))]
public sealed class WaveWipeMaskGraphic : MaskableGraphic
{
    private const int SegmentCount = 56;
    private const float WaveAmplitude = 20f;
    private const float WaveCycles = 3f;

    private float progress;
    private float wavePhase;
    private bool keepAreaBelowWave;
    private Mask stencilMask;

    protected override void Awake()
    {
        base.Awake();
        stencilMask = GetComponent<Mask>();
        stencilMask.showMaskGraphic = false;
        raycastTarget = false;
    }

    /// <summary>Updates which side of the moving wave remains visible through the stencil.</summary>
    public void SetWipe(float normalizedProgress, float phase, bool keepBelow, bool active)
    {
        if (stencilMask == null)
        {
            stencilMask = GetComponent<Mask>();
            stencilMask.showMaskGraphic = false;
        }

        progress = Mathf.Clamp01(normalizedProgress);
        wavePhase = phase;
        keepAreaBelowWave = keepBelow;
        stencilMask.enabled = active;
        enabled = active;
        if (active)
        {
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vertexHelper)
    {
        vertexHelper.Clear();
        Rect rect = rectTransform.rect;
        float waveEnvelope = Mathf.Sin(progress * Mathf.PI);

        for (int segment = 0; segment <= SegmentCount; segment++)
        {
            float normalizedX = segment / (float)SegmentCount;
            float x = Mathf.Lerp(rect.xMin, rect.xMax, normalizedX);
            float wave = Mathf.Sin((normalizedX * WaveCycles * Mathf.PI * 2f) + wavePhase);
            float boundary = Mathf.Lerp(rect.yMax, rect.yMin, progress)
                + (wave * WaveAmplitude * waveEnvelope);
            float outerEdge = keepAreaBelowWave ? rect.yMin : rect.yMax;

            AddMaskVertex(vertexHelper, x, outerEdge);
            AddMaskVertex(vertexHelper, x, boundary);
        }

        for (int segment = 0; segment < SegmentCount; segment++)
        {
            int current = segment * 2;
            int next = (segment + 1) * 2;
            vertexHelper.AddTriangle(current, next + 1, next);
            vertexHelper.AddTriangle(current, current + 1, next + 1);
        }
    }

    private static void AddMaskVertex(VertexHelper vertexHelper, float x, float y)
    {
        vertexHelper.AddVert(new Vector3(x, y), Color.white, Vector2.zero);
    }
}

public sealed class FishingRunView : MonoBehaviour
{
    private sealed class EncounterPresentationSnapshot
    {
        public CardDefinition Card { get; }
        public int Weight { get; }
        public int Value { get; }
        public bool InformationHidden { get; }
        public bool IdentityHidden { get; }

        public EncounterPresentationSnapshot(
            CardDefinition card,
            int weight,
            int value,
            bool informationHidden, bool identityHidden = false)
        {
            Card = card;
            Weight = weight;
            Value = value;
            InformationHidden = informationHidden;
            IdentityHidden = identityHidden;
        }
    }

    [Header("Creature Card Art")]
    [SerializeField] private CreatureCardView creatureCardPrefab;
    [SerializeField] private Sprite fallbackCreatureCardFace;
    [SerializeField] private Sprite rarityHookSprite;

    [Header("Top Navigation Art")]
    [SerializeField] private Sprite regionPlaqueSprite;
    [SerializeField] private Sprite depthPlaqueSprite;
    [SerializeField] private Sprite deckPlaqueSprite;
    [SerializeField] private Sprite compassIconSprite;
    [SerializeField] private Sprite deckIconSprite;
    [SerializeField] private Sprite settingsIconSprite;
    [SerializeField] private TMP_FontAsset navigationFont;
    [SerializeField] private TMP_FontAsset bodyFont;

    [Header("Right Status Art")]
    [SerializeField] private Sprite rightStatusOuterSprite;
    [SerializeField] private Sprite rightStatusDepthSprite;
    [SerializeField] private Sprite rightStatusTensionSprite;
    [SerializeField] private Sprite depthTrackSprite;
    [SerializeField] private Sprite depthNodeActiveSprite;
    [SerializeField] private Sprite depthNodeInactiveSprite;
    [SerializeField] private Sprite tensionTrackSprite;
    [SerializeField] private Sprite tensionFillTealSprite;
    [SerializeField] private Sprite tensionFillCoralSprite;
    [SerializeField] private Sprite descendPlateSprite;
    [SerializeField] private Sprite descendIconSprite;
    [SerializeField] private Sprite releasePlateSprite;
    [SerializeField] private Sprite releaseIconSprite;
    [SerializeField] private Sprite surfacePlateSprite;
    [SerializeField] private Sprite surfaceIconSprite;

    [Header("Stable Layout Regions")]
    [SerializeField] private RectTransform backgroundRegion;
    [SerializeField] private RectTransform topNavigationBar;
    [SerializeField] private RectTransform mainContent;
    [SerializeField] private RectTransform catchRigPanel;
    [SerializeField] private RectTransform encounterPanel;
    [UnityEngine.Serialization.FormerlySerializedAs("rarityTimingView")]
    [SerializeField] private EncounterTimingView encounterTimingView;
    [SerializeField] private SlotMachineView slotMachineView;
    [Tooltip("The Navigate phase's Branching Descent map; replaces the slot machine when the controller has a descent profile.")]
    [SerializeField] private DescentMapView descentMapView;
    [SerializeField] private LandingChallengeView landingChallengeView;
    [SerializeField] private RigBuildingView rigBuildingView;
    [SerializeField] private TacklePhaseTransition phaseTransition;
    private bool suppressLegacySurfaceTransition;

    [SerializeField] private RectTransform runControlsPanel;
    [SerializeField] private RectTransform techniqueHand;
    [SerializeField] private Canvas tooltipLayer;
    [SerializeField] private Canvas transitionLayer;
    [SerializeField] private Canvas modalLayer;

    [Header("Independent Section Visibility")]
    [SerializeField] private CanvasGroup backgroundGroup;
    [SerializeField] private CanvasGroup topNavigationGroup;
    [SerializeField] private CanvasGroup mainContentGroup;
    [SerializeField] private CanvasGroup techniqueHandGroup;
    [SerializeField] private FishingRunHudPresentation hudPresentation;
    [SerializeField] private CreatureChoicePresentation choicePresentation;

    private static readonly Color AccentColor = new Color(0.24f, 0.74f, 0.70f, 1f);
    private static readonly Color SurfaceColor = new Color(0.88f, 0.67f, 0.25f, 1f);
    private static readonly Color ReleaseColor = new Color(0.78f, 0.32f, 0.28f, 1f);
    private static readonly Color MutedTextColor = new Color(0.65f, 0.71f, 0.73f, 1f);

    private CreatureEffectChoiceView creatureEffectChoiceView;
    private RectTransform gameplayRoot;
    private TMP_Text biomeText;
    private TMP_Text depthText;
    private TMP_Text deckText;
    private RectTransform depthZoneRowsRoot;
    private Image depthTrackImage;
    private GameObject[] depthZoneRows = Array.Empty<GameObject>();
    private Image[] depthZoneNodeImages = Array.Empty<Image>();
    private TMP_Text[] depthZoneNameTexts = Array.Empty<TMP_Text>();
    private TMP_Text[] depthZoneRangeTexts = Array.Empty<TMP_Text>();
    private TMP_Text tensionText;
    private Image tensionFill;
    private RectTransform encounterRegion;
    private CreatureCardView encounterCardView;
    private bool openingTransitionActive;
    private Transform openingRestParent;
    private RectTransform encounterCardMotionRoot;
    private CanvasGroup encounterCardCanvasGroup;
    private WaveWipeMaskGraphic encounterCardWipeMask;
    private RectMask2D encounterCardSoftMask;
    private CreatureCardView standbyEncounterCardView;
    private RectTransform standbyEncounterCardMotionRoot;
    private CanvasGroup standbyEncounterCardCanvasGroup;
    private WaveWipeMaskGraphic standbyEncounterCardWipeMask;
    private RectMask2D standbyEncounterCardSoftMask;
    private Coroutine encounterTransitionCoroutine;
    private Coroutine surfaceTransitionCoroutine;
    private Button descendButton;
    private Button releaseButton;
    private Button surfaceButton;
    private Button settingsButton;
    private TMP_Text releaseButtonText;
    private Func<bool> descendAction;
    private Func<bool> releaseAction;
    private Func<bool> surfaceAction;
    private Font uiFont;
    private bool? lastRunActive;
    private bool hasPresentedEncounter;
    private int lastPresentedDepth;
    private bool latestCanDescend;
    private bool latestCanChooseEncounterRole;
    private bool latestCanSurface;
    private TMP_Text trailPreviewText;

    /// <summary>Shows learned trail information outside the card face, independently of concealment.</summary>
    public void SetTrailPreview(string preview)
    {
        EnsureLayout();
        if (hudPresentation != null) { hudPresentation.SetTrailPreview(preview); return; }
        if (trailPreviewText == null)
        {
            GameObject obj = CreateUiObject("Encounter Trail Preview", encounterPanel != null ? encounterPanel : gameplayRoot);
            trailPreviewText = obj.AddComponent<TextMeshProUGUI>();
            trailPreviewText.font = bodyFont; trailPreviewText.fontSize = 18f;
            trailPreviewText.enableAutoSizing = true;
            trailPreviewText.fontSizeMin = 14f; trailPreviewText.fontSizeMax = 18f;
            trailPreviewText.alignment = TextAlignmentOptions.Center;
            trailPreviewText.color = new Color(0.92f, 0.85f, 0.65f, 1f);
            trailPreviewText.raycastTarget = false;
            RectTransform rect = trailPreviewText.rectTransform;
            rect.anchorMin = new Vector2(0.05f, 0f); rect.anchorMax = new Vector2(0.95f, 0.08f);
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        }
        trailPreviewText.text = preview ?? string.Empty;
        trailPreviewText.gameObject.SetActive(!string.IsNullOrEmpty(preview));
    }
    private readonly List<EncounterPresentationSnapshot> encounterHistory = new List<EncounterPresentationSnapshot>();

    private const float EncounterTransitionDuration = 0.7f;
    private const float EncounterTransitionOvershoot = 40f;
    private const int EncounterFadeSoftness = 64;
    private const float EncounterWaveFadeOverlap = 20f;
    private const float SurfaceMinimumTransitionDuration = 0.28f;
    private const float SurfaceTransitionAcceleration = 0.82f;

    public RectTransform BackgroundRegion => backgroundRegion;
    public RectTransform TopNavigationBar => topNavigationBar;
    public RectTransform MainContent => mainContent;
    public RectTransform CatchRigPanel => catchRigPanel;
    public RectTransform EncounterPanel => encounterPanel;
    public RectTransform RunControlsPanel => runControlsPanel;
    public RectTransform TechniqueHand => techniqueHand;
    public Canvas TooltipLayer => tooltipLayer;
    public Canvas TransitionLayer => transitionLayer;
    public Canvas ModalLayer => modalLayer;
    public bool IsSurfaceTransitionPlaying => surfaceTransitionCoroutine != null;
    public bool IsEncounterTransitionPlaying => encounterTransitionCoroutine != null;
    public EncounterEffectChoice SelectedEncounterEffectChoice => encounterCardView == null
        ? EncounterEffectChoice.None
        : encounterCardView.SelectedEffectChoice;
    public event Action SettingsRequested;
    public event Action SurfaceTransitionCompleted;
    public event Action EncounterTransitionCompleted;
    public event Action<EncounterEffectChoice> EncounterEffectChoiceChanged;

    /// <summary>Forwards hidden timing state without substituting a card or executing encounter rules.</summary>
    public void SetTiming(EncounterTiming timing, Func<long, bool> stop, BiomeDefinition biome, int depth)
    { if (encounterTimingView != null) encounterTimingView.Present(timing, stop, biome, depth); }

    /// <summary>Renders Discover commands independently of the retired tag-timing instrument.</summary>
    public void SetSlotMachine(FishingRunController controller)
    { if (slotMachineView != null) slotMachineView.Present(controller); }

    /// <summary>Renders the Navigate map while the run waits for a route choice.</summary>
    public void SetDescentMap(FishingRunController controller)
    { if (descentMapView != null) descentMapView.Present(controller); }

    public bool IsSlotMachineAnimating => slotMachineView != null && slotMachineView.IsAnimating;
    public bool HasRigBuildingPresentation => rigBuildingView != null;
    public bool HasLandingRushPresentation => isActiveAndEnabled && landingChallengeView != null && landingChallengeView.HasRushPresentation;
    /// <summary>Lets the controller hold Landing for the creature entrance only when a view can actually show it.</summary>
    public bool HasLandingRevealPresentation => isActiveAndEnabled && landingChallengeView != null && landingChallengeView.HasRevealPresentation;
    /// <summary>Lets the controller hold the Landed/Escaped beat only when a view can actually show it.</summary>
    public bool HasLandingOutcomePresentation => isActiveAndEnabled && landingChallengeView != null && landingChallengeView.HasOutcomePresentation;

    /// <summary>Seconds an incoming Tackle phase spends behind the phase transition; zero when none is installed.</summary>
    public float PhaseTransitionLead => phaseTransition != null ? phaseTransition.LeadSeconds : 0;
    public bool IsPhaseTransitionPlaying => phaseTransition != null && phaseTransition.IsPlaying;

    /// <summary>
    /// Called before the phase views refresh: when the visible Tackle phase is about to change between Navigate (or the Discover
    /// backup), Landing and Build,
    /// snapshots the outgoing canvas so the transition can play over the switch. Harbor entries and run endings cut as before.
    /// </summary>
    public void PreparePhaseChange(FishingRunController controller)
    {
        if (phaseTransition == null || controller == null) return;
        var shown = VisiblePhase(); if (shown == null) return;
        var next = descentMapView != null && descentMapView.WouldShow(controller) ? (Component)descentMapView
            : slotMachineView != null && slotMachineView.WouldShow(controller) && !LandingChallengeView.WouldShow(controller) ? (Component)slotMachineView
            : LandingChallengeView.WouldShow(controller) ? landingChallengeView
            : RigBuildingView.WouldShow(controller) ? rigBuildingView : null;
        if (next == null || next == shown) return;
        var canvas = shown.GetComponent<Canvas>(); var stage = shown.transform.Find("1920x1080 Stage") as RectTransform;
        phaseTransition.Begin(canvas, stage);
    }

    /// <summary>The Tackle phase canvas currently on screen, preferring the topmost when several overlap for a frame.</summary>
    private Component VisiblePhase()
    {
        if (landingChallengeView != null && landingChallengeView.gameObject.activeInHierarchy) return landingChallengeView;
        if (rigBuildingView != null && rigBuildingView.gameObject.activeInHierarchy) return rigBuildingView;
        if (slotMachineView != null && slotMachineView.gameObject.activeInHierarchy) return slotMachineView;
        if (descentMapView != null && descentMapView.gameObject.activeInHierarchy) return descentMapView;
        return null;
    }

    /// <summary>Displays the plain landing increment and bypasses obsolete ascent presentation for redesigned run endings.</summary>
    public void SetLanding(FishingRunController controller)
    {
        suppressLegacySurfaceTransition = controller != null && controller.UsesLandingChallenge;
        if (landingChallengeView != null) landingChallengeView.Present(controller);
        if (rigBuildingView != null) rigBuildingView.Present(controller);
    }

    /// <summary>Waits for the current timing instrument's exit, with immediate completion when no view is configured.</summary>
    public bool HasCompletedTimingExit(long occurrence)
    { return encounterTimingView == null || encounterTimingView.HasCompletedExit(occurrence); }

    /// <summary>Waits for the current instrument to enter, with immediate readiness when no view is configured.</summary>
    public bool HasCompletedTimingEntrance(long occurrence)
    { return encounterTimingView == null || encounterTimingView.HasCompletedEntrance(occurrence); }

    /// <summary>Displays controller-owned role selection without generating a second choice event.</summary>
    public void SetEncounterRoleSelection(EncounterEffectChoice choice)
    { if (encounterCardView != null) encounterCardView.SelectEffectChoice(choice, false); }

    public bool SupportsEncounterStatFeedback => encounterCardView != null && encounterCardView.SupportsStatFeedback;

    /// <summary>Supplies current stat provenance independently of animation and encounter history snapshots.</summary>
    public void SetEncounterStatInspection(CardInstance preview, int occurrenceId)
    { if (encounterCardView != null) encounterCardView.SetStatInspection(preview, occurrenceId); }

    /// <summary>Updates only the current slot after controller-owned role selection has been applied.</summary>
    public void PresentEncounterStatFeedback(EncounterStatFeedback feedback)
    {
        if (encounterCardView == null) return;
        encounterCardView.PresentStatFeedback(feedback);
        encounterCardView.SetStatFeedbackPaused(IsEncounterTransitionPlaying);
    }

    /// <summary>Shows a runtime-owned creature choice above the existing gameplay composition.</summary>
    public void ShowCreatureEffectChoice(string title, string prompt, string[] labels, string[] details, Sprite[] portraits, Action<int> select)
    {
        EnsureLayout();
        if (choicePresentation != null) { choicePresentation.Show(title, prompt, labels, details, portraits, select); return; }
        if (creatureEffectChoiceView == null)
        {
            Transform parent = modalLayer != null ? modalLayer.transform : transform;
            GameObject obj = CreateUiObject("Creature Effect Choice", parent);
            creatureEffectChoiceView = obj.AddComponent<CreatureEffectChoiceView>();
            creatureEffectChoiceView.Initialize(bodyFont);
        }

        creatureEffectChoiceView.transform.SetAsLastSibling();
        creatureEffectChoiceView.Show(title, prompt, labels, details, portraits, select);
    }

    /// <summary>Dismisses creature-choice presentation after the runtime queue is resolved.</summary>
    public void HideCreatureEffectChoice()
    {
        if (choicePresentation != null) { choicePresentation.Hide(); return; }
        creatureEffectChoiceView?.Hide();
    }

    /// <summary>
    /// Builds the runtime gameplay composition before its first state refresh.
    /// </summary>
    private void Awake()
    {
        EnsureLayout();
    }

    /// <summary>
    /// Redraws the run location, encounter, and permanent action controls from current run state.
    /// </summary>
    public void Refresh(
        bool runActive,
        BiomeDefinition biome,
        int depth,
        CardDefinition encounter,
        int resolvedEncounterWeight,
        int resolvedEncounterValue,
        bool encounterInformationHidden,
        int lineCapacity,
        int currentLineLoad,
        int remainingDeckCount,
        int selectedCatchIndex,
        bool canDescend,
        bool canRelease,
        bool canSurface,
        Func<bool> descendAction,
        Func<bool> releaseAction,
        Func<bool> surfaceAction,
        bool encounterIdentityHidden = false,
        int? currentHaulValue = 0,
        bool? canChooseEncounterRole = null)
    {
        EnsureLayout();
        this.descendAction = descendAction;
        this.releaseAction = releaseAction;
        this.surfaceAction = surfaceAction;
        bool runStateChanged = !lastRunActive.HasValue || lastRunActive.Value != runActive;
        if (runStateChanged)
        {
            lastRunActive = runActive;
            if (runActive)
            {
                CancelSurfaceTransition();
                SetRunContentVisible(true);
                hasPresentedEncounter = false;
                encounterHistory.Clear();
            }
            else if (encounterHistory.Count > 0 && !suppressLegacySurfaceTransition)
            {
                BeginSurfaceTransition();
                return;
            }
            else
            {
                SetRunContentVisible(false);
            }
        }

        if (!runActive)
        {
            if (surfaceTransitionCoroutine != null)
            {
                return;
            }

            CancelEncounterTransition();
            hasPresentedEncounter = false;
            SetRunContentVisible(false);
            return;
        }

        biomeText.text = biome == null ? "UNCHARTED WATERS" : biome.DisplayName.ToUpperInvariant();
        depthText.text = $"DEPTH  {Mathf.Max(0, depth)} m";
        deckText.text = $"DECK  {Mathf.Max(0, remainingDeckCount)}";
        if (hudPresentation != null) hudPresentation.Refresh(biome, depth, currentLineLoad, lineCapacity, remainingDeckCount, currentHaulValue);
        else { RefreshDepthZones(biome, depth); RefreshTension(currentLineLoad, lineCapacity); }

        bool shouldTransitionEncounter = hasPresentedEncounter && depth > lastPresentedDepth;
        RecordEncounterPresentation(
            encounter,
            resolvedEncounterWeight,
            resolvedEncounterValue,
            encounterInformationHidden,
            shouldTransitionEncounter,
            encounterIdentityHidden);
        if (shouldTransitionEncounter)
        {
            BeginEncounterTransition(
                encounter,
                resolvedEncounterWeight,
                resolvedEncounterValue,
                encounterInformationHidden, encounterIdentityHidden);
        }
        else
        {
            if (!hasPresentedEncounter && IsCatchCard(encounter))
            {
                encounterCardView.SelectEffectChoice(EncounterEffectChoice.None, false);
            }

            encounterCardView.SetCard(
                encounter,
                resolvedEncounterWeight,
                resolvedEncounterValue,
                encounterInformationHidden, encounterIdentityHidden);
        }

        hasPresentedEncounter = true;
        lastPresentedDepth = depth;

        latestCanDescend = canDescend;
        latestCanChooseEncounterRole = canChooseEncounterRole ?? canDescend;
        descendButton.interactable = canDescend && encounterTransitionCoroutine == null;
        if (releaseButton != null) { releaseButton.interactable = false; releaseButton.gameObject.SetActive(false); }
        if (releaseButtonText != null) releaseButtonText.text = selectedCatchIndex >= 0
            ? $"RELEASE CATCH {selectedCatchIndex + 1:00}"
            : "RELEASE";
        latestCanSurface = canSurface;
        surfaceButton.interactable = canSurface && encounterTransitionCoroutine == null;
        RefreshAuthoredRoleInput();
    }

    /// <summary>
    /// Creates the stable gameplay regions and their reusable controls once.
    /// </summary>
    private void EnsureLayout()
    {
        if (gameplayRoot != null)
        {
            return;
        }

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (mainContent != null)
        {
            gameplayRoot = mainContent;
        }
        else
        {
            GameObject rootObject = CreateUiObject("Fishing Run View", transform);
            gameplayRoot = rootObject.GetComponent<RectTransform>();
            SetAnchoredRect(gameplayRoot, Vector2.zero, Vector2.one, 0f, 0f, 0f, 0f);
        }

        if (hudPresentation != null)
        {
            biomeText = hudPresentation.BiomeText; depthText = hudPresentation.DepthText; deckText = hudPresentation.DeckText;
            descendButton = hudPresentation.DescendButton; surfaceButton = hudPresentation.SurfaceButton; settingsButton = hudPresentation.SettingsButton;
            descendButton.onClick.AddListener(InvokeDescend); surfaceButton.onClick.AddListener(InvokeSurface); settingsButton.onClick.AddListener(InvokeSettings);
            CreateEncounterCard();
            return;
        }
        CreateLocationHeader();
        CreateEncounterCard();
        CreateCoreActions();
        if (topNavigationBar != null)
        {
            topNavigationBar.SetAsLastSibling();
        }
    }

    /// <summary>
    /// Creates the three supplied navigation plaques and their runtime-owned labels.
    /// </summary>
    private void CreateLocationHeader()
    {
        RectTransform parent = topNavigationBar != null ? topNavigationBar : gameplayRoot;
        GameObject headerObject = CreateUiObject("Location Header", parent);
        RectTransform headerRect = headerObject.GetComponent<RectTransform>();
        if (topNavigationBar != null)
        {
            SetAnchoredRect(headerRect, Vector2.zero, Vector2.one, 0f, 0f, 0f, 0f);
        }
        else
        {
            SetAnchoredRect(headerRect, new Vector2(0f, 0.9259259f), Vector2.one, 0f, 0f, 0f, 0f);
        }

        biomeText = CreateNavigationPlaque(
            "Region Plaque",
            headerRect,
            regionPlaqueSprite,
            new Vector2(0f, 0.5f),
            new Vector2(92f, 0f),
            new Vector2(520f, 64f),
            TextAlignmentOptions.Center,
            30f,
            navigationFont,
            FontWeight.Regular);
        depthText = CreateNavigationPlaque(
            "Depth Plaque",
            headerRect,
            depthPlaqueSprite,
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(395f, 62f),
            TextAlignmentOptions.Center,
            28f,
            bodyFont,
            FontWeight.Bold);
        deckText = CreateNavigationPlaque(
            "Deck Plaque",
            headerRect,
            deckPlaqueSprite,
            new Vector2(1f, 0.5f),
            new Vector2(-96f, 0f),
            new Vector2(245f, 60f),
            TextAlignmentOptions.Center,
            27f,
            bodyFont,
            FontWeight.Bold);

        CreateNavigationIcon(
            "Region Compass Icon",
            headerRect,
            compassIconSprite,
            new Vector2(0f, 0.5f),
            new Vector2(20f, 0f),
            new Vector2(0f, 0.5f),
            new Vector2(56f, 56f));

        RectTransform deckPlaqueRect = deckText.rectTransform.parent as RectTransform;
        CreateNavigationIcon(
            "Deck Icon",
            deckPlaqueRect,
            deckIconSprite,
            new Vector2(0f, 0.5f),
            new Vector2(34f, 0f),
            new Vector2(0.5f, 0.5f),
            new Vector2(46f, 46f));
        deckText.rectTransform.offsetMin = new Vector2(68f, 10f);

        settingsButton = CreateSettingsButton(headerRect);
    }

    /// <summary>
    /// Creates a non-interactive navigation icon without assigning gameplay meaning to it.
    /// </summary>
    private static Image CreateNavigationIcon(
        string objectName,
        RectTransform parent,
        Sprite sprite,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 pivot,
        Vector2 size)
    {
        GameObject iconObject = CreateUiObject(objectName, parent);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = anchor;
        iconRect.anchorMax = anchor;
        iconRect.pivot = pivot;
        iconRect.anchoredPosition = anchoredPosition;
        iconRect.sizeDelta = size;
        Image icon = AddImage(iconObject, Color.white);
        icon.sprite = sprite;
        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;
        return icon;
    }

    /// <summary>
    /// Creates the settings command surface and forwards activation without owning settings behavior.
    /// </summary>
    private Button CreateSettingsButton(RectTransform parent)
    {
        GameObject buttonObject = CreateUiObject("Settings Button", parent);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(1f, 0.5f);
        buttonRect.anchorMax = new Vector2(1f, 0.5f);
        buttonRect.pivot = new Vector2(1f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(-16f, 0f);
        buttonRect.sizeDelta = new Vector2(58f, 58f);

        Image icon = AddImage(buttonObject, Color.white);
        icon.sprite = settingsIconSprite;
        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;
        icon.raycastTarget = true;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = icon;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.90f, 0.90f, 0.90f, 1f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.68f, 0.68f, 0.68f, 1f);
        colors.disabledColor = new Color(0.38f, 0.38f, 0.38f, 0.55f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(InvokeSettings);
        return button;
    }

    /// <summary>
    /// Forwards the settings request to a future settings controller or modal owner.
    /// </summary>
    private void InvokeSettings()
    {
        SettingsRequested?.Invoke();
    }

    /// <summary>Lets authored role controls honor parent locks while transitions retain exclusive input ownership.</summary>
    private void RefreshAuthoredRoleInput()
    {
        if (hudPresentation == null || encounterCardCanvasGroup == null) return;
        bool available = latestCanChooseEncounterRole && encounterTransitionCoroutine == null && surfaceTransitionCoroutine == null;
        encounterCardCanvasGroup.interactable = available; encounterCardCanvasGroup.blocksRaycasts = available;
        if (standbyEncounterCardCanvasGroup != null) { standbyEncounterCardCanvasGroup.interactable = false; standbyEncounterCardCanvasGroup.blocksRaycasts = false; }
    }

    /// <summary>
    /// Creates one fixed-size supplied plaque with an independent TextMeshPro runtime label.
    /// </summary>
    private TMP_Text CreateNavigationPlaque(
        string objectName,
        RectTransform parent,
        Sprite sprite,
        Vector2 anchor,
        Vector2 anchoredPosition,
        Vector2 size,
        TextAlignmentOptions alignment,
        float fontSize,
        TMP_FontAsset font,
        FontWeight fontWeight)
    {
        GameObject plaqueObject = CreateUiObject(objectName, parent);
        RectTransform plaqueRect = plaqueObject.GetComponent<RectTransform>();
        plaqueRect.anchorMin = anchor;
        plaqueRect.anchorMax = anchor;
        plaqueRect.pivot = anchor.x < 0.5f
            ? new Vector2(0f, 0.5f)
            : anchor.x > 0.5f
                ? new Vector2(1f, 0.5f)
                : new Vector2(0.5f, 0.5f);
        plaqueRect.anchoredPosition = anchoredPosition;
        plaqueRect.sizeDelta = size;

        Image plaqueImage = AddImage(plaqueObject, Color.white);
        plaqueImage.sprite = sprite;
        plaqueImage.type = Image.Type.Simple;

        GameObject labelObject = CreateUiObject("Label", plaqueRect);
        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        label.font = font != null ? font : TMP_Settings.defaultFontAsset;
        label.fontSize = fontSize;
        label.fontStyle = FontStyles.Normal;
        label.fontWeight = fontWeight;
        label.alignment = alignment;
        label.color = new Color(0.075f, 0.12f, 0.12f, 1f);
        label.enableAutoSizing = true;
        label.fontSizeMin = 18f;
        label.fontSizeMax = fontSize;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.raycastTarget = false;
        ConfigureDisplayTypography(label);
        SetAnchoredRect(label.rectTransform, Vector2.zero, Vector2.one, 28f, 10f, -28f, -10f);
        return label;
    }

    /// <summary>
    /// Creates the portrait creature card used as the complete current Encounter presentation.
    /// </summary>
    private void CreateEncounterCard()
    {
        RectTransform parent = encounterPanel != null ? encounterPanel : gameplayRoot;
        GameObject regionObject = CreateUiObject("Current Encounter Region", parent);
        RectTransform regionRect = regionObject.GetComponent<RectTransform>();
        if (encounterPanel != null)
        {
            SetAnchoredRect(regionRect, Vector2.zero, Vector2.one, 12f, 12f, -12f, -12f);
        }
        else
        {
            SetAnchoredRect(regionRect, new Vector2(0.02f, 0.44f), new Vector2(0.39f, 0.91f), 0f, 0f, 0f, 0f);
        }

        if (creatureCardPrefab == null)
        {
            Debug.LogError("FishingRunView requires a serialized CreatureCardView prefab.", this);
            return;
        }

        encounterRegion = regionRect;
        CreateEncounterCardSlot(
            "Current Encounter",
            regionRect,
            out encounterCardView,
            out encounterCardMotionRoot,
            out encounterCardCanvasGroup,
            out encounterCardWipeMask,
            out encounterCardSoftMask);
        CreateEncounterCardSlot(
            "Standby Encounter",
            regionRect,
            out standbyEncounterCardView,
            out standbyEncounterCardMotionRoot,
            out standbyEncounterCardCanvasGroup,
            out standbyEncounterCardWipeMask,
            out standbyEncounterCardSoftMask);
        standbyEncounterCardMotionRoot.gameObject.SetActive(false);
    }

    /// <summary>Creates one reusable card slot so encounter transitions do not allocate during play.</summary>
    private void CreateEncounterCardSlot(
        string slotName,
        RectTransform parent,
        out CreatureCardView cardView,
        out RectTransform motionRoot,
        out CanvasGroup canvasGroup,
        out WaveWipeMaskGraphic wipeMask,
        out RectMask2D softMask)
    {
        GameObject motionObject = CreateUiObject(slotName + " Motion Root", parent);
        motionRoot = motionObject.GetComponent<RectTransform>();
        SetAnchoredRect(motionRoot, Vector2.zero, Vector2.one, 0f, 0f, 0f, 0f);
        canvasGroup = motionObject.AddComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        softMask = motionObject.AddComponent<RectMask2D>();
        softMask.softness = new Vector2Int(0, EncounterFadeSoftness);
        softMask.enabled = false;

        GameObject wipeObject = CreateUiObject("Wavy Wipe Root", motionRoot);
        RectTransform wipeRect = wipeObject.GetComponent<RectTransform>();
        SetAnchoredRect(wipeRect, Vector2.zero, Vector2.one, 0f, 0f, 0f, 0f);
        wipeObject.AddComponent<CanvasRenderer>();
        wipeMask = wipeObject.AddComponent<WaveWipeMaskGraphic>();
        wipeMask.SetWipe(0f, 0f, true, false);

        cardView = Instantiate(creatureCardPrefab, wipeRect);
        cardView.name = slotName + " Card";
        RectTransform cardRect = cardView.GetComponent<RectTransform>();
        SetAnchoredRect(cardRect, Vector2.zero, Vector2.one, 0f, 0f, 0f, 0f);
        AspectRatioFitter aspectRatio = cardView.gameObject.AddComponent<AspectRatioFitter>();
        aspectRatio.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspectRatio.aspectRatio = CreatureCardView.ReferenceAspectRatio;
        cardView.Initialize(fallbackCreatureCardFace, rarityHookSprite);
        cardView.EffectChoiceChanged += HandleEncounterEffectChoiceChanged;

    }

    private void HandleEncounterEffectChoiceChanged(
        CreatureCardView source,
        EncounterEffectChoice choice)
    {
        if (source == encounterCardView)
        {
            EncounterEffectChoiceChanged?.Invoke(choice);
        }
    }

    /// <summary>Stores one presentation snapshot per visited depth for the later Surface journey.</summary>
    private void RecordEncounterPresentation(
        CardDefinition encounter,
        int resolvedWeight,
        int resolvedValue,
        bool informationHidden,
        bool enteredNewDepth, bool identityHidden = false)
    {
        EncounterPresentationSnapshot snapshot = new EncounterPresentationSnapshot(
            encounter,
            resolvedWeight,
            resolvedValue,
            informationHidden, identityHidden);
        if (encounterHistory.Count == 0 || enteredNewDepth)
        {
            encounterHistory.Add(snapshot);
            return;
        }

        encounterHistory[encounterHistory.Count - 1] = snapshot;
    }

    /// <summary>Matches the card-face distinction between catch cards and event cards.</summary>
    private static bool IsCatchCard(CardDefinition card)
    {
        return card != null
            && (card.CardType == CardType.Creature
                || card.CardType == CardType.Treasure
                || card.CardType == CardType.ApexEncounter);
    }

    /// <summary>Slides the previous encounter upward while the next encounter rises from below.</summary>
    private void BeginEncounterTransition(
        CardDefinition encounter,
        int resolvedEncounterWeight,
        int resolvedEncounterValue,
        bool encounterInformationHidden, bool encounterIdentityHidden = false)
    {
        encounterCardView.CompleteStatFeedback();
        CancelEncounterTransition();

        standbyEncounterCardMotionRoot.SetAsLastSibling();
        standbyEncounterCardMotionRoot.gameObject.SetActive(true);
        standbyEncounterCardView.SelectEffectChoice(EncounterEffectChoice.None, false);
        standbyEncounterCardView.SetCard(
            encounter,
            resolvedEncounterWeight,
            resolvedEncounterValue,
            encounterInformationHidden, encounterIdentityHidden);

        SwapEncounterCardSlots(
            out RectTransform outgoingRoot,
            out CanvasGroup outgoingGroup,
            out WaveWipeMaskGraphic outgoingMask,
            out RectMask2D outgoingSoftMask);

        RectTransform opening = hudPresentation == null ? null : hudPresentation.OpeningCard;
        if (opening != null && opening.gameObject.activeSelf)
        {
            openingRestParent = opening.parent;
            opening.SetParent(outgoingMask.transform, false);
            SetAnchoredRect(opening, Vector2.zero, Vector2.one, 0f, 0f, 0f, 0f);
            openingTransitionActive = true;
        }

        encounterTransitionCoroutine = StartCoroutine(AnimateEncounterTransition(
            outgoingRoot,
            outgoingGroup,
            outgoingMask,
            outgoingSoftMask,
            encounterCardMotionRoot,
            encounterCardCanvasGroup,
            encounterCardWipeMask,
            encounterCardSoftMask,
            true,
            EncounterTransitionDuration));
    }

    /// <summary>Promotes the prepared standby slot and returns the previously visible slot.</summary>
    private void SwapEncounterCardSlots(
        out RectTransform outgoingRoot,
        out CanvasGroup outgoingGroup,
        out WaveWipeMaskGraphic outgoingMask,
        out RectMask2D outgoingSoftMask)
    {
        outgoingRoot = encounterCardMotionRoot;
        outgoingGroup = encounterCardCanvasGroup;
        outgoingMask = encounterCardWipeMask;
        outgoingSoftMask = encounterCardSoftMask;
        CreatureCardView outgoingView = encounterCardView;

        encounterCardMotionRoot = standbyEncounterCardMotionRoot;
        encounterCardCanvasGroup = standbyEncounterCardCanvasGroup;
        encounterCardWipeMask = standbyEncounterCardWipeMask;
        encounterCardSoftMask = standbyEncounterCardSoftMask;
        encounterCardView = standbyEncounterCardView;
        standbyEncounterCardMotionRoot = outgoingRoot;
        standbyEncounterCardCanvasGroup = outgoingGroup;
        standbyEncounterCardWipeMask = outgoingMask;
        standbyEncounterCardSoftMask = outgoingSoftMask;
        standbyEncounterCardView = outgoingView;
    }

    /// <summary>Runs presentation-only motion after gameplay has already supplied the next encounter.</summary>
    private IEnumerator AnimateEncounterTransition(
        RectTransform outgoingRoot,
        CanvasGroup outgoingGroup,
        WaveWipeMaskGraphic outgoingMask,
        RectMask2D outgoingSoftMask,
        RectTransform incomingRoot,
        CanvasGroup incomingGroup,
        WaveWipeMaskGraphic incomingMask,
        RectMask2D incomingSoftMask,
        bool descending,
        float transitionDuration)
    {
        Canvas.ForceUpdateCanvases();
        float travelDistance = Mathf.Max(1f, encounterRegion.rect.height) + EncounterTransitionOvershoot;
        Vector2 incomingStart = (descending ? Vector2.down : Vector2.up) * travelDistance;
        Vector2 outgoingEnd = (descending ? Vector2.up : Vector2.down) * travelDistance;
        outgoingRoot.anchoredPosition = Vector2.zero;
        incomingRoot.anchoredPosition = incomingStart;
        outgoingGroup.alpha = 1f;
        incomingGroup.alpha = 1f;
        outgoingMask.SetWipe(descending ? 0f : 1f, 0f, descending, true);
        incomingMask.SetWipe(descending ? 0f : 1f, Mathf.PI, !descending, true);
        outgoingSoftMask.enabled = true;
        incomingSoftMask.enabled = true;
        outgoingSoftMask.padding = Vector4.zero;
        incomingSoftMask.padding = descending
            ? new Vector4(0f, travelDistance, 0f, 0f)
            : new Vector4(0f, 0f, 0f, travelDistance);

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalizedTime = Mathf.Clamp01(elapsed / transitionDuration);
            // Descend settles each newly revealed encounter for readability. Surface remains linear so
            // consecutive cards cross the centre without braking and appearing to pause there.
            float motionTime = descending
                ? normalizedTime * normalizedTime * (3f - (2f * normalizedTime))
                : normalizedTime;
            float wipeTime = motionTime;
            float wavePhase = normalizedTime * Mathf.PI * 2f;
            outgoingRoot.anchoredPosition = Vector2.LerpUnclamped(Vector2.zero, outgoingEnd, motionTime);
            incomingRoot.anchoredPosition = Vector2.LerpUnclamped(incomingStart, Vector2.zero, motionTime);
            float directionalWipeTime = descending ? wipeTime : 1f - wipeTime;
            outgoingMask.SetWipe(directionalWipeTime, wavePhase, descending, true);
            incomingMask.SetWipe(directionalWipeTime, wavePhase + Mathf.PI, !descending, true);
            float outgoingPadding = Mathf.Clamp(
                (travelDistance * wipeTime) - EncounterWaveFadeOverlap,
                0f,
                travelDistance);
            float incomingPadding = Mathf.Clamp(
                (travelDistance * (1f - wipeTime)) - EncounterWaveFadeOverlap,
                0f,
                travelDistance);
            outgoingSoftMask.padding = descending
                ? new Vector4(0f, 0f, 0f, outgoingPadding)
                : new Vector4(0f, outgoingPadding, 0f, 0f);
            incomingSoftMask.padding = descending
                ? new Vector4(0f, incomingPadding, 0f, 0f)
                : new Vector4(0f, 0f, 0f, incomingPadding);
            yield return null;
        }

        outgoingRoot.anchoredPosition = Vector2.zero;
        outgoingGroup.alpha = 1f;
        outgoingMask.SetWipe(0f, 0f, true, false);
        outgoingSoftMask.padding = Vector4.zero;
        outgoingSoftMask.enabled = false;
        outgoingRoot.gameObject.SetActive(false);
        ResetOpeningTransition();
        incomingRoot.anchoredPosition = Vector2.zero;
        incomingGroup.alpha = 1f;
        incomingMask.SetWipe(0f, 0f, false, false);
        incomingSoftMask.padding = Vector4.zero;
        incomingSoftMask.enabled = false;
        if (descending)
        {
            encounterTransitionCoroutine = null;
            encounterCardView.SetStatFeedbackPaused(false);
            RefreshAuthoredRoleInput();
            if (descendButton != null)
            {
                descendButton.interactable = latestCanDescend;
            }
            if (surfaceButton != null) surfaceButton.interactable = latestCanSurface;
            EncounterTransitionCompleted?.Invoke();
        }
    }

    /// <summary>Starts the reverse encounter journey before the completed-run result is revealed.</summary>
    private void BeginSurfaceTransition()
    {
        encounterCardView.CompleteStatFeedback();
        CancelEncounterTransition();
        if (descendButton != null)
        {
            descendButton.interactable = false;
            if (releaseButton != null) releaseButton.interactable = false;
            surfaceButton.interactable = false;
        }

        surfaceTransitionCoroutine = StartCoroutine(PlaySurfaceTransition());
        RefreshAuthoredRoleInput();
    }

    /// <summary>Forwards the controller's explicit opening state to the optional authored HUD.</summary>
    public void SetOpeningVisible(bool visible)
    {
        if (hudPresentation == null) return;
        // The controller can clear its opening flag immediately while its outgoing artwork is still animating.
        if (!visible && openingTransitionActive && encounterTransitionCoroutine != null) return;
        if (visible && openingTransitionActive) CancelEncounterTransition();
        hudPresentation.SetOpeningVisible(visible);
    }

    /// <summary>Returns borrowed boat artwork after completion or cancellation so later slots never reuse it.</summary>
    private void ResetOpeningTransition()
    {
        if (!openingTransitionActive) return;
        openingTransitionActive = false;
        RectTransform opening = hudPresentation == null ? null : hudPresentation.OpeningCard;
        if (opening != null)
        {
            opening.gameObject.SetActive(false);
            opening.SetParent(openingRestParent, false);
            SetAnchoredRect(opening, Vector2.zero, Vector2.one, 0f, 0f, 0f, 0f);
        }
        openingRestParent = null;
    }

    /// <summary>Replays visited encounters from deepest to shallowest, then clears the gameplay presentation.</summary>
    private IEnumerator PlaySurfaceTransition()
    {
        float transitionDuration = EncounterTransitionDuration;
        for (int historyIndex = encounterHistory.Count - 2; historyIndex >= 0; historyIndex--)
        {
            EncounterPresentationSnapshot snapshot = encounterHistory[historyIndex];
            if (!IsCatchCard(snapshot.Card))
            {
                continue;
            }

            standbyEncounterCardMotionRoot.SetAsLastSibling();
            standbyEncounterCardMotionRoot.gameObject.SetActive(true);
            standbyEncounterCardView.SetCard(
                snapshot.Card,
                snapshot.Weight,
                snapshot.Value,
                snapshot.InformationHidden, snapshot.IdentityHidden);
            SwapEncounterCardSlots(
                out RectTransform outgoingRoot,
                out CanvasGroup outgoingGroup,
                out WaveWipeMaskGraphic outgoingMask,
                out RectMask2D outgoingSoftMask);

            yield return AnimateEncounterTransition(
                outgoingRoot,
                outgoingGroup,
                outgoingMask,
                outgoingSoftMask,
                encounterCardMotionRoot,
                encounterCardCanvasGroup,
                encounterCardWipeMask,
                encounterCardSoftMask,
                false,
                transitionDuration);
            transitionDuration = Mathf.Max(
                SurfaceMinimumTransitionDuration,
                transitionDuration * SurfaceTransitionAcceleration);
        }

        standbyEncounterCardMotionRoot.SetAsLastSibling();
        standbyEncounterCardMotionRoot.gameObject.SetActive(true);
        standbyEncounterCardView.SetCard(null, 0, 0, false);
        SwapEncounterCardSlots(
            out RectTransform finalOutgoingRoot,
            out CanvasGroup finalOutgoingGroup,
            out WaveWipeMaskGraphic finalOutgoingMask,
            out RectMask2D finalOutgoingSoftMask);
        yield return AnimateEncounterTransition(
            finalOutgoingRoot,
            finalOutgoingGroup,
            finalOutgoingMask,
            finalOutgoingSoftMask,
            encounterCardMotionRoot,
            encounterCardCanvasGroup,
            encounterCardWipeMask,
            encounterCardSoftMask,
            false,
            transitionDuration);

        surfaceTransitionCoroutine = null;
        hasPresentedEncounter = false;
        encounterHistory.Clear();
        SetRunContentVisible(false);
        SurfaceTransitionCompleted?.Invoke();
    }

    /// <summary>Stops a presentation-only Surface replay when a new run takes ownership of the screen.</summary>
    private void CancelSurfaceTransition()
    {
        if (surfaceTransitionCoroutine == null)
        {
            return;
        }

        StopCoroutine(surfaceTransitionCoroutine);
        surfaceTransitionCoroutine = null;
        CancelEncounterTransition();
    }

    /// <summary>Returns both reusable card slots to a deterministic resting state.</summary>
    private void CancelEncounterTransition()
    {
        ResetOpeningTransition();
        if (encounterTransitionCoroutine != null)
        {
            StopCoroutine(encounterTransitionCoroutine);
            encounterTransitionCoroutine = null;
        }

        if (encounterCardMotionRoot != null)
        {
            encounterCardMotionRoot.anchoredPosition = Vector2.zero;
            encounterCardCanvasGroup.alpha = 1f;
            encounterCardWipeMask.SetWipe(0f, 0f, false, false);
            encounterCardSoftMask.padding = Vector4.zero;
            encounterCardSoftMask.enabled = false;
        }

        if (standbyEncounterCardMotionRoot != null)
        {
            standbyEncounterCardMotionRoot.anchoredPosition = Vector2.zero;
            standbyEncounterCardCanvasGroup.alpha = 1f;
            standbyEncounterCardWipeMask.SetWipe(0f, 0f, true, false);
            standbyEncounterCardSoftMask.padding = Vector4.zero;
            standbyEncounterCardSoftMask.enabled = false;
            standbyEncounterCardMotionRoot.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Creates Descend and Surface controls; the retired Release control stays hidden for serialized compatibility.
    /// </summary>
    private void CreateCoreActions()
    {
        RectTransform parent = runControlsPanel != null ? runControlsPanel : gameplayRoot;
        GameObject statusObject = CreateUiObject("Right Status", parent);
        RectTransform statusRect = statusObject.GetComponent<RectTransform>();
        if (runControlsPanel != null)
        {
            statusRect.anchorMin = new Vector2(0.5f, 0.5f);
            statusRect.anchorMax = new Vector2(0.5f, 0.5f);
            statusRect.pivot = new Vector2(0.5f, 0.5f);
            statusRect.anchoredPosition = new Vector2(0f, -22f);
            statusRect.sizeDelta = new Vector2(416f, 748f);
        }
        else
        {
            statusRect.anchorMin = new Vector2(1f, 0.5f);
            statusRect.anchorMax = new Vector2(1f, 0.5f);
            statusRect.pivot = new Vector2(1f, 0.5f);
            statusRect.anchoredPosition = new Vector2(-24f, 0f);
            statusRect.sizeDelta = new Vector2(416f, 748f);
        }

        Image outerImage = AddImage(statusObject, Color.white);
        outerImage.sprite = rightStatusOuterSprite;
        outerImage.type = Image.Type.Simple;

        CreateDepthStatus(statusRect);
        CreateTensionStatus(statusRect);

        GameObject actionsObject = CreateUiObject("Core Actions", statusRect);
        RectTransform actionsRect = actionsObject.GetComponent<RectTransform>();
        SetAnchoredRect(actionsRect, Vector2.zero, Vector2.one, 24f, 22f, -24f, -386f);

        descendButton = CreateActionButton(
            "Descend",
            actionsRect,
            new Vector2(0.02f, 0.53f),
            new Vector2(0.98f, 0.96f),
            descendPlateSprite,
            descendIconSprite,
            Color.white,
            "DESCEND",
            InvokeDescend,
            out _);
        releaseButton = CreateActionButton(
            "Release",
            actionsRect,
            new Vector2(0.02f, 0.36f),
            new Vector2(0.98f, 0.64f),
            releasePlateSprite,
            releaseIconSprite,
            Color.white,
            "RELEASE",
            InvokeRelease,
            out releaseButtonText);
        surfaceButton = CreateActionButton(
            "Surface",
            actionsRect,
            new Vector2(0.02f, 0.04f),
            new Vector2(0.98f, 0.47f),
            surfacePlateSprite,
            surfaceIconSprite,
            new Color(0.08f, 0.13f, 0.12f, 1f),
            "SURFACE",
            InvokeSurface,
            out _);
    }

    /// <summary>
    /// Creates the supplied Depth Zone subsection and its runtime-authored tier rows.
    /// </summary>
    private void CreateDepthStatus(RectTransform statusRect)
    {
        GameObject depthObject = CreateUiObject("Depth Zone", statusRect);
        RectTransform depthRect = depthObject.GetComponent<RectTransform>();
        depthRect.anchorMin = new Vector2(0.5f, 1f);
        depthRect.anchorMax = new Vector2(0.5f, 1f);
        depthRect.pivot = new Vector2(0.5f, 1f);
        depthRect.anchoredPosition = new Vector2(0f, -8f);
        depthRect.sizeDelta = new Vector2(416f, 256f);

        Image depthImage = AddImage(depthObject, Color.white);
        depthImage.sprite = rightStatusDepthSprite;
        depthImage.type = Image.Type.Simple;

        TMP_Text heading = CreateStatusText(
            "Heading",
            depthRect,
            navigationFont,
            FontWeight.Regular,
            25f,
            TextAlignmentOptions.Center,
            Color.white);
        SetAnchoredRect(heading.rectTransform, Vector2.zero, Vector2.one, 28f, 201f, -28f, -14f);
        heading.text = "DEPTH ZONE";

        GameObject rowsObject = CreateUiObject("Zone Rows", depthRect);
        depthZoneRowsRoot = rowsObject.GetComponent<RectTransform>();
        SetAnchoredRect(depthZoneRowsRoot, Vector2.zero, Vector2.one, 34f, 22f, -34f, -58f);

        GameObject trackObject = CreateUiObject("Depth Track", depthZoneRowsRoot);
        depthTrackImage = AddImage(trackObject, Color.white);
        depthTrackImage.sprite = depthTrackSprite;
        depthTrackImage.type = Image.Type.Tiled;
    }

    /// <summary>
    /// Creates the supplied Tension subsection with a dynamic line-strain fill.
    /// </summary>
    private void CreateTensionStatus(RectTransform statusRect)
    {
        GameObject tensionObject = CreateUiObject("Tension", statusRect);
        RectTransform tensionRect = tensionObject.GetComponent<RectTransform>();
        tensionRect.anchorMin = new Vector2(0.5f, 1f);
        tensionRect.anchorMax = new Vector2(0.5f, 1f);
        tensionRect.pivot = new Vector2(0.5f, 1f);
        tensionRect.anchoredPosition = new Vector2(0f, -270f);
        tensionRect.sizeDelta = new Vector2(416f, 108f);

        Image tensionImage = AddImage(tensionObject, Color.white);
        tensionImage.sprite = rightStatusTensionSprite;
        tensionImage.type = Image.Type.Simple;

        tensionText = CreateStatusText(
            "Label",
            tensionRect,
            bodyFont,
            FontWeight.SemiBold,
            21f,
            TextAlignmentOptions.Center,
            Color.white);
        SetAnchoredRect(tensionText.rectTransform, Vector2.zero, Vector2.one, 30f, 51f, -30f, -13f);

        GameObject trackObject = CreateUiObject("Track", tensionRect);
        RectTransform trackRect = trackObject.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0.5f, 0f);
        trackRect.anchorMax = new Vector2(0.5f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = new Vector2(0f, 11f);
        trackRect.sizeDelta = new Vector2(352f, 40f);
        Image trackImage = AddImage(trackObject, Color.white);
        trackImage.sprite = tensionTrackSprite;
        trackImage.type = Image.Type.Simple;

        GameObject fillObject = CreateUiObject("Fill", trackRect);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0.5f, 0.5f);
        fillRect.anchorMax = new Vector2(0.5f, 0.5f);
        fillRect.pivot = new Vector2(0.5f, 0.5f);
        fillRect.anchoredPosition = Vector2.zero;
        fillRect.sizeDelta = new Vector2(338f, 24f);
        tensionFill = AddImage(fillObject, Color.white);
        tensionFill.sprite = tensionFillTealSprite;
        tensionFill.type = Image.Type.Filled;
        tensionFill.fillMethod = Image.FillMethod.Horizontal;
        tensionFill.fillOrigin = 0;
    }

    /// <summary>
    /// Reconciles the authored biome tiers and emphasizes the tier containing the current depth.
    /// </summary>
    private void RefreshDepthZones(BiomeDefinition biome, int depth)
    {
        BiomeDepthTierDefinition[] tiers = biome?.DepthTiers ?? Array.Empty<BiomeDepthTierDefinition>();
        EnsureDepthZoneRowCount(tiers.Length);

        for (int i = 0; i < depthZoneRows.Length; i++)
        {
            bool visible = i < tiers.Length && tiers[i] != null;
            depthZoneRows[i].SetActive(visible);
            if (!visible)
            {
                continue;
            }

            BiomeDepthTierDefinition tier = tiers[i];
            bool isActive = tier.ContainsDepth(depth);
            Color rowColor = isActive ? AccentColor : MutedTextColor;
            depthZoneNodeImages[i].sprite = isActive ? depthNodeActiveSprite : depthNodeInactiveSprite;
            depthZoneNameTexts[i].text = tier.DisplayName.ToUpperInvariant();
            depthZoneNameTexts[i].color = rowColor;
            depthZoneNameTexts[i].fontStyle = FontStyles.Normal;
            depthZoneRangeTexts[i].text = tier.MaximumDepth < 0
                ? $"{tier.MinimumDepth}+ m"
                : $"{tier.MinimumDepth}–{tier.MaximumDepth} m";
            depthZoneRangeTexts[i].color = rowColor;
        }
    }

    /// <summary>
    /// Creates enough reusable text rows for the biome's authored depth tiers.
    /// </summary>
    private void EnsureDepthZoneRowCount(int requiredCount)
    {
        float rowHeight = requiredCount > 0 ? 176f / requiredCount : 0f;
        RectTransform trackRect = depthTrackImage.rectTransform;
        trackRect.anchorMin = new Vector2(0f, 1f);
        trackRect.anchorMax = new Vector2(0f, 1f);
        trackRect.pivot = new Vector2(0.5f, 1f);
        trackRect.anchoredPosition = new Vector2(22f, -rowHeight * 0.5f);
        trackRect.sizeDelta = new Vector2(8f, Mathf.Max(0f, rowHeight * (requiredCount - 1)));
        depthTrackImage.gameObject.SetActive(requiredCount > 1);

        if (depthZoneRows.Length == requiredCount)
        {
            return;
        }

        for (int i = 0; i < depthZoneRows.Length; i++)
        {
            if (depthZoneRows[i] != null)
            {
                Destroy(depthZoneRows[i]);
            }
        }

        depthZoneRows = new GameObject[requiredCount];
        depthZoneNodeImages = new Image[requiredCount];
        depthZoneNameTexts = new TMP_Text[requiredCount];
        depthZoneRangeTexts = new TMP_Text[requiredCount];

        for (int i = 0; i < requiredCount; i++)
        {
            GameObject rowObject = CreateUiObject($"Zone {i + 1}", depthZoneRowsRoot);
            RectTransform rowRect = rowObject.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.anchoredPosition = new Vector2(0f, -i * rowHeight);
            rowRect.sizeDelta = new Vector2(0f, rowHeight);

            GameObject nodeObject = CreateUiObject("Node", rowRect);
            RectTransform nodeRect = nodeObject.GetComponent<RectTransform>();
            nodeRect.anchorMin = new Vector2(0f, 0.5f);
            nodeRect.anchorMax = new Vector2(0f, 0.5f);
            nodeRect.pivot = new Vector2(0.5f, 0.5f);
            nodeRect.anchoredPosition = new Vector2(22f, 0f);
            nodeRect.sizeDelta = new Vector2(44f, 44f);
            Image nodeImage = AddImage(nodeObject, Color.white);
            nodeImage.sprite = depthNodeInactiveSprite;
            nodeImage.type = Image.Type.Simple;
            nodeImage.preserveAspect = true;

            TMP_Text nameText = CreateStatusText(
                "Name",
                rowRect,
                navigationFont,
                FontWeight.Regular,
                17f,
                TextAlignmentOptions.MidlineLeft,
                MutedTextColor);
            SetAnchoredRect(nameText.rectTransform, Vector2.zero, new Vector2(0.66f, 1f), 50f, 0f, 0f, 0f);
            TMP_Text rangeText = CreateStatusText(
                "Range",
                rowRect,
                bodyFont,
                FontWeight.Regular,
                15f,
                TextAlignmentOptions.MidlineRight,
                MutedTextColor);
            SetAnchoredRect(rangeText.rectTransform, new Vector2(0.60f, 0f), Vector2.one, 0f, 0f, -16f, 0f);

            depthZoneRows[i] = rowObject;
            depthZoneNodeImages[i] = nodeImage;
            depthZoneNameTexts[i] = nameText;
            depthZoneRangeTexts[i] = rangeText;
        }
    }

    /// <summary>
    /// Presents Line Load ratio as line tension without changing gameplay state or thresholds.
    /// </summary>
    private void RefreshTension(int currentLineLoad, int lineCapacity)
    {
        int safeLoad = Mathf.Max(0, currentLineLoad);
        int safeCapacity = Mathf.Max(0, lineCapacity);
        float ratio = safeCapacity > 0 ? (float)safeLoad / safeCapacity : (safeLoad > 0 ? 1f : 0f);
        string state = ratio > 1f ? "CRITICAL" : ratio >= 0.75f ? "HIGH" : ratio >= 0.5f ? "MODERATE" : "LOW";
        bool warning = ratio >= 0.75f;

        tensionText.text = $"TENSION: {state}";
        tensionText.color = warning ? ReleaseColor : Color.white;
        tensionFill.fillAmount = Mathf.Clamp01(ratio);
        tensionFill.sprite = warning ? tensionFillCoralSprite : tensionFillTealSprite;
    }

    /// <summary>
    /// Creates TextMeshPro content using the navigation typeface shared by supplied UI frames.
    /// </summary>
    private TMP_Text CreateStatusText(
        string objectName,
        Transform parent,
        TMP_FontAsset font,
        FontWeight fontWeight,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color)
    {
        GameObject textObject = CreateUiObject(objectName, parent);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = font != null ? font : TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontWeight = fontWeight;
        text.alignment = alignment;
        text.color = color;
        text.enableAutoSizing = true;
        text.fontSizeMin = 11f;
        text.fontSizeMax = fontSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        ConfigureDisplayTypography(text);
        return text;
    }

    private void ConfigureDisplayTypography(TMP_Text text)
    {
        if (text.font != navigationFont)
        {
            return;
        }

        text.fontStyle = FontStyles.Normal;
        text.fontWeight = FontWeight.Regular;
        text.characterSpacing = 2f;
        text.outlineColor = new Color32(9, 44, 43, 150);
        text.outlineWidth = 0.06f;
    }

    /// <summary>
    /// Invokes the current Descend command supplied by the gameplay controller.
    /// </summary>
    private void InvokeDescend()
    {
        if (!descendButton.interactable || encounterTransitionCoroutine != null)
        {
            return;
        }

        descendButton.interactable = false;
        bool descended = descendAction?.Invoke() ?? false;
        if (!descended)
        {
            descendButton.interactable = latestCanDescend;
        }
    }

    /// <summary>
    /// Invokes the current selected-catch Release command supplied by the gameplay controller.
    /// </summary>
    private void InvokeRelease()
    {
        if (releaseButton != null && releaseButton.interactable) releaseAction?.Invoke();
    }

    /// <summary>
    /// Invokes the current Surface command supplied by the gameplay controller.
    /// </summary>
    private void InvokeSurface()
    {
        if (surfaceButton.interactable) surfaceAction?.Invoke();
    }

    /// <summary>
    /// Shows or hides one major gameplay section without changing its runtime state.
    /// </summary>
    public void SetSectionVisible(FishingRunSection section, bool visible)
    {
        CanvasGroup group = section switch
        {
            FishingRunSection.Background => backgroundGroup,
            FishingRunSection.TopNavigation => topNavigationGroup,
            FishingRunSection.MainContent => mainContentGroup,
            FishingRunSection.TechniqueHand => techniqueHandGroup,
            _ => null
        };

        SetCanvasGroupVisible(group, visible);
    }

    /// <summary>
    /// Applies run-level visibility while leaving modal, tooltip, and transition layers available.
    /// </summary>
    private void SetRunContentVisible(bool visible)
    {
        SetSectionVisible(FishingRunSection.Background, visible);
        SetSectionVisible(FishingRunSection.TopNavigation, visible);
        SetSectionVisible(FishingRunSection.MainContent, visible);
        SetSectionVisible(FishingRunSection.TechniqueHand, visible);

        if (backgroundGroup == null && topNavigationGroup == null && mainContentGroup == null && techniqueHandGroup == null)
        {
            gameplayRoot.gameObject.SetActive(visible);
        }
    }

    /// <summary>
    /// Updates visual, input, and navigation participation for a section group.
    /// </summary>
    private static void SetCanvasGroupVisible(CanvasGroup group, bool visible)
    {
        if (group == null)
        {
            return;
        }

        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    /// <summary>
    /// Creates a fixed action button and binds its click callback.
    /// </summary>
    private Button CreateActionButton(
        string objectName,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Sprite plateSprite,
        Sprite iconSprite,
        Color labelColor,
        string label,
        UnityEngine.Events.UnityAction clickAction,
        out TMP_Text labelText)
    {
        GameObject buttonObject = CreateUiObject(objectName, parent);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        SetAnchoredRect(buttonRect, anchorMin, anchorMax, 0f, 0f, 0f, 0f);

        Image hitArea = AddImage(buttonObject, Color.clear);
        hitArea.raycastTarget = true;

        GameObject plateObject = CreateUiObject("Plate", buttonRect);
        RectTransform plateRect = plateObject.GetComponent<RectTransform>();
        plateRect.anchorMin = new Vector2(0f, -0.25f);
        plateRect.anchorMax = new Vector2(1f, 1.25f);
        plateRect.offsetMin = Vector2.zero;
        plateRect.offsetMax = Vector2.zero;
        Image buttonImage = AddImage(plateObject, Color.white);
        buttonImage.sprite = plateSprite;
        buttonImage.type = Image.Type.Simple;
        buttonImage.preserveAspect = false;
        buttonImage.raycastTarget = false;
        LinkedGraphicButton button = buttonObject.AddComponent<LinkedGraphicButton>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(clickAction);

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.92f);
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.76f, 0.76f, 0.76f, 1f);
        colors.disabledColor = new Color(0.42f, 0.44f, 0.44f, 0.62f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        GameObject iconObject = CreateUiObject("Icon", buttonRect);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(54f, 0f);
        iconRect.sizeDelta = new Vector2(62f, 62f);
        Image iconImage = AddImage(iconObject, Color.white);
        iconImage.sprite = iconSprite;
        iconImage.type = Image.Type.Simple;
        iconImage.preserveAspect = true;

        labelText = CreateStatusText(
            "Label",
            buttonRect,
            navigationFont,
            FontWeight.Regular,
            24f,
            TextAlignmentOptions.Center,
            labelColor);
        SetAnchoredRect(labelText.rectTransform, Vector2.zero, Vector2.one, 88f, 8f, -22f, -8f);
        labelText.text = label;
        button.SetLinkedGraphics(iconImage, labelText);
        return button;
    }

    /// <summary>
    /// Creates a UI GameObject on Unity's UI layer under the requested parent.
    /// </summary>
    private static GameObject CreateUiObject(string objectName, Transform parent)
    {
        GameObject uiObject = new GameObject(objectName, typeof(RectTransform));
        uiObject.layer = 5;
        uiObject.transform.SetParent(parent, false);
        return uiObject;
    }

    /// <summary>
    /// Adds a non-interactive image with the requested color.
    /// </summary>
    private static Image AddImage(GameObject target, Color color)
    {
        Image image = target.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>
    /// Creates configured legacy UI text for the generated gameplay layout.
    /// </summary>
    private Text CreateText(
        string objectName,
        Transform parent,
        int fontSize,
        FontStyle fontStyle,
        TextAnchor alignment,
        Color color)
    {
        GameObject textObject = CreateUiObject(objectName, parent);
        Text text = textObject.AddComponent<Text>();
        text.font = uiFont;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>
    /// Applies anchors and edge offsets to a generated UI element.
    /// </summary>
    private static void SetAnchoredRect(
        RectTransform rectTransform,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float left,
        float bottom,
        float right,
        float top)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = new Vector2(left, bottom);
        rectTransform.offsetMax = new Vector2(right, top);
    }
}
