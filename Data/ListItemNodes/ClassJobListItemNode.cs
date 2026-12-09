using Dalamud.Plugin.Services;
using KamiToolKit.Internal;
using Lumina.Excel.Sheets;

namespace KamiToolKit.Data.ListItemNodes;

/// <summary>
/// Compact list item node that just shows a inline icon next to the classjob name.
/// </summary>
public class ClassJobListItemNode : CompactListItemNode<ClassJob> {

    /// <inheritdoc/>
    protected override void SetNodeData(ClassJob itemData) {
        IconImageNode.IconId = itemData.RowId + 62000;
        LabelTextNode.String = ISeStringEvaluator.Get().EvaluateFromAddon(698, [itemData.RowId]);
    }
}
