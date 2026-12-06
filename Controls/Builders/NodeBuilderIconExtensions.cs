using System;
using System.Numerics;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Controls.Builders;

/// <summary>
/// Extension methods for adding icon controls to a <see cref="NodeBuilder"/>.
/// </summary>
public static class NodeBuilderIconExtensions {

    /// <summary>
    /// Adds the icon selection layout used by the configuration addon.
    /// </summary>
    public static NodeBuilder IconSelect(this NodeBuilder builder, ReadOnlySeString label, uint initialIcon, Action<uint> onIconChanged, out ResNode node, Action<INode>? configure = null) {
        node = new ResNode {
            Size = new Vector2(200.0f, 84.0f),
        };

        var labelNode = new TextNode {
            Size = new Vector2(100.0f, 24.0f),
            String = label,
        };
        labelNode.AttachNode(node);

        var iconImageNode = new IconImageNode {
            Position = new Vector2(0.0f, 28.0f),
            Size = new Vector2(48.0f, 48.0f),
            IconId = initialIcon,
        };
        iconImageNode.AttachNode(node);

        var iconIdLabelNode = new TextNode {
            Position = new Vector2(60.0f, 31.0f),
            Size = new Vector2(140.0f, 16.0f),
            String = "ID",
        };
        iconIdLabelNode.AttachNode(node);

        var iconIdInputNode = new NumericInputNode {
            Position = new Vector2(60.0f, 49.0f),
            Size = new Vector2(140.0f, 24.0f),
            Value = (int)initialIcon,
            OnValueUpdate = value => {
                iconImageNode.IconId = (uint)value;
                onIconChanged((uint)value);
            },
        };
        iconIdInputNode.AttachNode(node);

        configure?.Invoke(node);

        return builder.AddNode(node);
    }

    /// <summary>
    /// Adds the icon selection layout used by the configuration addon.
    /// </summary>
    public static NodeBuilder IconSelect(this NodeBuilder builder, ReadOnlySeString label, uint initialIcon, Action<uint> onIconChanged, Action<INode>? configure = null)
        => builder.IconSelect(label, initialIcon, onIconChanged, out _, configure);
}
