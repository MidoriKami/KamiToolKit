namespace KamiToolKit.Core.Interfaces.Nodes;

/// <summary>
/// Interface representing a checkbox node.
/// </summary>
public interface ICheckboxNode : IComponentNode, ITextLabel, ICheckable {

    /// <summary>
    /// Gets or sets whether the text should be truncated.
    /// </summary>
    bool TruncateText { get; set; }
}
