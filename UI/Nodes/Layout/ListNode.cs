using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Layout;
using KamiToolKit.Core.Primitives;
using KamiToolKit.Internal.Classes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Simplified;
using Lumina.Data.Parsing.Uld;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.UI.Nodes.Layout;

/// <summary>
/// A virtual list that only allocates one node per <see cref="IListItemNode.ItemHeight"/>,
/// as the list is scrolled the same nodes are recycled to show the new values.
/// This is far more efficient than creating new nodes in runtime, and more efficient when showing large lists.
/// Please avoid using <see cref="VerticalListNode"/> with more than 30 items, and use this node instead.
/// </summary>
/// <typeparam name="T">The data model to use.</typeparam>
/// <typeparam name="TU">The view to render the data models data.</typeparam>
public unsafe class ListNode<T, TU> : ResNode, IListNode<T, TU>, ILayoutFiller, INavigationChildren, INavigationUpdatable where TU : ListItemNode<T>, IListItemNode, new() {

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public ScrollBarNode ScrollBarNode { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public ResNode NoResultsTextNodeContainer { get; }

    /// <summary>
    /// Not intended for public use, but it's here if you absolutely need it.
    /// </summary>
    public TextNode NoResultsTextNode { get; }

    /// <inheritdoc/>
    public LayoutFill LayoutFill { get; set; } = LayoutFill.Horizontal;

    /// <inheritdoc/>
    public bool ShowPlaceholderString { get; set; } = true;

    /// <inheritdoc/>
    public ReadOnlySeString PlaceholderString {
        get => NoResultsTextNode.String;
        set => NoResultsTextNode.String = value;
    }

    /// <inheritdoc/>
    public uint PlaceholderStringTextId {
        get => NoResultsTextNode.TextId;
        set => NoResultsTextNode.TextId = value;
    }

    /// <inheritdoc/>
    public NodeData.SheetType PlaceHolderStringSheetType {
        get => NoResultsTextNode.SheetType;
        set => NoResultsTextNode.SheetType = value;
    }

    /// <inheritdoc/>
    public Action<T>? OnOptionSelected { get; set; }

    /// <inheritdoc/>
    public Action<T>? OnOptionConfirmed { get; set; }

    /// <inheritdoc/>
    public Action<TU, T>? OnItemStateChanged { get; set; }

    /// <inheritdoc/>
    public object? NodeReferenceData { get; set; }

    /// <inheritdoc/>
    public List<T> SelectedOptions { get; private set; } = [];

    /// <inheritdoc/>
    public float ItemSpacing {
        get;
        set {
            field = value;
            FullRebuild();
        }
    }

    /// <inheritdoc/>
    public bool ShowSeparators {
        get;
        set {
            if (field == value) return;

            field = value;
            UpdateSeparators();
        }
    }

    /// <inheritdoc/>
    public bool AutoResetScroll { get; set; } = true;

    /// <inheritdoc/>
    public bool EnableSelection { get; set; } = true;

    /// <inheritdoc/>
    public bool AllowReselection { get; set; }

    /// <inheritdoc/>
    public bool SelectOnNavigation { get; set; } = true;

    /// <inheritdoc/>
    public bool WrapNavigation { get; set; }

    /// <inheritdoc/>
    public List<T> Options {
        get;
        set {
            field = value;

            var newNodeCount = (int)(Height / (itemHeight + ItemSpacing));
            if (newNodeCount != nodeCount) {
                FullRebuild();
            }
            else {
                PopulateNodes();
                RecalculateScroll();
            }

            NoResultsTextNodeContainer.IsVisible = value.Count is 0 && ShowPlaceholderString;

            if (AutoResetScroll) {
                ResetScroll();
            }

            if (ParentAddon is not null) {
                ParentAddon->UpdateCollisionNodeList(false);
            }
        }
    } = [];


    /// <inheritdoc/>
    public IReadOnlyList<TU> OptionNodes => nodeList;

    /// <inheritdoc/>
    public bool AllowMultipleSelection { get; set; }

    /// <inheritdoc/>
    public void UpdateNavigation() {
        var rows = nodeList.Select(row => NavigationTree.GetNavigationTargets(row).ToArray()).ToArray();

        foreach (var (rowIndex, targets) in rows.Index()) {
            var isFirstRow = rowIndex is 0;
            var isLastRow = rowIndex == rows.Length - 1;
            var previousRowIndex = isFirstRow && WrapNavigation ? rows.Length - 1 : rowIndex - 1;
            var nextRowIndex = isLastRow && WrapNavigation ? 0 : rowIndex + 1;

            foreach (var (targetIndex, target) in targets.Index()) {
                var isFirstTarget = targetIndex is 0;
                var isLastTarget = targetIndex == targets.Length - 1;

                target.NavLeft = isFirstTarget ? (byte)0 : targets[targetIndex - 1].NavIndex;
                target.NavRight = isLastTarget ? (byte)0 : targets[targetIndex + 1].NavIndex;
                target.NavUp = GetAdjacentRowIndex(rows, previousRowIndex, targetIndex);
                target.NavDown = GetAdjacentRowIndex(rows, nextRowIndex, targetIndex);
            }
        }
    }

    void INavigationChildren.SetNavigationNeighbors(INavigationTarget? previous, INavigationTarget? next) {
        foreach (var target in NavigationTree.GetNavigationTargets(this, NavigationEdge.Left)) {
            target.NavLeft = previous?.NavIndex ?? 0;
        }

        foreach (var target in NavigationTree.GetNavigationTargets(this, NavigationEdge.Right)) {
            target.NavRight = next?.NavIndex ?? 0;
        }
    }

    IEnumerable<NodeBase> INavigationChildren.NavigationChildren => nodeList;

    IEnumerable<INavigationTarget> INavigationChildren.GetNavigationTargets(NavigationEdge edge) {
        var rows = nodeList.Select(row => NavigationTree.GetNavigationTargets(row).ToArray()).ToArray();

        if (edge is NavigationEdge.Top or NavigationEdge.Bottom) {
            if (rows.Length is 0) yield break;

            var targets = edge is NavigationEdge.Bottom ? rows[^1] : rows[0];
            foreach (var target in targets) {
                yield return target;
            }
            yield break;
        }

        foreach (var targets in rows) {
            if (targets.Length is 0) continue;
            yield return edge is NavigationEdge.Right ? targets[^1] : targets[0];
        }
    }

    /// <inheritdoc/>
    public void ResetScroll() {
        scrollPosition = 0;
        ScrollBarNode.ScrollPosition = 0;
        PopulateNodes();
    }

    /// <inheritdoc/>
    public void ClearSelection() {
        SelectedOptions.Clear();
        PopulateNodes();
    }

    /// <inheritdoc/>
    public void Update() {
        NoResultsTextNodeContainer.IsVisible = !NoResultsTextNode.String.IsEmpty && Options.Count is 0 && ShowPlaceholderString;

        PopulateNodes();

        foreach (var node in nodeList) {
            if (node.IsVisible) {
                node.Update();
            }
        }
    }

    /// <inheritdoc/>
    public void FullRebuild() {
        foreach (var node in nodeList) {
            node.Dispose();
        }
        nodeList.Clear();

        foreach (var separator in separatorList) {
            separator.Dispose();
        }
        separatorList.Clear();

        scrollPosition = Math.Clamp(scrollPosition, 0, Math.Max(Options.Count - nodeCount, 0));
        SelectedOptions.Clear();

        RebuildNodeList();

        PopulateNodes();
        RecalculateScroll();
    }

    /// <summary>
    /// Constructs a new <see cref="ListNode{T, TU}"/>
    /// </summary>
    public ListNode() {
        itemHeight = TU.ItemHeight;

        ScrollBarNode = new ScrollBarNode {
            OnScrollChanged = OnScrollUpdate,
            ScrollSpeed = (int)itemHeight,
            HideWhenDisabled = true,
        };
        ScrollBarNode.AttachNode(this);

        NoResultsTextNodeContainer = new ResNode {
            IsVisible = false,
        };
        NoResultsTextNodeContainer.AttachNode(this);

        NoResultsTextNode = new TextNode {
            AlignmentType = AlignmentType.Center,
            TextId = 5494, // "No results found."
            SheetType = NodeData.SheetType.Addon,
        };
        NoResultsTextNode.AttachNode(NoResultsTextNodeContainer);

        AddEvent(AtkEventType.MouseWheel, OnMouseWheel);
        AddNodeFlags(NodeFlags.HasCollision);
    }

    /// <inheritdoc />
    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        ScrollBarNode.Size = new Vector2(8.0f, Height);
        ScrollBarNode.Position = new Vector2(Width - 8.0f, 0.0f);

        NoResultsTextNodeContainer.Size = new Vector2(Width - 8.0f, Height);
        NoResultsTextNodeContainer.Position = Vector2.Zero;

        NoResultsTextNode.Size = NoResultsTextNodeContainer.Size;
        NoResultsTextNode.Position = Vector2.Zero;

        var newNodeCount = (int)(Height / (itemHeight + ItemSpacing));
        if (newNodeCount != nodeCount) {
            FullRebuild();
        }

        foreach (var node in nodeList) {
            node.Size = new Vector2(ScrollBarNode.Bounds.Left - 8.0f, itemHeight);
        }

        UpdateSeparators();
        RecalculateScroll();
    }

