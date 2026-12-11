using System;
using System.Threading.Tasks;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Internal.Classes;

namespace KamiToolKit.Services.Controllers;

/// <summary>
/// Shared lifecycle event handling for addon controllers.
/// </summary>
public abstract class AddonEventController<T> : IAddonEventController<T> where T : unmanaged {

    /// <inheritdoc/>
    public abstract void Enable();

    /// <inheritdoc/>
    public abstract Task EnableAsync();

    /// <inheritdoc/>
    public abstract void Disable();

    /// <inheritdoc/>
    public abstract Task DisableAsync();

    /// <inheritdoc/>
    public void Toggle(bool shouldEnable) {
        if (shouldEnable) {
            Enable();
        }
        else {
            Disable();
        }
    }

    /// <inheritdoc/>
    public async Task ToggleAsync(bool shouldEnable) {
        if (shouldEnable) {
            await EnableAsync();
        }
        else {
            await DisableAsync();
        }
    }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostSetup { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnFinalize { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreSetup { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreRefresh { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostRefresh { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreRequestedUpdate { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostRequestedUpdate { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostUpdate { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreUpdate { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostDraw { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreDraw { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreReceiveEvent { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostReceiveEvent { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreClose { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostClose { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreOpen { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostOpen { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreShow { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostShow { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreHide { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostHide { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreMove { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostMove { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreMouseOver { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostMouseOver { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreMouseOut { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostMouseOut { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreFocus { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostFocus { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPreFocusChanged { get; init; }

    /// <inheritdoc/>
    public IAddonEventController<T>.AddonControllerEvent? OnPostFocusChanged { get; init; }

    /// <summary>
    /// Registers configured lifecycle listeners for an addon.
    /// </summary>
    /// <param name="addonName">The addon name to listen to.</param>
    protected void RegisterListeners(string addonName) {
        foreach (var type in Enum.GetValues<AddonEvent>()) {
            if (HasEventHandler(type)) {
                IAddonLifecycle.Get().RegisterListener(type, addonName, OnAddonEvent);
            }
        }
    }

    /// <summary>
    /// Unregisters configured lifecycle listeners for an addon.
    /// </summary>
    /// <param name="addonName">The addon name to stop listening to.</param>
    protected void UnregisterListeners(string addonName) {
        foreach (var type in Enum.GetValues<AddonEvent>()) {
            if (HasEventHandler(type)) {
                IAddonLifecycle.Get().UnregisterListener(type, addonName, OnAddonEvent);
            }
        }
    }

    private unsafe void OnAddonEvent(AddonEvent type, AddonArgs args) {
        var addon = (T*)args.Addon.Address;

        if (type is not (AddonEvent.PreSetup or AddonEvent.PostSetup) && !args.Addon.IsReady) return;

        switch (type) {
            case AddonEvent.PreSetup:
                OnPreSetup?.Invoke(addon);
                return;

            case AddonEvent.PostSetup:
                OnPostSetup?.Invoke(addon);
                return;

            case AddonEvent.PreFinalize:
                OnFinalize?.Invoke(addon);
                return;

            case AddonEvent.PreRefresh:
                OnPreRefresh?.Invoke(addon);
                return;

            case AddonEvent.PostRefresh:
                OnPostRefresh?.Invoke(addon);
                return;

            case AddonEvent.PreRequestedUpdate:
                OnPreRequestedUpdate?.Invoke(addon);
                return;

            case AddonEvent.PostRequestedUpdate:
                OnPostRequestedUpdate?.Invoke(addon);
                return;

            case AddonEvent.PreUpdate:
                OnPreUpdate?.Invoke(addon);
                return;

            case AddonEvent.PostUpdate:
                OnPostUpdate?.Invoke(addon);
                return;

            case AddonEvent.PreDraw:
                OnPreDraw?.Invoke(addon);
                return;

            case AddonEvent.PostDraw:
                OnPostDraw?.Invoke(addon);
                return;

            case AddonEvent.PreReceiveEvent:
                OnPreReceiveEvent?.Invoke(addon);
                return;

            case AddonEvent.PostReceiveEvent:
                OnPostReceiveEvent?.Invoke(addon);
                return;

            case AddonEvent.PreClose:
                OnPreClose?.Invoke(addon);
                return;

            case AddonEvent.PostClose:
                OnPostClose?.Invoke(addon);
                return;

            case AddonEvent.PreOpen:
                OnPreOpen?.Invoke(addon);
                return;

            case AddonEvent.PostOpen:
                OnPostOpen?.Invoke(addon);
                return;

            case AddonEvent.PreShow:
                OnPreShow?.Invoke(addon);
                return;

            case AddonEvent.PostShow:
                OnPostShow?.Invoke(addon);
                return;

            case AddonEvent.PreHide:
                OnPreHide?.Invoke(addon);
                return;

            case AddonEvent.PostHide:
                OnPostHide?.Invoke(addon);
                return;

            case AddonEvent.PreMove:
                OnPreMove?.Invoke(addon);
                return;

            case AddonEvent.PostMove:
                OnPostMove?.Invoke(addon);
                return;

            case AddonEvent.PreMouseOver:
                OnPreMouseOver?.Invoke(addon);
                return;

            case AddonEvent.PostMouseOver:
                OnPostMouseOver?.Invoke(addon);
                return;

            case AddonEvent.PreMouseOut:
                OnPreMouseOut?.Invoke(addon);
                return;

            case AddonEvent.PostMouseOut:
                OnPostMouseOut?.Invoke(addon);
                return;

            case AddonEvent.PreFocus:
                OnPreFocus?.Invoke(addon);
                return;

            case AddonEvent.PostFocus:
                OnPostFocus?.Invoke(addon);
                return;

            case AddonEvent.PreFocusChanged:
                OnPreFocusChanged?.Invoke(addon);
                return;

            case AddonEvent.PostFocusChanged:
                OnPostFocusChanged?.Invoke(addon);
                return;
        }
    }

    private bool HasEventHandler(AddonEvent type) => type switch {
        AddonEvent.PreSetup => OnPreSetup is not null,
        AddonEvent.PostSetup => OnPostSetup is not null,
        AddonEvent.PreFinalize => OnFinalize is not null,
        AddonEvent.PreRefresh => OnPreRefresh is not null,
        AddonEvent.PostRefresh => OnPostRefresh is not null,
        AddonEvent.PreRequestedUpdate => OnPreRequestedUpdate is not null,
        AddonEvent.PostRequestedUpdate => OnPostRequestedUpdate is not null,
        AddonEvent.PreUpdate => OnPreUpdate is not null,
        AddonEvent.PostUpdate => OnPostUpdate is not null,
        AddonEvent.PreDraw => OnPreDraw is not null,
        AddonEvent.PostDraw => OnPostDraw is not null,
        AddonEvent.PreReceiveEvent => OnPreReceiveEvent is not null,
        AddonEvent.PostReceiveEvent => OnPostReceiveEvent is not null,
        AddonEvent.PreClose => OnPreClose is not null,
        AddonEvent.PostClose => OnPostClose is not null,
        AddonEvent.PreOpen => OnPreOpen is not null,
        AddonEvent.PostOpen => OnPostOpen is not null,
        AddonEvent.PreShow => OnPreShow is not null,
        AddonEvent.PostShow => OnPostShow is not null,
        AddonEvent.PreHide => OnPreHide is not null,
        AddonEvent.PostHide => OnPostHide is not null,
        AddonEvent.PreMove => OnPreMove is not null,
        AddonEvent.PostMove => OnPostMove is not null,
        AddonEvent.PreMouseOver => OnPreMouseOver is not null,
        AddonEvent.PostMouseOver => OnPostMouseOver is not null,
        AddonEvent.PreMouseOut => OnPreMouseOut is not null,
        AddonEvent.PostMouseOut => OnPostMouseOut is not null,
        AddonEvent.PreFocus => OnPreFocus is not null,
        AddonEvent.PostFocus => OnPostFocus is not null,
        AddonEvent.PreFocusChanged => OnPreFocusChanged is not null,
        AddonEvent.PostFocusChanged => OnPostFocusChanged is not null,
        _ => false,
    };
}
