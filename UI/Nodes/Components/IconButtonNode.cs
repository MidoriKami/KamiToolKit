using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.UI.Nodes.Simplified;

namespace KamiToolKit.UI.Nodes.Components;

/// <summary>
/// Specialization of a button representing a clickable game icon via IconId.
/// </summary>
/// <remarks>
/// Uses a GameIconId to display that icon as the decorator for the button.
/// </remarks>
public class IconButtonNode : ButtonBase<IconButtonNode>, IIconButtonNode {

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public NineGridNode BackgroundNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public IconImageNode ImageNode { get; }

    /// <inheritdoc/>
    public uint IconId {
        get => ImageNode.IconId;
        set => ImageNode.IconId = value;
    }

    /// <inheritdoc/>
    public bool IsIconDisabled {
        get => !ImageNode.NodeFlags.HasFlag(NodeFlags.Enabled);
        set => ImageNode.NodeFlags = value ? ImageNode.NodeFlags & ~NodeFlags.Enabled : ImageNode.NodeFlags | NodeFlags.Enabled;
    }

    /// <summary>
    /// Constructs a new <see cref="IconButtonNode"/>.
    /// </summary>
    public IconButtonNode() {
        BackgroundNode = new SimpleNineGridNode {
            TexturePath = "ui/uld/BgParts.tex",
            TextureSize = new Vector2(32.0f, 32.0f),
            TextureCoordinates = new Vector2(33.0f, 65.0f),
            TopOffset = 8.0f,
            LeftOffset = 8.0f,
            RightOffset = 8.0f,
            BottomOffset = 8.0f,
        };
        BackgroundNode.AttachNode(this);

        ImageNode = new IconImageNode {
            TextureSize = new Vector2(32.0f, 32.0f),
            FitTexture = true,
        };
        ImageNode.AttachNode(this);

        LoadTimelines();

        InitializeComponentEvents();
    }

    /// <inheritdoc />
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        ImageNode.Size = Size - new Vector2(16.0f, 16.0f);
        ImageNode.Position = BackgroundNode.Position + new Vector2(BackgroundNode.LeftOffset, BackgroundNode.TopOffset);
        BackgroundNode.Size = Size;
    }

    private void LoadTimelines()
        => LoadThreePartTimelines(this, BackgroundNode, ImageNode, new Vector2(8.0f, 8.0f));
}