    private void RebuildNodeList() {
        nodeCount = (int)(Height / (itemHeight + ItemSpacing));
        if (nodeCount < 1) return;

        foreach (var index in Enumerable.Range(0, nodeCount)) {
            var node = new TU {
                EnableSelection = EnableSelection,
                Size = new Vector2(ScrollBarNode.Bounds.Left - 8.0f, itemHeight),
                Position = new Vector2(0.0f, index * (itemHeight + ItemSpacing)),
                OnClick = clickedNode => {
                    var itemData = ((TU)clickedNode).ItemData;

                    if (itemData is not null) {
                        SelectItem(itemData);
                        OnOptionSelected?.Invoke(itemData);
                    }
                },
                IsVisible = false,
                ReferenceData = NodeReferenceData,
            };

            node.OnStateChanged = _ => {
                if (node.ItemData is not { } itemData) return;

                var wasSelected = node.IsSelected;
                var selectionWasDisabled = !node.EnableSelection;
                OnItemStateChanged?.Invoke(node, itemData);

                if (!wasSelected && selectionWasDisabled) {
                    node.OnClick?.Invoke(node);
                }
            };

            node.AttachNode(this);
            nodeList.Add(node);

            SetupNodeNavigation(node);
        }
    }

    private void SetupNodeNavigation(TU node) {
        var navigationTargets = NavigationTree.GetNavigationTargets(node).ToArray();
        if (navigationTargets.Length is 0) {

            var navigationTarget = new SimpleComponentNode {
                Size = node.Size,
            };

            navigationTarget.CollisionNode.RemoveNodeFlags(NodeFlags.HasCollision, NodeFlags.RespondToMouse);
            navigationTarget.AttachNode(node);
            navigationTargets = [navigationTarget];
        }

        foreach (var target in navigationTargets) {
            if (target is not NodeBase targetNode) continue;

            targetNode.AddEvent(AtkEventType.InputReceived, (_, eventType, _, atkEvent, atkEventData) =>
                OnNavigationInput(node, eventType, atkEvent, atkEventData));
        }
    }

