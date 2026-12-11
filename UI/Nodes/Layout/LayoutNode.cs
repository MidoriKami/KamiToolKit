using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Layout;
using KamiToolKit.Core.Primitives;

namespace KamiToolKit.UI.Nodes.Layout;

/// <summary>
/// Abstract base for layouts that own ordered child nodes and provide a size-aware update lifecycle.
/// </summary>
public abstract class LayoutNode : ResNode, ILayoutListNode, INavigationChildren {

    private bool isUpdatingLayout;
    private bool layoutDirty;
    private bool suppressRecalculateLayout;
    private Vector2 lastLayoutSize;

    /// <inheritdoc/>
    public virtual bool ClipContents {
        get => NodeFlags.HasFlag(NodeFlags.Clip);
        set {
            if (value) {
                AddNodeFlags(NodeFlags.Clip);
            }
            else {
                RemoveNodeFlags(NodeFlags.Clip);
            }
        }
    }

    /// <inheritdoc/>
    public float ItemSpacing {
        get;
        set {
            field = value;
            UpdateLayout();
        }
    }

    /// <inheritdoc/>
    public float FirstItemSpacing {
        get;
        set {
            field = value;
            UpdateLayout();
        }
    }

    /// <inheritdoc/>
    public ICollection<NodeBase> InitialNodes {
        set => AddNode(value);
    }

    /// <inheritdoc/>
    public virtual IEnumerable<T> GetNodes<T>() where T : NodeBase
        => Nodes.OfType<T>();

    /// <inheritdoc/>
    public virtual IReadOnlyList<NodeBase> Nodes => NodeList;

    /// <summary>
    /// Gets the list of nodes managed by this layout.
    /// </summary>
    protected List<NodeBase> NodeList { get; } = [];

    /// <inheritdoc />
    public virtual IEnumerable<NodeBase> NavigationChildren => NodeList;

    IEnumerable<INavigationTarget> INavigationChildren.GetNavigationTargets(NavigationEdge edge)
        => GetNavigationTargets(edge);

    /// <summary>
    /// Gets the focusable targets along one outer edge of this layout.
    /// </summary>
    protected abstract IEnumerable<INavigationTarget> GetNavigationTargets(NavigationEdge edge);

    /// <summary>
    /// Updates the contained layout. Subclasses should override <see cref="DoUpdateLayout"/>
    /// to perform the actual layout work.
    /// </summary>
    public virtual void UpdateLayout() {
        if (suppressRecalculateLayout) return;

        // If we're already inside a layout update, just mark dirty for the final pass.
        if (isUpdatingLayout) {
            layoutDirty = true;
            return;
        }

        isUpdatingLayout = true;
        try {
            DoUpdateLayout();

            // If a nested call marked us dirty, do one more pass to propagate the changes.
            if (layoutDirty) {
                layoutDirty = false;
                DoUpdateLayout();
            }
        } finally {
            isUpdatingLayout = false;
        }

        NavigationTree.RefreshNavigation(this);
    }

