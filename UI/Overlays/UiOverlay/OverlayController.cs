using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;
using KamiToolKit.Internal.Classes;
using KamiToolKit.Internal.Enums;

namespace KamiToolKit.UI.Overlays.UiOverlay;

/// <summary>
/// Overlay controller for interacting with various overlay addons for displaying ui elements as part of the HUD.
/// </summary>
public class OverlayController : IDisposable, IAsyncDisposable {

    private readonly Dictionary<OverlayLayer, List<OverlayNode>> overlayNodes = [];
    private readonly Dictionary<OverlayLayer, OverlayAddonState> addonState = [];

    private ControllerState controllerState = ControllerState.WaitForNameplate;
    private bool isEnabled;

    /// <summary>
    /// Adds a node to the overlay.
    /// </summary>
    /// <remarks>
    /// This must be done from the main game thread.
    /// The added node is then owned by the overlay.
    /// </remarks>
    public unsafe void AddNode(OverlayNode node) {
        ThreadSafety.AssertMainThread();

        overlayNodes.TryAdd(node.OverlayLayer, []);

        if (overlayNodes[node.OverlayLayer].Contains(node)) {
            IPluginLog.Get().Warning($"{node.GetType().Name} is already attached to the overlay.");
            return;
        }

        overlayNodes[node.OverlayLayer].Add(node);

        if (addonState[node.OverlayLayer] is not OverlayAddonState.Ready) return;

        var overlayAddon = RaptureAtkUnitManager.Instance()->GetAddonByName(node.OverlayLayer.Description);
        if (overlayAddon is not null) {
            node.AttachNode(overlayAddon);
        }

        UpdateNodeListsForOverlay(node.OverlayLayer);
    }

    /// <summary>
    /// Removes and disposes the specified node from the overlay.
    /// </summary>
    /// <remarks>
    /// This must be done from the main game thread.
    /// </remarks>
    public void RemoveNode(OverlayNode node) {
        ThreadSafety.AssertMainThread();

        if (!overlayNodes.TryGetValue(node.OverlayLayer, out var list)) return;

        if (list.Remove(node)) {
            node.Dispose();
        }

        UpdateNodeListsForOverlay(node.OverlayLayer);
    }

    /// <summary>
    /// Removes and disposes all attached nodes.
    /// </summary>
    /// <remarks>
    /// Must be done from the main game thread.
    /// </remarks>
    public void RemoveAllNodes() {
        ThreadSafety.AssertMainThread();

        foreach (var node in overlayNodes.SelectMany(set => set.Value).ToList()) {
            RemoveNode(node);
        }
    }

    /// <summary>
    /// Creates a new overlay controller.
    /// </summary>
    public OverlayController() {
        ClearState();
    }

    /// <summary>
    /// Enables this overlay controller.
    /// </summary>
    public async Task EnableAsync() {
        await IFramework.Get().Run(() => {
            ThreadSafety.AssertMainThread();

            if (isEnabled) return;

            ClearState();

            IAddonLifecycle.Get().RegisterListener(AddonEvent.PreFinalize, "NamePlate", OnNamePlatePreFinalize);

            foreach (var overlayLayer in Enum.GetValues<OverlayLayer>()) {
                var addonName = overlayLayer.Description;

                IAddonLifecycle.Get().RegisterListener(AddonEvent.PreUpdate, addonName, OnOverlayAddonUpdate);
                IAddonLifecycle.Get().RegisterListener(AddonEvent.PreFinalize, addonName, OnOverlayAddonFinalize);
            }

            BeginStateCheck();
            isEnabled = true;
        });
    }

