using System.Numerics;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Internal;
using KamiToolKit.UI.Nodes;
using Lumina.Excel.Sheets;

namespace KamiToolKit.Data.ListItemNodes;

/// <summary>
/// Compact list item node that just shows a inline icon next to the classjob name.
/// </summary>
public class CompactClassJobListItemNode : ListItemNode<ClassJob>, IListItemNode {

    /// <inheritdoc/>
    public static float ItemHeight => 24.0f;

    /// <inheritdoc/>
    protected override void SetNodeData(ClassJob itemData) {
        icon.IconId = itemData.RowId + 62000;
        text.String = ISeStringEvaluator.Get().EvaluateFromAddon(698, [itemData.RowId]);
    }

    /// <summary>
    /// Constructs a new instance of <see cref="CompactClassJobListItemNode"/>.
    /// </summary>
    public CompactClassJobListItemNode() {
        icon = new IconImageNode();
        icon.AttachNode(this);

        text = new TextNode {
            TextFlags = TextFlags.Ellipsis,
        };
        text.AttachNode(this);
    }

    /// <inheritdoc/>
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        icon.Size = new Vector2(ItemHeight, ItemHeight);
        icon.Position = new Vector2(0.0f, 0.0f);

        text.Size = new Vector2(Width - ItemHeight - 4.0f, Height);
        text.Position = new Vector2(ItemHeight + 4.0f, 0.0f);
    }

    private readonly IconImageNode icon;
    private readonly TextNode text;
}
