using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Core.Primitives;

namespace KamiToolKit.UI.Nodes.Layout;

/// <summary>
/// A layout node representing a grid.
/// </summary>
public class GridNode : LayoutNode, IGridNode {

    /// <summary>
    /// Gets the child at the specified column and row.
    /// </summary>
    public NodeBase this[int x, int y]
        => this[x + y * GridSize.Columns];

    /// <summary>
    /// Gets the child at the specified row-major index.
    /// </summary>
    public NodeBase this[int index]
        => NodeList[index];

    /// <inheritdoc />
    public required GridSize GridSize {
        get;
        init {
            if (value.Columns is 0 || value.Rows is 0) throw new IndexOutOfRangeException();

            field = value;
            UpdateLayout();
        }
    }

    /// <inheritdoc />
    protected override void OnUpdateLayout() {
        var columns = GridSize.Columns;
        var rows = GridSize.Rows;
        if (columns is 0 || rows is 0) return;

        var gridWidth = Width / columns;
        var gridHeight = Height / rows;

        foreach (var index in Enumerable.Range(0, NodeList.Count)) {
            var cell = this[index];
            var column = index % columns;
            var row = index / columns;
            cell.Size = new Vector2(gridWidth, gridHeight);
            cell.Position = new Vector2(column * gridWidth, row * gridHeight);
        }
    }

    /// <inheritdoc />
    protected override void OnNavigationUpdate() {
        var columns = GridSize.Columns;

        foreach (var row in Enumerable.Range(0, GridSize.Rows)) {
            var previousRight = Array.Empty<INavigationTarget>();
            foreach (var column in Enumerable.Range(0, columns)) {
                var index = row * columns + column;
                if (index >= NodeList.Count) break;

                var left = NavigationTree.GetNavigationTargets(NodeList[index], NavigationEdge.Left).ToArray();
                var right = NavigationTree.GetNavigationTargets(NodeList[index], NavigationEdge.Right).ToArray();
                if (left.Length is 0 || right.Length is 0) continue;

                if (previousRight.Length is not 0) {
                    LinkTargets(previousRight, left, horizontal: true);
                }

                previousRight = right;
            }
        }

        foreach (var column in Enumerable.Range(0, columns)) {
            var previousBottom = Array.Empty<INavigationTarget>();
            foreach (var row in Enumerable.Range(0, GridSize.Rows)) {
                var index = row * columns + column;
                if (index >= NodeList.Count) break;

                var top = NavigationTree.GetNavigationTargets(NodeList[index], NavigationEdge.Top).ToArray();
                var bottom = NavigationTree.GetNavigationTargets(NodeList[index], NavigationEdge.Bottom).ToArray();
                if (top.Length is 0 || bottom.Length is 0) continue;

                if (previousBottom.Length is not 0) {
                    LinkTargets(previousBottom, top, horizontal: false);
                }

                previousBottom = bottom;
            }
        }
    }

    /// <inheritdoc />
    protected override IEnumerable<INavigationTarget> GetNavigationTargets(NavigationEdge edge) {
        if (NodeList.Count is 0) yield break;

        var columns = GridSize.Columns;
        var lastRow = (NodeList.Count - 1) / columns;

        foreach (var index in Enumerable.Range(0, NodeList.Count)) {
            var column = index % columns;
            var row = index / columns;
            var onEdge = edge switch {
                NavigationEdge.Right => index + 1 == NodeList.Count || (index + 1) % columns == 0,
                NavigationEdge.Left => column is 0,
                NavigationEdge.Bottom => row == lastRow,
                NavigationEdge.Top => row is 0,
                _ => false,
            };

            if (!onEdge) continue;

            foreach (var target in NavigationTree.GetNavigationTargets(NodeList[index], edge)) {
                yield return target;
            }
        }
    }

    private static void LinkTargets(IEnumerable<INavigationTarget> sources, IEnumerable<INavigationTarget> destinations, bool horizontal) {
        var sourceTargets = sources.ToArray();
        var destinationTargets = destinations.ToArray();
        if (sourceTargets.Length is 0 || destinationTargets.Length is 0) return;

        foreach (var target in sourceTargets) {
            if (horizontal) {
                target.NavRight = destinationTargets[0].NavIndex;
            }
            else {
                target.NavDown = destinationTargets[0].NavIndex;
            }
        }

        foreach (var target in destinationTargets) {
            if (horizontal) {
                target.NavLeft = sourceTargets[0].NavIndex;
            }
            else {
                target.NavUp = sourceTargets[0].NavIndex;
            }
        }
    }
}
