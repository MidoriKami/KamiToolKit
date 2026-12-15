using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Core.Primitives;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.UI.Nodes.Layout;

/// <summary>
/// This node represents a tab bar and multiple VerticalListNode's representing the tab contents.
/// </summary>
public sealed unsafe class TabbedContentNode : LayoutNode, ITabbedContentNode {

    /// <inheritdoc />
    public LayoutFill LayoutFill { get; set; } = LayoutFill.Vertical;

    private readonly TabBarNode tabBarNode;

    /// <inheritdoc />
    public Action? OnTabChanged { get; set; }

    private IEnumerable<NodeBase> ContentNodes => NodeList.Skip(1);

    /// <summary>
    /// Constructs a new <see cref="TabbedContentNode"/>.
    /// </summary>
    public TabbedContentNode() {
        tabBarNode = new TabBarNode();
        AddNode(tabBarNode);

        Height = 24.0f;
    }

    /// <inheritdoc />
    protected override void OnUpdateSizes() {
        tabBarNode.Size = new Vector2(Width, 24.0f);

        var contentHeight = Math.Max(0.0f, Height - tabBarNode.Bounds.Bottom);

        foreach (var node in ContentNodes) {
            node.Size = new Vector2(Width, contentHeight);
        }
    }

    /// <inheritdoc />
    protected override void OnUpdateLayout() {
        tabBarNode.Position = new Vector2(0.0f, 0.0f);

        var contentY = tabBarNode.Bounds.Bottom;

        foreach (var node in ContentNodes) {
            node.Position = new Vector2(0.0f, contentY);
        }
    }

    /// <inheritdoc />
    protected override void OnNavigationUpdate() {
        var tabButtons = tabBarNode.NavigationChildren.OfType<INavigationTarget>().ToArray();

        var navTargets = ContentNodes
            .Select(node => NavigationTree.GetNavigationTargets(node, NavigationEdge.Top).ToArray())
            .ToArray();

        var pageEntry = navTargets.SelectMany(page => page).FirstOrDefault()?.NavIndex ?? 0;

        foreach (var button in tabButtons) {
            button.NavDown = pageEntry;
        }

        foreach (var (button, pageTargets) in tabButtons.Zip(navTargets)) {
            foreach (var target in pageTargets) {
                target.NavUp = button.NavIndex;
            }
        }
    }

    /// <inheritdoc />
    protected override IEnumerable<INavigationTarget> GetNavigationTargets(NavigationEdge edge) {
        var tabButtons = tabBarNode.NavigationChildren.OfType<INavigationTarget>().ToArray();

        if (edge is NavigationEdge.Top or NavigationEdge.Bottom) {
            if (edge is NavigationEdge.Top) {
                foreach (var button in tabButtons) {
                    yield return button;
                }
                yield break;
            }

            foreach (var node in ContentNodes) {
                foreach (var target in NavigationTree.GetNavigationTargets(node, edge)) {
                    yield return target;
                }
            }
            yield break;
        }

        if (tabButtons.Length is not 0) {
            yield return edge is NavigationEdge.Right ? tabButtons[^1] : tabButtons[0];
        }

        foreach (var node in ContentNodes) {
            foreach (var target in NavigationTree.GetNavigationTargets(node, edge)) {
                yield return target;
            }
        }
    }

    /// <inheritdoc />
    protected override void AssignNavigationIndices(ref int currentIndex) {
        AssignNavigationIndex(tabBarNode, ref currentIndex);
        AssignNavigationIndicesForAlternatives(ContentNodes, ref currentIndex);
    }

    /// <inheritdoc />
    public void AddTab(ReadOnlySeString label, out VerticalListNode tabContents, ReadOnlySeString? tooltip = null, Action? tabChanged = null) {
        var index = NodeList.Count - 1;

        tabContents = new VerticalListNode {
            StretchWidth = true,
            IsVisible = index is 0,
        };
        AddNode(tabContents);

        tabBarNode.AddTab(label, () => {
            HandleTabClick(index);
            tabChanged?.Invoke();
        }, tooltip);
    }

    /// <inheritdoc />
    public void AddTab(ReadOnlySeString label, Action<VerticalListNode> buildTabContents, ReadOnlySeString? tooltip = null, Action? tabChanged = null) {
        var index = NodeList.Count - 1;

        var tabContents = new VerticalListNode {
            StretchWidth = true,
            IsVisible = index is 0,
        };

        var isBuilt = index is 0;
        if (isBuilt) {
            buildTabContents(tabContents);
        }

        AddNode(tabContents);

        tabBarNode.AddTab(label, () => {
            if (!isBuilt) {
                buildTabContents(tabContents);
                tabContents.InitializeText();
                isBuilt = true;
            }

            HandleTabClick(index);
            tabChanged?.Invoke();
        }, tooltip);
    }

    /// <inheritdoc />
    public void AddTab<T>(ReadOnlySeString label, out T tabContents, ReadOnlySeString? tooltip = null, Action? tabChanged = null) where T : NodeBase, new() {
        var index = NodeList.Count - 1;

        tabContents = new T();
        tabContents.IsVisible = index is 0;
        AddNode(tabContents);

        tabBarNode.AddTab(label, () => {
            HandleTabClick(index);
            tabChanged?.Invoke();
        }, tooltip);
    }

    /// <inheritdoc />
    public void AddTab<T>(ReadOnlySeString label, T contentNode, ReadOnlySeString? tooltip = null, Action? tabChanged = null) where T : NodeBase {
        var index = NodeList.Count - 1;

        contentNode.IsVisible = index is 0;

        AddNode(contentNode);

        tabBarNode.AddTab(label, () => {
            HandleTabClick(index);
            tabChanged?.Invoke();
        }, tooltip);
    }

    private void HandleTabClick(int selectedIndex) {
        foreach (var (index, node) in ContentNodes.Index()) {
            node.IsVisible = index == selectedIndex;
        }

        if (ParentAddon is not null) {
            ParentAddon->UldManager.UpdateDrawNodeList();
            ParentAddon->UpdateCollisionNodeList(false);
        }

        OnTabChanged?.Invoke();
    }

    /// <inheritdoc />
    public ICollection<TabBarEntry> InitialEntries {
        init {
            foreach (var tabBarEntry in value) {
                AddTab(tabBarEntry);
            }
        }
    }

    /// <inheritdoc />
    public void SelectTab(ReadOnlySeString tabName)
        => tabBarNode.SelectTab(tabName);

    /// <inheritdoc />
    public void DisableTab(ReadOnlySeString tabName)
        => tabBarNode.DisableTab(tabName);

    /// <inheritdoc />
    public void EnableTab(ReadOnlySeString tabName)
        => tabBarNode.EnableTab(tabName);

    /// <inheritdoc />
    public void ToggleTab(ReadOnlySeString tabName)
        => tabBarNode.ToggleTab(tabName);

    /// <inheritdoc />
    public void RemoveTab(ReadOnlySeString tabName)
        => tabBarNode.RemoveTab(tabName);

    /// <inheritdoc />
    public void AddTab(TabBarEntry entry)
        => tabBarNode.AddTab(entry);

    /// <inheritdoc />
    public void AddTab(ReadOnlySeString name, Action? callback = null, ReadOnlySeString? tooltip = null, bool isEnabled = true)
        => tabBarNode.AddTab(name, callback, tooltip, isEnabled);
}
