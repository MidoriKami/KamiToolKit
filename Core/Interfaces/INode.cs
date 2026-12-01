namespace KamiToolKit.Core.Interfaces;

/// <summary>
/// Interface representing a node with common layout properties.
/// </summary>
public interface INode :
    ISizeNode, IPositionNode, IVisibilityNode, IScaleNode, IRotationNode, IColorNode,
    IAttachableNode, ITextTooltip, IActionTooltip, IItemTooltip, IInventoryItemTooltip;
