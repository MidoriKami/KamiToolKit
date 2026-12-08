using System;
using System.Numerics;
using Dalamud.Plugin.Services;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Internal;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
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
            Size = new Vector2(200.0f, 100.0f),
        };

        var labelNode = new TextNode {
            Position = new Vector2(60.0f, 0.0f),
            Size = new Vector2(140.0f, 24.0f),
            String = label,
        };
        labelNode.AttachNode(node);

        var iconImageNode = new IconImageNode {
            Position = new Vector2(0.0f, 26.0f),
            Size = new Vector2(48.0f, 48.0f),
            IconId = initialIcon,
        };
        iconImageNode.AttachNode(node);

        var iconIdLayoutNode = new VerticalListNode {
            Position = new Vector2(60.0f, 26.0f),
            Size = new Vector2(140.0f, 44.0f),
            ItemSpacing = 2.0f,
        };
        iconIdLayoutNode.AddNode(new TextNode {
            Size = new Vector2(140.0f, 16.0f),
            String = "Icon ID",
        });

        var iconIdInputNode = new NumericInputNode {
            Size = new Vector2(140.0f, 24.0f),
            Value = (int)initialIcon,
            OnValueUpdate = value => {
                iconImageNode.IconId = (uint)value;
                onIconChanged((uint)value);
            },
        };
        iconIdLayoutNode.AddNode(iconIdInputNode);
        iconIdLayoutNode.AttachNode(node);

        var openIconDataButton = new TextButtonNode {
            Position = new Vector2(60.0f, 74.0f),
            Size = new Vector2(140.0f, 24.0f),
            String = "Browse Icons",
            OnClick = () => ICommandManager.Get().ProcessCommand("/xldata icons"),
        };
        openIconDataButton.AttachNode(node);

        configure?.Invoke(node);

        return builder.AddNode(node);
    }

    /// <summary>
    /// Adds the icon selection layout used by the configuration addon.
    /// </summary>
    public static NodeBuilder IconSelect(this NodeBuilder builder, ReadOnlySeString label, uint initialIcon, Action<uint> onIconChanged, Action<INode>? configure = null)
        => builder.IconSelect(label, initialIcon, onIconChanged, out _, configure);
}
