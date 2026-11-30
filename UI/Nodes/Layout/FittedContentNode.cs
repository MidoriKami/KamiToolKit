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
    protected override void OnNavigationUpdate() { }

    /// <inheritdoc />
    protected override void AssignNavigationIndices(ref int currentIndex)
        => AssignNavigationIndicesForAlternatives(Nodes, ref currentIndex);

    /// <inheritdoc />
    protected override IEnumerable<INavigationTarget> GetNavigationTargets(NavigationEdge edge) {
        foreach (var node in Nodes) {
            foreach (var target in NavigationTree.GetNavigationTargets(node, edge)) {
                yield return target;
            }
        }
    }
}
