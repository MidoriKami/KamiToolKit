using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Interfaces;

namespace KamiToolKit.UI.Nodes.Components;

internal class DropDownListItemNode<T> : ListItemNode<T>, IListItemNode {

    public static float ItemHeight => 22.0f;

    protected TextNode LabelNode { get; }

    protected override void SetNodeData(T itemData) {
        if (ReferenceData is not DropDownNode<T> dropDownNode) return;

        LabelNode.String = dropDownNode.GetLabelFunction?.Invoke(itemData) ?? "DropDownNode.GetLabelFunction was not set.";
    }

    public DropDownListItemNode() {
        LabelNode = new TextNode {
            Position = new Vector2(10.0f, 1.0f),
            TextColor = ColorHelper.GetColor(8),
            TextOutlineColor = ColorHelper.GetColor(7),
            FontType = FontType.Axis,
            FontSize = 14,
            AlignmentType = AlignmentType.Left,
            TextFlags = TextFlags.Ellipsis,
        };
        LabelNode.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        LabelNode.Size = new Vector2(Width - 10.0f, Height - 1.0f);
    }
}