    private void PopulateNodes() {
        foreach (var (nodeIndex, node) in nodeList.Index()) {
            var dataIndex = scrollPosition + nodeIndex;

            if (dataIndex < Options.Count) {
                var item = Options[dataIndex];
                node.ReferenceData = NodeReferenceData;
                node.ItemData = item;
                node.IsVisible = true;
                node.ShowClickableCursor = !node.InteractionsDisabled;
                node.IsSelected = SelectedOptions.Any(selectedItem => GenericUtil.AreEqual(node.ItemData, selectedItem));
                node.Refresh();
            }
            else {
                node.IsVisible = false;
                node.ShowClickableCursor = false;
            }
        }

        UpdateSeparators();
    }

    private void UpdateSeparators() {
        var separatorCount = ShowSeparators ? Math.Max(0, nodeCount - 1) : 0;

        if (separatorCount != separatorList.Count) {
            foreach (var separator in separatorList) {
                separator.Dispose();
            }
            separatorList.Clear();

            foreach (var _ in Enumerable.Range(0, separatorCount)) {
                var separator = new HorizontalLineNode {
                    Height = 4.0f,
                    Alpha = 0.5f,
                    IsVisible = false,
                };

                separator.AttachNode(this);
                separatorList.Add(separator);
            }
        }

        foreach (var (index, separator) in separatorList.Index()) {
            var itemIndex = scrollPosition + index;
            separator.Width = ScrollBarNode.Bounds.Left - 8.0f;
            separator.Position = new Vector2(0.0f, index * (itemHeight + ItemSpacing) + itemHeight + Math.Max(0.0f, (ItemSpacing - separator.Height) / 2.0f) - separator.Height);

            // Don't show the last item, as it looks weird with the auto sizing.
            separator.IsVisible = itemIndex < Options.Count - 1;
        }
    }

    private void SelectItem(T? item) {
        if (item is null) return;

        var selectedIndex = SelectedOptions.FindIndex(selectedItem => GenericUtil.AreEqual(selectedItem, item));
        var wasSelected = selectedIndex >= 0;
        if (wasSelected) {
            SelectedOptions.RemoveAt(selectedIndex);
        }

        if (!wasSelected || !AllowMultipleSelection && !AllowReselection) {
            if (!AllowMultipleSelection) {
                SelectedOptions.Clear();
            }

            SelectedOptions.Add(item);
        }

        foreach (var node in nodeList) {
            if (node.ItemData is null && !AllowMultipleSelection) {
                node.IsSelected = false;
            }
            else {
                node.IsSelected = SelectedOptions.Any(selectedItem => GenericUtil.AreEqual(node.ItemData, selectedItem));
            }
        }
    }

