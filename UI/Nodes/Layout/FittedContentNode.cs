using System;
using System.Collections.Generic;
using System.Numerics;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Layout;

namespace KamiToolKit.UI.Nodes.Layout;

/// <summary>
/// A layout node that fits all added child nodes to its own size.
/// </summary>
public sealed class FittedContentNode : LayoutNode, ILayoutFiller {

    /// <inheritdoc />
    public LayoutFill LayoutFill { get; set; } = LayoutFill.Both;

    /// <inheritdoc />
    protected override void OnUpdateSizes() {
        var contentSize = new Vector2(Width, Height);
        foreach (var node in NodeList) {
            node.Size = contentSize;
        }
    }

    /// <inheritdoc />
    protected override void OnUpdateLayout() {
        foreach (var node in NodeList) {
            node.Position = new Vector2(0.0f, 0.0f);
        }
    }

    /// <inheritdoc />
    protected override void OnNavigationUpdate(NavigationContext context) { }

    /// <inheritdoc />
    protected override void AssignNavigationIndices(NavigationContext context) {
        var startIndex = context.CurrentIndex;
        var nextIndex = startIndex;

        foreach (var node in Nodes) {
            var branchContext = new NavigationContext { CurrentIndex = startIndex };
            AssignNavigationIndex(node, branchContext);
            nextIndex = Math.Max(nextIndex, branchContext.CurrentIndex);
        }

        context.CurrentIndex = nextIndex;
    }

    /// <inheritdoc />
    protected override IEnumerable<INavigationTarget> GetNavigationBoundaryTargets(LayoutOrientation orientation, bool end) {
        foreach (var node in Nodes) {
            foreach (var target in GetNavigationTargets(node, orientation, end)) {
                yield return target;
            }
        }
    }
}
