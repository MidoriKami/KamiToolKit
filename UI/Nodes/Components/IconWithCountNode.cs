using System.Numerics;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace KamiToolKit.UI.Nodes.Components;

/// <summary>
/// Displays an icon with an optional count overlay.
/// </summary>
public class IconWithCountNode : ResNode {

    /// <summary>
    /// Gets or sets the icon id.
    /// </summary>
    public uint IconId {
        get => iconNode.IconId;
        set => iconNode.IconId = value;
    }

    /// <summary>
    /// Gets or sets the displayed count.
    /// </summary>
    public int Count {
        get => int.Parse(countTextNode.String);
        set {
            if (ShowCountWhenOne || value > 1) {
                countTextNode.IsVisible = true;
                countTextNode.String = value switch {
                    >= 1_000_000 => $"{value / 1_000_000}m",
                    >= 10_000 => $"{value / 1_000}k",
                    _ => $"{value}",
                };
            }
            else {
                countTextNode.IsVisible = false;
            }
        }
    }

    /// <summary>
    /// Gets or sets whether the count should be shown when the count is 1.
    /// </summary>
    public bool ShowCountWhenOne { get; set; }

    /// <summary>
    /// Creates a new <see cref="IconWithCountNode"/>.
    /// </summary>
    public IconWithCountNode() {
        iconNode = new IconImageNode();
        iconNode.AttachNode(this);

        countTextNode = new TextNode {
            AlignmentType = AlignmentType.Right,
            TextFlags = TextFlags.Edge,
            FontSize = 12,
        };
        countTextNode.AttachNode(this);
    }

    /// <inheritdoc/>
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        iconNode.Size = Size - new Vector2(4.0f, 4.0f);
        iconNode.Position = new Vector2(2.0f, 2.0f);

        countTextNode.Size = new Vector2(Width, Height / 3.0f);
        countTextNode.Position = new Vector2(0.0f, Height * 2.0f / 3.0f);
    }

    private readonly IconImageNode iconNode;
    private readonly TextNode countTextNode;
}
