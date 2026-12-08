using System.Collections.Generic;
using System.Linq;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Primitives;

namespace KamiToolKit.UI.Nodes.Layout;

/// <summary>
/// Provides structural navigation tree traversal helpers.
/// </summary>
internal static class NavigationTree {

    /// <summary>
    /// Gets a nodes children, or nav children if available.
    /// </summary>
    internal static IEnumerable<NodeBase> GetNavigationChildren(NodeBase node)
        => node is INavigationChildren navigationChildren ? navigationChildren.NavigationChildren : node.ChildNodes;

    /// <summary>
    /// Refreshes navigation from the root layout containing the supplied node.
    /// </summary>
    internal static void RefreshNavigation(NodeBase node) {
        LayoutNode? root = null;
        foreach (var current in GetNodeAndAncestors(node)) {
            if (current is not LayoutNode layout) continue;
            if (layout.IsNavigationRefreshSuppressed) return;

            root = layout;
        }

        root?.TryRefreshNavigation(node);
    }

    private static IEnumerable<NodeBase> GetNodeAndAncestors(NodeBase node) {
        yield return node;

        if (node.ParentNode is { } parent) {
            foreach (var ancestor in GetNodeAndAncestors(parent)) {
                yield return ancestor;
            }
        }
    }

    /// <summary>
    /// Gets all focusable targets in a node's navigation subtree.
    /// </summary>
    internal static IEnumerable<INavigationTarget> GetNavigationTargets(NodeBase? node) {
        if (node is null) yield break;

        // Note, this is in fact valid C#, yield return target adds this node to the IEnumerable,
        // where yield break is effectively a real return.
        if (node is INavigationTarget target) {
            yield return target;
            yield break;
        }

        foreach (var childTarget in GetNavigationChildren(node).SelectMany(GetNavigationTargets)) {
            yield return childTarget;
        }
    }

    /// <summary>
    /// Gets the focusable targets along one outer edge of a node.
    /// </summary>
    internal static IEnumerable<INavigationTarget> GetNavigationTargets(NodeBase? node, NavigationEdge edge) {
        if (node is null) yield break;

        if (node is INavigationTarget target) {
            if (target.NavIndex is not 0) {
                yield return target;
            }
            yield break;
        }

        if (node is INavigationChildren navigationChildren) {
            foreach (var childTarget in navigationChildren.GetNavigationTargets(edge)) {
                yield return childTarget;
            }
            yield break;
        }

        foreach (var child in GetNavigationChildren(node)) {
            foreach (var childTarget in GetNavigationTargets(child, edge)) {
                yield return childTarget;
            }
        }
    }

    /// <summary>
    /// Gets the focusable targets along an outer edge of a sequential layout.
    /// </summary>
    internal static IEnumerable<INavigationTarget> GetSequentialTargets(IEnumerable<NodeBase> children, LayoutOrientation layoutOrientation, NavigationEdge edge) {
        var isCrossAxisEdge = layoutOrientation switch {
            LayoutOrientation.Vertical => edge is NavigationEdge.Left or NavigationEdge.Right,
            LayoutOrientation.Horizontal => edge is NavigationEdge.Top or NavigationEdge.Bottom,
            _ => false,
        };

        if (isCrossAxisEdge) {
            foreach (var child in children) {
                foreach (var target in GetNavigationTargets(child, edge)) {
                    yield return target;
                }
            }
            yield break;
        }

        var nodes = edge is NavigationEdge.Right or NavigationEdge.Bottom ? children.Reverse() : children;

        foreach (var child in nodes) {
            var targets = GetNavigationTargets(child, edge).ToArray();
            if (targets.Length is 0) continue;

            foreach (var target in targets) {
                yield return target;
            }
            yield break;
        }
    }

    /// <summary>
    /// Connects adjacent child groups along a layout's declared axis without wrapping.
    /// </summary>
    internal static void LinkAdjacentNavigationGroups(IEnumerable<NodeBase> children, LayoutOrientation orientation) {
        var startEdge = orientation is LayoutOrientation.Horizontal ? NavigationEdge.Left : NavigationEdge.Top;
        var endEdge = orientation is LayoutOrientation.Horizontal ? NavigationEdge.Right : NavigationEdge.Bottom;

        var groups = children
            .Select(child => (
                Node: child,
                Start: GetNavigationTargets(child, startEdge).ToArray(),
                End: GetNavigationTargets(child, endEdge).ToArray()))
            .Where(group => group.Start.Length is not 0 || group.End.Length is not 0)
            .ToArray();

        // Shift the groups, and then link them to each other adjacently.
        foreach (var (group, next) in groups.Zip(groups.Skip(1))) {
            if (group.End.Length is 0 || next.Start.Length is 0) continue;

            foreach (var target in group.End) {
                if (orientation is LayoutOrientation.Horizontal) {
                    target.NavRight = next.Start[0].NavIndex;
                }
                else {
                    target.NavDown = next.Start[0].NavIndex;
                }
            }

            foreach (var target in next.Start) {
                if (orientation is LayoutOrientation.Horizontal) {
                    target.NavLeft = group.End[0].NavIndex;
                }
                else {
                    target.NavUp = group.End[0].NavIndex;
                }
            }
        }

        if (orientation is not LayoutOrientation.Vertical) return;

        for (var index = 0; index < groups.Length; index++) {
            if (groups[index].Node is not INavigationChildren navigationChildren) continue;

            var previous = index > 0 ? groups[index - 1].End.FirstOrDefault() : null;
            var next = index + 1 < groups.Length ? groups[index + 1].Start.FirstOrDefault() : null;
            navigationChildren.SetNavigationNeighbors(previous, next);
        }
    }
}
