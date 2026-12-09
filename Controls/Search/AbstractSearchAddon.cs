using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Controls.Modal;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Data.Parsing.Uld;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// Abstract class representing a search window.
/// </summary>
public abstract class AbstractSearchAddon<T, TU> : AbstractModalAddon<IReadOnlyList<T>> where TU : ListItemNode<T>, IListItemNode, new() {

    /// <summary>
    /// Creates and shows a search addon with the specified options list.
    /// </summary>
    /// <remarks>
    /// This call can safely be awaited from the main thread.
    /// However, after awaiting this call you will no longer be on the main thread.
    /// </remarks>
    /// <typeparam name="TV">The concrete search addon type to create.</typeparam>
    /// <param name="optionsList">Options to display in the search addon.</param>
    /// <param name="cancellationToken">Token used to cancel the search operation.</param>
    /// <returns>The confirmed options, or <see langword="null"/> if the user cancels or closes the addon.</returns>
    public static Task<IReadOnlyList<T>?> ShowAsync<TV>(IEnumerable<T> optionsList, CancellationToken cancellationToken = default) where TV : AbstractSearchAddon<T, TU>, new()
        => new TV {
            OptionsList = [ ..optionsList],
            HasExplicitOptions = true,
        }.ShowModalAsync(cancellationToken);

    /// <summary>
    /// Gets whether the options list was explicitly provided when showing this addon.
    /// </summary>
    protected bool HasExplicitOptions { get; private set; }

    /// <summary>
    /// List of all available options.
    /// </summary>
    public virtual List<T> OptionsList {
        get;
        set {
            field = value;
            ResultsListNode?.Options = value;
        }
    } = [];

    /// <summary>
    /// List of all selected options.
    /// </summary>
    public List<T> SelectedOptions { get; private set; } = [];

    /// <summary>
    /// When true allows multiple items to be selected.
    /// </summary>
    public bool AllowMultiselect { get; set; }

    /// <summary>
    /// Gets or sets an action to be called when the selection has been confirmed.
    /// Contains the list of selected entries.
    /// </summary>
    public Action<List<T>>? ConfirmedSelections { get; set; }

    /// <summary>
    /// Search input box.
    /// </summary>
    protected SearchInputNode? SearchInputNode;

    /// <summary>
    /// Virtualized list node displaying the results in a performant way.
    /// </summary>
    protected ListNode<T, TU>? ResultsListNode;

    /// <summary>
    /// Function that is called once the user has pressed "Enter".
    /// </summary>
    protected virtual void OnSearchInputComplete(ReadOnlySeString searchString) { }

    /// <summary>
    /// Function that is called for each letter input into the search.
    /// </summary>
    protected virtual void OnSearchInputReceived(ReadOnlySeString searchString) {
        ResultsListNode?.ResetScroll();
    }

    /// <summary>
    /// Function that is called when the OK button is clicked.
    /// </summary>
    protected virtual void OnConfirmClicked() {
        SelectedOptions = ResultsListNode?.SelectedOptions ?? [];
        ConfirmedSelections?.Invoke(SelectedOptions);
        Complete(new List<T>(SelectedOptions));
    }

    /// <summary>
    /// Function that is called when the Cancel button is clicked.
    /// </summary>
    protected virtual void OnCancelClicked() {
        SelectedOptions = [];
        Complete(null);
    }

    /// <inheritdoc />
    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        // Reset all selected options.
        SelectedOptions = [];

        NativeUiBuilder.Create(ContentSize, ContentStartPosition, builder => builder
            .Search(OnSearchInputReceived, out SearchInputNode, configure: node => {
                node.OnInputComplete = OnSearchInputComplete;
            })
            .Spacer(8.0f)
            .List(OptionsList, out ResultsListNode, configure: node => {
                node.EnableSelection = true;
                node.SelectOnNavigation = false;
                node.AllowReselection = true;
                node.AllowMultipleSelection = AllowMultiselect;
                node.ItemSpacing = 2.0f;
            })
            .Spacer(8.0f)
            .RatioSplit([0.5f, 0.5f],
                configure: ratioConfigure => ratioConfigure.ShowSeparators = false,
                left => left
                .TextButton(string.Empty, OnConfirmClicked, configure: node => {
                    node.TextId = 1; // "OK"
                    node.SheetType = NodeData.SheetType.Addon;
                }),
                right => right
                .TextButton(string.Empty, OnCancelClicked, configure: node => {
                    node.TextId = 2; // "Cancel"
                    node.SheetType = NodeData.SheetType.Addon;
                })
            ))
        .AttachNode(this);
    }

    /// <inheritdoc />
    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        SearchInputNode = null;
        ResultsListNode = null;

        base.OnFinalize(addon);
    }
}
