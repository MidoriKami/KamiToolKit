using System;
using System.Collections.Generic;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.Core.Primitives;
using KamiToolKit.UI.Events;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.UI.ContextMenu;

/// <summary>
/// Class representing a native Context Menu
/// </summary>
public unsafe class ContextMenu : IDisposable {

    // Prevent the return entry from colliding with submenu items
    private const int SubMenuIndexOffset = 1000;

    private readonly CustomEventInterface contextMenuEventInterface;

    private Dictionary<long, ContextMenuItem> mainMenuEntries = [];
    private Dictionary<long, ContextMenuSubItem> mainMenuSubMenus = [];
    private Dictionary<long, ContextMenuItem> subMenuEntries = [];

    private List<ContextMenuItem> Items { get; set; } = [];
    private IOrderedEnumerable<ContextMenuItem> OrderedItems => Items.OrderBy(item => item.DisplayPriority);

    /// <summary>
    /// Adds a menu entry with the specific name and callback function.
    /// </summary>
    public void AddItem(ReadOnlySeString name, Action callback) {
        AddItem(new ContextMenuItem {
            Name = name,
            OnClick = callback,
        });
    }

    /// <summary>
    /// Removes an entry by name.
    /// </summary>
    /// <param name="name">Entry to remove.</param>
    public void RemoveItem(ReadOnlySeString name) {
        var targetItem = Items.FirstOrDefault(item => item.Name == name);
        if (targetItem is null) return;

        Items.Remove(targetItem);
    }

    /// <summary>
    /// Adds already constructed ContextMenuItems.
    /// </summary>
    public void AddItem(ContextMenuItem item, params ContextMenuItem[] items) {
        foreach (var entry in items.Prepend(item)) {
            Items.Add(entry);
        }
    }

    /// <summary>
    /// Removes already constructed ContextMenuItems.
    /// </summary>
    public void RemoveItem(ContextMenuItem item, params ContextMenuItem[] items) {
        foreach (var entry in items.Prepend(item)) {
            Items.Remove(entry);
        }
    }

    /// <summary>
    /// Clears the menus contents.
    /// </summary>
    public void Clear() => Items.Clear();

    /// <summary>
    /// Opens a menu with the currently configured context menu entries.
    /// </summary>
    /// <remarks>
    /// sourceNode is required to wire the context menu to a parent addon.
    /// </remarks>
    public void Open(NodeBase? sourceNode) {
        if (sourceNode is null) return;
        if (sourceNode.ParentAddon is null) return;

        var agentContextMenu = AgentContext.Instance();

        agentContextMenu->ClearMenu();
        agentContextMenu->OwnerAddon = sourceNode.ParentAddon->Id;

        mainMenuEntries = [];
        mainMenuSubMenus = [];
        subMenuEntries = [];

        foreach (var (index, item) in OrderedItems.Index()) {
            if (item is ContextMenuSubItem subItem) {
                mainMenuSubMenus.Add(index, subItem);
                agentContextMenu->AddMenuItem(item.Name, contextMenuEventInterface, index, !item.IsEnabled, submenu: true);
            }
            else {
                mainMenuEntries.Add(index, item);
                agentContextMenu->AddMenuItem(item.Name, contextMenuEventInterface, index, !item.IsEnabled, submenu: false);
            }
        }

        agentContextMenu->OpenContextMenu();
    }

    /// <summary>
    /// Closes and resets the context menu.
    /// </summary>
    public void Close() {
        var agentContextMenu = AgentContext.Instance();

        agentContextMenu->ClearMenu();
        ClearAll();
    }

    /// <summary>
    /// Constructs a new <see cref="ContextMenu"/>
    /// </summary>
    public ContextMenu() {
        contextMenuEventInterface = new CustomEventInterface(ContextMenuEventHandler);
    }

    /// <inheritdoc />
    public void Dispose() {
        ClearAll();

        contextMenuEventInterface.Dispose();
    }

    private void ClearAll() {
        mainMenuEntries.Clear();
        mainMenuSubMenus.Clear();
        subMenuEntries.Clear();
    }

    private void OpenSubMenu(ContextMenuSubItem subItem) {
        var agentContextMenu = AgentContext.Instance();

        // Set the state again to prevent the menu closing when going back and forth between the submenus
        agentContextMenu->SubContextMenu.SelectedContextItemIndex = 0;
        agentContextMenu->SubContextMenu.CurrentEventIndex = 8;

        agentContextMenu->OpenSubMenu();

        var indexer = 0;
        subMenuEntries = [];

        foreach (var item in subItem.SubItems.OrderBy(i => i.DisplayPriority)) {
            if (item is ContextMenuSubItem) continue;

            var paramIndex = SubMenuIndexOffset + indexer;
            subMenuEntries.Add(paramIndex, item);
            agentContextMenu->AddMenuItem(item.Name, contextMenuEventInterface, paramIndex, !item.IsEnabled, submenu: false);
            indexer++;
        }
    }

    private AtkValue* ContextMenuEventHandler(AtkModuleInterface.AtkEventInterface* thisPtr, AtkValue* returnValue, AtkValue* values, uint valueCount, ulong eventKind) {
        *returnValue = new AtkValue { Type = AtkValueType.Bool, Bool = true };
        var handlerParam = (long)eventKind;

        if (handlerParam >= SubMenuIndexOffset) {
            if (subMenuEntries.TryGetValue(handlerParam, out var subItem)) {
                subItem.OnClick();
                ClearAll();
            }

            returnValue->SetBool(true);
            return returnValue;
        }

        if (mainMenuSubMenus.TryGetValue(handlerParam, out var subMenuItem)) {
            OpenSubMenu(subMenuItem);

            returnValue->SetBool(true);
            return returnValue;
        }

        if (mainMenuEntries.TryGetValue(handlerParam, out var item)) {
            item.OnClick();
            ClearAll();

            returnValue->SetBool(true);
            return returnValue;
        }

        subMenuEntries.Clear();

        returnValue->SetBool(true);
        return returnValue;
    }
}
