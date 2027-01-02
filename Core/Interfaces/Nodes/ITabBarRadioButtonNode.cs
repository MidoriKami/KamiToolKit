namespace KamiToolKit.Core.Interfaces.Nodes;

/// <summary>
/// Interface representing a tab bar radio button node.
/// </summary>
public interface ITabBarRadioButtonNode : IClickable, ISelectable, ITextLabel, IPredefinedText, IComponentNode {

    /// <summary>
    /// Gets or sets whether this tab is checked.
    /// </summary>
    bool IsChecked { get; set; }
}
