using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Internal.Classes;
using KamiToolKit.UI.Overlays.UiOverlay;

namespace KamiToolKit.Services.Controllers;

/// <summary>
/// Addon controller for dynamically managing addons, typical use case is intended to
/// be for a single tasks, that can apply to one or many addons at once.
/// </summary>
public class DynamicAddonController : AddonEventController<AtkUnitBase>, IDisposable, IAsyncDisposable {

    private readonly HashSet<string> trackedAddons = [];
    private bool isEnabled;

    /// <summary>
    /// Addon names to bind to.
    /// </summary>
    /// <exception cref="Exception">Throws when attempting to attach to NamePlate, use <see cref="OverlayController"/> instead.</exception>
    public required List<string> AddonNames {
        init {
            if (value.Any(name => name is "NamePlate")) {
                throw new Exception("Attaching to NamePlate is not supported. Use OverlayController Instead");
            }

            foreach (var addonName in value) {
                AddAddon(addonName);
            }
        }
    }

    /// <inheritdoc/>>
    public override void Enable() {
        if (isEnabled) return;

        foreach (var name in trackedAddons) {
            AddListeners(name);
        }

        isEnabled = true;
    }

    /// <inheritdoc/>>
    public override async Task EnableAsync() {
        if (isEnabled) return;

        await Task.WhenAll(trackedAddons.Select(AddListenersAsync));

        isEnabled = true;
    }

    /// <inheritdoc/>>
    public override void Disable() {
        if (!isEnabled) return;

        isEnabled = false;

        foreach (var name in trackedAddons) {
            RemoveListeners(name);
        }
    }

    /// <inheritdoc/>>
    public override async Task DisableAsync() {
        if (!isEnabled) return;
        isEnabled = false;

        await Task.WhenAll(trackedAddons.ToArray().Select(RemoveListenersAsync));
    }

    /// <summary>
    /// Adds an addon to the tracked addons list.
    /// </summary>
    public void AddAddon(string addonName) {
        if (addonName is "NamePlate") {
            IPluginLog.Get().Error("Attaching to NamePlate is not supported. Use OverlayController instead.");
            return;
        }

        if (!trackedAddons.Add(addonName)) return;

        if (isEnabled) {
            AddListeners(addonName);
        }
    }

    /// <summary>
    /// Removes an addon from the tracked addons list.
    /// If the Controller is active, this will invoke that addons OnFinalize.
    /// </summary>
    public void RemoveAddon(string addonName) {
        if (!trackedAddons.Remove(addonName)) return;

        if (isEnabled) {
            RemoveListeners(addonName);
        }
    }

    /// <inheritdoc />
    public void Dispose()
        => Disable();

    /// <inheritdoc/>>
    public async ValueTask DisposeAsync()
        => await DisableAsync();

    private unsafe void AddListeners(string addonName) {
        ThreadSafety.AssertMainThread();

        RegisterListeners(addonName);

        var addon = RaptureAtkUnitManager.Instance()->GetAddonByName(addonName);
        if (addon is not null) {
            OnPostSetup?.Invoke(addon);
        }
    }

    private async Task AddListenersAsync(string addonName) {
        RegisterListeners(addonName);

        await IFramework.Get().Run(() => {
            unsafe {
                var addon = RaptureAtkUnitManager.Instance()->GetAddonByName(addonName);
                if (addon is not null) {
                    OnPostSetup?.Invoke(addon);
                }
            }
        });
    }

    /// <summary>
    /// Removes invokes a single addons OnFinalize, then unregisters all listeners for that addon.
    /// </summary>
    private unsafe void RemoveListeners(string addonName) {
        ThreadSafety.AssertMainThread();

        var addon = RaptureAtkUnitManager.Instance()->GetAddonByName(addonName);
        if (addon is not null) {
            OnFinalize?.Invoke(addon);
        }

        UnregisterListeners(addonName);
    }

    /// <summary>
    /// Removes invokes a single addons OnFinalize, then unregisters all listeners for that addon.
    /// </summary>
    private async Task RemoveListenersAsync(string addonName) {
        await IFramework.Get().Run(() => {
            unsafe {
                var addon = RaptureAtkUnitManager.Instance()->GetAddonByName(addonName);
                if (addon is not null) {
                    OnFinalize?.Invoke(addon);
                }
            }

            UnregisterListeners(addonName);
        });
    }
}
