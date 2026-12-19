using System;
using KamiToolKit.Core.Layout;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Core.Interfaces.Nodes;

/// <summary>
/// Interface representing a DropDown node.
/// </summary>
public interface IDropDownNode<T> : ICollapsible, IOptionSelectable<T>, IPlaceholderText, ILayoutFiller, IComponentNode, ISilentSettable<T> {

    /// <summary>
    /// Gets or sets the maximum number of options to show.
    /// </summary>
    int MaxListOptions { get; set; }

    /// <summary>
    /// Gets or sets the width of the popup. When unset, the popup width is based on the dropdown width.
    /// </summary>
    float? PopupWidth { get; set; }

    /// <summary>
    /// Gets or sets a function to be used to define how to extract a label from a <typeparamref name="T"/>.
    /// </summary>
    Func<T, ReadOnlySeString>? GetLabelFunction { get; set; }

    /// <summary>
    /// Gets or sets a function to define the label shown for the selected option.
    /// </summary>
    Func<T, ReadOnlySeString>? GetSelectedLabelFunction { get; set; }

    /// <summary>
    /// Gets or sets an action that is invoked immediately before the dropdown is uncollapsed.
    /// </summary>
    Action? OnUncollapsing { get; set; }

    /// <summary>
    /// Refreshes the displayed label by re-evaluating the label function for the currently selected option.
    /// </summary>
    void RefreshLabel();
}
