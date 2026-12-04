using System;

namespace KamiToolKit.Core.Interfaces.Nodes;

/// <summary>
/// Interface representing a numeric input node.
/// </summary>
public interface INumericInputNode : IValueChangeable<int>, IBoundedRange<int>, IComponentNode {

    /// <summary>
    /// Gets the bounded range.
    /// </summary>
    Range Range { get; set; }
}
