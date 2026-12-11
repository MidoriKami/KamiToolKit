using System;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Internal.Classes;
using KamiToolKit.UI.Overlays.UiOverlay;

namespace KamiToolKit.Services.Controllers;

/// <inheritdoc/>
public class AddonController : AddonController<AtkUnitBase>;

/// <summary>
/// Helper class intended to make interacting with native addons much easier.
/// The primary feature is automatic unloading, and reloading when an addon loads/unloads/reloads.
/// </summary>
public class AddonController<T> : AddonEventController<T>, IAsyncDisposable, IDisposable where T : unmanaged {

    private unsafe T* AddonPointer
        => (T*)RaptureAtkUnitManager.Instance()->GetAddonByName(AddonName);

    private bool IsEnabled { get; set; }

    /// <summary>
    /// The addon name to bind to.
    /// </summary>
    /// <exception cref="Exception">Exception when attempting to attach to NamePlate addon, use <see cref="OverlayController"/> instead.</exception>
    public required string AddonName {
        get;
        init {
            if (value is "NamePlate") {
                throw new Exception("Attaching to NamePlate is not supported. Use OverlayController Instead");
            }
            field = value;
        }
    }

    /// <inheritdoc/>
    public override unsafe void Enable() {
        ThreadSafety.AssertMainThread();
        if (IsEnabled) return;

        RegisterListeners(AddonName);

        var addon = AddonPointer;
        if (addon is not null) {
            OnPostSetup?.Invoke(addon);
        }

        IsEnabled = true;
    }

    /// <inheritdoc/>
    public override async Task EnableAsync() {
        if (IsEnabled) return;

        RegisterListeners(AddonName);

        await IFramework.Get().Run(() => {
            unsafe {
                var addon = AddonPointer;
                if (addon is not null) {
                    OnPostSetup?.Invoke(addon);
                }
            }
        });

        IsEnabled = true;
    }

    /// <inheritdoc/>
    public override unsafe void Disable() {
        ThreadSafety.AssertMainThread();
        if (!IsEnabled) return;
        IsEnabled = false;

        var addon = AddonPointer;
        if (addon is not null) {
            OnFinalize?.Invoke(addon);
        }

        UnregisterListeners(AddonName);
    }

    /// <inheritdoc/>
    public override async Task DisableAsync() {
        if (!IsEnabled) return;
        IsEnabled = false;

        await IFramework.Get().Run(() => {
            unsafe {
                var addon = AddonPointer;
                if (addon is not null) {
                    OnFinalize?.Invoke(addon);
                }
            }
        });

        UnregisterListeners(AddonName);
    }

    /// <inheritdoc/>
    public virtual void Dispose()
        => Disable();

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
        => await DisableAsync();
}
