namespace KamiToolKit.Core.Interfaces;

/// <summary>
/// Represents a node that updates controller navigation recursively.
/// </summary>
public interface INavigationUpdatable {

    /// <summary>
    /// Updates this node's local navigation links.
    /// </summary>
    void UpdateNavigation();
}