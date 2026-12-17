using System.Drawing;
using System.Numerics;
using Dalamud.Interface;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Services;

namespace KamiToolKit.UI.Nodes;

/// <summary>
/// Square Image Node with Alpha background texture to represent a color.
/// </summary>
public class ColorSquareNode : ResNode, IColorSquareNode {

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public ColorImageNode SelectedColorPreviewNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public ImGuiImageNode AlphaLayerPreviewNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public ColorImageNode SelectedColorPreviewBorderNode { get; }

    /// <inheritdoc />
    public Vector4 DisplayedColor {
        get => SelectedColorPreviewNode.DisplayedColor;
        set => SelectedColorPreviewNode.DisplayedColor = value;
    }

    /// <inheritdoc />
    public override Vector4 Color {
        get => DisplayedColor;
        set => DisplayedColor = value;
    }

    /// <inheritdoc />
    public override ColorHelpers.HsvaColor ColorHsva {
        get => DisplayedColorHsva;
        set => DisplayedColorHsva = value;
    }

    /// <inheritdoc />
    public ColorHelpers.HsvaColor DisplayedColorHsva {
        get => SelectedColorPreviewNode.DisplayedColorHsva;
        set => SelectedColorPreviewNode.DisplayedColorHsva = value;
    }

    /// <summary>
    /// Constructs a <see cref="ColorSquareNode"/> instance.
    /// </summary>
    public ColorSquareNode() {
        SelectedColorPreviewBorderNode = new ColorImageNode {
            DisplayedColor = KnownColor.White.Vector(),
        };
        SelectedColorPreviewBorderNode.AttachNode(this);

        AlphaLayerPreviewNode = new ImGuiImageNode {
            TexturePath = AssetServices.GetAssetPath("alpha_background.png"),
            WrapMode = WrapMode.Tile,
        };
        AlphaLayerPreviewNode.AttachNode(this);

        SelectedColorPreviewNode = new ColorImageNode {
            DisplayedColor = new Vector4(1.0f, 0.0f, 0.0f, 1.0f),
        };
        SelectedColorPreviewNode.AttachNode(this);
    }

    /// <inheritdoc />
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        SelectedColorPreviewBorderNode.Size = new Vector2(Height - 4.0f, Width - 4.0f);
        SelectedColorPreviewBorderNode.Position = new Vector2(2.0f, 2.0f);

        AlphaLayerPreviewNode.Size = new Vector2(Height - 6.0f, Width - 6.0f);
        AlphaLayerPreviewNode.Position = new Vector2(3.0f, 3.0f);

        SelectedColorPreviewNode.Size = new Vector2(Height - 6.0f, Width - 6.0f);
        SelectedColorPreviewNode.Position = new Vector2(3.0f, 3.0f);
    }
}
