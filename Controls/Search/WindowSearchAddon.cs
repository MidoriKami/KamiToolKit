using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using FFXIVClientStructs.FFXIV.Component.GUI;
using FFXIVClientStructs.Interop;
using KamiToolKit.Data.ListItemNodes;
using Lumina.Text.ReadOnly;

namespace KamiToolKit.Controls.Search;

/// <summary>
/// An implementation of <see cref="AbstractSearchAddon{T,TU}"/> for selecting a currently loaded <see cref="AtkUnitBase"/>
/// </summary>
public sealed class WindowSearchAddon : AbstractSearchAddon<Pointer<AtkUnitBase>, WindowListItemNode>, ISearchAddon<Pointer<AtkUnitBase>> {

    /// <summary>
    /// Constructs a new <see cref="WindowSearchAddon"/> instance.
    /// </summary>
    [SetsRequiredMembers]
    public WindowSearchAddon() {
        InternalName = "WindowSearch";
        Title = "Window Search";
        Size = new Vector2(350.0f, 600.0f);
        AllowMultiselect = true;
    }

    /// <inheritdoc />
    public static Task<IReadOnlyList<Pointer<AtkUnitBase>>?> ShowAsync(CancellationToken cancellationToken = default)
        => AbstractSearchAddon<Pointer<AtkUnitBase>, WindowListItemNode>.ShowAsync<WindowSearchAddon>(cancellationToken);

    /// <inheritdoc />
    public static Task<IReadOnlyList<Pointer<AtkUnitBase>>?> ShowAsync(IEnumerable<Pointer<AtkUnitBase>> optionsList, CancellationToken cancellationToken = default)
        => AbstractSearchAddon<Pointer<AtkUnitBase>, WindowListItemNode>.ShowAsync<WindowSearchAddon>(optionsList, cancellationToken);

    /// <summary>
    /// Overrides OptionsList to reorder options according to addon visibility to put visible options at the top.
    /// </summary>
    public override unsafe List<Pointer<AtkUnitBase>> OptionsList {
        get => base.OptionsList;
        set {
            base.OptionsList = [
                .. value
                    .OrderByDescending(option => option.Value is not null && option.Value->IsVisible),
            ];
        }
    }

    /// <inheritdoc/>
    protected override unsafe void OnSearchInputReceived(ReadOnlySeString searchString) {
        var searchRegex = searchString.AsRegex();

        ResultsListNode?.Options = [
            .. OptionsList.Where(option => {
                if (option.Value is null) return false;
                if (searchRegex.IsMatch(option.Value->NameString)) return true;

                return false;
            }),
        ];

        base.OnSearchInputReceived(searchString);
    }
}
