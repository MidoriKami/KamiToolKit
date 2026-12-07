using System;
using System.Numerics;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Core.Layout;

namespace KamiToolKit.UI.Nodes;

/// <summary>
/// An icon node that fits and centers its image while preserving its aspect ratio.
/// </summary>
public class CenteredIconNode : ResNode, IIconImageNode, ILayoutFiller {

    /// <inheritdoc />
    public LayoutFill LayoutFill { get; set; } = LayoutFill.Both;

    /// <inheritdoc />
    public uint IconId {
        get => iconImageNode.IconId;
        set => iconImageNode.IconId = value;
    }

    /// <inheritdoc />
    public bool IsTextureReady
        => iconImageNode.IsTextureReady;

    /// <inheritdoc />
    public uint? LoadedIconId
        => iconImageNode.LoadedIconId;

    /// <inheritdoc />
    public float U {
        get => iconImageNode.U;
        set => iconImageNode.U = value;
    }

    /// <inheritdoc />
    public float V {
        get => iconImageNode.V;
        set => iconImageNode.V = value;
    }

    /// <inheritdoc />
    public Vector2 TextureCoordinates {
        get => iconImageNode.TextureCoordinates;
        set => iconImageNode.TextureCoordinates = value;
    }

    /// <inheritdoc />
    public float TextureHeight {
        get => iconImageNode.TextureHeight;
        set => iconImageNode.TextureHeight = value;
    }

    /// <inheritdoc />
    public float TextureWidth {
        get => iconImageNode.TextureWidth;
        set => iconImageNode.TextureWidth = value;
    }

    /// <inheritdoc />
    public Vector2 TextureSize {
        get => iconImageNode.TextureSize;
        set => iconImageNode.TextureSize = value;
    }

    /// <inheritdoc />
    public string TexturePath {
        get => iconImageNode.TexturePath;
        set => iconImageNode.TexturePath = value;
    }

    /// <inheritdoc />
    public Vector2 ActualTextureSize
        => iconImageNode.ActualTextureSize;

    /// <summary>
    /// Constructs a <see cref="CenteredIconNode"/> instance.
    /// </summary>
    public CenteredIconNode() {
        iconImageNode = new IconImageNode();
        iconImageNode.AttachNode(this);
    }

    /// <inheritdoc />
    public void LoadTexture(string path, bool resolveTheme = true)
        => iconImageNode.LoadTexture(path, resolveTheme);

    /// <inheritdoc />
    public void LoadIcon(uint iconId)
        => iconImageNode.LoadIcon(iconId);

    /// <inheritdoc />
    public void LoadUldPart(string uldPath, uint partId, uint partSet, bool resolveTheme = true)
        => iconImageNode.LoadUldPart(uldPath, partId, partSet, resolveTheme);

    /// <inheritdoc />
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        var textureSize = iconImageNode.ActualTextureSize;
        if (textureSize.X <= 0.0f || textureSize.Y <= 0.0f) {
            textureSize = iconImageNode.TextureSize;
        }

        if (textureSize.X <= 0.0f || textureSize.Y <= 0.0f) return;

        var scale = MathF.Min(Width / textureSize.X, Height / textureSize.Y);
        iconImageNode.Size = textureSize * scale;
        iconImageNode.Position = new Vector2(
            (Width - iconImageNode.Width) / 2.0f,
            (Height - iconImageNode.Height) / 2.0f
        );
    }

    private readonly IconImageNode iconImageNode;
}
