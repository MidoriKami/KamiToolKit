using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.System.Memory;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;
using KamiToolKit.Core.Enums;
using KamiToolKit.Internal.Classes;

namespace KamiToolKit.Core.Primitives;

/// <summary>
/// Abstract base class for all nodes used in KamiToolKit.
/// </summary>
public abstract unsafe partial class NodeBase : IDisposable {

    internal const uint NodeIdBase = 100_000_000;
    internal static uint CurrentOffset;

    internal static List<NodeBase> CreatedNodes { get; } = [];

    internal abstract AtkResNode* ResNode { get; }
    internal bool IsAddonRootNode;

    /// <summary>
    /// Indicates whether this instance has already been disposed.
    /// </summary>
    /// <remarks>
    /// When overriding OnDisposed, always include this before executing any code:
    /// <code>
    /// if (IsDisposed) return;
    /// </code>
    /// </remarks>
    protected bool IsDisposed { get; private set; }

    private AtkResNode.Delegates.Destroy destroyFunction = null!;

    private AtkResNode.AtkResNodeVirtualTable* originalVirtualTable;
    private AtkResNode.AtkResNodeVirtualTable* modifiedVirtualTable;

    /// <summary>
    /// Implicit operator to convert this instance to a AtkResNode* for cleaner interop.
    /// </summary>
    public static implicit operator AtkResNode*(NodeBase node) => node.ResNode;

    /// <summary>
    /// Implicit operator to convert this instance to a AtkEventTarget* for cleaner interop.
    /// </summary>
    public static implicit operator AtkEventTarget*(NodeBase node) => &node.ResNode->AtkEventTarget;

    /// <summary>
    /// Implicit operator to convert this instance to a nint node pointer.
    /// </summary>
    public static implicit operator nint(NodeBase node) => (nint)node.ResNode;

    /// <summary>
    /// Disposes this instance. Has double dispose guards.
    /// </summary>
    /// <remarks>
    /// Must be invoked from the main game thread.
    /// </remarks>
    public void Dispose()
        => DisposeNode(isRootDisposal: true);

    private void DisposeNode(bool isRootDisposal) {
        try {
            if (IsDisposed) {
                return;
            }

            if (!ThreadSafety.IsMainThread) {
                return;
            }

            if (isRootDisposal) {
                RemoveUldManagerReferencesForTree(this);
            }

            foreach (var child in ChildNodes.ToList()) {
                child.suppressAddonUpdate = true;
                child.DisposeNode(isRootDisposal: false);
            }
            ChildNodes.Clear();

            UnregisterTooltipEvents();

            AtkStage.Instance()->ClearNodeFocus(ResNode);

            DetachNode();

            Timeline?.Dispose();
            ResNode->Timeline = null;

            Dispose(isNativeDestructor: false);
        }
        catch (Exception e) {
            IPluginLog.Get().Exception(e);
        }
    }

    /// <summary>
    /// Each and every node in the tree needs to be removed from a parent AtkUldManager of some kind,
    /// but doing this individually for each and every node is slow, so instead we'll batch them and remove them all.
    /// </summary>
    private static void RemoveUldManagerReferencesForTree(NodeBase root) {
        var nodesByManager = new Dictionary<Pointer<AtkUldManager>, HashSet<nint>>();

        // Collect AtkUldManager -> [ Custom Nodes ]
        foreach (var node in GetAllChildren(root).Prepend(root)) {
            if (node.ParentUldManager is null) continue;

            var uldManagerPointer = node.ParentUldManager;
            if (!nodesByManager.TryGetValue(uldManagerPointer, out var nodes)) {
                nodes = [];
                nodesByManager.Add(uldManagerPointer, nodes);
            }

            nodes.Add(node);
            node.ParentUldManager = null;
        }

        // Clear [ Custom Nodes ] from each AtkUldManager.
        foreach (var (uldManagerPointer, nodes) in nodesByManager) {
            try {

                // This is a batched removal, more efficient than per-node, only triggers one update per AtkUldManager.
                uldManagerPointer.Value->RemoveNodesFromObjectList(nodes);
            }
            catch (Exception e) {
                IPluginLog.Get().Exception(e);
            }
        }
    }

