namespace KamiToolKit.Core.Interfaces.Nodes;

/// <summary>
/// Interface representing a DragDropNode.
/// </summary>
public interface IDragDropNode : INode, IIcon, IDragDroppable, IQuantityDisplay {

    /// <summary>
    /// Gets or sets the visibility of the background frame.
    /// </summary>
    bool IsBackgroundShown { get; set; }
}