    /// <inheritdoc />
    public void Dispose() {
        ThreadSafety.AssertMainThread();

        if (isEnabled) {
            IFramework.Get().Update -= CheckOverlayState;
            IAddonLifecycle.Get().UnregisterListener(AddonEvent.PreFinalize, "NamePlate", OnNamePlatePreFinalize);
            IAddonLifecycle.Get().UnregisterListener(OnOverlayAddonFinalize, OnOverlayAddonUpdate);
            isEnabled = false;
        }

        foreach (var (overlayLayer, nodes) in overlayNodes) {
            IPluginLog.Get().Debug($"Disposing overlay nodes for layer {overlayLayer}");
            foreach (var node in nodes) {
                node.Dispose();
            }

            UpdateNodeListsForOverlay(overlayLayer);
        }

        overlayNodes.Clear();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
        => await IFramework.Get().Run(Dispose);

    //
    // State management (framework thread)
    //

    private void ClearState() {
        controllerState = ControllerState.WaitForNameplate;

        foreach (var overlayLayer in Enum.GetValues<OverlayLayer>()) {
            addonState[overlayLayer] = OverlayAddonState.None;
        }
    }

    private void BeginStateCheck() {
        IFramework.Get().Update -= CheckOverlayState;
        IFramework.Get().Update += CheckOverlayState;
    }

    private void CheckOverlayState(IFramework framework) {
        switch (controllerState) {
            case ControllerState.WaitForNameplate:
                CheckNameplateReady();
                break;

            case ControllerState.WaitForReady:
                CheckOverlayAddonsReady();
                break;

            case ControllerState.Ready:
                IFramework.Get().Update -= CheckOverlayState;
                break;
        }
    }

    private unsafe void CheckNameplateReady() {
        var nameplate = RaptureAtkUnitManager.Instance()->GetAddonByName("NamePlate");
        if (nameplate is null) return;
        if (!nameplate->IsReady) return;

        foreach (var overlayLayer in Enum.GetValues<OverlayLayer>()) {
            var addon = RaptureAtkUnitManager.Instance()->GetAddonByName(overlayLayer.Description);

            if (addon is null) {
                if (addonState[overlayLayer] == OverlayAddonState.None) {
                    addonState[overlayLayer] = OverlayAddonState.WaitForReady;
                    CreateOverlayAddon(overlayLayer).Open();
                }
            }
            else {
                addonState[overlayLayer] = OverlayAddonState.WaitForReady;
            }
        }

        controllerState = ControllerState.WaitForReady;
    }

    private unsafe void CheckOverlayAddonsReady() {
        var totalAddons = Enum.GetValues<OverlayLayer>().Length;
        var totalAddonsReady = 0;

        foreach (var overlayLayer in Enum.GetValues<OverlayLayer>()) {
            var addon = RaptureAtkUnitManager.Instance()->GetAddonByName(overlayLayer.Description);
            if (addon is null) continue;
            if (!addon->IsReady) continue;

            if (addonState[overlayLayer] is OverlayAddonState.WaitForReady) {
                AttachAllNodes(overlayLayer);
                addonState[overlayLayer] = OverlayAddonState.Ready;
            }
            totalAddonsReady++;
        }

        if (totalAddonsReady == totalAddons) {
            controllerState = ControllerState.Ready;
        }
    }

    private unsafe void AttachAllNodes(OverlayLayer layer) {
        if (!overlayNodes.TryGetValue(layer, out var list)) return;

        var overlayAddon = RaptureAtkUnitManager.Instance()->GetAddonByName(layer.Description);
        if (overlayAddon is not null) {
            foreach (var node in list) {
                node.AttachNode(overlayAddon);
            }
        }

        UpdateNodeListsForOverlay(layer);
    }

    //
    // Events
    //

    private void OnNamePlatePreFinalize(AddonEvent type, AddonArgs args) {
        ClearState();

        foreach (var overlayLayer in Enum.GetValues<OverlayLayer>()) {
            if (!overlayNodes.TryGetValue(overlayLayer, out var list)) continue;

            foreach (var node in list) {
                node.DetachNode();
            }

            UpdateNodeListsForOverlay(overlayLayer);
        }

        BeginStateCheck();
    }

    private unsafe void OnOverlayAddonFinalize(AddonEvent type, AddonArgs args) {
        var addon = (AtkUnitBase*)args.Addon.Address;
        var overlayLayer = addon->DepthLayer.GetOverlayLayer();

        if (overlayNodes.TryGetValue(overlayLayer, out var list)) {
            foreach (var node in list) {
                node.DetachNode();
            }
        }

        UpdateNodeListsForOverlay(overlayLayer);

        addonState[overlayLayer] = OverlayAddonState.None;
    }

    private unsafe void OnOverlayAddonUpdate(AddonEvent type, AddonArgs args) {
        var addon = (AtkUnitBase*)args.Addon.Address;
        var overlayLayer = addon->DepthLayer.GetOverlayLayer();

        if (addonState[overlayLayer] is not OverlayAddonState.Ready) return;
        if (!overlayNodes.TryGetValue(overlayLayer, out var list)) return;

        foreach (var node in list) {
            node.Update();
        }
    }

    //
    // Helpers
    //

    private static NativeAddon CreateOverlayAddon(OverlayLayer layer) => new() {
        Title = layer.Description,
        InternalName = layer.Description,
        DepthLayer = layer.DepthLayer,
        IsOverlayAddon = true,
    };

    private unsafe void UpdateNodeListsForOverlay(OverlayLayer layer) {
        var overlayAddon = RaptureAtkUnitManager.Instance()->GetAddonByName(layer.Description);
        if (overlayAddon is not null) {
            overlayAddon->UldManager.UpdateDrawNodeList();
            overlayAddon->UpdateCollisionNodeList(false);
        }
    }
}
