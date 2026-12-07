using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Data.Parsing.Uld;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// Abstract class representing a search window.
/// </summary>
public class AbstractSearchAddon<T, TU> : NativeAddon where TU : ListItemNode<T>, IListItemNode, new() {

    private TaskCompletionSource<IReadOnlyList<T>?>? asyncCompletionSource;

    /// <summary>
    /// Creates and shows a search addon of the specified derived type.
    /// </summary>
    /// <remarks>
    /// This call can safely be awaited from the main thread.
    /// However, after awaiting this call you will no longer be on the main thread.
    /// </remarks>
    /// <typeparam name="TV">The concrete search addon type to create.</typeparam>
    /// <param name="cancellationToken">Token used to cancel the search operation.</param>
    /// <returns>The confirmed options, or <see langword="null"/> if the user cancels or closes the addon.</returns>
    public static Task<IReadOnlyList<T>?> ShowAsync<TV>(CancellationToken cancellationToken = default) where TV : AbstractSearchAddon<T, TU> {
        var searchAddon = Activator.CreateInstance<TV>()
                       ?? throw new InvalidOperationException($"Could not create search addon '{typeof(TV).Name}'.");

        return searchAddon.ShowAsync(cancellationToken);
    }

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
    public bool AllowMultiselect { get; init; }

    /// <summary>
    /// Gets or sets an action to be called when the selection has been confirmed.
    /// Contains the list of selected entries.
    /// </summary>
    public Action<List<T>>? ConfirmedSelections { get; set; }

    /// <summary>
    /// Main layout container for this addon.
    /// </summary>
    protected LayoutNode? LayoutContainer { get; private set; }

    /// <summary>
    /// Search input box.
    /// </summary>
    protected TextInputNode? SearchInputNode { get; private set; }

    /// <summary>
    /// Virtualized list node displaying the results in a performant way.
    /// </summary>
    protected ListNode<T, TU>? ResultsListNode { get; private set; }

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
        asyncCompletionSource?.TrySetResult(new List<T>(SelectedOptions));
        ConfirmedSelections?.Invoke(SelectedOptions);
        Close();
    }

    /// <summary>
    /// Function that is called when the Cancel button is clicked.
    /// </summary>
    protected virtual void OnCancelClicked() {
        SelectedOptions = [];
        asyncCompletionSource?.TrySetResult(null);
        Close();
    }

    /// <inheritdoc />
    protected override unsafe void OnSetup(AtkUnitBase* addon, Span<AtkValue> atkValueSpan) {
        base.OnSetup(addon, atkValueSpan);

        // Reset all selected options.
        SelectedOptions = [];

        LayoutContainer = new VerticalListNode {
            Position = ContentStartPosition,
            Size = ContentSize,
            StretchWidth = true,

            InitialNodes = [
                SearchInputNode = new SearchInputNode {
                    Height = 26.0f,
                    OnInputReceived = OnSearchInputReceived,
                    OnInputComplete = OnSearchInputComplete,
                },
                new ResNode { Height = 8.0f },
                ResultsListNode = new ListNode<T, TU> {
                    Height = ContentSize.Y - 26.0f - 26.0f - 16.0f,
                    AllowMultipleSelection = AllowMultiselect,
                    ItemSpacing = 2.0f,
                    Options = OptionsList,
                },
                new ResNode { Height = 8.0f },
                new HorizontalFlexNode {
                    Width = ContentSize.X,
                    Height = 26.0f,
                    AlignmentFlags = FlexFlags.FitHeight | FlexFlags.FitWidth,
                    InitialNodes = [
                        new TextButtonNode {
                            TextId = 1, // "OK"
                            SheetType = NodeData.SheetType.Addon,
                            OnClick = OnConfirmClicked,
                        },
                        new TextButtonNode {
                            TextId = 2, // "Cancel"
                            SheetType = NodeData.SheetType.Addon,
                            OnClick = OnCancelClicked,
                        },
                    ],
                },
            ],
        };

        LayoutContainer.AttachNode(this);
    }

    /// <inheritdoc />
    protected override unsafe void OnFinalize(AtkUnitBase* addon) {
        asyncCompletionSource?.TrySetResult(null);
        asyncCompletionSource = null;

        LayoutContainer = null;
        SearchInputNode = null;
        ResultsListNode = null;

        base.OnFinalize(addon);
    }

    // Opens and blocks until either options are confirmed, or canceled/closed.
    private async Task<IReadOnlyList<T>?> ShowAsync(CancellationToken cancellationToken = default) {
        asyncCompletionSource = asyncCompletionSource is null
                                    ? new TaskCompletionSource<IReadOnlyList<T>?>()
                                    : throw new InvalidOperationException($"This search addon '{GetType().Name}' is already being shown.");

        try {
            cancellationToken.ThrowIfCancellationRequested();
            await OpenAsync();
            return await asyncCompletionSource.Task.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
            // Suppress Cancellation Exceptions, a consumer of this API
            // won't need to directly respond to a GameModification being unloaded.
            return null;
        }
        finally {
            asyncCompletionSource = null;

            // Intentionally pass CancellationToken.None, we don't want disposal to be canceled.
            await Task.Run(async () => await DisposeAsync(), CancellationToken.None).ConfigureAwait(false);
        }
    }
}
