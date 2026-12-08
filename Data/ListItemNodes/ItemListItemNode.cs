using Lumina.Excel.Sheets;

namespace KamiToolKit.Data.ListItemNodes;

/// <summary>
/// Compact list item node that displays an item's icon and name.
/// </summary>
public class ItemListItemNode : CompactListItemNode<Item> {

    /// <inheritdoc/>
    protected override void SetNodeData(Item itemData) {
        IconImageNode.IconId = itemData.Icon;
        LabelTextNode.String = itemData.Name;
    }
}
