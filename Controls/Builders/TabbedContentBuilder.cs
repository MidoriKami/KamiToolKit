using System;
using KamiToolKit.UI.Nodes.Layout;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Controls.Builders;

/// <summary>
/// Builder helper for tabbed content nodes.
/// </summary>
public class TabbedContentBuilder(TabbedContentNode node) {

    /// <summary>
    /// Adds a tab whose contents are built the first time the tab is selected.
    /// </summary>
    public TabbedContentBuilder AddTab(ReadOnlySeString name, Action<NodeBuilder> buildTabContents, ReadOnlySeString? tooltip = null, Action? onTabChanged = null) {
        node.AddTab(name, tabContents => buildTabContents(new NodeBuilder<VerticalListNode>(tabContents)), tooltip, onTabChanged);
        return this;
    }
}
