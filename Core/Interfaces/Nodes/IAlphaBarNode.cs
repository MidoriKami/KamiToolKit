using System;
using Dalamud.Interface;

namespace KamiToolKit.Core.Interfaces.Nodes;

/// <summary>
/// Interface representing an alpha bar node for adjusting color transparency.
/// </summary>
public interface IAlphaBarNode : INode {

    /// <summary>
    /// Gets or sets the current color in HSVA format.
    /// </summary>
    ColorHelpers.HsvaColor ColorHsva { get; set; }

    /// <summary>
    /// Action invoked when the alpha value changes.
    /// </summary>
    /// <remarks>
    /// Alpha value is in the range of 0.0f to 1.0f.
    /// </remarks>
    Action<float>? OnAlphaChanged { get; }
}
