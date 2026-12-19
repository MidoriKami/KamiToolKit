using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Layout;
using KamiToolKit.Internal.Classes;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Layout;

namespace KamiToolKit.Core.Primitives;

public abstract unsafe partial class NodeBase {

    internal readonly List<NodeBase> ChildNodes = [];
    private NodeBase? parentNode;
    private bool suppressAddonUpdate;

    internal NodeBase? ParentNode => parentNode;

    internal AtkUldManager* ParentUldManager { get; set; }
    internal AtkUnitBase* ParentAddon { get; private set; }

    /// <summary>
    /// Attaches this node to targetAddon's root node using targetPosition as the relative positioning.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public void AttachNode(NativeAddon? targetAddon, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformManagedAttach(targetAddon, targetPosition);

    /// <inheritdoc cref="AttachNode(NativeAddon?,KamiToolKit.Core.Enums.NodePosition)"/>
    public void AttachNode(AtkUnitBase* targetAddon, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformNativeAttach(targetAddon is not null ? targetAddon->RootNode : null, targetPosition);

    /// <summary>
    /// Attaches this node to the targetNode node using targetPosition to determine where to insert the node relatively.
    /// </summary>
    [OverloadResolutionPriority(1)]
    public void AttachNode(NodeBase? targetNode, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformManagedAttach(targetNode, targetPosition);

    /// <inheritdoc cref="AttachNode(NodeBase?, NodePosition)"/>
    public void AttachNode(ILayoutNode? targetNode, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformManagedAttach((NodeBase?)targetNode, targetPosition);

    /// <inheritdoc cref="AttachNode(NodeBase?, NodePosition)"/>
    public void AttachNode(AtkResNode* targetNode, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformNativeAttach(targetNode, targetPosition);

    /// <inheritdoc cref="AttachNode(NodeBase?, NodePosition)"/>
    public void AttachNode(AtkImageNode* targetNode, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformNativeAttach((AtkResNode*)targetNode, targetPosition);

    /// <inheritdoc cref="AttachNode(NodeBase?, NodePosition)"/>
    public void AttachNode(AtkTextNode* targetNode, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformNativeAttach((AtkResNode*)targetNode, targetPosition);

    /// <inheritdoc cref="AttachNode(NodeBase?, NodePosition)"/>
    public void AttachNode(AtkNineGridNode* targetNode, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformNativeAttach((AtkResNode*)targetNode, targetPosition);

    /// <inheritdoc cref="AttachNode(NodeBase?, NodePosition)"/>
    public void AttachNode(AtkCounterNode* targetNode, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformNativeAttach((AtkResNode*)targetNode, targetPosition);

    /// <inheritdoc cref="AttachNode(NodeBase?, NodePosition)"/>
    public void AttachNode(AtkCollisionNode* targetNode, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformNativeAttach((AtkResNode*)targetNode, targetPosition);

    /// <inheritdoc cref="AttachNode(NodeBase?, NodePosition)"/>
    public void AttachNode(AtkClippingMaskNode* targetNode, NodePosition targetPosition = NodePosition.AsLastChild)
        => PerformNativeAttach((AtkResNode*)targetNode, targetPosition);

    /// <inheritdoc cref="AttachNode(NodeBase?, NodePosition)"/>
    public void AttachNode(AtkComponentNode* targetNode, NodePosition targetPosition = NodePosition.AfterAllSiblings)
        => PerformNativeAttach((AtkResNode*)targetNode, targetPosition);

    /// <summary>
    /// Detaches this node from the current tree, and removes native references to it.
    /// This is only intended to be used for very specific use cases.
    /// Generally speaking you probably want "Dispose" instead.
    /// </summary>
    /// <remarks>
    /// <em>Do not call this immediately before calling dispose!</em>
    /// </remarks>
    public void DetachNode() {
        ThreadSafety.AssertMainThread();
        if (ResNode is null) return;

        UnlinkFromNative();
        RemoveUldManagerObjectReferences();
        RemoveParentNodeReferences();
        RemoveParentAddonReferences();
    }

    /// <summary>
    /// Re-links and reattaches node to the target node
    /// </summary>
    /// <remarks>
    /// Main use-case is DropDownNode's Popup List.
    /// </remarks>
    public void ReattachNode(AtkResNode* newTarget) {
        if (ResNode == newTarget) {
            IPluginLog.Get().Warning("Attempted to attach self to self, attach was aborted.");
            return;
        }

        if (newTarget is null) return;

        DetachNode();
        AttachNode(newTarget);
    }

    /// <summary>
    /// Initializes text placeholders for this node and its children.
    /// </summary>
    public void InitializeText() {
        if (ParentUldManager is null) return;

        ParentUldManager->SetupText();
    }

    /// <summary>
    /// Initializes text placeholders for this node and all child ULD managers.
    /// </summary>
    public void InitializeTextRecursive() {
        if (ParentUldManager is null) return;

        ParentUldManager->SetupTextRecursive();
    }

    /// <summary>
    /// Refreshes the native collision list for the addon this node is attached to.
    /// </summary>
    protected void UpdateParentCollision() {
        if (ParentAddon is not null) {
            ParentAddon->UpdateCollisionNodeList(false);
        }
    }

    private void PerformManagedAttach(NativeAddon? targetAddon, NodePosition targetPosition = NodePosition.AsLastChild) {
        ThreadSafety.AssertMainThread();
        if (targetAddon is null) return;

        PerformNativeAttach(targetAddon.RootNode, targetPosition);

        parentNode = targetAddon.RootNode;
        parentNode.ChildNodes.Add(this);

        // We are attaching to an addon directly, start id at base id.
        var nextId = NodeIdBase;
        SetNodeIds(this, ref nextId);

        NavigationTree.RefreshNavigation(this);
    }

    private void PerformManagedAttach(NodeBase? targetNode, NodePosition targetPosition) {
        if (this == targetNode) {
            IPluginLog.Get().Warning("Attempted to attach self to self, attach was aborted.");
            return;
        }

        ThreadSafety.AssertMainThread();
        if (targetNode is null) return;

        // Guard against double-attach, double attaching will deadlock the game.
        var childNodeList = targetPosition switch {
            NodePosition.AsFirstChild or NodePosition.AsLastChild
                => targetNode.ChildNodes,

            NodePosition.BeforeAllSiblings or NodePosition.AfterAllSiblings or NodePosition.BeforeTarget or NodePosition.AfterTarget
                => targetNode.parentNode?.ChildNodes,

            _ => null,
        };

        if (childNodeList?.Any(childNode => childNode == this) ?? false) {
            IPluginLog.Get().Warning("Attempted to double-attach node to parent, attach was aborted.");
            return;
        }

        PerformNativeAttach(targetNode, targetPosition);

        parentNode = targetNode;
        parentNode.ChildNodes.Add(this);

        // We are attaching to an existing NodeBase,
        // find the max id for that nodes tree, and then adjust our child ids.
        AdjustChildNodeIdsFromParent();

        // LayoutNode's managed add path refreshes navigation after its layout update.
        if (targetNode is not LayoutNode) {
            NavigationTree.RefreshNavigation(this);
        }
    }

    private void PerformNativeAttach(AtkResNode* targetNode, NodePosition targetPosition) {
        if (ResNode == targetNode) {
            IPluginLog.Get().Warning("Attempted to attach self to self, attach was aborted.");
            return;
        }

        ThreadSafety.AssertMainThread();
        if (targetNode is null) return;

        if (targetNode->GetNodeType() is NodeType.Component) {

            // If target is a ComponentNode,
            // then we don't ever wanna be a child of the ComponentNode itself,
            // we will want to be a sibling of the root node.
            // Therefore, redirect the target position to be siblings.
            targetPosition = targetPosition switch {
                NodePosition.AsLastChild => NodePosition.AfterAllSiblings,
                NodePosition.AsFirstChild => NodePosition.BeforeAllSiblings,
                _ => targetPosition,
            };

            // If however, we are using BeforeTarget or AfterTarget,
            // then we do want to attach to the ComponentNode
            // else, attach to its root node.
            var componentNode = targetNode->GetAsAtkComponentNode();
            if (componentNode is not null) {
                targetNode = targetPosition switch {
                    NodePosition.AfterTarget => targetNode,
                    NodePosition.BeforeTarget => targetNode,
                    NodePosition.AfterAllSiblings => componentNode->Component->UldManager.RootNode,
                    NodePosition.BeforeAllSiblings => componentNode->Component->UldManager.RootNode,
                    _ => throw new ArgumentOutOfRangeException(nameof(targetPosition), targetPosition, null),
                };
            }
        }

        NodeLinker.AttachNode(this, targetNode, targetPosition);
        UpdateParentAddon(targetNode);
        UpdateNative();

        // We need to set id's but only if the target is a native node,
        // if its custom we already set them by now.
        if (targetNode->NodeId < NodeIdBase) {
            var nextId = NodeIdBase;
            SetNodeIds(this, ref nextId);
        }
    }

    private void UnlinkFromNative() {
        NodeLinker.DetachNode(ResNode);
        ResNode->ParentNode = null;
        ResNode->NextSiblingNode = null;
        ResNode->PrevSiblingNode = null;
    }

    private void RemoveUldManagerObjectReferences() {
        if (ParentUldManager is null) return;

        ParentUldManager->RemoveNodeFromObjectList(this);
        ParentUldManager = null;
    }

    private void RemoveParentAddonReferences() {
        if (ParentAddon is null) return;

        if (!suppressAddonUpdate) {
            ParentAddon->UldManager.UpdateDrawNodeList();
            ParentAddon->UpdateCollisionNodeList(false);
        }

        ParentAddon = null;

        foreach (var child in GetAllChildren(this)) {
            child.ParentAddon = null;
        }
    }

    private void RemoveParentNodeReferences() {
        if (parentNode is null) return;

        parentNode.ChildNodes.Remove(this);
        parentNode = null;
    }

    private void UpdateNative() {
        if (ResNode is null) return;

        // Set this node and all children to dirty to have the
        // game recalc their visible location.
        MarkDirty();

        if (ParentUldManager is null) {
            ParentUldManager = GetUldManagerForNode(this);
        }

        if (ParentUldManager is not null) {
            ParentUldManager->AddNodeToObjectList(this);

            foreach (var child in GetLocalChildren(this)) {
                child.ParentUldManager = ParentUldManager;
            }

            if (this is TextNode { TextId: not 0 } || GetLocalChildren(this).Any(child => child is TextNode { TextId: not 0 })) {
                InitializeText();
            }
        }

        if (ParentAddon is not null) {
            if (ParentAddon->NameString is "NamePlate") {
                IPluginLog.Get().Warning("Warning, attaching to AddonNamePlate is not supported. Use OverlayController instead.");
            }

            ParentAddon->UldManager.UpdateDrawNodeList();
            ParentAddon->UpdateCollisionNodeList(false);
        }
    }

    private void UpdateParentAddon(AtkResNode* node) {
        if (parentNode is not null && parentNode.ParentAddon is not null) {
            ParentAddon = parentNode.ParentAddon;
        }
        else if (ParentAddon is null) {
            var targetParentAddon = RaptureAtkUnitManager.Instance()->GetAddonByNode(node);
            if (targetParentAddon is not null) {
                ParentAddon = targetParentAddon;
            }
        }

        if (ParentAddon is not null) {
            foreach (var child in GetAllChildren(this)) {
                child.ParentAddon = ParentAddon;
            }
        }
    }

    private AtkUldManager* GetUldManagerForNode(AtkResNode* node) {
        if (node is null) return null;

        var targetNode = node;

        if (targetNode->GetNodeType() is NodeType.Component) {
            targetNode = targetNode->ParentNode;
        }

        // Try to get UldManager via the first parent that is a component
        while (targetNode is not null) {
            if (targetNode->GetNodeType() is NodeType.Component) {
                var componentNode = (AtkComponentNode*)targetNode;
                return &componentNode->Component->UldManager;
            }

            targetNode = targetNode->ParentNode;
        }

        // We failed to find a parent component, try to get a parent addon instead
        if (ParentAddon is not null) {
            return &ParentAddon->UldManager;
        }

        return null;
    }

    private static IEnumerable<NodeBase> GetAllChildren(NodeBase parent) {
        foreach (var child in parent.ChildNodes) {
            yield return child;
            foreach (var childNode in GetAllChildren(child)) {
                yield return childNode;
            }
        }
    }

    internal static IEnumerable<NodeBase> GetLocalChildren(NodeBase parent) {
        if (parent is ComponentNode) yield break;

        foreach (var child in parent.ChildNodes) {
            yield return child;

            if (child is ComponentNode) continue;
            foreach (var childNode in GetLocalChildren(child)) {
                yield return childNode;
            }
        }
    }

    private static void SetNodeIds(NodeBase node, ref uint nextId) {
        if (node.NodeId < NodeIdBase) return;

        node.NodeId = nextId++;

        AdjustChildIds(node, ref nextId);
    }

    private static void AdjustChildIds(NodeBase node, ref uint nextId) {

        foreach (var childNode in node.ChildNodes) {
            if (childNode.NodeId < NodeIdBase) continue;

            childNode.NodeId = nextId++;

            // If component, set the component node itself, but then reset index
            // so its children start after the highest native child ID and grow sequentially.
            if (childNode is ComponentNode) {
                uint childNextId = 1;

                // The component might have some nodes that have fixed ID's, but may also have other nodes without fixed ids.
                // Start the highest fixed id value.
                foreach (var grandChild in childNode.ChildNodes) {
                    if (grandChild.NodeId >= NodeIdBase) continue;
                    childNextId = Math.Max(childNextId, grandChild.NodeId + 1);
                }
                AdjustChildIds(childNode, ref childNextId);
            }
            else {
                AdjustChildIds(childNode, ref nextId);
            }
        }
    }

    private void AdjustChildNodeIdsFromParent() {
        if (parentNode is null) return;

        var maxId = parentNode.ChildNodes
            .SelectMany(child => GetAllChildren(child).Prepend(child).Select(n => n.NodeId))
            .DefaultIfEmpty(parentNode.NodeId)
            .Max();

        var nextId = maxId + 1;
        SetNodeIds(this, ref nextId);
    }
}
