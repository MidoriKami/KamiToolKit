using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;

namespace KamiToolKit.Data.ListItemNodes;

/// <summary>
/// Base class for compact list item nodes that display an icon next to a name.
/// </summary>
/// <typeparam name="T">The type of item represented by the list node.</typeparam>
public abstract class CompactListItemNode<T> : ListItemNode<T>, IListItemNode {

    /// <summary>
    /// Gets the icon node used to display the item.
    /// </summary>
    protected IconImageNode IconImageNode { get; }

    /// <summary>
    /// Gets the text node used to display the item's name.
    /// </summary>
    protected TextNode LabelTextNode { get; }

    /// <inheritdoc/>
    public static float ItemHeight => 24.0f;

    /// <summary>
    /// Constructs a new compact list item node.
    /// </summary>
    protected CompactListItemNode() {
        IconImageNode = new IconImageNode();
        IconImageNode.AttachNode(this);

        LabelTextNode = new TextNode {
            TextFlags = TextFlags.Ellipsis,
        };
        LabelTextNode.AttachNode(this);
    }

    /// <inheritdoc/>
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        IconImageNode.Size = new Vector2(ItemHeight, ItemHeight);
        IconImageNode.Position = new Vector2(0.0f, 0.0f);

        LabelTextNode.Size = new Vector2(Width - ItemHeight - 4.0f, Height);
        LabelTextNode.Position = new Vector2(ItemHeight + 4.0f, 0.0f);
    }
}
