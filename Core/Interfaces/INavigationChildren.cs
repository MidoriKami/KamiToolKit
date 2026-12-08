using System.Collections.Generic;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Primitives;

namespace KamiToolKit.Core.Interfaces;

/// <summary>
/// Exposes a node's ordered navigation children and the targets along its outer edges.
/// </summary>
public interface INavigationChildren {

    /// <summary>
    /// Gets the children in their logical navigation order.
    /// </summary>
    IEnumerable<NodeBase> NavigationChildren { get; }

    /// <summary>
    /// Gets the focusable targets along one outer edge of the node.
    /// </summary>
    /// <param name="edge"></param>
    IEnumerable<INavigationTarget> GetNavigationTargets(NavigationEdge edge);

    /// <summary>
    /// Sets navigation targets outside this node's subtree.
    /// </summary>
    /// <param name="previous">The target to navigate to from the left edge.</param>
    /// <param name="next">The target to navigate to from the right edge.</param>
    void SetNavigationNeighbors(INavigationTarget? previous, INavigationTarget? next) { }
}