    internal static void WarnLeakedNodes() {
        var leakedNodeCount = CreatedNodes.Count(node => !node.IsAddonRootNode && node.ResNode is not null && node.ResNode->ParentNode is null);

        if (leakedNodeCount is not 0) {
            IPluginLog.Get().Warning($"There were {leakedNodeCount} node(s) that were not disposed safely.");
        }

        foreach (var node in CreatedNodes.ToArray()) {
            if (node.ResNode is null) continue;
            if (node.ResNode->ParentNode is not null) continue;
            if (node.IsAddonRootNode) continue;

            IPluginLog.Get().Warning($"Forcing disposal of: {node.GetType()}");
        }
    }

    /// <summary>
    /// Warning, this is only to ensure there are no memory leaks.
    /// Ensure you have detached nodes safely from native ui before disposing.
    /// </summary>
    internal static void DisposeNodes() {
        foreach (var node in CreatedNodes.ToArray()) {
            if (node.ResNode is null) continue;
            if (node.ResNode->ParentNode is not null) continue;
            if (node.IsAddonRootNode) continue;

            node.Dispose();
        }
    }

    /// <summary>
    /// Finalizer invocation from GC, this shouldn't be called unless a node was leaked and then not cleaned up by <see cref="KamiToolKitLibrary.Dispose"/>
    /// </summary>
    ~NodeBase() {
        IPluginLog.Get().Warning($"Leaked node detected via finalizer, disposing {GetType()}");
        Dispose();
    }

    /// <summary>
    /// Dispose associated resources. If a resource modifies native state directly guard it with isNativeDestructor
    /// </summary>
    /// <param name="isNativeDestructor">
    /// Indicates if the dispose call should try to completely clean up all resources,
    /// or if it should only clean up managed resources. When false, be sure to only dispose
    /// resources that exist in managed spaces, as the game has already cleaned up everything else.
    /// </param>
    protected virtual void Dispose(bool isNativeDestructor) {

        // Dispose of managed resources that must be disposed regardless of how dispose is invoked
        DisposeEvents();
        DisableEditMode(NodeEditMode.Move | NodeEditMode.Resize);
    }

    /// <summary>
    /// Replaces this node's entire virtual table to ensure that C#'s managed space gets notified of the game's unmanaged node dtor.
    /// </summary>
    protected void BuildVirtualTable() {
        // Back up original destructor pointer
        originalVirtualTable = ResNode->VirtualTable;

        // Overwrite virtual table with a custom copy,
        // Note: Currently there are only 2 virtual functions, but there's no harm in copying more for if they ever add more vfuncs to the game.
        modifiedVirtualTable = (AtkResNode.AtkResNodeVirtualTable*) IMemorySpace.GetUISpace()->AllocateZeroedArray<nint>(4);
        NativeMemory.Copy(ResNode->VirtualTable, modifiedVirtualTable, 0x8 * 4);
        ResNode->VirtualTable = modifiedVirtualTable;

        // Pin managed function to virtual table entry
        destroyFunction = Destroy;

        // Replace native destructor with
        modifiedVirtualTable->Destroy = (delegate* unmanaged<AtkResNode*, bool, void>)Marshal.GetFunctionPointerForDelegate(destroyFunction);
    }

    /// <summary>
    /// Pinned managed function that is used to replace the native virtual tables dtor function pointer.
    /// </summary>
    protected void Destroy(AtkResNode* thisPtr, bool free) {
        Dispose(isNativeDestructor: true);

        originalVirtualTable->Destroy(thisPtr, free);

        IMemorySpace.Free(modifiedVirtualTable);
        modifiedVirtualTable = null;

        IPluginLog.Get().Verbose($"Native has disposed node {GetType()}");
        GC.SuppressFinalize(this);
        CreatedNodes.Remove(this);

        IsDisposed = true;
    }

    // To be invoked from NodeBase.Dispose(bool, bool).
    /// <summary>
    /// Invokes the original game's destroy function without calling back to the native disposal method.
    /// </summary>
    /// <remarks>
    /// This is intended to be used from <see cref="NodeBase"/> after the managed disposal functions have been invoked.
    /// </remarks>
    protected void OriginalDestroy(AtkResNode* thisPtr, bool free) {
        originalVirtualTable->Destroy(thisPtr, free);

        IMemorySpace.Free(modifiedVirtualTable);
        modifiedVirtualTable = null;

        GC.SuppressFinalize(this);
        CreatedNodes.Remove(this);

        IsDisposed = true;
    }
}
