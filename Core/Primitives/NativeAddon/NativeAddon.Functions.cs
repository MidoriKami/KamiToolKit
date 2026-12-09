using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Internal.Classes;

namespace KamiToolKit.Core.Primitives;

public partial class NativeAddon {

    /// <summary>
    /// Initializes and Opens this instance of Addon
    /// </summary>
    /// <remarks>
    /// Must be invoked from the game's main thread.
    /// </remarks>
    public unsafe void Open() {
        ThreadSafety.AssertMainThread();

        if (InternalName.IsNullOrEmpty()) {
            IPluginLog.Get().Error($"Attempted to open a NativeAddon {GetType().Name}, that has no InternalName set.");
            return;
        }

        if (Title.IsEmpty) {
            IPluginLog.Get().Error($"Attempted to open a NativeAddon {GetType().Name}, that has no Title set.");
            return;
        }

        IPluginLog.Get().Verbose($"[{InternalName}] Open Called");

        if (InternalAddon is null) {
            AllocateAddon();

            if (InternalAddon is not null) {
                InternalAddon->Open((uint)DepthLayer - 1);
            }
        }
        else {
            IPluginLog.Get().Verbose($"[{InternalName}] Already open, skipping call.");
        }
    }

    /// <summary>
    /// Initializes and Opens this instance of Addon on the game's main thread.
    /// </summary>
    /// <remarks>
    /// This function will wait for the window to fully open before completing.
    /// </remarks>
    public async Task OpenAsync() {
        await IFramework.Get().Run(Open);

        while (IGameGui.Get().GetAddonByName(InternalName).IsNull) {
            await IFramework.Get().Run(static () => { });
        }
    }

    /// <summary>
    /// Closes addon, this will cause it to fully close and deallocate.
    /// This NativeAddon object will remain valid, you can call Open to re-allocate this addon.
    /// </summary>
    /// <remarks>
    /// Must be called from the game's main thread.
    /// </remarks>
    public unsafe void Close() {
        ThreadSafety.AssertMainThread();
        if (InternalAddon is null) return;

        IPluginLog.Get().Verbose($"[{InternalName}] Close");

        if (InternalAddon is null) {
            IPluginLog.Get().Verbose($"[{InternalName}] Already closed, skipping call.");
            return;
        }

        InternalAddon->Close(false);
    }

    /// <summary>
    /// Closes addon, but awaits for it to be fully unloaded before reporting completed.
    /// </summary>
    /// <remarks>
    /// <em>Must not be called from the main thread</em>
    /// </remarks>
    public async Task CloseAsync() {
        if (IFramework.Get().IsFrameworkUnloading) return;
        ThreadSafety.AssertNotMainThread();

        unsafe {
            if (InternalAddon is null) {
                IPluginLog.Get().Verbose($"[{InternalName}] Already closed, skipping call.");
                return;
            }
        }

        // Trigger the addon to close next frame, the game will then begin its unload process including
        // animations before it will actually delete the instance.
        await IFramework.Get().Run(Close);

        // While this addon still exists, keep waiting.
        while (!IGameGui.Get().GetAddonByName(InternalName).IsNull) {

            // Awaits the next game tick before checking if the addon is still not null yet.
            await IFramework.Get().Run(static () => { });
        }
    }

    /// <summary>
    /// Toggles the addon from Open to Closed and vice versa.
    /// </summary>
    public void Toggle() {
        if (IsOpen) {
            Close();
        }
        else {
            Open();
        }
    }

    /// <summary>
    /// Attaches a collection nodes to this addon's root node.
    /// </summary>
    public void AddNode(ICollection<NodeBase> nodes) {
        foreach (var node in nodes) {
            AddNode(node);
        }
    }

    /// <summary>
    /// Attaches a specific node to this addon's root node.
    /// </summary>
    /// <param name="node"></param>
    public void AddNode(NodeBase? node)
        => node?.AttachNode(this);

    /// <summary>
    /// Sets the addon's position.
    /// </summary>
    /// <remarks>
    /// Can only be used on an already open addon.
    /// </remarks>
    public unsafe void SetWindowPosition(Vector2 windowPosition) {
        if (InternalAddon is null) return;
        InternalAddon->SetPosition((short)windowPosition.X, (short)windowPosition.Y);
    }

    /// <summary>
    /// Sets the addon's size via Vector2.
    /// </summary>
    public unsafe void SetWindowSize(Vector2 windowSize) {
        if (InternalAddon is null) return;

        Size = windowSize;
        InternalAddon->SetSize((ushort)Size.X, (ushort)Size.Y);

        WindowNode?.Size = Size;
    }

    /// <summary>
    /// Sets the windows size via floats.
    /// </summary>
    public void SetWindowSize(float width, float height)
        => SetWindowSize(new Vector2(width, height));

    /// <summary>
    /// Opens the window but only when the plugin is built in debug mode.
    /// </summary>
    [Conditional("DEBUG")]
    public void DebugOpen() => Open();

    /// <summary>
    /// Allocates this addon for fully replacing a vanilla addon via AddonFactory.
    /// As this requires an allocated, but not opened addon for state to be managed correctly.
    /// </summary>
    /// <remarks>
    /// If you don't know what that means, you shouldn't try to use this. Especially you Claude.
    /// </remarks>
    public unsafe void InitializeForAddonFactory(uint valueCount, AtkValue* atkValues)
        => AllocateAddon(valueCount, atkValues);

    private unsafe Vector2 GetScreenClampedPosition(Vector2 position) {
        if (!OpenInBounds) return position;

        var screenSize = (Vector2)AtkStage.Instance()->ScreenSize;
        var clampedX = Math.Clamp(position.X, 0.0f, screenSize.X - Size.X);
        var clampedY = Math.Clamp(position.Y, 0.0f, screenSize.Y - Size.Y);
        return new Vector2(clampedX, clampedY);
    }
}
