using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Reusable blank rig face, portrait and live role/value labels in the approved pixel presentation.</summary>
public sealed class TackleRigCardView : MonoBehaviour, IPointerClickHandler
{
    private static readonly Color32 DevouredShade = new Color32(150, 70, 62, 255);
    /// <summary>Raised when the card is clicked; Build uses it to choose a devouring creature's prey.</summary>
    public event Action<TackleRigCardView> Clicked;
    private bool devoured;
    [SerializeField] private UnityEngine.UI.Image face, portrait;
    [SerializeField] private Sprite catchFace, baitFace;
    [SerializeField] private TMP_Text nameLabel, roleLabel, valueLabel;
    [SerializeField] private bool alignInkTop;
    [SerializeField] private GameObject acquiredHighlight;
    [SerializeField] private GameObject railClip;
    [SerializeField] private TackleCardTooltipSource tooltipSource;
    [SerializeField] private GameObject columnClip, columnConnector;
    /// <summary>Distance between consecutive cards in the vertical rig columns (Discover, Landing, Build cabinet): the 244-high
    /// face plus the gap the brass connector spans, keeping three cards inside the column.</summary>
    public const float ColumnPitch = 280;
    public CardInstance BoundInstance { get; private set; }
    public UnityEngine.UI.Selectable InspectionTarget => tooltipSource;
    public RectTransform ClipTransform => railClip != null ? railClip.transform as RectTransform : null;

    /// <summary>Briefly accents a scoring source without changing its role, value or supplied artwork.</summary>
    public void SetContributing(bool active) { face.color = devoured ? DevouredShade : active ? new Color32(255, 222, 151, 255) : Color.white; }

    /// <summary>Darkens the card when the pending placement would devour it, and restores it otherwise.</summary>
    public void SetDevoured(bool active)
    {
        devoured = active;
        face.color = active ? DevouredShade : Color.white;
        portrait.color = active ? new Color32(120, 70, 66, 255) : Color.white;
    }

    /// <summary>Forwards a click (including one on the tooltip surface, which does not consume clicks) to the Build screen.</summary>
    public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(this);

    /// <summary>Accents the existing upgraded position without enabling rearrangement or another acquisition.</summary>
    public void SetAcquiredHighlight(bool active) { if (acquiredHighlight != null) acquiredHighlight.SetActive(active); }

    /// <summary>Links a card into a vertical rig column: the first card hangs from its clip, every later card from the brass
    /// connector to the card above (drawn by this card, so it sits over both faces).</summary>
    public void SetColumnLink(bool first)
    {
        if (columnClip != null) columnClip.SetActive(first);
        if (columnConnector != null) columnConnector.SetActive(!first);
    }

    /// <summary>Uses the original three-card tray's clips or independent clips when the scrolling rig grows.</summary>
    public void SetClipVisible(bool active) { if (railClip != null) railClip.SetActive(active); }

    /// <summary>Displays role-aware resolved value without exposing concealed numbers or running attachment effects. rigTags are
    /// the member's tags as its rig reads them (RigRuntime.ReadTags), so inspection can show tags lent by other creatures.</summary>
    public void Bind(CardInstance instance, bool afterPlacement = false, string[] rigTags = null)
    {
        BoundInstance = instance;
        nameLabel.text = instance.Definition.DisplayName.ToUpperInvariant();
        roleLabel.text = instance.IsRigCreature ? "LV " + instance.Level : instance.IsBait ? "BAIT" : "CATCH";
        valueLabel.text = !instance.IsBait && instance.HidesOwnValueDuringRun ? "?" : instance.HaulValueContribution.ToString();
        if (alignInkTop)
        {
            TackleBuildTypography.SetText(nameLabel, nameLabel.text);
            TackleBuildTypography.SetText(roleLabel, roleLabel.text);
            TackleBuildTypography.SetText(valueLabel, valueLabel.text);
        }
        face.sprite = instance.IsBait ? baitFace : catchFace;
        Sprite image = instance.Definition.Artwork;
        portrait.sprite = image;
        portrait.enabled = image != null;
        if (tooltipSource != null) tooltipSource.Rebind(instance, afterPlacement, rigTags);
    }
}
