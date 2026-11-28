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
    /// <param name="orientation">The direction of the edge.</param>
    /// <param name="end">Whether to get the trailing edge.</param>
    IEnumerable<INavigationTarget> GetNavigationBoundaryTargets(LayoutOrientation orientation, bool end);
}