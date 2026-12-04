using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;

namespace KamiToolKit.Core.Interfaces.Nodes;

/// <summary>
/// Interface representing a component node.
/// </summary>
public interface IComponentNode : INode, INavigationTarget {
    /// <summary>
    /// Gets the collision node used for this component node.
    /// </summary>
    CollisionNode CollisionNode { get; }

    /// <summary>
    /// Gets the base typed component pointer.
    /// </summary>
    unsafe AtkComponentBase* ComponentBase { get; }

    /// <summary>
    /// Gets the base typed uld data pointer.
    /// </summary>
    unsafe AtkUldComponentDataBase* DataBase { get; }

    /// <summary>
    /// Gets the cursor navigation info from the component.
    /// </summary>
    ref AtkCursorNavigationInfo CursorNavInfo { get; }

    /// <summary>
    /// Gets the node used when focusing this element via controller.
    /// </summary>
    NodeBase FocusNode { get; }

    /// <summary>
    /// Gets or sets the enabled state of the component node.
    /// </summary>
    bool IsEnabled { get; set; }
}
