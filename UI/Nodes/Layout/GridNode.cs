using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Core.Layout;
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

        for (var index = 0; index < NodeList.Count; index++) {
            var cell = this[index];
            var column = index % columns;
            var row = index / columns;
            cell.Size = new Vector2(gridWidth, gridHeight);
            cell.Position = new Vector2(column * gridWidth, row * gridHeight);
        }
    }

    /// <inheritdoc />
    protected override void OnNavigationUpdate(NavigationContext context) {
        var columns = GridSize.Columns;

        for (var row = 0; row < GridSize.Rows; row++) {
            var previousRight = Array.Empty<INavigationTarget>();
            for (var column = 0; column < columns; column++) {
                var index = row * columns + column;
                if (index >= NodeList.Count) break;

                var left = GetNavigationTargets(NodeList[index], LayoutOrientation.Horizontal, false).ToArray();
                var right = GetNavigationTargets(NodeList[index], LayoutOrientation.Horizontal, true).ToArray();
                if (left.Length is 0 || right.Length is 0) continue;

                if (previousRight.Length is not 0) {
                    LinkTargets(previousRight, left, horizontal: true);
                }

                previousRight = right;
            }
        }

        for (var column = 0; column < columns; column++) {
            var previousBottom = Array.Empty<INavigationTarget>();
            for (var row = 0; row < GridSize.Rows; row++) {
                var index = row * columns + column;
                if (index >= NodeList.Count) break;

                var top = GetNavigationTargets(NodeList[index], LayoutOrientation.Vertical, false).ToArray();
                var bottom = GetNavigationTargets(NodeList[index], LayoutOrientation.Vertical, true).ToArray();
                if (top.Length is 0 || bottom.Length is 0) continue;

                if (previousBottom.Length is not 0) {
                    LinkTargets(previousBottom, top, horizontal: false);
                }

                previousBottom = bottom;
            }
        }
    }

    /// <inheritdoc />
    protected override IEnumerable<INavigationTarget> GetNavigationBoundaryTargets(LayoutOrientation orientation, bool end) {
        if (NodeList.Count is 0) yield break;

        var columns = GridSize.Columns;
        var lastRow = (NodeList.Count - 1) / columns;

        for (var index = 0; index < NodeList.Count; index++) {
            var column = index % columns;
            var row = index / columns;
            var onEdge = orientation switch {
                LayoutOrientation.Horizontal when end => index + 1 == NodeList.Count || (index + 1) % columns == 0,
                LayoutOrientation.Horizontal => column is 0,
                LayoutOrientation.Vertical when end => row == lastRow,
                LayoutOrientation.Vertical => row is 0,
                _ => false,
            };

            if (!onEdge) continue;

            foreach (var target in GetNavigationTargets(NodeList[index], orientation, end)) {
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
