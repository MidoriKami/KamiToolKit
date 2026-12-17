using System.Numerics;
using Dalamud.Interface;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.UI.Nodes.Simplified;

namespace KamiToolKit.UI.Nodes;

/// <summary>
/// Specialized implementation of an <see cref="SimpleImageNode"/> that represents a single solid color.
/// </summary>
public unsafe class ColorImageNode : SimpleImageNode, IColorImageNode {

    /// <inheritdoc />
    public Vector4 DisplayedColor {
        get => new(AddColor.X, AddColor.Y, AddColor.Z, ResNode->Color.A / 255.0f);
        set {
            ResNode->Color = new Vector4(0.0f, 0.0f, 0.0f, value.W).ToByteColor();
            AddColor = value.AsVector3Color();
        }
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
        get => ColorHelpers.RgbaToHsv(DisplayedColor);
        set => DisplayedColor = ColorHelpers.HsvToRgb(value);
    }

    /// <summary>
    /// Constructs a <see cref="ColorImageNode"/> instance.
    /// </summary>
    public ColorImageNode() {
        FitTexture = true;
    }
}