    /// <summary>
    /// Automatically updates the layout when this node's size changes.
    /// </summary>
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        // Only update layout if the size has actually changed, to prevent unnecessary updates.
        if (Size != lastLayoutSize) {
            lastLayoutSize = Size;
            UpdateLayout();
        }
    }

    /// <summary>
    /// Adds a single node to the managed collection. Override this to implement specialized storage.
    /// </summary>
    protected virtual void AddNodeInternal(NodeBase node) {
        NodeList.Add(node);
        node.AttachNode(this);
    }

    /// <summary>
    /// Removes a single node from the managed collection. Override this to implement specialized storage.
    /// </summary>
    protected virtual bool RemoveNodeInternal(NodeBase node) {
        if (!NodeList.Contains(node)) return false;
        NodeList.Remove(node);
        return true;
    }

    /// <summary>
    /// Clears all managed nodes. Override this to implement specialized storage.
    /// </summary>
    protected virtual void ClearInternal() {
        foreach (var node in NodeList.ToArray()) {
            node.Dispose();
        }
        NodeList.Clear();
    }

    /// <summary>
    /// Reorders managed nodes. Override this to implement specialized storage.
    /// </summary>
    private void ReorderInternal(Comparison<NodeBase> comparison)
        => NodeList.Sort(comparison);

    /// <inheritdoc/>
    public virtual void AddNode(IEnumerable<NodeBase> nodes) {
        using (SuppressLayoutRecalculation()) {
            foreach (var node in nodes) {
                AddNodeInternal(node);
            }
        }
        UpdateLayout();
    }

    /// <inheritdoc/>
    public virtual void AddNode(NodeBase? node) {
        if (node is null) return;
        AddNodeInternal(node);
        UpdateLayout();
    }

    /// <inheritdoc/>
    public void RemoveNode(IEnumerable<NodeBase> items) {
        using (SuppressLayoutRecalculation()) {
            foreach (var node in items) {
                RemoveNodeInternal(node);
            }
        }
        UpdateLayout();
    }

    /// <inheritdoc/>
    public virtual void RemoveNode(NodeBase node) {
        if (!RemoveNodeInternal(node)) return;
        node.Dispose();
        UpdateLayout();
    }

    /// <inheritdoc/>
    public void AddSpacer(float size = 0.0f)
        => AddNode(new ResNode { Size = new Vector2(size, size) });

    /// <inheritdoc/>
    public void Clear() {
        ClearInternal();
        UpdateLayout();
    }

    /// <inheritdoc/>
    public void ReorderNodes(Comparison<NodeBase> comparison) {
        ReorderInternal(comparison);
        UpdateLayout();
    }

    private void DoUpdateLayout() {
        var oldSizes = NodeList.Select(node => node.Size).ToArray();
        UpdateChildrenLayout(oldSizes);
    }

    /// <summary>
    /// Resizes children implementing <see cref="ILayoutFiller"/> to the remaining layout space
    /// after reserving space for fixed-size children.
    /// </summary>
    private void UpdateLayoutFillerNodes() {
        var visibleNodes = NodeList.Where(node => node.IsVisible).ToArray();

        var verticalFillerCount = visibleNodes
            .Count(node => node is ILayoutFiller filler && filler.LayoutFill.HasFlag(LayoutFill.Vertical));

        var horizontalFillerCount = visibleNodes
            .Count(node => node is ILayoutFiller filler && filler.LayoutFill.HasFlag(LayoutFill.Horizontal));

        var spacing = ItemSpacing * Math.Max(0, visibleNodes.Length - 1);
        var remainingHeight = Height - FirstItemSpacing - spacing;
        var remainingWidth = Width - FirstItemSpacing - spacing;

        foreach (var node in visibleNodes) {
            if (node is ILayoutFiller filler) {
                if (!filler.LayoutFill.HasFlag(LayoutFill.Vertical)) {
                    remainingHeight -= node.Height;
                }

                if (!filler.LayoutFill.HasFlag(LayoutFill.Horizontal)) {
                    remainingWidth -= node.Width;
                }
            }
            else {
                remainingHeight -= node.Height;
                remainingWidth -= node.Width;
            }
        }

        if (verticalFillerCount > 0) {
            var fillerHeight = Math.Max(0.0f, remainingHeight / verticalFillerCount);
            foreach (var node in visibleNodes) {
                if (node is ILayoutFiller filler && filler.LayoutFill.HasFlag(LayoutFill.Vertical)) {
                    node.Height = fillerHeight;
                }
            }
        }

        if (horizontalFillerCount > 0) {
            var fillerWidth = Math.Max(0.0f, remainingWidth / horizontalFillerCount);
            foreach (var node in visibleNodes) {
                if (node is ILayoutFiller filler && filler.LayoutFill.HasFlag(LayoutFill.Horizontal)) {
                    node.Width = fillerWidth;
                }
            }
        }
    }

    /// <summary>
    /// Updates child layout and recursively updates children whose sizes changed.
    /// </summary>
    /// <remarks>
    /// This gets a bit complicated... but the idea is to let parent layouts do their
    /// things while bubbling down to children, without becoming an exponential cascade of updates.
    /// We try to only bubble updates down where things actually changed.
    /// </remarks>
    private void UpdateChildrenLayout(Vector2[] oldSizes) {
        if (NodeList.Count is 0) return;

        // set initial sizes and positions
        UpdateChildrenWithoutImmediateLayout(() => {
            UpdateLayoutFillerNodes();
            OnUpdateSizes();
            OnUpdateLayout();
        });

        // update children affected by those size changes (which should only be direct children of this node)
        UpdateChildrenWithChangedSizes(oldSizes);

        // recalculate sizes once more
        var finalSizes = NodeList.Select(node => node.Size).ToArray();
        UpdateChildrenWithoutImmediateLayout(OnUpdateSizes);

        // update children affected by that adjustment
        UpdateChildrenWithChangedSizes(finalSizes);
    }

    private void UpdateChildrenWithoutImmediateLayout(Action update) {
        var childLayoutGuards = NodeList.OfType<LayoutNode>()
            .Select(node => node.SuppressLayoutRecalculation())
            .ToArray();

        try {
            update();
        }
        finally {
            for (var index = childLayoutGuards.Length - 1; index >= 0; index--) {
                childLayoutGuards[index].Dispose();
            }
        }
    }

    private void UpdateChildrenWithChangedSizes(Vector2[] oldSizes) {
        foreach (var (node, oldSize) in NodeList.Zip(oldSizes)) {
            if (node is not ILayoutUpdatable subNode) continue;

            if (Vector2.Distance(oldSize, node.Size) > 0.5f) {
                subNode.UpdateLayout();
            }
        }
    }

    /// <summary>
    /// Invoked when this layout needs to update child node sizes.
    /// </summary>
    /// <remarks>
    /// Optional override as not all layout containers need the capability to update sizes.
    /// </remarks>
    protected virtual void OnUpdateSizes() { }

    /// <summary>
    /// Invoked when this layout needs to update child node positions.
    /// </summary>
    protected abstract void OnUpdateLayout();

    /// <summary>
    /// Invoked when this layout needs to update its navigation layout.
    /// </summary>
    protected abstract void OnNavigationUpdate();

    internal bool IsNavigationRefreshSuppressed => isUpdatingLayout || suppressRecalculateLayout;

    internal void TryRefreshNavigation(NodeBase originatingNode) {
        var currentIndex = 1;
        AssignNavigationIndices(ref currentIndex);
        UpdateNavigationLinks(this);
    }

    /// <summary>
    /// Assigns indices to this layout's component targets.
    /// </summary>
    protected virtual void AssignNavigationIndices(ref int currentIndex) {
        foreach (var node in NavigationChildren) {
            AssignNavigationIndex(node, ref currentIndex);
        }
    }

    /// <summary>
    /// Assigns indices to a node and its navigable descendants.
    /// </summary>
    protected static void AssignNavigationIndex(NodeBase node, ref int currentIndex) {
        if (node is INavigationTarget target) {
            target.NavIndex = (byte)currentIndex++;
            return;
        }

        if (node is LayoutNode layout) {
            layout.AssignNavigationIndices(ref currentIndex);
            return;
        }

        foreach (var child in NavigationTree.GetNavigationChildren(node)) {
            AssignNavigationIndex(child, ref currentIndex);
        }
    }

    /// <summary>
    /// Assigns the same index range to each mutually exclusive child branch.
    /// </summary>
    protected static void AssignNavigationIndicesForAlternatives(IEnumerable<NodeBase> nodes, ref int currentIndex) {
        var startIndex = currentIndex;
        var nextIndex = startIndex;

        foreach (var node in nodes) {
            var branchIndex = startIndex;
            AssignNavigationIndex(node, ref branchIndex);
            nextIndex = Math.Max(nextIndex, branchIndex);
        }

        currentIndex = nextIndex;
    }

    private static void UpdateNavigationLinks(NodeBase node) {
        if (node is INavigationTarget target) {
            target.NavLeft = 0;
            target.NavRight = 0;
            target.NavUp = 0;
            target.NavDown = 0;
            return;
        }

        foreach (var child in NavigationTree.GetNavigationChildren(node)) {
            UpdateNavigationLinks(child);
        }

        if (node is LayoutNode layout) {
            layout.OnNavigationUpdate();
        }
        else if (node is INavigationUpdatable updatable) {
            updatable.UpdateNavigation();
        }
    }

    private SuppressLayoutRecalcGuard SuppressLayoutRecalculation() {
        suppressRecalculateLayout = true;
        return new SuppressLayoutRecalcGuard(this);
    }

    private readonly struct SuppressLayoutRecalcGuard(LayoutNode node) : IDisposable {
        public void Dispose() => node.suppressRecalculateLayout = false;
    }
}
