using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Moves only the visual face on press, and shows focus corners only for keyboard/gamepad navigation. Hovering, clicking and
/// focus moved by code (a screen opening, a tab switching its selection) never draw the frame, so pointer play stays clean
/// while a player navigating without a mouse always sees where they are.
/// </summary>
[RequireComponent(typeof(UnityEngine.UI.Button))]
public sealed class TackleButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private RectTransform visual;
    [SerializeField] private GameObject focusCorners;
    [Tooltip("Whether a press moves the face down; off for controls that answer a press their own way.")]
    [SerializeField] private bool pressMoves = true;
    private UnityEngine.UI.Button button;
    private Vector2 origin;
    private bool hovered, selected;
    private bool pressed;
    private float actionPress;
    private CanvasGroup visualGroup;

    /// <summary>True while the pointer is over the control.</summary>
    public bool Hovered => hovered;
    /// <summary>True while keyboard/gamepad navigation (not the pointer or code) holds the selection on an interactable control.</summary>
    public bool NavigationFocused => selected && button != null && button.IsInteractable();

    /// <summary>Caches the input surface and its resting visual offset once.</summary>
    private void Awake() { button = GetComponent<UnityEngine.UI.Button>(); visualGroup = visual.GetComponent<CanvasGroup>(); origin = visual.anchoredPosition; }
    /// <summary>Applies disabled styling to artwork and text together when the authoritative command availability changes.</summary>
    public void RefreshAvailability()
    {
        if (button == null) button = GetComponent<UnityEngine.UI.Button>();
        if (visualGroup == null) visualGroup = visual.GetComponent<CanvasGroup>();
        visualGroup.alpha = button.IsInteractable() ? 1 : .4f;
        if (!button.IsInteractable()) { pressed = false; actionPress = 0; RenderFace(); }
        RefreshFocus();
    }
    /// <summary>Records the pointer over the control; hovering alone never draws the focus frame.</summary>
    public void OnPointerEnter(PointerEventData data) { hovered = true; RefreshFocus(); }
    /// <summary>Clears pointer-only focus when leaving the rectangular hit area.</summary>
    public void OnPointerExit(PointerEventData data) { hovered = false; RefreshFocus(); }
    /// <summary>Offsets the visual face by the approved four pixels while preserving its hit area.</summary>
    public void OnPointerDown(PointerEventData data) { if (button.IsInteractable() && data.button == PointerEventData.InputButton.Left) { pressed = true; RenderFace(); } }
    /// <summary>Restores the resting position on release.</summary>
    public void OnPointerUp(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) { pressed = false; RenderFace(); } }
    /// <summary>Gives accepted pointer, keyboard and submit commands the same bounded visual press without moving their hit area.</summary>
    public void SetActionPress(float strength) { actionPress = Mathf.Clamp01(strength); RenderFace(); }
    /// <summary>Combines held pointer feedback and accepted-command recoil under one transform owner.</summary>
    private void RenderFace() { if (visual != null) visual.anchoredPosition = origin + (pressMoves ? Vector2.down * (4 * Mathf.Max(pressed ? 1 : 0, actionPress)) : Vector2.zero); }
    /// <summary>Frames the control only when keyboard/gamepad navigation moved the selection here.</summary>
    public void OnSelect(BaseEventData data) { selected = !(data is PointerEventData) && NavigationInputHeld(); RefreshFocus(); }
    /// <summary>Releases keyboard/gamepad focus without clearing hover.</summary>
    public void OnDeselect(BaseEventData data) { selected = false; RefreshFocus(); }
    /// <summary>Resets motion and focus on phase exit.</summary>
    private void OnDisable() { hovered = selected = pressed = false; actionPress = 0; RenderFace(); if (focusCorners != null) focusCorners.SetActive(false); }
    /// <summary>Shows the frame only for navigation focus on an interactable command, and never while the pointer is over it.</summary>
    private void RefreshFocus() { focusCorners.SetActive(button != null && button.IsInteractable() && selected && !hovered); }

    /// <summary>
    /// True while a UI navigation input is held: arrows, WASD or Tab on the keyboard, or a gamepad's d-pad or left stick. A
    /// selection made in the same moment came from navigating rather than from code or the pointer.
    /// </summary>
    public static bool NavigationInputHeld()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed || keyboard.leftArrowKey.isPressed
            || keyboard.rightArrowKey.isPressed || keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.sKey.isPressed
            || keyboard.dKey.isPressed || keyboard.tabKey.isPressed)) return true;
        var gamepad = Gamepad.current;
        return gamepad != null && (gamepad.dpad.ReadValue().sqrMagnitude > .25f || gamepad.leftStick.ReadValue().sqrMagnitude > .25f);
    }
}
