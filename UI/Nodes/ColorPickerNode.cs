using System;
using System.Numerics;
using Dalamud.Interface;
using KamiToolKit.Core.Interfaces.Nodes;

namespace KamiToolKit.UI.Nodes;

/// <summary>
/// A Color Picker Node, includes Color Ring, Alpha Slider, and text color input.
/// </summary>
public class ColorPickerNode : ResNode, IColorPickerNode {

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public ColorRingWithSquareNode ColorRingNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public AlphaBarNode AlphaBarNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public ColorPreviewWithInput ColorPreviewWithInput { get; }

    /// <inheritdoc />
    public ColorHelpers.HsvaColor CurrentColor { get; private set; }

    /// <inheritdoc />
    public Action<ColorHelpers.HsvaColor>? OnColorPreviewed { get; set; }

    /// <inheritdoc />
    public Action<Vector4>? OnRgbaColorPreviewed { get; set; }

    /// <inheritdoc />
    public void SetAlpha(float alpha)
        => UpdateColor(CurrentColor with { A = alpha });

    /// <inheritdoc />
    public void SetHue(float hue)
        => UpdateColor(CurrentColor with { H = hue });

    /// <inheritdoc />
    public void SetSaturation(float saturation)
        => UpdateColor(CurrentColor with { S = saturation });

    /// <inheritdoc />
    public void SetValue(float value)
        => UpdateColor(CurrentColor with { V = value });

    /// <inheritdoc />
    public void SetColor(Vector4 color)
        => UpdateColor(ColorHelpers.RgbaToHsv(color));

    /// <summary>
    /// Set the current color as HSVA.
    /// </summary>
    /// <param name="color"></param>
    public void SetColor(ColorHelpers.HsvaColor color)
        => UpdateColor(color);

    /// <summary>
    /// Constructs a <see cref="ColorPickerNode"/> instance.
    /// </summary>
    public ColorPickerNode() {
        ColorRingNode = new ColorRingWithSquareNode {
            OnHueChanged = SetHue,
            OnSaturationChanged = SetSaturation,
            OnValueChanged = SetValue,
        };
        ColorRingNode.AttachNode(this);

        AlphaBarNode = new AlphaBarNode {
            OnAlphaChanged = SetAlpha,
        };
        AlphaBarNode.AttachNode(this);

        ColorPreviewWithInput = new ColorPreviewWithInput {
            OnHsvaColorChanged = UpdateColor,
        };
        ColorPreviewWithInput.AttachNode(this);

        CurrentColor = ColorHelpers.RgbaToHsv(new Vector4(1.0f, 0.0f, 0.0f, 1.0f));

        UpdateColor(CurrentColor);
    }

    /// <inheritdoc />
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        var mainWidgetWidth = Width * 3.0f / 4.0f;

        ColorRingNode.Size = new Vector2(mainWidgetWidth, mainWidgetWidth);

        AlphaBarNode.Size = new Vector2(Width / 16.0f, mainWidgetWidth - 60.0f);
        AlphaBarNode.Position = new Vector2(mainWidgetWidth + (Width - mainWidgetWidth) / 3.0f - AlphaBarNode.Width / 2.0f, 30.0f);

        ColorPreviewWithInput.Size = new Vector2(150.0f, 32.0f);
        ColorPreviewWithInput.Position = new Vector2(Width / 2.0f - 75.0f, ColorRingNode.Y + ColorRingNode.Height - 1.0f);
    }

    private void UpdateColor(ColorHelpers.HsvaColor color) {
        CurrentColor = color;

        ColorRingNode.RotationDegrees = color.H * 360.0f;
        ColorRingNode.SelectorColor = color;
        ColorRingNode.SquareColor = color;
        ColorRingNode.SquareSaturationValue = color;
        ColorPreviewWithInput.ColorHsva = color;
        AlphaBarNode.ColorHsva = color;

        RaisePreview();
    }

    private void RaisePreview() {
        var hsva = CurrentColor;
        OnColorPreviewed?.Invoke(hsva);
        OnRgbaColorPreviewed?.Invoke(ColorHelpers.HsvToRgb(hsva));
    }
}