    private void RecalculateScroll() {
        if (Options.Count < nodeCount) {
            ScrollBarNode.ScrollPosition = 0;
            ScrollBarNode.IsEnabled = false;
        }

        var totalHeight = (int)(Options.Count * (itemHeight + ItemSpacing) + ItemSpacing);
        ScrollBarNode.UpdateScrollParams((int)(nodeList.Count * (itemHeight + ItemSpacing)), totalHeight);
        ScrollBarNode.ScrollPosition = (int)(scrollPosition * (itemHeight + ItemSpacing));
    }

    private void OnScrollUpdate(int newPosition) {
        scrollPosition = (int)(newPosition / (itemHeight + ItemSpacing));
        PopulateNodes();

        if (ParentAddon is not null) {
            ParentAddon->UpdateCollisionNodeList(false);
        }
    }

    private void OnMouseWheel(AtkEventListener* thisPtr, AtkEventType eventType, int eventParam, AtkEvent* atkEvent, AtkEventData* atkEventData) {
        scrollPosition += atkEventData->IsScrollUp ? -1 : 1;
        scrollPosition = Math.Clamp(scrollPosition, 0, Math.Max(0, Options.Count - nodeCount));

        ScrollBarNode.ScrollPosition = (int)(scrollPosition * (itemHeight + ItemSpacing));
        PopulateNodes();

        if (ParentAddon is not null) {
            ParentAddon->UpdateCollisionNodeList(false);
        }

        atkEvent->SetEventIsHandled();
    }

    private static byte GetAdjacentRowIndex(INavigationTarget[][] rows, int rowIndex, int targetIndex) {
        if (rowIndex < 0 || rowIndex >= rows.Length || rows[rowIndex].Length is 0) return 0;

        var rowTargets = rows[rowIndex];
        return rowTargets[Math.Min(targetIndex, rowTargets.Length - 1)].NavIndex;
    }

    private void OnNavigationInput(TU node, AtkEventType eventType, AtkEvent* atkEvent, AtkEventData* atkEventData) {
        if (eventType is not AtkEventType.InputReceived) return;

        var inputId = (InputId)atkEventData->InputData.InputId;
        var inputState = atkEventData->InputData.State;

        switch (inputId) {
            case InputId.OK:
                atkEvent->SetEventIsHandled();

                if (inputState is InputState.Down) {
                    confirmInputPressedNodes.Add(node);
                    return;
                }

                if (inputState is not InputState.Up) return;
                if (!confirmInputPressedNodes.Remove(node)) return;
                if (node.ItemData is not { } itemData) return;
                if (!node.EnableSelection) return;

                if (!node.IsSelected) {
                    node.OnClick?.Invoke(node);
                }

                OnOptionConfirmed?.Invoke(itemData);
                return;

            case InputId.LEFT or InputId.RIGHT or InputId.UP or InputId.DOWN:
                if (inputState is InputState.Up && inputId is InputId.UP or InputId.DOWN) {
                    scrollSoundPlayed = false;
                }

                if (inputState is not InputState.Up && ScrollForNavigation(node, inputId, atkEvent)) return;
                if (inputState is not InputState.Up) return;
                if (!SelectOnNavigation) return;
                if (node.ItemData is null) return;
                if (!node.EnableSelection) return;
                if (node.IsSelected && !AllowReselection) return;

                node.OnClick?.Invoke(node);
                return;

            default:
                return;
        }
    }

    private bool ScrollForNavigation(TU node, InputId inputId, AtkEvent* atkEvent) {
        var rowIndex = nodeList.IndexOf(node);

        if (inputId is InputId.UP && rowIndex is 0 && scrollPosition > 0) {
            scrollPosition--;
        }
        else if (inputId is InputId.DOWN && rowIndex == nodeList.Count - 1 && scrollPosition < Options.Count - nodeCount) {
            scrollPosition++;
        }
        else {
            return false;
        }

        ScrollBarNode.ScrollPosition = (int)(scrollPosition * (itemHeight + ItemSpacing));
        PopulateNodes();
        atkEvent->SetEventIsHandled();

        if (ParentAddon is not null) {
            ParentAddon->UpdateCollisionNodeList(false);
        }

        if (SelectOnNavigation && node.ItemData is not null && node is { IsSelected: false, EnableSelection: true }) {
            node.OnClick?.Invoke(node);
        }

        if (!scrollSoundPlayed) {
            scrollSoundPlayed = true;
            UIGlobals.PlaySoundEffect(0);
        }
        return true;
    }

    private readonly List<TU> nodeList = [];
    private readonly List<HorizontalLineNode> separatorList = [];
    private readonly HashSet<TU> confirmInputPressedNodes = [];
    private readonly float itemHeight;
    private int scrollPosition;
    private int nodeCount;
    private bool scrollSoundPlayed;
}
