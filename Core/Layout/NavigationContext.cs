namespace KamiToolKit.Core.Layout;

/// <summary>
/// Carries the shared next-index allocator through a layout tree.
/// </summary>
public sealed class NavigationContext {

    /// <summary>
    /// Gets or sets the current nav index.
    /// </summary>
    public int CurrentIndex { get; set; }
}
