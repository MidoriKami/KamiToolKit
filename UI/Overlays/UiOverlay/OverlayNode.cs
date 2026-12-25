using Dalamud.Game.NativeUi;
using Dalamud.Game.NativeWrapper;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI.Nodes;

namespace KamiToolKit.UI.Overlays.UiOverlay;

/// <summary>
/// Node used in <see cref="INativeOverlayProvider"/> to display ui elements in the HUD.
/// </summary>
public abstract unsafe class OverlayNode : ResNode, IOverlayNode {

    /// <inheritdoc/>
    public nint NodePointer
        => this;

    /// <inheritdoc/>
    public void PerformAttach(AtkUnitBasePtr atkUnitBase)
        => AttachNode((AtkUnitBase*)atkUnitBase.Address);

    /// <inheritdoc/>
    public void PerformDetach(AtkUnitBasePtr atkUnitBase)
        => DetachNode();

    /// <summary>
    /// When true, this node will automatically hide when the game hides things like nameplates
    /// </summary>
    public virtual bool HideWithNativeUi
        => true;

    /// <summary>
    ///  When true, this node automatically hides when the Toggle UI Display Mode hotkey is used
    /// </summary>
    public virtual bool HideWithUiToggled
        => true;

    /// <summary>
    /// Gets or sets whether this node should be visible.
    /// </summary>
    public override bool IsVisible { get; set; } = true;

    /// <summary>
    /// Updates the nodes automatic visibility functions and then triggers <see cref="OnUpdate"/>
    /// </summary>
    public void Update() {
        OnUpdate();

        var showWithNativeUi = !(HideWithNativeUi && !IsNameplateVisible());
        var showWithUiToggled = !(HideWithUiToggled && IsUiHidden());

        base.IsVisible = IsVisible && showWithNativeUi && showWithUiToggled;
    }

    /// <summary>
    /// Overridable update function that is called each frame.
    /// </summary>
    protected abstract void OnUpdate();

    private static bool IsNameplateVisible() {
        var nameplateAddon = RaptureAtkUnitManager.Instance()->GetAddonByName("NamePlate"u8);
        if (nameplateAddon is null) return false;

        return nameplateAddon->IsVisible;
    }

    private static bool IsUiHidden()
        => RaptureAtkUnitManager.Instance()->Flags.HasFlag(AtkUnitManagerFlags.UiHidden);
}
