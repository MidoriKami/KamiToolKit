using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Interfaces;
using KamiToolKit.Core.Interfaces.Nodes;
using KamiToolKit.Core.Layout;
using KamiToolKit.Core.Primitives;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.UI.Nodes.Layout;

/// <summary>
/// This node represents a tab bar and multiple VerticalListNode's representing the tab contents.
/// </summary>
public sealed class TabbedContentNode : LayoutNode, ITabbedContentNode {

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
    protected override void OnNavigationUpdate(NavigationContext context) {
        var tabButtons = tabBarNode.NavigationChildren.OfType<INavigationTarget>().ToArray();
        var pages = ContentNodes.Select(node => (
                Top: GetNavigationTargets(node, LayoutOrientation.Vertical, false).ToArray(),
                Bottom: GetNavigationTargets(node, LayoutOrientation.Vertical, true).ToArray()))
            .ToArray();

        var pageEntry = pages.SelectMany(page => page.Top).FirstOrDefault()?.NavIndex ?? 0;
        foreach (var button in tabButtons) {
            button.NavDown = pageEntry;
        }

        for (var index = 0; index < Math.Min(tabButtons.Length, pages.Length); index++) {
            foreach (var target in pages[index].Top) {
                target.NavUp = tabButtons[index].NavIndex;
            }
        }
    }

    /// <inheritdoc />
    protected override IEnumerable<INavigationTarget> GetNavigationBoundaryTargets(LayoutOrientation orientation, bool end) {
        var tabButtons = tabBarNode.NavigationChildren.OfType<INavigationTarget>().ToArray();

        if (orientation is LayoutOrientation.Vertical) {
            if (!end) {
                foreach (var button in tabButtons) {
                    yield return button;
                }
                yield break;
            }

            foreach (var node in ContentNodes) {
                foreach (var target in GetNavigationTargets(node, orientation, end)) {
                    yield return target;
                }
            }
            yield break;
        }

        if (tabButtons.Length is not 0) {
            yield return end ? tabButtons[^1] : tabButtons[0];
        }

        foreach (var node in ContentNodes) {
            foreach (var target in GetNavigationTargets(node, orientation, end)) {
                yield return target;
            }
        }
    }

    /// <inheritdoc />
    protected override void AssignNavigationIndices(NavigationContext context) {
        AssignNavigationIndex(tabBarNode, context);

        var startIndex = context.CurrentIndex;
        var nextIndex = startIndex;
        foreach (var node in ContentNodes) {
            var branchContext = new NavigationContext { CurrentIndex = startIndex };
            AssignNavigationIndex(node, branchContext);
            nextIndex = Math.Max(nextIndex, branchContext.CurrentIndex);
        }

        context.CurrentIndex = nextIndex;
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

        OnTabChanged?.Invoke();
    }
}
