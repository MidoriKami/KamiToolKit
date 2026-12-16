using System.Drawing;
using System.Numerics;
using Dalamud.Interface;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;

namespace KamiToolKit.Data.ListItemNodes;

/// <summary>
/// Implementation of <see cref="ListItemNode{T}"/> for displaying a loaded <see cref="AtkUnitBase"/>
/// </summary>
public class WindowListItemNode : ListItemNode<Pointer<AtkUnitBase>>, IListItemNode {

    /// <inheritdoc/>
    public static float ItemHeight => 36.0f;

    /// <inheritdoc/>
    protected override unsafe void SetNodeData(Pointer<AtkUnitBase> itemData) {
        if (itemData.Value is null) return;

        if (itemData.Value->IsVisible) {
            VisibilityTextNode.String = "Visible";
            VisibilityTextNode.TextColor = KnownColor.Lime.Vector();
        }
        else {
            VisibilityTextNode.String = "Hidden";
            VisibilityTextNode.TextColor = KnownColor.LightGray.Vector();
        }

        AddonNameTextNode.String = itemData.Value->NameString;
    }

    /// <summary>
    /// Constructs a new <see cref="WindowListItemNode"/>
    /// </summary>
    public WindowListItemNode() {
        VisibilityTextNode = new TextNode {
            AlignmentType = AlignmentType.Right,
            TextFlags = TextFlags.Emboss,
            FontSize = 12,
        };
        VisibilityTextNode.AttachNode(this);

        AddonNameTextNode = new TextNode {
            TextFlags = TextFlags.Ellipsis | TextFlags.Emboss,
        };
        AddonNameTextNode.AttachNode(this);
    }

    /// <inheritdoc />
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        VisibilityTextNode.Size = new Vector2(64.0f, Height);
        VisibilityTextNode.Position = new Vector2(Width - VisibilityTextNode.Width - 8.0f, 0.0f);

        AddonNameTextNode.Size = new Vector2(Width - VisibilityTextNode.Width - 24.0f, Height);
        AddonNameTextNode.Position = new Vector2(8.0f, 0.0f);
    }

    private TextNode VisibilityTextNode { get; }
    private TextNode AddonNameTextNode { get; }
}
